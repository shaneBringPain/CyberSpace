using System.Collections;
using UnityEngine;

/// <summary>
/// Drives the tutorial step sequence by listening to EventBus events.
/// Subscribes at runtime; hack/world systems are unaware of tutorial logic.
///
/// Tutorial flow matches the plan:
/// Move -> Discover -> OpenTerminal -> Recon -> Enum -> Exploit -> Persist -> Complete
/// </summary>
public class TutorialManager : MonoBehaviour
{
    [Header("Steps")]
    [SerializeField] private TutorialStepData[] steps;

    [Header("References")]
    [SerializeField] private TutorialHighlight highlight;
    [SerializeField] private TerminalUIController terminal;
    [SerializeField] private ShipInstance tutorialTargetShip;

    private int currentStepIndex = -1;
    private TutorialStepData CurrentStep => (currentStepIndex >= 0 && currentStepIndex < steps.Length)
        ? steps[currentStepIndex]
        : null;

    private bool tutorialActive = false;

    // ── Lifecycle ─────────────────────────────────────────────────────────────
    void Start()
    {
        SubscribeEvents();
    }

    void OnDestroy()
    {
        UnsubscribeEvents();
    }

    // ── Event Wiring ──────────────────────────────────────────────────────────
    private void SubscribeEvents()
    {
        EventBus.OnEnemyDiscovered     += OnEnemyDiscovered;
        EventBus.OnTerminalOpened      += OnTerminalOpened;
        EventBus.OnTerminalClosed      += OnTerminalClosed;
        EventBus.OnStageStarted        += OnStageStarted;
        EventBus.OnStageCompleted      += OnStageCompleted;
        EventBus.OnNodePresented       += OnNodePresented;
        EventBus.OnHackCompleted       += OnHackCompleted;
        EventBus.OnViewModeChanged     += OnViewModeChanged;
        EventBus.OnStationOpened       += OnStationOpened;
    }

    private void UnsubscribeEvents()
    {
        EventBus.OnEnemyDiscovered     -= OnEnemyDiscovered;
        EventBus.OnTerminalOpened      -= OnTerminalOpened;
        EventBus.OnTerminalClosed      -= OnTerminalClosed;
        EventBus.OnStageStarted        -= OnStageStarted;
        EventBus.OnStageCompleted      -= OnStageCompleted;
        EventBus.OnNodePresented       -= OnNodePresented;
        EventBus.OnHackCompleted       -= OnHackCompleted;
        EventBus.OnViewModeChanged     -= OnViewModeChanged;
        EventBus.OnStationOpened       -= OnStationOpened;
    }

    // ── Public API ────────────────────────────────────────────────────────────
    public void BeginTutorial()
    {
        if (tutorialActive) return;
        tutorialActive = true;
        currentStepIndex = -1;
        AdvanceStep();
        Debug.Log("[TutorialManager] Tutorial begun.");
    }

    public void AdvanceStep()
    {
        currentStepIndex++;
        if (currentStepIndex >= steps.Length)
        {
            CompleteTutorial();
            return;
        }

        var step = CurrentStep;
        highlight?.Show(step);
        EventBus.RaiseTutorialStepStarted(step);

        // Apply guided mode hints to terminal if relevant
        if (terminal != null && step.highlightChoiceIndex >= 0)
            terminal.SetGuidedMode(true, step.highlightChoiceIndex);
        else
            terminal?.SetGuidedMode(false);

        Debug.Log($"[TutorialManager] Step {currentStepIndex}: {step.instructionText}");

        // Manual-trigger steps advance immediately on the next matching event
        // Auto-trigger steps: check if already satisfied
    }

    // ── EventBus Handlers ─────────────────────────────────────────────────────
    private void OnEnemyDiscovered(ShipInstance ship)
    {
        if (!tutorialActive || CurrentStep == null) return;
        if (CurrentStep.completionTrigger == TutorialTriggerType.EnemyDiscovered)
            CompleteCurrentStep();
    }

    private void OnTerminalOpened()
    {
        if (!tutorialActive || CurrentStep == null) return;
        if (CurrentStep.completionTrigger == TutorialTriggerType.TerminalOpened)
            CompleteCurrentStep();
    }

    private void OnTerminalClosed()
    {
        if (!tutorialActive || CurrentStep == null) return;
        if (CurrentStep.completionTrigger == TutorialTriggerType.TerminalClosed)
            CompleteCurrentStep();
    }

    private void OnStageStarted(HackSession session, HackPhase phase)
    {
        if (!tutorialActive || CurrentStep == null) return;
        if (CurrentStep.completionTrigger == TutorialTriggerType.StageStarted
            && CurrentStep.targetPhase == phase)
            CompleteCurrentStep();
    }

    private void OnStageCompleted(HackSession session, HackPhase phase)
    {
        if (!tutorialActive || CurrentStep == null) return;
        if (CurrentStep.completionTrigger == TutorialTriggerType.StageCompleted
            && CurrentStep.targetPhase == phase)
            CompleteCurrentStep();
    }

    private void OnNodePresented(HackSession session, DecisionNodeData node)
    {
        if (!tutorialActive || CurrentStep == null) return;
        if (CurrentStep.completionTrigger == TutorialTriggerType.NodePresented
            && (string.IsNullOrEmpty(CurrentStep.targetNodeName) || node.name == CurrentStep.targetNodeName))
        {
            // Apply highlight to terminal for this node's correct choice
            if (terminal != null && CurrentStep.highlightChoiceIndex >= 0)
                terminal.SetGuidedMode(true, CurrentStep.highlightChoiceIndex);
        }
    }

    private void OnHackCompleted(ShipInstance ship)
    {
        if (!tutorialActive || CurrentStep == null) return;
        if (CurrentStep.completionTrigger == TutorialTriggerType.HackCompleted)
            CompleteCurrentStep();
    }

    private void OnViewModeChanged(ViewModeManager.ViewMode mode)
    {
        if (!tutorialActive || CurrentStep == null) return;

        bool inShip = mode == ViewModeManager.ViewMode.Ship;

        if (CurrentStep.completionTrigger == TutorialTriggerType.ViewModeChanged)
        {
            if (mode == CurrentStep.targetViewMode)
                CompleteCurrentStep();
            else
                highlight?.Hide();
        }
        else if (CurrentStep.mapModeOnly && inShip)
        {
            highlight?.Hide();
        }
        else
        {
            highlight?.Show(CurrentStep);
        }
    }

    private void OnStationOpened(ShipStation station)
    {
        if (!tutorialActive || CurrentStep == null) return;
        if (CurrentStep.completionTrigger == TutorialTriggerType.StationOpened
            && station.stationType == CurrentStep.targetStation)
            CompleteCurrentStep();
    }

    // ── Step Completion ───────────────────────────────────────────────────────
    private void CompleteCurrentStep()
    {
        if (CurrentStep == null) return;
        EventBus.RaiseTutorialStepCompleted(CurrentStep);
        highlight?.Hide();
        AdvanceStep();
    }

    private void CompleteTutorial()
    {
        tutorialActive = false;
        highlight?.Hide();
        terminal?.SetGuidedMode(false);
        terminal?.AppendLine("[Tutorial] Hack complete! Welcome to CyberSpace.", Color.cyan);
        terminal?.AppendLine("[Tutorial] Discovery range expanded. Explore the sector.", Color.cyan);
        GameManager.Instance?.MarkTutorialComplete();
        EventBus.RaiseTutorialCompleted();
        Debug.Log("[TutorialManager] Tutorial completed.");
    }
}
