using UnityEngine;
using UnityEngine.UI;

public class EnemyHealthBarWorld : MonoBehaviour
{
    public Slider slider;
    public Vector3 offset = new Vector3(0f, 2.2f, 0f);

    private Transform followTarget;
    private Camera cam;
    private Enemy_Health hp;

    public void Bind(Enemy_Health enemyHp, Camera worldCamera)
    {
        hp = enemyHp;
        followTarget = enemyHp.transform;
        cam = worldCamera;

        hp.OnHealthChanged += HandleHP;
        HandleHP(hp.CurrentHP, hp.MaxHP);
    }

    private void OnDestroy()
    {
        if (hp != null) hp.OnHealthChanged -= HandleHP;
    }

    private void LateUpdate()
    {
        if (followTarget == null) return;

        transform.position = followTarget.position + offset;

        if (cam != null)
        {
            transform.forward = cam.transform.forward; // 面向相機
        }
    }

    private void HandleHP(float cur, float max)
    {
        if (slider == null) return;
        slider.minValue = 0f;
        slider.maxValue = Mathf.Max(1f, max);
        slider.value = Mathf.Clamp(cur, 0f, slider.maxValue);
    }
}
