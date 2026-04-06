#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Builds the MainMenu scene and wires up the ship interior in Tutorial.
/// Menu: CyberSpace > Build Menu Scene
///       CyberSpace > Build Ship Interior
/// </summary>
public static class MenuSceneBuilder
{
    // ── Main Menu ─────────────────────────────────────────────────────────────
    [MenuItem("CyberSpace/Build Menu Scene")]
    public static void BuildMainMenu()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Camera
        var camGO = new GameObject("Main Camera");
        var cam = camGO.AddComponent<Camera>();
        cam.orthographic = true;
        cam.backgroundColor = new Color(0.02f, 0.02f, 0.06f);
        cam.tag = "MainCamera";
        camGO.AddComponent<AudioListener>();

        // Canvas
        var canvasGO = new GameObject("MenuCanvas");
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        canvasGO.AddComponent<GraphicRaycaster>();

        // Background panel
        var bgGO = MakePanel(canvasGO.transform, "Background",
            Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
            new Color(0.02f, 0.02f, 0.06f));

        // ── Main Panel ──────────────────────────────────────────────────────
        var mainPanel = MakePanel(canvasGO.transform, "MainPanel",
            new Vector2(0.3f, 0.1f), new Vector2(0.7f, 0.9f),
            Vector2.zero, Vector2.zero, new Color(0f, 0.05f, 0.1f, 0.95f));

