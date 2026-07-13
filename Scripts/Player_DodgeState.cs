using UnityEngine;

public class Player_DodgeState : Player_GroundedState
{
    Vector3 dir;
    private float dodgeTime;
    private bool prevRootMotion;

    public Player_DodgeState(Player player, StateMachine stateMachine, string animBoolName) : base(player, stateMachine, animBoolName)
    {
    }

    public override void Enter()
    {
        player.playerSeSound?.StopFootsteps();   // ✅ 進翻滾先停腳步
        player.playerSeSound?.PlayDashSound();   // dash 走 OneShot，不會被 StopFootsteps 影響
        // 先呼叫 base.Enter 以觸發動畫
        base.Enter();
        prevRootMotion = player.anim.applyRootMotion;
        player.anim.applyRootMotion = false;

        dir = dir.normalized;



        player.dodgeCoolDownTimer = player.stats.dodgeCooldown;
        dodgeTime = player.stats.dodgeDuration;

        if (player.meshTrail != null)
        {
            player.meshTrail.PlayTrail(player.stats.dodgeDuration);
        }

        // 1. 取得相機相對的輸入方向 (這是關鍵，讀取你的 WASD 相對相機的方向)
        Vector3 inputDir = player.GetCameraRelativeMoveDir();

        // 2. 判斷是否有輸入
        if (inputDir.sqrMagnitude > 0.001f)
        {
            // 有按方向鍵 -> 往輸入方向滾
            dir = inputDir;

            // ★ 重要：讓角色瞬間轉向滾動的方向
            // 因為攻擊時面向準心，如果不轉向，角色會看起來像是「側著身」往旁邊滑
            player.FaceInstantly(dir);
        }
        else
        {
            // 沒按方向鍵 -> 往角色目前面對的方向(前方)滾，或是你想改成往後滾也可以
            dir = player.facingDir;
        }

        // 3. 給予速度
        // 建議保留 y 軸速度 (重力)，只改 X 和 Z
        player.SetVelocity(dir.x * player.stats.dodgeSpeed, rb.linearVelocity.y, dir.z * player.stats.dodgeSpeed);
    }

    public override void Update()
    {
        // 這裡不需要 base.Update()，因為 base.Update 會檢查跳躍跟攻擊，
        // 我們不希望翻滾途中可以跳躍或攻擊，也不希望被切換成 RunState
        // base.Update(); 

        // 保持翻滾速度 (可選)
        // 如果你的摩擦力很大，導致翻滾一下就停住，可以在這裡持續鎖定速度：
        player.SetVelocity(dir.x * player.stats.dodgeSpeed, rb.linearVelocity.y, dir.z * player.stats.dodgeSpeed);

        dodgeTime -= Time.deltaTime;

        if (dodgeTime < 0)
        {
            // 翻滾結束，根據目前是否有輸入決定回 Move 還是 Idle
            // 這樣比較順暢，不會翻滾完滑步一下
            if (player.moveInput.sqrMagnitude > 0.001f)
                stateMachine.ChangeState(player.moveState);
            else
                stateMachine.ChangeState(player.idleState);
        }
    }

    public override void Exit()
    {
        base.Exit();
        player.anim.applyRootMotion = prevRootMotion;

        // 離開時把速度歸零，避免滑步 (看手感需求)
        player.SetVelocity(0, rb.linearVelocity.y, 0);
    }
}