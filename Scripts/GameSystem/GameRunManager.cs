using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 結束跑局（可自訂延遲秒數與是否暫停）。
/// </summary>
/// <param name="isWin">是否為勝利結束</param>
/// <param name="delaySeconds">延遲切換場景的秒數</param>
/// <param name="pause">延遲期間是否將 TimeScale 設為 0</param>
public class GameRunManager : MonoBehaviour
{
    public static GameRunManager I { get; private set; }

    public int Score { get; private set; }

    public event Action<int> OnScoreChanged; // 分數更新事件
    public event Action OnGameOver;          // 結束事件（切場前觸發）

    [Header("Refs")]
    public PlayerProgress playerProgress;    // 死亡加經驗用
    public GameClock clock;                  // 倒數時間

    [Header("Scene Names")]
    [SerializeField] private string gameOverSceneName = "GameOver";

    [Header("GameOver Delay")]
    [Tooltip("結束後延遲幾秒才切換到結束畫面")]
    [SerializeField] private float gameOverDelay = 0f;     // 結束後延遲幾秒切場
    [SerializeField] private bool pauseDuringDelay = true; // 延遲期間是否暫停遊戲

    private bool ignoreTimeUp = false;      // Boss戰等情境：忽略時間到
    private bool ending = false;            // 避免重複觸發結束流程
    private Coroutine gameOverRoutine;

    public void SetIgnoreTimeUp(bool ignore) => ignoreTimeUp = ignore;

    private void Awake()
    {
        // Singleton
        if (I != null && I != this)
        {
            Destroy(gameObject);
            return;
        }

        I = this;
        EnsureRefs();
    }

    private void OnEnable()
    {
        EnsureRefs();

        if (clock != null)
            clock.OnTimeUp += HandleTimeUp;
    }

    private void OnDisable()
    {
        if (clock != null)
            clock.OnTimeUp -= HandleTimeUp;
    }

    private void EnsureRefs()
    {
        if (playerProgress == null) playerProgress = FindFirstObjectByType<PlayerProgress>();
        if (clock == null) clock = FindFirstObjectByType<GameClock>();
    }

    private void HandleTimeUp()
    {
        if (ignoreTimeUp) return;
        TriggerGameOver(isWin: true);
    }

    /// <summary>
    /// 依 Inspector 設定的延遲與暫停方式結束跑局。
    /// </summary>
    public void TriggerGameOver(bool isWin)
    {
        TriggerGameOver(isWin, gameOverDelay, pauseDuringDelay);
    }

    /// <summary>
    /// 結束跑局（可自訂延遲秒數與是否暫停）。
    /// </summary>
    public void TriggerGameOver(bool isWin, float delaySeconds, bool pause)
    {
        if (ending) return;
        ending = true;

        // 統計：分數 + 結束時剩餘時間
        float remaining = (clock != null) ? clock.Remaining : 0f;
        RunResult.Set(Score, remaining, isWin);

        // 停止倒數
        if (clock != null) clock.StopClock();

        // 通知外部（例如：停用輸入、播放動畫等）
        OnGameOver?.Invoke();

        if (gameOverRoutine != null)
            StopCoroutine(gameOverRoutine);

        if (delaySeconds > 0f)
        {
            if (pause)
                Time.timeScale = 0f;

            gameOverRoutine = StartCoroutine(LoadGameOverAfterDelay(delaySeconds));
            return;
        }

        Time.timeScale = 1f;
        SceneManager.LoadScene(gameOverSceneName);
    }

    private IEnumerator LoadGameOverAfterDelay(float delaySeconds)
    {
        // 用 Realtime 避免 timeScale=0 時 delay 卡住
        yield return new WaitForSecondsRealtime(delaySeconds);

        Time.timeScale = 1f;
        SceneManager.LoadScene(gameOverSceneName);
    }

    /// <summary>
    /// 給 Enemy_Health 註冊死亡事件（加分與加經驗）。
    /// </summary>
    public void RegisterEnemy(Enemy_Health e)
    {
        if (e == null) return;
        e.OnDied += HandleEnemyDied;
    }

    public void UnregisterEnemy(Enemy_Health e)
    {
        if (e == null) return;
        e.OnDied -= HandleEnemyDied;
    }

    private void HandleEnemyDied(Enemy_Health e)
    {
        AddScore(e.scoreReward);

        if (playerProgress != null)
            playerProgress.AddExp(e.expReward);
    }

    public void AddScore(int amount)
    {
        Score += Mathf.Max(0, amount);
        OnScoreChanged?.Invoke(Score);
    }
}
