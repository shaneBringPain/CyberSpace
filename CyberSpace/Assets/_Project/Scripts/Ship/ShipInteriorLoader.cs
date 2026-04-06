using UnityEngine;

/// <summary>
/// Reads a ShipInteriorData ScriptableObject and builds the ship interior at runtime.
/// Hull shape: triangle nose on top + rectangle body (pentagon) using SpriteRenderer corner masks.
/// Stations are rectangular. Wall edge colliders keep the player inside the hull.
/// </summary>
public class ShipInteriorLoader : MonoBehaviour
{
    [Header("Data")]
    [SerializeField] private ShipInteriorData interiorData;

    [Header("Internal Refs (auto-found)")]
    [SerializeField] private Camera         shipCamera;
    [SerializeField] private Transform      playerCharacter;
    [SerializeField] private SpriteRenderer backgroundRenderer;

    private GameObject[] spawnedStations = new GameObject[0];
    private GameObject   hullGO;

    // Hull geometry (world units, local to ShipModeRoot)
    private const float HullHalfW  =  4.0f;
    private const float HullBottom = -5.0f;
    private const float HullMidY   =  2.0f;   // where triangle starts
    private const float HullApexY  =  5.0f;   // triangle apex y
    private const float HullTopBox =  5.5f;   // top of bounding rectangle

    // Pentagon wall vertices (CCW)
    private static readonly Vector2[] WallVerts = new Vector2[]
    {
        new Vector2(-HullHalfW, HullBottom),
        new Vector2( HullHalfW, HullBottom),
        new Vector2( HullHalfW, HullMidY),
        new Vector2( 0f,        HullApexY),
        new Vector2(-HullHalfW, HullMidY),
    };

    // ── Public API ───────────────────────────────────────────────────────────
    public void LoadInterior(ShipInteriorData data) { interiorData = data; Build(); }
    public ShipInteriorData CurrentData => interiorData;

    // ── Lifecycle ────────────────────────────────────────────────────────────
    void Awake()
    {
        if (shipCamera == null)
            shipCamera = GetComponentInChildren<Camera>();

        if (playerCharacter == null)
        {
            var go = GameObject.FindWithTag("PlayerInterior");
            if (go != null) playerCharacter = go.transform;
        }

        if (backgroundRenderer == null)
        {
            var bg = transform.Find("InteriorBackground");
            if (bg != null) backgroundRenderer = bg.GetComponent<SpriteRenderer>();
        }
    }

    void Start()
    {
        if (interiorData != null) Build();
    }

    // ── Build ─────────────────────────────────────────────────────────────────
    private void Build()
    {
        ClearSpawnedStations();
        ApplyVisuals();
        SpawnHull();
        SpawnStations();
        SpawnInteriorStars();
        EnsurePlayerCollider();
    }

    private void ApplyVisuals()
    {
        if (shipCamera != null)
        {
            shipCamera.orthographicSize = interiorData.cameraOrthoSize;
            shipCamera.backgroundColor  = new Color(0.02f, 0.03f, 0.08f);
        }

        if (backgroundRenderer != null)
        {
            backgroundRenderer.sprite       = GenerateSolidSprite(Color.white);
            backgroundRenderer.color        = new Color(0.02f, 0.03f, 0.08f);
            backgroundRenderer.sortingOrder = -10;   // behind the hull
            ApplyUnlitMaterial(backgroundRenderer);
            float camH = interiorData.cameraOrthoSize * 2f;
            float camW = camH * (shipCamera != null ? shipCamera.aspect : 1.78f);
            backgroundRenderer.transform.localScale = new Vector3(camW, camH, 1f);
        }

        if (playerCharacter != null)
            playerCharacter.localPosition = interiorData.playerStartPosition;
    }

    // ── Hull ──────────────────────────────────────────────────────────────────

