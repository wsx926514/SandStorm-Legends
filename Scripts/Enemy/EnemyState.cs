using UnityEngine;

public class EnemyState : EntityState
{
   
    protected Enemy enemy;

    


    public EnemyState(Enemy enemy, StateMachine stateMachine, string animBoolName) : base(stateMachine, animBoolName)
    {
        this.enemy = enemy;
        anim = enemy.anim;
        rb = enemy.rb;
        //effect = player.effect; 

    }
    public override void Update()
    {
        base.Update();
        //anim.SetFloat("yVelocity", rb.linearVelocity.y);
    }


}