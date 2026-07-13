using UnityEngine;
using UnityEngine.SceneManagement;

public class Player_DeadState : PlayerState
{
    private readonly string gameOverSceneName;
    private readonly float minDelayToGameOver;

    private bool hasEnded;

    // Rigidbody 原狀態
    private bool prevIsKinematic;
    private bool prevUseGravity;
    private RigidbodyConstraints prevConstraints;

    // Animator 等動畫播完用
    private Animator animator;
    private AnimatorUpdateMode prevAnimUpdateMode;
    private string enterClipName;
    private bool deathClipDetected;
    private float stateTimer; // 用 unscaled 倒數

    // 小緩衝，避免剛好播完那一幀沒抓到
    private const float END_BUFFER = 0.08f;
    private const float MIN_DELAY = 0.1f;

    public Player_DeadState(
        Player player,
        StateMachine stateMachine,
        string animBoolName,
        string gameOverSceneName,
        float delayToGameOver
    ) : base(player, stateMachine, animBoolName)
    {
        this.gameOverSceneName = gameOverSceneName;
        this.minDelayToGameOver = Mathf.Max(MIN_DELAY, delayToGameOver);
    }

    public override void Enter()
    {
        base.Enter();

        hasEnded = false;
        deathClipDetected = false;

        player.SetDead(true);

        // 禁止輸入
        if (player.input != null) player.input.Disable();

        // 屍體不再被推動（不會被鞭屍）
        if (rb != null)
        {
            prevIsKinematic = rb.isKinematic;
            prevUseGravity = rb.useGravity;
            prevConstraints = rb.constraints;

            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;

            rb.isKinematic = true;
            rb.useGravity = false;
            rb.constraints = RigidbodyConstraints.FreezeAll;
        }

        // 取得 Animator（用 GetComponent 方式，避免你 Player 欄位名不同）
        animator = player != null ? player.GetComponentInChildren<Animator>() : null;

        // 記錄進入當下的 clip 名稱（通常還在上一個狀態）
        enterClipName = "";
        if (animator != null)
        {
            prevAnimUpdateMode = animator.updateMode;
            animator.updateMode = AnimatorUpdateMode.UnscaledTime;

            var clips = animator.GetCurrentAnimatorClipInfo(0);
            if (clips != null && clips.Length > 0 && clips[0].clip != null)
                enterClipName = clips[0].clip.name;
        }

        // 先給一個「保底」：至少等 minDelayToGameOver 秒
        stateTimer = minDelayToGameOver;
    }

    public override void Update()
    {
        if (hasEnded) return;

        float dt = Time.unscaledDeltaTime;

        // 1) 先嘗試：抓到死亡 clip 後，用 clip 長度來延長等待（確保播完）
        if (animator != null)
        {
            var clips = animator.GetCurrentAnimatorClipInfo(0);
            if (clips != null && clips.Length > 0 && clips[0].clip != null)
            {
                string nowClipName = clips[0].clip.name;

                // 偵測到 clip 已經從「進入時」切到另一個（通常就是死亡動畫）
                if (!deathClipDetected && !string.IsNullOrEmpty(nowClipName) && nowClipName != enterClipName)
                {
                    deathClipDetected = true;

                    // 用 clip 長度當主要等待時間（再加一點 buffer）
                    float clipLen = Mathf.Max(0f, clips[0].clip.length);
                    float needWait = clipLen + END_BUFFER;

                    // stateTimer 取較大者：確保至少等到動畫播完，也保留你設定的 delay 下限
                    stateTimer = Mathf.Max(stateTimer, needWait, minDelayToGameOver);
                }

                // 如果已經確定進到死亡 clip，就用 normalizedTime 來判斷「播完」
                if (deathClipDetected && !animator.IsInTransition(0))
                {
                    var st = animator.GetCurrentAnimatorStateInfo(0);
                    if (st.normalizedTime >= 1f)
                    {
                        EndToGameOver();
                        return;
                    }
                }
            }
        }

        // 2) 保底倒數（抓不到動畫也不會卡死）
        stateTimer -= dt;
        if (stateTimer <= 0f)
        {
            EndToGameOver();
        }
    }

    private void EndToGameOver()
    {
        if (hasEnded) return;
        hasEnded = true;

        // 保險：避免其他流程把 timeScale=0 造成 GameOver UI 不可操作
        Time.timeScale = 1f;

        // 如果你專案有 TriggerGameOver 就走那個；沒有就直接切 Scene
        // （你現在的檔案有呼叫 TriggerGameOver，但你要確保 GameRunManager 真的有這個方法）
        if (GameRunManager.I != null)
        {
            GameRunManager.I.TriggerGameOver(isWin: false);
        }
        else
        {
            SceneManager.LoadScene(gameOverSceneName);
        }

    }

    public override void Exit()
    {
        base.Exit();

        // 還原 Animator updateMode
        if (animator != null)
        {
            animator.updateMode = prevAnimUpdateMode;
        }

        // 還原 Rigidbody（通常不會回來，但保險）
        if (rb != null)
        {
            rb.isKinematic = prevIsKinematic;
            rb.useGravity = prevUseGravity;
            rb.constraints = prevConstraints;
        }
    }
}
