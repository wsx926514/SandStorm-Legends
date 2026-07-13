using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 地面系狀態共用邏輯：
/// - Jump / Slide / Dodge 的輸入優先序
/// - 跑步切換與地面狀態切換（Idle / Move / Run）
/// </summary>
public class Player_GroundedState : PlayerState
{
    public Player_GroundedState(Player player, StateMachine stateMachine, string animBoolName)
        : base(player, stateMachine, animBoolName)
    {
    }

    public override void Update()
    {
        base.Update();

        // Double tap 偵測：避免在 DodgeState 內重複偵測
        if (stateMachine.currentState != player.dodgeState)
            player.DodgeFlag();

        // Jump：最高優先
        if (player.input.Player.Jump.WasPressedThisFrame())
        {
            player.playerSeSound?.PlayJumpSound();
            stateMachine.ChangeState(player.jumpState);
            return;
        }

        // Slide
        if (player.input.Player.Slide.WasPressedThisFrame())
        {
            stateMachine.ChangeState(player.slideState);
            return;
        }

        // Dodge：需要 cooldown
        if (player.dodgeFlag &&
            stateMachine.currentState != player.dodgeState &&
            player.CanDodge())
        {
            player.dodgeFlag = false; // 消耗雙擊旗標
            stateMachine.ChangeState(player.dodgeState);
            return;
        }

        // 冷卻中就丟掉本次雙擊（避免旗標卡住）
        if (player.dodgeFlag && !player.CanDodge())
            player.dodgeFlag = false;

        // 跑步切換（Shift toggle）
        player.UpdateRunToggle();

        // 地面狀態切換（Run / Move / Idle）
        bool hasMoveInput = player.moveInput.sqrMagnitude > 0.001f;

        if (player.isRunning && hasMoveInput &&
            stateMachine.currentState != player.runState &&
            stateMachine.currentState != player.dodgeState)
        {
            stateMachine.ChangeState(player.runState);
            return;
        }

        if (!player.isRunning && stateMachine.currentState == player.runState)
        {
            stateMachine.ChangeState(hasMoveInput ? player.moveState : player.idleState);
        }
    }
}
