using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// CyberSpace → Import Machine Config (JSON)
///
/// Reads a machine JSON file and auto-generates all ScriptableObjects:
///   ToolData          → Definitions/Tools/
///   DecisionNodeData  ─┐
///   HackStageData     ─┤→ Definitions/Machines/{machineId}/
///   HackBlueprint     ─┘
///   ShipData          → Definitions/Ships/
///
/// Run via:  CyberSpace > Import Machine Config  in the Unity menu bar.
/// Or drag-drop a .json file onto the dialog.
/// </summary>
public static class MachineConfigImporter
{
    private const string MenuPath  = "CyberSpace/Import Machine Config (JSON)";
    private const string RootDefs  = "Assets/_Project/ScriptableObjects/Definitions";
    private const string ToolsDir  = RootDefs + "/Tools";
    private const string ShipsDir  = RootDefs + "/Ships";

    // ── Entry point ───────────────────────────────────────────────────────────

    [MenuItem(MenuPath)]
    public static void OpenImportDialog()
    {
        string path = EditorUtility.OpenFilePanel("Select Machine JSON", Application.dataPath, "json");
        if (string.IsNullOrEmpty(path)) return;
        ImportFile(path);
    }

    /// <summary>Call this from tests or other editor code.</summary>
    public static void ImportFile(string absolutePath)
    {
        string json = File.ReadAllText(absolutePath);
        MachineConfig cfg = JsonUtility.FromJson<MachineConfig>(json);

        if (cfg == null || string.IsNullOrEmpty(cfg.machineId))
        {
            Debug.LogError("[MachineConfigImporter] Failed to parse JSON or machineId is empty.");
            return;
        }

        string machineDir = $"{RootDefs}/Machines/{cfg.machineId}";
        EnsureDir(machineDir);
        EnsureDir(ToolsDir);
        EnsureDir(ShipsDir);

        // 1. Tools
        var toolMap = ImportTools(cfg);

        // 2. Decision nodes (per stage)
        var stageDataList = new List<HackStageData>();
        foreach (var stageCfg in cfg.stages)
            stageDataList.Add(ImportStage(stageCfg, toolMap, machineDir, cfg.machineId));

        // 3. Blueprint
        var blueprint = ImportBlueprint(cfg, stageDataList, machineDir);

        // 4. ShipData
        ImportShip(cfg, blueprint);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"[MachineConfigImporter] ✓ Imported '{cfg.machineId}' — {stageDataList.Count} stages.");
        EditorUtility.DisplayDialog("Import Complete",
            $"Machine '{cfg.machineId}' imported successfully!\n\n" +
            $"Assets created in:\n  {machineDir}\n  {ShipsDir}", "OK");
    }

    // ── Tools ─────────────────────────────────────────────────────────────────

    private static Dictionary<string, ToolData> ImportTools(MachineConfig cfg)
    {
        var map = new Dictionary<string, ToolData>(StringComparer.OrdinalIgnoreCase);
        if (cfg.tools == null) return map;

        foreach (var tcfg in cfg.tools)
        {
            string key  = tcfg.key;
            string path = $"{ToolsDir}/Tool_{SanitizeName(key)}.asset";

            var td = LoadOrCreate<ToolData>(path);
            td.toolName          = key;
            td.baseCost          = tcfg.baseCost;
            td.baseExecutionTime = tcfg.baseTime;
            td.unlockedByDefault = tcfg.defaultUnlocked;
            if (Enum.TryParse<ToolCategory>(tcfg.category, out var cat)) td.category = cat;
            EditorUtility.SetDirty(td);
            map[key] = td;
        }
        return map;
    }

    // ── Stage ─────────────────────────────────────────────────────────────────

    private static HackStageData ImportStage(MachineStageCfg stageCfg,
        Dictionary<string, ToolData> toolMap, string machineDir, string machineId)
    {
        string stageName = $"{machineId}_{stageCfg.phase}";
        string stageDir  = $"{machineDir}/{stageCfg.phase}";
        EnsureDir(stageDir);

        // Build all nodes first (two-pass: create assets, then wire nextNode refs)
        var nodeMap = new Dictionary<string, DecisionNodeData>(StringComparer.OrdinalIgnoreCase);
        if (stageCfg.nodes != null)
        {
            // Pass 1 — create/update node SOs
            foreach (var nodeCfg in stageCfg.nodes)
            {
                string nodePath = $"{stageDir}/Node_{SanitizeName(nodeCfg.id)}.asset";
                var node = LoadOrCreate<DecisionNodeData>(nodePath);

                node.prompt             = nodeCfg.prompt;
                node.simulatedOutput    = nodeCfg.simulatedOutput;
                node.executionTime      = nodeCfg.executionTime;
                node.successProbability = nodeCfg.successProbability;
                node.isTerminalNode     = nodeCfg.isTerminal;
                node.isSuccess          = nodeCfg.isSuccess;
                node.isDeadEnd          = nodeCfg.isDeadEnd;
                node.tutorialHintText   = nodeCfg.tutorialHint;
                node.correctChoiceIndex = nodeCfg.correctChoiceIndex;

                if (!string.IsNullOrEmpty(nodeCfg.tool) && toolMap.TryGetValue(nodeCfg.tool, out var td))
                    node.requiredTool = td;
                else
                    node.requiredTool = null;

                // Choices without nextNode links yet (pass 2 will set them)
                if (nodeCfg.choices != null)
                {
                    node.choices = new ChoiceData[nodeCfg.choices.Count];
                    for (int i = 0; i < nodeCfg.choices.Count; i++)
                    {
                        var cc = nodeCfg.choices[i];
                        node.choices[i] = new ChoiceData
                        {
                            displayText   = cc.displayText,
                            commandText   = cc.commandText,
                            isCorrectPath = cc.isCorrectPath,
                            hintText      = cc.hint,
                            nextNode      = null  // filled in pass 2
                        };
                    }
                }
                else
                {
                    node.choices = new ChoiceData[0];
                }

                // Screenshots
                if (nodeCfg.screenshots != null && nodeCfg.screenshots.Length > 0)
                {
                    var textures = new Texture2D[nodeCfg.screenshots.Length];
                    for (int i = 0; i < nodeCfg.screenshots.Length; i++)
                    {
                        string texPath = "Assets/" + nodeCfg.screenshots[i].TrimStart('/');
                        textures[i] = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
                        if (textures[i] == null)
                            Debug.LogWarning($"[MachineConfigImporter] Screenshot not found: {texPath}");
                    }
                    node.screenshots = textures;
                }
                else
                {
                    node.screenshots = System.Array.Empty<Texture2D>();
                }

                EditorUtility.SetDirty(node);
                nodeMap[nodeCfg.id] = node;
            }

            // Pass 2 — wire nextNode references
            foreach (var nodeCfg in stageCfg.nodes)
            {
                if (nodeCfg.choices == null) continue;
                var node = nodeMap[nodeCfg.id];
                for (int i = 0; i < nodeCfg.choices.Count; i++)
                {
                    string nextId = nodeCfg.choices[i].nextNode;
                    if (!string.IsNullOrEmpty(nextId) && nodeMap.TryGetValue(nextId, out var nextNode))
                        node.choices[i].nextNode = nextNode;
                }
                EditorUtility.SetDirty(node);
            }
        }

        // Stage SO
        string stagePath = $"{machineDir}/Stage_{stageCfg.phase}.asset";
        var stage = LoadOrCreate<HackStageData>(stagePath);
        stage.phase          = Enum.TryParse<HackPhase>(stageCfg.phase, out var ph) ? ph : HackPhase.Recon;
        stage.introText      = stageCfg.introText;
        stage.completionText = stageCfg.completionText;
        stage.failureText    = stageCfg.failureText;
        stage.canRetry       = stageCfg.canRetry;
        stage.rootNode       = !string.IsNullOrEmpty(stageCfg.rootNode) && nodeMap.TryGetValue(stageCfg.rootNode, out var root)
                               ? root : null;
        EditorUtility.SetDirty(stage);
        return stage;
    }

    // ── Blueprint ─────────────────────────────────────────────────────────────

    private static HackBlueprint ImportBlueprint(MachineConfig cfg,
        List<HackStageData> stages, string machineDir)
    {
        string path = $"{machineDir}/Blueprint_{cfg.machineId}.asset";
        var bp = LoadOrCreate<HackBlueprint>(path);

        bp.stages                = stages.ToArray();
        bp.moneyReward           = cfg.blueprint.moneyReward;
        bp.discoveryRangeBonus   = cfg.blueprint.discoveryRangeBonus;
        bp.difficultyRating      = cfg.blueprint.difficultyRating;
        bp.flavorText            = cfg.blueprint.flavorText;
        EditorUtility.SetDirty(bp);
        return bp;
    }

    // ── ShipData ──────────────────────────────────────────────────────────────

    private static void ImportShip(MachineConfig cfg, HackBlueprint blueprint)
    {
        var sc   = cfg.ship;
        string path = $"{ShipsDir}/Ship_{SanitizeName(cfg.machineId)}.asset";
        var ship = LoadOrCreate<ShipData>(path);

        ship.shipName           = sc.name;
        ship.description        = sc.description;
        ship.tier               = Enum.TryParse<ShipTier>(sc.tier, out var tier) ? tier : ShipTier.Tier1_Easy;
        ship.shipColor          = ParseHex(sc.color,       Color.red);
        ship.hackedColor        = ParseHex(sc.hackedColor, Color.cyan);
        ship.spawnWeight        = sc.spawnWeight;
        ship.regionTags         = sc.regionTags ?? new string[0];
        ship.discoveryRange     = sc.discoveryRange;
        ship.hackRange          = sc.hackRange;
        ship.fleetDiscoveryBonus = sc.fleetDiscoveryBonus;
        ship.hackBlueprint      = blueprint;
        EditorUtility.SetDirty(ship);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static T LoadOrCreate<T>(string assetPath) where T : ScriptableObject
    {
        var existing = AssetDatabase.LoadAssetAtPath<T>(assetPath);
        if (existing != null) return existing;
        var created = ScriptableObject.CreateInstance<T>();
        AssetDatabase.CreateAsset(created, assetPath);
        return created;
    }

    private static void EnsureDir(string assetPath)
    {
        if (AssetDatabase.IsValidFolder(assetPath)) return;

        // Create each segment
        string[] parts = assetPath.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = current + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next))
                AssetDatabase.CreateFolder(current, parts[i]);
            current = next;
        }
    }

    private static string SanitizeName(string s)
        => string.IsNullOrEmpty(s) ? "unnamed" : s.Replace(" ", "_").Replace("/", "_");

    private static Color ParseHex(string hex, Color fallback)
    {
        if (string.IsNullOrEmpty(hex)) return fallback;
        if (!hex.StartsWith("#")) hex = "#" + hex;
        return ColorUtility.TryParseHtmlString(hex, out var c) ? c : fallback;
    }
}
