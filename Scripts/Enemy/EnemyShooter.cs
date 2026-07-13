using UnityEngine;

public class EnemyShooter : MonoBehaviour
{
    [Header("Refs")]
    public Transform firePoint;
    public GameObject bulletPrefab;

    [Header("Shoot")]
    public float damage = 5f;
    public float fireInterval = 1.2f;   // 射擊間隔
    public float shootRange = 18f;      // 射程

    [Header("Bullet")]
    public float bulletSpeed = 6f;
    public float bulletTurnRate = 240f;
    public float bulletLifeTime = 3f;

    [Header("Bullet Mode")]
    public bool homingBullet = true;

    [Tooltip("發射散射角(度)。遠距離直線建議設 0")]
    public float spreadDeg = 6f;

    private Transform target;
    private float cd;

    // 你如果 Enemy 本來就有 target，可以在 Start 去抓 Enemy.cs 的 target
    // 這裡先用最通用寫法：外部用 SetTarget 塞
    public void SetTarget(Transform t) => target = t;

    private void Update()
    {
        if (target == null || firePoint == null || bulletPrefab == null) return;

        float dist = Vector3.Distance(transform.position, target.position);
        if (dist > shootRange) return;

        cd -= Time.deltaTime;
        if (cd > 0f) return;
        cd = fireInterval;

        ShootOnce();
    }

    void ShootOnce()
    {
        Vector3 dir = (target.position - firePoint.position);
        dir.y = 0f;

        dir = Quaternion.Euler(0f, Random.Range(-spreadDeg, spreadDeg), 0f) * dir;

        var go = Instantiate(bulletPrefab, firePoint.position, Quaternion.LookRotation(dir.normalized));

        if (go.TryGetComponent<BulletProjectile>(out var bp))
        {
            bp.Init(transform, damage);
            bp.lifeTime = bulletLifeTime; // 順便同步壽命（可留可不留）
        }

        if (go.TryGetComponent<EnemyHomingProjectile>(out var homing))
        {
            homing.speed = bulletSpeed;
            homing.lifeTime = bulletLifeTime;
            homing.SetInitialDirection(dir);

            if (homingBullet)
            {
                homing.turnRate = bulletTurnRate;
                homing.SetTarget(target);
            }
            else
            {
                homing.turnRate = 0f;
                homing.SetTarget(null); // ✅ 直線：不設定目標
            }
        }
    }

}
