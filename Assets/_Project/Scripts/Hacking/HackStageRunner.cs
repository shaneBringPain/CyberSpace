using System.Collections;
using UnityEngine;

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
        else
        {
            session.OnStageCompleted(node.isSuccess);
        }
    }
}
