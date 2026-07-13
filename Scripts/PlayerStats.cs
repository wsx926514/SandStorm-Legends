using System;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// 定義可升級的數值類型。
/// </summary>
public enum PlayerStatType
{
    /// <summary>移動速度</summary>
    MoveSpeed,
    /// <summary>射擊頻率（秒/發）。數值越小，射速越快。</summary>
    FireRate,
    /// <summary>環繞物/砲台數量</summary>
    TurretCount,
    /// <summary>單發子彈傷害</summary>
    Damage,
    /// <summary>閃避速度</summary>
    DodgeSpeed,
    /// <summary>最大生命值</summary>
    MaxHP
}

/// <summary>
/// 玩家數值集中管理（支援卡片升級）。
/// <para>架構設計：</para>
/// <list type="bullet">
/// <item>Base Stats: Inspector 設定的初始體質。</item>
/// <item>Runtime Deltas: 遊戲中取得的臨時加成 (add/mul)。</item>
/// <item>Public Properties: 最終計算結果，供外部讀取。</item>
/// </list>
/// </summary>
public class PlayerStats : MonoBehaviour
{
    /// <summary>數值變更通知（HUD/武器/移動可訂閱）</summary>
    public event Action OnStatsChanged;

    /// <summary>變更前的 MaxHP（給血量系統計算比例或補差額用）</summary>
    public float PrevMaxHP { get; private set; }

    #region Core Stats (Upgradeable)
    [Header("Core Stats (Upgradeable)")]

    [Tooltip("基礎移動速度")]
    [SerializeField] private float baseMoveSpeed = 5f;

    [Tooltip("基礎射速（秒/發，越小越快）")]
    [SerializeField] private float baseFireRate = 0.12f;

    [Tooltip("基礎砲台/環繞數量")]
    [SerializeField] private int baseTurretCount = 1;

    [Tooltip("基礎傷害")]
    [SerializeField] private float baseDamage = 10f;

    [Tooltip("基礎最大血量")]
    [SerializeField] private float baseMaxHP = 100f;

    [Header("Core Stats - Limits")]
    [Tooltip("射速下限（避免過快導致效能問題或破壞手感）")]
    [SerializeField] private float minFireRate = 0.04f;
    #endregion

    #region VFX & Ability Flags
    [Header("VFX - Mesh Trail")]
    [Tooltip("滑鏟跳殘影持續時間")]
    public float slideJumpTrailTime = 1.0f;
    [Tooltip("殘影生成間隔")]
    public float slideJumpTrailInterval = 0.2f;

    [Header("Air Dash (Unlock by Evolution)")]
    [Tooltip("空中 Dash 是否已解鎖")]
    public bool airDashUnlocked = false;
    public float airDashSpeed = 25f;
    public float airDashDuration = 1.5f;
    #endregion

    #region Runtime Upgrade Deltas (Internal)
    // 這些變數不開放 Inspector，僅在 Runtime 計算
    private float addMoveSpeed = 0f;
    private float mulFireRate = 1f;        // < 1 變快, > 1 變慢
    private int addTurretCount = 0;
    private float addDamage = 0f;
    private float addMaxHP = 0f;

    [Header("Dodge")]
    [FormerlySerializedAs("dodgeSpeed")]
    [SerializeField] private float baseDodgeSpeed = 10f;
    private float addDodgeSpeed = 0f;

    [Tooltip("閃避動作持續時間")]
    public float dodgeDuration = 0.5f;
    [Tooltip("閃避冷卻時間")]
    public float dodgeCooldown = 1.0f;
    #endregion

    #region Movement Feel / Extras
    [Header("Movement Extra")]
    [Tooltip("跑步速度（不走卡片升級系統，固定值）")]
    public float runSpeed = 8f;

    [Tooltip("一般跳躍的垂直力度（y 速度）")]
    public float jumpForce = 7f;

    [Tooltip("空中水平操控倍率 (0=不可控, 1=完全可控)")]
    [Range(0, 1)] public float inAirMoveMultiplier = 0.7f;

    [Tooltip("貼牆滑落速度 (負值代表向下)")]
    public float wallSlideSpeed = -1.5f;

    [Header("Jump Feeling Parameters")]
    [Tooltip("一般跳：水平速度乘數")]
    public float jumpHorizontalSpeedMultiplier = 1.15f;

    [Tooltip("一般跳：最低水平速度因子 (moveSpeed * factor)")]
    public float jumpMinHorizontalSpeedFactor = 1.05f;

    [Tooltip("滑鏟跳：水平速度乘數 (衝刺感來源)")]
    public float slideJumpHorizontalMultiplier = 1.35f;

