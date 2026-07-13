using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// HUD：顯示分數、時間、等級、經驗條、血量條。
/// </summary>
public class HUDController : MonoBehaviour
{
    [Header("Texts")]
    public TMP_Text scoreText;   // 分數文字
    public TMP_Text timerText;   // 時間文字（mm:ss）
    public TMP_Text levelText;   // 等級文字

    [Header("Bars")]
    public Slider expSlider;        // 經驗條
    public Slider playerHpSlider;   // 血量條

    [Header("Refs")]
    public GameRunManager run;        // 讀分數
    public GameClock clock;          // 讀剩餘時間
    public PlayerProgress progress;  // 讀等級/經驗
    public PlayerHealth playerHealth;// 讀血量

    private void Awake()
    {
        AutoBindUIIfNeeded();

        // Refs（Inspector 沒拖時自動找）
        if (run == null) run = GameRunManager.I != null ? GameRunManager.I : FindFirstObjectByType<GameRunManager>();
        if (clock == null) clock = FindFirstObjectByType<GameClock>();
        if (progress == null) progress = FindFirstObjectByType<PlayerProgress>();
        if (playerHealth == null) playerHealth = FindFirstObjectByType<PlayerHealth>();
    }

    /// <summary>
    /// 自動掃描子物件中的 TMP_Text 與 Slider，並根據關鍵字（如 "score", "hp"）自動分配給對應變數。
    /// </summary>
    private void AutoBindUIIfNeeded()
    {
        TMP_Text[] texts = GetComponentsInChildren<TMP_Text>(true);
        foreach (TMP_Text t in texts)
        {
            if (t == null) continue;
            string n = t.name.ToLowerInvariant();

            if (scoreText == null && n.Contains("score")) scoreText = t;
            if (timerText == null && (n.Contains("timer") || n.Contains("time"))) timerText = t;
            if (levelText == null && n.Contains("level")) levelText = t;
        }

        Slider[] sliders = GetComponentsInChildren<Slider>(true);
        foreach (Slider s in sliders)
        {
            if (s == null) continue;
            string n = s.name.ToLowerInvariant();

            if (expSlider == null && (n.Contains("exp") || n.Contains("xp"))) expSlider = s;
            if (playerHpSlider == null && (n.Contains("hp") || n.Contains("health"))) playerHpSlider = s;
        }
    }

    private void OnEnable()
    {
        if (run != null) run.OnScoreChanged += UpdateScore;
        if (clock != null) clock.OnTimeChanged += UpdateTime;

        if (progress != null)
        {
            progress.OnLevelChanged += UpdateLevel;
            progress.OnExpChanged += UpdateExp;
        }

        if (playerHealth != null)
            playerHealth.OnHealthChanged += UpdatePlayerHP;
    }

    private void OnDisable()
    {
        if (run != null) run.OnScoreChanged -= UpdateScore;
        if (clock != null) clock.OnTimeChanged -= UpdateTime;

        if (progress != null)
        {
            progress.OnLevelChanged -= UpdateLevel;
            progress.OnExpChanged -= UpdateExp;
        }

        if (playerHealth != null)
            playerHealth.OnHealthChanged -= UpdatePlayerHP;
    }

    private void Start()
    {
        // 初始刷新：避免錯過 Awake 時期就發出的事件（例如 PlayerHealth.Awake 會先 Invoke）
        if (run != null) UpdateScore(run.Score);
        if (clock != null) UpdateTime(clock.Remaining);

        if (progress != null && progress.stats != null)
        {
            UpdateLevel(progress.stats.level);
            UpdateExp(progress.stats.exp, progress.stats.expToNext);
        }

        if (playerHealth != null)
        {
            float max = (progress != null && progress.stats != null) ? progress.stats.MaxHP : 100f;
            UpdatePlayerHP(playerHealth.HP, max);
        }
    }

    /// <summary>
    /// 處理 GameRunManager 的分數更新事件。
    /// </summary>
    private void UpdateScore(int s)
    {
        if (scoreText == null) return;
        scoreText.text = $"Score: {s}";
    }

    private void UpdateTime(float seconds)
    {
        if (timerText == null) return;

        int total = Mathf.CeilToInt(seconds);
        int m = total / 60;
        int r = total % 60;

        // 格式化為 00:00 (分:秒)
        timerText.text = $"{m:00}:{r:00}";
    }

    private void UpdateLevel(int lvl)
    {
        if (levelText == null) return;
        levelText.text = $"Lv.{lvl}";
    }

    private void UpdateExp(float exp, float expToNext)
    {
        if (expSlider == null) return;

        expSlider.minValue = 0f;
        expSlider.maxValue = Mathf.Max(1f, expToNext);
        expSlider.value = Mathf.Clamp(exp, 0f, expSlider.maxValue);
    }

    private void UpdatePlayerHP(float cur, float max)
    {
        if (playerHpSlider == null) return;

        playerHpSlider.minValue = 0f;
        playerHpSlider.maxValue = Mathf.Max(1f, max);
        playerHpSlider.value = Mathf.Clamp(cur, 0f, playerHpSlider.maxValue);
    }
}
