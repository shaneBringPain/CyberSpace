#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Creates the Tutorial scene with all required GameObjects wired up.
/// Menu: CyberSpace > Setup Tutorial Scene
/// </summary>
public static class SceneSetupHelper
{
    [MenuItem("CyberSpace/Setup Tutorial Scene")]
    public static void SetupTutorialScene()
    {
        // Create new scene
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // ── Camera ────────────────────────────────────────────────────────────
        var camGO = new GameObject("Main Camera");
        var cam = camGO.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 15f;
        cam.backgroundColor = new Color(0.02f, 0.02f, 0.06f);
        cam.tag = "MainCamera";
        camGO.AddComponent<AudioListener>();

        // ── Managers ─────────────────────────────────────────────────────────
        var managersGO = new GameObject("_Managers");

        var toolRunnerGO = new GameObject("ToolRunner", typeof(ToolRunner));
        toolRunnerGO.transform.SetParent(managersGO.transform);

        var fleetManagerGO = new GameObject("FleetManager", typeof(FleetManager));
        fleetManagerGO.transform.SetParent(managersGO.transform);

        var hackSessionManagerGO = new GameObject("HackSessionManager", typeof(HackSessionManager));
        hackSessionManagerGO.transform.SetParent(managersGO.transform);

        var discoveryGO = new GameObject("DiscoverySystem", typeof(DiscoverySystem));
        discoveryGO.transform.SetParent(managersGO.transform);

        var chunkManagerGO = new GameObject("WorldChunkManager", typeof(WorldChunkManager));
        chunkManagerGO.transform.SetParent(managersGO.transform);

        var spawnManagerGO = new GameObject("SpawnManager", typeof(SpawnManager));
        spawnManagerGO.transform.SetParent(managersGO.transform);

        // ── Player Ship ───────────────────────────────────────────────────────
        var playerGO = new GameObject("PlayerShip");
        playerGO.tag = "Player";
        playerGO.transform.position = Vector3.zero;

        var playerSR = playerGO.AddComponent<SpriteRenderer>();
        playerSR.sprite = CreateTriangleSprite();
        playerSR.color = new Color(0.3f, 0.8f, 1f);
        playerSR.sortingOrder = 5;

        var playerRB = playerGO.AddComponent<Rigidbody2D>();
        playerRB.gravityScale = 0f;

        playerGO.AddComponent<ShipStats>();
        playerGO.AddComponent<PlayerShipController>();

        var playerInput = playerGO.AddComponent<UnityEngine.InputSystem.PlayerInput>();
        // Input actions asset must be assigned manually in inspector

        // ── Tutorial Enemy Ship ───────────────────────────────────────────────
        var enemyGO = new GameObject("TutorialShip_Hydra");
        enemyGO.transform.position = new Vector3(15f, 5f, 0f);

        var enemySR = enemyGO.AddComponent<SpriteRenderer>();
        enemySR.sprite = CreateDiamondSprite();
        enemySR.color = new Color(1f, 0.3f, 0.3f);
        enemySR.sortingOrder = 3;

        var shipInst = enemyGO.AddComponent<ShipInstance>();
        // ShipData assigned manually in Inspector after running Build Tutorial Assets

        // ── UI Canvas ─────────────────────────────────────────────────────────
        var canvasGO = new GameObject("UI_Canvas");
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasGO.AddComponent<UnityEngine.UI.CanvasScaler>();
        canvasGO.AddComponent<UnityEngine.UI.GraphicRaycaster>();

        // Terminal Panel (black background)
        var terminalPanelGO = new GameObject("TerminalPanel");
        terminalPanelGO.transform.SetParent(canvasGO.transform, false);
        var termRect = terminalPanelGO.AddComponent<RectTransform>();
        termRect.anchorMin = new Vector2(0f, 0f);
        termRect.anchorMax = new Vector2(0.5f, 0.6f);
        termRect.offsetMin = new Vector2(10, 10);
        termRect.offsetMax = new Vector2(-10, -10);
        var termBG = terminalPanelGO.AddComponent<UnityEngine.UI.Image>();
        termBG.color = new Color(0f, 0f, 0f, 0.92f);

        // Tutorial Highlight Panel
        var highlightPanelGO = new GameObject("TutorialHighlightPanel");
        highlightPanelGO.transform.SetParent(canvasGO.transform, false);
        var hlRect = highlightPanelGO.AddComponent<RectTransform>();
        hlRect.anchorMin = new Vector2(0.25f, 0.05f);
        hlRect.anchorMax = new Vector2(0.75f, 0.2f);
        var hlBG = highlightPanelGO.AddComponent<UnityEngine.UI.Image>();
        hlBG.color = new Color(0f, 0.1f, 0.2f, 0.9f);

        var hlText = new GameObject("InstructionText");
        hlText.transform.SetParent(highlightPanelGO.transform, false);
        var hlTMP = hlText.AddComponent<TMPro.TextMeshProUGUI>();
        hlTMP.text = "Tutorial instruction here";
        hlTMP.fontSize = 16;
        hlTMP.color = Color.white;
        hlTMP.alignment = TMPro.TextAlignmentOptions.Center;
        var hlTextRect = hlTMP.GetComponent<RectTransform>();
        hlTextRect.anchorMin = Vector2.zero;
        hlTextRect.anchorMax = Vector2.one;
        hlTextRect.offsetMin = new Vector2(10, 5);
        hlTextRect.offsetMax = new Vector2(-10, -5);

        // ── GameManager ───────────────────────────────────────────────────────
        var gmGO = new GameObject("GameManager", typeof(GameManager));

        // ── TutorialManager ───────────────────────────────────────────────────
        var tmGO = new GameObject("TutorialManager", typeof(TutorialManager));

        // Save scene
        string scenePath = "Assets/_Project/Scenes/Tutorial.unity";
        AssetDatabase.CreateFolder("Assets/_Project", "Scenes");
        EditorSceneManager.SaveScene(scene, scenePath);
        AssetDatabase.Refresh();

        Debug.Log($"[SceneSetupHelper] Tutorial scene created at {scenePath}");
        EditorUtility.DisplayDialog("CyberSpace",
            "Tutorial scene created!\n\nNext steps:\n" +
            "1. Run CyberSpace > Build Tutorial Assets\n" +
            "2. Assign ShipData to TutorialShip_Hydra\n" +
            "3. Create Input Actions asset & assign to PlayerShip\n" +
            "4. Assign TutorialSteps array to TutorialManager\n" +
            "5. Wire Terminal references in HackSessionManager\n" +
            "6. Add Cinemachine VirtualCamera following PlayerShip",
            "Got it!");
    }

