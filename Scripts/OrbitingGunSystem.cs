using System.Collections.Generic;
using UnityEngine;

public class OrbitingGunSystem : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private PlayerShoot shooter;
    [SerializeField] private PlayerStats stats;

    [Header("Orb Visual/Prefab")]
    public GameObject orbPrefab;
    public float orbHeight = 1.1f;
    public float radius = 1.0f;
    public float orbitSpeedDeg = 180f;
    public float followLerp = 20f;

    private readonly List<Transform> orbs = new();
    private float orbitAngle;
    private int shootIndex;

    void Awake()
    {
        if (shooter == null) shooter = GetComponentInChildren<PlayerShoot>();
        if (stats == null) stats = GetComponent<PlayerStats>();
    }

    void Start()
    {
        EnsureOrbCount(1);
    }

    void Update()
    {
        RemoveNullOrbs();

        int desired = Mathf.Max(1, stats != null ? stats.TurretCount : 1);

        // ✅ 升級後立刻生成到指定數量
        EnsureOrbCount(desired);

        TrimIfTooMany(desired);
        UpdateOrbPositions();
    }

    private void RemoveNullOrbs()
    {
        for (int i = orbs.Count - 1; i >= 0; i--)
        {
            if (orbs[i] == null) orbs.RemoveAt(i);
        }
    }

    private void UpdateOrbPositions()
    {
        if (orbs.Count <= 0) return;

        // ✅ 2) 避免 followLerp/radius 出現怪值
        float safeRadius = Mathf.Max(0f, radius);
        float safeLerp = Mathf.Max(0.01f, followLerp);

        orbitAngle += orbitSpeedDeg * Time.deltaTime;
        if (orbitAngle > 360000f) orbitAngle -= 360000f; // 避免角度變超大（保險）

        float step = 360f / Mathf.Max(1, orbs.Count);

        Vector3 center = transform.position + Vector3.up * orbHeight;

        // ✅ 3) center 若不正常直接跳過（避免 Infinity/NaN 傳到 Rigidbody）
        if (!IsFinite(center)) return;

        for (int i = 0; i < orbs.Count; i++)
        {
            Transform t = orbs[i];
            if (t == null) continue; // ✅ 避免 MissingReference

            float a = orbitAngle + step * i;
            float rad = a * Mathf.Deg2Rad;

            Vector3 offset = new Vector3(Mathf.Cos(rad), 0f, Mathf.Sin(rad)) * safeRadius;
            Vector3 targetPos = center + offset;

            if (!IsFinite(targetPos)) continue; // ✅ 避免 NaN/Infinity

            // 若 orb 上有 Rigidbody，請用 MovePosition/或保持 kinematic，這裡我們採最穩：保持 kinematic + 直接設 position
            // （在 AddOneOrb 也會把 rb 設 kinematic）
            float lerpT = 1f - Mathf.Exp(-safeLerp * Time.deltaTime);
            t.position = Vector3.Lerp(t.position, targetPos, lerpT);

            Vector3 outward = (t.position - center);
            outward.y = 0f;
            if (outward.sqrMagnitude > 0.0001f)
                t.rotation = Quaternion.LookRotation(outward.normalized, Vector3.up);
        }
        for (int i = 0; i < orbs.Count; i++)
        {
            var orb = orbs[i];
            if (orb == null) continue; // ← 避免 MissingReferenceException

            // ... update position/rotation
        }
    }

    private bool IsFinite(Vector3 v)
    {
        return !(float.IsNaN(v.x) || float.IsNaN(v.y) || float.IsNaN(v.z)
              || float.IsInfinity(v.x) || float.IsInfinity(v.y) || float.IsInfinity(v.z));
    }

    public bool TryShoot(Transform target)
    {
        RemoveNullOrbs();
        if (target == null || shooter == null) return false;
        if (orbs.Count == 0) return false;

        // ✅ 第 1 顆：吃冷卻（決定這一輪能不能射）
        var first = orbs[0];
        if (first == null) return false;

        bool fired = shooter.ShootAt(target, first, consumeCooldown: true);
        if (!fired) return false;

        // ✅ 其他顆：同一輪齊射，不再吃冷卻
        for (int i = 1; i < orbs.Count; i++)
        {
            var fp = orbs[i];
            if (fp == null) continue;
            shooter.ShootAt(target, fp, consumeCooldown: false);
        }

        return true;
    }

    private void EnsureOrbCount(int count)
    {
        while (orbs.Count < count) AddOneOrb();
    }

    private void AddOneOrb()
    {
        GameObject orb;

        if (orbPrefab == null)
        {
            orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            orb.transform.localScale = Vector3.one * 0.25f;
            orb.name = "OrbitOrb";
            var c = orb.GetComponent<Collider>();
            if (c) Destroy(c);
        }
        else
        {
            orb = Instantiate(orbPrefab);
            orb.name = "OrbitOrb";
        }

        // ✅ 4) 讓 orb 跟著 player（避免場景/父物件變動時被銷毀或漂走）
        orb.transform.SetParent(transform, worldPositionStays: true);

        // ✅ 5) 如果 prefab 不小心有 Rigidbody，強制變 kinematic，避免物理引擎介入
        if (orb.TryGetComponent<Rigidbody>(out var rb))
        {
            rb.isKinematic = true;
            rb.useGravity = false;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        orbs.Add(orb.transform);
    }

    private void TrimIfTooMany(int desired)
    {
        while (orbs.Count > desired)
        {
            Transform t = orbs[^1];
            orbs.RemoveAt(orbs.Count - 1);
            if (t != null) Destroy(t.gameObject);
        }
    }
}
