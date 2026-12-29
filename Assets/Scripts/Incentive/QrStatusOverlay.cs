using System;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class QrStatusOverlay : MonoBehaviour
{
    [Header("Display")]
    [SerializeField] private bool showOverlay = true;
    [SerializeField] private bool showInDevelopmentBuildOnly;
    [SerializeField] private float refreshInterval = 1.0f;

    [Header("Game Keys")]
    [SerializeField] private string memoryGameKey = "Memory";
    [SerializeField] private string puzzleGameKey = "Puzzle";

    [Header("UI References")]
    [SerializeField] private GameObject root;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private TMP_Text lastActionText;

    [Header("QR Settings")]
    [SerializeField] private Button openSettingsButton;
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private QrSettingsForm memorySettings;
    [SerializeField] private QrSettingsForm puzzleSettings;
    [SerializeField] private ScrollRect memoHistoryScroll;
    [SerializeField] private TMP_Text memoHistoryText;

    [Header("Reset Controls")]
    [SerializeField] private Button resetMemoryButton;
    [SerializeField] private Button resetPuzzleButton;
    [SerializeField] private QrResetConfirmPopup resetPopup;

    private const string MemoryTitle = "ガシャポンメモリーゲーム";
    private const string PuzzleTitle = "たまごっちのガシャポンかくれんぼ";
    private float timer;

    private void Awake()
    {
        bool visible = showOverlay && (!showInDevelopmentBuildOnly || Debug.isDebugBuild);
        if (root != null)
            root.SetActive(visible);

        if (!visible) return;

        if (memorySettings != null)
            memorySettings.MemoSaved += RefreshMemoHistory;

        if (puzzleSettings != null)
            puzzleSettings.MemoSaved += RefreshMemoHistory;

        if (resetMemoryButton != null)
            resetMemoryButton.onClick.AddListener(() => ShowReset(memoryGameKey, MemoryTitle));

        if (resetPuzzleButton != null)
            resetPuzzleButton.onClick.AddListener(() => ShowReset(puzzleGameKey, PuzzleTitle));
    }

    private void Update()
    {
        if (!showOverlay || (root != null && !root.activeInHierarchy)) return;

        timer -= Time.unscaledDeltaTime;
        if (timer > 0f) return;

        timer = Mathf.Max(0.2f, refreshInterval);
        RefreshView();
    }

    public void OpenSettings()
    {
        if (settingsPanel == null || settingsPanel.activeSelf) return;

        settingsPanel.SetActive(true);
        memorySettings?.Load(memoryGameKey);
        puzzleSettings?.Load(puzzleGameKey);
        RefreshMemoHistory();
    }

    public void CloseSettings()
    {
        if (settingsPanel != null)
            settingsPanel.SetActive(false);

        RefreshView();
    }

    public bool IsSettingsControl(Transform target)
    {
        return (openSettingsButton != null && target.IsChildOf(openSettingsButton.transform)) ||
            (settingsPanel != null && target.IsChildOf(settingsPanel.transform));
    }

    private void RefreshMemoHistory()
    {
        if (memoHistoryText == null) return;

        var history = QrUsageManager.Instance?.ReplacementHistory;
        var text = new StringBuilder();
        if (history != null)
        {
            for (int index = history.Count - 1; index >= 0; index--)
            {
                var entry = history[index];
                if (entry == null || string.IsNullOrWhiteSpace(entry.memo)) continue;

                if (text.Length > 0) text.AppendLine().AppendLine();
                string savedAt = string.IsNullOrWhiteSpace(entry.savedAt) ? "保存日時不明" : entry.savedAt;
                text.Append(savedAt).Append("　").AppendLine(GetMemoGameTitle(entry.gameKey));
                text.Append(entry.memo);
            }
        }

        memoHistoryText.text = text.Length == 0 ? "メモはまだありません。" : text.ToString();
        if (memoHistoryScroll != null)
        {
            memoHistoryScroll.StopMovement();
            LayoutRebuilder.ForceRebuildLayoutImmediate(memoHistoryScroll.content);
            memoHistoryScroll.verticalNormalizedPosition = 1f;
        }
    }

    private string GetMemoGameTitle(string gameKey)
    {
        if (string.Equals(gameKey, memoryGameKey, StringComparison.OrdinalIgnoreCase)) return MemoryTitle;
        if (string.Equals(gameKey, puzzleGameKey, StringComparison.OrdinalIgnoreCase)) return PuzzleTitle;
        return gameKey;
    }

    private void RefreshView()
    {
        if (statusText == null) return;

        var manager = QrUsageManager.Instance;
        if (manager == null)
        {
            statusText.text = "QR管理が見つかりません。";
            return;
        }

        var text = new StringBuilder();
        text.AppendLine("【QR表示状況】");
        text.AppendLine($"日付: {DateTime.Today:yyyy-MM-dd}");
        text.AppendLine();

        AppendGameBlock(text, MemoryTitle, memoryGameKey, manager);
        text.AppendLine();
        AppendGameBlock(text, PuzzleTitle, puzzleGameKey, manager);

        if (!manager.StorageAvailable)
            text.AppendLine("\nQR番号の保存先を確認してください。");

        statusText.text = text.ToString();
    }

    private static void AppendGameBlock(StringBuilder text, string title, string gameKey, QrUsageManager manager)
    {
        text.AppendLine($"【{title}】");
        text.AppendLine($"本日の表示枚数: {manager.GetTodayDisplayCount(gameKey)}");
        string nextIndex = manager.GetNextIndex(gameKey)?.ToString() ?? "－";
        text.AppendLine($"次回QR番号: {nextIndex}");
    }

    private void ShowReset(string gameKey, string title)
    {
        if (resetPopup == null) return;

        resetPopup.Show(title, () =>
        {
            var manager = QrUsageManager.Instance;
            bool saved = manager != null && manager.ResetGame(gameKey);
            if (lastActionText != null)
            {
                lastActionText.text = saved
                    ? $"{title}のQR番号と表示枚数をリセットしました。"
                    : $"{title}のリセットに失敗しました。";
            }

            RefreshView();
        });
    }
}
