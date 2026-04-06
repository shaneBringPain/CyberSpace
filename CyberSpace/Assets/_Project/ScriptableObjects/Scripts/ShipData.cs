using UnityEngine;

public enum ShipTier { Tier1_Easy, Tier2_Medium, Tier3_Hard, Boss }

[CreateAssetMenu(menuName = "CyberSpace/Ship", fileName = "NewShip")]
public class ShipData : ScriptableObject
{
    [Header("Identity")]
    public string shipName = "Unknown Vessel";
    [TextArea(1, 3)]
    public string description = "";
    public ShipTier tier = ShipTier.Tier1_Easy;

    [Header("Visuals")]
    public Sprite shipSprite;
    public Color shipColor = Color.red;
    public Color hackedColor = Color.cyan;
    [Tooltip("Prefab to spawn in the world")]
    public GameObject shipPrefab;

    [Header("Hack Blueprint")]
    public HackBlueprint hackBlueprint;

    [Header("Discovery")]
    [Tooltip("Player must be within this range to discover the ship")]
    public float discoveryRange = 8f;
    [Tooltip("Player must be within this range to open hack terminal")]
    public float hackRange = 4f;

    [Header("Spawning")]
    [Range(0f, 1f)] public float spawnWeight = 1f;
    public string[] regionTags;           // e.g. "beginner", "web", "ad"

    [Header("Fleet Contribution")]
    [Tooltip("Extra discovery range added when this ship joins your fleet")]
    public float fleetDiscoveryBonus = 3f;
    public float fleetScanBonus = 0f;
}
