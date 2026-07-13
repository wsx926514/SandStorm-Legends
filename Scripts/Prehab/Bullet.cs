using UnityEngine;

public class Bullet : MonoBehaviour
{
    // 子彈的存活時間（防呆用，避免沒射中東西一直在場景飛）
    public float lifeTime = 3f;

    void Start()
    {
        // 確保子彈射出後，幾秒後一定會消失
        Destroy(gameObject, lifeTime);
    }

    private void OnCollisionEnter(Collision collision)
    {
        // 1. 如果撞到敵人
        if (collision.gameObject.CompareTag("Enemy"))
        {
            Debug.Log("打中敵人了！");

            // 這裡可以寫扣血邏輯，例如：
            // collision.gameObject.GetComponent<EnemyHealth>().TakeDamage(10);
        }

        // 2. 撞到任何東西（牆壁、地板、敵人）都應該銷毀子彈自己
        // 注意：是 Destroy(gameObject)，代表銷毀這個實體，而不是銷毀 Prefab
        Destroy(gameObject);
    }
}