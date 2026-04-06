using UnityEngine;

/// <summary>
/// Defines the interior layout of a specific ship.
/// Swap this asset to completely change which bays a ship has, where they sit,
/// and which are locked — zero code changes required.
///
/// Usage:
///   1. Create via Assets > Create > CyberSpace > Ship Interior Data
///   2. Fill in station definitions (type, position, locked flag)
///   3. Assign to ShipInteriorLoader on the ShipModeRoot GameObject
/// </summary>
[CreateAssetMenu(menuName = "CyberSpace/Ship Interior Data", fileName = "ShipInterior_New")]
public class ShipInteriorData : ScriptableObject
{
    [Header("Identity")]
    public string shipInteriorName = "Starter Ship";
    [TextArea(1, 2)]
    public string flavourText = "A compact hacker vessel with essential bays.";

    [Header("Interior Visuals")]
    public Color backgroundColor = new Color(0.05f, 0.07f, 0.12f);
    public Color floorColor      = new Color(0.10f, 0.15f, 0.20f);
    public Sprite backgroundSprite;   // null = use colored quad

    [Header("Camera")]
    public float cameraOrthoSize = 6f;

    [Header("Player Start")]
    public Vector2 playerStartPosition = new Vector2(0f, -1.5f);
    public Color   playerColor = new Color(0.3f, 0.8f, 1f);

    [Header("Stations")]
    public StationDefinition[] stations;

    // ── Nested types ─────────────────────────────────────────────────────────

    [System.Serializable]
    public class StationDefinition
    {
        public StationType type;
        public string      displayName  = "Bay";
        [TextArea(1, 2)]
        public string      description  = "Perform operations here.";
        public Vector2     position;
        public Vector2     stationSize  = new Vector2(1.8f, 0.8f);
        public bool        lockedByDefault;
        public Color       unlockedColor = new Color(0.2f, 0.8f, 0.5f);
        public Color       lockedColor   = new Color(0.3f, 0.3f, 0.3f);
    }
}
