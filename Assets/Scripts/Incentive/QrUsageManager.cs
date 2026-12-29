using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class QrUsageManager : MonoBehaviour
{
    [Serializable]
    public class GameQrSetting
    {
        public string gameKey;
        public string streamingFolderName;
        public int maxQrCount = 10000;
    }

    public static QrUsageManager Instance { get; private set; }

    [SerializeField] private List<GameQrSetting> gameSettings = new();

    private readonly Dictionary<string, int> displayCounts = new(StringComparer.OrdinalIgnoreCase);
    private DateTime displayDate;
    private QrUsageState storedState;

    public bool StorageAvailable { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        // Create the local file on first launch and strip reporting fields from imported files.
        UpdateStoredState(state =>
        {
            foreach (var setting in gameSettings)
            {
                if (setting != null && !string.IsNullOrWhiteSpace(setting.gameKey))
                    GetOrCreateGameState(state, setting.gameKey);
            }

            return true;
        });
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public Sprite GetNextQrSprite(string gameKey)
    {
        var setting = FindSetting(gameKey);
        if (setting == null)
        {
            Debug.LogWarning($"[QrUsageManager] Game setting not found: {gameKey}");
            return null;
        }

        Sprite sprite = null;
        bool saved = UpdateStoredState(state =>
        {
            var game = GetOrCreateGameState(state, setting.gameKey);
            int currentIndex = game.nextIndex;
            if (currentIndex > setting.maxQrCount)
            {
                Debug.LogWarning($"[QrUsageManager] QR exhausted. Game={gameKey}, index={currentIndex}");
                return false;
            }

            sprite = LoadSpriteFromStreamingAssets(setting.streamingFolderName, currentIndex);
            if (sprite == null)
                return false;

            game.nextIndex = currentIndex + 1;
            return true;
        });

        if (saved || sprite == null)
            return sprite;

        Destroy(sprite.texture);
        Destroy(sprite);
        return null;
    }

    public void RecordDisplay(string gameKey)
    {
        if (FindSetting(gameKey) == null) return;

        int count = GetTodayDisplayCount(gameKey);
        displayCounts[gameKey] = count + 1;
    }

    public int GetTodayDisplayCount(string gameKey)
    {
        DateTime today = DateTime.Today;
        if (displayDate != today)
        {
            displayDate = today;
            displayCounts.Clear();
        }

        return displayCounts.TryGetValue(gameKey, out int count) ? count : 0;
    }

    public int? GetNextIndex(string gameKey)
    {
        return storedState?.games.Find(game =>
            string.Equals(game.gameKey, gameKey, StringComparison.OrdinalIgnoreCase))?.nextIndex;
    }

    public bool ResetGame(string gameKey)
    {
        var setting = FindSetting(gameKey);
        if (setting == null) return false;

        bool saved = UpdateStoredState(state =>
        {
            GetOrCreateGameState(state, setting.gameKey).nextIndex = 1;
            return true;
        });

        if (saved)
            displayCounts.Remove(setting.gameKey);

        return saved;
    }

    private bool UpdateStoredState(Func<QrUsageState, bool> update)
    {
        StorageAvailable = QrUsagePersistence.TryUpdate(update, out var state);
        if (StorageAvailable)
            storedState = state;

        return StorageAvailable;
    }

    private static QrGameUsageState GetOrCreateGameState(QrUsageState state, string gameKey)
    {
        var game = state.games.Find(item =>
            string.Equals(item.gameKey, gameKey, StringComparison.OrdinalIgnoreCase));
        if (game != null) return game;

        game = new QrGameUsageState { gameKey = gameKey };
        state.games.Add(game);
        return game;
    }

    private GameQrSetting FindSetting(string gameKey)
    {
        return gameSettings.Find(setting => setting != null &&
            string.Equals(setting.gameKey, gameKey, StringComparison.OrdinalIgnoreCase));
    }

    private static Sprite LoadSpriteFromStreamingAssets(string folderName, int index)
    {
        string fileName = $"qr_{index:D5}.png";
        string fullPath = Path.Combine(Application.streamingAssetsPath, "QR", folderName, fileName);

        if (!File.Exists(fullPath))
        {
            Debug.LogWarning($"[QrUsageManager] File not found: {fullPath}");
            return null;
        }

        Texture2D texture = null;
        try
        {
            texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (texture.LoadImage(File.ReadAllBytes(fullPath)))
            {
                texture.name = fileName;
                return Sprite.Create(
                    texture,
                    new Rect(0, 0, texture.width, texture.height),
                    new Vector2(0.5f, 0.5f),
                    100f);
            }

            Debug.LogWarning($"[QrUsageManager] Failed to load image: {fullPath}");
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"[QrUsageManager] Could not load image: {fullPath} / {exception.Message}");
        }

        if (texture != null)
            Destroy(texture);

        return null;
    }
}
