using UnityEngine;

/// <summary>
/// Entity 共用基底：
/// - 快取 Animator / Rigidbody / Collider 等元件
/// - 共同的碰撞偵測（地面 / 牆面）
/// - 統一狀態機 Update 呼叫點
/// </summary>
public class Entity : MonoBehaviour
{
    // ===== Components =====

    public Animator anim { get; private set; }                 // Animator 快取
    public Rigidbody rb { get; private set; }                  // Rigidbody 快取
    public AudioSource audioSource { get; private set; }       // 音效播放來源
    public MeshTrail meshTrail { get; private set; }           // 殘影特效（可選）

    protected StateMachine stateMachine;                       // FSM 狀態機

    [Header("Audio Clips")]
    public AudioClip seJump;                                   // 跳躍音效（如有需要）

    // ===== Collision Detection =====
    [Tooltip("射線從腳底發射的距離，建議略大於 0.1f")]
    [Header("Collision Detection")]
    [SerializeField] private float groundCheckDistance = 0.2f; // 地面偵測距離
    [SerializeField] private float wallCheckDistance = 0.6f;   // 牆面偵測距離
    [SerializeField] private LayerMask whatIsGround;           // 地面/牆面 Layer

    /// <summary>
    /// 當前角色是否接觸地面。由 HandleCollisionDetection 每幀更新。
    /// </summary>
    public bool groundDetected { get; private set; }           // 是否在地面上
    public bool wallDetected { get; private set; }             // 前方是否有牆

    /// <summary>
    /// 當前的地面法線向量。可用於計算斜坡上的移動方向，使其平行於地面。
    /// </summary>
    public Vector3 groundNormal { get; private set; } = Vector3.up; // 地面法線（斜坡用）

    // ===== Facing / Rotation =====

    public bool rotateByVelocity = true;                       // SetVelocity 時是否自動朝向移動方向
    public Vector3 facingDir { get; protected set; } = Vector3.forward; // 目前面向（XZ 平面）

    // ===== Collider Defaults =====

    [Header("Collider")]
    public CapsuleCollider bodyCollider;                       // 主碰撞體
    [HideInInspector] public float defaultColHeight;           // 初始高度（給滑鏟等狀態復原用）
    [HideInInspector] public Vector3 defaultColCenter;         // 初始中心點（給滑鏟等狀態復原用）

    protected virtual void Awake()
    {
        anim = GetComponent<Animator>();
        rb = GetComponent<Rigidbody>();
        bodyCollider = GetComponent<CapsuleCollider>();
        audioSource = GetComponent<AudioSource>();
        meshTrail = GetComponent<MeshTrail>();

        stateMachine = new StateMachine();

        if (bodyCollider != null)
        {
            defaultColHeight = bodyCollider.height;
            defaultColCenter = bodyCollider.center;
        }
    }

    protected virtual void Start()
    {
        
    }

    protected virtual void Update()
    {
        HandleCollisionDetection();

        // 狀態可能尚未初始化（避免 Update 先跑造成 NRE）
        if (stateMachine != null && stateMachine.currentState != null)
            stateMachine.currentState.Update();
    }

    /// <summary>
    /// 修改 Rigidbody 的線性速度並根據速度方向旋轉角色。
    /// </summary>
    /// <param name="xVelocity">水平 X 速度</param>
    /// <param name="yVeloctiy">垂直 Y 速度</param>
    /// <param name="zVelocity">水平 Z 速度</param>
    public void SetVelocity(float xVelocity, float yVeloctiy, float zVelocity)
    {
        if (rb == null) return;

        Vector3 vel = new Vector3(xVelocity, yVeloctiy, zVelocity);
        rb.linearVelocity = vel;

        if (rotateByVelocity)
            RotateToMoveDirection(vel);
    }

    /// <summary>
    /// 只在 XZ 平面旋轉，讓角色面向移動方向。
    /// </summary>
    private void RotateToMoveDirection(Vector3 velocity)
    {
        Vector3 dir = new Vector3(velocity.x, 0f, velocity.z);
        if (dir.sqrMagnitude < 0.0001f) return;

        dir.Normalize();
        facingDir = dir;

        transform.rotation = Quaternion.LookRotation(dir, Vector3.up);
    }

    /// <summary>
    /// 核心方法：處理所有環境偵測邏輯。
    /// 使用 Raycast 偵測腳下地面與前方牆面。
    /// </summary>
    private void HandleCollisionDetection()
    {
        if (bodyCollider == null) return;

        Bounds b = bodyCollider.bounds;
        Vector3 center = b.center;
        Vector3 extents = b.extents;

        // ----- Ground: feet ray -----
        Vector3 feetOrigin = center + Vector3.down * (extents.y - 0.05f);

        groundDetected = Physics.Raycast(
            feetOrigin,
            Vector3.down,
            groundCheckDistance,
            whatIsGround,
            QueryTriggerInteraction.Ignore
        );

        groundNormal = Vector3.up;

        if (groundDetected)
        {
            Ray ray = new Ray(feetOrigin + Vector3.up * 0.1f, Vector3.down);
            if (Physics.Raycast(
                    ray,
                    out RaycastHit hit,
                    groundCheckDistance + 0.3f,
                    whatIsGround,
                    QueryTriggerInteraction.Ignore))
            {
                groundNormal = hit.normal;
            }
        }

        // ----- Wall: mid + low rays -----
        Vector3 wallDir = facingDir;
        wallDir.y = 0f;

        if (wallDir.sqrMagnitude < 0.0001f)
            wallDir = transform.forward;

        Vector3 wallOriginMid = center;
        Vector3 wallOriginLow = center + Vector3.down * (extents.y * 0.5f);

        bool wallHitMid = Physics.Raycast(
            wallOriginMid,
            wallDir,
            wallCheckDistance,
            whatIsGround,
            QueryTriggerInteraction.Ignore
        );

        bool wallHitLow = Physics.Raycast(
            wallOriginLow,
            wallDir,
            wallCheckDistance,
            whatIsGround,
            QueryTriggerInteraction.Ignore
        );

        wallDetected = wallHitMid || wallHitLow;
    }

    /// <summary>
    /// 立即轉向指定方向（XZ 平面）。
    /// </summary>
    public void FaceInstantly(Vector3 direction)
    {
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.0001f) return;

        direction.Normalize();
        facingDir = direction;

        transform.rotation = Quaternion.LookRotation(direction, Vector3.up);
    }

#if UNITY_EDITOR
    private void OnDrawGizmos()
    {
        if (bodyCollider == null) return;

        Bounds b = bodyCollider.bounds;
        Vector3 center = b.center;
        Vector3 extents = b.extents;

        Vector3 feetOrigin = center + Vector3.down * (extents.y - 0.05f);

        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(feetOrigin, feetOrigin + Vector3.down * groundCheckDistance);

        Vector3 wallDir = facingDir;
        wallDir.y = 0f;
        if (wallDir.sqrMagnitude < 0.0001f) wallDir = transform.forward;

        Vector3 wallOriginMid = center;
        Vector3 wallOriginLow = center + Vector3.down * (extents.y * 0.5f);

        Gizmos.color = Color.red;
        Gizmos.DrawLine(wallOriginMid, wallOriginMid + wallDir * wallCheckDistance);

        Gizmos.color = Color.magenta;
        Gizmos.DrawLine(wallOriginLow, wallOriginLow + wallDir * wallCheckDistance);
    }
#endif
}
