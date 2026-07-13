using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 升級選卡 UI：顯示多張卡片按鈕，點選後回呼選到的卡。
/// </summary>
public class UpgradeChoiceUI : MonoBehaviour
{
    [Header("Refs")]
    public UpgradeManager upgradeManager;      // 用於卡片 UI 文字計算（等級/進化狀態）
    public UpgradeCardButton[] buttons;        // 卡片按鈕（通常 3 個）

    private Action<UpgradeCardSO> onPick;      // 外部傳入：點選後回呼

    private void Awake()
    {
        // 避免忘記拖引用造成 Bind 時缺 upgradeManager
        if (upgradeManager == null)
            upgradeManager = FindFirstObjectByType<UpgradeManager>();
    }

    /// <summary>
    /// 顯示選卡介面並綁定卡片資料。
    /// </summary>
    public void Show(List<UpgradeCardSO> cards, Action<UpgradeCardSO> onPickCallback)
    {
        gameObject.SetActive(true);
        CursorController.I?.SetUIOpen(true);

        onPick = onPickCallback;

        if (buttons == null || buttons.Length == 0)
            return;

        // cards 可能為 null：視為沒有可顯示的卡
        int cardCount = (cards != null) ? cards.Count : 0;

        for (int i = 0; i < buttons.Length; i++)
        {
            UpgradeCardButton btn = buttons[i];
            if (btn == null) continue;

            bool hasCard = (i < cardCount && cards[i] != null);

            btn.gameObject.SetActive(hasCard);

            if (!hasCard) continue;

            // 確保每次 Show 都能再次點選
            if (btn.button != null)
                btn.button.interactable = true;

            // 交給按鈕去綁定 UI（icon/title/desc）與 click handler
            btn.Bind(cards[i], upgradeManager, HandlePick);
        }
    }

    /// <summary>
    /// 隱藏選卡介面並清空回呼。
    /// </summary>
    public void Hide()
    {
        gameObject.SetActive(false);
        CursorController.I?.SetUIOpen(false);

        onPick = null;
    }

    private void HandlePick(UpgradeCardSO card)
    {
        if (card == null) return;

        // 防止連點重複觸發
        Action<UpgradeCardSO> cb = onPick;
        onPick = null;

        if (buttons != null)
        {
            foreach (UpgradeCardButton b in buttons)
            {
                if (b != null && b.button != null)
                    b.button.interactable = false;
            }
        }

        cb?.Invoke(card);
    }
}
