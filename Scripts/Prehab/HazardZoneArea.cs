using UnityEngine;
using System.Collections.Generic;

public class HazardZoneArea : MonoBehaviour
{
    [Header("Damage")]
    public float dps = 10f;
    public float tickInterval = 0.25f;
    public LayerMask enemyMask;

    private float tickTimer;
    private readonly HashSet<Collider> inside = new HashSet<Collider>();

    private void Awake()
    {
        var col = GetComponent<SphereCollider>();
        if (col != null) col.isTrigger = true;

    }

    private void OnTriggerEnter(Collider other)
    {
        if (((1 << other.gameObject.layer) & enemyMask) == 0) return;
        inside.Add(other);
    }

    private void OnTriggerExit(Collider other)
    {
        inside.Remove(other);
    }

    private void Update()
    {
        tickTimer -= Time.deltaTime;
        if (tickTimer > 0f) return;
        tickTimer = tickInterval;

        float dmg = dps * tickInterval;

        foreach (var c in inside)
        {
            if (c == null) continue;

            // Collider 可能在子物件，往上找 root
            var root = c.transform.root;

            if (root.TryGetComponent<Enemy_Health>(out var hp))
            {
                // ✅ DoT 扣血，不觸發 hitState
                hp.TakeDotDamage(dmg);
            }
        }
    }
}
