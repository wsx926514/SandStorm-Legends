using UnityEngine;

public class EnemyShooterLinear : MonoBehaviour
{
    [Header("Refs")]
    public Transform firePoint;
    public GameObject bulletPrefab;

    [Header("Shoot")]
    public float damage = 5f;
    public float fireInterval = 1.0f;
    public float shootRange = 18f;
    public float spreadDeg = 4f;

    [Header("Bullet")]
    public float bulletSpeed = 10f;
    public float bulletLifeTime = 3f;

    [Header("Knockback (small)")]
    public float bulletKnockback = 2.0f;   // 直線子彈低力度

    private Transform target;
    private float cd;

    public void SetTarget(Transform t) => target = t;

    private void Start()
    {
        // 如果同物件有 Enemy，就自動抓 target（跟你 EnemyShooter 一樣概念）:contentReference[oaicite:16]{index=16}
        if (target == null)
        {
            var enemy = GetComponent<Enemy>();
            if (enemy != null) target = enemy.target;
        }
    }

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

    private void ShootOnce()
    {
        Vector3 dir = (target.position - firePoint.position);
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.0001f) dir = transform.forward;

        dir = Quaternion.Euler(0f, Random.Range(-spreadDeg, spreadDeg), 0f) * dir;

        var go = Instantiate(bulletPrefab, firePoint.position, Quaternion.LookRotation(dir.normalized));

        // 傷害 + 小擊退（需要你剛剛改過的 BulletProjectile）
        if (go.TryGetComponent<BulletProjectile>(out var bp))
        {
            bp.lifeTime = bulletLifeTime;
            bp.Init(transform, damage, bulletKnockback);
        }

        // 直線速度：直接給 Rigidbody
        var rb = go.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.linearVelocity = dir.normalized * bulletSpeed;
        }
    }
}