    // Quick placeholder sprites for editor preview
    private static Sprite CreateTriangleSprite()
    {
        return CreateShapeSprite(new Vector2[] {
            new Vector2(0, 0.5f),
            new Vector2(0.3f, -0.3f),
            new Vector2(-0.3f, -0.3f)
        }, 32);
    }

    private static Sprite CreateDiamondSprite()
    {
        return CreateShapeSprite(new Vector2[] {
            new Vector2(0, 0.4f),
            new Vector2(0.4f, 0),
            new Vector2(0, -0.4f),
            new Vector2(-0.4f, 0)
        }, 32);
    }

    private static Sprite CreateShapeSprite(Vector2[] points, int texSize)
    {
        var tex = new Texture2D(texSize, texSize);
        var pixels = new Color[texSize * texSize];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.clear;
        tex.SetPixels(pixels);

        // Simple fill using center pixel
        int cx = texSize / 2, cy = texSize / 2;
        for (int x = 0; x < texSize; x++)
            for (int y = 0; y < texSize; y++)
            {
                Vector2 uv = new Vector2((x - cx) / (float)texSize, (y - cy) / (float)texSize);
                if (IsInsidePolygon(points, uv))
                    tex.SetPixel(x, y, Color.white);
            }

        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, texSize, texSize), new Vector2(0.5f, 0.5f), texSize);
    }

    private static bool IsInsidePolygon(Vector2[] polygon, Vector2 point)
    {
        bool inside = false;
        int j = polygon.Length - 1;
        for (int i = 0; i < polygon.Length; i++)
        {
            if ((polygon[i].y > point.y) != (polygon[j].y > point.y) &&
                point.x < (polygon[j].x - polygon[i].x) * (point.y - polygon[i].y) /
                           (polygon[j].y - polygon[i].y) + polygon[i].x)
                inside = !inside;
            j = i;
        }
        return inside;
    }
}
#endif
