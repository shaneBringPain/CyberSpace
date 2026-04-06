using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Standalone coroutine host for tool execution with timer + probability.
/// Used directly by HackStageRunner but also usable standalone.
/// </summary>
public class ToolRunner : MonoBehaviour
{
    public static ToolRunner Instance { get; private set; }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    /// <summary>
    /// Run a tool execution simulation.
    /// </summary>
    /// <param name="tool">Tool being run</param>
    /// <param name="durationSeconds">How long to simulate</param>
    /// <param name="successProbability">0..1 chance of success</param>
    /// <param name="onProgress">Called each frame with 0..1 progress</param>
    /// <param name="onComplete">Called when done; bool = success</param>
    public Coroutine RunTool(
        ToolData tool,
        float durationSeconds,
        float successProbability,
        Action<float> onProgress,
        Action<bool> onComplete)
    {
        return StartCoroutine(RunToolCoroutine(tool, durationSeconds, successProbability, onProgress, onComplete));
    }

    private IEnumerator RunToolCoroutine(
        ToolData tool,
        float duration,
        float probability,
        Action<float> onProgress,
        Action<bool> onComplete)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            onProgress?.Invoke(Mathf.Clamp01(elapsed / duration));
            yield return null;
        }

        bool success = UnityEngine.Random.value <= probability;

        // Apply cost
        if (tool != null && tool.baseCost > 0)
            GameManager.Instance?.TrySpendMoney(tool.baseCost);

        onComplete?.Invoke(success);
    }
}
