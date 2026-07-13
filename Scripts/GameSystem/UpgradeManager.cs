using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// 升級系統核心管理器。
/// <para>主要職責：</para>
/// <list type="bullet">
/// <item>監聽等級提升事件 (OnLevelUp)。</item>
/// <item>計算並隨機抽取 3 張卡片 (包含檢查進化條件)。</item>
/// <item>暫停遊戲並呼叫 UI 顯示選項。</item>
/// <item>執行卡片效果 (數值提升 or 解鎖技能)。</item>
/// </list>
/// </summary>
public class UpgradeManager : MonoBehaviour
{
    private const int MaxCardLevel = 3;
    private const int ChoiceCount = 3;

    #region External References
    [Header("Refs")]
    [Tooltip("用於套用數值升級 (MoveSpeed, Damage...)")]
    public PlayerStats playerStats;

    [Tooltip("用於監聽升級事件")]
    public PlayerProgress playerProgress;

    [Tooltip("升級選單 UI 控制器")]
    public UpgradeChoiceUI choiceUI;

    [Header("Context Refs")]
    [Tooltip("用於在沒有卡片可選時給予分數補償")]
    public GameRunManager run;

    [Tooltip("角色本體 (進化技能通常掛載於此 GameObject)")]
    public Player player;
    #endregion

    #region Database & Config
    [Header("Database")]
    [Tooltip("所有可抽取的升級卡片資料庫 (需手動拖入 SO)")]
    public List<UpgradeCardSO> allCards = new List<UpgradeCardSO>();

    [Header("Fallback Reward")]
    [Tooltip("當沒有卡片可抽時 (全滿等)，給予的分數補償")]
    public int noCardScoreBonus = 300;
    #endregion

    // ========================================================================
    // Runtime State
    // ========================================================================

    // 記錄每張卡片當前的等級 (Key: CardID, Value: Level 0~3)
    private readonly Dictionary<string, int> levels = new Dictionary<string, int>();

    // 記錄哪些「基礎卡」已經進化過，避免重複出現進化選項
    private readonly HashSet<string> evolved = new HashSet<string>();


    #region Unity Lifecycle

    private void Awake()
    {
        // 自動查找依賴，防止 Inspector 漏拉
        if (playerStats == null) playerStats = FindFirstObjectByType<PlayerStats>();
        if (playerProgress == null) playerProgress = FindFirstObjectByType<PlayerProgress>();
        if (choiceUI == null) choiceUI = FindFirstObjectByType<UpgradeChoiceUI>();
        if (player == null) player = FindFirstObjectByType<Player>();

        if (run == null)
            run = GameRunManager.I != null ? GameRunManager.I : FindFirstObjectByType<GameRunManager>();
    }

    private void OnEnable()
    {
        if (playerProgress != null)
            playerProgress.OnLevelUp += HandleLevelUp;
    }

    private void OnDisable()
    {
        if (playerProgress != null)
            playerProgress.OnLevelUp -= HandleLevelUp;
    }

    #endregion

    #region Core Flow (LevelUp -> Roll -> Show UI)

    /// <summary>
    /// 處理升級事件：暫停遊戲 -> 抽卡 -> 顯示 UI。
    /// </summary>
    private void HandleLevelUp()
    {
        // 1. 抽取卡片
        List<UpgradeCardSO> picks = RollChoices(ChoiceCount);

        // 2. 檢查是否有卡
        // 若全滿等導致沒卡可抽，則給予補償並直接恢復遊戲
        if (picks == null || picks.Count == 0)
        {
            GiveNoCardCompensation();
            ResumeIfPaused();
            return;
        }

        // 3. 暫停遊戲 (TimeScale = 0) 並顯示 UI
        Time.timeScale = 0f;

        if (choiceUI != null)
            choiceUI.Show(picks, OnPick); // OnPick 是 callback

        // 4. 播放音效
        if (player != null && player.playerSeSound != null)
            player.playerSeSound.PlayLevelUpSound();
    }

