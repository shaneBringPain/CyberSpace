using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Singleton game manager. Owns high-level state (money, save/load trigger).
/// Does NOT own subsystem logic — delegates to FleetManager, HackSessionManager, etc.
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Starting State")]
    [SerializeField] private float startingMoney = 500f;

    [Header("References")]
    [SerializeField] private FleetManager fleetManager;
    [SerializeField] private HackSessionManager hackSessionManager;
    [SerializeField] private DiscoverySystem discoverySystem;
    [SerializeField] private TutorialManager tutorialManager;

    public float Money { get; private set; }
    public bool TutorialCompleted { get; private set; }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        Money = startingMoney;
    }

    void Start()
    {
        // Auto-start tutorial if not yet completed
        if (!TutorialCompleted && tutorialManager != null)
            tutorialManager.BeginTutorial();
    }

    // ── Resource API ─────────────────────────────────────────────────────────
    public bool TrySpendMoney(float amount)
    {
        if (Money < amount) return false;
        Money -= amount;
        EventBus.RaisePlayerResourceChanged(-amount);
        return true;
    }

    public void AddMoney(float amount)
    {
        Money += amount;
        EventBus.RaisePlayerResourceChanged(amount);
    }

    // ── Save / Load (Phase 8) ─────────────────────────────────────────────────
    public void SaveGame()
    {
        PlayerPrefs.SetFloat("money", Money);
        PlayerPrefs.SetInt("tutorialDone", TutorialCompleted ? 1 : 0);
        PlayerPrefs.Save();
        Debug.Log("[GameManager] Game saved.");
    }

    public void LoadGame()
    {
        Money = PlayerPrefs.GetFloat("money", startingMoney);
        TutorialCompleted = PlayerPrefs.GetInt("tutorialDone", 0) == 1;
        Debug.Log("[GameManager] Game loaded.");
    }

    public void MarkTutorialComplete()
    {
        TutorialCompleted = true;
        SaveGame();
    }

    // ── Scene helpers ─────────────────────────────────────────────────────────
    public void LoadScene(string sceneName) => SceneManager.LoadScene(sceneName);
}
