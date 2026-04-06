using System;
using System.Collections.Generic;

/// <summary>
/// Plain C# classes that mirror the machine JSON format.
/// Used only for deserialization — not MonoBehaviours or SOs.
///
/// Unity's JsonUtility doesn't support Dictionary, so tools are stored as a list
/// with an explicit "key" field.  The importer builds a dictionary from that list.
/// </summary>

[Serializable]
public class MachineConfig
{
    public string              machineId;   // used as folder name under Definitions/Machines/
    public string              ip;          // target IP — substituted for {IP} in prompts/outputs
    public MachineShipCfg      ship;
    public MachineBlueprintCfg blueprint;
    public List<MachineToolEntry> tools;    // flat list instead of dict (JsonUtility compat)
    public List<MachineStageCfg>  stages;
}

[Serializable]
public class MachineShipCfg
{
    public string   name             = "Unknown Vessel";
    public string   description      = "";
    public string   tier             = "Tier1_Easy";   // ShipTier enum name
    public string   color            = "#CC3333";       // hex
    public string   hackedColor      = "#33CCCC";       // hex
    public float    spawnWeight      = 1f;
    public string[] regionTags       = { };
    public float    discoveryRange   = 8f;
    public float    hackRange        = 4f;
    public float    fleetDiscoveryBonus = 3f;
}

[Serializable]
public class MachineBlueprintCfg
{
    public float  moneyReward         = 100f;
    public float  discoveryRangeBonus = 5f;
    public int    difficultyRating    = 1;
    public string flavorText          = "";
}

/// <summary>One tool entry in the flat tools list.</summary>
[Serializable]
public class MachineToolEntry
{
    public string key;            // e.g. "nmap" — referenced by node "tool" fields
    public string category       = "Recon";
    public float  baseCost       = 0f;
    public float  baseTime       = 5f;
    public bool   defaultUnlocked = true;
}

[Serializable]
public class MachineStageCfg
{
    public string phase          = "Recon";   // HackPhase enum name
    public string introText      = "";
    public string completionText = "";
    public string failureText    = "";
    public bool   canRetry       = true;
    public string rootNode;                   // id of first node in this stage
    public List<MachineNodeCfg> nodes;
}

[Serializable]
public class MachineNodeCfg
{
    public string id;
    public string prompt             = "";
    public string simulatedOutput    = "";
    public string tool               = "";    // matches MachineToolEntry.key, or "" for none
    public float  executionTime      = 3f;
    public float  successProbability = 1f;
    public bool   isTerminal         = false;
    public bool   isSuccess          = false;
    public bool   isDeadEnd          = false;
    public string tutorialHint       = "";
    public int    correctChoiceIndex = -1;
    public string[] screenshots;  // paths relative to Assets/, e.g. "_Project/Machines/Screenshots/portal.png"
    public List<MachineChoiceCfg> choices;
}

[Serializable]
public class MachineChoiceCfg
{
    public string displayText   = "";
    public string commandText   = "";
    public string nextNode      = "";   // id of next MachineNodeCfg, or "" for terminal
    public bool   isCorrectPath = false;
    public string hint          = "";
}
