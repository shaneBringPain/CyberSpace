using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Central panel for all ship-interior bay interactions.
///
/// When a bay is opened:
///   - If no active hack: shows bay info + tool list (flavour only)
///   - If active hack + stage matches this bay: shows current node, choices, output
///   - If stage not yet reached: shows "Complete earlier stages first"
///   - If stage completed: shows summary output
///
/// Choices drive HackStageRunner.SelectChoice(index) directly.
/// </summary>
public class StationUIManager : MonoBehaviour
{
    public static StationUIManager Instance { get; private set; }

    [Header("Panel Root")]
    [SerializeField] private GameObject stationPanel;

    [Header("Header")]
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private TextMeshProUGUI typeTagText;
    [SerializeField] private TextMeshProUGUI descriptionText;

    [Header("Output / Log area")]
    [SerializeField] private TextMeshProUGUI outputText;

    [Header("Scroll (output area)")]
    [SerializeField] private ScrollRect      outputScrollRect;

    [Header("Screenshots")]
    [SerializeField] private Transform       screenshotContainer;

    [Header("Choices")]
    [SerializeField] private Transform       choiceContainer;
    [SerializeField] private GameObject      choiceButtonPrefab;

    [Header("Status bar")]
    [SerializeField] private TextMeshProUGUI statusText;
    [SerializeField] private TextMeshProUGUI closeHintText;

    [Header("Hint")]
    [SerializeField] private GameObject      hintPanel;
    [SerializeField] private TextMeshProUGUI hintText;

    [Header("Progress bar (optional)")]
    [SerializeField] private Slider          progressBar;
    [SerializeField] private GameObject      progressBarRoot;  // parent to show/hide

    private ShipStation         currentStation;
    private HackStageRunner     pendingRunner;
    private DecisionNodeData    pendingNode;
    private readonly List<GameObject>     spawnedButtons       = new List<GameObject>();
    private readonly List<GameObject>     spawnedActionButtons = new List<GameObject>();
    private readonly List<System.Action>  actionCallbacks      = new List<System.Action>();
    private Coroutine           hintRoutine;
    private DecisionNodeData    currentHintNode;

