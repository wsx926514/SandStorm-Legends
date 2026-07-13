using UnityEngine;

public class Enemy_HitState : EnemyState
{   
    private Enemy_Health enemyHealth;
    private float hitStateTimer;
    private float stateUpdateTime = 0.8f;

    public Enemy_HitState(Enemy enemy, StateMachine stateMachine, string animBoolName) : base(enemy, stateMachine, animBoolName)
    {
    }
    public override void Enter()
    {
        base.Enter();
        hitStateTimer = stateUpdateTime;
        enemy.agent.isStopped = true;
        
        
        
    }
    public override void Update()
    {
        base.Update();

        hitStateTimer -= Time.deltaTime;
        if (hitStateTimer < 0)
        {
            stateMachine.ChangeState(enemy.idleState);
        }   
    }

}
