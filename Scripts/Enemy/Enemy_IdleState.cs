using UnityEngine;

public class Enemy_IdleState : EnemyState
{
    public Enemy_IdleState(Enemy enemy, StateMachine stateMachine, string animBoolName)
        : base(enemy, stateMachine, animBoolName)
    {
    }

    public override void Enter()
    {
        base.Enter();
        enemy.agent.isStopped = true; // 停止移動
    }

    public override void Update()
    {
        base.Update();

        // 判斷距離：如果玩家進入視線範圍
        if (enemy.target == null) return;
        if (enemy.target != null &&
            Vector3.Distance(enemy.transform.position, enemy.target.position) < enemy.sightRange)
        {
            stateMachine.ChangeState(enemy.chaseState);
            return;
        }

        // 沒看到玩家 → 進巡邏
        stateMachine.ChangeState(enemy.patrolState);

    }
}