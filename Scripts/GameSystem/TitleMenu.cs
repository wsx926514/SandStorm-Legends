using UnityEngine;
using UnityEngine.SceneManagement;

public class TitleMenu : MonoBehaviour
{
    [Header("Scene To Load")]
    [Tooltip("在這裡輸入要進入的遊戲場景名稱（必須有加入 Build Settings）")]
    [SerializeField] private string gameSceneName = "GameScene";

    // UI Button OnClick -> 綁這個
    public void StartGame()
    {
        if (string.IsNullOrWhiteSpace(gameSceneName))
        {
            Debug.LogError("[TitleMenu] gameSceneName is empty. Please set it in Inspector.");
            return;
        }

        SceneManager.LoadScene(gameSceneName);
    }

    // UI Button OnClick -> 綁這個
    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false; // Editor 內停止播放
#else
        Application.Quit(); // Build 後退出
#endif
    }
}
