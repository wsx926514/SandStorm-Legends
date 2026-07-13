using UnityEngine;

public class Player_RunState : Player_GroundedState
{
    public Player_RunState(Player player, StateMachine stateMachine, string animBoolName)
        : base(player, stateMachine, animBoolName)
    {
    }

    public override void Enter()
    {
        base.Enter();
        player.playerSeSound?.StartFootsteps(running: true);
    }

    public override void Update()
    {
        base.Update();

        // 如果 state 已經被切走，就不要再執行下面邏輯
        if (stateMachine.currentState != this)
            return;

        // 以相機為基準算方向
        Vector3 inputDir = player.GetCameraRelativeMoveDir();

        // 沒有輸入 → 回 Idle
        if (inputDir.sqrMagnitude < 0.001f)
        {
            stateMachine.ChangeState(player.idleState);
            return;

        }

        // ★ 用「跑步速度」移動
        Vector3 vel = inputDir * player.stats.runSpeed;
        vel.y = player.rb.linearVelocity.y;   // 不動 y，交給重力處理

        player.SetVelocity(vel.x, vel.y, vel.z);
    }
    public override void Exit()
    {
        base.Exit();
        player.playerSeSound?.StopFootsteps();
    }
}
