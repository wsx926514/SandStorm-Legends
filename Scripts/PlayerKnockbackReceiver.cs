using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class PlayerKnockbackReceiver : MonoBehaviour, IKnockbackable
{
    public bool horizontalOnly = true;

    private Rigidbody rb;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    public void ApplyKnockback(Vector3 force, ForceMode mode)
    {
        if (horizontalOnly) force.y = 0f;
        rb.AddForce(force, mode);
    }
}
