using System;
using UnityEngine;

/// <summary>
/// Static event bus for loose coupling between systems.
/// Tutorial, UI, and other observers subscribe here without direct references.
/// </summary>
public static class EventBus
{
    // ── Ship Events ──────────────────────────────────────────────────────────
    public static event Action<ShipInstance> OnEnemyDiscovered;
    public static event Action<ShipInstance> OnHackStarted;
    public static event Action<ShipInstance> OnHackCompleted;
    public static event Action<ShipInstance> OnHackFailed;
    public static event Action<ShipInstance> OnShipAddedToFleet;

    // ── Hack Session Events ──────────────────────────────────────────────────
    public static event Action<HackSession, HackPhase> OnStageStarted;
    public static event Action<HackSession, HackPhase> OnStageCompleted;
    public static event Action<HackSession, DecisionNodeData> OnNodePresented;
    public static event Action<HackSession, DecisionNodeData, bool> OnChoiceMade; // node, wasCorrect
    public static event Action<HackSession, ToolData> OnToolRunStarted;
    public static event Action<HackSession, ToolData, bool> OnToolRunCompleted;  // tool, succeeded

    // ── Terminal Events ──────────────────────────────────────────────────────
    public static event Action OnTerminalOpened;
    public static event Action OnTerminalClosed;
    public static event Action<string> OnTerminalLineAdded;

    // ── Player Events ────────────────────────────────────────────────────────
    public static event Action<Vector2> OnPlayerMoved;
    public static event Action<float> OnPlayerResourceChanged;  // money delta
    public static event Action OnPlayerEnteredRange;
    public static event Action OnPlayerExitedRange;

    // ── World Events ─────────────────────────────────────────────────────────
    public static event Action<ChunkCoord> OnChunkActivated;
    public static event Action<ChunkCoord> OnChunkDeactivated;
    public static event Action OnFleetChanged;  // discovery range may have changed
    public static event Action<float> OnDiscoveryRangeUpdated;

    // ── View Mode Events ─────────────────────────────────────────────────────
    public static event Action<ViewModeManager.ViewMode> OnViewModeChanged;
    public static void RaiseViewModeChanged(ViewModeManager.ViewMode m) => OnViewModeChanged?.Invoke(m);

    // ── Ship Interior Events ──────────────────────────────────────────────────
    public static event Action<ShipStation> OnStationOpened;
    public static event Action<ShipStation> OnStationClosed;
    public static void RaiseStationOpened(ShipStation s) => OnStationOpened?.Invoke(s);
    public static void RaiseStationClosed(ShipStation s) => OnStationClosed?.Invoke(s);

    // ── Tutorial Events ──────────────────────────────────────────────────────
    public static event Action<TutorialStepData> OnTutorialStepStarted;
    public static event Action<TutorialStepData> OnTutorialStepCompleted;
    public static event Action OnTutorialCompleted;

    // ── Raise helpers ────────────────────────────────────────────────────────
    public static void RaiseEnemyDiscovered(ShipInstance s)                    => OnEnemyDiscovered?.Invoke(s);
    public static void RaiseHackStarted(ShipInstance s)                        => OnHackStarted?.Invoke(s);
    public static void RaiseHackCompleted(ShipInstance s)                      => OnHackCompleted?.Invoke(s);
    public static void RaiseHackFailed(ShipInstance s)                         => OnHackFailed?.Invoke(s);
    public static void RaiseShipAddedToFleet(ShipInstance s)                   => OnShipAddedToFleet?.Invoke(s);

    public static void RaiseStageStarted(HackSession sess, HackPhase p)        => OnStageStarted?.Invoke(sess, p);
    public static void RaiseStageCompleted(HackSession sess, HackPhase p)      => OnStageCompleted?.Invoke(sess, p);
    public static void RaiseNodePresented(HackSession sess, DecisionNodeData n) => OnNodePresented?.Invoke(sess, n);

    // Fired when a node needs player input (choice selection via a bay panel)
    public static event Action<HackSession, DecisionNodeData> OnNodeAwaitingInput;
    public static void RaiseNodeAwaitingInput(HackSession sess, DecisionNodeData n) => OnNodeAwaitingInput?.Invoke(sess, n);
    public static void RaiseChoiceMade(HackSession sess, DecisionNodeData n, bool correct) => OnChoiceMade?.Invoke(sess, n, correct);
    public static void RaiseToolRunStarted(HackSession sess, ToolData t)       => OnToolRunStarted?.Invoke(sess, t);
    public static void RaiseToolRunCompleted(HackSession sess, ToolData t, bool ok) => OnToolRunCompleted?.Invoke(sess, t, ok);

    // ── Tool Progress Events ──────────────────────────────────────────────────
    public static event Action<HackSession, float> OnToolProgressUpdated;
    public static void RaiseToolProgressUpdated(HackSession sess, float progress) => OnToolProgressUpdated?.Invoke(sess, progress);

    // ── Netdiscover Events ────────────────────────────────────────────────────
    public static event Action<bool>         OnNetdiscoverToggled;
    public static event Action<float, bool>  OnNetdiscoverStaminaUpdated;  // stamina 0-1, isLocked
    public static void RaiseNetdiscoverToggled(bool active)               => OnNetdiscoverToggled?.Invoke(active);
    public static void RaiseNetdiscoverStaminaUpdated(float s, bool isLocked) => OnNetdiscoverStaminaUpdated?.Invoke(s, isLocked);

    public static event Action<ShipInstance> OnHostNetdiscovered;
    public static void RaiseHostNetdiscovered(ShipInstance s) => OnHostNetdiscovered?.Invoke(s);

    public static event Action<ShipInstance> OnHostForgotten;
    public static void RaiseHostForgotten(ShipInstance s) => OnHostForgotten?.Invoke(s);

    // ── Screenshot Events ─────────────────────────────────────────────────────
    public static event System.Action<UnityEngine.Texture2D[]> OnScreenshotsReady;
    public static void RaiseScreenshotsReady(UnityEngine.Texture2D[] textures) => OnScreenshotsReady?.Invoke(textures);

    public static void RaiseTerminalOpened()                                   => OnTerminalOpened?.Invoke();
    public static void RaiseTerminalClosed()                                   => OnTerminalClosed?.Invoke();
    public static void RaiseTerminalLineAdded(string line)                     => OnTerminalLineAdded?.Invoke(line);

    public static void RaisePlayerMoved(Vector2 pos)                           => OnPlayerMoved?.Invoke(pos);
    public static void RaisePlayerResourceChanged(float delta)                 => OnPlayerResourceChanged?.Invoke(delta);
    public static void RaisePlayerEnteredRange()                               => OnPlayerEnteredRange?.Invoke();
    public static void RaisePlayerExitedRange()                                => OnPlayerExitedRange?.Invoke();

    public static void RaiseChunkActivated(ChunkCoord c)                       => OnChunkActivated?.Invoke(c);
    public static void RaiseChunkDeactivated(ChunkCoord c)                     => OnChunkDeactivated?.Invoke(c);
    public static void RaiseFleetChanged()                                     => OnFleetChanged?.Invoke();
    public static void RaiseDiscoveryRangeUpdated(float r)                     => OnDiscoveryRangeUpdated?.Invoke(r);

    public static void RaiseTutorialStepStarted(TutorialStepData s)           => OnTutorialStepStarted?.Invoke(s);
    public static void RaiseTutorialStepCompleted(TutorialStepData s)         => OnTutorialStepCompleted?.Invoke(s);
    public static void RaiseTutorialCompleted()                                => OnTutorialCompleted?.Invoke();
}
