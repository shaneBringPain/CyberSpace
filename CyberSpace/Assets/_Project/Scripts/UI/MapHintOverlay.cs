using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Standalone map-mode HUD built entirely from code — no inspector wiring required.
/// Shows the netdiscover stamina bar in the bottom-left corner.
/// Bar DEPLETES (green→empty) while active; REFILLS (blue) while inactive.
/// Locked (red text, blue filling bar) when depleted to zero until fully recharged.
/// </summary>
public class MapHintOverlay : MonoBehaviour
{
    private GameObject      overlayRoot;
    private TextMeshProUGUI hintText;
    private Image           staminaFill;

    // colours
    private static readonly Color ColActive   = new Color(0.2f,  1f,   0.5f);
    private static readonly Color ColReady    = new Color(0.9f,  0.85f,0.3f);
    private static readonly Color ColLocked   = new Color(0.9f,  0.3f, 0.3f);
    private static readonly Color ColRegen    = new Color(0.35f, 0.6f, 1f);

    void Awake()
    {
        BuildOverlay();
        overlayRoot.SetActive(false);
    }

    void Start()
    {
        EventBus.OnViewModeChanged            += OnViewModeChanged;
        EventBus.OnNetdiscoverToggled         += OnNetdiscoverToggled;
        EventBus.OnNetdiscoverStaminaUpdated  += OnStaminaUpdated;

        // Reflect current state immediately
        bool isMap = ViewModeManager.Instance?.CurrentMode == ViewModeManager.ViewMode.Map;
        overlayRoot.SetActive(isMap);
        RefreshDisplay(ScanRangeIndicator.Stamina, ScanRangeIndicator.IsActive, ScanRangeIndicator.IsLocked);
    }

    void OnDestroy()
    {
        EventBus.OnViewModeChanged            -= OnViewModeChanged;
        EventBus.OnNetdiscoverToggled         -= OnNetdiscoverToggled;
        EventBus.OnNetdiscoverStaminaUpdated  -= OnStaminaUpdated;
    }

    // ── Handlers ─────────────────────────────────────────────────────────────
    private void OnViewModeChanged(ViewModeManager.ViewMode mode)
        => overlayRoot.SetActive(mode == ViewModeManager.ViewMode.Map);

    private void OnNetdiscoverToggled(bool active)
        => RefreshDisplay(ScanRangeIndicator.Stamina, active, ScanRangeIndicator.IsLocked);

    private void OnStaminaUpdated(float stamina, bool locked)
        => RefreshDisplay(stamina, ScanRangeIndicator.IsActive, locked);

    // ── Display logic ─────────────────────────────────────────────────────────
    private void RefreshDisplay(float stamina, bool active, bool locked)
    {
        if (staminaFill != null) staminaFill.fillAmount = stamina;

        if (hintText == null) return;

        if (active)
        {
            hintText.text  = "● NETDISCOVER: ON  (press [N] to stop)";
            hintText.color = ColActive;
            if (staminaFill != null) staminaFill.color = ColActive;
        }
        else if (locked)
        {
            int pct = Mathf.RoundToInt(stamina * 100f);
            hintText.text  = $"◌ RECHARGING...  {pct}%";
            hintText.color = ColLocked;
            if (staminaFill != null) staminaFill.color = ColRegen;
        }
        else if (stamina < 1f)
        {
            int pct = Mathf.RoundToInt(stamina * 100f);
            hintText.text  = $"○ Press [N] to scan  ({pct}%)";
            hintText.color = ColReady;
            if (staminaFill != null) staminaFill.color = ColRegen;
        }
        else
        {
            hintText.text  = "○ Press [N] to run netdiscover";
            hintText.color = ColReady;
            if (staminaFill != null) staminaFill.color = ColActive;
        }
    }

    // ── UI construction ───────────────────────────────────────────────────────
    private void BuildOverlay()
    {
        overlayRoot = new GameObject("MapHintOverlay");
        var canvas = overlayRoot.AddComponent<Canvas>();
        canvas.renderMode   = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 60;
        var scaler = overlayRoot.AddComponent<CanvasScaler>();
        scaler.uiScaleMode         = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode     = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight  = 0.5f;
        overlayRoot.AddComponent<GraphicRaycaster>();

        // Panel — bottom-left corner, 30% wide, ~11% tall
        var panel = MakeRect(overlayRoot.transform, "Panel",
            new Vector2(0f, 0f), new Vector2(0.30f, 0.11f),
            Vector2.zero, Vector2.zero);
        panel.gameObject.AddComponent<Image>().color = new Color(0.03f, 0.07f, 0.13f, 0.93f);

        // Hint text — upper 65% of panel
        var textRT = MakeRect(panel, "HintText",
            new Vector2(0f, 0.35f), new Vector2(1f, 1f),
            new Vector2(10f, 2f), new Vector2(-10f, -2f));
        hintText = textRT.gameObject.AddComponent<TextMeshProUGUI>();
        hintText.text      = "○ Press [N] to run netdiscover";
        hintText.fontSize  = 18f;
        hintText.color     = ColReady;
        hintText.alignment = TextAlignmentOptions.MidlineLeft;
        hintText.fontStyle = FontStyles.Bold;

        // Bar track — lower 28% of panel
        var trackRT = MakeRect(panel, "StaminaTrack",
            new Vector2(0.01f, 0.05f), new Vector2(0.99f, 0.33f),
            Vector2.zero, Vector2.zero);
        trackRT.gameObject.AddComponent<Image>().color = new Color(0.08f, 0.08f, 0.08f, 0.9f);

        // Bar fill — starts full (stamina = 1)
        var fillRT = MakeRect(trackRT, "StaminaFill", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        staminaFill = fillRT.gameObject.AddComponent<Image>();
        staminaFill.color      = ColActive;
        staminaFill.type       = Image.Type.Filled;
        staminaFill.fillMethod = Image.FillMethod.Horizontal;
        staminaFill.fillAmount = 1f;
    }

    private static RectTransform MakeRect(Transform parent, string name,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = offsetMin;
        rt.offsetMax = offsetMax;
        return rt;
    }
}
