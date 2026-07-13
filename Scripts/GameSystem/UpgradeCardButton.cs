using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 升級卡 UI 按鈕：負責把 UpgradeCardSO 資料綁到 UI（圖示/標題/描述）
/// 並在點擊時回呼選到的卡片。
/// </summary>
public class UpgradeCardButton : MonoBehaviour
{
    // ===== Inspector Refs =====

    [Header("UI Refs")]
    public Button button;        // 點擊按鈕本體
    public Image icon;           // 卡片圖示
    public TMP_Text titleText;   // 卡片標題文字
    public TMP_Text descText;    // 卡片描述文字

    // ===== Runtime Cache =====

    private UpgradeCardSO card;                 // 目前綁定的卡片資料
    private Action<UpgradeCardSO> onClick;      // 外部傳入：點擊後要做的事（回傳卡片）

    /// <summary>
    /// 綁定一張卡片到 UI，並設定點擊事件。
    /// </summary>
    /// <param name="c">要顯示的卡片資料</param>
    /// <param name="mgr">UpgradeManager（用來生成 UI 文字：等級/進化狀態等）</param>
    /// <param name="click">點擊回呼（回傳被點的卡片）</param>
    public void Bind(UpgradeCardSO c, UpgradeManager mgr, Action<UpgradeCardSO> click)
    {
        // Cache runtime data
        card = c;
        onClick = click;

        // ----- Render UI -----
        if (icon != null)
            icon.sprite = c != null ? c.icon : null;

        if (titleText != null)
            titleText.text = (mgr != null && c != null) ? mgr.GetCardTitleForUI(c) : (c != null ? c.displayName : string.Empty);

        if (descText != null)
            descText.text = (mgr != null && c != null) ? mgr.GetCardDescForUI(c) : (c != null ? c.description : string.Empty);

        // ----- Bind click event -----
        if (button == null) return;

        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(() =>
        {
            // 用快取的 card，避免外部 cards list 被換掉造成取錯
            onClick?.Invoke(card);
        });
    }
}
