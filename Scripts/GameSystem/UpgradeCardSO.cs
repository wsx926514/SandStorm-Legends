using UnityEngine;

/// <summary>
/// 升級卡類型：
/// - Stat：直接影響玩家數值（PlayerStats）
/// - Evolution：進化卡（通常依賴某張卡滿等後才可出現/生效）
/// </summary>
public enum UpgradeKind
{
    Stat,
    Evolution
}

[CreateAssetMenu(menuName = "Upgrades/Upgrade Card")]
public class UpgradeCardSO : ScriptableObject
{
    // ===== Basic Info =====

    [Header("Basic Info")]
    public string cardId;                 // 唯一識別用（建議固定不改，例如 "damage"）
    public string displayName;            // UI 顯示名稱
    [TextArea] public string description; // UI 顯示描述
    public Sprite icon;                   // UI 圖示

    public UpgradeKind kind = UpgradeKind.Stat; // 卡片類型

    // ===== Stat Upgrade =====

    [Header("Stat Upgrade (kind = Stat)")]
    public PlayerStatType statType;                 // 要影響哪一個玩家數值
    public float[] amountPerLevel = { 2f, 3f, 5f };  // Lv1~Lv3 的加成值
    public bool isMultiplier = false;               // true：倍率加成 / false：加法加成

    // ===== Evolution =====

    [Header("Evolution (kind = Evolution)")]
    public UpgradeCardSO evolvesFrom;               // 進化條件：必須先把這張卡升到滿等
}
