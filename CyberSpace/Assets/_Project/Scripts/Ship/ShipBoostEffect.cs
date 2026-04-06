using UnityEngine;

/// <summary>
/// Draws a fiery engine boost trail behind the player ship when moving.
/// Uses a stretched quad that scales and fades with velocity.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class ShipBoostEffect : MonoBehaviour
{
    [Header("Boost Visuals")]
    [SerializeField] private float minSpeed      = 0.5f;   // velocity threshold to show
    [SerializeField] private float maxSpeed      = 8f;
    [SerializeField] private float maxLength     = 2.5f;   // world-unit length at full speed
    [SerializeField] private float width         = 0.25f;

    [Header("Colours (inner → outer)")]
    [SerializeField] private Color innerColor = new Color(1f,   0.95f, 0.6f, 1f);   // white-yellow core
    [SerializeField] private Color outerColor = new Color(1f,   0.35f, 0.0f, 0.8f); // orange rim
    [SerializeField] private Color tipColor   = new Color(0.6f, 0.1f,  0.8f, 0f);   // purple fade-out

    private Rigidbody2D rb;
    private GameObject  flameRoot;
    private SpriteRenderer[] layers;  // inner core + outer glow
    private bool inMapMode;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        BuildFlame();
    }

    void Start()
    {
        EventBus.OnViewModeChanged += OnViewModeChanged;
        inMapMode = ViewModeManager.Instance?.CurrentMode == ViewModeManager.ViewMode.Map;
        flameRoot?.SetActive(false);
    }

    void OnDestroy() => EventBus.OnViewModeChanged -= OnViewModeChanged;

    private void OnViewModeChanged(ViewModeManager.ViewMode mode)
    {
        inMapMode = mode == ViewModeManager.ViewMode.Map;
        if (!inMapMode) flameRoot?.SetActive(false);
    }

    void LateUpdate()
    {
        if (flameRoot == null || !inMapMode) return;

        float speed = rb.linearVelocity.magnitude;
        bool shouldShow = speed >= minSpeed;
        flameRoot.SetActive(shouldShow);
        if (!shouldShow) return;

        float t      = Mathf.Clamp01((speed - minSpeed) / (maxSpeed - minSpeed));
        float length = Mathf.Lerp(0.2f, maxLength, t);

        // Position flame behind the ship (local -Y is rear of ship since sprite faces up)
        flameRoot.transform.localPosition = new Vector3(0f, -length * 0.5f, 0f);
        flameRoot.transform.localScale    = new Vector3(1f, 1f, 1f);
        flameRoot.transform.localRotation = Quaternion.identity;

        // Animate layers
        if (layers != null)
        {
            for (int i = 0; i < layers.Length; i++)
            {
                float layerT   = i / (float)(layers.Length - 1);
                Color baseCol  = Color.Lerp(innerColor, outerColor, layerT);
                Color finalCol = Color.Lerp(baseCol, tipColor, t * 0.3f);
                layers[i].color = finalCol;

                // Scale: core is narrow, outer is wider
                float w = width * (1f - layerT * 0.5f);
                layers[i].transform.localScale = new Vector3(w, length * (1f - layerT * 0.15f), 1f);
                layers[i].transform.localPosition = Vector3.zero;
            }
        }
    }

    private void BuildFlame()
    {
        flameRoot = new GameObject("BoostFlame");
        flameRoot.transform.SetParent(transform, false);

        // 3 layered quads (inner bright, mid orange, outer glow)
        int numLayers = 3;
        layers = new SpriteRenderer[numLayers];

        for (int i = 0; i < numLayers; i++)
        {
            var go  = new GameObject($"FlameLayer{i}");
            go.transform.SetParent(flameRoot.transform, false);
            var sr  = go.AddComponent<SpriteRenderer>();
            sr.sprite       = MakePixel();
            sr.color        = Color.white;
            sr.sortingOrder = -(numLayers - i);  // inner renders on top
            layers[i] = sr;
        }
    }

    private static Sprite MakePixel()
    {
        var t = new Texture2D(1, 1);
        t.SetPixel(0, 0, Color.white);
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
    }
}
