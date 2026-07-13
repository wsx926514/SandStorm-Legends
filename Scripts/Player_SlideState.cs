using UnityEngine;

public class Player_SlideState : Player_GroundedState
{
    public float slideDuration = 1.5f;
    public float minSpeedFactor = 0.5f; // 結束時保留多少速度（0.5 = 一半）

    private float slideTimer;
    private Vector3 slideDir;
    private float startSpeed;

    // 碰撞相關
    private CapsuleCollider col;

    public Player_SlideState(Player player, StateMachine stateMachine, string animBoolName)
        : base(player, stateMachine, animBoolName)
    {
    }

    public override void Enter()
    {
        base.Enter();

        player.SetVelocity(player.rb.linearVelocity.x * 1.5f, 0f, player.rb.linearVelocity.z * 1.5f);
        EnableSlideCollider();
        // ====== 2. 保存進入瞬間的速度向量 ======
        Vector3 v = player.rb.linearVelocity;
        v.y = 0f;

        if (v.sqrMagnitude < 0.01f)
        {
            v = player.transform.forward * player.stats.moveSpeed;
        }

        slideDir   = v.normalized;
        startSpeed = Mathf.Max(v.magnitude, player.stats.moveSpeed);

        // 計時開始
        slideTimer = slideDuration;
    }

    public override void Update()
    {
        // ✅ 先處理 Slide Jump（不要等 base.Update，因為 SlideState 沒吃 GroundedState 的 Jump 判定）
        if (player.input.Player.Jump.WasPressedThisFrame())
        {
            // 用當下的滑行方向與當下速度做「滑鏟跳」
            float t = Mathf.Clamp01(slideTimer / slideDuration);
            float speedFactor = Mathf.Lerp(minSpeedFactor, 1f, t);
            float currentSpeed = startSpeed * speedFactor;

            player.QueueSlideJump(slideDir, currentSpeed);
            stateMachine.ChangeState(player.jumpState);
            return;
        }

        slideTimer -= Time.deltaTime;

        // 剩餘比例：1 → 0
        float tt = Mathf.Clamp01(slideTimer / slideDuration);

        // 從 1 漸漸降到 minSpeedFactor（例如 0.5）
        float sf = Mathf.Lerp(minSpeedFactor, 1f, tt);
        float curSpeed = startSpeed * sf;

        // 方向鎖定，不吃 input
        Vector3 vel = slideDir * curSpeed;
        player.SetVelocity(vel.x, player.rb.linearVelocity.y, vel.z);

        if (slideTimer <= 0f)
        {
            stateMachine.ChangeState(player.moveState);
            return;
        }
    }


    public override void Exit()
    {
        base.Exit();

        DisableSlideCollider();
    }
    public void EnableSlideCollider()
    {
        col = player.bodyCollider;
        if (col != null)
        {
            // 縮到一半高度，中心往下移 1/4 原高度
            col.height = player.defaultColHeight * 0.5f;
            col.center = player.defaultColCenter + new Vector3(0f, -player.defaultColHeight * 0.25f, 0f);
        }
    }

    public void DisableSlideCollider()
    {
        if (col != null)
        {
            col.height = player.defaultColHeight;
            col.center = player.defaultColCenter;
        }
    }


}
