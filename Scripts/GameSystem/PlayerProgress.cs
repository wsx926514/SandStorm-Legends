using System;
using UnityEngine;

/// <summary>
/// 玩家等級/經驗進度管理：
/// - 只負責 exp / level 的累積與事件通知
/// - 升級後的「卡片 UI」由外部（UpgradeManager）處理
/// </summary>
public class PlayerProgress : MonoBehaviour
{
    // PlayerStats：承載等級/經驗（避免重複存兩份資料）
    public PlayerStats stats { get; private set; }

    // 外部事件：HUD 或其他系統可訂閱
    public event Action<int> OnLevelChanged;
    public event Action<float, float> OnExpChanged; // (exp, expToNext)
    public event Action OnLevelUp;                  // 通知升級（顯示升級 UI）

    [Header("EXP Curve")]
    [SerializeField] private float expGrowthMultiplier = 1.18f; // 每次升級 expToNext 倍率
    [SerializeField] private float expGrowthBonus = 10f;        // 每次升級額外增加

    private void Awake()
    {
        // 取得同物件上的 PlayerStats
        stats = GetComponent<PlayerStats>();
        if (stats == null)
            Debug.LogError("PlayerProgress needs PlayerStats.", this);
    }

    private void Start()
    {
        // 等其他物件完成 OnEnable 訂閱後，再推一次初始值
        NotifyCurrent();
    }

    /// <summary>
    /// 增加經驗值並自動處理升級。
    /// </summary>
    public void AddExp(float amount)
    {
        if (stats == null) return;
        if (amount <= 0f) return;

        stats.exp += amount;

        // 允許一次拿到大量經驗而連續升級
        while (stats.exp >= stats.expToNext)
        {
            stats.exp -= stats.expToNext;
            stats.level += 1;

            // 下一級所需經驗（可自行調整曲線）
            stats.expToNext = Mathf.RoundToInt(stats.expToNext * expGrowthMultiplier + expGrowthBonus);

            OnLevelChanged?.Invoke(stats.level);
            OnLevelUp?.Invoke();
        }

        OnExpChanged?.Invoke(stats.exp, stats.expToNext);
    }

    /// <summary>
    /// 立刻通知目前等級與經驗（給 UI 初始同步用）。
    /// </summary>
    public void NotifyCurrent()
    {
        if (stats == null) return;

        OnLevelChanged?.Invoke(stats.level);
        OnExpChanged?.Invoke(stats.exp, stats.expToNext);
    }
}
