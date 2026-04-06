#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>
/// Editor utility to generate the full Hydra tutorial asset set.
/// Menu: CyberSpace > Build Tutorial Assets
///
/// Run this once after opening the project to create all DecisionNode,
/// HackStage, HackBlueprint, ShipData, and TutorialStep assets.
/// </summary>
public static class TutorialAssetBuilder
{
    private const string DefPath = "Assets/_Project/ScriptableObjects/Definitions";
    private const string ToolPath = "Assets/_Project/ScriptableObjects/Definitions/Tools";
    private const string ShipPath = "Assets/_Project/ScriptableObjects/Definitions/Ships";
    private const string BlueprintPath = "Assets/_Project/ScriptableObjects/Definitions/HackBlueprints";
    private const string TutorialPath = "Assets/_Project/ScriptableObjects/Definitions/TutorialSteps";

    [MenuItem("CyberSpace/Build Tutorial Assets")]
    public static void BuildAll()
    {
        EnsureFolders();
        var tools = BuildTools();
        var blueprint = BuildHydraBlueprint(tools);
        BuildTutorialShip(blueprint);
        BuildTutorialSteps();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[TutorialAssetBuilder] All tutorial assets created. Check Assets/_Project/ScriptableObjects/Definitions/");
    }

    // ── Tools ─────────────────────────────────────────────────────────────────
    private static (ToolData nmap, ToolData dirb, ToolData hydra, ToolData ssh) BuildTools()
    {
        var nmap = CreateOrLoad<ToolData>(ToolPath, "Tool_nmap");
        nmap.toolName = "nmap";
        nmap.description = "Network mapper. Discovers hosts and open ports.";
        nmap.category = ToolCategory.Recon;
        nmap.usageHint = "nmap -sV <target>";
        nmap.baseExecutionTime = 4f;
        nmap.unlockedByDefault = true;
        EditorUtility.SetDirty(nmap);

        var dirb = CreateOrLoad<ToolData>(ToolPath, "Tool_dirb");
        dirb.toolName = "dirb";
        dirb.description = "Web directory brute-forcer.";
        dirb.category = ToolCategory.Enumeration;
        dirb.usageHint = "dirb http://<target>/";
        dirb.baseExecutionTime = 5f;
        dirb.unlockedByDefault = true;
        EditorUtility.SetDirty(dirb);

        var hydra = CreateOrLoad<ToolData>(ToolPath, "Tool_hydra");
        hydra.toolName = "hydra";
        hydra.description = "Login brute-force tool. Supports SSH, HTTP, FTP.";
        hydra.category = ToolCategory.Exploitation;
        hydra.usageHint = "hydra -l admin -P rockyou.txt ssh://<target>";
        hydra.baseExecutionTime = 8f;
        hydra.unlockedByDefault = true;
        EditorUtility.SetDirty(hydra);

        var ssh = CreateOrLoad<ToolData>(ToolPath, "Tool_ssh_backdoor");
        ssh.toolName = "ssh-backdoor";
        ssh.description = "Install persistent SSH key for remote access.";
        ssh.category = ToolCategory.Persistence;
        ssh.usageHint = "echo '<pubkey>' >> ~/.ssh/authorized_keys";
        ssh.baseExecutionTime = 3f;
        ssh.unlockedByDefault = true;
        EditorUtility.SetDirty(ssh);

        return (nmap, dirb, hydra, ssh);
    }

