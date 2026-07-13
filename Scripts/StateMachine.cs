using UnityEngine;

/// <summary>
/// 簡單 FSM 狀態機：
/// - 管理 currentState
/// - 負責呼叫狀態的 Enter / Update / Exit
/// </summary>
public class StateMachine
{
    public EntityState currentState { get; private set; } // 目前狀態（由 Entity/Player Update 呼叫 Update）

    /// <summary>
    /// 初始化狀態機（通常在 Start 呼叫一次）。
    /// </summary>
    public void Initialize(EntityState startingState)
    {
        currentState = startingState;

        if (currentState != null)
            currentState.Enter();
        else
            Debug.LogWarning("[StateMachine] Initialize called with null startingState.");
    }

    /// <summary>
    /// 切換狀態：先 Exit 舊狀態，再 Enter 新狀態。
    /// </summary>
    public void ChangeState(EntityState newState)
    {
        if (newState == null)
        {
            Debug.LogWarning("[StateMachine] ChangeState called with null newState.");
            return;
        }

        // 避免重複切到同一個狀態造成動畫 bool 反覆閃爍
        if (ReferenceEquals(currentState, newState))
            return;

        if (currentState != null)
            currentState.Exit();

        currentState = newState;
        currentState.Enter();
    }
}
