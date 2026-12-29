using System;
using System.Globalization;
using TMPro;
using UnityEngine;

public class QrSettingsForm : MonoBehaviour
{
    [SerializeField] private TMP_InputField nextNumber;
    [SerializeField] private TMP_InputField replacementMemo;
    [SerializeField] private TMP_Text feedback;

    private string gameKey;
    private string savedNumber;

    public event Action MemoSaved;

    public void Load(string key)
    {
        gameKey = key;
        var manager = QrUsageManager.Instance;
        savedNumber = manager?.GetNextIndex(gameKey)?.ToString(CultureInfo.InvariantCulture) ?? "";
        nextNumber.SetTextWithoutNotify(savedNumber);
        replacementMemo.SetTextWithoutNotify("");
        feedback.text = "";
    }

    public void Save()
    {
        var manager = QrUsageManager.Instance;
        if (manager == null)
        {
            feedback.text = "QR管理が見つかりません。";
            return;
        }

        int? requestedIndex = null;
        string enteredNumber = nextNumber.text.Trim();
        if (enteredNumber != savedNumber)
        {
            if (!int.TryParse(enteredNumber, NumberStyles.None, CultureInfo.InvariantCulture, out int parsedIndex) ||
                parsedIndex < 1 || parsedIndex == int.MaxValue)
            {
                feedback.text = "次回QR番号は1以上の整数を入力してください。";
                return;
            }

            requestedIndex = parsedIndex;
        }

        string memo = replacementMemo.text.Trim();
        if (!requestedIndex.HasValue && memo.Length == 0)
        {
            feedback.text = "変更はありません。";
            return;
        }

        var result = manager.SaveGameSettings(gameKey, requestedIndex, memo);
        if (result == QrUsageManager.SettingsSaveResult.Saved)
        {
            Load(gameKey);
            if (memo.Length > 0)
                MemoSaved?.Invoke();
        }

        feedback.text = result switch
        {
            QrUsageManager.SettingsSaveResult.Saved => "保存しました。",
            QrUsageManager.SettingsSaveResult.ImageNotFound => $"{requestedIndex}番のQR画像が見つかりません。",
            QrUsageManager.SettingsSaveResult.GameNotFound => "対象のゲームが見つかりません。",
            _ => "保存に失敗しました。Settingsフォルダを確認してください。"
        };
    }
}
