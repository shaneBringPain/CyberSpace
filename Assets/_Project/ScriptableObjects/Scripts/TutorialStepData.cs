using UnityEngine;

public enum TutorialTriggerType
{
    PlayerMovedToPosition,
    EnemyDiscovered,
    TerminalOpened,
    TerminalClosed,
    StageStarted,
    StageCompleted,
    NodePresented,
    ChoiceMade,
    ToolRunStarted,
    ToolRunCompleted,
    HackCompleted,
    Manual            // advanced by TutorialManager.AdvanceStep() directly
}

[CreateAssetMenu(menuName = "CyberSpace/Tutorial/Step", fileName = "NewTutorialStep")]
public class TutorialStepData : ScriptableObject
{
    [Header("Display")]
    [TextArea(2, 6)]
    public string instructionText = "Use WASD to fly toward the unknown signal.";

    [Tooltip("Optional highlight target name in scene hierarchy")]
    public string highlightTargetName = "";

    [Tooltip("Optional arrow direction (world-space) toward target")]
    public Vector2 arrowDirection = Vector2.zero;

    [Header("Completion Trigger")]
    public TutorialTriggerType completionTrigger = TutorialTriggerType.Manual;

    [Tooltip("For StageStarted / StageCompleted triggers")]
    public HackPhase targetPhase = HackPhase.Recon;

    [Tooltip("For NodePresented: name of the DecisionNodeData asset")]
    public string targetNodeName = "";

    [Header("Optional Guidance")]
    [Tooltip("If set, terminal highlights the choice with this index")]
    public int highlightChoiceIndex = -1;

    [TextArea(1, 3)]
    public string hintText = "";
}
