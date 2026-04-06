using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Minimal HUD shown in Map mode during active scans/tool runs.
/// Shows: target name, current tool, progress bar, toast notifications.
/// Hidden entirely when in Ship mode.
/// </summary>
public class ScanHUD : MonoBehaviour
{
    public static ScanHUD Instance { get; private set; }

    [Header("Scan Bar (shown during tool runs)")]
    [SerializeField] private GameObject    scanBarPanel;
    [SerializeField] private TextMeshProUGUI targetNameText;
    [SerializeField] private TextMeshProUGUI toolNameText;
    [SerializeField] private Slider         progressSlider;
    [SerializeField] private TextMeshProUGUI progressPctText;

    [Header("Toast (brief notification)")]
    [SerializeField] private GameObject    toastPanel;
    [SerializeField] private TextMeshProUGUI toastText;
    [SerializeField] private float         toastDuration = 3f;

    [Header("Target Info (shown when in hack range)")]
    [SerializeField] private GameObject    targetInfoPanel;
    [SerializeField] private TextMeshProUGUI targetInfoText;
    [SerializeField] private TextMeshProUGUI targetHintText;

    [Header("Netdiscover Status")]
    [SerializeField] private GameObject      netdiscoverPanel;
    [SerializeField] private TextMeshProUGUI netdiscoverText;
    [SerializeField] private UnityEngine.UI.Image netdiscoverBar;  // filled cooldown bar

    private Coroutine toastRoutine;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        // Make this RectTransform fill the full canvas so child anchors work correctly
        var rt = GetComponent<RectTransform>();
        if (rt != null)
        {
            rt.anchorMin        = Vector2.zero;
            rt.anchorMax        = Vector2.one;
            rt.offsetMin        = Vector2.zero;
            rt.offsetMax        = Vector2.zero;
        }

        scanBarPanel?.SetActive(false);
        toastPanel?.SetActive(false);
        targetInfoPanel?.SetActive(false);

        // Build cooldown bar if not already wired in inspector
        if (netdiscoverBar == null && netdiscoverPanel != null)
            netdiscoverBar = BuildCooldownBar(netdiscoverPanel.transform);