    /// <summary>
    /// UI 選卡回調：套用效果 -> 關閉 UI -> 恢復遊戲。
    /// </summary>
    /// <param name="card">玩家選擇的卡片</param>
    private void OnPick(UpgradeCardSO card)
    {
        Apply(card);

        if (choiceUI != null)
            choiceUI.Hide();

        Time.timeScale = 1f;

        if (player != null && player.playerSeSound != null)
            player.playerSeSound.PlayChoiceSound();
    }

    #endregion

    #region Gacha Logic (RollChoices)

    /// <summary>
    /// 根據當前狀態抽取可選卡片。
    /// </summary>
    /// <param name="count">需要幾張卡</param>
    private List<UpgradeCardSO> RollChoices(int count)
    {
        // 1. 篩選「數值升級卡」 (條件：等級 < MaxLevel)
        List<UpgradeCardSO> normalCandidates = allCards
            .Where(c => c != null && c.kind == UpgradeKind.Stat)
            .Where(c => GetLevel(c.cardId) < MaxCardLevel)
            .ToList();

        // 2. 篩選「進化卡」 (條件：前置卡已滿等 && 前置卡尚未進化過)
        List<UpgradeCardSO> evoCandidates = allCards
            .Where(c => c != null && c.kind == UpgradeKind.Evolution && c.evolvesFrom != null)
            .Where(c =>
            {
                string baseId = c.evolvesFrom.cardId;
                // 注意：這裡假設進化條件是「前置卡滿等」
                return GetLevel(baseId) >= MaxCardLevel && !evolved.Contains(baseId);
            })
            .ToList();

        // 3. 混合池 (未來可在此加入權重邏輯，例如進化卡出現機率較低)
        List<UpgradeCardSO> pool = new List<UpgradeCardSO>();
        pool.AddRange(normalCandidates);
        pool.AddRange(evoCandidates);

        // 4. 去重 (防呆) 並隨機抽取
        pool = pool.Distinct().ToList();

        return PickDistinct(pool, count);
    }

    /// <summary>
    /// 從池中隨機取出 N 個不重複項目。
    /// </summary>
    private static List<UpgradeCardSO> PickDistinct(List<UpgradeCardSO> pool, int count)
    {
        List<UpgradeCardSO> result = new List<UpgradeCardSO>();
        if (pool == null || pool.Count == 0) return result;

        // 簡單的隨機抽取實作
        for (int i = 0; i < count; i++)
        {
            if (pool.Count == 0) break;

            int idx = Random.Range(0, pool.Count);
            result.Add(pool[idx]);
            pool.RemoveAt(idx); // 取出後移除，確保不重複
        }

        return result;
    }

    #endregion

    #region Apply Logic (Stat & Evolution)

    /// <summary>
    /// 分派卡片效果 (Stat 或 Evolution)。
    /// </summary>
    private void Apply(UpgradeCardSO card)
    {
        if (card == null) return;

        if (card.kind == UpgradeKind.Stat)
        {
            ApplyStat(card);
            return;
        }

        if (card.kind == UpgradeKind.Evolution)
        {
            ApplyEvolution(card);
        }
    }

    private void ApplyStat(UpgradeCardSO card)
    {
        if (playerStats == null) return;

        int lv = GetLevel(card.cardId);
        if (lv >= MaxCardLevel) return;

        // 等級 +1
        lv += 1;
        SetLevel(card.cardId, lv);

        // 從卡片資料取出對應等級的數值 (陣列索引 = lv - 1)
        float amount = card.amountPerLevel[Mathf.Clamp(lv - 1, 0, card.amountPerLevel.Length - 1)];

        // 呼叫 PlayerStats 套用數值
        playerStats.ApplyUpgrade(card.statType, amount, card.isMultiplier);
    }