    // ── Hydra Blueprint ───────────────────────────────────────────────────────
    private static HackBlueprint BuildHydraBlueprint(
        (ToolData nmap, ToolData dirb, ToolData hydra, ToolData ssh) tools)
    {
        // ── RECON STAGE ──────────────────────────────────────────────────────
        // Wrong choice: ping
        var reconWrong = CreateOrLoad<DecisionNodeData>(BlueprintPath, "Node_Recon_Ping");
        reconWrong.prompt = "ping only shows if the host is alive, not services. Try a full service scan.";
        reconWrong.simulatedOutput = "PING 10.10.10.5 (10.10.10.5): 56 bytes\n64 bytes from 10.10.10.5: icmp_seq=0 ttl=64 time=1.2ms";
        reconWrong.isTerminalNode = true;
        reconWrong.isDeadEnd = false;   // not a dead-end; re-routes back
        reconWrong.isSuccess = false;
        EditorUtility.SetDirty(reconWrong);

        // Correct choice: nmap root node
        var reconNmap = CreateOrLoad<DecisionNodeData>(BlueprintPath, "Node_Recon_Nmap");
        reconNmap.prompt = "You detect an unknown vessel broadcasting on 10.10.10.5. How do you begin?";
        reconNmap.simulatedOutput =
            "Starting Nmap 7.94 ( https://nmap.org )\n" +
            "Nmap scan report for 10.10.10.5\n" +
            "PORT   STATE SERVICE VERSION\n" +
            "22/tcp open  ssh     OpenSSH 7.4\n" +
            "80/tcp open  http    Apache httpd 2.4.6\n" +
            "\nNmap done: 1 IP address (1 host up)";
        reconNmap.requiredTool = tools.nmap;
        reconNmap.executionTime = 4f;
        reconNmap.successProbability = 1f;
        reconNmap.isTerminalNode = true;
        reconNmap.isSuccess = true;
        reconNmap.tutorialHintText = "Use nmap -sV to enumerate services.";
        reconNmap.correctChoiceIndex = 0;
        reconNmap.choices = new ChoiceData[]
        {
            new ChoiceData {
                displayText = "nmap -sV 10.10.10.5",
                commandText  = "nmap -sV 10.10.10.5",
                isCorrectPath = true,
                hintText = "Service version scan — reveals SSH and HTTP.",
                nextNode = null   // terminal, isSuccess=true
            },
            new ChoiceData {
                displayText = "ping 10.10.10.5",
                commandText  = "ping -c 4 10.10.10.5",
                isCorrectPath = false,
                hintText = "Ping only checks liveness — we need port info.",
                nextNode = reconWrong
            }
        };
        EditorUtility.SetDirty(reconNmap);

        var reconStage = CreateOrLoad<HackStageData>(BlueprintPath, "Stage_Recon");
        reconStage.phase = HackPhase.Recon;
        reconStage.introText = "Intercepting transmission from 10.10.10.5...\nBegin reconnaissance.";
        reconStage.rootNode = reconNmap;
        reconStage.completionText = "Recon complete. Ports 22 (SSH) and 80 (HTTP) confirmed.";
        reconStage.canRetry = true;
        EditorUtility.SetDirty(reconStage);

        // ── ENUMERATION STAGE ────────────────────────────────────────────────
        // Wrong: skip to exploit
        var enumSkip = CreateOrLoad<DecisionNodeData>(BlueprintPath, "Node_Enum_Skip");
        enumSkip.prompt = "Jumping straight to exploitation without enumeration often leads to dead ends.\nGather more information first.";
        enumSkip.isTerminalNode = true;
        enumSkip.isDeadEnd = false;
        enumSkip.isSuccess = false;
        EditorUtility.SetDirty(enumSkip);

        // Correct: browse HTTP
        var enumHTTP = CreateOrLoad<DecisionNodeData>(BlueprintPath, "Node_Enum_HTTP");
        enumHTTP.prompt = "Port 80 is open. What do you investigate first?";
        enumHTTP.simulatedOutput =
            "HTTP/1.1 200 OK\n" +
            "Server: Apache/2.4.6\n\n" +
            "<!DOCTYPE html>\n" +
            "<html>\n  <body>\n" +
            "    <h1>Admin Portal</h1>\n" +
            "    <form action='/login' method='POST'>\n" +
            "      Username: <input name='user'>\n" +
            "      Password: <input name='pass' type='password'>\n" +
            "      <button>Login</button>\n" +
            "    </form>\n  </body>\n</html>";
        enumHTTP.executionTime = 2f;
        enumHTTP.successProbability = 1f;
        enumHTTP.isTerminalNode = true;
        enumHTTP.isSuccess = true;
        enumHTTP.tutorialHintText = "Browse the web service to find the login form.";
        enumHTTP.correctChoiceIndex = 0;
        enumHTTP.choices = new ChoiceData[]
        {
            new ChoiceData {
                displayText = "Browse http://10.10.10.5",
                commandText  = "curl -s http://10.10.10.5",
                isCorrectPath = true,
                hintText = "Always enumerate the HTTP service first.",
                nextNode = null
            },
            new ChoiceData {
                displayText = "Skip enumeration — go straight to exploit",
                commandText  = "# skipping enum",
                isCorrectPath = false,
                hintText = "Enumeration reveals what to attack.",
                nextNode = enumSkip
            }
        };
        EditorUtility.SetDirty(enumHTTP);

        var enumStage = CreateOrLoad<HackStageData>(BlueprintPath, "Stage_Enum");
        enumStage.phase = HackPhase.Enumeration;
        enumStage.introText = "Recon revealed HTTP on port 80.\nEnumerate the service.";
        enumStage.rootNode = enumHTTP;
        enumStage.completionText = "Login form found at /login. Username and password fields present.";
        enumStage.canRetry = true;
        EditorUtility.SetDirty(enumStage);

        // ── EXPLOITATION STAGE ───────────────────────────────────────────────
        // Wrong: SQLi (not applicable)
        var exploitSQLi = CreateOrLoad<DecisionNodeData>(BlueprintPath, "Node_Exploit_SQLi");
        exploitSQLi.prompt = "SQL injection test returns no results — this form doesn't use a database query.\nTry a different approach.";
        exploitSQLi.simulatedOutput = "' OR '1'='1\nError: invalid input";
        exploitSQLi.isTerminalNode = true;
        exploitSQLi.isDeadEnd = false;
        exploitSQLi.isSuccess = false;
        EditorUtility.SetDirty(exploitSQLi);

        // Correct: Hydra brute force
        var exploitHydra = CreateOrLoad<DecisionNodeData>(BlueprintPath, "Node_Exploit_Hydra");
        exploitHydra.prompt = "A login form with no lockout. How do you attack it?";
        exploitHydra.simulatedOutput =
            "Hydra v9.1 starting...\n" +
            "[DATA] attacking http-post-form://10.10.10.5/login\n" +
            "[STATUS] 256 of 14344398 attempts\n" +
            "[80][http-post-form] host: 10.10.10.5   login: admin   password: password123\n" +
            "1 valid password found\n" +
            "[WARNING] Writing restore file because 1 final worker threads did not complete until end.\n" +
            "Hydra done.";
        exploitHydra.requiredTool = tools.hydra;
        exploitHydra.executionTime = 8f;
        exploitHydra.successProbability = 1f;
        exploitHydra.isTerminalNode = true;
        exploitHydra.isSuccess = true;
        exploitHydra.tutorialHintText = "Use Hydra to brute-force the login form.";
        exploitHydra.correctChoiceIndex = 0;
        exploitHydra.choices = new ChoiceData[]
        {
            new ChoiceData {
                displayText = "hydra -l admin -P /wordlists/common.txt http-post-form://10.10.10.5/login",
                commandText  = "hydra -l admin -P /wordlists/common.txt 10.10.10.5 http-post-form '/login:user=^USER^&pass=^PASS^:F=incorrect'",
                isCorrectPath = true,
                hintText = "Brute-force with common passwords. Admin is a common username.",
                nextNode = null
            },
            new ChoiceData {
                displayText = "Try SQL injection: ' OR '1'='1",
                commandText  = "# testing sqli",
                isCorrectPath = false,
                hintText = "SQL injection requires a database backend.",
                nextNode = exploitSQLi
            }
        };
        EditorUtility.SetDirty(exploitHydra);

        var exploitStage = CreateOrLoad<HackStageData>(BlueprintPath, "Stage_Exploit");
        exploitStage.phase = HackPhase.Exploitation;
        exploitStage.introText = "Login form at /login. No lockout policy detected.\nExploit the authentication.";
        exploitStage.rootNode = exploitHydra;
        exploitStage.completionText = "Credentials found: admin:password123. Authentication bypassed.";
        exploitStage.canRetry = true;
        EditorUtility.SetDirty(exploitStage);

        // ── PERSISTENCE STAGE ────────────────────────────────────────────────
        var persistNode = CreateOrLoad<DecisionNodeData>(BlueprintPath, "Node_Persist_SSH");
        persistNode.prompt = "You're in as admin. Install persistence to maintain access.";
        persistNode.simulatedOutput =
            "$ mkdir -p ~/.ssh\n" +
            "$ echo 'ssh-rsa AAAA...cyberspace' >> ~/.ssh/authorized_keys\n" +
            "$ chmod 600 ~/.ssh/authorized_keys\n" +
            "[+] SSH backdoor installed. Persistent access established.";
        persistNode.requiredTool = tools.ssh;
        persistNode.executionTime = 3f;
        persistNode.successProbability = 1f;
        persistNode.isTerminalNode = true;
        persistNode.isSuccess = true;
        persistNode.tutorialHintText = "Install an SSH backdoor for persistent access.";
        persistNode.correctChoiceIndex = 0;
        persistNode.choices = new ChoiceData[]
        {
            new ChoiceData {
                displayText = "Install SSH backdoor (authorized_keys)",
                commandText  = "echo 'ssh-rsa AAAA...cyberspace' >> ~/.ssh/authorized_keys",
                isCorrectPath = true,
                hintText = "SSH keys persist across reboots.",
                nextNode = null
            }
        };
        EditorUtility.SetDirty(persistNode);

        var persistStage = CreateOrLoad<HackStageData>(BlueprintPath, "Stage_Persist");
        persistStage.phase = HackPhase.Persistence;
        persistStage.introText = "Credentials: admin:password123.\nEstablish persistence.";
        persistStage.rootNode = persistNode;
        persistStage.completionText = "SSH backdoor installed. Ship now accessible at any time.";
        persistStage.canRetry = false;
        EditorUtility.SetDirty(persistStage);

        // ── BLUEPRINT ────────────────────────────────────────────────────────
        var blueprint = CreateOrLoad<HackBlueprint>(BlueprintPath, "Blueprint_BeginnerShip_Hydra");
        blueprint.stages = new HackStageData[] { reconStage, enumStage, exploitStage, persistStage };
        blueprint.moneyReward = 150f;
        blueprint.discoveryRangeBonus = 5f;
        blueprint.difficultyRating = 1;
        blueprint.flavorText = "A beginner vessel with default credentials. Perfect for first hack.";
        EditorUtility.SetDirty(blueprint);

        return blueprint;
    }

