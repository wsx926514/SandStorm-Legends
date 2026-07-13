/// <summary>
/// 跨 Scene 的跑局結果暫存：GameOver / Result Scene 讀這裡顯示。
/// </summary>
public static class RunResult
{
    public static bool HasResult { get; private set; }        // 是否已有結果可讀
    public static bool IsWin { get; private set; }            // 是否通關
    public static int Score { get; private set; }             // 最終分數
    public static float RemainingSeconds { get; private set; } // 結束時剩餘秒數

    /// <summary>
    /// 設定本次跑局結果。
    /// </summary>
    public static void Set(int score, float remainingSeconds, bool isWin)
    {
        HasResult = true;
        Score = score;
        RemainingSeconds = remainingSeconds;
        IsWin = isWin;
    }

    /// <summary>
    /// 清空結果（回到主選單或開始新局前用）。
    /// </summary>
    public static void Clear()
    {
        HasResult = false;
        Score = 0;
        RemainingSeconds = 0f;
        IsWin = false;
    }
}