    private System.Action<ShipInstance> onHostNetdiscovered;
    private System.Action<ShipInstance> onHostForgotten;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        // Make the station panel fill the entire screen
        if (stationPanel != null)
        {
            var rt = stationPanel.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
            }
            // Ensure there's a solid background image so nothing bleeds through
            var img = stationPanel.GetComponent<UnityEngine.UI.Image>();
            if (img == null) img = stationPanel.AddComponent<UnityEngine.UI.Image>();
            img.color = new Color(0.02f, 0.05f, 0.10f, 0.97f);
        }

        stationPanel?.SetActive(false);
        EnsureOutputScrollable();
    }

    void Start()
    {
        EventBus.OnStationOpened       += OnStationOpened;
        EventBus.OnStationClosed       += OnStationClosed;
        EventBus.OnViewModeChanged     += OnViewModeChanged;
        EventBus.OnNodeAwaitingInput   += OnNodeAwaitingInput;
        EventBus.OnStageCompleted      += OnStageCompleted;
        EventBus.OnToolProgressUpdated += OnToolProgressUpdated;

        onHostNetdiscovered = _ => RefreshIfMapConsoleOpen();
        onHostForgotten     = _ => RefreshIfMapConsoleOpen();
        EventBus.OnHostNetdiscovered += onHostNetdiscovered;
        EventBus.OnHostForgotten     += onHostForgotten;
        EventBus.OnScreenshotsReady    += OnScreenshotsReady;
    }

    void OnDestroy()
    {
        EventBus.OnStationOpened       -= OnStationOpened;
        EventBus.OnStationClosed       -= OnStationClosed;
        EventBus.OnViewModeChanged     -= OnViewModeChanged;
        EventBus.OnNodeAwaitingInput   -= OnNodeAwaitingInput;
        EventBus.OnStageCompleted      -= OnStageCompleted;
        EventBus.OnToolProgressUpdated -= OnToolProgressUpdated;

        EventBus.OnHostNetdiscovered -= onHostNetdiscovered;
        EventBus.OnHostForgotten     -= onHostForgotten;
        EventBus.OnScreenshotsReady    -= OnScreenshotsReady;
    }

    void Update()
    {
        if (stationPanel == null || !stationPanel.activeSelf) return;
        var kb = Keyboard.current;
        if (kb == null) return;

        // H key — show hint briefly
        if (kb.hKey.wasPressedThisFrame && currentHintNode != null)
            ShowHintBriefly(currentHintNode);

        // Number keys — shortcut for choice buttons (bays) or action buttons (Map Console)
        if (pendingNode != null)
        {
            if (kb.digit1Key.wasPressedThisFrame) TriggerChoice(0);
            if (kb.digit2Key.wasPressedThisFrame) TriggerChoice(1);
            if (kb.digit3Key.wasPressedThisFrame) TriggerChoice(2);
            if (kb.digit4Key.wasPressedThisFrame) TriggerChoice(3);
        }
        else if (actionCallbacks.Count > 0)
        {
            if (kb.digit1Key.wasPressedThisFrame && actionCallbacks.Count > 0) actionCallbacks[0]?.Invoke();
            if (kb.digit2Key.wasPressedThisFrame && actionCallbacks.Count > 1) actionCallbacks[1]?.Invoke();
            if (kb.digit3Key.wasPressedThisFrame && actionCallbacks.Count > 2) actionCallbacks[2]?.Invoke();
            if (kb.digit4Key.wasPressedThisFrame && actionCallbacks.Count > 3) actionCallbacks[3]?.Invoke();
        }
    }

    private void TriggerChoice(int index)
    {
        if (pendingNode == null || index >= pendingNode.choices.Length) return;
        pendingRunner?.SelectChoice(index);
        ClearChoiceButtons();
        SetStatus("RUNNING...", Color.yellow);
        hintPanel?.SetActive(false);
        currentHintNode = null;
    }

    // ── EventBus Handlers ─────────────────────────────────────────────────────

    private void OnStationOpened(ShipStation station)
    {
        currentStation = station;
        RefreshPanel();
    }

    private void OnStationClosed(ShipStation station)
    {
        if (currentStation == station)
            HidePanel();
    }

    private void OnViewModeChanged(ViewModeManager.ViewMode mode)
    {
        if (mode != ViewModeManager.ViewMode.Ship) HidePanel();
    }

    private void OnNodeAwaitingInput(HackSession session, DecisionNodeData node)
    {
        // If the relevant bay is currently open, refresh to show choices immediately
        if (currentStation != null && PhaseMatchesBay(session.CurrentStage?.phase, currentStation.stationType))
        {
            pendingRunner = session.GetComponent<HackStageRunner>();
            pendingNode   = node;
            RefreshPanel();
        }
    }

    private void OnStageCompleted(HackSession session, HackPhase phase)
    {
        if (currentStation != null && PhaseMatchesBay(phase, currentStation.stationType))
            RefreshPanel();
        HighlightNextBay(phase);
    }

    private static void HighlightNextBay(HackPhase completedPhase)
    {
        StationType? next = completedPhase switch
        {
            HackPhase.Recon        => StationType.EnumerationBay,
            HackPhase.Enumeration  => StationType.ExploitationBay,
            HackPhase.Exploitation => StationType.PersistenceBay,
            _ => (StationType?)null
        };
        if (next == null) return;

        var station = ShipStation.FindByType(next.Value);
        station?.Highlight(5f);
    }

    private void OnToolProgressUpdated(HackSession session, float progress)
    {
        if (currentStation == null || stationPanel == null || !stationPanel.activeSelf) return;
        var stage = session.CurrentStage;
        if (stage == null || !PhaseMatchesBay(stage.phase, currentStation.stationType)) return;

        // Live output update — show growing StageLog as lines are revealed
        var runner = session.GetComponent<HackStageRunner>();
        if (runner != null && runner.IsToolRunning)
        {
            SetOutput(runner.StageLog, Color.white);
            SetStatus($"RUNNING... {Mathf.RoundToInt(progress * 100f)}%", Color.yellow);
        }

        // Update progress bar
        SetProgress(progress, true);
    }

    // ── Panel Display ─────────────────────────────────────────────────────────

    private void RefreshPanel()
    {
        ClearScreenshots();
        ClearChoiceButtons();
        SetProgress(0f, false);  // hide bar unless tool is running

        if (titleText       != null) titleText.text       = currentStation.stationName;
        if (typeTagText     != null) typeTagText.text      = $"[ {currentStation.stationType} ]";
        if (descriptionText != null) descriptionText.text = currentStation.description;
        if (closeHintText   != null) closeHintText.text   = "Press [E] to close";

        if (!currentStation.IsUnlocked)
        {
            SetOutput("[ LOCKED ]\nUpgrade your ship to unlock this bay.", Color.gray);
            SetStatus("LOCKED", new Color(0.8f, 0.3f, 0.3f));
            stationPanel?.SetActive(true);
            return;
        }

        // MapConsole: show discovered hosts list instead of hack flow
        if (currentStation.stationType == StationType.MapConsole)
        {
            RefreshMapConsolePanel();
            stationPanel?.SetActive(true);
            return;
        }

        // Try to find active hack session
        var session = HackSessionManager.Instance?.FocusedSession;
        if (session == null)
        {
            SetOutput(GetIdleContent(currentStation.stationType), Color.green);
            SetStatus("STANDBY", new Color(0.4f, 0.6f, 0.4f));
            stationPanel?.SetActive(true);
            return;
        }

        var runner = session.GetComponent<HackStageRunner>();
        var stage  = session.CurrentStage;

        if (stage == null)
        {
            SetOutput(GetIdleContent(currentStation.stationType), Color.green);
            SetStatus("STANDBY", new Color(0.4f, 0.6f, 0.4f));
            stationPanel?.SetActive(true);
            return;
        }

        bool stageMatchesBay = PhaseMatchesBay(stage.phase, currentStation.stationType);

        if (!stageMatchesBay)
        {
            var bayPhase     = PhaseForBayEnum(currentStation.stationType);
            bool isEarlierStage = bayPhase.HasValue && PhaseIndex(bayPhase.Value) < PhaseIndex(stage.phase);
            if (isEarlierStage)
            {
                // Show completed output
                SetOutput(GetCompletedStageOutput(session, currentStation.stationType), Color.white);
                SetStatus("COMPLETE", new Color(0.2f, 0.9f, 0.5f));
            }
            else
            {
                SetOutput($"Complete the {PhaseForBay(currentStation.stationType)} stage first.", new Color(0.6f, 0.6f, 0.6f));
                SetStatus("LOCKED", new Color(0.7f, 0.5f, 0.2f));
            }
            stationPanel?.SetActive(true);
            return;
        }

        // This bay matches the current stage
        pendingRunner = runner;

        if (runner != null && runner.IsAwaiting && runner.PendingNode != null)
        {
            pendingNode = runner.PendingNode;
            ShowHackNode(runner, pendingNode);
        }
        else if (session.State == HackSessionState.ToolRunning)
        {
            SetOutput(runner?.StageLog ?? "", Color.white);
            float prog = runner?.ToolProgress ?? 0f;
            SetStatus($"RUNNING... {Mathf.RoundToInt(prog * 100f)}%", Color.yellow);
            SetProgress(prog, true);
        }
        else
        {
            SetOutput(runner?.StageLog ?? stage.introText, Color.white);
            SetStatus("ACTIVE", Color.cyan);
        }

        stationPanel?.SetActive(true);
    }

    private void ShowHackNode(HackStageRunner runner, DecisionNodeData node)
    {
        currentHintNode = node;
        SetOutput(runner.StageLog, Color.white);
        SetStatus("AWAITING INPUT", Color.green);
        for (int i = 0; i < node.choices.Length; i++)
            SpawnChoiceButton(node.choices[i], i);
    }

    private void HidePanel()
    {
        currentStation  = null;
        pendingRunner   = null;
        pendingNode     = null;
        currentHintNode = null;
        hintPanel?.SetActive(false);
        ClearChoiceButtons();
        actionCallbacks.Clear();
        spawnedActionButtons.Clear();
        stationPanel?.SetActive(false);
    }

    // ── Screenshot display ────────────────────────────────────────────────────

    private void OnScreenshotsReady(Texture2D[] textures)
    {
        if (screenshotContainer == null || textures == null || textures.Length == 0) return;

        // Clear previous
        foreach (Transform child in screenshotContainer)
            Destroy(child.gameObject);

        screenshotContainer.gameObject.SetActive(true);

        foreach (var tex in textures)
        {
            if (tex == null) continue;
            var go = new GameObject("Screenshot");
            go.transform.SetParent(screenshotContainer, false);
            var ri  = go.AddComponent<RawImage>();
            ri.texture = tex;
            var le  = go.AddComponent<LayoutElement>();
            le.flexibleWidth    = 1;
            le.preferredHeight  = 340f;
            le.minHeight        = 80f;
        }

        ScrollToBottom();
    }

    private void ClearScreenshots()
    {
        if (screenshotContainer == null) return;
        foreach (Transform child in screenshotContainer)
            Destroy(child.gameObject);
        screenshotContainer.gameObject.SetActive(false);
    }

    private void ScrollToBottom()
    {
        if (outputScrollRect == null) return;
        Canvas.ForceUpdateCanvases();
        if (outputScrollRect.content != null)
            LayoutRebuilder.ForceRebuildLayoutImmediate(outputScrollRect.content);
        outputScrollRect.verticalNormalizedPosition = 0f;
    }

    // ── Self-healing: wrap outputText in a ScrollRect if not already ──────────

    private void EnsureOutputScrollable()
    {
        if (outputText == null) return;

        // Always bump font size
        outputText.fontSize     = 16f;
        outputText.overflowMode = TMPro.TextOverflowModes.Overflow;

        if (outputScrollRect != null)
        {
            // Already wired (e.g. after rebuilding panel)
            screenshotContainer = screenshotContainer
                ?? outputScrollRect.content?.Find("ScreenshotArea");
            return;
        }

        // Check if already inside a scroll rect
        outputScrollRect = outputText.GetComponentInParent<ScrollRect>();
        if (outputScrollRect != null)
        {
            screenshotContainer = outputScrollRect.content?.Find("ScreenshotArea");
            return;
        }

        // Not scrollable — wrap it programmatically
        var textRT   = outputText.GetComponent<RectTransform>();
        var parentT  = textRT.parent as RectTransform;
        if (parentT == null) return;

        var ancMin = textRT.anchorMin;
        var ancMax = textRT.anchorMax;
        var offMin = textRT.offsetMin;
        var offMax = textRT.offsetMax;
        int sibIdx = textRT.GetSiblingIndex();

        // 1 — Scroll view root
        var scrollGO = new GameObject("OutputScrollView");
        scrollGO.transform.SetParent(parentT, false);
        scrollGO.transform.SetSiblingIndex(sibIdx);
        var scrollRT  = scrollGO.AddComponent<RectTransform>();
        scrollRT.anchorMin = ancMin; scrollRT.anchorMax = ancMax;
        scrollRT.offsetMin = offMin; scrollRT.offsetMax = offMax;
        var scrollImg = scrollGO.AddComponent<Image>();
        scrollImg.color = Color.clear;
        outputScrollRect = scrollGO.AddComponent<ScrollRect>();
        outputScrollRect.horizontal      = false;
        outputScrollRect.vertical        = true;
        outputScrollRect.scrollSensitivity = 40f;
        outputScrollRect.movementType    = ScrollRect.MovementType.Clamped;
        outputScrollRect.inertia         = true;
        outputScrollRect.decelerationRate = 0.135f;

        // 2 — Viewport
        var vpGO = new GameObject("Viewport");
        vpGO.transform.SetParent(scrollGO.transform, false);
        var vpRT = vpGO.AddComponent<RectTransform>();
        vpRT.anchorMin = Vector2.zero; vpRT.anchorMax = Vector2.one;
        vpRT.offsetMin = vpRT.offsetMax = Vector2.zero;
        vpGO.AddComponent<RectMask2D>();
        outputScrollRect.viewport = vpRT;

        // 3 — Content
        var contentGO = new GameObject("Content");
        contentGO.transform.SetParent(vpGO.transform, false);
        var contentRT = contentGO.AddComponent<RectTransform>();
        contentRT.anchorMin = new Vector2(0f, 1f);
        contentRT.anchorMax = new Vector2(1f, 1f);
        contentRT.pivot     = new Vector2(0.5f, 1f);
        contentRT.offsetMin = contentRT.offsetMax = Vector2.zero;
        var cvlg = contentGO.AddComponent<VerticalLayoutGroup>();
        cvlg.spacing                = 8f;
        cvlg.childAlignment         = TextAnchor.UpperLeft;
        cvlg.childControlWidth      = true;
        cvlg.childControlHeight     = true;
        cvlg.childForceExpandWidth  = true;
        cvlg.childForceExpandHeight = false;
        cvlg.padding = new RectOffset(6, 6, 6, 6);
        contentGO.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        outputScrollRect.content = contentRT;

        // 4 — Re-parent outputText into Content
        textRT.SetParent(contentGO.transform, false);
        textRT.anchorMin = Vector2.zero;
        textRT.anchorMax = Vector2.one;
        textRT.offsetMin = textRT.offsetMax = Vector2.zero;
        var le = outputText.gameObject.GetComponent<LayoutElement>()
               ?? outputText.gameObject.AddComponent<LayoutElement>();
        le.flexibleWidth = 1;
        le.minHeight     = 60f;
        outputText.textWrappingMode = TMPro.TextWrappingModes.Normal;
        outputText.verticalAlignment = TMPro.VerticalAlignmentOptions.Top;

        // 5 — Screenshot area
        var ssGO = new GameObject("ScreenshotArea");
        ssGO.transform.SetParent(contentGO.transform, false);
        var ssVLG = ssGO.AddComponent<VerticalLayoutGroup>();
        ssVLG.spacing               = 10f;
        ssVLG.childControlWidth     = true;
        ssVLG.childControlHeight    = true;
        ssVLG.childForceExpandWidth = true;
        ssVLG.childForceExpandHeight = false;
        ssVLG.padding = new RectOffset(0, 0, 8, 8);
        ssGO.SetActive(false);
        screenshotContainer = ssGO.transform;
    }

    // ── Choice Buttons ────────────────────────────────────────────────────────

    private void SpawnChoiceButton(ChoiceData choice, int index)
    {
        if (choiceButtonPrefab == null || choiceContainer == null) return;

        var go  = Instantiate(choiceButtonPrefab, choiceContainer);
        var btn = go.GetComponent<Button>();

        // Set index badge
        var badge = go.transform.Find("IndexBadge")?.GetComponent<TextMeshProUGUI>();
        if (badge != null) badge.text = $"[{index + 1}]";

        // Set command label — show displayText if different from commandText
        var lbl = go.transform.Find("Label")?.GetComponent<TextMeshProUGUI>();
        if (lbl != null)
        {
            string ip   = pendingRunner?.TargetIP ?? "10.10.10.10";
            string cmd  = (choice.commandText ?? "").Replace("{TARGET_IP}", ip);
            string disp = (choice.displayText ?? "").Replace("{TARGET_IP}", ip);
            // Primary = human label (displayText), secondary = technical command
            string primary   = !string.IsNullOrEmpty(disp) ? disp : cmd;
            string secondary = (!string.IsNullOrEmpty(disp) && disp != cmd) ? cmd : "";
            lbl.text = !string.IsNullOrEmpty(secondary)
                ? $"{primary}\n<size=9><color=#5599bb>{secondary}</color></size>"
                : primary;
        }

        if (btn != null)
            btn.onClick.AddListener(() => TriggerChoice(index));

        spawnedButtons.Add(go);
    }

    private void ShowHintBriefly(DecisionNodeData node)
    {
        // Find hint for the correct path first, otherwise first choice
        string hint = "";
        foreach (var c in node.choices)
            if (c.isCorrectPath && !string.IsNullOrEmpty(c.hintText)) { hint = c.hintText; break; }
        if (string.IsNullOrEmpty(hint) && node.choices.Length > 0)
            hint = node.choices[0].hintText;
        if (string.IsNullOrEmpty(hint)) hint = node.tutorialHintText;
        if (string.IsNullOrEmpty(hint)) return;

        if (hintText  != null) hintText.text = hint;
        if (hintPanel != null) hintPanel.SetActive(true);

        if (hintRoutine != null) StopCoroutine(hintRoutine);
        hintRoutine = StartCoroutine(HideHintAfter(4f));
    }

    private System.Collections.IEnumerator HideHintAfter(float delay)
    {
        yield return new WaitForSeconds(delay);
        hintPanel?.SetActive(false);
        hintRoutine = null;
    }

    private void ClearChoiceButtons()
    {
        foreach (var b in spawnedButtons)
            if (b != null) Destroy(b);
        spawnedButtons.Clear();
    }

    // ── UI helpers ────────────────────────────────────────────────────────────

    private void SetOutput(string text, Color color)
    {
        if (outputText == null) return;
        outputText.text  = text;
        outputText.color = color;
        ScrollToBottom();
    }

    private void SetStatus(string text, Color color)
    {
        if (statusText == null) return;
        statusText.text  = text;
        statusText.color = color;
    }

    private void SetProgress(float value, bool visible)
    {
        if (progressBarRoot != null) progressBarRoot.SetActive(visible);
        if (progressBar     != null) progressBar.value = value;
    }

    // ── Phase / Bay mapping ───────────────────────────────────────────────────

    private static bool PhaseMatchesBay(HackPhase? phase, StationType bay) => phase switch
    {
        HackPhase.Recon        => bay == StationType.ReconBay,
        HackPhase.Enumeration  => bay == StationType.EnumerationBay,
        HackPhase.Exploitation => bay == StationType.ExploitationBay,
        HackPhase.Persistence  => bay == StationType.PersistenceBay,
        _ => false
    };

    private static int PhaseIndex(HackPhase phase) => phase switch
    {
        HackPhase.Recon        => 0,
        HackPhase.Enumeration  => 1,
        HackPhase.Exploitation => 2,
        HackPhase.Persistence  => 3,
        _ => 99
    };

    private static string PhaseForBay(StationType bay) => bay switch
    {
        StationType.EnumerationBay  => "Recon",
        StationType.ExploitationBay => "Enumeration",
        StationType.PersistenceBay  => "Exploitation",
        _ => "previous"
    };

    private static string GetCompletedStageOutput(HackSession session, StationType bay)
    {
        var phase = PhaseForBayEnum(bay);
        var log   = phase.HasValue ? session.GetStageLog(phase.Value) : "";
        return string.IsNullOrEmpty(log)
            ? $"[ {bay} COMPLETE ]\n\nProceed to the next bay."
            : $"[ COMPLETE ]\n\n{log}";
    }

    private static HackPhase? PhaseForBayEnum(StationType bay) => bay switch
    {
        StationType.ReconBay        => HackPhase.Recon,
        StationType.EnumerationBay  => HackPhase.Enumeration,
        StationType.ExploitationBay => HackPhase.Exploitation,
        StationType.PersistenceBay  => HackPhase.Persistence,
        _ => (HackPhase?)null
    };

    // ── Map Console ────────────────────────────────────────────────────────────

    private void RefreshMapConsolePanel()
    {
        ClearChoiceButtons();
        ClearActionButtons();

        if (titleText       != null) titleText.text       = "Map Console";
        if (typeTagText     != null) typeTagText.text      = "[ MapConsole ]";
        if (descriptionText != null) descriptionText.text = "Discovered hosts via netdiscover.";
        if (closeHintText   != null) closeHintText.text   = "Press [E] to close";

        var hosts = DiscoveredHostsManager.Instance?.Hosts;
        if (hosts == null || hosts.Count == 0)
        {
            SetOutput("NO HOSTS DISCOVERED\n\nFly to an enemy ship in Map view.\nPress [N] to run netdiscover.\nDiscovered IPs appear here.", new Color(0.5f, 0.7f, 0.5f));
            SetStatus("STANDBY", new Color(0.4f, 0.6f, 0.4f));
            return;
        }

        // Output column: summary
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("DISCOVERED HOSTS\n");
        for (int i = 0; i < hosts.Count; i++)
        {
            var h = hosts[i];
            string state = h.State == ShipState.Hacking ? " [ACTIVE PENTEST]"
                         : h.State == ShipState.Hacked  ? " [PWNED]" : "";
            sb.AppendLine($"{i + 1}. {h.TargetIP}  —  {h.data?.shipName ?? "Unknown"}{state}");
        }
        sb.AppendLine("\nSelect action from COMMANDS column.");
        SetOutput(sb.ToString(), Color.white);
        SetStatus("HOSTS READY", new Color(0.2f, 0.9f, 0.5f));

        // Commands column: Attack + Forget buttons per host, numbered globally
        int btnIdx = 1;
        for (int i = 0; i < hosts.Count; i++)
        {
            var ship = hosts[i];
            bool canAttack = ship.State != ShipState.Hacking && ship.State != ShipState.Hacked;
            int pi = btnIdx++;
            SpawnActionButton(pi, $"Attack  {ship.TargetIP}", ship.data?.shipName, canAttack
                ? (System.Action)(() => StartAttack(ship))
                : () => ShowToast_Map("Already attacking / pwned."));
            int fi = btnIdx++;
            SpawnActionButton(fi, $"Forget   {ship.TargetIP}", "Remove from list",
                () => ForgetHost(ship));
            // Notes button — only if notes exist
            string ip2 = ship.TargetIP;  // capture for lambda
            if (NotesManager.HasNotes(ip2))
            {
                int ni = btnIdx++;
                SpawnActionButton(ni, $"Notes    {ip2}", "View attack notes",
                    () => ShowNotes(ip2));
            }
        }
    }

    private void StartAttack(ShipInstance ship)
    {
        var session = HackSessionManager.Instance?.StartHack(ship);
        if (session == null)
        {
            ScanHUD.Instance?.ShowToast("ERROR: Ship has no hack data configured.", Color.red);
            return;
        }
        EventBus.RaiseTerminalOpened();
        ScanHUD.Instance?.ShowToast("Attack started — [Tab] to ship → Recon Bay", new Color(0.2f, 1f, 0.5f));
        RefreshMapConsolePanel();
    }

    private void ForgetHost(ShipInstance ship)
    {
        DiscoveredHostsManager.Instance?.ForgetHost(ship);
        RefreshMapConsolePanel();
    }

    private void ShowNotes(string ip)
    {
        string notes = NotesManager.GetNotes(ip);
        SetOutput(notes, new Color(0.65f, 0.9f, 1f));
        SetStatus($"NOTES: {ip}", new Color(0.4f, 0.7f, 1f));
    }

    private void ShowToast_Map(string msg) => ScanHUD.Instance?.ShowToast(msg, Color.yellow);

    private void SpawnActionButton(int index, string label, string sublabel, System.Action onClick)
    {
        if (choiceButtonPrefab == null || choiceContainer == null) return;
        var go  = Instantiate(choiceButtonPrefab, choiceContainer);
        var btn = go.GetComponent<UnityEngine.UI.Button>();

        var badge = go.transform.Find("IndexBadge")?.GetComponent<TMPro.TextMeshProUGUI>();
        if (badge != null) badge.text = index.ToString();

        var lbl = go.transform.Find("Label")?.GetComponent<TMPro.TextMeshProUGUI>();
        if (lbl != null)
        {
            bool hasSub = !string.IsNullOrEmpty(sublabel);
            lbl.text = hasSub
                ? $"{label}\n<size=9><color=#5599bb>{sublabel}</color></size>"
                : label;
        }

        if (btn != null) btn.onClick.AddListener(() => onClick?.Invoke());
        actionCallbacks.Add(onClick);
        spawnedActionButtons.Add(go);
        spawnedButtons.Add(go);  // also track in main list so ClearChoiceButtons cleans up
    }

    private void ClearActionButtons()
    {
        // spawnedActionButtons entries are also in spawnedButtons, so ClearChoiceButtons handles them
        spawnedActionButtons.Clear();
        actionCallbacks.Clear();
    }

    private void RefreshIfMapConsoleOpen()
    {
        if (currentStation?.stationType == StationType.MapConsole && stationPanel != null && stationPanel.activeSelf)
            RefreshMapConsolePanel();
    }

    private static string GetIdleContent(StationType type) => type switch
    {
        StationType.ReconBay =>
            "RECON BAY — STANDBY\n\nFly to an enemy ship in Map view\nand press [T] to initiate a scan.\n\nRecon results will appear here.",
        StationType.EnumerationBay =>
            "ENUM BAY — STANDBY\n\nComplete Recon first.\nEnumeration options will appear\nonce a target is scanned.",
        StationType.ExploitationBay =>
            "EXPLOIT BAY — STANDBY\n\nComplete Enumeration first.\nExploit choices appear here\nonce services are identified.",
        StationType.PersistenceBay =>
            "PERSIST BAY — STANDBY\n\nComplete Exploitation first.\nPersistence options appear here\nonce access is gained.",
        StationType.ResearchBay =>
            "RESEARCH BAY\n[ LOCKED ]\n\nUpgrade your ship to unlock\nthe Research Bay.",
        StationType.MapConsole =>
            "MAP CONSOLE\n\nIn Map view, press [N] to run netdiscover.\nFly within range of enemy ships.\nDiscovered IPs appear here for attacking.\n\n[Tab] — toggle Map / Ship view\n[W]   — thrust forward\n[N]   — netdiscover on/off",
        StationType.AIBay =>
            "AI BAY\n[ LOCKED ]\n\nRequires ship expansion.",
        _ => "No data available."
    };
}
