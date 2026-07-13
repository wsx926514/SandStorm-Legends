using UnityEngine;

public class BulletProjectile : MonoBehaviour
{
    [Header("Settings")]
    public float lifeTime = 3f;

    [Tooltip("由發射者注入的傷害值")]
    [SerializeField] private float damage = 1f;

    [Header("Knockback (optional)")]
    [Tooltip("0 = 不擊退。建議：敵人直線子彈用小值，自爆/衝鋒用大值(由敵人腳本處理)")]
    [SerializeField] private float knockbackForce = 0f;

    public ForceMode knockbackMode = ForceMode.VelocityChange;
    public bool knockbackHorizontalOnly = true;

    public bool destroyOnHit = true;
    public LayerMask hitMask = ~0;

    [SerializeField] private Transform owner;
    private Collider[] myColliders;

    private void Awake()
    {
        myColliders = GetComponentsInChildren<Collider>(true);
    }

    private void Start()
    {
        Destroy(gameObject, lifeTime);
    }

    // ✅ 舊版相容：你原本的呼叫不需要改
    public void Init(Transform ownerTransform, float damageAmount)
    {
        Init(ownerTransform, damageAmount, 0f);
    }

    // ✅ 新版：可選擊退
    public void Init(Transform ownerTransform, float damageAmount, float knockback)
    {
        owner = ownerTransform;
        damage = damageAmount;
        knockbackForce = Mathf.Max(0f, knockback);

        if (owner == null) return;

        var ownerColliders = owner.GetComponentsInChildren<Collider>(true);
        if (ownerColliders == null || ownerColliders.Length == 0) return;

        for (int i = 0; i < ownerColliders.Length; i++)
            for (int j = 0; j < myColliders.Length; j++)
                if (ownerColliders[i] && myColliders[j])
                    Physics.IgnoreCollision(myColliders[j], ownerColliders[i], true);
    }

    private bool IsInHitMask(Collider other)
    {
        int otherLayerMask = 1 << other.gameObject.layer;
        return (hitMask.value & otherLayerMask) != 0;
    }

    private bool IsOwnerOrOwnerChild(Collider other)
    {
        if (owner == null) return false;
        return other.transform == owner || other.transform.IsChildOf(owner);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!IsInHitMask(other)) return;
        if (IsOwnerOrOwnerChild(other)) return;

        HandleHit(other);
    }

    private void OnCollisionEnter(Collision collision)
    {
        var other = collision.collider;
        if (!IsInHitMask(other)) return;
        if (IsOwnerOrOwnerChild(other)) return;

        HandleHit(other);
    }

    private void HandleHit(Collider other)
    {
        // ✅ 找得到 parent 的情況也支援（避免 collider 在子物件）
        var dmg = other.GetComponentInParent<IDamageable>();
        if (dmg != null)
        {
            dmg.TakeDamage(damage);
        }

        // ✅ 可選擊退（優先用 IKnockbackable，沒有就退回 Rigidbody）
        if (knockbackForce > 0f)
        {
            Vector3 dir = other.transform.position - transform.position;
            if (knockbackHorizontalOnly) dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) dir = transform.forward;
            dir.Normalize();

            var kb = other.GetComponentInParent<IKnockbackable>();
            if (kb != null)
            {
                kb.ApplyKnockback(dir * knockbackForce, knockbackMode);
            }
            else
            {
                var hitRb = other.attachedRigidbody ?? other.GetComponentInParent<Rigidbody>();
                if (hitRb != null)
                    hitRb.AddForce(dir * knockbackForce, knockbackMode);
            }
        }

        if (destroyOnHit) Destroy(gameObject);
    }
}

public interface IDamageable
{
    void TakeDamage(float amount);
}
