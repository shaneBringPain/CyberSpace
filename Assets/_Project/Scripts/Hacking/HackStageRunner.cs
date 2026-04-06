using System.Collections;
using UnityEngine;

// HackStageRunner extended with: notes logging, inline screenshots, and bay completion messages.

/// <summary>
/// Walks the DecisionNodeData tree for a single HackStageData.
/// Feeds prompts + choices to the terminal and handles choice callbacks.
/// </summary>
public class HackStageRunner : MonoBehaviour
{
    private HackSession session;
    private TerminalUIController terminal;
    private DecisionNodeData currentNode;
    private bool waitingForChoice;

    // Cached target IP for notes logging — set when stage runner is initialized
    private string TargetIP => session?.TargetShip?.data != null
        ? (session.TargetShip.data.name ?? "unknown")
        : "unknown";

    public void Initialize(HackSession hackSession, TerminalUIController terminalUI)
    {
        session = hackSession;
        terminal = terminalUI;
    }

    public void RunStage(HackStageData stage)
    {
        StopAllCoroutines();
        terminal?.AppendLine($"\n── {stage.phase.ToString().ToUpper()} ──", Color.cyan);
        terminal?.AppendLine(stage.introText, Color.white);
        PresentNode(stage.rootNode);
    }

    private void PresentNode(DecisionNodeData node)
    {
        if (node == null) { session.OnStageCompleted(true); return; }
        currentNode = node;
        session.SetState(HackSessionState.AwaitingInput);
        EventBus.RaiseNodePresented(session, node);

        // Show prompt
        if (!string.IsNullOrEmpty(node.prompt))
            terminal?.AppendLine(node.prompt, Color.white);

        // If no choices and terminal node — auto-complete
        if (node.isTerminalNode)
        {
            if (node.requiredTool != null)
                StartCoroutine(RunTool(node, null));  // auto-execute tool
            else
                HandleTerminalNode(node);
            return;
        }

        // Present choices as buttons
        if (node.choices != null && node.choices.Length > 0)
            terminal?.ShowChoices(node.choices, OnChoiceSelected);
        else
            session.OnStageCompleted(node.isSuccess);
    }

    private void OnChoiceSelected(int choiceIndex)
    {
        if (currentNode == null) return;
        var choice = currentNode.choices[choiceIndex];
        bool correct = choice.isCorrectPath;

        // Echo command
        if (!string.IsNullOrEmpty(choice.commandText))
            terminal?.AppendLine($"$ {choice.commandText}", Color.green);

        EventBus.RaiseChoiceMade(session, currentNode, correct);

        if (currentNode.requiredTool != null || currentNode.executionTime > 0)
            StartCoroutine(RunTool(currentNode, choice));
        else
            AdvanceToNextNode(currentNode, choice);
    }

    private IEnumerator RunTool(DecisionNodeData node, ChoiceData choice)
    {
        session.SetState(HackSessionState.ToolRunning);
        var tool = node.requiredTool;

        if (tool != null)
        {
            EventBus.RaiseToolRunStarted(session, tool);
            terminal?.ShowProgress(tool.toolName, node.executionTime);
        }

        yield return new WaitForSeconds(node.executionTime);

        bool success = Random.value <= node.successProbability;

        if (tool != null)
            EventBus.RaiseToolRunCompleted(session, tool, success);

        if (!success)
        {
            terminal?.AppendLine($"[!] {tool?.toolName ?? "Command"} failed. Try again.", Color.red);
            session.SetState(HackSessionState.AwaitingInput);
            // Re-present same node
            if (node.choices != null && node.choices.Length > 0)
                terminal?.ShowChoices(node.choices, OnChoiceSelected);
            yield break;
        }

        // Show simulated output
        if (!string.IsNullOrEmpty(node.simulatedOutput))
            terminal?.AppendLines(node.simulatedOutput, Color.white);

        // Log correct choices to notes file
        if (choice != null && choice.isCorrectPath)
        {
            string ip = session?.TargetShip?.data?.shipName ?? "unknown";
            string phase = session?.CurrentStage?.phase.ToString() ?? "";
            string cmd = choice.commandText ?? "";
            string output = node.simulatedOutput ?? "";
            NotesManager.AppendEntry(ip, phase, cmd, output);
        }

        // Show inline screenshots if available on this node
        if (node.screenshots != null && node.screenshots.Length > 0)
        {
            terminal?.AppendLine("Generating screenshot...", new Color(1f, 0.9f, 0.2f));
            yield return new WaitForSeconds(1.2f);
            EventBus.RaiseScreenshotsReady(node.screenshots);
            yield return new WaitForSeconds(0.4f);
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
            terminal?.AppendLine("[!] Dead end. Restarting stage.", Color.red);
            session.OnStageCompleted(false);
        }
        else if (node.isSuccess)
        {
            // Show bay completion banner
            string phaseName = session?.CurrentStage?.phase.ToString().ToUpper() ?? "PHASE";
            string nextBay = NextBayName(session?.CurrentStage?.phase);
            terminal?.AppendLine($"", Color.white);
            terminal?.AppendLine($"  [+]  {phaseName} COMPLETE", new Color(0.2f, 1f, 0.5f));
            terminal?.AppendLine("------------------------------", new Color(0.1f, 0.6f, 0.3f));
            if (!string.IsNullOrEmpty(nextBay))
                terminal?.AppendLine($"  >>  Proceed to the {nextBay}", new Color(0.6f, 0.9f, 1f));
            session.OnStageCompleted(true);
        }
        else
        {
            session.OnStageCompleted(node.isSuccess);
        }
    }

    /// <summary>Returns the name of the next bay given the current phase, or empty string for Persistence.</summary>
    private static string NextBayName(HackPhase? phase)
    {
        return phase switch
        {
            HackPhase.Recon        => "Enumeration Bay",
            HackPhase.Enumeration  => "Exploitation Bay",
            HackPhase.Exploitation => "Persistence Bay",
            _                      => ""
        };
    }
}
