using UnityEngine;
using UnityEngine.AI;
using System.Collections;

[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(Enemy_Health))]
public class EnemyRareRunner : MonoBehaviour
{
    public enum Mode { Flee, Patrol }

    [Header("Ranges")]
    [Tooltip("玩家進到這距離內，就開始逃跑")]
    public float fleeTriggerDistance = 10f;

    [Tooltip("逃到這距離以上，就停下來巡邏（要大於 fleeTriggerDistance，避免抖動）")]
    public float safeDistance = 16f;

    [Header("Flee")]
    [Tooltip("逃跑時每次重新選目的地的間隔")]
    public float repathInterval = 0.2f;

    [Tooltip("逃跑時往遠離方向推進的距離（越大越敢跑遠）")]
    public float fleeStepDistance = 8f;

    [Tooltip("逃跑時加一點側向亂數，讓路線更像「躲人」")]
    public float fleeJitter = 2f;

    [Header("Patrol (when safe)")]
    [Tooltip("拉開距離後，以當下位置為中心，這半徑內小範圍巡邏")]
    public float patrolRadius = 4f;

    [Tooltip("到點後等待/換點的最短秒數")]
    public float patrolWaitMin = 0.6f;

    [Tooltip("到點後等待/換點的最長秒數")]
    public float patrolWaitMax = 1.4f;

    [Header("NavMesh")]
    public float navSampleRadius = 3f;

    [Header("Target Detect (No Enemy script needed)")]
    [Tooltip("你也可以手動拖玩家進來（但 prefab 資產不能引用場景物件，場景實例才行）")]
    public Transform targetOverride;

    [Tooltip("玩家物件的 Tag（預設 Player）")]
    public string playerTag = "Player";

    [Tooltip("偵測玩家用的 LayerMask（建議把 Player 設到 Player Layer，再在這裡勾選）")]
    public LayerMask playerMask;

    [Tooltip("每隔幾秒重新偵測一次（避免每幀掃描）")]
    public float refindInterval = 0.25f;

    [Tooltip("偵測半徑。0 代表自動用 safeDistance")]
    public float detectRadius = 0f;

    private Mode mode;
    private NavMeshAgent agent;
    private Enemy enemy;          // 可有可無（rare 不裝也 OK）
    private Enemy_Health hp;

    private Transform target;

    private float nextRepathTime;
    private Vector3 patrolCenter;
    private float nextPatrolPickTime;

    private bool deathHandled;

    // overlap cache
    private float nextFindTargetTime;
    private readonly Collider[] _hits = new Collider[16];

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        enemy = GetComponent<Enemy>();          // rare 沒裝也沒事
        hp = GetComponent<Enemy_Health>();

