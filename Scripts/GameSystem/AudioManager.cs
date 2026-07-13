using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 音效管理（Singleton + DontDestroyOnLoad）
/// - 自動在進入指定 Scene 播放 BGM
/// </summary>
public class AudioManager : MonoBehaviour
{
    public static AudioManager I { get; private set; }

    [Header("Scene")]
    [SerializeField] private string gameSceneName = "GameScene"; // 進入該場景自動播放 gameBgm

    [Header("BGM")]
    [SerializeField] private AudioSource bgmSource;              // BGM 音源（loop）
    [SerializeField] private AudioClip gameBgm;                  // 遊戲 BGM
    [SerializeField, Range(0f, 1f)] private float bgmVolume = 0.7f;

    [Header("SFX")]
    [SerializeField] private AudioSource sfxSource;              // SFX 音源（one-shot）
    [SerializeField, Range(0f, 1f)] private float sfxVolume = 1.0f;

    private AudioClip currentBgm;                                // 當前播放中的 BGM clip

    private void Awake()
    {
        // Singleton
        if (I != null && I != this)
        {
            Destroy(gameObject);
            return;
        }

        I = this;

        // DontDestroyOnLoad 只能對 Root GameObject 使用
        if (transform.parent != null)
            transform.SetParent(null);

        DontDestroyOnLoad(gameObject);

        EnsureAudioSources();
        SetupSources();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    /// <summary>
    /// Inspector 沒綁 AudioSource 時自理解決（建立子物件 AudioSource）。
    /// </summary>
    private void EnsureAudioSources()
    {
        if (bgmSource == null)
        {
            GameObject go = new GameObject("BGM_Source");
            go.transform.SetParent(transform);
            bgmSource = go.AddComponent<AudioSource>();
        }

        if (sfxSource == null)
        {
            GameObject go = new GameObject("SFX_Source");
            go.transform.SetParent(transform);
            sfxSource = go.AddComponent<AudioSource>();
        }
    }

    /// <summary>
    /// 統一初始化 AudioSource 的常用設定。
    /// </summary>
    private void SetupSources()
    {
        // BGM
        bgmSource.loop = true;
        bgmSource.playOnAwake = false;
        bgmSource.volume = bgmVolume;

        // SFX
        sfxSource.loop = false;
        sfxSource.playOnAwake = false;
        sfxSource.volume = sfxVolume;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // 進入 GameScene 自動播放 BGM
        if (scene.name == gameSceneName && gameBgm != null)
            PlayBGM(gameBgm);
    }

    // =========================
    // Public API
    // =========================

    /// <summary>
    /// 播放 BGM（同一首且正在播時可選擇不重播）。
    /// </summary>
    public void PlayBGM(AudioClip clip, bool restartIfSame = false)
    {
        if (clip == null || bgmSource == null) return;

        if (!restartIfSame && currentBgm == clip && bgmSource.isPlaying)
            return;

        currentBgm = clip;
        bgmSource.clip = clip;
        bgmSource.volume = bgmVolume;
        bgmSource.Play();
    }

    public void StopBGM()
    {
        currentBgm = null;

        if (bgmSource == null) return;

        bgmSource.Stop();
        bgmSource.clip = null;
    }

    /// <summary>
    /// 播放一次性音效（volumeScale 是這次播放的倍率）。
    /// </summary>
    public void PlaySFX(AudioClip clip, float volumeScale = 1f)
    {
        if (clip == null || sfxSource == null) return;

        sfxSource.volume = sfxVolume;
        sfxSource.PlayOneShot(clip, Mathf.Clamp01(volumeScale));
    }

    public void SetBgmVolume(float v)
    {
        bgmVolume = Mathf.Clamp01(v);
        if (bgmSource != null) bgmSource.volume = bgmVolume;
    }

    public void SetSfxVolume(float v)
    {
        sfxVolume = Mathf.Clamp01(v);
        if (sfxSource != null) sfxSource.volume = sfxVolume;
    }
}
