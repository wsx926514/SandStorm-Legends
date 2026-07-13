using UnityEngine;

[RequireComponent(typeof(Enemy_Health))]
public class EnemyAutoRegister : MonoBehaviour
{
    private Enemy_Health hp;

    private void Awake()
    {
        hp = GetComponent<Enemy_Health>();
    }

    private void OnEnable()
    {
        if (GameRunManager.I != null) GameRunManager.I.RegisterEnemy(hp);
    }

    private void OnDisable()
    {
        if (GameRunManager.I != null) GameRunManager.I.UnregisterEnemy(hp);
    }
}