        UpdateNetdiscoverBadge(ScanRangeIndicator.IsActive);
    }

    void Start()
    {
        EventBus.OnToolRunStarted          += OnToolRunStarted;
        EventBus.OnToolRunCompleted        += OnToolRunCompleted;
        EventBus.OnPlayerEnteredRange      += OnEnteredRange;
        EventBus.OnPlayerExitedRange       += OnExitedRange;
        EventBus.OnViewModeChanged         += OnViewModeChanged;
        EventBus.OnStageCompleted          += OnStageCompleted;
        EventBus.OnNetdiscoverToggled      += OnNetdiscoverToggled;
        EventBus.OnHostNetdiscovered       += OnHostDiscovered;
        EventBus.OnNetdiscoverStaminaUpdated += OnStaminaUpdated;

        // Sync initial view mode
        bool isMap = ViewModeManager.Instance?.CurrentMode == ViewModeManager.ViewMode.Map;
        netdiscoverPanel?.SetActive(isMap);
    }

    void OnDestroy()
    {
        EventBus.OnToolRunStarted          -= OnToolRunStarted;
        EventBus.OnToolRunCompleted        -= OnToolRunCompleted;
        EventBus.OnPlayerEnteredRange      -= OnEnteredRange;
        EventBus.OnPlayerExitedRange       -= OnExitedRange;
        EventBus.OnViewModeChanged         -= OnViewModeChanged;
        EventBus.OnStageCompleted          -= OnStageCompleted;
        EventBus.OnNetdiscoverToggled      -= OnNetdiscoverToggled;
        EventBus.OnHostNetdiscovered       -= OnHostDiscovered;
        EventBus.OnNetdiscoverStaminaUpdated -= OnStaminaUpdated;
    }

    // ── EventBus Handlers ─────────────────────────────────────────────────────

    private void OnToolRunStarted(HackSession session, ToolData tool)
    {
        if (ViewModeManager.Instance?.CurrentMode != ViewModeManager.ViewMode.Map) return;
        StartCoroutine(AnimateScan(session, tool));
    }

    private void OnToolRunCompleted(HackSession session, ToolData tool, bool success)
    {
        scanBarPanel?.SetActive(false);
        string msg = success
            ? $"[+] {tool.toolName} complete — check {PhaseToBAy(session.CurrentStage?.phase)} bay"
            : $"[!] {tool.toolName} failed";
        ShowToast(msg, success ? Color.green : Color.red);
    }

    private void OnEnteredRange()
    {
        var ship = DiscoverySystem.Instance?.ShipInHackRange;
        if (ship == null) return;

        string nameStr = ship.data?.shipName ?? "Unknown";
        if (ScanRangeIndicator.IsActive)
        {
            bool alreadyDiscovered = DiscoveredHostsManager.Instance?.IsDiscovered(ship) ?? false;
            if (targetInfoText != null) targetInfoText.text = $"TARGET: {nameStr}\nIP: {ship.TargetIP}";
            if (targetHintText != null) targetHintText.text = alreadyDiscovered
                ? "IP logged — check Map Console on ship"
                : "Netdiscover active — IP logging...";
        }
        else
        {
            if (targetInfoText != null) targetInfoText.text = $"TARGET: {nameStr}\nIP: ???";
            if (targetHintText != null) targetHintText.text = "Press [N] to run netdiscover";
        }
        targetInfoPanel?.SetActive(true);
    }

    private void OnExitedRange()
    {
        targetInfoPanel?.SetActive(false);
    }

    private void OnNetdiscoverToggled(bool active)
    {
        UpdateNetdiscoverBadge(active);
        ShowToast(active
            ? "NETDISCOVER: ON — fly within range to discover IPs"
            : "NETDISCOVER: OFF — IPs hidden",
            active ? new Color(0.2f, 1f, 0.5f) : new Color(1f, 0.6f, 0.2f));

        var ship = DiscoverySystem.Instance?.ShipInHackRange;
        if (ship != null) OnEnteredRange();
    }

    private void OnHostDiscovered(ShipInstance ship)
    {
        ShowToast($"HOST DISCOVERED: {ship.TargetIP} — check Map Console on ship", new Color(0.2f, 1f, 0.5f));
        // Refresh the target info panel hint
        if (DiscoverySystem.Instance?.ShipInHackRange == ship) OnEnteredRange();
    }

    private void UpdateNetdiscoverBadge(bool active)
    {
        if (netdiscoverText == null) return;
        netdiscoverText.text  = active ? "● NETDISCOVER: ON" : "○ Press [N] to run netdiscover";
        netdiscoverText.color = active ? new Color(0.2f, 1f, 0.5f) : new Color(0.8f, 0.8f, 0.4f);
    }

    private void OnViewModeChanged(ViewModeManager.ViewMode mode)
    {
        bool isMap = mode == ViewModeManager.ViewMode.Map;
        netdiscoverPanel?.SetActive(isMap);
        if (!isMap)
        {
            scanBarPanel?.SetActive(false);
            targetInfoPanel?.SetActive(false);
        }
    }

    private void OnStaminaUpdated(float stamina, bool locked)
    {
        if (netdiscoverBar != null)
            netdiscoverBar.fillAmount = stamina;
    }

    private static UnityEngine.UI.Image BuildCooldownBar(Transform parent)
    {
        // Background track
        var trackGO = new GameObject("CooldownTrack");
        trackGO.transform.SetParent(parent, false);
        var trackRT = trackGO.AddComponent<RectTransform>();
        trackRT.anchorMin        = new Vector2(0.05f, 0f);
        trackRT.anchorMax        = new Vector2(0.95f, 0.28f);
        trackRT.offsetMin        = Vector2.zero;
        trackRT.offsetMax        = Vector2.zero;
        var trackImg = trackGO.AddComponent<UnityEngine.UI.Image>();
        trackImg.color = new Color(0.1f, 0.1f, 0.1f, 0.8f);

        // Fill bar
        var fillGO = new GameObject("CooldownFill");
        fillGO.transform.SetParent(trackGO.transform, false);
        var fillRT = fillGO.AddComponent<RectTransform>();
        fillRT.anchorMin  = Vector2.zero;
        fillRT.anchorMax  = Vector2.one;
        fillRT.offsetMin  = Vector2.zero;
        fillRT.offsetMax  = Vector2.zero;
        var fillImg = fillGO.AddComponent<UnityEngine.UI.Image>();
        fillImg.color      = new Color(0.2f, 1f, 0.5f, 0.85f);
        fillImg.type       = UnityEngine.UI.Image.Type.Filled;
        fillImg.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
        fillImg.fillAmount = 0f;

        return fillImg;
    }

    private void OnStageCompleted(HackSession session, HackPhase phase)
    {
        string next = phase switch
        {
            HackPhase.Recon        => "Enumeration",
            HackPhase.Enumeration  => "Exploitation",
            HackPhase.Exploitation => "Persistence",
            _ => ""
        };
        string msg = string.IsNullOrEmpty(next)
            ? $"✓ {phase} complete — ship hacked!"
            : $"✓ {phase} complete — head to {next} Bay";
        ShowToast(msg, new Color(0.2f, 1f, 0.5f));
    }

    // ── Scan animation ────────────────────────────────────────────────────────

    private IEnumerator AnimateScan(HackSession session, ToolData tool)
    {
        if (scanBarPanel == null) yield break;

        string shipName = session.TargetShip?.data?.shipName ?? "Unknown";
        if (targetNameText != null) targetNameText.text = $"▶  {shipName}";
        if (toolNameText   != null) toolNameText.text   = tool.toolName.ToUpper();
        if (progressSlider != null) progressSlider.value = 0f;

        scanBarPanel.SetActive(true);

        // Grab execution time from the current node's tool
        float duration = GetCurrentNodeTime(session);
        float elapsed  = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            if (progressSlider  != null) progressSlider.value   = t;
            if (progressPctText != null) progressPctText.text   = $"{Mathf.RoundToInt(t * 100)}%";
            yield return null;
        }

        if (progressSlider  != null) progressSlider.value  = 1f;
        if (progressPctText != null) progressPctText.text  = "100%";
    }

    private float GetCurrentNodeTime(HackSession session)
    {
        var runner = session?.GetComponent<HackStageRunner>();
        // Fall back to 3s if we can't get the node time
        return runner != null && runner.PendingNode != null
            ? Mathf.Max(runner.PendingNode.executionTime, 1f)
            : 3f;
    }

    // ── Toast ─────────────────────────────────────────────────────────────────

    public void ShowToast(string message, Color color = default)
    {
        if (color == default) color = Color.white;
        if (toastRoutine != null) StopCoroutine(toastRoutine);
        toastRoutine = StartCoroutine(DoToast(message, color));
    }

    private IEnumerator DoToast(string message, Color color)
    {
        if (toastText  != null) { toastText.text = message; toastText.color = color; }
        toastPanel?.SetActive(true);
        yield return new WaitForSeconds(toastDuration);
        toastPanel?.SetActive(false);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static string PhaseToBAy(HackPhase? phase) => phase switch
    {
        HackPhase.Recon       => "Recon",
        HackPhase.Enumeration => "Enum",
        HackPhase.Exploitation => "Exploit",
        HackPhase.Persistence => "Persist",
        _ => "relevant"
    };
}
