using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Bottom-center toast overlay that surfaces important game events to the player
/// without blocking gameplay.
///
/// Builds its own Canvas entirely in Awake — no inspector wiring needed.
/// Subscribes to:
///   • EventBus.OnStageCompleted  — prints a directional phase-transition hint
///   • EventBus.OnEnemyDiscovered — prints "TARGET ACQUIRED"
///
/// Each new toast cancels any in-flight fade so messages never overlap.
///
/// Hierarchy built in Awake:
///   Canvas (ScreenSpaceOverlay, sortOrder 5)
///   └─ ToastArea (bottom-center anchor, y=+120 from bottom, 600×60)
///      └─ ToastText (TextMeshProUGUI, center-aligned, font 20, starts invisible)
/// </summary>
public class ScanHUD : MonoBehaviour
{
    // ── UI References (built in Awake) ────────────────────────────────────────

    private Canvas          canvas;
    private TextMeshProUGUI toastText;
    private RectTransform   toastArea;

    // Tracks the currently running fade coroutine so it can be cancelled
    private Coroutine activeToast;

    // Terminal-green colour reused for all phase-transition toasts
    private static readonly Color PhaseColor = new Color(0.2f, 1f, 0.5f);

    // ── Lifecycle ────────────────────────────────────────────────────────────

    private void Awake()
    {
        BuildUI();
    }

    private void OnEnable()
    {
        EventBus.OnStageCompleted   += HandleStageCompleted;
        EventBus.OnEnemyDiscovered  += HandleEnemyDiscovered;
    }

    private void OnDisable()
    {
        EventBus.OnStageCompleted   -= HandleStageCompleted;
        EventBus.OnEnemyDiscovered  -= HandleEnemyDiscovered;
    }

    // ── UI Construction ───────────────────────────────────────────────────────

    /// <summary>
    /// Procedurally builds the Canvas hierarchy so the component works when
    /// dropped on any GameObject without needing any inspector references.
    /// </summary>
    private void BuildUI()
    {
        // ── Canvas ──────────────────────────────────────────────────────────
        GameObject canvasGO = new GameObject("ScanHUDCanvas");
        canvasGO.transform.SetParent(transform);

        canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode   = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 5;

        CanvasScaler scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode        = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight  = 0.5f;

        canvasGO.AddComponent<GraphicRaycaster>();

        // ── ToastArea ────────────────────────────────────────────────────────
        // Anchored to bottom-centre of the screen, raised 120 px from the edge
        GameObject areaGO = new GameObject("ToastArea");
        areaGO.transform.SetParent(canvasGO.transform, false);

        toastArea = areaGO.AddComponent<RectTransform>();
        toastArea.anchorMin        = new Vector2(0.5f, 0f);
        toastArea.anchorMax        = new Vector2(0.5f, 0f);
        toastArea.pivot            = new Vector2(0.5f, 0f);
        toastArea.sizeDelta        = new Vector2(600f, 60f);
        toastArea.anchoredPosition = new Vector2(0f, 120f);

        // ── ToastText ────────────────────────────────────────────────────────
        GameObject textGO = new GameObject("ToastText");
        textGO.transform.SetParent(areaGO.transform, false);

        toastText           = textGO.AddComponent<TextMeshProUGUI>();
        toastText.fontSize  = 20f;
        toastText.alignment = TextAlignmentOptions.Center;
        toastText.color     = new Color(1f, 1f, 1f, 0f);  // starts fully transparent

        // Stretch text to fill the toast area
        RectTransform textRect = textGO.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;
    }

    // ── Public API ────────────────────────────────────────────────────────────

    /// <summary>
    /// Displays a toast message in the given colour for the specified duration.
    /// Any currently running toast is immediately cancelled before the new one starts.
    /// </summary>
    /// <param name="message">Text to display.</param>
    /// <param name="color">Opaque display colour (alpha is controlled by the fade coroutine).</param>
    /// <param name="duration">Total time the toast is visible before fully fading out.</param>
    public void ShowToast(string message, Color color, float duration = 2.5f)
    {
        // Cancel any in-flight fade
        if (activeToast != null)
        {
            StopCoroutine(activeToast);
            activeToast = null;
        }

        toastText.text  = message;
        toastText.color = new Color(color.r, color.g, color.b, 1f); // fully opaque immediately
        activeToast     = StartCoroutine(FadeToast(duration));
    }

    // ── Event Handlers ────────────────────────────────────────────────────────

    /// <summary>
    /// Receives stage-completion events from EventBus and shows a directional
    /// hint guiding the player to the next area.
    /// </summary>
    private void HandleStageCompleted(HackSession session, HackPhase phase)
    {
        OnStageCompleted(session, phase);
    }

    /// <summary>
    /// Shows a "TARGET ACQUIRED" toast whenever an enemy ship is first discovered.
    /// </summary>
    private void HandleEnemyDiscovered(ShipInstance ship)
    {
        ShowToast("TARGET ACQUIRED", Color.red);
    }

    // ── Stage Phase Dispatch ──────────────────────────────────────────────────

    /// <summary>
    /// Maps each completed <see cref="HackPhase"/> to an appropriate directional
    /// hint and triggers the toast overlay.
    /// </summary>
    private void OnStageCompleted(HackSession session, HackPhase phase)
    {
        string message;

        switch (phase)
        {
            case HackPhase.Recon:
                message = "[+] RECON COMPLETE — Head to Enumeration Bay";
                break;

            case HackPhase.Enumeration:
                message = "[+] ENUM COMPLETE — Head to Exploitation Bay";
                break;

            case HackPhase.Exploitation:
                message = "[+] EXPLOIT COMPLETE — Head to Persistence Bay";
                break;

            case HackPhase.Persistence:
                message = "[+] PERSISTENCE — Machine Compromised!";
                break;

            default:
                // Unrecognised phase — show a generic notification
                message = $"[+] {phase} COMPLETE";
                break;
        }

        ShowToast(message, PhaseColor);
    }

    // ── Fade Coroutine ────────────────────────────────────────────────────────

    /// <summary>
    /// Holds the toast fully visible for 70 % of its duration then linearly
    /// fades alpha to zero over the remaining 30 %.
    /// </summary>
    private IEnumerator FadeToast(float duration)
    {
        float holdTime = duration * 0.7f;
        float fadeTime = duration * 0.3f;

        // ── Hold phase ───────────────────────────────────────────────────────
        yield return new WaitForSeconds(holdTime);

        // ── Fade phase ───────────────────────────────────────────────────────
        float elapsed = 0f;
        Color c       = toastText.color;

        while (elapsed < fadeTime)
        {
            elapsed    += Time.deltaTime;
            c.a         = Mathf.Lerp(1f, 0f, Mathf.Clamp01(elapsed / fadeTime));
            toastText.color = c;
            yield return null;
        }

        // Ensure the text is fully hidden when done
        c.a             = 0f;
        toastText.color = c;
        activeToast     = null;
    }
}