    /// <summary>
    /// 套用進化效果。
    /// <para>注意：此處使用 Hardcoded String ID ("air_dash" 等) 來判斷邏輯。</para>
    /// <para>警告：若更改 ScriptableObject 的 CardId，必須同步修改此處的 switch case！</para>
    /// </summary>
    private void ApplyEvolution(UpgradeCardSO card)
    {
        if (card.evolvesFrom == null) return;

        // 標記前置卡為「已進化」，避免未來再次抽到此進化卡
        string baseId = card.evolvesFrom.cardId;
        if (!string.IsNullOrEmpty(baseId))
            evolved.Add(baseId);

        // 依據 Card ID 執行特殊的解鎖邏輯
        switch (card.cardId)
        {
            case "air_dash":
                if (playerStats != null)
                    playerStats.UnlockAirDash();
                return;

            case "hazard_zone":
                {
                    Player p = EnsurePlayer();
                    if (p == null) return;
                    GetOrAddComponent<HazardZoneSpawner>(p.gameObject).unlocked = true;
                    return;
                }

            case "ice_strike":
                {
                    Player p = EnsurePlayer();
                    if (p == null) return;

                    var skill = GetOrAddComponent<Player_IceStrikeToEnemy>(p.gameObject);
                    skill.unlocked = true;
                    skill.interval = 2.5f;
                    skill.searchRadius = 30f;
                    skill.damage = 100f;
                    return;
                }

            case "shield_ring":
                {
                    Player p = EnsurePlayer();
                    if (p == null) return;
                    GetOrAddComponent<ShieldRingSpawner>(p.gameObject).unlocked = true;
                    return;
                }

                // 新的進化技能追加 case...
        }

        // Fallback: 若 ID 未匹配，預設給予一些數值獎勵 (避免玩家選了沒反應)
        Debug.LogWarning($"[UpgradeManager] Evolution applied but no logic found for ID: {card.cardId}");
        if (playerStats != null)
        {
            playerStats.ApplyUpgrade(PlayerStatType.TurretCount, 1);
            playerStats.ApplyUpgrade(PlayerStatType.Damage, 5f);
        }
    }

    #endregion

    #region Helpers & Data Access

    private int GetLevel(string id)
    {
        if (string.IsNullOrEmpty(id)) return 0;
        return levels.TryGetValue(id, out int lv) ? lv : 0;
    }

    private void SetLevel(string id, int lv)
    {
        if (string.IsNullOrEmpty(id)) return;
        levels[id] = Mathf.Clamp(lv, 0, MaxCardLevel);
    }

    private Player EnsurePlayer()
    {
        if (player == null)
            player = FindFirstObjectByType<Player>();
        return player;
    }

    private static T GetOrAddComponent<T>(GameObject go) where T : Component
    {
        T c = go.GetComponent<T>();
        return c != null ? c : go.AddComponent<T>();
    }

    private void GiveNoCardCompensation()
    {
        if (noCardScoreBonus <= 0) return;
        if (run != null) run.AddScore(noCardScoreBonus);
        else if (GameRunManager.I != null) GameRunManager.I.AddScore(noCardScoreBonus);
    }

    private static void ResumeIfPaused()
    {
        if (Time.timeScale == 0f)
            Time.timeScale = 1f;
    }

    #endregion

    #region UI Helper Methods (For Display)

    public int GetCardLevelForUI(string id) => GetLevel(id);
    public bool IsEvolvedForUI(string baseId) => evolved.Contains(baseId);

    public string GetCardTitleForUI(UpgradeCardSO card)
    {
        if (card == null) return string.Empty;

        if (card.kind == UpgradeKind.Evolution)
            return card.displayName;

        // 顯示預覽等級：目前 Lv1 -> 顯示 "Title Lv.2/3"
        int curLv = GetCardLevelForUI(card.cardId);
        int showLv = Mathf.Clamp(curLv + 1, 1, MaxCardLevel);
        return $"{card.displayName}  Lv.{showLv}/{MaxCardLevel}";
    }

    public string GetCardDescForUI(UpgradeCardSO card)
    {
        if (card == null) return string.Empty;

        if (card.kind == UpgradeKind.Evolution)
            return card.description ?? string.Empty;

        int curLv = GetCardLevelForUI(card.cardId);
        if (curLv >= MaxCardLevel)
            return $"{card.description}\n\nLevel: MAX";

        return $"{card.description}\n\nLevel: {curLv}/{MaxCardLevel}";
    }

    #endregion
}