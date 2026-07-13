using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(Enemy_Health))]
public class EnemyRareDeathHandler : MonoBehaviour
{
    [Header("Optional")]
    public NavMeshAgent agent;
    public Collider[] collidersToDisable;
    public Animator animator;

    [Header("Animation Params (optional)")]
    public string deadBool = "Dead";     // 你若用 trigger 就改下面
    public string deadTrigger = "";      // 例："Dead"

    [Header("Destroy")]
    public float destroyDelay = 2.5f;

    private Enemy_Health hp;

    private void Awake()
    {
        hp = GetComponent<Enemy_Health>();
        if (agent == null) agent = GetComponent<NavMeshAgent>();
        if (animator == null) animator = GetComponentInChildren<Animator>();

        if (collidersToDisable == null || collidersToDisable.Length == 0)
            collidersToDisable = GetComponentsInChildren<Collider>();
    }

    private void OnEnable()
    {
        hp.OnDied += OnDied;
    }

    private void OnDisable()
    {
        hp.OnDied -= OnDied;
    }

    private void OnDied(Enemy_Health _)
    {
        // 停止移動
        if (agent != null)
        {
            agent.isStopped = true;
            agent.ResetPath();
        }

        // 關碰撞避免「屍體被鞭屍」
        if (collidersToDisable != null)
        {
            foreach (var c in collidersToDisable)
                if (c != null) c.enabled = false;
        }

        // 播死亡動畫（有就播）
        if (animator != null)
        {
            if (!string.IsNullOrEmpty(deadTrigger))
                animator.SetTrigger(deadTrigger);

            if (!string.IsNullOrEmpty(deadBool))
                animator.SetBool(deadBool, true);
        }

        Destroy(gameObject, destroyDelay);
    }
}
