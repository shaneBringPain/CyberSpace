using UnityEngine;

public enum ToolCategory
{
    Recon,
    Enumeration,
    Exploitation,
    Persistence,
    Utility
}

[CreateAssetMenu(menuName = "CyberSpace/Tool", fileName = "NewTool")]
public class ToolData : ScriptableObject
{
    [Header("Identity")]
    public string toolName = "nmap";
    public string description = "Network mapper for host/port discovery.";
    public ToolCategory category = ToolCategory.Recon;
    [TextArea(2, 4)]
    public string usageHint = "nmap -sV <target>";

    [Header("Gameplay")]
    public float baseCost = 0f;          // money cost per use
    public float baseExecutionTime = 3f; // seconds simulated
    public bool unlockedByDefault = true;

    [Header("Unlock")]
    public float researchCost = 0f;
    public float researchTime = 0f;      // seconds of research time

    [Header("Display")]
    public Sprite icon;
    public Color terminalColor = Color.green;
}
