using UnityEngine;

public class CursorController : MonoBehaviour
{
    public static CursorController I { get; private set; }

    [Header("Alt Behavior")]
    [Tooltip("true = 按一下 Alt 切換顯示/隱藏；false = 按住 Alt 才顯示")]
    public bool altToggleMode = true;

    public KeyCode altKey = KeyCode.LeftAlt;

    private bool uiOpen = false;
    private bool altOverride = false;

    public bool IsCursorFree => uiOpen || altOverride;

    private void Awake()
    {
        if (I != null && I != this) { Destroy(gameObject); return; }
        I = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        Apply();
    }

    private void Update()
    {
        if (altToggleMode)
        {
            if (Input.GetKeyDown(altKey))
            {
                altOverride = !altOverride;
                Apply();
            }
        }
        else
        {
            bool hold = Input.GetKey(altKey);
            if (hold != altOverride)
            {
                altOverride = hold;
                Apply();
            }
        }
    }

    public void SetUIOpen(bool open)
    {
        uiOpen = open;
        Apply();
    }

    private void Apply()
    {
        bool free = IsCursorFree;
        Cursor.visible = free;
        Cursor.lockState = free ? CursorLockMode.None : CursorLockMode.Locked;
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        // 回到遊戲視窗時，保持一致（避免滑鼠狀態亂掉）
        Apply();
    }
}
