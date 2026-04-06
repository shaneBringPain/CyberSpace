using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// CyberSpace/Setup World — adds starfield and enemy direction arrow to the scene.
/// </summary>
public static class WorldSetupHelper
{
    [MenuItem("CyberSpace/Setup World (Starfield + Arrow)")]
    public static void SetupWorld()
    {
        SetupStarfield();
        SetupDirectionArrow();
        SetCameraBackgrounds();

        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
            UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene());
        Debug.Log("[WorldSetupHelper] Done.");
    }

    // ── Starfield ─────────────────────────────────────────────────────────────

    static void SetupStarfield()
    {
        // Remove old
        var old = GameObject.Find("StarfieldGenerator");
        if (old != null) Object.DestroyImmediate(old);

        // Place at world origin (z=0). Both map and ship cameras will see it
        // because stars have sortingOrder -10 (behind everything).
        var go = new GameObject("StarfieldGenerator");
        go.transform.position = Vector3.zero;
        var gen = go.AddComponent<StarfieldGenerator>();
        Debug.Log("[WorldSetupHelper] Starfield added at world origin.");
    }

    // ── Enemy direction arrow ─────────────────────────────────────────────────

    static void SetupDirectionArrow()
    {
        // Find or create the map-mode HUD canvas (use UI_Canvas if present)
        var canvasGO = GameObject.Find("UI_Canvas");
        if (canvasGO == null) { Debug.LogError("[WorldSetupHelper] UI_Canvas not found."); return; }

        // Remove old arrow
        var oldArrow = canvasGO.transform.Find("EnemyArrowPanel");
        if (oldArrow != null) Object.DestroyImmediate(oldArrow.gameObject);

        // Root panel (screen-space, no raycast)
        var arrowRoot = new GameObject("EnemyArrowPanel");
        arrowRoot.transform.SetParent(canvasGO.transform, false);
        var rt = arrowRoot.AddComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = Vector2.zero;

        // Arrow graphic — a small triangle pointing up (↑) in TMP
        var arrowGO = new GameObject("Arrow");
        arrowGO.transform.SetParent(arrowRoot.transform, false);
        var arrowRT = arrowGO.AddComponent<RectTransform>();
        arrowRT.sizeDelta = new Vector2(32, 48);
        arrowRT.anchoredPosition = Vector2.zero;
        var arrowTmp = arrowGO.AddComponent<TextMeshProUGUI>();
        arrowTmp.text      = "▲";
        arrowTmp.fontSize  = 28;
        arrowTmp.color     = new Color(1f, 0.85f, 0.2f, 0.85f);
        arrowTmp.alignment = TextAlignmentOptions.Center;

        // Distance label — tiny text just below the arrow tip
        var lblGO = new GameObject("DistLabel");
        lblGO.transform.SetParent(arrowRoot.transform, false);
        var lblRT = lblGO.AddComponent<RectTransform>();
        lblRT.sizeDelta        = new Vector2(60, 20);
        lblRT.anchoredPosition = new Vector2(0, -32);
        var lbl = lblGO.AddComponent<TextMeshProUGUI>();
        lbl.fontSize  = 11;
        lbl.color     = new Color(1f, 0.85f, 0.2f, 0.7f);
        lbl.alignment = TextAlignmentOptions.Center;

        // Wire EnemyDirectionArrow controller
        var ctrl = arrowRoot.AddComponent<EnemyDirectionArrow>();
        var so = new SerializedObject(ctrl);
        so.FindProperty("arrowImage").objectReferenceValue   = arrowRT;
        so.FindProperty("distanceText").objectReferenceValue = lbl;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(ctrl);

        Debug.Log("[WorldSetupHelper] Enemy direction arrow added.");
    }

    // ── Camera backgrounds ────────────────────────────────────────────────────

    static void SetCameraBackgrounds()
    {
        var deepSpace = new Color(0.02f, 0.03f, 0.08f);

        // Main camera (map mode)
        var mainCam = Camera.main;
        if (mainCam != null) mainCam.backgroundColor = deepSpace;

        // Ship camera
        var shipCamGO = GameObject.Find("ShipCamera");
        if (shipCamGO != null)
        {
            var cam = shipCamGO.GetComponent<Camera>();
            if (cam != null) cam.backgroundColor = deepSpace;
        }

        Debug.Log("[WorldSetupHelper] Camera backgrounds set.");
    }
}
