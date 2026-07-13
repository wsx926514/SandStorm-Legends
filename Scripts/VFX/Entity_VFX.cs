using System.Collections;
using UnityEngine;

public class Entity_VFX : MonoBehaviour
{

    private MeshRenderer mr;
   
    [Header("OnDamageVFX")]
    [SerializeField] private Material onDamageMaterial;
    [SerializeField] private float onDamageVFXDuration = 0.2f;
    private Material originalMaterial;
    private Coroutine onDamageVFXCoroutine;

    private void Awake()
    {
        mr = GetComponent<MeshRenderer>();
        originalMaterial = mr.material;
    }

    public void PlayOnDamageVFX()
    {
        if (onDamageVFXCoroutine != null)
        { 
            StopCoroutine(onDamageVFXCoroutine);
        }
            onDamageVFXCoroutine = StartCoroutine(OnDamageVFXCoroutine());
    }
    private IEnumerator OnDamageVFXCoroutine()
    {
        mr.material = onDamageMaterial;

        yield return new WaitForSeconds(onDamageVFXDuration);

        mr.material = originalMaterial;

        onDamageVFXCoroutine = null;
    }


}
