using UnityEngine;

public class AutoTargeting : MonoBehaviour
{
    [Header("Target Filter")]
    public LayerMask enemyLayer;
    public string enemyTag = "Enemy";      // 可不填；不想用 tag 就留空
    public bool useTagFilter = false;      // 勾了才用 tag

    [Header("Targeting")]
    public float range = 12f;

    public Transform CurrentTarget { get; private set; }

    private readonly Collider[] _buffer = new Collider[32];

    void Update()
    {
        int count = Physics.OverlapSphereNonAlloc(transform.position, range, _buffer, enemyLayer);

        Transform best = null;
        float bestSqr = float.PositiveInfinity;

        for (int i = 0; i < count; i++)
        {
            var c = _buffer[i];
            if (c == null) continue;

            // 只要 root（避免打到子物件 Collider 造成目標跳來跳去）
            Transform t = c.transform.root;

            if (useTagFilter && !string.IsNullOrEmpty(enemyTag) && !t.CompareTag(enemyTag))
                continue;

            float sqr = (t.position - transform.position).sqrMagnitude;
            if (sqr < bestSqr)
            {
                bestSqr = sqr;
                best = t;
            }
        }

        CurrentTarget = best;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, range);
    }
}
