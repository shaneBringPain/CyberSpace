using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Fog-of-war system.
/// - All enemy ships outside discovery range are hidden.
/// - Ships within range are discovered and set visible.
/// - Calls ShipInstance.SetInRange() for ships within hack range.
///
/// For full fog-of-war visual: add a dark overlay sprite and cut circular holes
/// (use a shader or Unity's URP custom render pass).
/// This script handles the data/logic layer.
/// </summary>
public class DiscoverySystem : MonoBehaviour
{
    public static DiscoverySystem Instance { get; private set; }

    [Header("References")]
    [SerializeField] private Transform playerTransform;
    [SerializeField] private ShipStats playerStats;

    [Header("Update Rate")]
    [SerializeField] private float checkInterval = 0.25f;  // seconds between range checks

    [Header("Fog Overlay (optional)")]
    [SerializeField] private GameObject fogOverlay;

    // All registered enemy ships in currently active chunks
    private readonly List<ShipInstance> registeredShips = new List<ShipInstance>();

    private float timer;
    private ShipInstance currentRangeShip;  // ship within hack range

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Start()
    {
        EventBus.OnFleetChanged += () => timer = 0f;  // force immediate recheck
    }

    void OnDestroy()
    {
        EventBus.OnFleetChanged -= () => timer = 0f;
    }

    void Update()
    {
        timer -= Time.deltaTime;
        if (timer > 0f) return;
        timer = checkInterval;
        UpdateDiscovery();
    }

    private void UpdateDiscovery()
    {
        if (playerTransform == null) return;
        Vector2 playerPos = playerTransform.position;
        float discRange = playerStats != null ? playerStats.effectiveDiscoveryRange : 10f;
        float discRangeSq = discRange * discRange;

        ShipInstance newRangeShip = null;

        foreach (var ship in registeredShips)
        {
            if (ship == null || ship.State == ShipState.Hidden == false && ship.State != ShipState.Discovered) continue;

            float distSq = ((Vector2)ship.transform.position - playerPos).sqrMagnitude;

            // Discovery check
            if (ship.State == ShipState.Hidden && distSq <= discRangeSq)
                ship.Discover();

            // Hack range check (closest undiscovered/discovered ship)
            if (ship.data != null && ship.State == ShipState.Discovered)
            {
                float hackRangeSq = ship.data.hackRange * ship.data.hackRange;
                if (distSq <= hackRangeSq)
                    newRangeShip = ship;
            }
        }

        // Update in-range state
        if (newRangeShip != currentRangeShip)
        {
            currentRangeShip?.SetInRange(false);
            currentRangeShip = newRangeShip;
            currentRangeShip?.SetInRange(true);

            // Auto-discover IP if netdiscover is active
            if (currentRangeShip != null && ScanRangeIndicator.IsActive)
                DiscoveredHostsManager.Instance?.AddHost(currentRangeShip);
        }
    }

    // ── Registration API (called by SpawnManager/WorldChunkManager) ───────────
    public void RegisterShip(ShipInstance ship)
    {
        if (!registeredShips.Contains(ship))
            registeredShips.Add(ship);
    }

    public void UnregisterShip(ShipInstance ship)
    {
        registeredShips.Remove(ship);
        if (currentRangeShip == ship)
        {
            currentRangeShip.SetInRange(false);
            currentRangeShip = null;
        }
    }

    public ShipInstance ShipInHackRange => currentRangeShip;
}
