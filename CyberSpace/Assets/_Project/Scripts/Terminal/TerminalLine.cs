using TMPro;
using UnityEngine;

/// <summary>
/// A single pooled line in the terminal.
/// </summary>
public class TerminalLine : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI label;

    public void SetText(string text, Color color)
    {
        if (label == null) label = GetComponent<TextMeshProUGUI>();
        label.text = text;
        label.color = color;
    }

    public void Clear()
    {
        if (label != null) label.text = "";
    }
}
