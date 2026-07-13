using UnityEngine;
using UnityEngine.InputSystem;

public class Player : Entity
{
    // =========================
    // Input / States
    // =========================

    public PlayerInputSet input { get; private set; }     // Input System actions

    public Player_IdleState idleState { get; private set; }
    public Player_MoveState moveState { get; private set; }
    public Player_RunState runState { get; private set; }
    public Player_JumpState jumpState { get; private set; }
    public Player_FallState fallState { get; private set; }
    public Player_DodgeState dodgeState { get; private set; }
    public Player_SlideState slideState { get; private set; }
    public Player_AirDashState airDashState { get; private set; }
    public Player_DeadState deadState { get; private set; }

    // =========================
    // Refs
    // =========================

    public PlayerStats stats { get; private set; }        // 數值系統（升級/解鎖判斷）
    public AudioManager audioManager;                     // 音效管理（若外部需要）
    public PlayerSeSound playerSeSound;                   // 玩家 SE（升級/選卡等）

    private PlayerShoot shooter;                          // 射擊系統（可能在子物件）
    private OrbitingGunSystem orbitGun;                   // 環繞砲台系統
    private AutoTargeting autoTarget;                     // 自動鎖定目標

    // =========================
    // Runtime Flags
    // =========================

    public bool isRunning = false;                        // Shift 切換跑/走（給狀態讀）

    public bool IsDead { get; private set; } = false;     // 死亡狀態旗標（外部可讀）
    public void SetDead(bool dead) => IsDead = dead;      // DeadState 可用來設定

    public Vector3 moveInput { get; private set; }        // 輸入向量（通常 x/z）

    // =========================
    // Death / Scene
    // =========================

    [Header("Death")]
    public string gameOverSceneName = "GameOver";         // GameOver Scene 名稱
    public float deathToGameOverDelay = 1.5f;             // 死亡後延遲切場秒數

    // =========================
    // Dodge (Double Tap)
    // =========================

    [Header("Dodge")]
    [SerializeField] private float doubleTapThreshold = 0.25f; // 雙擊判定時間窗（秒）

    private float lastTapTime = 0f;                       // 上次按下時間（Time.time）
    private KeyCode lastTapKey = KeyCode.None;            // 上次按下的按鍵
    public bool dodgeFlag = false;                        // 雙擊觸發旗標（給狀態消耗用）

    public float dodgeCoolDownTimer;                      // 閃避冷卻計時器（秒）

    // =========================
    // Camera Relative Move
    // =========================

    public Transform cameraTransform;                     // 用於相機相對移動方向

    // =========================
    // Attack / Target
    // =========================

    [Header("Attack")]
    public LayerMask enemyLayer;                          // 目標層（保留，可能給射線/鎖定用）
    public float aimMaxDistance = 50f;                    // 射線最大距離（保留）

    // =========================
    // Slide Jump Buffer
    // =========================

    private bool pendingSlideJump;                        // 是否有待執行的滑鏟跳
    private Vector3 pendingSlideJumpDir;                  // 滑鏟跳方向（XZ）
    private float pendingSlideJumpSpeed;                  // 滑鏟跳水平速度
    private float lastSlideTime;                          // 上次滑鏟時間（Time.time）

    // =========================
    // Air Dash
    // =========================

    private bool airDashUsed = false;                     // 本次離地是否已用過空中 Dash
    public void MarkAirDashUsed() => airDashUsed = true;   // AirDashState 成功後呼叫

    protected override void Awake()
    {
        base.Awake();

        // Input actions
        input = new PlayerInputSet();

        // Components
        orbitGun = GetComponentInChildren<OrbitingGunSystem>();
        autoTarget = GetComponent<AutoTargeting>();
        shooter = GetComponentInChildren<PlayerShoot>();
        stats = GetComponent<PlayerStats>();
        playerSeSound = GetComponent<PlayerSeSound>();

        // FSM states
        idleState = new Player_IdleState(this, stateMachine, "idle");
        moveState = new Player_MoveState(this, stateMachine, "move");
        runState = new Player_RunState(this, stateMachine, "run");
        jumpState = new Player_JumpState(this, stateMachine, "jump");
        fallState = new Player_FallState(this, stateMachine, "jump");
        dodgeState = new Player_DodgeState(this, stateMachine, "dodge");
        slideState = new Player_SlideState(this, stateMachine, "slide");
        airDashState = new Player_AirDashState(this, stateMachine, "jump");
        deadState = new Player_DeadState(this, stateMachine, "dead", gameOverSceneName, deathToGameOverDelay);
    }

    protected override void Start()
    {
        base.Start();
        stateMachine.Initialize(idleState);
    }

    private void OnEnable()
    {
        // 防呆：避免極少數 enable/disable 流程 input 還沒建好
        if (input == null) input = new PlayerInputSet();

        input.Player.Movement.performed += OnMovePerformed;
        input.Player.Movement.canceled += OnMoveCanceled;

        input.Enable();
    }

    private void OnDisable()
    {
        if (input != null)
        {
            input.Player.Movement.performed -= OnMovePerformed;
            input.Player.Movement.canceled -= OnMoveCanceled;
            input.Disable();
        }

#if UNITY_EDITOR
        Debug.Log("Player OnDisable: input disabled");
#endif
    }

