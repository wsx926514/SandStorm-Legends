using UnityEngine;

public class PlayerSeSound : MonoBehaviour
{
    [Header("OneShot SFX")]
    public AudioClip jumpSound;
    public AudioClip levelUpSound;
    public AudioClip shootSound;
    public AudioClip dashSound;
    public AudioClip choiceSound;
    public AudioClip damageSound;

    [Header("Skill OneShot SFX")]
    public AudioClip iceStrikeSound;     // 冰爆砸下去
    public AudioClip shieldSpawnSound;   // 護盾生成
    public AudioClip shieldBreakSound;   // 護盾破裂（擋到子彈）
    public AudioClip hazardZoneSound;   // 危險區生成

    [Header("Footstep Loop")]
    public AudioClip walkLoop;
    public AudioClip runLoop;
    public float footstepVol = 0.7f;

    [Header("AudioSources")]
    public AudioSource sfxSource;       // OneShot 用
    public AudioSource footstepSource;  // 腳步 loop 用

    void Awake()
    {
        
        var sources = GetComponents<AudioSource>();
        if (sources.Length >= 2)
        {
            if (sfxSource == null) sfxSource = sources[0];
            if (footstepSource == null) footstepSource = sources[1];
        }
        else
        {
            if (sfxSource == null) sfxSource = GetComponent<AudioSource>();
            if (footstepSource == null) footstepSource = gameObject.AddComponent<AudioSource>();
        }

        sfxSource.playOnAwake = false;
        footstepSource.playOnAwake = false;
        footstepSource.loop = true;
    }

    // ===== OneShot =====
    public void PlayJumpSound() 
    { 
        if (jumpSound) 
            sfxSource.PlayOneShot(jumpSound); 
    }
    public void PlayLevelUpSound() 
    { 
        if (levelUpSound) 
            sfxSource.PlayOneShot(levelUpSound); 
    }
    public void PlayShootSound() 
    { 
        if (shootSound) 
            sfxSource.PlayOneShot(shootSound); 
    }
    public void PlayDashSound() 
    { 
        if (dashSound) 
            sfxSource.PlayOneShot(dashSound); 
    }
    public void PlayChoiceSound() 
    { 
        if (choiceSound) 
            sfxSource.PlayOneShot(choiceSound); 
    }
    public void PlayDamageSound() 
    {
        if( damageSound) 
            sfxSource.PlayOneShot(damageSound); 
    }

    // ===== Footsteps =====
    public void StartFootsteps(bool running)
    {
        var clip = running ? runLoop : walkLoop;
        if (clip == null) return;

        footstepSource.volume = footstepVol;
        if (footstepSource.clip != clip) footstepSource.clip = clip;

        if (!footstepSource.isPlaying) footstepSource.Play();
    }

    public void StopFootsteps()
    {
        if (footstepSource.isPlaying) footstepSource.Stop();
        footstepSource.clip = null;
    }
    public void PlayShieldSpawnSound()
    {
        if (shieldSpawnSound)
            sfxSource.PlayOneShot(shieldSpawnSound);
    }

    public void PlayShieldBreakSound()
    {
        if (shieldBreakSound)
            sfxSource.PlayOneShot(shieldBreakSound);
    }
    public void PlayIceStrikeSound()
    {
        if (iceStrikeSound)
            sfxSource.PlayOneShot(iceStrikeSound);
    }
    public void PlayIceHazardSound()
    {
        if (hazardZoneSound)
            sfxSource.PlayOneShot(hazardZoneSound);
    }
}
