using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Draws a circle around the player ship in Map mode showing the hack scan range.
/// N key toggles netdiscover mode — without it, ships cannot be associated with IPs.
/// Pulsing colour indicates ship-in-range state.
/// </summary>
[RequireComponent(typeof(LineRenderer))]
public class ScanRangeIndicator : MonoBehaviour
{
    // ── Global state ──────────────────────────────────────────────────────────
    public static bool  IsActive  { get; private set; } = false;
    public static bool  IsLocked  { get; private set; } = false;  // true = depleted, must regen to 1 before reuse
    public static float Stamina   { get; private set; } = 1f;     // 0..1

    private const float DrainRate = 1f / 60f;   // empties in 60s while active
    private const float RegenRate = 1f / 90f;   // refills in 90s while inactive

    [Header("Circle")]
    [SerializeField] private int    segments    = 64;
    [SerializeField] private float  lineWidth   = 0.06f;

    [Header("Colour")]
    [SerializeField] private Color  idleColor      = new Color(0.3f, 0.7f, 1f, 0.35f);
    [SerializeField] private Color  activeColor    = new Color(0.3f, 1f,   0.5f, 0.7f);
    [SerializeField] private Color  inactiveColor  = new Color(0.4f, 0.4f, 0.4f, 0.15f);
    [SerializeField] private float  pulseSpeed     = 1.5f;

    private LineRenderer lr;
    private ShipStats    playerStats;
    private bool         shipInRange  = false;
    private bool         inMapMode    = false;

    // Named handlers so we can un-subscribe properly
    private System.Action onEnteredRange;
    private System.Action onExitedRange;

    void Awake()
    {
        lr = GetComponent<LineRenderer>();
        lr.useWorldSpace    = false;
        lr.loop             = true;
        lr.widthMultiplier  = lineWidth;
        lr.material         = new Material(Shader.Find("Sprites/Default"));
        lr.positionCount    = segments;
        lr.sortingOrder     = 10;
    }

    void Start()
    {
        playerStats = GetComponent<ShipStats>();

        onEnteredRange = () => shipInRange = true;
        onExitedRange  = () => { shipInRange = false; };

        EventBus.OnViewModeChanged    += OnViewModeChanged;
        EventBus.OnPlayerEnteredRange += onEnteredRange;
        EventBus.OnPlayerExitedRange  += onExitedRange;

        inMapMode  = ViewModeManager.Instance?.CurrentMode == ViewModeManager.ViewMode.Map;
        lr.enabled = inMapMode;
    }

    void OnDestroy()
    {
        EventBus.OnViewModeChanged    -= OnViewModeChanged;
        EventBus.OnPlayerEnteredRange -= onEnteredRange;
        EventBus.OnPlayerExitedRange  -= onExitedRange;
    }

    private void OnViewModeChanged(ViewModeManager.ViewMode mode)
    {
        inMapMode  = mode == ViewModeManager.ViewMode.Map;
        lr.enabled = inMapMode;
        if (!inMapMode) shipInRange = false;
    }

    void Update()
    {
        if (!inMapMode) return;

        // N key — toggle netdiscover (blocked while locked)
        if (Keyboard.current != null && Keyboard.current.nKey.wasPressedThisFrame)
        {
            if (IsActive)   StopNetdiscover();
            else if (!IsLocked) StartNetdiscover();
        }

        if (IsActive)
        {
            // Drain stamina while active
            Stamina -= DrainRate * Time.deltaTime;
            if (Stamina <= 0f)
            {
                Stamina  = 0f;
                IsLocked = true;
                StopNetdiscover();   // auto-stop when drained
            }
            EventBus.RaiseNetdiscoverStaminaUpdated(Stamina, IsLocked);
        }
        else if (Stamina < 1f)
        {
            // Regen stamina while inactive
            Stamina += RegenRate * Time.deltaTime;
            if (Stamina >= 1f)
            {
                Stamina  = 1f;
                IsLocked = false;   // fully recharged — unlock
            }
            EventBus.RaiseNetdiscoverStaminaUpdated(Stamina, IsLocked);
        }

        DrawRing(playerStats != null ? playerStats.effectiveDiscoveryRange : 10f);
    }

    private void StartNetdiscover()
    {
        IsActive = true;

        // If a ship is already in range, discover it immediately
        var inRange = DiscoverySystem.Instance?.ShipInHackRange;
        if (inRange != null)
            DiscoveredHostsManager.Instance?.AddHost(inRange);

        EventBus.RaiseNetdiscoverToggled(true);
        EventBus.RaiseNetdiscoverStaminaUpdated(Stamina, IsLocked);
    }

    private void StopNetdiscover()
    {
        IsActive    = false;
        shipInRange = false;
        EventBus.RaiseNetdiscoverToggled(false);
        EventBus.RaiseNetdiscoverStaminaUpdated(Stamina, IsLocked);
    }

    private void DrawRing(float radius)
    {
        float pulse = Mathf.Sin(Time.time * pulseSpeed) * 0.5f + 0.5f;

        Color col;
        if (!IsActive)
        {
            col = Color.Lerp(inactiveColor * 0.5f, inactiveColor, pulse * 0.4f);
        }
        else if (shipInRange)
        {
            col = Color.Lerp(idleColor, activeColor, pulse);
        }
        else
        {
            col = Color.Lerp(idleColor * 0.6f, idleColor, pulse * 0.5f);
        }

        lr.startColor = col;
        lr.endColor   = col;

        for (int i = 0; i < segments; i++)
        {
            float angle = i / (float)segments * Mathf.PI * 2f;
            lr.SetPosition(i, new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0f));
        }
    }
}
