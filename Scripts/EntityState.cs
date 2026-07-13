using UnityEngine;

/// <summary>
/// FSM 狀態基底：
/// - 管理 Animator bool（進入/離開狀態）
/// - 提供 stateTimer 作為狀態內計時用途
/// </summary>
public abstract class EntityState
{
    protected StateMachine stateMachine; // 擁有者：狀態機本體
    protected string animBoolName;       // 對應 Animator 的 bool 參數名稱（用來切換狀態動畫）

    protected Animator anim;             // 由子類或 Entity 注入：Animator 參考
    protected Rigidbody rb;              // 由子類或 Entity 注入：Rigidbody 參考
    protected ParticleSystem effect;     // 由子類使用：狀態特效（可選）
    protected float stateTimer;          // 狀態計時器（秒）：Update 會自動倒數

    /// <param name="stateMachine">所屬的狀態機實例</param>
    /// <param name="animBoolName">進入該狀態時要設為 true 的 Animator 布林參數名稱</param>
    protected EntityState(StateMachine stateMachine, string animBoolName)
    {
        this.stateMachine = stateMachine;
        this.animBoolName = animBoolName;
    }

    /// <summary>
    /// 進入狀態：打開對應 Animator bool。
    /// </summary>
    public virtual void Enter()
    {
        if (anim != null && !string.IsNullOrEmpty(animBoolName))
            anim.SetBool(animBoolName, true);
    }

    /// <summary>
    /// 狀態更新：預設只做 timer 倒數（子類可 override 擴充行為）。
    /// </summary>
    public virtual void Update()
    {
        stateTimer -= Time.deltaTime;
    }

    /// <summary>
    /// 離開狀態：關閉對應 Animator bool。
    /// </summary>
    public virtual void Exit()
    {
        if (anim != null && !string.IsNullOrEmpty(animBoolName))
            anim.SetBool(animBoolName, false);
    }
}
