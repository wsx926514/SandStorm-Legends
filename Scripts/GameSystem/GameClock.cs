using System;
using UnityEngine;

/// <summary>
/// 倒數計時器：提供剩餘秒數、時間變化事件、時間到事件。
/// </summary>
public class GameClock : MonoBehaviour
{
    [Header("Config")]
    [SerializeField] private float startSeconds = 300f; // 起始倒數秒數

    public float Remaining { get; private set; }        // 目前剩餘秒數（0~startSeconds）
    public float StartSeconds => startSeconds;          // 起始秒數（給外部讀取）

    public event Action<float> OnTimeChanged;           // 每次倒數更新時通知（傳剩餘秒數）
    public event Action OnTimeUp;                       // 倒數歸零時通知

    private bool isRunning = true;                      // 是否正在倒數

    private void Awake()
    {
        // 初始化剩餘時間
        Remaining = Mathf.Max(0f, startSeconds);

        // 這裡先通知一次，讓 UI 初始能同步（若外部在 Awake/OnEnable 訂閱即可接到）
        OnTimeChanged?.Invoke(Remaining);
    }

    private void Update()
    {
        // 未啟動或已結束就不更新
        if (!isRunning || Remaining <= 0f) return;

        // 推進時間
        Remaining -= Time.deltaTime;

        // 進入歸零狀態
        if (Remaining <= 0f)
        {
            Remaining = 0f;
            isRunning = false;              // 歸零後停止，避免重複觸發 TimeUp
            OnTimeChanged?.Invoke(Remaining);
            OnTimeUp?.Invoke();
            return;
        }

        // 正常倒數中
        OnTimeChanged?.Invoke(Remaining);
    }

    /// <summary>停止倒數（保留原 API 命名以避免外部腳本壞掉）</summary>
    public void StopClock() => isRunning = false;

    /// <summary>開始/繼續倒數（保留原 API 命名以避免外部腳本壞掉）</summary>
    public void StartClock() => isRunning = true;
}
