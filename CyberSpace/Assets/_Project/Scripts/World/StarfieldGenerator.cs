using UnityEngine;

/// <summary>
/// Generates a simple procedural starfield using small sprites.
/// Stars are static in world space — both the map camera and ship camera see them.
/// The ship camera's background matches the map camera's deep-space colour.
/// </summary>
public class StarfieldGenerator : MonoBehaviour
{
    [Header("Star Count")]
    [SerializeField] private int   starCount      = 300;
    [SerializeField] private float fieldRadius    = 120f;   // world-space radius

    [Header("Star Appearance")]
    [SerializeField] private float minSize    = 0.04f;
    [SerializeField] private float maxSize    = 0.18f;
    [SerializeField] private int   sortingOrder = -10;

    [Header("Colours")]
    [SerializeField] private Color  nearColour  = new Color(1f,   1f,   1f,   1f);
    [SerializeField] private Color  farColour   = new Color(0.55f,0.65f,0.9f,  0.6f);

    // Keep reference so we can rebuild if needed
    private GameObject starsRoot;

    void Awake() => Build();

    [ContextMenu("Rebuild Stars")]
    public void Build()
    {
        if (starsRoot != null) Destroy(starsRoot);

        starsRoot = new GameObject("Stars");
        starsRoot.transform.SetParent(transform, false);
        starsRoot.transform.localPosition = Vector3.zero;

        var tex  = MakeCircle();
        var rng  = new System.Random(42);   // deterministic

        for (int i = 0; i < starCount; i++)
        {
            float angle  = (float)(rng.NextDouble() * Mathf.PI * 2f);
            float dist   = (float)rng.NextDouble() * fieldRadius;
            float x      = Mathf.Cos(angle) * dist;
            float y      = Mathf.Sin(angle) * dist;
            float t      = (float)rng.NextDouble();          // bright(0) .. dim(1)
            float sz     = Mathf.Lerp(maxSize, minSize, t);
            Color col    = Color.Lerp(nearColour, farColour, t);

            var go = new GameObject($"Star{i}");
            go.transform.SetParent(starsRoot.transform, false);
            go.transform.localPosition  = new Vector3(x, y, 0f);
            go.transform.localScale     = new Vector3(sz, sz, 1f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite       = Sprite.Create(tex, new Rect(0,0,16,16), new Vector2(0.5f,0.5f), 16f);
            sr.color        = col;
            sr.sortingOrder = sortingOrder;
        }
    }

    private static Texture2D MakeCircle()
    {
        const int size = 16;
        var t = new Texture2D(size, size, TextureFormat.RGBA32, false);
        t.filterMode = FilterMode.Bilinear;
        float center = (size - 1) * 0.5f;
        float radius = center;
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float dx = x - center, dy = y - center;
            float dist = Mathf.Sqrt(dx * dx + dy * dy);
            float alpha = Mathf.Clamp01(1f - dist / radius);
            // soft-edged circle: full alpha inside, falloff at edge
            alpha = alpha * alpha;
            t.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
        }
        t.Apply();
        return t;
    }
}
