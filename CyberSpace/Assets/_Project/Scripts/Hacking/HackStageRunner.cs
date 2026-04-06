using System.Collections;
using UnityEngine;

/// <summary>
/// Walks the DecisionNodeData tree for a single HackStageData.
/// Outputs are revealed progressively (typewriter style) as the tool runs.
/// Bay panels subscribe to ToolProgress for live updates.
/// </summary>
public class HackStageRunner : MonoBehaviour
{
    private HackSession          session;
    private TerminalUIController terminal;
    private DecisionNodeData     currentNode;
    private bool                 waitingForChoice;

    // ── Public state for bay panels ───────────────────────────────────────────
    public DecisionNodeData PendingNode   { get; private set; }
    public bool             IsAwaiting    => waitingForChoice;
    public HackPhase        CurrentPhase  => session?.CurrentStage?.phase ?? HackPhase.Recon;
    public string           StageLog      { get; private set; } = "";
    public float            ToolProgress  { get; private set; } = 0f;
    public bool             IsToolRunning { get; private set; } = false;
    public string           TargetIP      => session?.TargetShip?.TargetIP ?? "10.10.10.10";

    // ── Init ──────────────────────────────────────────────────────────────────
    public void Initialize(HackSession hackSession, TerminalUIController terminalUI)
    {
        session  = hackSession;
        terminal = terminalUI;
    }

    // ── Stage entry ───────────────────────────────────────────────────────────
    public void RunStage(HackStageData stage)
    {
        StopAllCoroutines();
        StageLog         = "";
        PendingNode      = null;
        waitingForChoice = false;
        ToolProgress     = 0f;
        IsToolRunning    = false;

        Log($"── {stage.phase.ToString().ToUpper()} ──", Color.cyan);
        Log(stage.introText, Color.white);
        PresentNode(stage.rootNode);
    }

    // ── Player choice (called by StationUIManager) ────────────────────────────
    public void SelectChoice(int choiceIndex) => OnChoiceSelected(choiceIndex);

    // ── Internal tree walk ────────────────────────────────────────────────────
    private void PresentNode(DecisionNodeData node)
    {
        if (node == null) { session.OnStageCompleted(true); return; }

        currentNode      = node;
        waitingForChoice = false;
        PendingNode      = null;
        session.SetState(HackSessionState.AwaitingInput);
        EventBus.RaiseNodePresented(session, node);

        if (!string.IsNullOrEmpty(node.prompt))
            Log(node.prompt, Color.white);

        // Auto-run node (terminal node — no choice, just run)
        if (node.isTerminalNode)
        {
            if (node.requiredTool != null || node.executionTime > 0)
                StartCoroutine(RunTool(node, null));
            else
                HandleTerminalNode(node);
            return;
        }

        // Needs player input via bay panel
        if (node.choices != null && node.choices.Length > 0)
        {
            waitingForChoice = true;
            PendingNode      = node;
            EventBus.RaiseNodeAwaitingInput(session, node);
        }
        else
        {
            session.OnStageCompleted(node.isSuccess);
        }
    }

    private void OnChoiceSelected(int choiceIndex)
    {
        if (currentNode == null || choiceIndex < 0 || choiceIndex >= currentNode.choices.Length) return;

        waitingForChoice = false;
        PendingNode      = null;

        var  choice  = currentNode.choices[choiceIndex];
        bool correct = choice.isCorrectPath;

        if (!string.IsNullOrEmpty(choice.commandText))
            Log($"$ {choice.commandText}", Color.green);

        EventBus.RaiseChoiceMade(session, currentNode, correct);

        // Wrong-path choices with a nextNode go directly to that node (which handles its own tool).
        // Correct-path choices (nextNode == null) run this node's tool then complete the stage.
        if (choice.nextNode != null)
            PresentNode(choice.nextNode);
        else if (currentNode.requiredTool != null || currentNode.executionTime > 0)
            StartCoroutine(RunTool(currentNode, choice));
        else
            AdvanceToNextNode(currentNode, choice);
    }

