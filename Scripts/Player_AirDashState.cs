using UnityEngine;

/// <summary>
/// 空中 Dash 狀態：
/// - 只推水平速度（y=0）
/// - 暫時關閉重力並鎖定高度（FreezePositionY）
/// - 結束後回到 Fall 或地面狀態
/// </summary>
public class Player_AirDashState : PlayerState
{
    private Vector3 dashDir;                         // Dash 方向（XZ）
    private float dashSpeed;                         // Dash 水平速度
    private float lockedY;                           // Dash 開始時的高度（用於鎖定）

    private bool prevUseGravity;                     // 還原用：原本重力設定
    private bool prevRootMotion;                     // 還原用：原本 RootMotion
    private RigidbodyConstraints prevConstraints;     // 還原用：原本 Constraints

    private const float YLockEpsilon = 0.02f;         // 高度偏差容忍值（避免每幀硬拉造成抖動）

    public Player_AirDashState(Player player, StateMachine stateMachine, string animBoolName)
        : base(player, stateMachine, animBoolName)
    {
    }

    public override void Enter()
    {
        base.Enter();

        // 決定 Dash 方向：優先用相機相對輸入，沒有輸入就用面向
        Vector3 dir = player.GetCameraRelativeMoveDir();
        if (dir.sqrMagnitude < 0.001f) dir = player.facingDir;

        dir.y = 0f;
        dashDir = dir.sqrMagnitude > 0.001f ? dir.normalized : player.transform.forward;

        // 標記本次離地已使用過 AirDash
        player.MarkAirDashUsed();

        // 暫停 RootMotion（避免動畫推位移影響速度/高度鎖）
        if (player.anim != null)
        {
            prevRootMotion = player.anim.applyRootMotion;
            player.anim.applyRootMotion = false;
        }

        // 暫停重力 + 鎖定目前高度
        prevUseGravity = rb.useGravity;
        rb.useGravity = false;

        prevConstraints = rb.constraints;
        lockedY = rb.position.y;
        rb.constraints = prevConstraints | RigidbodyConstraints.FreezePositionY;

        dashSpeed = (player.stats != null) ? player.stats.airDashSpeed : 0f;
        stateTimer = (player.stats != null) ? player.stats.airDashDuration : 0f;

        // 初始推一次水平速度
        player.SetVelocity(dashDir.x * dashSpeed, 0f, dashDir.z * dashSpeed);

        // 殘影效果
        if (player.meshTrail != null && player.stats != null)
            player.meshTrail.PlayTrail(player.stats.airDashDuration, restart: true);
    }

    public override void Update()
    {
        // 清掉空中雙擊旗標，避免 AirDash 期間又被其他空中狀態接走
        player.DodgeFlag();
        if (player.dodgeFlag) player.dodgeFlag = false;

        // 持續維持水平速度（y 固定 0）
        player.SetVelocity(dashDir.x * dashSpeed, 0f, dashDir.z * dashSpeed);

        // 只在高度真的跑掉時才拉回（FreezePositionY 理論上已足夠）
        if (Mathf.Abs(rb.position.y - lockedY) > YLockEpsilon)
            rb.position = new Vector3(rb.position.x, lockedY, rb.position.z);

        // 時間倒數（受 timeScale 影響，暫停時不會偷跑）
        stateTimer -= Time.deltaTime;

        // 落地：回到地面移動/待機
        if (player.groundDetected)
        {
            RestorePhysics();

            if (player.moveInput.sqrMagnitude > 0.01f)
                stateMachine.ChangeState(player.moveState);
            else
                stateMachine.ChangeState(player.idleState);

            return;
        }

        // 時間到：回到下落
        if (stateTimer <= 0f)
        {
            RestorePhysics();
            stateMachine.ChangeState(player.fallState);
            return;
        }

        base.Update(); // 更新 Animator 參數
    }

    public override void Exit()
    {
        base.Exit();
        RestorePhysics();
    }

    /// <summary>
    /// 還原進入 AirDash 前的物理/動畫設定。
    /// </summary>
    private void RestorePhysics()
    {
        rb.useGravity = prevUseGravity;
        rb.constraints = prevConstraints;

        if (player.anim != null)
            player.anim.applyRootMotion = prevRootMotion;
    }
}
