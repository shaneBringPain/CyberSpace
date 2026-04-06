using System;
using System.Collections.Generic;

/// <summary>
/// Plain C# data classes for deserializing machine config JSON files.
/// Used by MachineConfigImporter (Editor) to auto-generate all ScriptableObjects.
///
/// NOTE: Unity's JsonUtility does not support Dictionary — use List with explicit key fields.
/// </summary>
[Serializable]
public class MachineConfig
{
    public string machineId;        // unique ID, also used as folder name
    public string shipName;
    public string description;
    public string tier;             // "Tier1_Easy", "Tier2_Medium", etc.
    public string ip;               // target IP shown in terminal output
    public float moneyReward = 100f;
    public float discoveryRangeBonus = 5f;
    public List<MachineToolEntry> tools;
    public List<MachineStageCfg> stages;
}

[Serializable]
public class MachineToolEntry
{
    public string key;              // matches requiredToolKey in nodes
    public string category;         // ToolCategory enum name
    public float baseCost = 0f;
    public float baseTime = 3f;
    public bool defaultUnlocked = true;
}

[Serializable]
public class MachineStageCfg
{
    public string phase;            // HackPhase enum name
    public string introText;
    public string completionText;
    public string failureText;
    public bool canRetry = true;
    public string rootNodeId;       // ID of the root DecisionNodeData
    public List<MachineNodeCfg> nodes;
}

[Serializable]
public class MachineNodeCfg
{
    public string id;               // unique within the machine, used for cross-referencing
    public string prompt;
    public string simulatedOutput;
    public string requiredToolKey;  // matches a MachineToolEntry.key; empty = no tool
    public float executionTime = 3f;
    public float successProbability = 1f;
    public bool isTerminal = false;
    public bool isSuccess = false;
    public bool isDeadEnd = false;
    public string tutorialHint;
    public int correctChoiceIndex = -1;
    public List<MachineChoiceCfg> choices;
    public List<string> screenshots; // paths relative to Assets/ for inline terminal screenshots
}

[Serializable]
public class MachineChoiceCfg
{
    public string displayText;
    public string commandText;
    public string nextNodeId;       // empty = terminal node (no next)
    public bool isCorrectPath = false;
    public string hintText;
}
