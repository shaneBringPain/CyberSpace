using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Controls the terminal panel UI.
/// - Toggle with T key when in range of a hackable ship
/// - AppendLine / ShowChoices API used by HackStageRunner
/// - Max 200 visible lines (object-pooled)
/// </summary>
public class TerminalUIController : MonoBehaviour
{
    [Header("Panel References")]
    [SerializeField] private GameObject terminalPanel;
    [SerializeField] private ScrollRect scrollRect;
    [SerializeField] private Transform lineContainer;
    [SerializeField] private TerminalLine linePrefab;
    [SerializeField] private TerminalInputHandler inputHandler;
    [SerializeField] private Slider progressBar;
    [SerializeField] private TextMeshProUGUI progressLabel;

    [Header("Settings")]
    [SerializeField] private int maxVisibleLines = 200;
    [SerializeField] private Color defaultTextColor = Color.green;

    [Header("Scan Range Indicator")]
    [SerializeField] private ShipInstance nearbyTarget;  // set by DiscoverySystem

    private ObjectPool<TerminalLine> linePool;
    private readonly Queue<TerminalLine> visibleLines = new Queue<TerminalLine>();
    private bool isOpen = false;

    void Awake()
    {
        linePool = new ObjectPool<TerminalLine>(linePrefab, lineContainer, 20);
        terminalPanel?.SetActive(false);
        progressBar?.gameObject.SetActive(false);
    }

    void Start()
    {
        EventBus.OnPlayerEnteredRange += () => EnableToggle(true);
        EventBus.OnPlayerExitedRange  += () => EnableToggle(false);
    }

    void OnDestroy()
    {
        EventBus.OnPlayerEnteredRange -= () => EnableToggle(true);
        EventBus.OnPlayerExitedRange  -= () => EnableToggle(false);
    }

    private bool toggleEnabled = false;
    private void EnableToggle(bool enabled) => toggleEnabled = enabled;

    // Called by Input System PlayerInput (Action: OpenTerminal)
    public void OnOpenTerminal(InputValue value)
    {
        if (!value.isPressed) return;
        if (!toggleEnabled && !isOpen) return;
        Toggle();
    }

    public void Toggle()
    {
        isOpen = !isOpen;
        terminalPanel?.SetActive(isOpen);
        if (isOpen)
        {
            EventBus.RaiseTerminalOpened();
            AppendLine("[CyberSpace Terminal v1.0]", Color.cyan);
            AppendLine("────────────────────────────", Color.gray);
        }
        else
        {
            EventBus.RaiseTerminalClosed();
            inputHandler?.ClearChoices();
        }
    }

    // ── Public API ────────────────────────────────────────────────────────────
    public void AppendLine(string text, Color color)
    {
        if (!isOpen) return;

        // Evict oldest line if at cap
        if (visibleLines.Count >= maxVisibleLines)
        {
            var old = visibleLines.Dequeue();
            linePool.Return(old);
        }

        var line = linePool.Get();
        line.transform.SetAsLastSibling();
        line.SetText(text, color);
        visibleLines.Enqueue(line);
        EventBus.RaiseTerminalLineAdded(text);

        // Scroll to bottom next frame
        StartCoroutine(ScrollToBottom());
    }

    public void AppendLine(string text) => AppendLine(text, defaultTextColor);

    public void AppendLines(string multiLineText, Color color)
    {
        foreach (var line in multiLineText.Split('\n'))
            AppendLine(line, color);
    }

    public void ShowChoices(ChoiceData[] choices, Action<int> onSelected)
    {
        inputHandler?.ShowChoices(choices, onSelected);
        StartCoroutine(ScrollToBottom());
    }

    public void SetGuidedMode(bool guided, int highlightIndex = -1)
    {
        if (inputHandler == null) return;
        inputHandler.GuidedMode = guided;
        inputHandler.HighlightChoiceIndex = highlightIndex;
    }

    public void ShowProgress(string toolName, float duration)
    {
        StartCoroutine(AnimateProgress(toolName, duration));
    }

    private IEnumerator AnimateProgress(string toolName, float duration)
    {
        if (progressBar == null) yield break;
        progressBar.gameObject.SetActive(true);
        if (progressLabel != null) progressLabel.text = $"Running {toolName}...";
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            progressBar.value = elapsed / duration;
            yield return null;
        }
        progressBar.value = 1f;
        yield return new WaitForSeconds(0.3f);
        progressBar.gameObject.SetActive(false);
    }

    public void SetNearbyTarget(ShipInstance target) => nearbyTarget = target;
    public void ClearNearbyTarget() => nearbyTarget = null;

    public bool IsOpen => isOpen;

    private IEnumerator ScrollToBottom()
    {
        yield return new WaitForEndOfFrame();
        if (scrollRect != null) scrollRect.verticalNormalizedPosition = 0f;
    }
}
