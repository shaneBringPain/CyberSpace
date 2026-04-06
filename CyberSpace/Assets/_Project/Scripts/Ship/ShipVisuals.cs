using UnityEngine;

/// <summary>
/// Drives the visual presentation of an enemy ship based on its <see cref="ShipState"/>.
///
/// Responsibilities:
///   • Maintains a "GlowLayer" child object whose SpriteRenderer provides a halo effect.
///   • Responds to EventBus hack events (OnHackStarted, OnHackCompleted, OnHackFailed)
///     so the visuals stay in sync even when state changes originate elsewhere.
///   • Pulses the glow alpha in Update for Discovered and Hacking states.
///
/// Attach alongside <see cref="ShipInstance"/> — the RequireComponent attribute enforces this.
/// </summary>
[RequireComponent(typeof(ShipInstance))]
public class ShipVisuals : MonoBehaviour
{
    // ── Inspector tweaks ──────────────────────────────────────────────────────
    [Header("Glow Settings")]
    [Tooltip("Uniform scale applied to the glow layer sprite renderer transform.")]
    [SerializeField] private float glowScale = 1.2f;

    [Tooltip("Alpha of the glow sprite when in the Hacked (steady) state.")]
    [SerializeField] private float hackedGlowAlpha = 0.35f;

    [Tooltip("Pulse alpha range for Discovered state: min → max.")]
    [SerializeField] private float discoveredAlphaMin = 0.10f;
    [SerializeField] private float discoveredAlphaMax = 0.35f;

    [Tooltip("Pulse speed multiplier for Discovered state.")]
    [SerializeField] private float discoveredPulseSpeed = 2f;

    [Tooltip("Pulse speed multiplier for Hacking state (faster than Discovered).")]
    [SerializeField] private float hackingPulseSpeed = 4f;

    // ── Colour palette for each state ─────────────────────────────────────────
    private static readonly Color _glowDiscovered = Color.red;
    private static readonly Color _glowHacking    = Color.yellow;
    private static readonly Color _glowHacked      = Color.cyan;

    // ── Private references ────────────────────────────────────────────────────
    private ShipInstance       _ship;
    private SpriteRenderer     _mainRenderer;
    private SpriteRenderer     _glowRenderer;

    // Current tracked state — used by Update to decide whether to pulse
    private ShipState _currentState = ShipState.Hidden;

    // ═════════════════════════════════════════════════════════════════════════
    //  UNITY LIFECYCLE
    // ═════════════════════════════════════════════════════════════════════════

    private void Awake()
    {
        _ship = GetComponent<ShipInstance>();
        _mainRenderer = GetComponent<SpriteRenderer>();
    }

    private void Start()
    {
        EnsureGlowLayer();

        // Sync visuals to whatever state the ship already has
        // (handles cases where ShipInstance sets state before this component starts)
        _currentState = _ship.State;
        ApplyStateImmediate(_currentState);
    }

    private void OnEnable()
    {
        EventBus.OnHackStarted   += HandleHackStarted;
        EventBus.OnHackCompleted += HandleHackCompleted;
        EventBus.OnHackFailed    += HandleHackFailed;
    }

    private void OnDisable()
    {
        EventBus.OnHackStarted   -= HandleHackStarted;
        EventBus.OnHackCompleted -= HandleHackCompleted;
        EventBus.OnHackFailed    -= HandleHackFailed;
    }