    // ── Tutorial Ship ─────────────────────────────────────────────────────────
    private static void BuildTutorialShip(HackBlueprint blueprint)
    {
        var ship = CreateOrLoad<ShipData>(ShipPath, "Ship_BeginnerHydra");
        ship.shipName = "Beginner Vessel [10.10.10.5]";
        ship.description = "An isolated training vessel broadcasting on an open channel. Default credentials detected.";
        ship.tier = ShipTier.Tier1_Easy;
        ship.shipColor = new Color(1f, 0.3f, 0.3f);
        ship.hackedColor = new Color(0.3f, 1f, 0.8f);
        ship.hackBlueprint = blueprint;
        ship.discoveryRange = 12f;
        ship.hackRange = 4f;
        ship.spawnWeight = 0f;  // tutorial ship is manually placed, not spawned
        ship.regionTags = new string[] { "tutorial" };
        ship.fleetDiscoveryBonus = 5f;
        EditorUtility.SetDirty(ship);
    }

    // ── Tutorial Steps ────────────────────────────────────────────────────────
    private static void BuildTutorialSteps()
    {
        // Step 0: Ship interior — guide player to Map Console to switch modes
        CreateStep("Step00_ShipInterior",
            "You're aboard your ship. Walk with [WASD] to the Map Console on the right and press [Tab] to enter Map view.",
            TutorialTriggerType.ViewModeChanged,
            viewMode: ViewModeManager.ViewMode.Map,
            arrow: Vector2.right,
            hint: "The Map Console (blue) is the rightmost station.");

        // Step 1: Map mode — fly toward target
        CreateStep("Step01_Move",
            "Map view active. Use [WASD] to fly toward the unknown signal ahead.",
            TutorialTriggerType.EnemyDiscovered, arrow: Vector2.up);

        // Step 2: Target discovered
        CreateStep("Step02_Approach",
            "Unknown vessel detected on sensors!\nFly closer to establish a connection.",
            TutorialTriggerType.EnemyDiscovered);

        // Step 3: Open terminal
        CreateStep("Step03_OpenTerminal",
            "You are in range.\nPress [T] to open the hacking terminal.",
            TutorialTriggerType.TerminalOpened);

        // Step 4-7: Hack stages
        CreateStep("Step04_Recon",
            "Terminal open.\nRun a port scan to discover services.",
            TutorialTriggerType.StageCompleted, phase: HackPhase.Recon,
            highlightChoice: 0, hint: "Select nmap -sV to scan for open ports.");

        CreateStep("Step05_Enum",
            "Ports 22 and 80 found.\nEnumerate the web service on port 80.",
            TutorialTriggerType.StageCompleted, phase: HackPhase.Enumeration,
            highlightChoice: 0, hint: "Browse to the HTTP service to see what's running.");

        CreateStep("Step06_Exploit",
            "Login form found at /login.\nUse Hydra to brute-force the credentials.\nThis will take ~8 seconds...",
            TutorialTriggerType.StageCompleted, phase: HackPhase.Exploitation,
            highlightChoice: 0, hint: "Hydra will test common passwords against the admin account.");

        CreateStep("Step07_Persist",
            "Credentials found: admin:password123\nInstall an SSH backdoor for persistent access.",
            TutorialTriggerType.StageCompleted, phase: HackPhase.Persistence,
            highlightChoice: 0, hint: "SSH keys survive reboots — best persistence option here.");

        CreateStep("Step08_Complete",
            "Ship hacked! It has joined your fleet.\nYour discovery range has expanded.\nExplore the sector to find more targets.",
            TutorialTriggerType.HackCompleted);
    }

