using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Tracks ships discovered via Netdiscover. Persists until the player forgets them.
/// The Map Console reads this list to show pentest / forget options.
/// </summary>
public class DiscoveredHostsManager : MonoBehaviour
{
    public static DiscoveredHostsManager Instance { get; private set; }

    private readonly List<ShipInstance> hosts = new List<ShipInstance>();
    public IReadOnlyList<ShipInstance> Hosts => hosts;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    public bool AddHost(ShipInstance ship)
    {
        if (ship == null || hosts.Contains(ship)) return false;
        hosts.Add(ship);
        EventBus.RaiseHostNetdiscovered(ship);
        Debug.Log($"[NetdiscoverMgr] Host discovered: {ship.TargetIP} ({ship.data?.shipName})");
        return true;
    }

    public void ForgetHost(ShipInstance ship)
    {
        if (hosts.Remove(ship))
        {
            EventBus.RaiseHostForgotten(ship);
            Debug.Log($"[NetdiscoverMgr] Host forgotten: {ship.TargetIP}");
        }
    }

    public bool IsDiscovered(ShipInstance ship) => hosts.Contains(ship);
}
