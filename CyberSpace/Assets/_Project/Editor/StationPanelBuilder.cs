#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Builds the complete StationPanel UI and wires StationUIManager.
/// Also builds the ScanHUD overlay.
/// Menu: CyberSpace > Build Station Panel
///       CyberSpace > Build Scan HUD
/// </summary>
public static class StationPanelBuilder
{
    // ── Station Panel ─────────────────────────────────────────────────────────
    [MenuItem("CyberSpace/Build Station Panel")]
    public static void BuildStationPanel()
    {
        var canvas = GameObject.Find("UI_Canvas");
        if (canvas == null) { Debug.LogError("[StationPanelBuilder] UI_Canvas not found."); return; }

        var old = canvas.transform.Find("StationPanel")?.gameObject;
        if (old != null) Object.DestroyImmediate(old);

        // ── Root panel ─────────────────────────────────────────────────────────
        var panel = MakePanel(canvas.transform, "StationPanel",
            new Vector2(0.54f, 0f), new Vector2(1.0f, 1.0f),
            new Color(0.035f, 0.055f, 0.10f, 0.98f));

        // Left cyan accent bar
        MakePanel(panel.transform, "AccentBar",
            Vector2.zero, new Vector2(0.004f, 1f),
            new Color(0f, 0.85f, 1f, 0.9f));

        // ── Header (top 13%) ───────────────────────────────────────────────────
        // Row 1: type tag (left) + close hint (right)
        MakeLabel(panel.transform, "TypeTagText",
            new Vector2(0.025f, 0.955f), new Vector2(0.65f, 1.0f),
            "[ RECON BAY ]", 10, new Color(0f, 0.85f, 1f));

        MakeLabel(panel.transform, "CloseHintText",
            new Vector2(0.65f, 0.955f), new Vector2(0.99f, 1.0f),
            "[E] close", 10, new Color(0.35f, 0.45f, 0.5f),
            alignment: TextAlignmentOptions.MidlineRight);

        // Row 2: Bay title
        MakeLabel(panel.transform, "TitleText",
            new Vector2(0.025f, 0.895f), new Vector2(0.99f, 0.955f),
            "Recon Bay", 22, Color.white, bold: true);

        // Row 3: Description (one-liner)
        MakeLabel(panel.transform, "DescriptionText",
            new Vector2(0.025f, 0.87f), new Vector2(0.99f, 0.898f),
            "Run reconnaissance tools against targets.", 10,
            new Color(0.45f, 0.6f, 0.75f));

        // Horizontal rule
        MakePanel(panel.transform, "RuleHeader",
            new Vector2(0.015f, 0.865f), new Vector2(0.985f, 0.869f),
            new Color(0f, 0.85f, 1f, 0.25f));

        // ── Column headers (just inside body) ─────────────────────────────────
        MakeLabel(panel.transform, "CmdHeaderText",
            new Vector2(0.025f, 0.84f), new Vector2(0.40f, 0.865f),
            "COMMANDS", 9, new Color(0f, 0.75f, 1f), bold: true);

        MakeLabel(panel.transform, "OutHeaderText",
            new Vector2(0.415f, 0.84f), new Vector2(0.985f, 0.865f),
            "OUTPUT", 9, new Color(0f, 0.75f, 1f), bold: true);

        // Thin rule under column headers
        MakePanel(panel.transform, "RuleColumns",
            new Vector2(0.015f, 0.837f), new Vector2(0.985f, 0.840f),
            new Color(0f, 0.85f, 1f, 0.15f));

        // Vertical column divider
        MakePanel(panel.transform, "ColDivider",
            new Vector2(0.400f, 0.09f), new Vector2(0.403f, 0.840f),
            new Color(0f, 0.85f, 1f, 0.2f));

        // ── Left column: Choice container ──────────────────────────────────────
        var choiceContainer = new GameObject("ChoiceContainer");
        choiceContainer.transform.SetParent(panel.transform, false);
        var ccRT = choiceContainer.AddComponent<RectTransform>();
        ccRT.anchorMin = new Vector2(0.015f, 0.18f);
        ccRT.anchorMax = new Vector2(0.395f, 0.835f);
        ccRT.offsetMin = ccRT.offsetMax = Vector2.zero;
        var vlg = choiceContainer.AddComponent<VerticalLayoutGroup>();
        vlg.spacing                = 6f;
        vlg.childAlignment         = TextAnchor.UpperLeft;
        vlg.childControlWidth      = true;
        vlg.childControlHeight     = true;
        vlg.childForceExpandWidth  = true;
        vlg.childForceExpandHeight = false;
        vlg.padding = new RectOffset(4, 4, 4, 4);

        // ── Hint panel (left col bottom, hidden by default) ────────────────────
        var hintPanel = MakePanel(panel.transform, "HintPanel",
            new Vector2(0.015f, 0.09f), new Vector2(0.395f, 0.18f),
            new Color(0.08f, 0.12f, 0.06f, 0.9f));
        hintPanel.SetActive(false);

        MakePanel(hintPanel.transform, "HintAccent",
            Vector2.zero, new Vector2(0.006f, 1f),
            new Color(0.3f, 1f, 0.4f, 0.8f));

        var hintText = MakeLabel(hintPanel.transform, "HintText",
            new Vector2(0.02f, 0f), Vector2.one,
            "", 10, new Color(0.5f, 1f, 0.5f));
        hintText.GetComponent<TextMeshProUGUI>().textWrappingMode = TMPro.TextWrappingModes.Normal;

        // Hint shortcut label (always visible at very bottom of left col)
        MakeLabel(panel.transform, "HintShortcutText",
            new Vector2(0.015f, 0.09f), new Vector2(0.395f, 0.13f),
            "[H] hint", 9, new Color(0.3f, 0.45f, 0.35f));

        // ── Right column: Scrollable output + screenshots ──────────────────────
        var scrollGO = new GameObject("OutputScrollView");
        scrollGO.transform.SetParent(panel.transform, false);
        var scrollRT  = scrollGO.AddComponent<RectTransform>();
        scrollRT.anchorMin = new Vector2(0.41f, 0.13f);
        scrollRT.anchorMax = new Vector2(0.985f, 0.835f);
        scrollRT.offsetMin = scrollRT.offsetMax = Vector2.zero;
        scrollGO.AddComponent<Image>().color = Color.clear;
        var scrollRect = scrollGO.AddComponent<ScrollRect>();
        scrollRect.horizontal       = false;
        scrollRect.vertical         = true;
        scrollRect.scrollSensitivity = 40f;
        scrollRect.movementType     = ScrollRect.MovementType.Clamped;
        scrollRect.inertia          = true;
        scrollRect.decelerationRate = 0.135f;

        // Viewport
        var vpGO = new GameObject("Viewport");
        vpGO.transform.SetParent(scrollGO.transform, false);
        var vpRT = vpGO.AddComponent<RectTransform>();
        vpRT.anchorMin = Vector2.zero; vpRT.anchorMax = Vector2.one;
        vpRT.offsetMin = vpRT.offsetMax = Vector2.zero;
        vpGO.AddComponent<RectMask2D>();
        scrollRect.viewport = vpRT;

        // Content (grows with text)
        var contentGO = new GameObject("Content");
        contentGO.transform.SetParent(vpGO.transform, false);
        var contentRT = contentGO.AddComponent<RectTransform>();
        contentRT.anchorMin = new Vector2(0f, 1f);
        contentRT.anchorMax = new Vector2(1f, 1f);
        contentRT.pivot     = new Vector2(0.5f, 1f);
        contentRT.offsetMin = contentRT.offsetMax = Vector2.zero;
        var cvlg = contentGO.AddComponent<VerticalLayoutGroup>();
        cvlg.spacing                = 8f;
        cvlg.childAlignment         = TextAnchor.UpperLeft;
        cvlg.childControlWidth      = true;
        cvlg.childControlHeight     = true;
        cvlg.childForceExpandWidth  = true;
        cvlg.childForceExpandHeight = false;
        cvlg.padding = new RectOffset(6, 6, 6, 6);
        contentGO.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        scrollRect.content = contentRT;

        // OutputText (inside Content)
        var outputGO = new GameObject("OutputText");
        outputGO.transform.SetParent(contentGO.transform, false);
        var outputTMP = outputGO.AddComponent<TextMeshProUGUI>();
        outputTMP.text               = "Fly to an enemy in Map view\nand press [T] to scan.";
        outputTMP.fontSize           = 16f;
        outputTMP.color              = Color.green;
        outputTMP.textWrappingMode   = TMPro.TextWrappingModes.Normal;
        outputTMP.verticalAlignment  = TMPro.VerticalAlignmentOptions.Top;
        outputTMP.overflowMode       = TMPro.TextOverflowModes.Overflow;
        outputTMP.margin             = new Vector4(4, 4, 4, 4);
        var outLE = outputGO.AddComponent<LayoutElement>();
        outLE.flexibleWidth = 1;
        outLE.minHeight     = 60f;

        // ScreenshotArea (inside Content, hidden by default)
        var ssGO = new GameObject("ScreenshotArea");
        ssGO.transform.SetParent(contentGO.transform, false);
        var ssVLG = ssGO.AddComponent<VerticalLayoutGroup>();
        ssVLG.spacing                = 10f;
        ssVLG.childControlWidth      = true;
        ssVLG.childControlHeight     = true;
        ssVLG.childForceExpandWidth  = true;
        ssVLG.childForceExpandHeight = false;
        ssVLG.padding = new RectOffset(0, 0, 8, 8);
        ssGO.SetActive(false);

        // ── Right column: Progress bar ─────────────────────────────────────────
        var progressRoot = new GameObject("ProgressBarRoot");
        progressRoot.transform.SetParent(panel.transform, false);
        var prRT = progressRoot.AddComponent<RectTransform>();
        prRT.anchorMin = new Vector2(0.41f, 0.09f);
        prRT.anchorMax = new Vector2(0.985f, 0.133f);
        prRT.offsetMin = prRT.offsetMax = Vector2.zero;

        MakePanel(progressRoot.transform, "Track",
            Vector2.zero, Vector2.one, new Color(0.07f, 0.10f, 0.15f)).GetComponent<Image>().raycastTarget = false;

        var sliderGO = new GameObject("ProgressSlider");
        sliderGO.transform.SetParent(progressRoot.transform, false);
        var sliderRT = sliderGO.AddComponent<RectTransform>();
        sliderRT.anchorMin = Vector2.zero; sliderRT.anchorMax = Vector2.one;
        sliderRT.offsetMin = sliderRT.offsetMax = Vector2.zero;
        var stationSlider = sliderGO.AddComponent<Slider>();
        stationSlider.minValue = 0; stationSlider.maxValue = 1; stationSlider.value = 0;
        stationSlider.interactable = false;

        var fillArea = new GameObject("Fill Area"); fillArea.transform.SetParent(sliderGO.transform, false);
        var faRT = fillArea.AddComponent<RectTransform>();
        faRT.anchorMin = Vector2.zero; faRT.anchorMax = Vector2.one;
        faRT.offsetMin = faRT.offsetMax = Vector2.zero;
        var fill = new GameObject("Fill"); fill.transform.SetParent(fillArea.transform, false);
        var fillRT = fill.AddComponent<RectTransform>();
        fillRT.anchorMin = Vector2.zero; fillRT.anchorMax = Vector2.one;
        fillRT.offsetMin = fillRT.offsetMax = Vector2.zero;
        fill.AddComponent<Image>().color = new Color(0f, 0.85f, 1f, 0.85f);
        stationSlider.fillRect = fill.GetComponent<RectTransform>();
        var trackImg = progressRoot.transform.Find("Track")?.GetComponent<Image>();
        if (trackImg != null) stationSlider.targetGraphic = trackImg;

        // ── Footer (bottom 9%) ─────────────────────────────────────────────────
        MakePanel(panel.transform, "RuleFooter",
            new Vector2(0.015f, 0.088f), new Vector2(0.985f, 0.091f),
            new Color(0f, 0.85f, 1f, 0.15f));

        MakeLabel(panel.transform, "StatusText",
            new Vector2(0.025f, 0f), new Vector2(0.85f, 0.09f),
            "STANDBY", 11, new Color(0.4f, 0.65f, 0.4f), bold: true);

        MakeLabel(panel.transform, "KeyHintText",
            new Vector2(0.78f, 0f), new Vector2(0.985f, 0.09f),
            "[1][2][3]", 9, new Color(0.3f, 0.4f, 0.45f),
            alignment: TextAlignmentOptions.MidlineRight);

        // ── Choice button prefab ───────────────────────────────────────────────
        var choicePrefab = BuildChoiceButtonPrefab();
        AssetDatabase.CreateFolder("Assets/_Project", "Prefabs");
        string prefabPath = "Assets/_Project/Prefabs/ChoiceButton.prefab";
        PrefabUtility.SaveAsPrefabAsset(choicePrefab, prefabPath);
        Object.DestroyImmediate(choicePrefab);
        var choicePrefabAsset = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);

