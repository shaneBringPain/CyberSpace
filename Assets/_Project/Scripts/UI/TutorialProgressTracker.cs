using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Displays a persistent top-right HUD overlay tracking how many tutorial ships
/// the player has compromised out of the required three.
///
/// Builds its own Canvas entirely in Awake — no inspector wiring needed.
/// Subscribes to EventBus.OnHackCompleted to count completions.
/// When all three ships are compromised the tracker shows a completion message
/// and quits the application (or exits play mode in the Editor) after a short delay.
/// </summary>
public class TutorialProgressTracker : MonoBehaviour
{
    // ── State ────────────────────────────────────────────────────────────────

    private int shipsCompromised = 0;
    private const int TotalShips = 3;

    // ── UI References (built in Awake) ────────────────────────────────────────

    private Canvas canvas;
    private TextMeshProUGUI trackerLabel;

    // ── Lifecycle ────────────────────────────────────────────────────────────

    private void Awake()
    {
        BuildUI();
        UpdateDisplay();
    }

    private void OnEnable()
    {
        EventBus.OnHackCompleted += HandleHackCompleted;
    }

    private void OnDisable()
    {
        EventBus.OnHackCompleted -= HandleHackCompleted;
    }

    // ── UI Construction ───────────────────────────────────────────────────────

    /// <summary>
    /// Procedurally builds the Canvas hierarchy so the component works when
    /// dropped on any GameObject without needing any inspector references.
    ///
    /// Hierarchy:
    ///   Canvas (ScreenSpaceOverlay, sortOrder 10)
    ///   └─ CanvasScaler (ScaleWithScreenSize, 1920×1080)
    ///      └─ TrackerPanel (top-right anchor, 350×60)
    ///         └─ TextMeshProUGUI (font 18, terminal green)
    /// </summary>
    private void BuildUI()
    {
        // ── Canvas ──────────────────────────────────────────────────────────
        GameObject canvasGO = new GameObject("TutorialProgressCanvas");
        canvasGO.transform.SetParent(transform);

        canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;

        // ── CanvasScaler ────────────────────────────────────────────────────
        CanvasScaler scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        // Raycaster required for UI interaction (harmless here, but good practice)
        canvasGO.AddComponent<GraphicRaycaster>();

        // ── TrackerPanel ────────────────────────────────────────────────────
        GameObject panelGO = new GameObject("TrackerPanel");
        panelGO.transform.SetParent(canvasGO.transform, false);

        RectTransform panelRect = panelGO.AddComponent<RectTransform>();
        // Anchor to top-right corner
        panelRect.anchorMin        = new Vector2(1f, 1f);
        panelRect.anchorMax        = new Vector2(1f, 1f);
        panelRect.pivot            = new Vector2(1f, 1f);
        panelRect.sizeDelta        = new Vector2(350f, 60f);
        panelRect.anchoredPosition = new Vector2(-20f, -20f);

        // ── Label ───────────────────────────────────────────────────────────
        GameObject labelGO = new GameObject("TrackerLabel");
        labelGO.transform.SetParent(panelGO.transform, false);

        trackerLabel = labelGO.AddComponent<TextMeshProUGUI>();
        trackerLabel.fontSize  = 18f;
        trackerLabel.color     = new Color(0.2f, 1f, 0.5f);   // terminal green
        trackerLabel.alignment = TextAlignmentOptions.TopRight;

        // Stretch label to fill the panel
        RectTransform labelRect = labelGO.GetComponent<RectTransform>();
        labelRect.anchorMin        = Vector2.zero;
        labelRect.anchorMax        = Vector2.one;
        labelRect.offsetMin        = Vector2.zero;
        labelRect.offsetMax        = Vector2.zero;

        // Leave font as null — TMP will fall back to its built-in default asset
    }

    // ── Event Handlers ────────────────────────────────────────────────────────

    private void HandleHackCompleted(ShipInstance ship)
    {
        shipsCompromised++;
        UpdateDisplay();
    }

    // ── Display Logic ─────────────────────────────────────────────────────────

    /// <summary>
    /// Refreshes the tracker label text and colour to reflect current progress.
    /// </summary>
    private void UpdateDisplay()
    {
        if (trackerLabel == null) return;

        if (shipsCompromised < TotalShips)
        {
            // Normal progress — green terminal text
            trackerLabel.text  = $"TUTORIAL SHIPS: {shipsCompromised}/{TotalShips} COMPROMISED";
            trackerLabel.color = new Color(0.2f, 1f, 0.5f);
        }
        else
        {
            // All ships compromised — bright cyan completion message
            trackerLabel.text  = "[+] TUTORIAL COMPLETE";
            trackerLabel.color = Color.cyan;
            StartCoroutine(CompleteTutorial());
        }
    }

    // ── Completion Coroutine ──────────────────────────────────────────────────

    /// <summary>
    /// Waits three seconds after the tutorial is marked complete then exits.
    /// In the Editor the play mode is stopped; in a build the application quits.
    /// </summary>
    private IEnumerator CompleteTutorial()
    {
        yield return new WaitForSeconds(3f);

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
