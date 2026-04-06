using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Manages multiple concurrent hack sessions (Phase 8).
/// For MVP: one session at a time is active/visible in terminal.
/// </summary>
public class HackSessionManager : MonoBehaviour
{
    public static HackSessionManager Instance { get; private set; }

    [SerializeField] private TerminalUIController terminal;

    private readonly List<HackSession> activeSessions = new List<HackSession>();
    private HackSession focusedSession;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    /// <summary>
    /// Start a new hack session against a target ship.
    /// </summary>
    public HackSession StartHack(ShipInstance target)
    {
        if (target.data?.hackBlueprint == null)
        {
            Debug.LogWarning($"[HackSessionManager] {target.data?.shipName} has no hack blueprint.");
            return null;
        }

        // Check not already hacking this target
        foreach (var s in activeSessions)
            if (s.TargetShip == target)
            {
                FocusSession(s);
                return s;
            }

        var sessionGO = new GameObject($"HackSession_{target.data.shipName}");
        sessionGO.transform.SetParent(transform);
        var session = sessionGO.AddComponent<HackSession>();
        session.Initialize(target, target.data.hackBlueprint, terminal);

        activeSessions.Add(session);
        FocusSession(session);
        session.Begin();

        return session;
    }

    public void FocusSession(HackSession session)
    {
        focusedSession = session;
        // TODO Phase 8: update tab bar UI
    }

    public void RemoveSession(HackSession session)
    {
        activeSessions.Remove(session);
        if (focusedSession == session) focusedSession = activeSessions.Count > 0 ? activeSessions[0] : null;
        Destroy(session.gameObject);
    }

    public HackSession FocusedSession => focusedSession;
    public IReadOnlyList<HackSession> ActiveSessions => activeSessions;
}
