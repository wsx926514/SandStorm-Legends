using UnityEngine;

public class Player_IceStrikeToEnemy : MonoBehaviour
{
    [Header("Unlock")]
    public bool unlocked = false;

    [Header("Targeting")]
    public float interval = 1.8f;         // 幾秒砸一次
    public float searchRadius = 16f;      // 在玩家周圍多遠內找敵人
    public LayerMask enemyMask;
    public bool pickNearest = true;       // true=最近的敵人；false=隨機一個

    [Header("Damage")]
    public float damage = 30f;

    [Header("VFX")]
    public GameObject vfxPrefab;          // 你的冰爆粒子 Prefab
    public float vfxLifeTime = 1.5f;

    private float timer;

    // NonAlloc buffer（效能比較穩）
    private readonly Collider[] buffer = new Collider[96];

    private void Update()
    {
        if (!unlocked) return;

        timer -= Time.deltaTime;
        if (timer > 0f) return;
        timer = interval;

        StrikeOneEnemy();
    }

    private void StrikeOneEnemy()
    {
        // 1) 找敵人
        int count = Physics.OverlapSphereNonAlloc(transform.position, searchRadius, buffer, enemyMask);
        if (count <= 0) return;

        Transform targetRoot = null;
        float bestDistSqr = float.MaxValue;

        if (pickNearest)
        {
            Vector3 p = transform.position;
            for (int i = 0; i < count; i++)
            {
                var c = buffer[i];
                if (c == null) continue;

                var root = c.transform.root;

                // 確保真的是敵人（有 Enemy_Health）
                if (!root.TryGetComponent<Enemy_Health>(out _)) continue;

                float d = (root.position - p).sqrMagnitude;
                if (d < bestDistSqr)
                {
                    bestDistSqr = d;
                    targetRoot = root;
                }
            }
        }
        else
        {
            // 隨機挑，但也要保證有 Enemy_Health
            // 最多嘗試幾次，避免剛好抽到不是敵人主體的 collider
            for (int tries = 0; tries < 8; tries++)
            {
                var c = buffer[Random.Range(0, count)];
                if (c == null) continue;

                var root = c.transform.root;
                if (root.TryGetComponent<Enemy_Health>(out _))
                {
                    targetRoot = root;
                    break;
                }
            }
        }

        if (targetRoot == null) return;

        // 2) 決定砸下去的位置（用 bounds.center 比 pivot 更準）
        Vector3 strikePos = targetRoot.position;
        if (targetRoot.TryGetComponent<Collider>(out var col))
            strikePos = col.bounds.center;

        // 3) 播特效
        if (vfxPrefab != null)
        {
            var vfx = Instantiate(vfxPrefab, strikePos, Quaternion.identity);
            Destroy(vfx, vfxLifeTime);
        }

        var player = GetComponent<Player>();
        if (player != null && player.playerSeSound != null)
            player.playerSeSound.PlayIceStrikeSound();

        // 4) 扣血（一次瞬間傷害）
        if (targetRoot.TryGetComponent<Enemy_Health>(out var hp))
        {
            hp.TakeDamage(damage); // 會進 hitState（太頻繁會讓怪一直硬直）
            // 如果你想「只扣血不硬直」，我可以幫你加 hp.TakeDamageNoHit(damage)
        }
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, searchRadius);
    }
#endif
}
