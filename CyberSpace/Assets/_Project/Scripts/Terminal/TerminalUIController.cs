using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Manages the background hack log (text output only).
/// - Log panel can be toggled with L key for debugging
/// - All player choices are made inside ship bays, not here
/// </summary>
public class TerminalUIController : MonoBehaviour
{
    [Header("Log Panel (background output)")]
    [SerializeField] private GameObject terminalPanel;
    [SerializeField] private ScrollRect scrollRect;
    [SerializeField] private Transform  lineContainer;
    [SerializeField] private TerminalLine linePrefab;

    [Header("Settings")]
    [SerializeField] private int   maxVisibleLines  = 200;
    [SerializeField] private Color defaultTextColor = Color.green;

    private ObjectPool<TerminalLine>  linePool;
    private readonly Queue<TerminalLine> visibleLines = new Queue<TerminalLine>();
    private bool logOpen = false;

    void Awake()
    {
        if (linePrefab != null)
            linePool = new ObjectPool<TerminalLine>(linePrefab, lineContainer, 20);
        terminalPanel?.SetActive(false);
    }

    void Update()
    {
        var kb = Keyboard.current;
        if (kb == null) return;

        // L key → toggle log panel (debug / info)
        if (kb.lKey.wasPressedThisFrame)
            ToggleLog();
    }

    // ── Log panel ─────────────────────────────────────────────────────────────

    private void ToggleLog()
    {
        logOpen = !logOpen;
        terminalPanel?.SetActive(logOpen);
        if (logOpen) StartCoroutine(ScrollToBottom());
    }

    // ── Public API (used by HackStageRunner) ──────────────────────────────────

    public void AppendLine(string text, Color color)
    {
        if (linePool == null) return;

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

        if (logOpen)
            StartCoroutine(ScrollToBottom());
    }

    public void AppendLine(string text) => AppendLine(text, defaultTextColor);

    public void AppendLines(string multiLineText, Color color)
    {
        foreach (var line in multiLineText.Split('\n'))
            AppendLine(line, color);
    }

    // Stub — choices no longer live in terminal
    public void ShowChoices(ChoiceData[] choices, Action<int> onSelected) { }
    public void SetGuidedMode(bool guided, int highlightIndex = -1) { }

    public bool IsOpen => logOpen;

    // ── Toast notification (brief on-screen message) ──────────────────────────
    // Wired by ScanHUD — falls back to log if HUD unavailable
    private void ShowToast(string msg)
    {
        if (ScanHUD.Instance != null)
            ScanHUD.Instance.ShowToast(msg);
        else
            Debug.Log($"[Terminal] {msg}");
    }

    private IEnumerator ScrollToBottom()
    {
        yield return new WaitForEndOfFrame();
        if (scrollRect != null) scrollRect.verticalNormalizedPosition = 0f;
    }
}
