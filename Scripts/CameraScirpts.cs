using UnityEngine;

public class ThirdPersonCamera : MonoBehaviour
{
    [Header("基本設定")]
    public Transform target;
    public float distance = 4f;
    public float minDistance = 2f;
    public float maxDistance = 7f;

    [Header("視角旋轉")]
    public float mouseSensitivity = 3f;
    public float minPitch = -30f;
    public float maxPitch = 70f;
    public float heightOffset = 1.6f;

    [Header("鏡頭平滑")]
    public float rotationSmoothTime = 0.05f;
    public float positionSmoothTime = 0.05f;

    float yaw;
    float pitch;
    Vector3 currentVelocity;

    void Start()
    {
        if (!target)
        {
            Debug.LogWarning("ThirdPersonCamera: 請在 Inspector 指定 target（玩家）");
            enabled = false;
            return;
        }

        // 以「相機目前看向目標」的方向，初始化 yaw/pitch（方向要用 target - camera）
        Vector3 targetCenter = target.position + Vector3.up * heightOffset;
        Vector3 toTarget = targetCenter - transform.position;

        if (toTarget.sqrMagnitude > 0.001f)
        {
            distance = Mathf.Clamp(toTarget.magnitude, minDistance, maxDistance);

            Quaternion lookRot = Quaternion.LookRotation(toTarget);
            yaw = lookRot.eulerAngles.y;
            pitch = ToSignedAngle(lookRot.eulerAngles.x);
            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
        }
        else
        {
            yaw = target.eulerAngles.y;
            pitch = 10f;
            distance = Mathf.Clamp(distance, minDistance, maxDistance);
        }
    }

    void Update()
    {
        // 只在滑鼠鎖定時吃「旋轉/縮放」輸入（CursorController 會負責 lock/unlock）
        if (Cursor.lockState != CursorLockMode.Locked || !target)
            return;

        // 滾輪縮放
        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if (Mathf.Abs(scroll) > 0.0001f)
        {
            distance = Mathf.Clamp(distance - scroll * 5f, minDistance, maxDistance);
        }

        // 滑鼠旋轉
        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity;

        yaw += mouseX;
        pitch = Mathf.Clamp(pitch - mouseY, minPitch, maxPitch);
    }

    void LateUpdate()
    {
        if (!target) return;

        Vector3 targetCenter = target.position + Vector3.up * heightOffset;

        Quaternion targetRot = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 desiredPos = targetCenter - (targetRot * Vector3.forward * distance);

        transform.position = Vector3.SmoothDamp(transform.position, desiredPos, ref currentVelocity, positionSmoothTime);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 1f - Mathf.Exp(-rotationSmoothTime * Time.deltaTime));
    }

    // 0~360 -> -180~180，避免 pitch clamp 亂跳
    static float ToSignedAngle(float angle)
    {
        if (angle > 180f) angle -= 360f;
        return angle;
    }
}
