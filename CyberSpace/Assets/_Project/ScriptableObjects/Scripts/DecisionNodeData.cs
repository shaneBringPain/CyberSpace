using System;
using UnityEngine;

/// <summary>
/// THE CTF-to-game bridge.
/// Each node represents one decision point in a hack.
/// Paste real CTF command output into simulatedOutput; wire correct/wrong choice paths.
/// </summary>
[CreateAssetMenu(menuName = "CyberSpace/Hack/DecisionNode", fileName = "NewDecisionNode")]
public class DecisionNodeData : ScriptableObject
{
    [Header("Terminal Display")]
    [TextArea(2, 6)]
    public string prompt = "What do you want to do?";

    [TextArea(4, 20)]
    public string simulatedOutput = "";   // paste real CTF tool output here

    [Header("Tool")]
    public ToolData requiredTool;         // null = no tool needed (manual step)

    [Header("Timing & Probability")]
    [Tooltip("Simulated execution time in seconds (shown as progress)")]
    public float executionTime = 3f;

    [Tooltip("1.0 = always succeeds; lower = may fail and require retry")]
    [Range(0f, 1f)]
    public float successProbability = 1f;

    [Header("Choices")]
    public ChoiceData[] choices;

    [Header("Terminal Node Flags")]
    public bool isTerminalNode = false;   // no further choices
    public bool isSuccess = false;        // marks successful completion of stage
    public bool isDeadEnd = false;        // failure path (hack fails or must restart stage)

    [Header("Tutorial Hints")]
    [TextArea(1, 3)]
    public string tutorialHintText = "";
    public int correctChoiceIndex = -1;  // -1 = not guided; set for tutorial highlighting

    [Header("Screenshots (shown inline after tool output)")]
    [Tooltip("Textures shown after simulatedOutput runs. Store images under Assets/_Project/Machines/Screenshots/.")]
    public Texture2D[] screenshots;
}

[Serializable]
public class ChoiceData
{
    [Tooltip("Shown as a clickable button in the terminal")]
    public string displayText;

    [Tooltip("Command text echoed into terminal when selected")]
    public string commandText;

    [Tooltip("Next node to load after this choice")]
    public DecisionNodeData nextNode;

    public bool isCorrectPath = false;

    [TextArea(1, 3)]
    public string hintText = "";          // shown in guided mode on hover
}
