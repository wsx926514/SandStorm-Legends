using UnityEngine;

public class Player_MoveState : Player_GroundedState
{
    public Player_MoveState(Player player, StateMachine stateMachine, string statename)
        : base(player, stateMachine, statename)
    {
    }

    public override void Enter()
    {
        base.Enter();
        player.playerSeSound?.StartFootsteps(running: false);
    }

    public override void Update()
    {
        base.Update();
        if (stateMachine.currentState != this)
            return;
        // 以相機為基準算移動方向
        Vector3 inputDir = player.GetCameraRelativeMoveDir();


        // 沒有輸入 → 回 Idle
        if (inputDir.sqrMagnitude < 0.001f)
        {
            stateMachine.ChangeState(player.idleState);
            return;
        }

        // 只用「走路速度」
        Vector3 vel = inputDir * player.stats.moveSpeed;
        vel.y = player.rb.linearVelocity.y;   // 不動 y，交給重力處理

        player.SetVelocity(vel.x, vel.y, vel.z);
    }
    public override void Exit()
    {
        base.Exit();
        player.playerSeSound?.StopFootsteps();
    }
}