    private void SpawnHull()
    {
        if (hullGO != null) Destroy(hullGO);
        hullGO = new GameObject("ShipHull");
        hullGO.transform.SetParent(transform, false);
        hullGO.transform.localPosition = Vector3.zero;

        Color spaceColor  = new Color(0.02f, 0.03f, 0.08f);
        Color hullColor   = new Color(0.08f, 0.11f, 0.20f);   // visible navy vs space
        Color borderColor = new Color(0.15f, 0.50f, 1.00f, 1.00f);  // solid neon blue outline
        Color accentColor = new Color(0.20f, 0.65f, 1.00f, 0.90f);

        float bw = HullHalfW * 2f;                      // body width  = 8
        float bh = HullTopBox - HullBottom;              // body height = 10.5
        float cx = 0f;
        float cy = (HullTopBox + HullBottom) * 0.5f;    // center y    = 0.25

        // Neon border outline — visibly larger than hull plate so it peeks around edges
        AddQuad(hullGO.transform, "HullBorder",
            new Vector3(cx, cy), new Vector3(bw + 0.3f, bh + 0.3f), borderColor, -6);

        // Main hull plate (rectangle that fills the full bounding box)
        AddQuad(hullGO.transform, "HullPlate",
            new Vector3(cx, cy), new Vector3(bw, bh), hullColor, -5);

        // Corner masks — background-colored triangles covering the top corners,
        // making the rectangle hull appear to taper to a triangle nose.
        float boxW  = HullHalfW;              // 4  (each corner box is half the hull width)
        float boxH  = HullApexY - HullMidY;   // 3
        float boxCY = (HullApexY + HullMidY) * 0.5f;  // 3.5

        // Left corner: masks the triangle above-left of the nose diagonal
        var leftMask = GenerateTriangleMaskSprite(false);
        AddSpriteQuad(hullGO.transform, "CornerMaskLeft",
            new Vector3(-HullHalfW * 0.5f, boxCY), new Vector3(boxW, boxH), leftMask, spaceColor, -1);

        // Right corner: masks the triangle above-right of the nose diagonal
        var rightMask = GenerateTriangleMaskSprite(true);
        AddSpriteQuad(hullGO.transform, "CornerMaskRight",
            new Vector3( HullHalfW * 0.5f, boxCY), new Vector3(boxW, boxH), rightMask, spaceColor, -1);

        // Floor accent line
        AddQuad(hullGO.transform, "FloorLine",
            new Vector3(0f, HullBottom + 0.04f), new Vector3(bw, 0.06f), accentColor, -4);

        // Nose accent lines along the diagonals
        AddDiagonalAccent(hullGO.transform, "NoseLeft",
            new Vector2(-HullHalfW, HullMidY), new Vector2(0f, HullApexY), accentColor, -3);
        AddDiagonalAccent(hullGO.transform, "NoseRight",
            new Vector2( HullHalfW, HullMidY), new Vector2(0f, HullApexY), accentColor, -3);

        // Side accent lines
        AddQuad(hullGO.transform, "SideLeft",
            new Vector3(-HullHalfW + 0.04f, (HullBottom + HullMidY) * 0.5f),
            new Vector3(0.06f, HullMidY - HullBottom), accentColor, -4);
        AddQuad(hullGO.transform, "SideRight",
            new Vector3( HullHalfW - 0.04f, (HullBottom + HullMidY) * 0.5f),
            new Vector3(0.06f, HullMidY - HullBottom), accentColor, -4);

        // Wall physics colliders
        AddWallColliders(hullGO.transform, WallVerts);
    }

