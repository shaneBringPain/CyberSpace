using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Editor tool that reads a machine config JSON and auto-generates all ScriptableObjects:
/// DecisionNodeData, HackStageData, HackBlueprint, ShipData, and ToolData.
///
/// Menu: CyberSpace > Import Machine Config (JSON)
/// </summary>
public static class MachineConfigImporter
{
    private const string ToolsRoot   = "Assets/_Project/ScriptableObjects/Definitions/Tools";
    private const string ShipsRoot   = "Assets/_Project/ScriptableObjects/Definitions/Ships";
    private const string MachineRoot = "Assets/_Project/ScriptableObjects/Definitions/Machines";

    [MenuItem("CyberSpace/Import Machine Config (JSON)")]
    public static void ImportMachineConfig()
    {
        string path = EditorUtility.OpenFilePanel("Select Machine Config JSON", Application.dataPath, "json");
        if (string.IsNullOrEmpty(path)) return;

        string json = File.ReadAllText(path);
        var cfg = JsonUtility.FromJson<MachineConfig>(json);
        if (cfg == null || string.IsNullOrEmpty(cfg.machineId))
        {
            Debug.LogError("[MachineConfigImporter] Failed to parse JSON or missing machineId.");
            return;
        }

        Debug.Log($"[MachineConfigImporter] Importing machine: {cfg.machineId}");

        EnsureFolder(ToolsRoot);
        EnsureFolder(ShipsRoot);
        EnsureFolder(MachineRoot);
        string machineFolder = $"{MachineRoot}/{cfg.machineId}";
        EnsureFolder(machineFolder);

        // 1. Create/update ToolData assets
        var toolMap = CreateTools(cfg);

        // 2. Create/update stages (two-pass for node cross-references)
        var stageAssets = new List<HackStageData>();
        foreach (var stageCfg in cfg.stages)
        {
            string stageFolder = $"{machineFolder}/{stageCfg.phase}";
            EnsureFolder(stageFolder);
            var stage = CreateStage(cfg, stageCfg, stageFolder, toolMap);
            stageAssets.Add(stage);
        }

        // 3. Create HackBlueprint
        string blueprintPath = $"{machineFolder}/{cfg.machineId}_Blueprint.asset";
        var blueprint = LoadOrCreate<HackBlueprint>(blueprintPath);
        blueprint.stages              = stageAssets.ToArray();
        blueprint.moneyReward         = cfg.blueprint?.moneyReward         ?? 100f;
        blueprint.discoveryRangeBonus = cfg.blueprint?.discoveryRangeBonus ?? 5f;
        blueprint.flavorText          = cfg.blueprint?.flavorText          ?? cfg.ship?.description ?? "";
        EditorUtility.SetDirty(blueprint);

        // 4. Create ShipData
        string shipPath = $"{ShipsRoot}/{cfg.machineId}_Ship.asset";
        var ship = LoadOrCreate<ShipData>(shipPath);
        ship.shipName      = cfg.ship?.name        ?? cfg.machineId;
        ship.description   = cfg.ship?.description ?? "";
        ship.hackBlueprint = blueprint;
        if (Enum.TryParse(cfg.ship?.tier ?? "Tier1_Easy", out ShipTier tier))
            ship.tier = tier;
        EditorUtility.SetDirty(ship);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        string shipDisplayName = cfg.ship?.name ?? cfg.machineId;
        Debug.Log($"[MachineConfigImporter] Done. Created {stageAssets.Count} stages for '{cfg.machineId}'.");
        EditorUtility.DisplayDialog("Import Complete",
            $"Machine '{shipDisplayName}' imported successfully.\n\n" +
            $"Blueprint: {blueprintPath}\n" +
            $"Ship: {shipPath}", "OK");
    }

    // ── Tool creation ─────────────────────────────────────────────────────────

    private static Dictionary<string, ToolData> CreateTools(MachineConfig cfg)
    {
        var map = new Dictionary<string, ToolData>(StringComparer.OrdinalIgnoreCase);
        if (cfg.tools == null) return map;

        foreach (var entry in cfg.tools)
        {
            if (string.IsNullOrEmpty(entry.key)) continue;
            string assetPath = $"{ToolsRoot}/{entry.key}.asset";
            var td = LoadOrCreate<ToolData>(assetPath);
            td.toolName          = entry.key;
            td.baseExecutionTime = entry.baseTime;
            td.baseCost          = entry.baseCost;
            td.unlockedByDefault = entry.defaultUnlocked;
            if (Enum.TryParse(entry.category, out ToolCategory cat))
                td.category = cat;
            EditorUtility.SetDirty(td);
            map[entry.key] = td;
        }
        return map;
    }

    // ── Stage + node creation ─────────────────────────────────────────────────

