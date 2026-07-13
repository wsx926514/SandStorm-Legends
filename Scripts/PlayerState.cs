using UnityEngine;

/// <summary>
/// Player 狀態基底：
/// - 注入 player / rb / anim / stats 參考
/// - 共用 Animator 參數更新（速度/是否在地面等）
/// </summary>
public class PlayerState : EntityState
{
    protected Player player;          // 狀態擁有者
    protected PlayerStats stats;      // 玩家數值（可為 null）
    protected int xVelocityHash;      // Animator param hash（效能/避免拼字錯）
    protected int yVelocityHash;
    protected int isGroundHash;

    public PlayerState(Player player, StateMachine stateMachine, string animBoolName)
        : base(stateMachine, animBoolName)
    {
        this.player = player;

        // 共用元件參考（讓子類直接用 rb/anim）
        anim = player != null ? player.anim : null;
        rb = player != null ? player.rb : null;
        stats = player != null ? player.stats : null;

        // 常用 Animator 參數（若 Animator 沒有這些 param，SetFloat 會被忽略但不應該報錯）
        xVelocityHash = Animator.StringToHash("xVelocity");
        yVelocityHash = Animator.StringToHash("yVelocity");
        isGroundHash = Animator.StringToHash("isGrounded");
    }

    public override void Enter()
    {
        base.Enter();
    }

    public override void Update()
    {
        base.Update();
        UpdateAnimatorParams();
    }

    public override void Exit()
    {
        base.Exit();
    }

    /// <summary>
    /// 同步 Rigidbody 資訊到 Animator（供 BlendTree/轉場用）。
    /// </summary>
    protected virtual void UpdateAnimatorParams()
    {
        if (anim == null || rb == null) return;

        Vector3 v = rb.linearVelocity;

        // 水平速度（用 magnitude，避免左右變負數影響 BlendTree）
        Vector3 vxz = new Vector3(v.x, 0f, v.z);

        anim.SetFloat(xVelocityHash, vxz.magnitude);
        anim.SetFloat(yVelocityHash, v.y);
        anim.SetBool(isGroundHash, player != null && player.groundDetected);
    }
}
