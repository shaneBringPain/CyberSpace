using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Procedurally generates placeholder sprites for ships and station icons at runtime.
/// All sprites are drawn pixel-by-pixel using Texture2D.SetPixel, then cached to avoid
/// redundant allocations. Call these from Awake/Start before the first render.
///
/// Sprite sizes:
///   Ship icons  — 64×64 px
///   Station icons — 32×32 px
///   Player sprite — 32×32 px
/// </summary>
public static class PlaceholderSprites
{
    // ── Cache ─────────────────────────────────────────────────────────────────
    // Key formats:
    //   Ships   : "ship_{tier}_{r:000}{g:000}{b:000}"
    //   Stations: "station_{phase}"
    //   Player  : "player"
    private static readonly Dictionary<string, Sprite> _cache = new Dictionary<string, Sprite>();

    // ── Background colour shared by all sprites ───────────────────────────────
    private static readonly Color _background = Color.black;

    // ═════════════════════════════════════════════════════════════════════════
    //  PUBLIC API
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Returns a 64×64 sprite representing an enemy ship of the given tier.
    /// The shape is drawn in <paramref name="color"/> on a black background.
    /// </summary>
    public static Sprite CreateShipSprite(ShipTier tier, Color color)
    {
        string key = $"ship_{tier}_{ColorKey(color)}";
        if (_cache.TryGetValue(key, out Sprite cached)) return cached;

        const int size = 64;
        Texture2D tex = NewTexture(size, _background);

        switch (tier)
        {
            case ShipTier.Tier1_Easy:   DrawTier1Diamond(tex, color);  break;
            case ShipTier.Tier2_Medium: DrawTier2Hexagon(tex, color);  break;
            case ShipTier.Tier3_Hard:   DrawTier3Chevron(tex, color);  break;
            case ShipTier.Boss:         DrawBossStar(tex, color);      break;
        }

        tex.Apply();
        Sprite sprite = MakeSprite(tex, size);
        _cache[key] = sprite;
        return sprite;
    }

    /// <summary>
    /// Returns a 32×32 sprite icon representing the given hack phase.
    /// </summary>
    public static Sprite CreateStationIcon(HackPhase phase)
    {
        string key = $"station_{phase}";
        if (_cache.TryGetValue(key, out Sprite cached)) return cached;

        const int size = 32;
        Texture2D tex = NewTexture(size, _background);

        switch (phase)
        {
            case HackPhase.Recon:        DrawReconRadar(tex);       break;
            case HackPhase.Enumeration:  DrawEnumMagnify(tex);      break;
            case HackPhase.Exploitation: DrawExploitBolt(tex);      break;
            case HackPhase.Persistence:  DrawPersistAnchor(tex);    break;
        }

        tex.Apply();
        Sprite sprite = MakeSprite(tex, size);
        _cache[key] = sprite;
        return sprite;
    }

