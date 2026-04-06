using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum HackSessionState
{
    Idle,
    StageActive,
    AwaitingInput,
    ToolRunning,
    StageComplete,
    HackComplete,
    HackFailed
}

/// <summary>
/// State machine for a single hack against one enemy ship.
/// Drives HackStageRunner through each stage and handles success/failure transitions.
/// </summary>
public class HackSession : MonoBehaviour
{
    // Set by HackSessionManager before starting
    public ShipInstance TargetShip { get; private set; }
    public HackBlueprint Blueprint { get; private set; }

    public HackSessionState State { get; private set; } = HackSessionState.Idle;
    public int CurrentStageIndex { get; private set; } = 0;
    public HackStageData CurrentStage => Blueprint != null && CurrentStageIndex < Blueprint.stages.Length
        ? Blueprint.stages[CurrentStageIndex]
        : null;

    // Per-stage logs so completed bays can show their output
    private readonly Dictionary<HackPhase, string> stageLogs = new Dictionary<HackPhase, string>();
    public string GetStageLog(HackPhase phase) => stageLogs.TryGetValue(phase, out var log) ? log : "";
    public void SaveStageLog(HackPhase phase, string log) => stageLogs[phase] = log;

    private HackStageRunner stageRunner;
    private TerminalUIController terminal;

    public void Initialize(ShipInstance target, HackBlueprint blueprint, TerminalUIController terminalUI)
    {
        TargetShip = target;
        Blueprint = blueprint;
        terminal = terminalUI;
        stageRunner = GetComponent<HackStageRunner>() ?? gameObject.AddComponent<HackStageRunner>();
        stageRunner.Initialize(this, terminal);
    }

    public void Begin()
    {
        if (Blueprint == null || Blueprint.stages.Length == 0)
        {
            Debug.LogError("[HackSession] No blueprint or empty stages.");
            return;
        }
        State = HackSessionState.StageActive;
        TargetShip.BeginHack(this);
        StartCurrentStage();
    }

    private void StartCurrentStage()
    {
        if (CurrentStage == null) { CompleteHack(); return; }
        State = HackSessionState.StageActive;
        EventBus.RaiseStageStarted(this, CurrentStage.phase);
        stageRunner.RunStage(CurrentStage);
    }

    // Called by HackStageRunner when a stage ends
    public void OnStageCompleted(bool success)
    {
        if (success)
        {
            // Archive this stage's log before advancing
            if (CurrentStage != null)
                SaveStageLog(CurrentStage.phase, stageRunner.StageLog);

            EventBus.RaiseStageCompleted(this, CurrentStage.phase);
            State = HackSessionState.StageComplete;
            CurrentStageIndex++;
            if (CurrentStageIndex >= Blueprint.stages.Length)
                CompleteHack();
            else
                StartCurrentStage();
        }
        else
        {
            if (CurrentStage != null && CurrentStage.canRetry)
            {
                terminal?.AppendLine($"[!] {CurrentStage.failureText} Retrying stage...", Color.yellow);
                StartCurrentStage();
            }
            else
            {
                FailHack();
            }
        }
    }

    private void CompleteHack()
    {
        State = HackSessionState.HackComplete;
        terminal?.AppendLine($"[+] {TargetShip.data?.shipName ?? "Target"} fully compromised. Joining fleet.", Color.green);
        FleetManager.Instance?.AddToFleet(TargetShip);

        if (Blueprint != null)
        {
            GameManager.Instance?.AddMoney(Blueprint.moneyReward);
            terminal?.AppendLine($"[+] +${Blueprint.moneyReward} credited.", Color.green);
        }

        EventBus.RaiseHackCompleted(TargetShip);
    }

    private void FailHack()
    {
        State = HackSessionState.HackFailed;
        terminal?.AppendLine("[!] Hack session terminated. Connection dropped.", Color.red);
        TargetShip.FailHack();
    }

    // State setters used by HackStageRunner
    public void SetState(HackSessionState s) => State = s;
}