        // Title
        var title = MakeText(mainPanel.transform, "Title", "CYBERSPACE",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.85f), 72, Color.cyan, FontStyles.Bold);

        var subtitle = MakeText(mainPanel.transform, "Subtitle", "HACK THE STARS",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.75f), 20, new Color(0.5f, 0.8f, 1f));

        // Buttons
        MakeButton(mainPanel.transform, "PlayButton",    "[ CONNECT ]",   new Vector2(0.5f, 0.55f), Color.green,  "OnPlayClicked");
        MakeButton(mainPanel.transform, "OptionsButton", "[ OPTIONS ]",   new Vector2(0.5f, 0.44f), Color.white,  "OnOptionsClicked");
        MakeButton(mainPanel.transform, "QuitButton",    "[ DISCONNECT ]",new Vector2(0.5f, 0.33f), Color.red,    "OnQuitClicked");

        // Version label
        MakeText(mainPanel.transform, "Version", "v0.1.0 — ALPHA",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.12f), 14, new Color(0.4f, 0.4f, 0.4f));

        // ── Options Panel (hidden) ──────────────────────────────────────────
        var optPanel = MakePanel(canvasGO.transform, "OptionsPanel",
            new Vector2(0.3f, 0.1f), new Vector2(0.7f, 0.9f),
            Vector2.zero, Vector2.zero, new Color(0f, 0.05f, 0.1f, 0.95f));

        MakeText(optPanel.transform, "OptionsTitle", "OPTIONS",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.85f), 48, Color.cyan, FontStyles.Bold);

        MakeText(optPanel.transform, "PlaceholderNote",
            "Audio & display settings\ncoming in a future update.",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.55f), 18, Color.white);

        MakeButton(optPanel.transform, "BackButton", "[ BACK ]",
            new Vector2(0.5f, 0.33f), Color.white, "OnBackClicked");

        optPanel.SetActive(false);

        // ── Controller ─────────────────────────────────────────────────────
        var controllerGO = new GameObject("MenuController");
        var menuCtrl = controllerGO.AddComponent<MainMenuController>();
        SetPrivateField(menuCtrl, "mainPanel",   mainPanel);
        SetPrivateField(menuCtrl, "optionsPanel", optPanel);

        var optCtrl = controllerGO.AddComponent<OptionsController>();
        SetPrivateField(optCtrl, "mainMenu", menuCtrl);

        // Save
        AssetDatabase.CreateFolder("Assets/_Project/Scenes", ""); // safe no-op
        string path = "Assets/_Project/Scenes/MainMenu.unity";
        EditorSceneManager.SaveScene(scene, path);
        AssetDatabase.Refresh();

        // Add to build settings
        AddSceneToBuild(path, 0);
        AddSceneToBuild("Assets/_Project/Scenes/Tutorial.unity", 1);

        Debug.Log("[MenuSceneBuilder] Main menu scene created at Assets/_Project/Scenes/MainMenu.unity");
    }

    // ── Starter Ship Interior Data SO ─────────────────────────────────────────
    [MenuItem("CyberSpace/Create Starter Ship Interior Data")]
    public static ShipInteriorData CreateStarterShipInteriorData()
    {
        const string folder = "Assets/_Project/ScriptableObjects/Definitions/ShipInteriors";
        const string path   = folder + "/ShipInterior_PlayerStarter.asset";

        // Return existing asset if already created
        var existing = AssetDatabase.LoadAssetAtPath<ShipInteriorData>(path);
        if (existing != null) { Debug.Log("[MenuSceneBuilder] Starter interior data already exists."); return existing; }

        // Ensure folder
        if (!AssetDatabase.IsValidFolder(folder))
        {
            AssetDatabase.CreateFolder("Assets/_Project/ScriptableObjects/Definitions", "ShipInteriors");
            AssetDatabase.Refresh();
        }

        var data = ScriptableObject.CreateInstance<ShipInteriorData>();
        data.shipInteriorName     = "Starter Ship";
        data.flavourText          = "A compact hacker vessel. Upgrade to unlock more bays.";
        data.backgroundColor      = new Color(0.05f, 0.07f, 0.12f);
        data.floorColor           = new Color(0.10f, 0.15f, 0.20f);
        data.cameraOrthoSize      = 6f;
        data.playerStartPosition  = new Vector2(0f, -1.5f);
        data.playerColor          = new Color(0.3f, 0.8f, 1f);

        data.stations = new ShipInteriorData.StationDefinition[]
        {
            new ShipInteriorData.StationDefinition
            {
                type            = StationType.ReconBay,
                displayName     = "Recon Bay",
                description     = "Run reconnaissance tools against targets.",
                position        = new Vector2(-7f, 0f),
                lockedByDefault = false,
                unlockedColor   = new Color(0.2f, 0.8f, 0.5f),
                lockedColor     = new Color(0.3f, 0.3f, 0.3f),
            },
            new ShipInteriorData.StationDefinition
            {
                type            = StationType.EnumerationBay,
                displayName     = "Enum Bay",
                description     = "Enumerate discovered services for attack paths.",
                position        = new Vector2(-4f, 0f),
                lockedByDefault = false,
                unlockedColor   = new Color(0.2f, 0.8f, 0.5f),
                lockedColor     = new Color(0.3f, 0.3f, 0.3f),
            },
            new ShipInteriorData.StationDefinition
            {
                type            = StationType.ExploitationBay,
                displayName     = "Exploit Bay",
                description     = "Launch exploits: SQLi, Hydra, public CVEs.",
                position        = new Vector2(-1f, 0f),
                lockedByDefault = false,
                unlockedColor   = new Color(0.2f, 0.8f, 0.5f),
                lockedColor     = new Color(0.3f, 0.3f, 0.3f),
            },
            new ShipInteriorData.StationDefinition
            {
                type            = StationType.PersistenceBay,
                displayName     = "Persist Bay",
                description     = "Install backdoors. More techniques = wider fleet range.",
                position        = new Vector2(2f, 0f),
                lockedByDefault = false,
                unlockedColor   = new Color(0.2f, 0.8f, 0.5f),
                lockedColor     = new Color(0.3f, 0.3f, 0.3f),
            },
            new ShipInteriorData.StationDefinition
            {
                type            = StationType.ResearchBay,
                displayName     = "Research Bay",
                description     = "Research new tools and techniques. Requires upgrade.",
                position        = new Vector2(5f, 0f),
                lockedByDefault = true,
                unlockedColor   = new Color(0.2f, 0.8f, 0.5f),
                lockedColor     = new Color(0.3f, 0.3f, 0.3f),
            },
            new ShipInteriorData.StationDefinition
            {
                type            = StationType.MapConsole,
                displayName     = "Map Console",
                description     = "Switch to map view to fly and discover targets.",
                position        = new Vector2(8f, 0f),
                lockedByDefault = false,
                unlockedColor   = new Color(0.2f, 0.5f, 1.0f),
                lockedColor     = new Color(0.3f, 0.3f, 0.3f),
            },
        };

        AssetDatabase.CreateAsset(data, path);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"[MenuSceneBuilder] Created {path}");
        return data;
    }

    // ── Ship Interior (adds to existing Tutorial scene) ──────────────────────
    [MenuItem("CyberSpace/Build Ship Interior")]
    public static void BuildShipInterior()
    {
        // Ensure the starter data SO exists
        var interiorData = CreateStarterShipInteriorData();

        // Load Tutorial scene
        var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Tutorial.unity");

        // ── ShipModeRoot container ───────────────────────────────────────────
        var interiorRoot = new GameObject("ShipModeRoot");
        // Place at Y=-100 so interior never overlaps the space world
        interiorRoot.transform.position = new Vector3(0, -100, 0);

        // ── Interior camera ──────────────────────────────────────────────────
        var camGO = new GameObject("ShipCamera");
        camGO.transform.SetParent(interiorRoot.transform, false);
        camGO.transform.localPosition = new Vector3(0, 0, -10);
        var shipCam = camGO.AddComponent<Camera>();
        shipCam.orthographic     = true;
        shipCam.orthographicSize = interiorData.cameraOrthoSize;
        shipCam.backgroundColor  = new Color(0.03f, 0.03f, 0.08f);
        shipCam.depth            = 1;

        // ── Interior background ──────────────────────────────────────────────
        var bgGO = new GameObject("InteriorBackground");
        bgGO.transform.SetParent(interiorRoot.transform, false);
        bgGO.transform.localPosition = new Vector3(0, 0, 1);
        bgGO.transform.localScale    = new Vector3(20, 12, 1);
        var bgSR = bgGO.AddComponent<SpriteRenderer>();
        bgSR.color = interiorData.backgroundColor;

        // ── Floor line ───────────────────────────────────────────────────────
        var floorGO = new GameObject("Floor");
        floorGO.transform.SetParent(interiorRoot.transform, false);
        floorGO.transform.localPosition = new Vector3(0, -3, 0);
        var floorSR = floorGO.AddComponent<SpriteRenderer>();
        floorSR.color = interiorData.floorColor;

        // ── Player character ─────────────────────────────────────────────────
        var playerCharGO = new GameObject("PlayerCharacter");
        playerCharGO.tag = "PlayerInterior";
        playerCharGO.transform.SetParent(interiorRoot.transform, false);
        playerCharGO.transform.localPosition = interiorData.playerStartPosition;

        var charSR = playerCharGO.AddComponent<SpriteRenderer>();
        charSR.color        = interiorData.playerColor;
        charSR.sortingOrder = 10;

        var charRB = playerCharGO.AddComponent<Rigidbody2D>();
        charRB.gravityScale = 0f;

        var charPS = playerCharGO.AddComponent<PlaceholderSprites>();
        var soChar = new SerializedObject(charPS);
        soChar.FindProperty("shape").enumValueIndex = 2;  // Triangle
        soChar.FindProperty("resolution").intValue  = 32;
        soChar.ApplyModifiedProperties();

        playerCharGO.AddComponent<ShipInteriorController>();

        // ── ShipInteriorLoader (data-driven stations) ────────────────────────
        var loader   = interiorRoot.AddComponent<ShipInteriorLoader>();
        var loaderSO = new SerializedObject(loader);
        loaderSO.FindProperty("interiorData").objectReferenceValue = interiorData;
        loaderSO.FindProperty("shipCamera").objectReferenceValue   = shipCam;
        loaderSO.FindProperty("playerCharacter").objectReferenceValue = playerCharGO.transform;
        loaderSO.FindProperty("backgroundRenderer").objectReferenceValue = bgSR;
        loaderSO.ApplyModifiedProperties();

        // ── FadeOverlay canvas (top-most, for view-mode transition) ──────────
        var fadeCanvasGO = new GameObject("FadeOverlayCanvas");
        var fadeCanvas   = fadeCanvasGO.AddComponent<Canvas>();
        fadeCanvas.renderMode   = RenderMode.ScreenSpaceOverlay;
        fadeCanvas.sortingOrder = 999;
        fadeCanvasGO.AddComponent<UnityEngine.UI.CanvasScaler>();
        fadeCanvasGO.AddComponent<UnityEngine.UI.GraphicRaycaster>();

        var fadeImageGO = new GameObject("FadeOverlay");
        fadeImageGO.transform.SetParent(fadeCanvasGO.transform, false);
        var fadeRT = fadeImageGO.AddComponent<RectTransform>();
        fadeRT.anchorMin = Vector2.zero;
        fadeRT.anchorMax = Vector2.one;
        fadeRT.offsetMin = fadeRT.offsetMax = Vector2.zero;
        var fadeImg = fadeImageGO.AddComponent<UnityEngine.UI.Image>();
        fadeImg.color = new Color(0, 0, 0, 0);
        fadeImg.raycastTarget = false;

        // ── Wire ViewModeManager ─────────────────────────────────────────────
        var managersGO = GameObject.Find("_Managers");
        if (managersGO != null)
        {
            // Add VMM only if not already present
            var vmm = managersGO.GetComponent<ViewModeManager>() ?? managersGO.AddComponent<ViewModeManager>();
            var vmmSO = new SerializedObject(vmm);

            // Find Main Camera
            var mainCam = GameObject.FindWithTag("MainCamera")?.GetComponent<Camera>();
            vmmSO.FindProperty("mapCamera").objectReferenceValue   = mainCam;
            vmmSO.FindProperty("shipCamera").objectReferenceValue  = shipCam;
            vmmSO.FindProperty("mapModeRoot").objectReferenceValue = GameObject.Find("PlayerShip");
            vmmSO.FindProperty("shipModeRoot").objectReferenceValue = interiorRoot;
            vmmSO.FindProperty("fadeOverlay").objectReferenceValue  = fadeImg;
            vmmSO.ApplyModifiedProperties();
        }

        EditorSceneManager.SaveScene(scene, "Assets/_Project/Scenes/Tutorial.unity");
        AssetDatabase.Refresh();

        Debug.Log("[MenuSceneBuilder] Ship interior built in Tutorial scene (data-driven). FadeOverlay wired. Use ShipInterior_PlayerStarter.asset to change the layout.");
    }

    // ── Helpers ───────────────────────────────────────────────────────────────
    private static GameObject MakePanel(Transform parent, string name,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, Color color)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = anchorMin; rt.anchorMax = anchorMax;
        rt.offsetMin = offsetMin; rt.offsetMax = offsetMax;
        var img = go.AddComponent<Image>();
        img.color = color;
        return go;
    }

    private static GameObject MakeText(Transform parent, string name, string text,
        Vector2 anchor, Vector2 anchoredPos, float fontSize, Color color,
        FontStyles style = FontStyles.Normal)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = anchor;
        rt.anchoredPosition = new Vector2(anchoredPos.x * 0, anchoredPos.y * 600 - 300);
        rt.sizeDelta = new Vector2(600, 80);

        // Recompute from anchor-based position
        rt.anchoredPosition = new Vector2(0, (anchoredPos.y - 0.5f) * 800);
        rt.sizeDelta = new Vector2(700, 90);

        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.fontStyle = style;
        return go;
    }

    private static void MakeButton(Transform parent, string name, string label,
        Vector2 anchorPos, Color textColor, string callbackName)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(anchorPos.x, anchorPos.y);
        rt.sizeDelta = new Vector2(300, 50);
        rt.anchoredPosition = Vector2.zero;

        var img = go.AddComponent<Image>();
        img.color = new Color(0f, 0.1f, 0.15f, 0.9f);

        var btn = go.AddComponent<Button>();
        var cb = new Button.ButtonClickedEvent();
        btn.onClick = cb;

        var outline = go.AddComponent<Outline>();
        outline.effectColor = textColor;
        outline.effectDistance = new Vector2(1, -1);

        var labelGO = new GameObject("Label");
        labelGO.transform.SetParent(go.transform, false);
        var lrt = labelGO.AddComponent<RectTransform>();
        lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.one;
        lrt.offsetMin = lrt.offsetMax = Vector2.zero;
        var tmp = labelGO.AddComponent<TextMeshProUGUI>();
        tmp.text = label;
        tmp.fontSize = 22;
        tmp.color = textColor;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.fontStyle = FontStyles.Bold;
    }

    private static void SetPrivateField(object obj, string fieldName, object value)
    {
        var field = obj.GetType().GetField(fieldName,
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        field?.SetValue(obj, value);
    }

    private static void AddSceneToBuild(string scenePath, int index)
    {
        var scenes = EditorBuildSettings.scenes;
        foreach (var s in scenes)
            if (s.path == scenePath) return;

        var list = new System.Collections.Generic.List<EditorBuildSettingsScene>(scenes)
        {
            new EditorBuildSettingsScene(scenePath, true)
        };
        EditorBuildSettings.scenes = list.ToArray();
    }
}
#endif
