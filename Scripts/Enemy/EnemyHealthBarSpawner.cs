using UnityEngine;

[RequireComponent(typeof(Enemy_Health))]
public class EnemyHealthBarSpawner : MonoBehaviour
{
    public EnemyHealthBarWorld healthBarPrefab;
    public Camera worldCamera;

    private Enemy_Health hp;
    private EnemyHealthBarWorld spawned;

    private void Awake()
    {
        hp = GetComponent<Enemy_Health>();
        if (worldCamera == null) worldCamera = Camera.main;
    }

    private void OnEnable()
    {
        if (healthBarPrefab == null) return;

        spawned = Instantiate(healthBarPrefab);
        spawned.Bind(hp, worldCamera);

        // 死亡就關掉 UI（避免留著）
        hp.OnDied += HandleDied;
    }

    private void OnDisable()
    {
        if (hp != null) hp.OnDied -= HandleDied;
        if (spawned != null) Destroy(spawned.gameObject);
    }

    private void HandleDied(Enemy_Health _)
    {
        if (spawned != null) Destroy(spawned.gameObject);
    }
}