    private static void CreateStep(
        string assetName,
        string instruction,
        TutorialTriggerType trigger,
        HackPhase phase = HackPhase.Recon,
        ViewModeManager.ViewMode viewMode = ViewModeManager.ViewMode.Map,
        StationType station = StationType.ReconBay,
        int highlightChoice = -1,
        string hint = "",
        Vector2 arrow = default)
    {
        var step = CreateOrLoad<TutorialStepData>(TutorialPath, assetName);
        step.instructionText      = instruction;
        step.completionTrigger    = trigger;
        step.targetPhase          = phase;
        step.targetViewMode       = viewMode;
        step.targetStation        = station;
        step.highlightChoiceIndex = highlightChoice;
        step.hintText             = hint;
        step.arrowDirection       = arrow;
        EditorUtility.SetDirty(step);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────
    private static void EnsureFolders()
    {
        var folders = new[]
        {
            "Assets/_Project/ScriptableObjects/Definitions",
            ToolPath, ShipPath, BlueprintPath, TutorialPath
        };
        foreach (var f in folders)
        {
            var parts = f.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }
    }

    private static T CreateOrLoad<T>(string folder, string assetName) where T : ScriptableObject
    {
        string path = $"{folder}/{assetName}.asset";
        var existing = AssetDatabase.LoadAssetAtPath<T>(path);
        if (existing != null) return existing;
        var asset = ScriptableObject.CreateInstance<T>();
        AssetDatabase.CreateAsset(asset, path);
        return asset;
    }
}
#endif
