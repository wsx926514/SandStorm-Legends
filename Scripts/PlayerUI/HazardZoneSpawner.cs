using UnityEngine;

public class HazardZoneSpawner : MonoBehaviour
{
    [Header("Enable")]
    public bool unlocked = false; // 進化卡解鎖後設 true

    [Header("Spawn")]
    public GameObject hazardPrefab;
    public LayerMask enemyMask;

    public float spawnInterval = 1.2f;     // 多久生成一次
    public float searchRadius = 18f;       // 在玩家周圍多遠內找敵人
    public float spawnRadiusAroundEnemy = 1.2f; // 在敵人附近隨機點的半徑

    [Header("Hazard Settings")]
    public float hazardDuration = 2.2f;
    public float hazardDps = 12f;
    private Player player;

    // internal
    private float timer;
    private void Start()
    {
        player = GetComponent<Player>();
    }

    private void Update()
    {
        if (!unlocked) return;
        if (hazardPrefab == null) return;

        timer -= Time.deltaTime;
        if (timer > 0f) return;
        timer = spawnInterval;

        // 找玩家周圍的敵人
        Collider[] hits = Physics.OverlapSphere(transform.position, searchRadius, enemyMask);
        if (hits == null || hits.Length == 0) return;

        // 隨機挑一個
        Collider pick = hits[Random.Range(0, hits.Length)];
        if (pick == null) return;

        Vector3 enemyPos = pick.bounds.center;

        // 在敵人附近隨機一個平面點
        Vector2 rnd = Random.insideUnitCircle * spawnRadiusAroundEnemy;
        Vector3 spawnPos = new Vector3(enemyPos.x + rnd.x, enemyPos.y, enemyPos.z + rnd.y);

        // 讓它貼地（可選）：往下射線找地面
        if (Physics.Raycast(spawnPos + Vector3.up * 2f, Vector3.down, out var hit, 10f))
            spawnPos.y = hit.point.y + 0.02f;

        var go = Instantiate(hazardPrefab, spawnPos, Quaternion.identity);

        // 把傷害參數灌進去
        var area = go.GetComponent<HazardZoneArea>();
        if (area != null)
        {
            area.dps = hazardDps;
            area.enemyMask = enemyMask;
        }
        if (player != null && player.playerSeSound != null)
            player.playerSeSound.PlayIceHazardSound();

        Destroy(go, hazardDuration);
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, searchRadius);
    }
#endif
}