    /// <summary>
    /// Returns a 32×32 white upward-pointing chevron representing the player ship.
    /// </summary>
    public static Sprite CreatePlayerSprite()
    {
        const string key = "player";
        if (_cache.TryGetValue(key, out Sprite cached)) return cached;

        const int size = 32;
        Texture2D tex = NewTexture(size, _background);
        DrawPlayerChevron(tex, Color.white);
        tex.Apply();

        Sprite sprite = MakeSprite(tex, size);
        _cache[key] = sprite;
        return sprite;
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  SHIP SHAPES  (64×64)
    // ═════════════════════════════════════════════════════════════════════════

    // Tier 1 — rotated square (diamond), ~20 px wide
    private static void DrawTier1Diamond(Texture2D tex, Color col)
    {
        int cx = 32, cy = 32;
        int half = 10; // half-diagonal → ~20 px wide

        for (int y = 0; y < tex.height; y++)
        for (int x = 0; x < tex.width;  x++)
        {
            int dx = Mathf.Abs(x - cx);
            int dy = Mathf.Abs(y - cy);
            if (dx + dy <= half)
                tex.SetPixel(x, y, col);
        }
    }

    // Tier 2 — regular hexagon, ~28 px wide (radius 14)
    private static void DrawTier2Hexagon(Texture2D tex, Color col)
    {
        int cx = 32, cy = 32;
        float r = 14f;

        for (int y = 0; y < tex.height; y++)
        for (int x = 0; x < tex.width;  x++)
        {
            float fx = x - cx, fy = y - cy;
            // Flat-top hex: test all 6 edge half-planes
            if (IsInsideHexagon(fx, fy, r))
                tex.SetPixel(x, y, col);
        }
    }

    // Tier 3 — upward arrow / chevron, ~30 px wide
    private static void DrawTier3Chevron(Texture2D tex, Color col)
    {
        // Arrow made of two lines from (32,50) down to (17,18) and (47,18),
        // plus a vertical spine from (32,50) to (32,18).
        int cx = 32;
        // Filled triangle pointing up
        int tipY  = 50;   // apex (top of arrow, y grows upward in tex coords)
        int baseY = 18;
        int halfW = 15;   // half-width at base

        for (int y = baseY; y <= tipY; y++)
        {
            // Linearly interpolate the half-width from full at base to 0 at tip
            float t = (float)(y - baseY) / (tipY - baseY);
            int hw = Mathf.RoundToInt(halfW * (1f - t));
            for (int x = cx - hw; x <= cx + hw; x++)
                tex.SetPixel(x, y, col);
        }
    }

    // Boss — large 8-point star / X, ~40 px across
    private static void DrawBossStar(Texture2D tex, Color col)
    {
        int cx = 32, cy = 32;
        int arm = 20;   // arm length
        int thickness = 4; // half-thickness of each arm

        for (int y = 0; y < tex.height; y++)
        for (int x = 0; x < tex.width;  x++)
        {
            int dx = x - cx, dy = y - cy;

            // Axis-aligned cross (+)
            bool onCross = (Mathf.Abs(dx) <= thickness && Mathf.Abs(dy) <= arm)
                        || (Mathf.Abs(dy) <= thickness && Mathf.Abs(dx) <= arm);

            // Diagonal cross (×)
            // Rotate point 45° and apply the same test
            float rx = (dx + dy) * 0.7071f;
            float ry = (dy - dx) * 0.7071f;
            bool onDiag = (Mathf.Abs(rx) <= thickness && Mathf.Abs(ry) <= arm)
                       || (Mathf.Abs(ry) <= thickness && Mathf.Abs(rx) <= arm);

            if (onCross || onDiag)
                tex.SetPixel(x, y, col);
        }
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  STATION ICONS  (32×32)
    // ═════════════════════════════════════════════════════════════════════════

    // Recon — concentric ring segments (radar sweep look)
    private static void DrawReconRadar(Texture2D tex)
    {
        Color col = new Color(0f, 0.9f, 0.4f); // green
        int cx = 16, cy = 16;
        int[] radii = { 4, 7, 10, 13 };
        float ringWidth = 1.2f;

        foreach (int r in radii)
        {
            // Draw upper-right quadrant ring segment (radar "sweep" aesthetic)
            for (int y = 0; y < tex.height; y++)
            for (int x = 0; x < tex.width;  x++)
            {
                float dist = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                if (Mathf.Abs(dist - r) <= ringWidth)
                {
                    // Fade out lower-left quadrant to give directional feel
                    bool sweep = (x >= cx || y >= cy);
                    if (sweep) tex.SetPixel(x, y, col);
                }
            }
        }

        // Crosshair lines through centre
        DrawLine(tex, cx, cy - 13, cx, cy + 13, col);
        DrawLine(tex, cx - 13, cy, cx + 13, cy, col);
    }

    // Enumeration — filled square with a square hole (magnifying glass body)
    private static void DrawEnumMagnify(Texture2D tex)
    {
        Color col = new Color(0.9f, 0.7f, 0f); // amber
        // Outer square
        DrawRect(tex, 6, 6, 14, 14, col);
        // Inner hole (black)
        DrawRect(tex, 9, 9, 8, 8, _background);
        // Handle line from bottom-right of lens
        DrawLine(tex, 20, 6, 26, 0, col);
        DrawLine(tex, 21, 6, 27, 0, col); // 2-px thick
    }

    // Exploitation — lightning bolt zigzag
    private static void DrawExploitBolt(Texture2D tex)
    {
        Color col = new Color(1f, 0.3f, 0.1f); // orange-red

        // Points of the zigzag bolt (pixel coords, y=0 at bottom in texture)
        // Top: (19,28) → mid-right: (13,18) → mid-left: (18,18) → bottom: (12,4)
        // We draw filled trapezoid segments for thickness
        DrawThickLine(tex, 19, 28, 13, 18, col, 2);
        DrawThickLine(tex, 13, 18, 18, 18, col, 2);
        DrawThickLine(tex, 18, 18, 12,  4, col, 2);
    }

    // Persistence — anchor (vertical line + arc at bottom + crossbar)
    private static void DrawPersistAnchor(Texture2D tex)
    {
        Color col = new Color(0.4f, 0.6f, 1f); // blue
        int cx = 16;

        // Vertical spine
        DrawLine(tex, cx, 6, cx, 26, col);
        DrawLine(tex, cx + 1, 6, cx + 1, 26, col); // 2-px wide

        // Circle at top of anchor (the ring)
        DrawFilledCircle(tex, cx, 24, 3, col);
        DrawFilledCircle(tex, cx, 24, 2, _background); // hollow it out

        // Horizontal crossbar
        DrawLine(tex, cx - 6, 18, cx + 7, 18, col);
        DrawLine(tex, cx - 6, 19, cx + 7, 19, col);

        // Bottom arc — semi-circle at bottom of spine
        float arcR = 7f;
        int arcCy = 12;
        for (int x = 0; x < tex.width; x++)
        for (int y = 0; y < tex.height; y++)
        {
            float dist = Mathf.Sqrt((x - cx) * (x - cx) + (y - arcCy) * (y - arcCy));
            // Only draw lower arc (y < arcCy) and thin ring
            if (Mathf.Abs(dist - arcR) <= 1.2f && y <= arcCy)
                tex.SetPixel(x, y, col);
        }
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  PLAYER  (32×32)
    // ═════════════════════════════════════════════════════════════════════════

    private static void DrawPlayerChevron(Texture2D tex, Color col)
    {
        // Upward-pointing open chevron / arrowhead: two diagonal strokes
        // Left stroke: from (6,8) to (16,24)
        // Right stroke: from (26,8) to (16,24)
        DrawThickLine(tex, 6,  8, 16, 24, col, 2);
        DrawThickLine(tex, 26, 8, 16, 24, col, 2);
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  HELPER DRAW METHODS
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>Fills every pixel within radius <paramref name="r"/> of (cx, cy).</summary>
    public static void DrawFilledCircle(Texture2D tex, int cx, int cy, int r, Color col)
    {
        int r2 = r * r;
        for (int y = cy - r; y <= cy + r; y++)
        for (int x = cx - r; x <= cx + r; x++)
        {
            if (x < 0 || x >= tex.width || y < 0 || y >= tex.height) continue;
            int dx = x - cx, dy = y - cy;
            if (dx * dx + dy * dy <= r2)
                tex.SetPixel(x, y, col);
        }
    }

    /// <summary>Draws a 1-pixel-wide line using Bresenham's algorithm.</summary>
    public static void DrawLine(Texture2D tex, int x0, int y0, int x1, int y1, Color col)
    {
        int dx =  Mathf.Abs(x1 - x0), sx = x0 < x1 ? 1 : -1;
        int dy = -Mathf.Abs(y1 - y0), sy = y0 < y1 ? 1 : -1;
        int err = dx + dy;

        while (true)
        {
            if (x0 >= 0 && x0 < tex.width && y0 >= 0 && y0 < tex.height)
                tex.SetPixel(x0, y0, col);
            if (x0 == x1 && y0 == y1) break;
            int e2 = 2 * err;
            if (e2 >= dy) { err += dy; x0 += sx; }
            if (e2 <= dx) { err += dx; y0 += sy; }
        }
    }

    /// <summary>Fills an axis-aligned rectangle (x, y = bottom-left corner).</summary>
    public static void DrawRect(Texture2D tex, int x, int y, int w, int h, Color col)
    {
        for (int row = y; row < y + h; row++)
        for (int col2 = x; col2 < x + w; col2++)
        {
            if (col2 < 0 || col2 >= tex.width || row < 0 || row >= tex.height) continue;
            tex.SetPixel(col2, row, col);
        }
    }

    // Draws a line with extra perpendicular thickness (≈ pixel-art safe)
    private static void DrawThickLine(Texture2D tex, int x0, int y0, int x1, int y1, Color col, int halfThick)
    {
        for (int t = -halfThick; t <= halfThick; t++)
        {
            // Offset perpendicular to the line direction
            bool steeper = Mathf.Abs(y1 - y0) > Mathf.Abs(x1 - x0);
            if (steeper)
                DrawLine(tex, x0 + t, y0, x1 + t, y1, col);
            else
                DrawLine(tex, x0, y0 + t, x1, y1 + t, col);
        }
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  UTILITIES
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>Creates a new <see cref="Texture2D"/> filled with <paramref name="fill"/>.</summary>
    private static Texture2D NewTexture(int size, Color fill)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point; // crisp pixel art, no blur

        Color[] pixels = new Color[size * size];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = fill;
        tex.SetPixels(pixels);
        return tex;
    }

    /// <summary>Wraps the texture in a Sprite centred at (0.5, 0.5).</summary>
    private static Sprite MakeSprite(Texture2D tex, int size)
    {
        return Sprite.Create(
            tex,
            new Rect(0, 0, size, size),
            new Vector2(0.5f, 0.5f),
            size,                       // pixels-per-unit = size keeps the sprite at 1 Unity unit
            0,
            SpriteMeshType.FullRect
        );
    }

    /// <summary>Returns true when (fx, fy) is inside a flat-top regular hexagon of radius r.</summary>
    private static bool IsInsideHexagon(float fx, float fy, float r)
    {
        float q2x = Mathf.Abs(fx);
        float q2y = Mathf.Abs(fy);
        // Flat-top hex: width = r, height = r * sqrt(3)/2
        if (q2x > r) return false;
        float limit = r * 0.5773f; // r / sqrt(3)
        return q2y <= r * 0.8660f && q2y <= -q2x * 0.5773f + r * 1.1547f;
    }

    /// <summary>Produces a short string key from a colour's RGB bytes.</summary>
    private static string ColorKey(Color c)
    {
        Color32 c32 = c;
        return $"{c32.r:000}{c32.g:000}{c32.b:000}";
    }
}
