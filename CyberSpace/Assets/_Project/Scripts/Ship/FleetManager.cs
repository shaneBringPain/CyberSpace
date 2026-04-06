using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Tracks all allied (hacked) ships and computes the union discovery range.
/// Fires EventBus.RaiseFleetChanged() when fleet composition changes.
/// </summary>
public class FleetManager : MonoBehaviour
{
    public static FleetManager Instance { get; private set; }

    [Header("References")]
    [SerializeField] private ShipStats playerStats;

    private readonly List<ShipInstance> alliedShips = new List<ShipInstance>();

    // Cached for performance; recalculated on fleet change only
    public float TotalDiscoveryRange { get; private set; }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Start()
    {
        EventBus.OnShipAddedToFleet += HandleShipAdded;
        RecalculateRange();
    }

    void OnDestroy()
    {
        EventBus.OnShipAddedToFleet -= HandleShipAdded;
    }

    private void HandleShipAdded(ShipInstance ship)
    {
        if (!alliedShips.Contains(ship))
        {
            alliedShips.Add(ship);
            RecalculateRange();
            EventBus.RaiseFleetChanged();
        }
    }

    public void AddToFleet(ShipInstance ship)
    {
        ship.CompleteHack();
        EventBus.RaiseShipAddedToFleet(ship);
    }

    private void RecalculateRange()
    {
        float baseRange = playerStats != null ? playerStats.baseDiscoveryRange : 10f;
        float bonus = 0f;
        foreach (var ship in alliedShips)
            if (ship.data != null)
                bonus += ship.data.fleetDiscoveryBonus;
        TotalDiscoveryRange = baseRange + bonus;

        if (playerStats != null)
            playerStats.effectiveDiscoveryRange = TotalDiscoveryRange;

        EventBus.RaiseDiscoveryRangeUpdated(TotalDiscoveryRange);
        Debug.Log($"[FleetManager] Discovery range updated: {TotalDiscoveryRange}");
    }

    public IReadOnlyList<ShipInstance> AlliedShips => alliedShips;
    public int FleetSize => alliedShips.Count;
}
