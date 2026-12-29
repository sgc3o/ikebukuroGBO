using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using UnityEngine;

public static class QrUsagePersistence
{
    private const string FileName = "qr_usage_state.json";
    private const uint MoveReplaceExisting = 0x1;
    private const uint MoveWriteThrough = 0x8;

    [DllImport("kernel32.dll", EntryPoint = "MoveFileExW", CharSet = CharSet.Unicode,
        ExactSpelling = true, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool MoveFileEx(string source, string destination, uint flags);

    private static string SettingsDirectory => Application.isEditor
        ? Path.Combine(Application.persistentDataPath, "Editor", "Settings")
        : Path.Combine(Path.GetDirectoryName(Application.dataPath), "Settings");

    // Read and write under the same lock so another launch cannot issue the same number.
    // Return false from the edit to keep the file unchanged.
    public static bool TryUpdate(Func<QrUsageState, bool> edit, out QrUsageState state)
    {
        state = null;
        string path = FileName;
        try
        {
            string directory = SettingsDirectory;
            path = Path.Combine(directory, FileName);
            Directory.CreateDirectory(directory);

            using var fileLock = new FileStream(path + ".lock", FileMode.OpenOrCreate,
                FileAccess.ReadWrite, FileShare.None, 1, FileOptions.DeleteOnClose);

            var current = ReadState(path);
            if (edit(current))
                WriteState(path, current);

            state = current;
            return true;
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"[QrUsagePersistence] {path}: {exception.Message}");
            return false;
        }
    }

    private static QrUsageState ReadState(string path)
    {
        string json;
        try
        {
            json = File.ReadAllText(path);
        }
        catch (FileNotFoundException)
        {
            return new QrUsageState { games = new List<QrGameUsageState>() };
        }

        // The legacy JSON already contains games[].gameKey and nextIndex.
        var state = JsonUtility.FromJson<QrUsageState>(json);
        if (state?.games == null)
            throw new InvalidDataException("Missing QR game records.");

        state.replacementHistory ??= new List<QrReplacementMemoEntry>();
        var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var game in state.games)
        {
            if (game == null || string.IsNullOrWhiteSpace(game.gameKey) ||
                game.nextIndex < 1 || !keys.Add(game.gameKey))
            {
                throw new InvalidDataException("Invalid or duplicate QR game record.");
            }

            // Earlier builds kept one memo per game without a timestamp.
            if (!string.IsNullOrWhiteSpace(game.replacementMemo))
            {
                state.replacementHistory.Insert(0, new QrReplacementMemoEntry
                {
                    gameKey = game.gameKey,
                    memo = game.replacementMemo
                });
                game.replacementMemo = "";
            }
        }

        return state;
    }

    private static void WriteState(string path, QrUsageState state)
    {
        string temporaryPath = path + ".tmp";
        using (var stream = File.Create(temporaryPath))
        {
            using (var writer = new StreamWriter(stream, new UTF8Encoding(false), 1024, true))
                writer.Write(JsonUtility.ToJson(state, true));

            stream.Flush(true);
        }

        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            MoveWindowsFile(temporaryPath, path);
            return;
        }

        if (File.Exists(path))
            File.Replace(temporaryPath, path, null);
        else
            File.Move(temporaryPath, path);
    }

    private static void MoveWindowsFile(string source, string destination)
    {
        const int maxAttempts = 3;
        for (int attempt = 1; ; attempt++)
        {
            if (MoveFileEx(source, destination, MoveReplaceExisting | MoveWriteThrough))
                return;

            int error = Marshal.GetLastWin32Error();
            // A scanner can briefly hold either file open while the QR is being issued.
            if (attempt == maxAttempts || (error != 5 && error != 32 && error != 33))
                throw new Win32Exception(error);

            Thread.Sleep(20);
        }
    }
}
