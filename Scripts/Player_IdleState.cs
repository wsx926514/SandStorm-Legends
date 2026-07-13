using UnityEngine;

public class Player_IdleState : Player_GroundedState
{
    public Player_IdleState(Player player,StateMachine stateMachine, string statename) : base(player,stateMachine, statename)
    {
    }

    public override void Enter()
    {
        base.Enter();
        player.playerSeSound?.StopFootsteps();
        player.SetVelocity(0, rb.linearVelocity.y, 0);
    }

    public override void Update()
    {
        base.Update();
        if (stateMachine.currentState != this)
            return;

        //if (player.effect.isEmitting == true)
        //effect.Stop();

        if ((player.moveInput.x != 0 || player.moveInput.z != 0) && player.dodgeFlag == false)
        {
            stateMachine.ChangeState(player.moveState);

        }
        

        
    }
}
