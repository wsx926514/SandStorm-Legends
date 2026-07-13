using UnityEngine;

/// <summary>
/// 玩家射擊：負責根據目標生成子彈並設定初速/追尾目標。
/// </summary>
public class PlayerShoot : MonoBehaviour
{
    [Header("Refs")]
    public Transform firePoint;          // 子彈生成點
    public GameObject bulletPrefab;      // 子彈 Prefab

    [Header("Aim")]
    public float aimHeightOffset = 1.0f; // 目標沒有 Collider 時的瞄準高度偏移

    private float nextFireTime;          // 下次允許射擊的時間（Time.time）
    private Player player;              // 玩家本體（讀取 PlayerStats / 播放音效）

    private void Awake()
    {
        player = GetComponentInParent<Player>();
    }

    /// <summary>
    /// 對指定目標射擊。
    /// - consumeCooldown=true：一般射擊（吃冷卻）
    /// - consumeCooldown=false：同一輪齊射（不吃冷卻，只生成子彈）
    /// </summary>
    public bool ShootAt(Transform target, Transform overrideFirePoint = null, bool consumeCooldown = true)
    {
        if (Time.timeScale == 0f) return false;                 // 升級暫停時不射擊
        if (target == null) return false;
        if (player == null || player.stats == null) return false;

        PlayerStats stats = player.stats;

        if (consumeCooldown)
        {
            if (Time.time < nextFireTime) return false;
            nextFireTime = Time.time + stats.FireRate;
        }

        Transform fp = overrideFirePoint != null ? overrideFirePoint : firePoint;

        bool spawned = SpawnBullet(target, fp, stats);

        // 只在「真正射出一發」且「吃冷卻的那發」播放音效，避免齊射狂播
        if (spawned && consumeCooldown && player.playerSeSound != null)
            player.playerSeSound.PlayShootSound();

        return spawned;
    }

    /// <summary>
    /// 生成子彈並初始化（傷害/追尾/初速）。
    /// </summary>
    private bool SpawnBullet(Transform target, Transform fp, PlayerStats stats)
    {
        if (fp == null || bulletPrefab == null) return false;

        Vector3 aimPos = GetAimPoint(target);
        Vector3 dir = (aimPos - fp.position).normalized;

        if (dir.sqrMagnitude < 0.0001f)
            dir = fp.forward;

        GameObject bullet = Instantiate(bulletPrefab, fp.position, Quaternion.LookRotation(dir));

        // 子彈傷害初始化（如果有 BulletProjectile）
        if (bullet.TryGetComponent(out BulletProjectile proj))
            proj.Init(transform.root, stats.Damage);

        // 追尾初始化（如果有 HomingProjectile）
        if (bullet.TryGetComponent(out HomingProjectile homing))
            homing.SetTarget(target);

        // 初速（Unity 6 使用 linearVelocity）
        if (bullet.TryGetComponent(out Rigidbody rb))
        {
            rb.useGravity = false;
            rb.linearVelocity = dir * stats.bulletSpeed;
        }

        return true;
    }

    /// <summary>
    /// 取得瞄準點：優先用 Collider bounds.center，否則用 position + offset。
    /// </summary>
    private Vector3 GetAimPoint(Transform target)
    {
        Collider col = target.GetComponentInChildren<Collider>();
        if (col != null) return col.bounds.center;

        return target.position + Vector3.up * aimHeightOffset;
    }
}
