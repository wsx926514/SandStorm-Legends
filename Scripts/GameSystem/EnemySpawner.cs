using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// 敵人生成管理器 (Enemy Spawner)。
/// <para>負責功能：</para>
/// <list type="bullet">
/// <item>隨時間動態調整難度（生成頻率、最大存活數）。</item>
/// <item>隨時間解鎖新的敵人種類 (EnemyUnlock)。</item>
/// <item>時間結束前觸發 Boss 戰並接管遊戲流程。</item>
/// <item>計算合法的生成位置 (NavMesh / 地面檢測)。</item>
/// </list>
/// </summary>
public class EnemySpawner : MonoBehaviour
{
    [System.Serializable]
    public class EnemyUnlock
    {
        [Tooltip("遊戲經過多少秒後解鎖此敵人")]
        public float unlockAtSeconds = 0f;
        [Tooltip("解鎖後加入生成池的 Prefab")]
        public GameObject[] prefabs;
    }

    #region Configuration
    [Header("Prefabs (Fallback)")]
    [Tooltip("如果沒有設定 Unlocks，將使用此列表作為預設敵人池")]
    public GameObject[] enemyPrefabs;

    [Header("Unlock Rules")]
    [Tooltip("依時間逐步解鎖敵人種類的設定")]
    public EnemyUnlock[] unlocks;

    [Header("Refs")]
    public Transform player;
    public GameRunManager run;

    [Header("Spawn Start")]
    public bool spawnOneImmediately = true;    // 開局是否先刷一隻
    public float initialDelay = 0.5f;          // 開局延遲

