using UnityEngine;

public class ShieldRingSpawner : MonoBehaviour
{
    [Header("Unlock")]
    public bool unlocked = false;

    [Header("Spawn")]
    public GameObject shieldPrefab;
    public float respawnDelay = 4f;              // 破掉後幾秒補新的
    public Vector3 localOffset = new Vector3(0f, 1.0f, 0f);

    private float timer;
    private Transform currentShield;

    private void Update()
    {
        if (!unlocked) return;
        if (shieldPrefab == null) return;

        // 如果盾還在，就不用做事
        if (currentShield != null) return;

        timer -= Time.deltaTime;
        if (timer > 0f) return;

        Spawn();
    }

    private void Spawn()
    {
        timer = respawnDelay;

        var go = Instantiate(shieldPrefab, transform);
        go.transform.localPosition = localOffset;
        go.transform.localRotation = Quaternion.identity;

        currentShield = go.transform;

        var player = GetComponent<Player>();
        if (player != null && player.playerSeSound != null)
            player.playerSeSound.PlayShieldSpawnSound();

        // 當護盾被 Destroy 時，Unity 會把 reference 變成 null，Update 會自動進入冷卻→補盾

    }

    /// <summary>（可選）手動打掉護盾用</summary>
    public void BreakNow()
    {
        if (currentShield != null) Destroy(currentShield.gameObject);
        currentShield = null;
        timer = respawnDelay;
    }
}
