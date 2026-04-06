using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Manages switching between Ship Interior mode and Map (space) mode.
/// Ship mode = default; player sees themselves in the cockpit.
/// Map mode  = top-down space view for flying.
/// Toggle with Tab. Transition uses zoom + fade for seamless feel.
/// </summary>
public class ViewModeManager : MonoBehaviour
{
    public static ViewModeManager Instance { get; private set; }

    public enum ViewMode { Ship, Map }

    [Header("Cameras")]
    [SerializeField] private Camera mapCamera;
    [SerializeField] private Camera shipCamera;

    [Header("Root Objects")]
    [SerializeField] private GameObject mapModeRoot;
    [SerializeField] private GameObject shipModeRoot;

    [Header("UI")]
    [SerializeField] private GameObject mapModeHUD;
    [SerializeField] private GameObject shipModeHUD;
    [SerializeField] private TMPro.TextMeshProUGUI modeLabel;

    [Header("Transition")]
    [SerializeField] private Image fadeOverlay;        // full-screen black Image on top canvas
    [SerializeField] private float fadeDuration = 0.3f;
    [SerializeField] private float zoomDuration = 0.4f;
    [SerializeField] private float shipOrthoSize = 7f;
    [SerializeField] private float mapOrthoSize  = 15f;

    public ViewMode CurrentMode { get; private set; } = ViewMode.Ship;
    private bool transitioning = false;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Start()
    {
        if (fadeOverlay != null) SetFadeAlpha(0f);
        ApplyModeImmediate(ViewMode.Ship);
    }

    void Update()
    {
        if (!transitioning && Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame)
            ToggleMode();
    }

    public void ToggleMode() => SetMode(CurrentMode == ViewMode.Ship ? ViewMode.Map : ViewMode.Ship);

    public void SetMode(ViewMode mode)
    {
        if (!transitioning && mode != CurrentMode)
            StartCoroutine(TransitionTo(mode));
    }

    // ── Transition ────────────────────────────────────────────────────────────
    private IEnumerator TransitionTo(ViewMode target)
    {
        transitioning = true;
        bool toMap = target == ViewMode.Map;

        // 1. Zoom active camera toward portal size while fading out
        Camera activeCamera = toMap ? shipCamera : mapCamera;
        float startSize = activeCamera != null ? activeCamera.orthographicSize : (toMap ? shipOrthoSize : mapOrthoSize);
        float midSize   = toMap ? mapOrthoSize * 0.3f : shipOrthoSize * 3f; // zoom direction

        yield return StartCoroutine(ZoomAndFade(activeCamera, startSize, midSize, fadeDuration, 0f, 1f));

        // 2. Swap at peak of fade (fully black)
        ApplyModeImmediate(target);

        // 3. Set incoming camera to opposite zoom, then zoom back out while fading in
        Camera newCamera = toMap ? mapCamera : shipCamera;
        float endSize = toMap ? mapOrthoSize : shipOrthoSize;
        if (newCamera != null) newCamera.orthographicSize = toMap ? shipOrthoSize * 0.3f : mapOrthoSize * 3f;

        yield return StartCoroutine(ZoomAndFade(newCamera, newCamera != null ? newCamera.orthographicSize : endSize, endSize, zoomDuration, 1f, 0f));

        transitioning = false;
    }

    private IEnumerator ZoomAndFade(Camera cam, float fromSize, float toSize, float duration, float fadeFrom, float fadeTo)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / duration);
            if (cam != null) cam.orthographicSize = Mathf.Lerp(fromSize, toSize, t);
            SetFadeAlpha(Mathf.Lerp(fadeFrom, fadeTo, t));
            yield return null;
        }
        if (cam != null) cam.orthographicSize = toSize;
        SetFadeAlpha(fadeTo);
    }

    private void SetFadeAlpha(float alpha)
    {
        if (fadeOverlay == null) return;
        var c = fadeOverlay.color;
        fadeOverlay.color = new Color(c.r, c.g, c.b, alpha);
    }

    // ── Immediate (no transition) ─────────────────────────────────────────────
    private void ApplyModeImmediate(ViewMode mode)
    {
        CurrentMode = mode;
        bool isMap = mode == ViewMode.Map;

        if (mapCamera  != null) mapCamera.enabled  = isMap;
        if (shipCamera != null) shipCamera.enabled = !isMap;

        if (mapModeRoot  != null) mapModeRoot.SetActive(isMap);
        if (shipModeRoot != null) shipModeRoot.SetActive(!isMap);

        if (mapModeHUD  != null) mapModeHUD.SetActive(isMap);
        if (shipModeHUD != null) shipModeHUD.SetActive(!isMap);

        if (modeLabel != null)
            modeLabel.text = isMap ? "[MAP]  Tab = Ship" : "[SHIP]  Tab = Map";

        EventBus.RaiseViewModeChanged(mode);
    }
}
