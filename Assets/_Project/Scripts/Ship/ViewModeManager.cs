using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public enum ViewMode { Map, ShipInterior }

/// <summary>
/// Manages two-camera toggle between Map mode (flying) and Ship Interior mode (hacking bays).
/// Tab key toggles. MapCamera lives at y=0, ShipCamera at y=-100.
///
/// Wire up in scene: assign mapCamera, shipCamera, mapModeRoot, shipModeRoot.
/// </summary>
public class ViewModeManager : MonoBehaviour
{
    public static ViewModeManager Instance { get; private set; }
    public static event Action<ViewMode> OnViewModeChanged;

    [Header("Cameras")]
    [SerializeField] private Camera mapCamera;
    [SerializeField] private Camera shipCamera;

    [Header("Scene Roots")]
    [SerializeField] private GameObject mapModeRoot;     // player ship + space background
    [SerializeField] private GameObject shipModeRoot;    // interior layout

    [Header("Transition")]
    [SerializeField] private float transitionTime = 0.3f;

    public ViewMode CurrentMode { get; private set; } = ViewMode.Map;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Start()
    {
        ApplyMode(ViewMode.Map, instant: true);
    }

    // Called by Input System PlayerInput (Action: ToggleView)
    public void OnToggleView(InputValue value)
    {
        if (!value.isPressed) return;
        ToggleMode();
    }

    public void ToggleMode()
    {
        var next = CurrentMode == ViewMode.Map ? ViewMode.ShipInterior : ViewMode.Map;
        StartCoroutine(TransitionTo(next));
    }

    public void SetMode(ViewMode mode)
    {
        if (mode == CurrentMode) return;
        StartCoroutine(TransitionTo(mode));
    }

    private IEnumerator TransitionTo(ViewMode target)
    {
        // Fade out
        float elapsed = 0f;
        while (elapsed < transitionTime * 0.5f)
        {
            elapsed += Time.deltaTime;
            yield return null;
        }

        ApplyMode(target, instant: false);

        // Fade in
        elapsed = 0f;
        while (elapsed < transitionTime * 0.5f)
        {
            elapsed += Time.deltaTime;
            yield return null;
        }
    }

    private void ApplyMode(ViewMode mode, bool instant)
    {
        CurrentMode = mode;

        bool inMap = mode == ViewMode.Map;
        if (mapCamera  != null) mapCamera.gameObject.SetActive(inMap);
        if (shipCamera != null) shipCamera.gameObject.SetActive(!inMap);
        if (mapModeRoot  != null) mapModeRoot.SetActive(inMap);
        if (shipModeRoot != null) shipModeRoot.SetActive(!inMap);

        OnViewModeChanged?.Invoke(mode);
    }
}