    [Tooltip("滑鏟跳：垂直力度乘數")]
    public float slideJumpForceMultiplier = 1.05f;
    #endregion

    #region Combat / Bullet Extras
    [Header("Combat Extra")]
    [Tooltip("掉落物拾取半徑")]
    public float pickupRange = 2.5f;        //功能還沒完成

    [Header("Bullet")]
    public float bulletSpeed = 20f;
    #endregion

    #region Progress Data
    [Header("Progress")]
    public int level = 1;
    public float exp;
    public float expToNext = 100;
    #endregion

    #region Public Read-Only Stats (Calculated)

    /// <summary>
    /// 最終移動速度 (Base + Add)。
    /// </summary>
    public float MoveSpeed => Mathf.Max(0f, baseMoveSpeed + addMoveSpeed);

    /// <summary>
    /// 最終射擊頻率 (秒/發)。
    /// <para>計算公式: Base * Multiplier (設有最小值保護)。</para>
    /// </summary>
    public float FireRate => Mathf.Max(minFireRate, baseFireRate * Mathf.Max(0.05f, mulFireRate));

    /// <summary>
    /// 最終砲台/環繞物數量 (Base + Add)。
    /// </summary>
    public int TurretCount => Mathf.Max(1, baseTurretCount + addTurretCount);

    /// <summary>
    /// 最終傷害值 (Base + Add)。
    /// </summary>
    public float Damage => Mathf.Max(0f, baseDamage + addDamage);

    /// <summary>
    /// 最終最大生命值 (Base + Add)。
    /// </summary>
    public float MaxHP => Mathf.Max(1f, baseMaxHP + addMaxHP);

    /// <summary>
    /// 最終閃避速度 (Base + Add)。
    /// </summary>
    public float DodgeSpeed => Mathf.Max(0f, baseDodgeSpeed + addDodgeSpeed);

    #endregion

    #region Backward Compatibility
    // 避免舊腳本報錯，建議未來重構時逐步替換
    [Obsolete("Use MoveSpeed instead")] public float moveSpeed => MoveSpeed;
    [Obsolete("Use FireRate instead")] public float fireRate => FireRate;
    [Obsolete("Use TurretCount instead")] public int bulletCount => TurretCount;
    [Obsolete("Use Damage instead")] public float attackPower => Damage;
    [Obsolete("Use DodgeSpeed instead")] public float dodgeSpeed => DodgeSpeed;
    #endregion

    #region Upgrade API

    /// <summary>
    /// 套用升級效果。這是 Stat 卡片系統與玩家數值的唯一接口。
    /// </summary>
    /// <param name="type">升級類型 (移速、射速等)</param>
    /// <param name="amount">數值量 (加法或乘法係數)</param>
    /// <param name="isMultiplier">是否為乘法運算 (通常用於 FireRate)</param>
    public void ApplyUpgrade(PlayerStatType type, float amount, bool isMultiplier = false)
    {
        // 先記錄變更前 MaxHP（血量系統可用來補差額或 Clamp）
        PrevMaxHP = MaxHP;

        switch (type)
        {
            case PlayerStatType.MoveSpeed:
                addMoveSpeed += amount;
                break;

            case PlayerStatType.FireRate:
                // FireRate 是「秒/發」，變快通常用倍率 < 1（例如 0.9 = 快 10%）
                if (isMultiplier) mulFireRate *= amount;
                else baseFireRate = Mathf.Max(minFireRate, baseFireRate - amount);
                break;

            case PlayerStatType.TurretCount:
                addTurretCount += Mathf.RoundToInt(amount);
                break;

            case PlayerStatType.Damage:
                addDamage += amount;
                break;

            case PlayerStatType.MaxHP:
                addMaxHP += amount;
                break;

            case PlayerStatType.DodgeSpeed:
                addDodgeSpeed += amount;
                break;
        }

        OnStatsChanged?.Invoke();
    }

    /// <summary>
    /// 重置所有 Run 期間的升級加成（回復到 Inspector 設定的基礎值）。
    /// </summary>
    public void ResetUpgrades()
    {
        PrevMaxHP = MaxHP;

        addMoveSpeed = 0f;
        mulFireRate = 1f;
        addTurretCount = 0;
        addDamage = 0f;
        addMaxHP = 0f;
        addDodgeSpeed = 0f;

        OnStatsChanged?.Invoke();
    }

    /// <summary>
    /// 解鎖空中 Dash 能力（通常由進化卡觸發）。
    /// </summary>
    public void UnlockAirDash()
    {
        airDashUnlocked = true;
        OnStatsChanged?.Invoke();
    }

    #endregion
}