        agent.updateRotation = true;
        agent.autoBraking = true;
    }

    private void OnEnable()
    {
        deathHandled = false;

        if (hp != null)
            hp.OnDied += HandleDied;
    }

    private void OnDisable()
    {
        if (hp != null)
            hp.OnDied -= HandleDied;
    }

    private void Start()
    {
        // 有 Enemy 就拿它的 target（可選）
        if (target == null && enemy != null) target = enemy.target;

        EnsureTarget(true);

        mode = Mode.Patrol;
        patrolCenter = transform.position;
        nextPatrolPickTime = 0f;
    }

    private void Update()
    {
        if (hp != null && hp.isDead) return;
        if (agent == null || !agent.enabled) return;

        // 保險：避免被別處停掉後永遠不動
        if (agent.isStopped) agent.isStopped = false;

        EnsureTarget(false);
        if (target == null) return;

        float dist = Vector3.Distance(transform.position, target.position);

        if (mode == Mode.Patrol && dist <= fleeTriggerDistance)
        {
            mode = Mode.Flee;
            nextRepathTime = 0f;
        }
        else if (mode == Mode.Flee && dist >= safeDistance)
        {
            mode = Mode.Patrol;
            patrolCenter = transform.position;
            nextPatrolPickTime = 0f;
        }

        if (mode == Mode.Flee) TickFlee();
        else TickPatrol();
    }

    private void TickFlee()
    {
        if (Time.time < nextRepathTime) return;
        nextRepathTime = Time.time + repathInterval;

        Vector3 away = (transform.position - target.position);
        away.y = 0f;
        if (away.sqrMagnitude < 0.0001f) away = transform.forward;
        away.Normalize();

        Vector3 right = Vector3.Cross(Vector3.up, away).normalized;
        float j = Random.Range(-fleeJitter, fleeJitter);

        Vector3 desired = transform.position + away * fleeStepDistance + right * j;

        if (TrySampleNav(desired, out var hitPos))
            agent.SetDestination(hitPos);
        else
            agent.SetDestination(desired);
    }

    private void TickPatrol()
    {
        if (Time.time < nextPatrolPickTime) return;

        if (!agent.hasPath || agent.remainingDistance <= Mathf.Max(0.6f, agent.stoppingDistance + 0.2f))
        {
            nextPatrolPickTime = Time.time + Random.Range(patrolWaitMin, patrolWaitMax);

            Vector2 r = Random.insideUnitCircle * patrolRadius;
            Vector3 desired = patrolCenter + new Vector3(r.x, 0f, r.y);

            if (TrySampleNav(desired, out var hitPos))
                agent.SetDestination(hitPos);
            else
                agent.SetDestination(desired);
        }
    }

    private bool TrySampleNav(Vector3 p, out Vector3 hitPos)
    {
        if (NavMesh.SamplePosition(p, out var hit, navSampleRadius, NavMesh.AllAreas))
        {
            hitPos = hit.position;
            return true;
        }
        hitPos = p;
        return false;
    }

    /// <summary>
    /// 核心：不用 Enemy 腳本也能抓玩家
    /// - 先用「範圍偵測」找 playerTag 的 Collider（符合你要的行為）
    /// - 找不到再 fallback FindWithTag
    /// </summary>
    private void EnsureTarget(bool forceNow)
    {
        // override 優先
        if (targetOverride != null)
        {
            target = targetOverride;
            return;
        }

        // 目標若失效（被 destroy / inactive）就清掉
        if (target != null && !target.gameObject.activeInHierarchy)
            target = null;

        if (!forceNow && Time.time < nextFindTargetTime) return;
        nextFindTargetTime = Time.time + Mathf.Max(0.05f, refindInterval);

        float r = detectRadius > 0f ? detectRadius : safeDistance;

        // 1) OverlapSphere：範圍內直接抓玩家
        int count;
        if (playerMask.value != 0)
            count = Physics.OverlapSphereNonAlloc(transform.position, r, _hits, playerMask, QueryTriggerInteraction.Collide);
        else
            count = Physics.OverlapSphereNonAlloc(transform.position, r, _hits, ~0, QueryTriggerInteraction.Collide);

        Transform best = null;
        float bestSqr = float.PositiveInfinity;

        for (int i = 0; i < count; i++)
        {
            var c = _hits[i];
            if (c == null) continue;

            // 只認 tag
            if (!c.CompareTag(playerTag)) continue;

            float sqr = (c.transform.position - transform.position).sqrMagnitude;
            if (sqr < bestSqr)
            {
                bestSqr = sqr;
                best = c.transform;
            }
        }

        if (best != null)
        {
            target = best;
            return;
        }

        // 2) fallback FindWithTag
        var p = GameObject.FindWithTag(playerTag);
        if (p != null) target = p.transform;
    }

    private void HandleDied(Enemy_Health _)
    {
        if (deathHandled) return;
        deathHandled = true;

        enabled = false;

        if (agent != null)
        {
            agent.ResetPath();
            agent.isStopped = true;
        }

        // 有 Enemy/FSM 的 rare（可選）：走一般死亡 state
        if (enemy != null && enemy.deadState != null)
        {
            enemy.SwitchState(enemy.deadState);
            return;
        }

        StartCoroutine(DeathRoutineFallback());
    }

    private void DisableAllColliders(GameObject root)
    {
        var cols = root.GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < cols.Length; i++)
            cols[i].enabled = false;

        var cc = root.GetComponentInChildren<CharacterController>(true);
        if (cc) cc.enabled = false;
    }

    private void EnableFall(GameObject root)
    {
        var rb = root.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = false;
            rb.useGravity = true;
            rb.constraints = RigidbodyConstraints.None;
        }
    }

    private IEnumerator DeathRoutineFallback()
    {
        if (agent != null)
        {
            agent.isStopped = true;
            agent.enabled = false;
        }

        DisableAllColliders(gameObject);
        EnableFall(gameObject);

        float fallTime = 0.35f;
        float stayTime = 2.0f;
        float rollAngle = 80f;
        float dir = 1f;

        Quaternion start = transform.rotation;
        Quaternion end = start * Quaternion.AngleAxis(rollAngle * dir, transform.forward);

        float t = 0f;
        while (t < fallTime)
        {
            t += Time.deltaTime;
            transform.rotation = Quaternion.Slerp(start, end, t / fallTime);
            yield return null;
        }

        yield return new WaitForSeconds(stayTime);
        Destroy(gameObject);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, fleeTriggerDistance);

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, safeDistance);

        Gizmos.color = Color.magenta;
        float r = detectRadius > 0f ? detectRadius : safeDistance;
        Gizmos.DrawWireSphere(transform.position, r);
    }
}
