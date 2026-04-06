using UnityEngine;

public enum ShipState { Hidden, Discovered, Hacking, Hacked }

/// <summary>
/// MonoBehaviour on every enemy ship prefab.
/// Holds runtime state and reference to ShipData definition.
/// </summary>
public class ShipInstance : MonoBehaviour
{
    [Header("Definition")]
    public ShipData data;

    [Header("Tutorial / Debug")]
    [Tooltip("Start this ship in Discovered state (visible without flying near it).")]
    public bool startDiscovered = false;

    // Runtime state
    public ShipState State { get; private set; } = ShipState.Hidden;
    public bool IsInPlayerRange { get; private set; }
    public string TargetIP { get; private set; }

    private SpriteRenderer          spriteRenderer;
    private HackSession             activeHackSession;
    private TMPro.TextMeshPro       ipLabel;

    void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (data != null && spriteRenderer != null)
        {
            if (data.shipSprite != null)
                spriteRenderer.sprite = data.shipSprite;
            spriteRenderer.color = data.shipColor;
        }
        SetVisible(startDiscovered);
        if (startDiscovered) State = ShipState.Discovered;

        // Generate a deterministic but varied private IP per ship instance
        TargetIP = GeneratePrivateIP();
    }

    private string GeneratePrivateIP()
    {
        // Use instance ID as seed for deterministic IP per ship
        var rng = new System.Random(GetInstanceID());
        int subnet = rng.Next(0, 3);
        return subnet switch
        {
            0 => $"10.{rng.Next(1,255)}.{rng.Next(1,255)}.{rng.Next(2,254)}",
            1 => $"172.{rng.Next(16,32)}.{rng.Next(1,255)}.{rng.Next(2,254)}",
            _ => $"192.168.{rng.Next(1,255)}.{rng.Next(2,254)}"
        };
    }

    void Start()
    {
        // Self-register with DiscoverySystem so manually placed ships are tracked
        DiscoverySystem.Instance?.RegisterShip(this);
        EventBus.OnHostNetdiscovered += OnHostNetdiscovered;
        EventBus.OnViewModeChanged   += OnIPLabelViewModeChanged;
    }

    void OnDestroy()
    {
        EventBus.OnHostNetdiscovered -= OnHostNetdiscovered;
        EventBus.OnViewModeChanged   -= OnIPLabelViewModeChanged;
    }

    private void OnHostNetdiscovered(ShipInstance ship)
    {
        if (ship != this) return;
        if (ipLabel != null) return;  // already spawned

        var go = new GameObject("IPLabel");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0f, 1.4f, 0f);
        ipLabel = go.AddComponent<TMPro.TextMeshPro>();
        ipLabel.text      = TargetIP;
        ipLabel.fontSize  = 3.5f;
        ipLabel.alignment = TMPro.TextAlignmentOptions.Center;
        ipLabel.color     = new Color(0.2f, 1f, 0.5f);
        ipLabel.sortingOrder = 10;

        bool isMap = ViewModeManager.Instance?.CurrentMode == ViewModeManager.ViewMode.Map;
        go.SetActive(isMap);
    }

    private void OnIPLabelViewModeChanged(ViewModeManager.ViewMode mode)
    {
        if (ipLabel != null)
            ipLabel.gameObject.SetActive(mode == ViewModeManager.ViewMode.Map);
    }

    // ── State API ─────────────────────────────────────────────────────────────
    public void Discover()
    {
        if (State != ShipState.Hidden) return;
        State = ShipState.Discovered;
        SetVisible(true);
        EventBus.RaiseEnemyDiscovered(this);
    }

    public void BeginHack(HackSession session)
    {
        if (State != ShipState.Discovered) return;
        State = ShipState.Hacking;
        activeHackSession = session;
        EventBus.RaiseHackStarted(this);
    }

    public void CompleteHack()
    {
        State = ShipState.Hacked;
        if (spriteRenderer != null && data != null)
            spriteRenderer.color = data.hackedColor;
        activeHackSession = null;
        // RaiseHackCompleted is fired by HackSession.CompleteHack() after AddToFleet,
        // so we omit it here to prevent duplicate event firing.
    }

    public void FailHack()
    {
        State = ShipState.Discovered;   // reset to discovered, allow retry
        activeHackSession = null;
        EventBus.RaiseHackFailed(this);
    }

    // ── Range tracking (called by DiscoverySystem) ────────────────────────────
    public void SetInRange(bool inRange)
    {
        IsInPlayerRange = inRange;
        if (inRange) EventBus.RaisePlayerEnteredRange();
        else EventBus.RaisePlayerExitedRange();
    }

    private void SetVisible(bool visible)
    {
        if (spriteRenderer != null)
            spriteRenderer.enabled = visible;
    }

    public HackSession ActiveHackSession => activeHackSession;
}
