using UnityEngine;
using UnityEngine.AI;

public class Enemy_ChaseState : EnemyState
{
    private float jitterTimer;
    private Vector3 currentDest;

    public Enemy_ChaseState(Enemy enemy, StateMachine stateMachine, string animBoolName)
        : base(enemy, stateMachine, animBoolName) { }

    public override void Enter()
    {
        base.Enter();
        enemy.agent.isStopped = false;
        jitterTimer = 0f;
        currentDest = enemy.transform.position;
    }

    public override void Update()
    {
        base.Update();
        if (enemy.target == null) return;

        float dist = Vector3.Distance(enemy.transform.position, enemy.target.position);

        // 超出視野 -> 回 Idle
        if (dist > enemy.sightRange)
        {
            stateMachine.ChangeState(enemy.idleState);
            return;
        }

        FaceTargetFlat();

        // 1) 太遠：靠近玩家（但不是黏臉）
        if (dist > enemy.preferredRange + 0.8f)
        {
            // 朝玩家前方一點點（讓它更「主動靠近」）
            Vector3 toEnemy = (enemy.transform.position - enemy.target.position);
            toEnemy.y = 0f;
            if (toEnemy.sqrMagnitude < 0.001f) toEnemy = enemy.transform.forward;

            Vector3 desired = enemy.target.position + toEnemy.normalized * enemy.preferredRange;
            if (TrySample(desired, out var hit))
                enemy.agent.SetDestination(hit);

            return;
        }

        // 2) 太近：後退一點
        if (dist < enemy.tooCloseRange)
        {
            Vector3 away = (enemy.transform.position - enemy.target.position);
            away.y = 0f;
            Vector3 desired = enemy.transform.position + away.normalized * (enemy.tooCloseRange - dist + 1.0f);
            if (TrySample(desired, out var hit))
                enemy.agent.SetDestination(hit);

            return;
        }

        // 3) 在舒服距離附近：靈活走位（左右偏移，不繞圈）
        jitterTimer -= Time.deltaTime;
        if (jitterTimer <= 0f || ReachedDestination())
        {
            jitterTimer = enemy.jitterInterval;

            // 以「玩家 -> 敵人」方向為基準，左右垂直方向做偏移
            Vector3 toEnemy = enemy.transform.position - enemy.target.position;
            toEnemy.y = 0f;
            if (toEnemy.sqrMagnitude < 0.001f) toEnemy = enemy.transform.forward;
            Vector3 forward = toEnemy.normalized;

            // 左右向量
            Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;

            float side = Random.Range(-enemy.jitterRadius, enemy.jitterRadius);
            float backForth = Random.Range(-0.7f, 0.7f); // 小幅前後微調

            Vector3 desired = enemy.target.position
                              + forward * (enemy.preferredRange + backForth)
                              + right * side;

            if (TrySample(desired, out var hit))
            {
                currentDest = hit;
                enemy.agent.SetDestination(currentDest);
            }
        }
    }

    private void FaceTargetFlat()
    {
        Vector3 dir = enemy.target.position - enemy.transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.001f) return;
        enemy.transform.rotation = Quaternion.LookRotation(dir);
    }

    private bool ReachedDestination()
    {
        if (!enemy.agent.hasPath) return true;
        if (enemy.agent.remainingDistance <= enemy.agent.stoppingDistance + 0.15f) return true;
        return false;
    }

    private bool TrySample(Vector3 desired, out Vector3 result)
    {
        if (NavMesh.SamplePosition(desired, out NavMeshHit hit, enemy.sampleRadius, NavMesh.AllAreas))
        {
            result = hit.position;
            return true;
        }
        result = enemy.transform.position;
        return false;
    }
}
