using UnityEditor;
using UnityEngine;

/// <summary>
/// One-shot: wires the TerminalUIController on _Managers and removes it from TerminalPanel.
/// Run via CyberSpace/Wire Terminal Controller.
/// </summary>
public static class TerminalRewireHelper
{
    [MenuItem("CyberSpace/Wire Terminal Controller")]
    public static void WireTerminalController()
    {
        var managersGO = GameObject.Find("_Managers");
        if (managersGO == null) { Debug.LogError("[TerminalRewire] _Managers not found."); return; }

        var terminalPanelGO = GameObject.Find("TerminalPanel");
        if (terminalPanelGO == null) { Debug.LogError("[TerminalRewire] TerminalPanel not found."); return; }

        // Remove old TerminalUIController from TerminalPanel if present
        var oldCtrl = terminalPanelGO.GetComponent<TerminalUIController>();
        if (oldCtrl != null)
            Object.DestroyImmediate(oldCtrl);

        // Get or add TerminalUIController on _Managers
        var ctrl = managersGO.GetComponent<TerminalUIController>();
        if (ctrl == null)
            ctrl = managersGO.AddComponent<TerminalUIController>();

        // Find line prefab
        var linePrefab = AssetDatabase.LoadAssetAtPath<TerminalLine>(
            "Assets/_Project/Prefabs/TerminalLine.prefab");

        // Wire references via SerializedObject
        var so = new SerializedObject(ctrl);
        so.FindProperty("terminalPanel").objectReferenceValue  = terminalPanelGO;
        so.FindProperty("lineContainer").objectReferenceValue  = terminalPanelGO.transform;
        so.FindProperty("linePrefab").objectReferenceValue     = linePrefab;
        so.FindProperty("maxVisibleLines").intValue            = 200;
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorUtility.SetDirty(managersGO);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(managersGO.scene);
        Debug.Log("[TerminalRewire] Done. TerminalUIController wired to _Managers.");
    }
}
