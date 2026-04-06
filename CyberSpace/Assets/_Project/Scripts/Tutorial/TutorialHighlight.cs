using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Shows a floating instruction panel and optional UI arrow.
/// Positioned over a named GameObject in the scene or at a fixed screen position.
/// </summary>
public class TutorialHighlight : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private GameObject highlightPanel;
    [SerializeField] private TextMeshProUGUI instructionLabel;
    [SerializeField] private TextMeshProUGUI hintLabel;
    [SerializeField] private Image arrowImage;
    [SerializeField] private RectTransform panelRect;

    [Header("Settings")]
    [SerializeField] private Vector2 defaultAnchorMin = new Vector2(0.2f, 0.02f);
    [SerializeField] private Vector2 defaultAnchorMax = new Vector2(0.8f, 0.18f);

    private Camera uiCamera;

    void Awake()
    {
        uiCamera = Camera.main;
        // Auto-find TMP label if not assigned — looks in children of this panel
        if (instructionLabel == null)
            instructionLabel = GetComponentInChildren<TextMeshProUGUI>();
        if (panelRect == null)
            panelRect = GetComponent<RectTransform>();
        Hide();
    }

    public void Show(TutorialStepData step)
    {
        highlightPanel?.SetActive(true);

        if (instructionLabel != null)
            instructionLabel.text = step.instructionText;

        if (hintLabel != null)
            hintLabel.text = step.hintText;

        // Try to position over a named target
        if (!string.IsNullOrEmpty(step.highlightTargetName))
        {
            var target = GameObject.Find(step.highlightTargetName);
            if (target != null)
                PositionOverTarget(target);
            else
                ResetPosition();
        }
        else
        {
            ResetPosition();
        }

        // Arrow
        if (arrowImage != null)
        {
            bool showArrow = step.arrowDirection != Vector2.zero;
            arrowImage.gameObject.SetActive(showArrow);
            if (showArrow)
            {
                float angle = Mathf.Atan2(step.arrowDirection.y, step.arrowDirection.x) * Mathf.Rad2Deg;
                arrowImage.rectTransform.localEulerAngles = new Vector3(0, 0, angle - 90f);
            }
        }
    }

    public void Hide()
    {
        highlightPanel?.SetActive(false);
        arrowImage?.gameObject.SetActive(false);
    }

    private void PositionOverTarget(GameObject target)
    {
        if (panelRect == null || uiCamera == null) return;
        Vector3 screenPos = uiCamera.WorldToScreenPoint(target.transform.position);
        panelRect.position = screenPos + Vector3.up * 60f;
    }

    private void ResetPosition()
    {
        if (panelRect == null) return;
        // Set a wide bottom-center anchor stretch so text has room to display
        panelRect.anchorMin  = defaultAnchorMin;
        panelRect.anchorMax  = defaultAnchorMax;
        panelRect.offsetMin  = Vector2.zero;
        panelRect.offsetMax  = Vector2.zero;
    }
}
