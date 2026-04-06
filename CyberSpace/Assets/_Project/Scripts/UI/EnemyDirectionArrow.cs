using TMPro;
using UnityEngine;

/// <summary>
/// Shown in Map mode only. Rotates to point at the nearest unhacked enemy ship.
/// Fades out when an enemy is already in the camera view.
/// </summary>
public class EnemyDirectionArrow : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private RectTransform   arrowImage;   // the arrow UI element
    [SerializeField] private TextMeshProUGUI distanceText; // optional label "42 u"

    [Header("Settings")]
    [SerializeField] private float edgePadding = 60f;    // pixels from screen edge
    [SerializeField] private float hideDistance = 8f;    // hide when ship this close

    private Transform playerShip;
    private Camera    mapCamera;

    void Start()
    {
        EventBus.OnViewModeChanged += OnViewModeChanged;
        OnViewModeChanged(ViewModeManager.Instance != null
            ? ViewModeManager.Instance.CurrentMode
            : ViewModeManager.ViewMode.Ship);
    }

    void OnDestroy() => EventBus.OnViewModeChanged -= OnViewModeChanged;

    private void OnViewModeChanged(ViewModeManager.ViewMode mode)
    {
        bool show = mode == ViewModeManager.ViewMode.Map;
        if (arrowImage   != null) arrowImage.gameObject.SetActive(show);
        if (distanceText != null) distanceText.gameObject.SetActive(show);
    }

    void LateUpdate()
    {
        if (arrowImage == null || !arrowImage.gameObject.activeSelf) return;

        // Lazy-resolve references
        if (playerShip == null)
        {
            var ps = GameObject.FindWithTag("Player");
            if (ps != null) playerShip = ps.transform;
        }
        if (mapCamera == null)
            mapCamera = Camera.main;

        if (playerShip == null || mapCamera == null) return;

        var target = FindNearestEnemy();
        if (target == null) { arrowImage.gameObject.SetActive(false); return; }

        arrowImage.gameObject.SetActive(true);

        Vector3 worldPos  = target.transform.position;
        Vector3 screenPos = mapCamera.WorldToScreenPoint(worldPos);

        // If on screen and close enough, hide arrow
        bool onScreen = screenPos.z > 0 &&
                        screenPos.x > 0 && screenPos.x < Screen.width &&
                        screenPos.y > 0 && screenPos.y < Screen.height;
        float dist = Vector2.Distance(playerShip.position, target.transform.position);
        if (onScreen && dist < hideDistance) { arrowImage.gameObject.SetActive(false); return; }

        // Point arrow toward target from screen centre
        Vector2 centre    = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
        Vector2 direction = ((Vector2)screenPos - centre).normalized;
        float   angle     = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;
        arrowImage.localRotation = Quaternion.Euler(0, 0, angle);

        // Position on screen edge
        float hw = Screen.width  * 0.5f - edgePadding;
        float hh = Screen.height * 0.5f - edgePadding;
        Vector2 clamped = ClampToRect(direction, hw, hh);
        arrowImage.anchoredPosition = clamped;

        if (distanceText != null)
            distanceText.text = $"{dist:F0}u";
    }

    private ShipInstance FindNearestEnemy()
    {
        if (playerShip == null) return null;

        ShipInstance nearest = null;
        float nearestDist = float.MaxValue;

        foreach (var ship in Object.FindObjectsByType<ShipInstance>(FindObjectsSortMode.None))
        {
            if (ship.State == ShipState.Hidden || ship.State == ShipState.Hacked) continue;
            float d = Vector2.Distance(playerShip.position, ship.transform.position);
            if (d < nearestDist) { nearestDist = d; nearest = ship; }
        }
        return nearest;
    }

    private static Vector2 ClampToRect(Vector2 dir, float hw, float hh)
    {
        if (Mathf.Abs(dir.x) * hh > Mathf.Abs(dir.y) * hw)
        {
            float s = hw / Mathf.Abs(dir.x);
            return new Vector2(Mathf.Sign(dir.x) * hw, dir.y * s);
        }
        else
        {
            float s = hh / Mathf.Abs(dir.y);
            return new Vector2(dir.x * s, Mathf.Sign(dir.y) * hh);
        }
    }
}