        // ── Wire StationUIManager ──────────────────────────────────────────────
        var managers = GameObject.Find("_Managers");
        if (managers != null)
        {
            var existingMgr = managers.GetComponent<StationUIManager>();
            if (existingMgr != null) Object.DestroyImmediate(existingMgr);
            var mgr = managers.AddComponent<StationUIManager>();
            var so  = new SerializedObject(mgr);
            so.FindProperty("stationPanel").objectReferenceValue         = panel;
            so.FindProperty("titleText").objectReferenceValue            = panel.transform.Find("TitleText")?.GetComponent<TextMeshProUGUI>();
            so.FindProperty("typeTagText").objectReferenceValue          = panel.transform.Find("TypeTagText")?.GetComponent<TextMeshProUGUI>();
            so.FindProperty("descriptionText").objectReferenceValue      = panel.transform.Find("DescriptionText")?.GetComponent<TextMeshProUGUI>();
            so.FindProperty("outputText").objectReferenceValue           = outputGO.GetComponent<TextMeshProUGUI>();
            so.FindProperty("outputScrollRect").objectReferenceValue     = scrollGO.GetComponent<ScrollRect>();
            so.FindProperty("screenshotContainer").objectReferenceValue  = ssGO.transform;
            so.FindProperty("choiceContainer").objectReferenceValue      = choiceContainer.transform;
            so.FindProperty("choiceButtonPrefab").objectReferenceValue   = choicePrefabAsset;
            so.FindProperty("statusText").objectReferenceValue           = panel.transform.Find("StatusText")?.GetComponent<TextMeshProUGUI>();
            so.FindProperty("closeHintText").objectReferenceValue        = panel.transform.Find("CloseHintText")?.GetComponent<TextMeshProUGUI>();
            so.FindProperty("progressBar").objectReferenceValue          = sliderGO.GetComponent<Slider>();
            so.FindProperty("progressBarRoot").objectReferenceValue      = progressRoot;
            so.FindProperty("hintPanel").objectReferenceValue            = hintPanel;
            so.FindProperty("hintText").objectReferenceValue             = hintPanel.transform.Find("HintText")?.GetComponent<TextMeshProUGUI>();
            so.ApplyModifiedProperties();
        }

