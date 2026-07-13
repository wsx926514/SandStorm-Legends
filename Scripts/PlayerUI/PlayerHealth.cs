using System;
using UnityEngine;

/// <summary>
/// 玩家血量：
/// - 接收傷害（IDamageable）
/// - 隨 MaxHP 變動自動等比例調整目前 HP
/// - 透過事件通知 HUD 更新
/// </summary>
public class PlayerHealth : MonoBehaviour, IDamageable
{
    [SerializeField] private float hp;                 // 目前 HP（0~Max）
    public float HP => hp;

    private Player player;                             // 讀 IsDead / Die / 播放受傷音效
    private PlayerStats stats;                         // 讀 MaxHP / PrevMaxHP

    public event Action<float, float> OnHealthChanged; // (cur, max)

    private void Awake()
    {
        player = GetComponent<Player>();
        stats = GetComponent<PlayerStats>();

        // 初始化：以 MaxHP 作為起始 HP
        float max = (stats != null) ? Mathf.Max(1f, stats.MaxHP) : 100f;
        hp = max;
    }

    private void Start()
    {
        // 初始推送：讓 UI 在 OnEnable 訂閱後能確實收到一次同步
        float max = (stats != null) ? Mathf.Max(1f, stats.MaxHP) : 100f;
        OnHealthChanged?.Invoke(hp, max);
    }

    private void OnEnable()
    {
        if (stats != null)
            stats.OnStatsChanged += HandleStatsChanged;
    }

    private void OnDisable()
    {
        if (stats != null)
            stats.OnStatsChanged -= HandleStatsChanged;
    }

    /// <summary>
    /// MaxHP 改變時：保持目前 HP 比例不變（例如 50% 血量仍維持 50%）。
    /// </summary>
    private void HandleStatsChanged()
    {
        if (stats == null) return;

        float oldMax = Mathf.Max(1f, stats.PrevMaxHP);
        float newMax = Mathf.Max(1f, stats.MaxHP);

        float ratio = hp / oldMax;
        hp = Mathf.Clamp(ratio * newMax, 0f, newMax);

        OnHealthChanged?.Invoke(hp, newMax);
    }

    /// <summary>
    /// 承受傷害：HP <= 0 進入死亡流程。
    /// </summary>
    public void TakeDamage(float amount)
    {
        if (amount <= 0f) return;

        // 死亡後不再接受傷害
        if (player != null && player.IsDead) return;

        float max = (stats != null) ? Mathf.Max(1f, stats.MaxHP) : 100f;

        hp = Mathf.Clamp(hp - amount, 0f, max);

        // 受傷音效（有 playerSeSound 才播）
        if (player != null && player.playerSeSound != null && hp > 0f)
            player.playerSeSound.PlayDamageSound();

        if (hp <= 0f)
        {
            // 死亡交給 Player 狀態機處理（DeadState 會負責禁用輸入/切場等）
            if (player != null)
                player.Die();
        }

        OnHealthChanged?.Invoke(hp, max);
    }
}
