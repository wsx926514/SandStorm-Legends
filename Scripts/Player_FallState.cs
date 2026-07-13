using Unity.VisualScripting;
using UnityEngine;

public class Player_FallState : Player_AiredState
{
          

    public Player_FallState(Player player, StateMachine stateMachine, string animBoolName)
        : base(player, stateMachine, animBoolName)
    {
    }

    public override void Enter()
    {
        base.Enter();

        Vector3 v = rb.linearVelocity;
        if (v.y > 0f) v.y = 0f;   // 若還在往上就切成 0，開始落下
        player.SetVelocity(v.x, v.y, v.z);

    }

    public override void Update()
    {
        base.Update();


        if (player.groundDetected)
        {
            if (player.meshTrail != null)
                player.meshTrail.StopTrail();
            // 有方向輸入 → 直接進 Move
            if (player.moveInput.sqrMagnitude > 0.01f)
            {
                stateMachine.ChangeState(player.moveState);
            }
            else
            {
                stateMachine.ChangeState(player.idleState);
            }
            return;
        }


    }

}
