using UnityEngine;

public class ShieldRing : MonoBehaviour
{
    [Header("Filter")]
    public string enemyBulletLayerName = "EnemyBullet";
    private int enemyBulletLayer;

    private void Awake()
    {
        enemyBulletLayer = LayerMask.NameToLayer(enemyBulletLayerName);

        // 保險：確保 collider 是 trigger
        var col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        // 只吃敵人子彈
        if (other.gameObject.layer != enemyBulletLayer) return;

        var player = GetComponentInParent<Player>();
        if (player != null && player.playerSeSound != null)
            player.playerSeSound.PlayShieldBreakSound();

        // 摧毀子彈
        Destroy(other.gameObject);

        // 摧毀護盾（自己）
        Destroy(gameObject);
    }
}
