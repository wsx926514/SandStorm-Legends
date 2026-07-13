using UnityEngine;

public class Enemy_AttackState : EnemyState
{
    public Enemy_AttackState(Enemy enemy, StateMachine stateMachine, string animBoolName)
        : base(enemy, stateMachine, animBoolName)
    {
    }

    public override void Enter()
    {
        base.Enter();
        enemy.agent.isStopped = true; // 攻擊時不移動

        // 讓怪物立刻面向玩家 (修正 NavMesh 轉向延遲)
        enemy.transform.LookAt(enemy.target);
        stateTimer = 1f;
    }

    public override void Update()
    {
        base.Update();

        // 這裡可以寫：
        // 1. 等待 stateTimer 結束 (利用 EntityState 的 stateTimer)
        // 2. 或者透過 Animation Event 觸發攻擊結束

        // 範例：簡單的計時離開
        if (stateTimer < 0) // stateTimer 在 EntityState 裡定義了
        {
            stateMachine.ChangeState(enemy.chaseState); // 攻擊完繼續追
        }
    }

    // 你可以在 Enter 設定 stateTimer，例如 attackCooldown
    // 或者如果你想配合動畫長度，可以用 Animation Event 呼叫 function 來切換狀態
}