        panel.SetActive(false);
        SaveScene();
        Debug.Log("[StationPanelBuilder] Two-column station panel built.");
    }

    // ── Scan HUD ──────────────────────────────────────────────────────────────
    [MenuItem("CyberSpace/Build Scan HUD")]
    public static void BuildScanHUD()
    {
        var canvas = GameObject.Find("UI_Canvas");
        if (canvas == null) { Debug.LogError("[StationPanelBuilder] UI_Canvas not found."); return; }

        Destroy(canvas.transform.Find("ScanHUD")?.gameObject);

        var root = new GameObject("ScanHUD");
        root.transform.SetParent(canvas.transform, false);
        root.AddComponent<RectTransform>().anchorMin =
            root.GetComponent<RectTransform>().anchorMax = Vector2.zero;

        // ── Scan bar (top-center) ─────────────────────────────────────────────
        var scanBar = MakePanel(root.transform, "ScanBar",
            new Vector2(0.25f, 0.88f), new Vector2(0.75f, 0.97f),
            new Color(0.03f, 0.06f, 0.12f, 0.95f));
        MakePanel(scanBar.transform, "AccentTop",
            new Vector2(0f, 0.92f), Vector2.one, new Color(0f, 0.85f, 1f, 0.8f));

        MakeLabel(scanBar.transform, "TargetNameText",
            new Vector2(0.03f, 0.5f), new Vector2(0.65f, 0.95f),
            "▶  TARGET", 13, Color.white, bold: true);
        MakeLabel(scanBar.transform, "ToolNameText",
            new Vector2(0.65f, 0.5f), new Vector2(0.97f, 0.95f),
            "NMAP", 11, new Color(0f, 0.85f, 1f), bold: true);

        // Progress slider
        var sliderGO = new GameObject("ProgressSlider");
        sliderGO.transform.SetParent(scanBar.transform, false);
        var sliderRT = sliderGO.AddComponent<RectTransform>();
        sliderRT.anchorMin = new Vector2(0.03f, 0.05f);
        sliderRT.anchorMax = new Vector2(0.80f, 0.45f);
        sliderRT.offsetMin = sliderRT.offsetMax = Vector2.zero;
        var slider = sliderGO.AddComponent<Slider>();
        slider.minValue = 0; slider.maxValue = 1; slider.value = 0;

        // Slider background
        var bg = new GameObject("Background"); bg.transform.SetParent(sliderGO.transform, false);
        var bgRT = bg.AddComponent<RectTransform>();
        bgRT.anchorMin = Vector2.zero; bgRT.anchorMax = Vector2.one;
        bgRT.offsetMin = bgRT.offsetMax = Vector2.zero;
        bg.AddComponent<Image>().color = new Color(0.1f, 0.15f, 0.2f);

        // Slider fill area
        var fillArea = new GameObject("Fill Area"); fillArea.transform.SetParent(sliderGO.transform, false);
        var faRT = fillArea.AddComponent<RectTransform>();
        faRT.anchorMin = Vector2.zero; faRT.anchorMax = Vector2.one;
        faRT.offsetMin = faRT.offsetMax = Vector2.zero;
        var fill = new GameObject("Fill"); fill.transform.SetParent(fillArea.transform, false);
        var fillRT = fill.AddComponent<RectTransform>();
        fillRT.anchorMin = Vector2.zero; fillRT.anchorMax = Vector2.one;
        fillRT.offsetMin = fillRT.offsetMax = Vector2.zero;
        fill.AddComponent<Image>().color = new Color(0f, 0.85f, 1f);
        slider.fillRect = fill.GetComponent<RectTransform>();
        slider.targetGraphic = bg.GetComponent<Image>();

        MakeLabel(scanBar.transform, "ProgressPctText",
            new Vector2(0.82f, 0.05f), new Vector2(0.97f, 0.45f),
            "0%", 11, Color.white);

        // ── Target info panel (shown when in range) ───────────────────────────
        var targetInfo = MakePanel(root.transform, "TargetInfoPanel",
            new Vector2(0.02f, 0.88f), new Vector2(0.28f, 0.97f),
            new Color(0.03f, 0.06f, 0.12f, 0.92f));
        MakePanel(targetInfo.transform, "AccentTop",
            new Vector2(0f, 0.9f), Vector2.one, new Color(1f, 0.5f, 0.1f, 0.8f));
        MakeLabel(targetInfo.transform, "TargetInfoText",
            new Vector2(0.04f, 0.45f), new Vector2(0.96f, 0.9f),
            "TARGET: —", 11, Color.white, bold: true);
        MakeLabel(targetInfo.transform, "TargetHintText",
            new Vector2(0.04f, 0.05f), new Vector2(0.96f, 0.45f),
            "Press [T] to scan", 10, new Color(0.6f, 0.8f, 0.6f));

        // ── Toast panel (bottom-center) ───────────────────────────────────────
        var toast = MakePanel(root.transform, "ToastPanel",
            new Vector2(0.2f, 0.02f), new Vector2(0.8f, 0.09f),
            new Color(0.04f, 0.08f, 0.14f, 0.95f));
        MakePanel(toast.transform, "AccentLeft",
            Vector2.zero, new Vector2(0.008f, 1f), new Color(0f, 0.85f, 1f, 0.9f));
        MakeLabel(toast.transform, "ToastText",
            new Vector2(0.02f, 0f), Vector2.one,
            "Toast message", 13, Color.white);

        // ── Netdiscover status badge (bottom left) ────────────────────────────
        var netdiscoverPanel = MakePanel(root.transform, "NetdiscoverPanel",
            new Vector2(0.01f, 0.02f), new Vector2(0.22f, 0.09f),
            new Color(0.03f, 0.06f, 0.10f, 0.92f));
        MakePanel(netdiscoverPanel.transform, "AccentLeft",
            Vector2.zero, new Vector2(0.008f, 1f), new Color(0.3f, 0.3f, 0.3f, 0.8f));
        var netdiscoverText = MakeLabel(netdiscoverPanel.transform, "NetdiscoverText",
            new Vector2(0.02f, 0f), Vector2.one,
            "○ NETDISCOVER: OFF", 10, new Color(0.5f, 0.5f, 0.5f));

        // ── Wire ScanHUD ──────────────────────────────────────────────────────
        var managers = GameObject.Find("_Managers");
        if (managers != null)
        {
            var existingHUD = managers.GetComponent<ScanHUD>();
            if (existingHUD != null) Object.DestroyImmediate(existingHUD);
            var hud = managers.AddComponent<ScanHUD>();
            var so  = new SerializedObject(hud);
            so.FindProperty("scanBarPanel").objectReferenceValue      = scanBar;
            so.FindProperty("targetNameText").objectReferenceValue    = scanBar.transform.Find("TargetNameText")?.GetComponent<TextMeshProUGUI>();
            so.FindProperty("toolNameText").objectReferenceValue      = scanBar.transform.Find("ToolNameText")?.GetComponent<TextMeshProUGUI>();
            so.FindProperty("progressSlider").objectReferenceValue    = slider;
            so.FindProperty("progressPctText").objectReferenceValue   = scanBar.transform.Find("ProgressPctText")?.GetComponent<TextMeshProUGUI>();
            so.FindProperty("toastPanel").objectReferenceValue        = toast;
            so.FindProperty("toastText").objectReferenceValue         = toast.transform.Find("ToastText")?.GetComponent<TextMeshProUGUI>();
            so.FindProperty("targetInfoPanel").objectReferenceValue   = targetInfo;
            so.FindProperty("targetInfoText").objectReferenceValue    = targetInfo.transform.Find("TargetInfoText")?.GetComponent<TextMeshProUGUI>();
            so.FindProperty("targetHintText").objectReferenceValue    = targetInfo.transform.Find("TargetHintText")?.GetComponent<TextMeshProUGUI>();
            so.FindProperty("netdiscoverPanel").objectReferenceValue  = netdiscoverPanel;
            so.FindProperty("netdiscoverText").objectReferenceValue   = netdiscoverText.GetComponent<TextMeshProUGUI>();
            so.ApplyModifiedProperties();
        }

        scanBar.SetActive(false);
        targetInfo.SetActive(false);
        toast.SetActive(false);

        SaveScene();
        Debug.Log("[StationPanelBuilder] Scan HUD built.");
    }

    // ── Choice button prefab builder ──────────────────────────────────────────
    private static GameObject BuildChoiceButtonPrefab()
    {
        var go = new GameObject("ChoiceButton");
        var rt = go.AddComponent<RectTransform>();
        rt.sizeDelta = new Vector2(0, 52);

        var img = go.AddComponent<Image>();
        img.color = new Color(0.05f, 0.10f, 0.16f, 1f);

        var btn = go.AddComponent<Button>();
        var colors = btn.colors;
        colors.normalColor      = new Color(0.05f, 0.10f, 0.16f);
        colors.highlightedColor = new Color(0.08f, 0.20f, 0.30f);
        colors.pressedColor     = new Color(0f, 0.45f, 0.65f);
        colors.selectedColor    = new Color(0.05f, 0.22f, 0.35f);
        btn.colors = colors;

        // Left accent bar
        var accent = new GameObject("Accent");
        accent.transform.SetParent(go.transform, false);
        var acRT = accent.AddComponent<RectTransform>();
        acRT.anchorMin = Vector2.zero; acRT.anchorMax = new Vector2(0f, 1f);
        acRT.sizeDelta = new Vector2(3f, 0);
        acRT.anchoredPosition = new Vector2(1.5f, 0);
        accent.AddComponent<Image>().color = new Color(0f, 0.85f, 1f, 0.6f);

        // Index badge [N]
        var idxGO = new GameObject("IndexBadge");
        idxGO.transform.SetParent(go.transform, false);
        var idxRT = idxGO.AddComponent<RectTransform>();
        idxRT.anchorMin = new Vector2(0f, 0f); idxRT.anchorMax = new Vector2(0.12f, 1f);
        idxRT.offsetMin = new Vector2(6, 0); idxRT.offsetMax = Vector2.zero;
        var idxTMP = idxGO.AddComponent<TextMeshProUGUI>();
        idxTMP.text      = "[1]";
        idxTMP.fontSize  = 11;
        idxTMP.color     = new Color(0f, 0.85f, 1f);
        idxTMP.alignment = TextAlignmentOptions.Center;
        idxTMP.fontStyle = FontStyles.Bold;

        // Command label
        var lblGO = new GameObject("Label");
        lblGO.transform.SetParent(go.transform, false);
        var lblRT = lblGO.AddComponent<RectTransform>();
        lblRT.anchorMin = new Vector2(0.12f, 0f);
        lblRT.anchorMax = Vector2.one;
        lblRT.offsetMin = new Vector2(4, 4); lblRT.offsetMax = new Vector2(-4, -4);
        var tmp = lblGO.AddComponent<TextMeshProUGUI>();
        tmp.text      = "command here";
        tmp.fontSize  = 12;
        tmp.color     = new Color(0.7f, 1f, 0.7f);
        tmp.alignment = TextAlignmentOptions.MidlineLeft;
        tmp.textWrappingMode = TMPro.TextWrappingModes.Normal;
        tmp.overflowMode = TextOverflowModes.Truncate;

        var le = go.AddComponent<LayoutElement>();
        le.minHeight       = 52;
        le.preferredHeight = 52;

        return go;
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static GameObject MakePanel(Transform parent, string name,
        Vector2 anchorMin, Vector2 anchorMax, Color color)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = anchorMin; rt.anchorMax = anchorMax;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var img = go.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return go;
    }

    private static GameObject MakeLabel(Transform parent, string name,
        Vector2 anchorMin, Vector2 anchorMax,
        string text, float size, Color color, bool bold = false,
        TextAlignmentOptions alignment = TextAlignmentOptions.MidlineLeft)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = anchorMin; rt.anchorMax = anchorMax;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text            = text;
        tmp.fontSize        = size;
        tmp.color           = color;
        tmp.fontStyle       = bold ? FontStyles.Bold : FontStyles.Normal;
        tmp.alignment       = alignment;
        tmp.margin          = new Vector4(6, 2, 6, 2);
        tmp.textWrappingMode = TMPro.TextWrappingModes.Normal;
        tmp.overflowMode    = TextOverflowModes.Truncate;
        return go;
    }

    private static void Destroy(GameObject go) { if (go != null) Object.DestroyImmediate(go); }

    private static void SaveScene()
    {
        EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        AssetDatabase.Refresh();
    }
}
#endif