    [Header("Difficulty Ramp")]
    [Tooltip("難度從 0 提升到 1 所需的秒數")]
    public float rampDurationSeconds = 180f;
    [Tooltip("難度隨時間變化的曲線 (X: 時間進度 0~1, Y: 難度係數 0~1)")]
    public AnimationCurve difficultyCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);

    [Space(5)]
    public float startInterval = 2.5f;         // 初期生成間隔
    public float endInterval = 0.6f;           // 後期生成間隔
    public int startMaxAlive = 6;              // 初期最大同屏數
    public int endMaxAlive = 50;               // 後期最大同屏數
    public int startSpawnPerTick = 1;          // 初期每次生成幾隻
    public int endSpawnPerTick = 3;            // 後期每次生成幾隻

    [Header("Distance Rule")]
    [Tooltip("生成點距離玩家的最短距離（避免生在臉上）")]
    public float minPlayerDistance = 6f;

    [Header("Spawn Area")]
    public Transform center;                   // 生成區域中心點
    public bool useBox = true;                 // true: 矩形區域 / false: 圓形區域
    public Vector3 boxSize = new Vector3(40f, 0f, 40f);
    public float radius = 25f;

    [Header("NavMesh / Ground")]
    public bool sampleOnNavMesh = true;        // 生成點投射到 NavMesh
    public float navMeshSampleRadius = 3f;     // NavMesh.SamplePosition 半徑
    public bool alignToGroundRaycast = false;  // 無 NavMesh 時用 Raycast 貼地
    public LayerMask groundMask = ~0;
    public float raycastStartHeight = 50f;

    [Header("Boss Win Delay")]
    public float bossWinDelay = 2.0f;
    public bool bossPauseDuringDelay = false;

    [Header("Rare Enemy")]
    public GameObject rareEnemyPrefab;
    [Range(0f, 1f)] public float rareChancePerSpawn = 0.03f;
    public float rareExpMultiplier = 4f;
    public float rareScoreMultiplier = 3f;
    public float rareHpMultiplier = 1.6f;

    [Header("Boss Phase")]
    public bool enableBossAtLastSeconds = true;
    [Tooltip("當剩餘時間小於此秒數時觸發 Boss")]
    public float bossTriggerRemainingSeconds = 30f;
    public GameObject bossPrefab;
    public bool destroyAllEnemiesOnBossSpawn = true;
    public bool stopClockWhenBossSpawned = true;
    #endregion

    // 狀態變數
    private bool bossSpawned;
    private Enemy_Health bossHp;
    private readonly List<Enemy_Health> alive = new();
    private readonly List<GameObject> availablePrefabs = new();
    private Coroutine loopCo;

    // 時間計算用：避免依賴 Time.timeSinceLevelLoad (因為可能會重新讀檔)
    private bool clockBaseReady;
    private float clockBaseRemaining;
    private int nextUnlockIndex;

    #region Lifecycle (Awake, OnEnable, OnDisable)

    private void Awake()
    {
        if (center == null) center = transform;

        // 自動尋找玩家
        if (player == null)
        {
            GameObject p = GameObject.FindWithTag("Player");
            if (p != null) player = p.transform;
        }

        // 自動尋找 RunManager
        if (run == null)
            run = GameRunManager.I != null ? GameRunManager.I : FindFirstObjectByType<GameRunManager>();

        SortUnlocks();
        BuildInitialPrefabPool();
    }

    private void OnEnable()
    {
        bossSpawned = false;
        bossHp = null;

        clockBaseReady = false;
        clockBaseRemaining = 0f;

        alive.Clear();
        BuildInitialPrefabPool();

        loopCo = StartCoroutine(SpawnLoop());
    }

    private void OnDisable()
    {
        if (loopCo != null)
        {
            StopCoroutine(loopCo);
            loopCo = null;
        }

        if (bossHp != null)
        {
            bossHp.OnDied -= HandleBossDied;
            bossHp = null;
        }

        // 重要：手動解除事件訂閱
        // 若不解除，當 Enemy 死亡時會試圖呼叫已 Disable 的 Spawner，可能導致 NullReference 或邏輯錯誤
        for (int i = alive.Count - 1; i >= 0; i--)
        {
            if (alive[i] != null)
                alive[i].OnDied -= HandleEnemyDiedLocal;
        }

        alive.Clear();
    }
    #endregion

    #region Spawning Logic (Core Loop)

    /// <summary>
    /// 主要生成迴圈。負責：
    /// 1. 檢查 Boss 觸發條件。
    /// 2. 計算難度曲線。
    /// 3. 執行生成。
    /// </summary>
    private IEnumerator SpawnLoop()
    {
        if (initialDelay > 0f)
            yield return new WaitForSeconds(initialDelay);

        UpdateUnlocks(elapsed: 0f);

        // 開局首刷
        if (spawnOneImmediately)
        {
            CleanupAliveList();
            if (alive.Count == 0) SpawnOne();
        }

        while (true)
        {
            if (bossSpawned) yield break;

            // 檢查是否進入 Boss 戰階段
            if (ShouldTriggerBossNow())
            {
                TriggerBossPhase();
                yield break;
            }

            float elapsed = GetElapsedSeconds();

            UpdateUnlocks(elapsed);
            CleanupAliveList();

            // --- 難度計算邏輯 ---
            // d01: 0 到 1 的線性進度
            float d01 = (rampDurationSeconds <= 0.01f) ? 1f : Mathf.Clamp01(elapsed / rampDurationSeconds);
            // d: 經過曲線調整後的難度係數 (可做非線性增長)
            float d = (difficultyCurve != null) ? difficultyCurve.Evaluate(d01) : d01;

            // 根據難度係數 d 插值計算當前參數
            float interval = Mathf.Max(0.05f, Mathf.Lerp(startInterval, endInterval, d));
            int maxAlive = Mathf.Max(0, Mathf.RoundToInt(Mathf.Lerp(startMaxAlive, endMaxAlive, d)));
            int perTick = Mathf.Max(0, Mathf.RoundToInt(Mathf.Lerp(startSpawnPerTick, endSpawnPerTick, d)));

            // 決定本次生成數量
            int canSpawn = Mathf.Max(0, maxAlive - alive.Count);
            int toSpawn = Mathf.Min(canSpawn, perTick);

            for (int i = 0; i < toSpawn; i++)
                SpawnOne();

            yield return new WaitForSeconds(interval);
        }
    }

    private void SpawnOne()
    {
        if (availablePrefabs.Count == 0) return;

        // 嘗試獲取合法位置，若失敗則本次不生成
        if (!TryGetSpawnPoint(out Vector3 pos)) return;

        // 稀有怪判定
        bool spawnRare = rareChancePerSpawn > 0f && Random.value < rareChancePerSpawn;

        GameObject prefab = (spawnRare && rareEnemyPrefab != null)
            ? rareEnemyPrefab
            : availablePrefabs[Random.Range(0, availablePrefabs.Count)];

        GameObject go = Instantiate(prefab, pos, Quaternion.identity);

        Enemy_Health hp = go.GetComponent<Enemy_Health>();
        if (hp == null)
        {
            Debug.LogWarning($"[EnemySpawner] Spawned enemy has no Enemy_Health: {go.name}");
            return;
        }

        alive.Add(hp);

        // 註冊本地死亡事件 (用於從 alive 清單移除)
        // 注意：加分邏輯由 Enemy 自身負責 (RegisterEnemy to Manager)
        hp.OnDied += HandleEnemyDiedLocal;

        if (spawnRare)
            ApplyRareTuning(hp);
    }

    private void HandleEnemyDiedLocal(Enemy_Health e)
    {
        if (e == null) return;
        e.OnDied -= HandleEnemyDiedLocal;
        // alive 清單會在 SpawnLoop 的 CleanupAliveList 中統一清理
    }

    private void CleanupAliveList()
    {
        for (int i = alive.Count - 1; i >= 0; i--)
        {
            if (alive[i] == null || alive[i].isDead)
                alive.RemoveAt(i);
        }
    }
    #endregion

    #region Boss Logic

    private bool ShouldTriggerBossNow()
    {
        if (!enableBossAtLastSeconds) return false;
        if (bossSpawned) return false;
        if (bossPrefab == null) return false;
        if (run == null || run.clock == null) return false;

        float rem = run.clock.Remaining;
        // 剩餘時間 > 0 且 < 觸發時間，才生成 Boss
        return rem > 0.01f && rem <= bossTriggerRemainingSeconds;
    }

    /// <summary>
    /// 觸發 Boss 戰流程：
    /// 1. 停止倒數。
    /// 2. 生成 Boss。
    /// 3. 清理場上雜魚。
    /// </summary>
    private void TriggerBossPhase()
    {
        bossSpawned = true;

        // 告訴 Manager 不要因為時間到就結束遊戲 (改由 Boss 死亡觸發)
        if (run != null)
            run.SetIgnoreTimeUp(true);

        // 停止計時器
        if (stopClockWhenBossSpawned && run != null && run.clock != null)
            run.clock.StopClock();

        // 尋找生成點 (若找不到，則生在玩家前方或中心點)
        if (!TryGetSpawnPoint(out Vector3 pos))
            pos = (player != null) ? player.position + player.forward * 8f : transform.position;

        GameObject go = Instantiate(bossPrefab, pos, Quaternion.identity);

        bossHp = go.GetComponent<Enemy_Health>();
        if (bossHp != null)
        {
            bossHp.OnDied += HandleBossDied;
        }
        else
        {
            Debug.LogWarning($"[EnemySpawner] Boss prefab has no Enemy_Health: {go.name}");
        }

        // Boss 登場時清場 (可選)
        if (destroyAllEnemiesOnBossSpawn)
            DestroyAllEnemiesExcept(bossHp);

        alive.Clear();
        if (bossHp != null) alive.Add(bossHp);
    }

    private void HandleBossDied(Enemy_Health e)
    {
        if (e == null) return;
        e.OnDied -= HandleBossDied;

        // Boss 死亡 -> 觸發遊戲勝利
        if (run != null)
            run.TriggerGameOver(isWin: true, delaySeconds: bossWinDelay, pause: bossPauseDuringDelay);
        else if (GameRunManager.I != null)
            GameRunManager.I.TriggerGameOver(isWin: true, delaySeconds: bossWinDelay, pause: bossPauseDuringDelay);
    }

    private void DestroyAllEnemiesExcept(Enemy_Health keep)
    {
        Enemy_Health[] all = FindObjectsByType<Enemy_Health>(FindObjectsSortMode.None);
        foreach (Enemy_Health hp in all)
        {
            if (hp == null) continue;
            if (keep != null && hp == keep) continue;
            Destroy(hp.gameObject);
        }
    }
    #endregion

    #region Helpers & Data Management

    /// <summary>
    /// 獲取「遊戲內的經過時間」。
    /// <para>注意：這裡使用 GameClock 的剩餘時間差來計算，而非 Time.time，以確保暫停或時間流速不影響邏輯。</para>
    /// </summary>
    private float GetElapsedSeconds()
    {
        if (run != null && run.clock != null)
        {
            // 第一次呼叫時，記錄當下的剩餘時間作為基準 (Base)
            if (!clockBaseReady)
            {
                clockBaseRemaining = run.clock.Remaining;
                clockBaseReady = true;
            }
            // 經過時間 = 基準時間 - 現在剩餘時間
            return Mathf.Max(0f, clockBaseRemaining - run.clock.Remaining);
        }

        // 若無 GameRunManager，回退使用 Unity 時間
        return Time.timeSinceLevelLoad;
    }

    private void SortUnlocks()
    {
        if (unlocks == null || unlocks.Length <= 1) return;
        System.Array.Sort(unlocks, (a, b) => a.unlockAtSeconds.CompareTo(b.unlockAtSeconds));
    }

    private void BuildInitialPrefabPool()
    {
        availablePrefabs.Clear();
        nextUnlockIndex = 0;

        // 預先加載時間為 0 的 unlock
        if (unlocks != null && unlocks.Length > 0)
        {
            UpdateUnlocks(elapsed: 0f);

            // 若 Unlocks 都還沒解鎖，且池子是空的，嘗試用 fallback
            if (availablePrefabs.Count == 0 && enemyPrefabs != null && enemyPrefabs.Length > 0)
                availablePrefabs.AddRange(enemyPrefabs);
            return;
        }

        // 若完全沒設 Unlocks，直接用 fallback
        if (enemyPrefabs != null && enemyPrefabs.Length > 0)
            availablePrefabs.AddRange(enemyPrefabs);
    }

    private void UpdateUnlocks(float elapsed)
    {
        if (unlocks == null || unlocks.Length == 0) return;

        // 檢查是否有新的 batch 時間已到
        while (nextUnlockIndex < unlocks.Length &&
               elapsed >= unlocks[nextUnlockIndex].unlockAtSeconds)
        {
            EnemyUnlock batch = unlocks[nextUnlockIndex];
            if (batch != null && batch.prefabs != null)
            {
                foreach (GameObject p in batch.prefabs)
                {
                    if (p == null) continue;
                    if (!availablePrefabs.Contains(p))
                        availablePrefabs.Add(p);
                }
            }
            nextUnlockIndex++;
        }
    }

    private void ApplyRareTuning(Enemy_Health hp)
    {
        if (hp == null) return;
        hp.expReward = Mathf.Max(0f, hp.expReward * Mathf.Max(1f, rareExpMultiplier));
        hp.scoreReward = Mathf.Max(0, Mathf.RoundToInt(hp.scoreReward * Mathf.Max(1f, rareScoreMultiplier)));
    }
    #endregion

    #region Position Calculation (Math)

    /// <summary>
    /// 嘗試尋找一個合法的生成點。
    /// <para>流程：</para>
    /// <list type="number">
    /// <item>在範圍內隨機取一點。</item>
    /// <item>檢查與玩家距離 (minPlayerDistance)。</item>
    /// <item>投影至 NavMesh 或使用 Raycast 貼地。</item>
    /// </list>
    /// </summary>
    /// <param name="pos">輸出的生成座標</param>
    /// <returns>是否成功找到合法點</returns>
    private bool TryGetSpawnPoint(out Vector3 pos)
    {
        // 嘗試多次，避免單次隨機剛好骰到無效位置
        for (int attempt = 0; attempt < 25; attempt++)
        {
            Vector3 candidate = useBox ? RandomInBox() : RandomInCircle();

            // 1. 玩家距離檢查
            if (player != null)
            {
                Vector3 a = candidate; a.y = 0f;
                Vector3 b = player.position; b.y = 0f;
                if (Vector3.Distance(a, b) < minPlayerDistance) continue;
            }

            // 2. NavMesh 採樣
            if (sampleOnNavMesh)
            {
                if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, navMeshSampleRadius, NavMesh.AllAreas))
                {
                    pos = hit.position;
                    return true;
                }
                continue;
            }

            // 3. 射線貼地 (若不使用 NavMesh)
            if (alignToGroundRaycast)
            {
                Vector3 start = candidate + Vector3.up * raycastStartHeight;
                // 向下發射射線找地版
                if (Physics.Raycast(start, Vector3.down, out RaycastHit hit, raycastStartHeight * 2f, groundMask, QueryTriggerInteraction.Ignore))
                {
                    pos = hit.point;
                    return true;
                }
                continue;
            }

            // 無特殊貼地需求，直接使用隨機點
            pos = candidate;
            return true;
        }

        pos = Vector3.zero;
        return false;
    }

    private Vector3 RandomInBox()
    {
        Vector3 c = center.position;
        float halfX = boxSize.x * 0.5f;
        float halfZ = boxSize.z * 0.5f;
        return new Vector3(
            c.x + Random.Range(-halfX, halfX),
            c.y,
            c.z + Random.Range(-halfZ, halfZ)
        );
    }

    private Vector3 RandomInCircle()
    {
        Vector3 c = center.position;
        Vector2 r = Random.insideUnitCircle * radius;
        return new Vector3(c.x + r.x, c.y, c.z + r.y);
    }
    #endregion

    #region Debug Gizmos
    private void OnDrawGizmosSelected()
    {
        Gizmos.matrix = Matrix4x4.identity;
        Gizmos.color = Color.green;

        Vector3 c = center != null ? center.position : transform.position;

        if (useBox)
            Gizmos.DrawWireCube(c, new Vector3(boxSize.x, 0.1f, boxSize.z));
        else
            Gizmos.DrawWireSphere(c, radius);

        // 畫出安全距離圈 (紅色)
        if (player != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(player.position, minPlayerDistance);
        }
    }
    #endregion
}