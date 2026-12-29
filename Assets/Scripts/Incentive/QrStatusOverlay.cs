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
