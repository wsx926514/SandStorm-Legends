using UnityEngine;

public class Player_JumpState : Player_AiredState
{
    public float jumpForwardMinSpeed = 8f;   // 起跳時最少前衝速度
    public float jumpForwardAdd = 2f;        // 額外加成（可選
    public Player_JumpState(Player player, StateMachine stateMachine, string animBoolName) : base(player, stateMachine, animBoolName)
    {
    }

    public override void Enter()
    {
        base.Enter();

       
        // 1) 如果是 SlideJump（滑鏟途中按Jump），用更遠的水平速度
        if (player.ConsumeSlideJump(out var dir, out var speed))
        {
            // ✅ 讓殘影一路跟到落地：先開很久，落地再 StopTrail
            if (player.meshTrail != null)
                player.meshTrail.PlayTrail(player.stats.slideJumpTrailTime, restart: true);

            float hSpeed = Mathf.Max(speed, player.stats.moveSpeed)
                           * player.stats.slideJumpHorizontalMultiplier;

            float ySpeed = player.stats.jumpForce
                           * player.stats.slideJumpForceMultiplier;

            player.FaceInstantly(dir);
            player.SetVelocity(dir.x * hSpeed, ySpeed, dir.z * hSpeed);
            return;
        }


        // 2) 一般 Jump：要有速度感（保底速度 + 乘數）
        Vector3 inputDir = player.GetCameraRelativeMoveDir();

        // 沒輸入時，用面向方向（或原本速度方向也行）
        Vector3 dir2 = (inputDir.sqrMagnitude > 0.001f) ? inputDir : player.facingDir;
        dir2.y = 0f;
        if (dir2.sqrMagnitude < 0.0001f) dir2 = player.transform.forward;
        dir2.Normalize();

        // 目前水平速度
        Vector3 v = rb.linearVelocity;
        v.y = 0f;
        float currentH = v.magnitude;

        // 保底：moveSpeed * factor
        float minH = player.stats.moveSpeed * player.stats.jumpMinHorizontalSpeedFactor;
        float h = Mathf.Max(currentH, minH) * player.stats.jumpHorizontalSpeedMultiplier;

        player.FaceInstantly(dir2);
        player.SetVelocity(dir2.x * h, player.stats.jumpForce, dir2.z * h);
    }

    public override void Update()
    {
        base.Update();


        // 往上跳到頂點後開始往下掉時 → 切換到 FallState
        if (rb.linearVelocity.y <= 0f)
        {
            stateMachine.ChangeState(player.fallState);
        }

    }
}