    private void AddQuad(Transform parent, string name, Vector3 localPos, Vector3 scale, Color color, int sortOrder)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale    = scale;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite       = GenerateSolidSprite(Color.white);
        sr.color        = color;
        sr.sortingOrder = sortOrder;
        ApplyUnlitMaterial(sr);
    }

    private void AddSpriteQuad(Transform parent, string name, Vector3 localPos, Vector3 scale,
                                Sprite sprite, Color color, int sortOrder)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale    = scale;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite       = sprite;
        sr.color        = color;
        sr.sortingOrder = sortOrder;
        ApplyUnlitMaterial(sr);
    }

    private void AddDiagonalAccent(Transform parent, string name, Vector2 a, Vector2 b, Color color, int sortOrder)
    {
        Vector2 mid   = (a + b) * 0.5f;
        float   len   = Vector2.Distance(a, b);
        float   angle = Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg;

        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(mid.x, mid.y);
        go.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
        go.transform.localScale    = new Vector3(len, 0.06f, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite       = GenerateSolidSprite(Color.white);
        sr.color        = color;
        sr.sortingOrder = sortOrder;
        ApplyUnlitMaterial(sr);
    }

    /// <summary>
    /// Creates a right-triangle sprite for masking a corner of the hull rectangle.
    /// rightSide=false → upper-left triangle (for left corner mask).
    /// rightSide=true  → upper-right triangle (for right corner mask).
    /// </summary>
    private static Sprite GenerateTriangleMaskSprite(bool rightSide)
    {
        const int res = 128;
        var tex = new Texture2D(res, res, TextureFormat.RGBA32, false)
            { filterMode = FilterMode.Bilinear };

        for (int px = 0; px < res; px++)
        {
            for (int py = 0; py < res; py++)
            {
                float u = px / (float)res;
                float v = py / (float)res;
                // Left corner: mask where v > u  (above the diagonal from BL to TR)
                // Right corner: mask where v > 1-u (above the diagonal from BR to TL)
                bool masked = rightSide ? (v > 1f - u) : (v > u);
                tex.SetPixel(px, py, masked ? Color.white : Color.clear);
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, res, res), new Vector2(0.5f, 0.5f), res);
    }

    private void AddWallColliders(Transform parent, Vector2[] verts)
    {
        var wallsGO = new GameObject("Walls");
        wallsGO.transform.SetParent(parent, false);
        for (int i = 0; i < verts.Length; i++)
        {
            var segGO = new GameObject($"Wall_{i}");
            segGO.transform.SetParent(wallsGO.transform, false);
            var ec = segGO.AddComponent<EdgeCollider2D>();
            ec.points     = new[] { verts[i], verts[(i + 1) % verts.Length] };
            ec.edgeRadius = 0.05f;
        }
    }

    // ── Interior starfield ────────────────────────────────────────────────────
    private void SpawnInteriorStars()
    {
        var root = new GameObject("InteriorStars");
        root.transform.SetParent(transform, false);
        root.transform.localPosition = Vector3.zero;

        var tex = MakeStarTexture();
        var rng = new System.Random(31337);

        for (int i = 0; i < 140; i++)
        {
            float x  = (float)(rng.NextDouble() * 26f - 13f);   // ±13 world units
            float y  = (float)(rng.NextDouble() * 22f - 11f);   // ±11 world units
            float t  = (float)rng.NextDouble();
            float sz = Mathf.Lerp(0.14f, 0.03f, t);
            Color col = Color.Lerp(new Color(1f, 1f, 1f, 0.95f), new Color(0.55f, 0.65f, 0.9f, 0.45f), t);

            var go = new GameObject($"IStar{i}");
            go.transform.SetParent(root.transform, false);
            go.transform.localPosition = new Vector3(x, y, 0f);
            go.transform.localScale    = new Vector3(sz, sz, 1f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite       = Sprite.Create(tex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16f);
            sr.color        = col;
            sr.sortingOrder = -9;   // above background (-10), below hull (-5)
            ApplyUnlitMaterial(sr);
        }
    }

    private static Texture2D MakeStarTexture()
    {
        const int size = 16;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            { filterMode = FilterMode.Bilinear };
        float center = (size - 1) * 0.5f;
        for (int py = 0; py < size; py++)
        for (int px = 0; px < size; px++)
        {
            float dx = px - center, dy = py - center;
            float d  = Mathf.Sqrt(dx * dx + dy * dy);
            float a  = Mathf.Clamp01(1f - d / center);
            a = a * a;
            tex.SetPixel(px, py, new Color(1f, 1f, 1f, a));
        }
        tex.Apply();
        return tex;
    }

    // ── Player collider ───────────────────────────────────────────────────────
    private void EnsurePlayerCollider()
    {
        if (playerCharacter == null) return;
        if (playerCharacter.GetComponent<Collider2D>() == null)
        {
            var cc = playerCharacter.gameObject.AddComponent<CircleCollider2D>();
            cc.radius = 0.3f;
        }
    }

    // ── Stations ──────────────────────────────────────────────────────────────
    private void SpawnStations()
    {
        if (interiorData.stations == null || interiorData.stations.Length == 0) return;
        spawnedStations = new GameObject[interiorData.stations.Length];
        for (int i = 0; i < interiorData.stations.Length; i++)
        {
            var def = interiorData.stations[i];
            var go  = BuildStation(def);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(def.position.x, def.position.y, 0f);
            spawnedStations[i] = go;
        }
    }

    private GameObject BuildStation(ShipInteriorData.StationDefinition def)
    {
        var go = new GameObject(def.displayName);
        Vector2 sz = def.stationSize.sqrMagnitude > 0.01f ? def.stationSize : new Vector2(1.8f, 0.8f);

        // Outer border (slightly larger, darker)
        var borderGO = new GameObject("Border");
        borderGO.transform.SetParent(go.transform, false);
        var bsr = borderGO.AddComponent<SpriteRenderer>();
        bsr.sprite       = GenerateRectangleSprite(new Vector2(sz.x + 0.18f, sz.y + 0.14f));
        bsr.color        = def.lockedByDefault
            ? new Color(0.15f, 0.15f, 0.15f)
            : new Color(0.08f, 0.35f, 0.20f);
        bsr.sortingOrder = 4;
        ApplyUnlitMaterial(bsr);

        // Station face rectangle
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite       = GenerateRectangleSprite(sz);
        sr.color        = def.lockedByDefault ? def.lockedColor : def.unlockedColor;
        sr.sortingOrder = 5;
        ApplyUnlitMaterial(sr);

        // Station logic component
        var station = go.AddComponent<ShipStation>();
        station.InitFromDefinition(def);

        // Label above the station
        var labelGO = new GameObject("Label");
        labelGO.transform.SetParent(go.transform, false);
        labelGO.transform.localPosition = new Vector3(0f, sz.y * 0.5f + 0.38f, 0f);
        var tmp = labelGO.AddComponent<TMPro.TextMeshPro>();
        tmp.text         = def.displayName;
        tmp.fontSize     = 2.6f;
        tmp.alignment    = TMPro.TextAlignmentOptions.Center;
        tmp.color        = def.lockedByDefault ? Color.gray : Color.green;
        tmp.sortingOrder = 6;

        return go;
    }

    private void ClearSpawnedStations()
    {
        foreach (var go in spawnedStations)
            if (go != null) Destroy(go);
        spawnedStations = new GameObject[0];
        if (hullGO != null) { Destroy(hullGO); hullGO = null; }
    }

    // ── Sprite helpers ────────────────────────────────────────────────────────

    private static Sprite GenerateRectangleSprite(Vector2 worldSize)
    {
        const int ppu = 32;
        int w = Mathf.Max(1, Mathf.RoundToInt(worldSize.x * ppu));
        int h = Mathf.Max(1, Mathf.RoundToInt(worldSize.y * ppu));
        var tex = new Texture2D(w, h) { filterMode = FilterMode.Bilinear };
        var pixels = new Color[w * h];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
        tex.SetPixels(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), ppu);
    }

    private static Sprite GenerateSolidSprite(Color color)
    {
        var tex = new Texture2D(1, 1);
        tex.SetPixel(0, 0, color);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1);
    }

    private static Material s_unlitMaterial;
    private static void ApplyUnlitMaterial(SpriteRenderer sr)
    {
        if (s_unlitMaterial == null)
        {
            var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader != null) s_unlitMaterial = new Material(shader);
        }
        if (s_unlitMaterial != null)
            sr.material = s_unlitMaterial;
    }
}
