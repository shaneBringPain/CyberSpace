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

    // Runtime state
    public ShipState State { get; private set; } = ShipState.Hidden;
    public bool IsInPlayerRange { get; private set; }

    private SpriteRenderer spriteRenderer;
    private HackSession activeHackSession;

    void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (data != null && spriteRenderer != null)
        {
            spriteRenderer.sprite = data.shipSprite;
            spriteRenderer.color = data.shipColor;
        }
        SetVisible(false);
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
        // NOTE: RaiseHackCompleted is fired by HackSession.CompleteHack() after FleetManager.AddToFleet(),
        // so we do NOT fire it here to avoid duplicate events.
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
