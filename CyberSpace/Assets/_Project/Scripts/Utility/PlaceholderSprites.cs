using UnityEngine;

/// <summary>
/// Generates a procedural placeholder sprite at runtime when no sprite is assigned.
/// Attach to any ship for dev-visible shapes before real art exists.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class PlaceholderSprites : MonoBehaviour
{
    public enum ShapeType { Circle, Diamond, Triangle }

    [SerializeField] private ShapeType shape = ShapeType.Circle;
    [SerializeField] private int resolution = 64;

    void Awake()
    {
        var sr = GetComponent<SpriteRenderer>();
        if (sr.sprite != null) return;

        Texture2D tex = new Texture2D(resolution, resolution);
        tex.filterMode = FilterMode.Bilinear;

        switch (shape)
        {
            case ShapeType.Diamond:
                FillPolygon(tex, new Vector2[]
                {
                    new Vector2(0.5f, 0.95f), new Vector2(0.95f, 0.5f),
                    new Vector2(0.5f, 0.05f), new Vector2(0.05f, 0.5f)
                });
                break;
            case ShapeType.Triangle:
                FillPolygon(tex, new Vector2[]
                {
                    new Vector2(0.5f, 0.95f), new Vector2(0.9f, 0.1f), new Vector2(0.1f, 0.1f)
                });
                break;
            default:
                FillCircle(tex);
                break;
        }

        tex.Apply();
        sr.sprite = Sprite.Create(tex, new Rect(0, 0, resolution, resolution),
                                  new Vector2(0.5f, 0.5f), resolution);
    }

    private void FillCircle(Texture2D tex)
    {
        int res = tex.width;
        float cx = res / 2f;
        float r  = cx - 1f;
        for (int x = 0; x < res; x++)
            for (int y = 0; y < res; y++)
            {
                float dx = x - cx, dy = y - cx;
                tex.SetPixel(x, y, dx * dx + dy * dy <= r * r ? Color.white : Color.clear);
            }
    }

    private void FillPolygon(Texture2D tex, Vector2[] poly)
    {
        int res = tex.width;
        for (int x = 0; x < res; x++)
            for (int y = 0; y < res; y++)
            {
                Vector2 uv = new Vector2(x / (float)res, y / (float)res);
                tex.SetPixel(x, y, InsidePolygon(poly, uv) ? Color.white : Color.clear);
            }
    }

    private static bool InsidePolygon(Vector2[] poly, Vector2 p)
    {
        bool inside = false;
        int  j      = poly.Length - 1;
        for (int i = 0; i < poly.Length; i++)
        {
            if ((poly[i].y > p.y) != (poly[j].y > p.y) &&
                p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x)
                inside = !inside;
            j = i;
        }
        return inside;
    }
}
