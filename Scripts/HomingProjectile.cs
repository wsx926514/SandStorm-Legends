using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class HomingProjectile : MonoBehaviour
{
    [Header("Target")]
    public Transform target;                 // 追蹤目標（通常是 Player）

    [Header("Homing")]
    public float turnSpeedDeg = 720f;        // 每秒轉向角速度（度）
    public float lifeTime = 5f;              // 存活時間（秒）

    [Header("Speed")]
    public float defaultSpeed = 20f;         // 初速取不到時的備用速度

    private Rigidbody rb;
    private float speed;                     // 固定追蹤速度（Start 時抓一次）

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        Destroy(gameObject, lifeTime);
    }

    public void SetTarget(Transform t) => target = t;

    private void Start()
    {
        // 以生成時的速度作為追蹤速度（避免每幀變來變去）
        speed = rb.linearVelocity.magnitude;
        if (speed <= 0.01f) speed = defaultSpeed;
    }

    private void FixedUpdate()
    {
        if (target == null) return;

        Vector3 toTarget = target.position - transform.position;
        if (toTarget.sqrMagnitude <= 0.0001f) return;

        Vector3 desiredDir = toTarget.normalized;

        // RotateTowards：限制每幀最大轉向角，避免瞬間轉 180 造成怪異抖動
        float maxRad = Mathf.Deg2Rad * turnSpeedDeg * Time.fixedDeltaTime;
        Vector3 newDir = Vector3.RotateTowards(transform.forward, desiredDir, maxRad, 0f);

        // 目標方向接近垂直時，使用安全 up 向量避免 LookRotation 退化
        Quaternion rot = SafeLookRotation(newDir);

        transform.rotation = rot;
        rb.linearVelocity = newDir * speed;
    }

    /// <summary>
    /// 避免 forward 與 up 幾乎共線時 LookRotation 不穩（例如子彈在目標正上方要往下追）。
    /// </summary>
    private static Quaternion SafeLookRotation(Vector3 forward)
    {
        // 預設用世界 up 建基底，但若 forward 太接近 up/down，改用另一組參考向量
        Vector3 upRef = Vector3.up;
        float dot = Mathf.Abs(Vector3.Dot(forward, upRef));

        if (dot > 0.98f)
            upRef = Vector3.forward;

        Vector3 right = Vector3.Cross(upRef, forward);
        if (right.sqrMagnitude <= 0.0001f)
            right = Vector3.Cross(Vector3.right, forward);

        Vector3 up = Vector3.Cross(forward, right).normalized;
        return Quaternion.LookRotation(forward, up);
    }
}