    private void Update()
    {
        // Only Discovered and Hacking states need per-frame pulse updates.
        // Hacked is steady; Hidden is invisible — no work needed for those.
        switch (_currentState)
        {
            case ShipState.Discovered:
                SetGlowAlpha(PulseAlpha(discoveredPulseSpeed));
                break;

            case ShipState.Hacking:
                SetGlowAlpha(PulseAlpha(hackingPulseSpeed));
                break;
        }
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  PUBLIC API
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Explicitly transitions the visuals to <paramref name="state"/>.
    /// Safe to call from external systems (e.g. DiscoverySystem, FleetManager).
    /// </summary>
    public void SetState(ShipState state)
    {
        if (_currentState == state) return;
        _currentState = state;
        ApplyStateImmediate(state);
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  EVENT HANDLERS
    // ═════════════════════════════════════════════════════════════════════════

    // Only respond to events that concern *this* ship
    private void HandleHackStarted(ShipInstance ship)
    {
        if (ship == _ship) SetState(ShipState.Hacking);
    }

    private void HandleHackCompleted(ShipInstance ship)
    {
        if (ship == _ship) SetState(ShipState.Hacked);
    }

    private void HandleHackFailed(ShipInstance ship)
    {
        // Hack failed → revert to Discovered (ShipInstance.FailHack does the same)
        if (ship == _ship) SetState(ShipState.Discovered);
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  PRIVATE HELPERS
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Immediately applies non-animated properties for <paramref name="state"/>.
    /// (Animated properties — pulse — are handled each frame in Update.)
    /// </summary>
    private void ApplyStateImmediate(ShipState state)
    {
        switch (state)
        {
            case ShipState.Hidden:
                SetMainAlpha(0f);
                SetGlowColor(_glowDiscovered, 0f); // colour irrelevant, alpha = 0
                break;

            case ShipState.Discovered:
                SetMainAlpha(1f);
                SetGlowColor(_glowDiscovered, PulseAlpha(discoveredPulseSpeed));
                break;

            case ShipState.Hacking:
                SetMainAlpha(1f);
                SetGlowColor(_glowHacking, PulseAlpha(hackingPulseSpeed));
                break;

            case ShipState.Hacked:
                SetMainAlpha(1f);
                SetGlowColor(_glowHacked, hackedGlowAlpha);
                break;
        }
    }

    /// <summary>
    /// Returns an alpha value that oscillates between discoveredAlphaMin and
    /// discoveredAlphaMax using a sine wave driven by Time.time.
    /// </summary>
    private float PulseAlpha(float speed)
    {
        // Mathf.Sin returns [-1, 1]; remap to [0, 1] then scale to [min, max]
        float t = (Mathf.Sin(Time.time * speed) + 1f) * 0.5f;
        return Mathf.Lerp(discoveredAlphaMin, discoveredAlphaMax, t);
    }

    /// <summary>Sets the glow renderer's colour and alpha in one call.</summary>
    private void SetGlowColor(Color color, float alpha)
    {
        if (_glowRenderer == null) return;
        color.a = alpha;
        _glowRenderer.color = color;
    }

    /// <summary>Sets only the glow renderer's alpha, preserving its current colour.</summary>
    private void SetGlowAlpha(float alpha)
    {
        if (_glowRenderer == null) return;
        Color c = _glowRenderer.color;
        c.a = alpha;
        _glowRenderer.color = c;
    }

    /// <summary>Sets the main sprite renderer's alpha, preserving its current colour.</summary>
    private void SetMainAlpha(float alpha)
    {
        if (_mainRenderer == null) return;
        Color c = _mainRenderer.color;
        c.a = alpha;
        _mainRenderer.color = c;
    }

    /// <summary>
    /// Finds or creates the "GlowLayer" child GameObject and configures its
    /// <see cref="SpriteRenderer"/> to mirror the main sprite at a larger scale.
    /// </summary>
    private void EnsureGlowLayer()
    {
        // Search for an existing child named "GlowLayer"
        Transform existing = transform.Find("GlowLayer");

        GameObject glowGO;
        if (existing != null)
        {
            glowGO = existing.gameObject;
        }
        else
        {
            glowGO = new GameObject("GlowLayer");
            glowGO.transform.SetParent(transform, false);
        }

        // Scale the glow slightly larger than the parent so it peeks out as a halo
        glowGO.transform.localScale = Vector3.one * glowScale;

        // Ensure the glow renders behind the main sprite
        // (sortingOrder one less so the main sprite sits on top)
        _glowRenderer = glowGO.GetComponent<SpriteRenderer>();
        if (_glowRenderer == null)
            _glowRenderer = glowGO.AddComponent<SpriteRenderer>();

        // Mirror the main sprite
        if (_mainRenderer != null)
        {
            _glowRenderer.sprite         = _mainRenderer.sprite;
            _glowRenderer.sortingLayerID = _mainRenderer.sortingLayerID;
            _glowRenderer.sortingOrder   = _mainRenderer.sortingOrder - 1;
        }

        // Start fully transparent
        Color startColor = _glowRenderer.color;
        startColor.a = 0f;
        _glowRenderer.color = startColor;
    }
}
