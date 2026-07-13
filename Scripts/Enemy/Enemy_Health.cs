using System;
using UnityEngine;

/// <summary>
/// 敵人血量：
/// - 接收傷害（一般傷害 / DoT）
/// - 觸發死亡事件（給加分/經驗）
/// - 控制 Enemy FSM 切換 hit / dead
/// </summary>
public class Enemy_Health : MonoBehaviour, IDamageable
{
    [Header("HP")]
    [SerializeField] private float maxHP = 100f;        // 最大血量
    [SerializeField] private float currentHP;           // 目前血量

    [Header("Rewards")]
    public int scoreReward = 10;                        // 死亡分數
    public float expReward = 20f;                       // 死亡經驗

    public bool isDead { get; private set; }            // 是否已死亡（避免重複觸發）

    public float MaxHP => maxHP;
    public float CurrentHP => currentHP;

    public event Action<float, float> OnHealthChanged;  // (cur, max)
    public event Action<Enemy_Health> OnDied;            // 死亡通知（run/spawner 用）

    private Entity_VFX entityVFX;                        // 受傷特效
    private Enemy enemy;                                 // FSM 切 state 用

    private bool registeredToRun;                        // 是否已註冊到 GameRunManager

    protected virtual void Awake()
    {
        entityVFX = GetComponent<Entity_VFX>();
        enemy = GetComponent<Enemy>();

        maxHP = Mathf.Max(1f, maxHP);
        currentHP = maxHP;
        isDead = false;
    }

    private void Start()
    {
        // Start：通常 GameRunManager 單例已就緒
        TryRegisterToRun();

        // 初始同步（避免 HUD/血條在訂閱後沒收到初始值）
        OnHealthChanged?.Invoke(currentHP, maxHP);
    }

    private void OnEnable()
    {
        // 物件池/重複啟用時：重置血量與死亡狀態
        ResetHealth();

        // Start 可能不會再次跑（重新啟用時），所以 OnEnable 也補註冊
        TryRegisterToRun();
    }

    private void OnDisable()
    {
        // 解除註冊：避免事件越掛越多（物件池特別重要）
        if (registeredToRun && GameRunManager.I != null)
            GameRunManager.I.UnregisterEnemy(this);

        registeredToRun = false;
    }

    /// <summary>
    /// 一般傷害：可觸發 hitState（讓敵人有受擊反應）。
    /// </summary>
    public virtual void TakeDamage(float damage)
    {
        ApplyDamage(damage, triggerHitState: true);
    }

    /// <summary>
    /// DoT 傷害：不觸發 hitState（避免被 DoT 鎖在受擊狀態）。
    /// </summary>
    public void TakeDotDamage(float damage)
    {
        ApplyDamage(damage, triggerHitState: false);
    }

    /// <summary>
    /// 共用傷害入口：扣血 → 通知 → 死亡/受擊狀態。
    /// </summary>
    private void ApplyDamage(float damage, bool triggerHitState)
    {
        if (isDead) return;
        if (damage <= 0f) return;

        entityVFX?.PlayOnDamageVFX();

        currentHP = Mathf.Clamp(currentHP - damage, 0f, maxHP);
        OnHealthChanged?.Invoke(currentHP, maxHP);

        if (currentHP <= 0f)
        {
            Die();
            return;
        }

        if (triggerHitState && enemy != null && !isDead)
            enemy.SwitchState(enemy.hitState);
    }

    private void Die()
    {
        if (isDead) return;
        isDead = true;

        // 先通知外部（加分/加經驗）
        OnDied?.Invoke(this);

        // 再切換 Enemy FSM 到死亡狀態（播放動畫/停 AI）
        if (enemy != null)
            enemy.SwitchState(enemy.deadState);
    }

    /// <summary>
    /// 重置到可用狀態（物件池/重新啟用用）。
    /// </summary>
    private void ResetHealth()
    {
        maxHP = Mathf.Max(1f, maxHP);
        currentHP = maxHP;
        isDead = false;

        OnHealthChanged?.Invoke(currentHP, maxHP);
    }

    /// <summary>
    /// 註冊到 GameRunManager：讓 Run 在敵人死亡時加分/加經驗。
    /// </summary>
    private void TryRegisterToRun()
    {
        if (registeredToRun) return;

        GameRunManager run = GameRunManager.I;

        // 保底：避免 Awake 順序造成 I 還沒設好
        if (run == null)
            run = FindFirstObjectByType<GameRunManager>();

        if (run == null) return;

        run.RegisterEnemy(this);
        registeredToRun = true;
    }
}
