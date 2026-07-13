using UnityEngine;

/// <summary>
/// 空中狀態共用邏輯：
/// 處理玩家在非地面狀態下的移動、二段跳/衝刺判定以及貼牆滑落表現。
/// </summary>
public class Player_AiredState : PlayerState
{
    [Header("Air Control")]
    public float airAccel = 25f;                 // 空中水平加速度（越大越跟手）
    public float forwardAirBoostAccel = 12f;     // 額外前推加速度（類似衝刺跳感）
    public float forwardAirBoostMax = 14f;       // 空中水平移動的最大速限，防止加速無限疊加



    /// <param name="player">玩家主體參考</param>
    /// <param name="stateMachine">狀態機實例</param>
    /// <param name="animBoolName">對應的動畫參數名稱</param>
    public Player_AiredState(Player player, StateMachine stateMachine, string animBoolName)
        : base(player, stateMachine, animBoolName)
    {
    }

    /// <summary>
    /// 每幀執行：優先判定狀態切換（AirDash），隨後處理物理位移補償。
    /// </summary>
    public override void Update()
    {
        base.Update();

        // 空中雙擊：若已解鎖且本次離地未用過，切到 AirDash
        player.DodgeFlag();

        if (player.dodgeFlag && player.CanAirDash())
        {
            player.dodgeFlag = false; // 消耗觸發
            stateMachine.ChangeState(player.airDashState);
            return;
        }

        if (player.stats == null) return;

        ApplyAirControl();
        ApplyWallSlideIfNeeded();

        // 落地時關閉殘影（避免效果殘留）
        if (player.groundDetected && player.meshTrail != null)
            player.meshTrail.StopTrail();
    }

    /// <summary>
    /// 空中移動邏輯：
    /// 1. 使用 MoveTowards 讓當前速度平滑趨向輸入方向（保留部分物理慣性）。
    /// 2. 疊加額外的 Boost 加速度以增強空中靈活度。
    /// 3. 最後對 XZ 平面速度進行 Clamp 限制。
    /// </summary>
    private void ApplyAirControl()
    {
        if (player.moveInput.sqrMagnitude <= 0.001f) return;

        Vector3 moveDir = player.GetCameraRelativeMoveDir();
        if (moveDir.sqrMagnitude <= 0.0001f) return;

        Vector3 currentXZ = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);

        float targetSpeed = player.stats.MoveSpeed * player.stats.inAirMoveMultiplier;
        Vector3 targetXZ = moveDir * targetSpeed;

        // 用加速度逼近目標速度（不直接覆蓋，避免空中突然轉向太硬）
        Vector3 newXZ = Vector3.MoveTowards(currentXZ, targetXZ, airAccel * Time.deltaTime);

        // 額外前推：讓空中移動更有衝刺感，但限制上限避免爆表
        Vector3 boost = moveDir.normalized * (forwardAirBoostAccel * Time.deltaTime);
        Vector3 boostedXZ = new Vector3(newXZ.x, 0f, newXZ.z) + boost;

        if (forwardAirBoostMax > 0f && boostedXZ.magnitude > forwardAirBoostMax)
            boostedXZ = boostedXZ.normalized * forwardAirBoostMax;

        player.SetVelocity(boostedXZ.x, rb.linearVelocity.y, boostedXZ.z);
    }

    /// <summary>
    /// 牆面互動：當角色在空中接觸牆體時，將其水平動量歸零並限制下墜速度。
    /// </summary>
    private void ApplyWallSlideIfNeeded()
    {
        if (player.groundDetected) return;
        if (!player.wallDetected) return;

        Vector3 v = rb.linearVelocity;

        // 避免一直「擠牆」造成抖動或卡住
        v.x = 0f;
        v.z = 0f;

        // 限制往下速度到 wallSlideSpeed（例如 -1.5）
        float slideY = player.stats.wallSlideSpeed;
        if (v.y < slideY) v.y = slideY;

        player.SetVelocity(v.x, v.y, v.z);
    }
}
