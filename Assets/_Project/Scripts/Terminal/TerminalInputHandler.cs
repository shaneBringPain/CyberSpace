using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Handles choice button generation in the terminal.
/// Choices are presented as clickable buttons (no free-text input for MVP).
/// </summary>
public class TerminalInputHandler : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform choiceContainer;
    [SerializeField] private Button choiceButtonPrefab;

    [Header("Colors")]
    [SerializeField] private Color defaultChoiceColor = new Color(0f, 0.8f, 0f);
    [SerializeField] private Color correctChoiceColor = new Color(0f, 1f, 0.4f);
    [SerializeField] private Color hintHighlightColor = new Color(1f, 0.9f, 0f);

    private readonly System.Collections.Generic.List<Button> activeButtons =
        new System.Collections.Generic.List<Button>();

    public bool GuidedMode { get; set; } = false;
    public int HighlightChoiceIndex { get; set; } = -1;

    public void ShowChoices(ChoiceData[] choices, Action<int> onSelected)
    {
        ClearChoices();

        for (int i = 0; i < choices.Length; i++)
        {
            int index = i;  // capture
            var choice = choices[i];

            var btn = Instantiate(choiceButtonPrefab, choiceContainer);
            var label = btn.GetComponentInChildren<TextMeshProUGUI>();
            if (label != null)
            {
                string text = $"> {choice.displayText}";
                // In guided mode, hint-highlight the correct answer
                if (GuidedMode && i == HighlightChoiceIndex)
                    text += $"  <color=#{ColorUtility.ToHtmlStringRGB(hintHighlightColor)}>[Hint: {choice.hintText}]</color>";
                label.text = text;
                label.color = (GuidedMode && i == HighlightChoiceIndex) ? hintHighlightColor : defaultChoiceColor;
            }

            btn.onClick.AddListener(() =>
            {
                ClearChoices();
                onSelected?.Invoke(index);
            });

            activeButtons.Add(btn);
        }
    }

    public void ClearChoices()
    {
        foreach (var btn in activeButtons)
            if (btn != null) Destroy(btn.gameObject);
        activeButtons.Clear();
    }
}
