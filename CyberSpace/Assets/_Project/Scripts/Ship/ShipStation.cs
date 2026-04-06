using UnityEngine;

public enum StationType
{
    ReconBay,
    EnumerationBay,
    ExploitationBay,
    PersistenceBay,
    ResearchBay,
    MapConsole,
    AIBay          // unlockable expansion
}

/// <summary>
/// A station inside the ship interior that the player can interact with.
/// Each station is a ScriptableObject-driven bay — adding new bays = zero code.
/// Stations can be locked/unlocked via ship upgrades.
/// </summary>
public class ShipStation : MonoBehaviour
{
    [Header("Station Definition")]
    public StationType stationType;
    public string stationName = "Recon Bay";
    [TextArea(1, 3)]
    public string description = "Run reconnaissance tools against targets.";

    [Header("Interaction")]
    [SerializeField] private float interactRadius = 1.5f;
    [SerializeField] private GameObject promptUI;     // "Press E" floating prompt
    [SerializeField] private GameObject stationUI;    // the panel opened on interact

    [Header("State")]
    [SerializeField] private bool unlockedByDefault = true;
    public bool IsUnlocked { get; private set; }

    /// <summary>Called by ShipInteriorLoader when building from a ShipInteriorData SO.</summary>
    public void InitFromDefinition(ShipInteriorData.StationDefinition def)
    {
        stationType       = def.type;
        stationName       = def.displayName;
        description       = def.description;
        unlockedByDefault = !def.lockedByDefault;
        unlockedColor     = def.unlockedColor;
        lockedColor       = def.lockedColor;
    }

    [Header("Visual")]
    [SerializeField] private SpriteRenderer stationRenderer;
    [SerializeField] private Color lockedColor   = new Color(0.3f, 0.3f, 0.3f);
    [SerializeField] private Color unlockedColor = new Color(0.2f, 0.8f, 0.5f);
    [SerializeField] private TMPro.TextMeshPro stationLabel;

    private Transform playerInterior;
    private bool playerInRange;
    private bool isOpen;

    void Start()
    {
        IsUnlocked = unlockedByDefault;
        UpdateVisual();
        if (promptUI   != null) promptUI.SetActive(false);
        if (stationUI  != null) stationUI.SetActive(false);

        if (stationLabel != null)
            stationLabel.text = stationName;

        // Find interior player character
        var go = GameObject.FindWithTag("PlayerInterior");
        if (go != null) playerInterior = go.transform;

        EventBus.OnViewModeChanged += OnViewModeChanged;
    }

    void OnDestroy()
    {
        EventBus.OnViewModeChanged -= OnViewModeChanged;
    }

    void Update()
    {
        if (playerInterior == null) return;
        float dist = Vector2.Distance(transform.position, playerInterior.position);
        bool inRange = dist <= interactRadius && IsUnlocked;

        if (inRange != playerInRange)
        {
            playerInRange = inRange;
            if (promptUI != null) promptUI.SetActive(inRange && !isOpen);
        }

        if (playerInRange && UnityEngine.InputSystem.Keyboard.current.eKey.wasPressedThisFrame)
            ToggleStation();
    }

    public void Unlock()
    {
        IsUnlocked = true;
        UpdateVisual();
        Debug.Log($"[ShipStation] {stationName} unlocked.");
    }

    private void ToggleStation()
    {
        isOpen = !isOpen;
        stationUI?.SetActive(isOpen);
        promptUI?.SetActive(!isOpen);

        if (isOpen) EventBus.RaiseStationOpened(this);
        else        EventBus.RaiseStationClosed(this);

        Debug.Log($"[ShipStation] {stationName} {(isOpen ? "opened" : "closed")}.");
    }

    private void UpdateVisual()
    {
        var sr = stationRenderer != null ? stationRenderer : GetComponent<SpriteRenderer>();
        if (sr != null)
            sr.color = IsUnlocked ? unlockedColor : lockedColor;
    }

    private void OnViewModeChanged(ViewModeManager.ViewMode mode)
    {
        // Close station when leaving ship mode
        if (mode != ViewModeManager.ViewMode.Ship && isOpen)
        {
            isOpen = false;
            stationUI?.SetActive(false);
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, interactRadius);
    }

    // ── Highlight (called when this bay is the next destination) ──────────────
    private Coroutine highlightRoutine;

    public void Highlight(float duration = 4f)
    {
        if (highlightRoutine != null) StopCoroutine(highlightRoutine);
        highlightRoutine = StartCoroutine(PulseHighlight(duration));
    }

    private System.Collections.IEnumerator PulseHighlight(float duration)
    {
        var sr       = GetComponent<SpriteRenderer>();
        if (sr == null) yield break;
        Color original = sr.color;
        float elapsed  = 0f;
        while (elapsed < duration)
        {
            elapsed      += Time.deltaTime;
            float t       = Mathf.Sin(elapsed * 5f) * 0.5f + 0.5f;
            sr.color      = Color.Lerp(original, new Color(1f, 0.95f, 0.2f), t * 0.85f);
            yield return null;
        }
        sr.color = original;
        highlightRoutine = null;
    }

    public static ShipStation FindByType(StationType type)
    {
        foreach (var s in Object.FindObjectsByType<ShipStation>(FindObjectsSortMode.None))
            if (s.stationType == type) return s;
        return null;
    }
}
