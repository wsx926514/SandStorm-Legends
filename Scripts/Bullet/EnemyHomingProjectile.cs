using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class EnemyHomingProjectile : MonoBehaviour
{
    [Header("Move")]
    public float speed = 8f;        // 子彈速度
    public float turnRate = 360f;   // 追尾轉向速度（度/秒）
    public float lifeTime = 3f;     // 幾秒後自動消失

    [Header("Vertical Homing Fix")]
    [Tooltip("平常仍只在水平面追；但當高度差超過這個值，就允許往上/往下追，避免在頭上盤旋。")]
    public float verticalHomingThreshold = 0.8f;

    [Tooltip("允許追 Y 時，給一點『往下拉』的強度（越大越會往玩家身上壓）。0 表示純追目標點。")]
    public float downBias = 0.0f;

    [Tooltip("是否在高度差過大時啟用垂直追尾")]
    public bool enableVerticalHomingWhenHigh = true;

    private Rigidbody rb;
    private Transform target;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.useGravity = false;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
    }

    private void OnEnable()
    {
        CancelInvoke();
        Invoke(nameof(KillSelf), lifeTime);
    }

    public void SetTarget(Transform t) => target = t;

    public void SetInitialDirection(Vector3 dir)
    {
        // 初速維持你原本的水平射出也可以（追尾會自動修正高度）
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.0001f) dir = transform.forward;
        rb.linearVelocity = dir.normalized * speed;
    }

    private void FixedUpdate()
    {
        if (target == null) return;

        Vector3 toTarget = target.position - transform.position;

        // ✅ 關鍵：高度差小 → 仍鎖水平（避免亂飄）
        // ✅ 高度差大 → 解鎖 Y，讓子彈會往下追，不再在頭上轉圈
        if (!(enableVerticalHomingWhenHigh && Mathf.Abs(toTarget.y) > verticalHomingThreshold))
        {
            toTarget.y = 0f;
        }
        else
        {
            // 可選：讓它更願意往下壓到玩家身上（通常 0~2 之間就夠）
            if (downBias != 0f)
                toTarget.y -= downBias;
        }

        if (toTarget.sqrMagnitude < 0.0001f) return;

        Vector3 desiredDir = toTarget.normalized;

        Vector3 currentDir = rb.linearVelocity.sqrMagnitude > 0.01f
            ? rb.linearVelocity.normalized
            : transform.forward;

        float maxRadians = turnRate * Mathf.Deg2Rad * Time.fixedDeltaTime;
        Vector3 newDir = Vector3.RotateTowards(currentDir, desiredDir, maxRadians, 0f);

        rb.linearVelocity = newDir * speed;
        transform.rotation = Quaternion.LookRotation(newDir);
    }

    private void KillSelf()
    {
        Destroy(gameObject);
    }
}
