using UnityEngine;

/// <summary>
/// Procedurally builds the player ship interior at y=-100 (Ship Camera layer).
/// Creates a pentagon-shaped hull, semi-transparent floor, 4 bay stations, and a star background.
///
/// Attach to a root GameObject under shipModeRoot. Call BuildInterior() once on Start,
/// or call it again if ShipData changes.
/// </summary>
public class ShipInteriorLoader : MonoBehaviour
{
    // ── Hull geometry constants ───────────────────────────────────────────────
    private const float HullHalfW  = 4f;
    private const float HullBottom = -5f;
    private const float HullMidY   = 2f;
    private const float HullApexY  = 5f;
    private const float InteriorY  = -100f;  // ship camera world-space Y offset

    [Header("References")]
    [SerializeField] private ShipInstance playerShip;

    [Header("Visual Settings")]
    [SerializeField] private Color defaultHullColor = new Color(0.2f, 0.5f, 0.8f);
    [SerializeField] [Range(0.05f, 0.4f)] private float floorAlpha = 0.15f;
    [SerializeField] private int starCount = 80;

    private GameObject interiorRoot;

    void Start()
    {
        BuildInterior();
    }

    public void BuildInterior()
    {
        // Tear down any previous build
        if (interiorRoot != null) Destroy(interiorRoot);

        interiorRoot = new GameObject("ShipInterior");
        interiorRoot.transform.position = new Vector3(0, InteriorY, 0);

        Color hullColor = playerShip?.data?.shipColor ?? defaultHullColor;

        BuildStarBackground();
        BuildHullWalls(hullColor);
        BuildFloor(hullColor);
        BuildBayStations();
    }

    // ── Background ────────────────────────────────────────────────────────────

    private void BuildStarBackground()
    {
        var starRoot = new GameObject("Stars");
        starRoot.transform.SetParent(interiorRoot.transform, false);

        var rng = new System.Random(42);
        for (int i = 0; i < starCount; i++)
        {
            float x = (float)(rng.NextDouble() * 30 - 15);
            float y = (float)(rng.NextDouble() * 24 - 12);
            float size = (float)(rng.NextDouble() * 0.06 + 0.02);
            float bright = (float)(rng.NextDouble() * 0.5 + 0.3);

            var star = new GameObject($"Star{i}");
            star.transform.SetParent(starRoot.transform, false);
            star.transform.localPosition = new Vector3(x, y, 0);

            var sr = star.AddComponent<SpriteRenderer>();
            sr.sprite = PlaceholderSprites.CreatePlayerSprite(); // reuse tiny sprite
            sr.color = new Color(bright, bright, bright, bright);
            star.transform.localScale = Vector3.one * size;
            sr.sortingOrder = -10;
        }
    }

    // ── Hull walls ────────────────────────────────────────────────────────────

    private void BuildHullWalls(Color hullColor)
    {
        var wallRoot = new GameObject("HullWalls");
        wallRoot.transform.SetParent(interiorRoot.transform, false);

        // Pentagon: bottom rect + two angled sides + top triangle
        // Represented as thick line segments via stretched sprites

        // Bottom wall
        AddWallSegment(wallRoot, new Vector2(-HullHalfW, HullBottom), new Vector2(HullHalfW, HullBottom), hullColor, 0.25f);

        // Left walls: bottom-left → mid-left → apex
        AddWallSegment(wallRoot, new Vector2(-HullHalfW, HullBottom), new Vector2(-HullHalfW, HullMidY), hullColor, 0.25f);
        AddWallSegment(wallRoot, new Vector2(-HullHalfW, HullMidY), new Vector2(0, HullApexY), hullColor, 0.25f);

        // Right walls: bottom-right → mid-right → apex
        AddWallSegment(wallRoot, new Vector2(HullHalfW, HullBottom), new Vector2(HullHalfW, HullMidY), hullColor, 0.25f);
        AddWallSegment(wallRoot, new Vector2(HullHalfW, HullMidY), new Vector2(0, HullApexY), hullColor, 0.25f);
    }

    private void AddWallSegment(GameObject parent, Vector2 a, Vector2 b, Color color, float thickness)
    {
        var seg = new GameObject("Wall");
        seg.transform.SetParent(parent.transform, false);

        var sr = seg.AddComponent<SpriteRenderer>();
        sr.sprite = CreateWhitePixelSprite();
        sr.color = color;
        sr.sortingOrder = 2;

        Vector2 dir = b - a;
        float len = dir.magnitude;
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

        seg.transform.localPosition = new Vector3((a.x + b.x) * 0.5f, (a.y + b.y) * 0.5f, 0);
        seg.transform.localRotation = Quaternion.Euler(0, 0, angle);
        seg.transform.localScale    = new Vector3(len, thickness, 1);
    }

    // ── Floor ─────────────────────────────────────────────────────────────────

    private void BuildFloor(Color hullColor)
    {
        // Semi-transparent pentagon floor so player is visible
        var floor = new GameObject("Floor");
        floor.transform.SetParent(interiorRoot.transform, false);

        // Use a single large quad covering the interior bounding box;
        // walls drawn on top naturally clip the visual to a pseudo-pentagon shape.
        var sr = floor.AddComponent<SpriteRenderer>();
        sr.sprite = CreateWhitePixelSprite();
        sr.color = new Color(hullColor.r, hullColor.g, hullColor.b, floorAlpha);
        sr.sortingOrder = 0;

        // Scale to fill the interior bounding box
        float w = HullHalfW * 2f;
        float h = HullApexY - HullBottom;
        floor.transform.localPosition = new Vector3(0, HullBottom + h * 0.5f, 0);
        floor.transform.localScale    = new Vector3(w, h, 1);
    }

    // ── Bay stations ──────────────────────────────────────────────────────────

    private void BuildBayStations()
    {
        var stationRoot = new GameObject("BayStations");
        stationRoot.transform.SetParent(interiorRoot.transform, false);

        // Position bays inside the hull at cardinal points
        (HackPhase phase, Vector2 pos)[] bays =
        {
            (HackPhase.Recon,        new Vector2(-2.5f, -2f)),
            (HackPhase.Enumeration,  new Vector2( 2.5f, -2f)),
            (HackPhase.Exploitation, new Vector2(-2.5f,  2f)),
            (HackPhase.Persistence,  new Vector2( 2.5f,  2f)),
        };

        foreach (var (phase, pos) in bays)
            BuildStation(stationRoot, phase, pos);
    }

    private void BuildStation(GameObject parent, HackPhase phase, Vector2 localPos)
    {
        var station = new GameObject($"Bay_{phase}");
        station.transform.SetParent(parent.transform, false);
        station.transform.localPosition = localPos;

        // Icon sprite
        var iconGO = new GameObject("Icon");
        iconGO.transform.SetParent(station.transform, false);
        var sr = iconGO.AddComponent<SpriteRenderer>();
        sr.sprite = PlaceholderSprites.CreateStationIcon(phase);
        sr.sortingOrder = 5;
        iconGO.transform.localScale = Vector3.one * 0.6f;

        // Interaction trigger
        var col = station.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.8f;

        // Bay label
        // (Label via world-space TMP would need TextMeshPro namespace — skipped here;
        //  phase name visible in ScanHUD toast when entering range)
    }

    // ── Sprite helpers ────────────────────────────────────────────────────────

    private static Sprite _whitePixel;
    private static Sprite CreateWhitePixelSprite()
    {
        if (_whitePixel != null) return _whitePixel;
        var tex = new Texture2D(1, 1);
        tex.SetPixel(0, 0, Color.white);
        tex.Apply();
        _whitePixel = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
        return _whitePixel;
    }
}
