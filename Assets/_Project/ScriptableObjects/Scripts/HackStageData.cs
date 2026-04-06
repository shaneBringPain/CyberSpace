using UnityEngine;

public enum HackPhase
{
    Recon,
    Enumeration,
    Exploitation,
    Persistence
}

[CreateAssetMenu(menuName = "CyberSpace/Hack/Stage", fileName = "NewHackStage")]
public class HackStageData : ScriptableObject
{
    [Header("Phase")]
    public HackPhase phase = HackPhase.Recon;

    [Header("Intro Terminal Text")]
    [TextArea(2, 8)]
    public string introText = "Starting reconnaissance...";

    [Header("Decision Tree")]
    [Tooltip("Root node of the decision tree for this stage")]
    public DecisionNodeData rootNode;

    [Header("Completion")]
    [TextArea(1, 4)]
    public string completionText = "Stage complete.";

    [Header("Failure")]
    [TextArea(1, 4)]
    public string failureText = "Stage failed. Retrying...";
    public bool canRetry = true;
}