    private static HackStageData CreateStage(MachineConfig cfg, MachineStageCfg stageCfg,
        string stageFolder, Dictionary<string, ToolData> toolMap)
    {
        string ip = cfg.ip ?? "";

        // Pass 1: create all nodes (no nextNode links yet)
        var nodeMap = new Dictionary<string, DecisionNodeData>(StringComparer.OrdinalIgnoreCase);
        if (stageCfg.nodes != null)
        {
            foreach (var nodeCfg in stageCfg.nodes)
            {
                string nodePath = $"{stageFolder}/{nodeCfg.id}.asset";
                var node = LoadOrCreate<DecisionNodeData>(nodePath);
                node.prompt             = SubstituteIP(nodeCfg.prompt           ?? "", ip);
                node.simulatedOutput    = SubstituteIP(nodeCfg.simulatedOutput  ?? "", ip);
                node.executionTime      = nodeCfg.executionTime;
                node.successProbability = nodeCfg.successProbability;
                node.isTerminalNode     = nodeCfg.isTerminal;
                node.isSuccess          = nodeCfg.isSuccess;
                node.isDeadEnd          = nodeCfg.isDeadEnd;
                node.tutorialHintText   = nodeCfg.tutorialHint ?? "";
                node.correctChoiceIndex = nodeCfg.correctChoiceIndex;

                // Wire required tool — field is "tool" in MachineNodeCfg
                if (!string.IsNullOrEmpty(nodeCfg.tool) &&
                    toolMap.TryGetValue(nodeCfg.tool, out var tool))
                    node.requiredTool = tool;
                else
                    node.requiredTool = null;

                // Load screenshot textures — field is string[] in MachineNodeCfg
                if (nodeCfg.screenshots != null && nodeCfg.screenshots.Length > 0)
                {
                    var texList = new List<Texture2D>();
                    foreach (var screenshotPath in nodeCfg.screenshots)
                    {
                        string fullPath = "Assets/" + screenshotPath.TrimStart('/');
                        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(fullPath);
                        if (tex != null) texList.Add(tex);
                        else Debug.LogWarning($"[MachineConfigImporter] Screenshot not found: {fullPath}");
                    }
                    node.screenshots = texList.ToArray();
                }
                else
                {
                    node.screenshots = null;
                }

                // Build choices array (nextNode links wired in Pass 2)
                if (nodeCfg.choices != null)
                {
                    var choices = new ChoiceData[nodeCfg.choices.Count];
                    for (int i = 0; i < nodeCfg.choices.Count; i++)
                    {
                        var c = nodeCfg.choices[i];
                        choices[i] = new ChoiceData
                        {
                            displayText   = SubstituteIP(c.displayText ?? "", ip),
                            commandText   = SubstituteIP(c.commandText ?? "", ip),
                            isCorrectPath = c.isCorrectPath,
                            hintText      = c.hint ?? "",   // field is "hint" in MachineChoiceCfg
                            nextNode      = null            // wired in Pass 2
                        };
                    }
                    node.choices = choices;
                }
                else
                {
                    node.choices = null;
                }

                EditorUtility.SetDirty(node);
                nodeMap[nodeCfg.id] = node;
            }
        }

        // Pass 2: wire nextNode references — field is "nextNode" in MachineChoiceCfg
        if (stageCfg.nodes != null)
        {
            foreach (var nodeCfg in stageCfg.nodes)
            {
                if (nodeCfg.choices == null) continue;
                if (!nodeMap.TryGetValue(nodeCfg.id, out var node)) continue;
                if (node.choices == null) continue;

                for (int i = 0; i < nodeCfg.choices.Count && i < node.choices.Length; i++)
                {
                    string nextId = nodeCfg.choices[i].nextNode;  // field is "nextNode" in MachineChoiceCfg
                    if (!string.IsNullOrEmpty(nextId) && nodeMap.TryGetValue(nextId, out var nextNode))
                        node.choices[i].nextNode = nextNode;
                }
                EditorUtility.SetDirty(node);
            }
        }

        // Create HackStageData — field is "rootNode" in MachineStageCfg
        string stagePath = $"{stageFolder}/{cfg.machineId}_{stageCfg.phase}_Stage.asset";
        var stage = LoadOrCreate<HackStageData>(stagePath);
        stage.introText      = SubstituteIP(stageCfg.introText      ?? "", ip);
        stage.completionText = SubstituteIP(stageCfg.completionText ?? "", ip);
        stage.failureText    = stageCfg.failureText ?? "Stage failed. Retrying...";
        stage.canRetry       = stageCfg.canRetry;

        if (Enum.TryParse(stageCfg.phase, out HackPhase phase))
            stage.phase = phase;

        if (!string.IsNullOrEmpty(stageCfg.rootNode) &&
            nodeMap.TryGetValue(stageCfg.rootNode, out var rootNode))
            stage.rootNode = rootNode;

        EditorUtility.SetDirty(stage);
        return stage;
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static string SubstituteIP(string text, string ip)
    {
        if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(ip)) return text;
        return text.Replace("{IP}", ip).Replace("{ip}", ip);
    }

    /// <summary>Loads existing asset at path, or creates a new one of type T.</summary>
    private static T LoadOrCreate<T>(string assetPath) where T : ScriptableObject
    {
        var existing = AssetDatabase.LoadAssetAtPath<T>(assetPath);
        if (existing != null) return existing;
        var asset = ScriptableObject.CreateInstance<T>();
        AssetDatabase.CreateAsset(asset, assetPath);
        return asset;
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        string folder = Path.GetFileName(path);
        if (!AssetDatabase.IsValidFolder(parent))
            EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, folder);
    }
}
