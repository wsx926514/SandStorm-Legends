using System.Collections;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class EnemyCharger : MonoBehaviour
{
    [Header("Charge Trigger")]
    public float startChargeRange = 10f;
    public float hitRange = 1.3f;

    [Header("Charge Move")]
    public float chargeDistance = 12f;
    public float chargeSpeed = 14f;
    public float chargeAcceleration = 60f;
    public float maxChargeTime = 1.2f;

    [Header("After Hit / Cooldown")]
    public float stopSecondsAfterHit = 1.2f;
    public float chargeCooldown = 2.0f;

    [Header("Hit Effect")]
    public float damage = 18f;
    public float knockback = 16f;
    public ForceMode knockbackMode = ForceMode.VelocityChange;

    [Header("Hit Detect")]
    public LayerMask playerMask;              // ✅ 設 Player Layer
    public Transform hitCheckPoint;           // ✅ 可不填，不填就用自己
    public float hitCheckRadius = 1.2f;       // ✅ 你可以用 hitRange 也行


    private Enemy enemy;
    private Enemy_Health hp;
    private NavMeshAgent agent;

    private float originalSpeed;
    private float originalAccel;

    private bool charging;
    private float chargeTimer;
    private float nextChargeTime;
    private Vector3 chargeDest;

    private bool hasHit; // ✅ 避免同一次 charge 重複命中

    private void Awake()
    {
        enemy = GetComponent<Enemy>();
        hp = GetComponent<Enemy_Health>();
        agent = GetComponent<NavMeshAgent>();

        originalSpeed = agent.speed;
        originalAccel = agent.acceleration;

        if (hitCheckPoint == null) hitCheckPoint = transform;
        if (hitCheckRadius <= 0f) hitCheckRadius = hitRange;
    }

    private void Update()
    {
        if (hp != null && hp.isDead) return;

        Transform target = (enemy != null) ? enemy.target : null;
        if (target == null) return;

        float dist = Vector3.Distance(transform.position, target.position);

        if (!charging)
        {
            if (Time.time < nextChargeTime) return;
            if (dist <= startChargeRange) BeginCharge(target);
            return;
        }

        chargeTimer -= Time.deltaTime;

        // ✅ 充能中用 OverlapSphere 判斷是否真的撞到玩家（不漏判）
        if (!hasHit && CheckHit(out Transform hitTarget))
        {
            hasHit = true;
            ApplyHit(hitTarget);
            StartCoroutine(StopAndRecover());
            return;
        }

        if (chargeTimer <= 0f || (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.2f))
        {
            EndCharge();
        }
    }

    private bool CheckHit(out Transform hitTarget)
    {
        hitTarget = null;

        var cols = Physics.OverlapSphere(hitCheckPoint.position, hitCheckRadius, playerMask, QueryTriggerInteraction.Ignore);
        if (cols == null || cols.Length == 0) return false;

        // 找到玩家根物件（或帶 IDamageable 的那個）
        hitTarget = cols[0].transform.root;
        return true;
    }

    private void BeginCharge(Transform target)
    {
        charging = true;
        hasHit = false;
        chargeTimer = maxChargeTime;

        Vector3 dir = (target.position - transform.position);
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.0001f) dir = transform.forward;
        dir.Normalize();

        chargeDest = transform.position + dir * chargeDistance;

        agent.isStopped = false;
        agent.speed = chargeSpeed;
        agent.acceleration = chargeAcceleration;
        agent.stoppingDistance = 0f;
        agent.SetDestination(chargeDest);
    }

    private void EndCharge()
    {
        charging = false;
        nextChargeTime = Time.time + chargeCooldown;

        agent.speed = originalSpeed;
        agent.acceleration = originalAccel;
    }

    private void ApplyHit(Transform hitRoot)
    {
        // ✅ 更保險：Parent 找不到就找 Children
        var dmg = hitRoot.GetComponentInParent<IDamageable>() ?? hitRoot.GetComponentInChildren<IDamageable>();
        if (dmg != null) dmg.TakeDamage(damage);

        Vector3 dir = (hitRoot.position - transform.position);
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.0001f) dir = transform.forward;
        dir.Normalize();

        var kb = hitRoot.GetComponentInParent<IKnockbackable>() ?? hitRoot.GetComponentInChildren<IKnockbackable>();
        if (kb != null)
            kb.ApplyKnockback(dir * knockback, knockbackMode);
        else
        {
            var rb = hitRoot.GetComponentInParent<Rigidbody>() ?? hitRoot.GetComponentInChildren<Rigidbody>();
            if (rb != null) rb.AddForce(dir * knockback, knockbackMode);
        }
    }

    private IEnumerator StopAndRecover()
    {
        agent.isStopped = true;
        yield return new WaitForSeconds(stopSecondsAfterHit);
        agent.isStopped = false;
        EndCharge();
    }

    private void OnDrawGizmosSelected()
    {
        if (hitCheckPoint == null) return;
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(hitCheckPoint.position, hitCheckRadius);
    }
}
