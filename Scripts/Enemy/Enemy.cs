using UnityEngine;
using UnityEngine.AI;

public class Enemy : Entity
{
    [Header("Refs")]
    public NavMeshAgent agent;            // NavMesh 移動
    public Transform target;              // 追蹤目標（玩家）
    public Enemy_Health health;           // 血量/死亡狀態

    [Header("Detection")]
    public LayerMask whatIsPlayer;        // 玩家 Layer（偵測用）
    public float sightRange = 10f;        // 視野距離
    public float attackRange = 2f;        // 攻擊距離

    [Header("Attack")]
    public float attackCooldown = 1.5f;   // 攻擊冷卻（秒）
    [HideInInspector] public float lastTimeAttacked;

    [Header("Ranged Chase (Close & Agile)")]
    public float preferredRange = 7f;     // 想停在玩家附近的距離
    public float tooCloseRange = 3.5f;    // 太近時後退距離
    public float jitterRadius = 2.0f;     // 走位偏移半徑
    public float jitterInterval = 0.6f;   // 偏移點更新間隔
    public float sampleRadius = 2.0f;     // NavMesh 取樣半徑（給 Chase 用）

    [HideInInspector] public float lastTimeBeamed;

    // ===== States =====
    public Enemy_IdleState idleState { get; private set; }
    public Enemy_ChaseState chaseState { get; private set; }
    public Enemy_AttackState attackState { get; private set; }
    public Enemy_PatrolState patrolState { get; private set; }
    public Enemy_HitState hitState { get; private set; }
    public Enemy_DeadState deadState { get; private set; }

    protected override void Awake()
    {
        base.Awake();

        if (agent == null) agent = GetComponent<NavMeshAgent>();
        if (health == null) health = GetComponent<Enemy_Health>();

        // 目標：預設找 Tag=Player（Inspector 沒拖時）
        if (target == null)
        {
            GameObject p = GameObject.FindWithTag("Player");
            target = (p != null) ? p.transform : null;
        }

        // FSM：Animator bool 名稱需對應 Animator 參數
        idleState = new Enemy_IdleState(this, stateMachine, "Idle");
        chaseState = new Enemy_ChaseState(this, stateMachine, "Move");
        attackState = new Enemy_AttackState(this, stateMachine, "Attack");
        patrolState = new Enemy_PatrolState(this, stateMachine, "Move");
        hitState = new Enemy_HitState(this, stateMachine, "Hit");
        deadState = new Enemy_DeadState(this, stateMachine, "Dead");
    }

    protected override void Start()
    {
        base.Start();

        // 射擊型敵人：把追蹤目標注入給 Shooter
        EnemyShooter shooter = GetComponent<EnemyShooter>();
        if (shooter != null) shooter.SetTarget(target);

        stateMachine.Initialize(idleState);
    }

    protected override void Update()
    {
        base.Update();

        // 死亡時切到 DeadState（只切一次，避免每幀重複）
        if (health != null && health.isDead && stateMachine.currentState != deadState)
            stateMachine.ChangeState(deadState);
    }

    /// <summary>
    /// 給外部（例如 Enemy_Health）切換狀態使用。
    /// </summary>
    public void SwitchState(EntityState newState)
    {
        if (stateMachine == null) return;
        stateMachine.ChangeState(newState);
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, sightRange);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }
#endif
}