    // ── Progressive tool execution ─────────────────────────────────────────────
    private IEnumerator RunTool(DecisionNodeData node, ChoiceData choice)
    {
        IsToolRunning = true;
        ToolProgress  = 0f;
        session.SetState(HackSessionState.ToolRunning);

        var tool = node.requiredTool;
        if (tool != null)
        {
            EventBus.RaiseToolRunStarted(session, tool);
            Log($"[>] Launching {tool.toolName}...", Color.yellow);
        }

        // Split simulated output into lines for progressive reveal
        var outputLines = string.IsNullOrEmpty(node.simulatedOutput)
            ? System.Array.Empty<string>()
            : node.simulatedOutput.Split('\n');

        float duration      = Mathf.Max(node.executionTime, 0.5f);
        float elapsed       = 0f;
        int   linesRevealed = 0;

        while (elapsed < duration)
        {
            elapsed      += Time.deltaTime;
            ToolProgress  = Mathf.Clamp01(elapsed / duration);

            // Reveal output lines proportionally to elapsed time
            int targetLines = Mathf.FloorToInt(ToolProgress * outputLines.Length);
            while (linesRevealed < targetLines && linesRevealed < outputLines.Length)
            {
                string line = outputLines[linesRevealed];
                if (!string.IsNullOrWhiteSpace(line))
                    Log(line, Color.white);
                linesRevealed++;
            }

            // Notify bay panel to refresh progress bar
            EventBus.RaiseToolProgressUpdated(session, ToolProgress);
            yield return null;
        }

        ToolProgress = 1f;

        // Emit any remaining lines
        while (linesRevealed < outputLines.Length)
        {
            if (!string.IsNullOrWhiteSpace(outputLines[linesRevealed]))
                Log(outputLines[linesRevealed], Color.white);
            linesRevealed++;
        }

        bool success = UnityEngine.Random.value <= node.successProbability;

        if (tool != null)
            EventBus.RaiseToolRunCompleted(session, tool, success);

        IsToolRunning = false;
        EventBus.RaiseToolProgressUpdated(session, 1f);

        if (!success)
        {
            Log("[!] Command failed. Try again.", Color.red);
            session.SetState(HackSessionState.AwaitingInput);
            if (node.choices != null && node.choices.Length > 0)
            {
                waitingForChoice = true;
                PendingNode      = node;
                EventBus.RaiseNodeAwaitingInput(session, node);
            }
            yield break;
        }

        // For correct-path tool runs: save notes and show screenshots
        if (choice != null && success)
        {
            // Save command + output to persistent notes
            NotesManager.AppendEntry(
                TargetIP,
                CurrentPhase.ToString(),
                SubstituteIP(choice.commandText ?? ""),
                SubstituteIP(node.simulatedOutput ?? ""));

            // Show screenshots if the node has any
            if (node.screenshots != null && node.screenshots.Length > 0)
            {
                Log("Generating screenshot...", new Color(1f, 0.9f, 0.2f));
                yield return new WaitForSeconds(1.2f);
                EventBus.RaiseScreenshotsReady(node.screenshots);
                yield return new WaitForSeconds(0.4f);
            }
        }

        if (choice != null)
            AdvanceToNextNode(node, choice);
        else
            HandleTerminalNode(node);
    }

    private void AdvanceToNextNode(DecisionNodeData node, ChoiceData choice)
    {
        if (choice?.nextNode != null)
            PresentNode(choice.nextNode);
        else
            HandleTerminalNode(node);
    }

    private void HandleTerminalNode(DecisionNodeData node)
    {
        if (node.isDeadEnd)
        {
            Log("[!] Dead end — try a different approach.", Color.red);
            session.OnStageCompleted(false);
        }
        else if (node.isSuccess)
        {
            string phase   = CurrentPhase.ToString().ToUpper();
            string nextBay = NextBayName(CurrentPhase);
            Log("", Color.white);
            Log($"  ✓  {phase} COMPLETE", new Color(0.2f, 1f, 0.5f));
            Log($"──────────────────────────────", new Color(0.1f, 0.6f, 0.3f));
            if (!string.IsNullOrEmpty(nextBay))
                Log($"  →  Proceed to the {nextBay}", new Color(0.6f, 0.9f, 1f));
            session.OnStageCompleted(true);
        }
        else
        {
            session.OnStageCompleted(node.isSuccess);
        }
    }

    private static string NextBayName(HackPhase phase) => phase switch
    {
        HackPhase.Recon        => "Enumeration Bay",
        HackPhase.Enumeration  => "Exploitation Bay",
        HackPhase.Exploitation => "Persistence Bay",
        _ => ""
    };

    // ── Log helper ────────────────────────────────────────────────────────────
    private void Log(string text, Color color)
    {
        // Substitute target IP placeholder
        string resolved = SubstituteIP(text);
        // Escape TMP rich-text angle brackets so HTML-like output renders literally
        string safe = resolved.Replace("<", "\\<").Replace(">", "\\>");
        StageLog += safe + "\n";
        terminal?.AppendLine(safe, color);
    }

    private string SubstituteIP(string text)
    {
        string ip = session?.TargetShip?.TargetIP ?? "10.10.10.10";
        return text.Replace("{TARGET_IP}", ip);
    }
}
