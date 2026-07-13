using UnityEngine;

public class Player_BeamReflector : MonoBehaviour
{
    [Header("Buffer")]
    public float bufferTime = 0.18f; // 你說的“幾幀緩衝”，先用秒
    private float lastPressedTime = -999f;

    // 你之後決定是 Attack 還是 Parry，就在你的玩家輸入那邊呼叫這個
    public void PressReflect()
    {
        lastPressedTime = Time.time;
    }

    // 敵人窗口內呼叫：成功就消耗一次
    public bool ConsumeReflectBuffered()
    {
        if (Time.time - lastPressedTime <= bufferTime)
        {
            lastPressedTime = -999f;
            return true;
        }
        return false;
    }
}
