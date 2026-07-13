using UnityEngine;
using System.Collections;

public class Enemy_DeadState : EnemyState
{
    private bool started;

    public Enemy_DeadState(Enemy enemy, StateMachine stateMachine, string animBoolName)
        : base(enemy, stateMachine, animBoolName) { }

    public override void Enter()
    {
        base.Enter();

        if (started) return;
        started = true;

        // 1) 停 NavMesh
        if (enemy.agent != null)
        {
            enemy.agent.isStopped = true;
            enemy.agent.enabled = false;
        }

    
        // 3) 關掉所有碰撞（讓它穿過地面）
        DisableAllColliders(enemy.gameObject);

        // 4) 讓它真的會掉下去（原本 kinematic 的話一定要做）
        EnableFall(enemy.gameObject);

        enemy.StartCoroutine(DeathRoutine());
    }

    private void DisableAllColliders(GameObject root)
    {
        // 如果你只想關「身體碰撞」，但保留某些 collider，可以在這裡加條件篩選
        var cols = root.GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < cols.Length; i++)
            cols[i].enabled = false;

        // 如果你有用 CharacterController 也順便關
        var cc = root.GetComponentInChildren<CharacterController>(true);
        if (cc) cc.enabled = false;
    }

    private void EnableFall(GameObject root)
    {
        var rb = root.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = false;
            rb.useGravity = true;
            rb.constraints = RigidbodyConstraints.None; // 你想保持某些軸不轉可自行改
        }
        // 沒有 Rigidbody 的話就不會「自然落下」，那就用下面另一種做法（往下沉）
    }

    private IEnumerator DeathRoutine()
    {
        float fallTime = 0.35f;
        float stayTime = 2.0f;
        float rollAngle = 80f;
        float dir = 1f;

        Quaternion start = enemy.transform.rotation;
        Quaternion end = start * Quaternion.AngleAxis(rollAngle * dir, enemy.transform.forward);

        float t = 0f;
        while (t < fallTime)
        {
            t += Time.deltaTime;
            enemy.transform.rotation = Quaternion.Slerp(start, end, t / fallTime);
            yield return null;
        }

        yield return new WaitForSeconds(stayTime);
        Object.Destroy(enemy.gameObject);
    }
}
