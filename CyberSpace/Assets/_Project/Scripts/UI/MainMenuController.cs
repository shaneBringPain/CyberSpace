using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuController : MonoBehaviour
{
    [Header("Scene Names")]
    [SerializeField] private string tutorialSceneName = "Tutorial";
    [SerializeField] private string optionsSceneName  = "Options";

    [Header("Panels")]
    [SerializeField] private GameObject mainPanel;
    [SerializeField] private GameObject optionsPanel;

    void Start()
    {
        ShowMain();
    }

    // ── Button callbacks ──────────────────────────────────────────────────────
    public void OnPlayClicked()
    {
        SceneManager.LoadScene(tutorialSceneName);
    }

    public void OnOptionsClicked()
    {
        // Show inline options panel rather than loading a new scene (simpler)
        mainPanel?.SetActive(false);
        optionsPanel?.SetActive(true);
    }

    public void OnQuitClicked()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    public void ShowMain()
    {
        mainPanel?.SetActive(true);
        optionsPanel?.SetActive(false);
    }
}
