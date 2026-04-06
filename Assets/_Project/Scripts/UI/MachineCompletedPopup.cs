using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Displays a full-screen animated popup whenever a machine is compromised.
///
/// Builds its own Canvas entirely in Awake — no inspector wiring needed.
/// Subscribes to EventBus.OnHackCompleted and plays a scale-bounce + fade
/// animation sequence each time the event fires.
///
/// Animation sequence (ShowAnimation coroutine):
///   1. Activate canvas
///   2. Scale popup 0 → 1.2 over 0.2 s   (pop-in)
///   3. Scale 1.2 → 1.0 over 0.1 s        (settle)
///   4. Simultaneously fade backdrop alpha 0 → 0.4 over 0.2 s
///   5. Hold for 1.5 s
///   6. Fade all alpha 0 over 0.4 s        (fade-out)
///   7. Deactivate canvas
/// </summary>
public class MachineCompletedPopup : MonoBehaviour
{
    // ── UI References (built in Awake) ────────────────────────────────────────

    private Canvas           canvas;
    private Image            backdrop;
    private TextMeshProUGUI  popupText;
    private RectTransform    popupRect;

    // ── Lifecycle ────────────────────────────────────────────────────────────

    private void Awake()
    {
        BuildUI();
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
    ///   Canvas (ScreenSpaceOverlay, sortOrder 20)  — starts inactive
    ///   └─ Backdrop  (Image, black, alpha=0, full-screen)
    ///      └─ PopupText (TextMeshProUGUI, centered, size 72, bold, white)
    /// </summary>
    private void BuildUI()
    {
        // ── Canvas ──────────────────────────────────────────────────────────
        GameObject canvasGO = new GameObject("MachineCompletedCanvas");
        canvasGO.transform.SetParent(transform);

        canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode   = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;

        canvasGO.AddComponent<CanvasScaler>();      // default scale is fine for a fullscreen overlay
        canvasGO.AddComponent<GraphicRaycaster>();

        // ── Backdrop ────────────────────────────────────────────────────────
        // Full-screen semi-transparent black image behind the popup text
        GameObject backdropGO = new GameObject("Backdrop");
        backdropGO.transform.SetParent(canvasGO.transform, false);

        backdrop       = backdropGO.AddComponent<Image>();
        backdrop.color = new Color(0f, 0f, 0f, 0f);   // starts fully transparent

        RectTransform backdropRect = backdropGO.GetComponent<RectTransform>();
        // Stretch to fill the entire canvas
        backdropRect.anchorMin = Vector2.zero;
        backdropRect.anchorMax = Vector2.one;
        backdropRect.offsetMin = Vector2.zero;
        backdropRect.offsetMax = Vector2.zero;

        // ── Popup Text ───────────────────────────────────────────────────────
        // Centred label that scales in for the pop animation
        GameObject textGO = new GameObject("PopupText");
        textGO.transform.SetParent(backdropGO.transform, false);

        popupText           = textGO.AddComponent<TextMeshProUGUI>();
        popupText.text      = "MACHINE\nCOMPLETED";
        popupText.fontSize  = 72f;
        popupText.fontStyle = FontStyles.Bold;
        popupText.color     = Color.white;
        popupText.alignment = TextAlignmentOptions.Center;

        popupRect            = textGO.GetComponent<RectTransform>();
        // Anchor to the centre of the backdrop
        popupRect.anchorMin        = new Vector2(0.5f, 0.5f);
        popupRect.anchorMax        = new Vector2(0.5f, 0.5f);
        popupRect.pivot            = new Vector2(0.5f, 0.5f);
        popupRect.sizeDelta        = new Vector2(800f, 300f);
        popupRect.anchoredPosition = Vector2.zero;
        popupRect.localScale       = Vector3.zero;   // hidden until animation starts

        // Canvas starts inactive; activated per-play in ShowAnimation
        canvas.gameObject.SetActive(false);
    }

    // ── Event Handlers ────────────────────────────────────────────────────────

    private void HandleHackCompleted(ShipInstance ship)
    {
        Show();
    }

    // ── Public API ────────────────────────────────────────────────────────────

    /// <summary>
    /// Triggers the popup animation. Safe to call multiple times — each call
    /// will interrupt the previous animation and restart from the beginning.
    /// </summary>
    public void Show()
    {
        StopAllCoroutines();
        StartCoroutine(ShowAnimation());
    }

    // ── Animation Coroutine ───────────────────────────────────────────────────

    /// <summary>
    /// Full popup animation: scale-bounce in, hold, then fade out.
    /// </summary>
    private IEnumerator ShowAnimation()
    {
        // ── 1. Activate canvas and reset state ───────────────────────────────
        canvas.gameObject.SetActive(true);
        popupRect.localScale = Vector3.zero;
        backdrop.color       = new Color(0f, 0f, 0f, 0f);
        popupText.color      = Color.white;

        // ── 2. Scale popup 0 → 1.2 over 0.2 s  (pop-in) ────────────────────
        yield return LerpScale(Vector3.zero, Vector3.one * 1.2f, 0.2f);

        // ── 3. Scale 1.2 → 1.0 over 0.1 s  (settle) ────────────────────────
        yield return LerpScale(Vector3.one * 1.2f, Vector3.one, 0.1f);

        // ── 4. Fade backdrop alpha 0 → 0.4 over 0.2 s (retroactive overlay) ─
        // Note: this runs concurrently via a sub-coroutine launched alongside
        // the settle step, but given the settle is very short we run it after
        // to keep coroutine logic readable and avoid nested StartCoroutine calls.
        yield return LerpBackdropAlpha(0f, 0.4f, 0.2f);

        // ── 5. Hold for 1.5 s ───────────────────────────────────────────────
        yield return new WaitForSeconds(1.5f);

        // ── 6. Fade all alpha to 0 over 0.4 s ───────────────────────────────
        float elapsed  = 0f;
        float duration = 0.4f;

        Color startBackdrop = backdrop.color;
        Color startText     = popupText.color;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t  = Mathf.Clamp01(elapsed / duration);

            backdrop.color  = new Color(startBackdrop.r, startBackdrop.g, startBackdrop.b,
                                        Mathf.Lerp(startBackdrop.a, 0f, t));
            popupText.color = new Color(startText.r, startText.g, startText.b,
                                        Mathf.Lerp(startText.a, 0f, t));
            yield return null;
        }

        // Ensure final values are exact
        backdrop.color  = new Color(0f, 0f, 0f, 0f);
        popupText.color = new Color(1f, 1f, 1f, 0f);

        // ── 7. Deactivate canvas ─────────────────────────────────────────────
        canvas.gameObject.SetActive(false);
    }

    // ── Helper Coroutines ─────────────────────────────────────────────────────

    /// <summary>Lerps popupRect.localScale between two values over <paramref name="duration"/> seconds.</summary>
    private IEnumerator LerpScale(Vector3 from, Vector3 to, float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed          += Time.deltaTime;
            popupRect.localScale = Vector3.Lerp(from, to, Mathf.Clamp01(elapsed / duration));
            yield return null;
        }
        popupRect.localScale = to;
    }

    /// <summary>Lerps backdrop Image alpha between two values over <paramref name="duration"/> seconds.</summary>
    private IEnumerator LerpBackdropAlpha(float from, float to, float duration)
    {
        float elapsed = 0f;
        Color c       = backdrop.color;
        while (elapsed < duration)
        {
            elapsed    += Time.deltaTime;
            c.a         = Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / duration));
            backdrop.color = c;
            yield return null;
        }
        c.a            = to;
        backdrop.color = c;
    }
}
