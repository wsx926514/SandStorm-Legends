using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class GameOverUI : MonoBehaviour
{
    [Header("Texts")]
    //[SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text timeText;

    [Header("Scene Names")]
    [SerializeField] private string menuSceneName = "Menu";

    private void Awake()
    {
        // ✅ Inspector 沒拖到也能自動抓（避免切到 GameOver 後數字不顯示）
        AutoFindTextsIfNeeded();
    }

    private void Start()
    {
        CursorController.I?.SetUIOpen(true);

        // ✅ 不顯示 GAME OVER / CLEAR 文字，只保留分數與時間
        //if (titleText != null) titleText.gameObject.SetActive(false);

        Refresh();
    }

    private void AutoFindTextsIfNeeded()
    {
        // 依物件名稱猜測綁定（你也可以手動拖，不衝突）
        var texts = GetComponentsInChildren<TMP_Text>(true);
        foreach (var t in texts)
        {
            if (t == null) continue;
            string n = t.name.ToLowerInvariant();

            //if (titleText == null && (n.Contains("title") || n.Contains("gameover") || n.Contains("clear")))
               //titleText = t;

            if (scoreText == null && n.Contains("score"))
                scoreText = t;

            if (timeText == null && (n.Contains("time") || n.Contains("remain")))
                timeText = t;
        }
    }

    private void Refresh()
    {
        // 進場後如果有人把 Text 換掉/Instantiate，也再抓一次
        AutoFindTextsIfNeeded();

        if (!RunResult.HasResult)
        {
            if (scoreText != null) scoreText.text = "Score: 0";
            if (timeText != null) timeText.text = "Remaining: 00:00";
            return;
        }

        // ✅ 不顯示 GameOver 標題
       // if (titleText != null)
        {
           // titleText.text = "";
           // titleText.gameObject.SetActive(false);
        }

        if (scoreText != null)
            scoreText.text = $"Score: {RunResult.Score}";

        if (timeText != null)
        {
            int s = Mathf.CeilToInt(Mathf.Max(0f, RunResult.RemainingSeconds));
            int m = s / 60;
            int r = s % 60;
            timeText.text = $"Remaining: {m:00}:{r:00}";
        }
    }


    public void GoMenu()
    {
        Time.timeScale = 1f;
        RunResult.Clear();
        SceneManager.LoadScene(menuSceneName);
    }


    public void QuitGame()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}
