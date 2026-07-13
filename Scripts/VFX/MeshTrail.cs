using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;   // 為了 ShadowCastingMode

public class MeshTrail : MonoBehaviour
{
    public float activeTime = 1.5f;              // 預設持續時間（也可以從外面傳）
    private bool isTrailActive;
    private bool inited = false;

    [Header("Mesh Related")]
    public float meshRefreshRate = 0.1f;
    public float meshDestroyDelay = 3f;
    public Transform positionToSpawn;

    [Header("Shader Related")]
    public Material mat;           // 殘影用材質（建議是 Unlit / 透明那種）
    public string shaderVarRef;    // Shader 內控制淡出的 float 名稱
    public float shaderVarRate = 0.1f;
    public float shaderVarRefreshRate = 0.05f;

    private SkinnedMeshRenderer[] skinnedMeshRenderers;
    private Coroutine trailCoroutine;

    private void Awake()
    {
        EnsureInit();
    }
    void Start()
    {
        // 一開始就抓好
        skinnedMeshRenderers = GetComponentsInChildren<SkinnedMeshRenderer>();

        // 如果沒指定，就用自己
        if (positionToSpawn == null)
            positionToSpawn = transform;
    }
    private void OnEnable()
    {
        // 有些人會切換模型/啟用停用，保險再抓一次
        EnsureInit();
    }

    private void EnsureInit()
    {
        if (positionToSpawn == null) positionToSpawn = transform;

        // includeInactive: true 比較保險（如果動畫/模型有時候會被 disabled）
        skinnedMeshRenderers = GetComponentsInChildren<SkinnedMeshRenderer>(true);

        inited = true;
    }

    /// <summary>
    /// 從外面呼叫：播放殘影效果
    /// - duration：持續時間（例如 dodge 動畫長度）
    /// - restart：若正在播放，是否強制重啟（滑鏟跳建議 true）
    /// </summary>
    public void PlayTrail(float duration, bool restart = false)
    {
        if (!inited || skinnedMeshRenderers == null || skinnedMeshRenderers.Length == 0)
            EnsureInit();

        if (isTrailActive)
        {
            if (!restart) return;
            StopTrail();
        }

        isTrailActive = true;
        trailCoroutine = StartCoroutine(ActivateTrail(duration));
    }

    /// <summary>
    /// 手動停止殘影（用在「落地」或你想結束的時候）
    /// </summary>
    public void StopTrail()
    {
        if (trailCoroutine != null)
        {
            StopCoroutine(trailCoroutine);
            trailCoroutine = null;
        }
        isTrailActive = false;
    }

    private IEnumerator ActivateTrail(float timeActive)
    {
        float timer = timeActive;

        while (timer > 0f)
        {
            timer -= meshRefreshRate;

            // 生成一批殘影
            SpawnOneBatch();

            yield return new WaitForSeconds(meshRefreshRate);
        }

        isTrailActive = false;
        trailCoroutine = null;
    }

    private void SpawnOneBatch()
    {
        if (skinnedMeshRenderers == null || skinnedMeshRenderers.Length == 0) return;
        if (mat == null) return; //:contentReference[oaicite:6]{index=6}

        for (int i = 0; i < skinnedMeshRenderers.Length; i++)
        {
            var smr = skinnedMeshRenderers[i];
            if (smr == null) continue;

            // ✅ 若被 LOD/動畫關掉，直接跳過避免 Bake 出空的
            if (!smr.enabled || !smr.gameObject.activeInHierarchy) continue;

            GameObject gObj = new GameObject("MeshTrailPart");

            // ✅ 关键：用 smr 自己的位置/旋轉/縮放
            gObj.transform.SetPositionAndRotation(smr.transform.position, smr.transform.rotation);
            gObj.transform.localScale = smr.transform.lossyScale;

            var mr = gObj.AddComponent<MeshRenderer>();
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;

            var mf = gObj.AddComponent<MeshFilter>();
            var mesh = new Mesh();
            smr.BakeMesh(mesh);                 //:contentReference[oaicite:7]{index=7}
            mf.mesh = mesh;

            mr.material = new Material(mat);    //:contentReference[oaicite:8]{index=8}

            Destroy(gObj, meshDestroyDelay);
        }
    }

    private IEnumerator AnimateMaterialFloat(Material matInstance, float goal, float rate, float refreshRate)
    {
        // 沒 property 直接跳過（避免報錯）
        if (string.IsNullOrEmpty(shaderVarRef) || !matInstance.HasProperty(shaderVarRef))
            yield break;

        float valueToAnimate = matInstance.GetFloat(shaderVarRef);

        while (valueToAnimate > goal)
        {
            valueToAnimate -= rate;
            matInstance.SetFloat(shaderVarRef, valueToAnimate);
            yield return new WaitForSeconds(refreshRate);
        }
    }
}
