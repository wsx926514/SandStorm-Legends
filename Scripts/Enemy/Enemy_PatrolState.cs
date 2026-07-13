using UnityEngine;
using UnityEngine.AI;

public class Enemy_PatrolState : EnemyState
{
    private Vector3 patrolPoint;
    private float patrolTimer;
    private float patrolInterval = 2.5f;
    private float patrolRadius = 6f;

    public Enemy_PatrolState(Enemy enemy, StateMachine stateMachine, string animBoolName)
        : base(enemy, stateMachine, animBoolName) { }

    public override void Enter()
    {
        base.Enter();
        enemy.agent.isStopped = false;
        patrolTimer = 0f;
        SetNewPatrolPoint();
    }

    public override void Update()
    {
        base.Update();

        // 🔴 發現玩家 → 立刻進 Chase
        if (enemy.target != null &&
            Vector3.Distance(enemy.transform.position, enemy.target.position) < enemy.sightRange)
        {
            stateMachine.ChangeState(enemy.chaseState);
            return;
        }

        patrolTimer -= Time.deltaTime;

        // 到點 or 計時到 → 換一個巡邏點
        if (patrolTimer <= 0f || ReachedDestination())
        {
            patrolTimer = patrolInterval;
            SetNewPatrolPoint();
        }
    }

    private void SetNewPatrolPoint()
    {
        Vector3 randomDir = Random.insideUnitSphere * patrolRadius;
        randomDir += enemy.transform.position;

        if (NavMesh.SamplePosition(randomDir, out NavMeshHit hit, patrolRadius, NavMesh.AllAreas))
        {
            patrolPoint = hit.position;
            enemy.agent.SetDestination(patrolPoint);
        }
    }

    private bool ReachedDestination()
    {
        if (!enemy.agent.hasPath) return true;
        if (enemy.agent.remainingDistance <= enemy.agent.stoppingDistance + 0.2f)
            return true;
        return false;
    }
}