    protected override void Update()
    {
        // 讓 FSM 在死亡狀態也能跑（DeadState 需要 Update 才能處理延遲/切場）
        base.Update();

        // 死亡後只擋一般邏輯（鎖定/射擊/冷卻刷新等）
        if (IsDead) return;

        // 落地後重置空中 Dash 使用狀態
        if (groundDetected) airDashUsed = false;

        // 閃避冷卻倒數
        if (dodgeCoolDownTimer > 0f)
            dodgeCoolDownTimer -= Time.deltaTime;

        // 自動鎖定 + 環繞砲台射擊
        if (autoTarget != null && autoTarget.CurrentTarget != null && orbitGun != null)
        {
            bool hasMoveInput = moveInput.sqrMagnitude > 0.0001f;

            // 沒有移動輸入時才允許自動轉向（避免一直被鎖面向目標）
            if (!hasMoveInput)
            {
                Vector3 dir = autoTarget.CurrentTarget.position - transform.position;
                dir.y = 0f;

                if (dir.sqrMagnitude > 0.001f)
                    FaceInstantly(dir);
            }

            if (anim != null) anim.SetBool("isShooting", true);
            orbitGun.TryShoot(autoTarget.CurrentTarget);
        }
        else
        {
            if (anim != null) anim.SetBool("isShooting", false);
        }
    }

    // =========================
    // Input Callbacks
    // =========================

    private void OnMovePerformed(InputAction.CallbackContext ctx)
    {
        moveInput = ctx.ReadValue<Vector3>();
    }

    private void OnMoveCanceled(InputAction.CallbackContext ctx)
    {
        moveInput = Vector3.zero;
    }

    // =========================
    // Utility
    // =========================

    /// <summary>
    /// 相機相對移動方向（只計算水平面）。
    /// </summary>
    public Vector3 GetCameraRelativeMoveDir()
    {
        if (moveInput.sqrMagnitude < 0.0001f) return Vector3.zero;
        if (cameraTransform == null) return new Vector3(moveInput.x, 0f, moveInput.z);

        Vector3 camForward = cameraTransform.forward;
        camForward.y = 0f;
        camForward.Normalize();

        Vector3 camRight = cameraTransform.right;
        camRight.y = 0f;
        camRight.Normalize();

        Vector3 dir = camForward * moveInput.z + camRight * moveInput.x;

        if (dir.sqrMagnitude > 1f)
            dir.Normalize();

        return dir;
    }

    /// <summary>
    /// 雙擊方向鍵判定（把 dodgeFlag 設為 true，由 DodgeState 消耗）。
    /// </summary>
    public void DodgeFlag()
    {
        CheckDoubleTap(KeyCode.W);
        CheckDoubleTap(KeyCode.A);
        CheckDoubleTap(KeyCode.S);
        CheckDoubleTap(KeyCode.D);
    }

    private void CheckDoubleTap(KeyCode key)
    {
        if (!Input.GetKeyDown(key)) return;

        if (lastTapKey == key && Time.time - lastTapTime <= doubleTapThreshold)
            dodgeFlag = true;

        lastTapKey = key;
        lastTapTime = Time.time;
    }

    /// <summary>
    /// Shift 切換跑/走（由狀態讀 isRunning）。
    /// </summary>
    public void UpdateRunToggle()
    {
        if (Input.GetKeyDown(KeyCode.LeftShift))
            isRunning = !isRunning;
    }

    public bool CanDodge() => dodgeCoolDownTimer <= 0f;

    // =========================
    // Slide Jump Buffer
    // =========================

    /// <summary>
    /// 緩存滑鏟跳參數（由 SlideState 在適當時機呼叫）。
    /// </summary>
    public void QueueSlideJump(Vector3 dir, float speed)
    {
        dir.y = 0f;

        if (dir.sqrMagnitude < 0.0001f)
            dir = facingDir;

        pendingSlideJump = true;
        pendingSlideJumpDir = dir.normalized;
        pendingSlideJumpSpeed = Mathf.Max(0f, speed);
    }

    public void SetLastSlideTime() => lastSlideTime = Time.time;

    public bool WasRecentlySliding() => Time.time - lastSlideTime < 0.1f;

    /// <summary>
    /// 取出一次滑鏟跳資料（取出即消耗）。
    /// </summary>
    public bool ConsumeSlideJump(out Vector3 dir, out float speed)
    {
        if (pendingSlideJump)
        {
            pendingSlideJump = false;
            dir = pendingSlideJumpDir;
            speed = pendingSlideJumpSpeed;
            return true;
        }

        dir = Vector3.zero;
        speed = 0f;
        return false;
    }

    // =========================
    // Life / Death
    // =========================

    public void Die()
    {
        if (IsDead) return;
        stateMachine.ChangeState(deadState);
    }

    /// <summary>
    /// 空中 Dash 解鎖 + 本次離地未使用 + 目前確實在空中。
    /// </summary>
    public bool CanAirDash()
    {
        if (stats == null) return false;
        if (!stats.airDashUnlocked) return false;
        if (airDashUsed) return false;

        // 起跳瞬間 groundDetected 可能仍為 true，用 y 速度做保險
        bool isAir = !groundDetected || rb.linearVelocity.y > 0.05f;
        return isAir;
    }
}
