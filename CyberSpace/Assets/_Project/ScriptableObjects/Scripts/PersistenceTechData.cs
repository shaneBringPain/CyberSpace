using UnityEngine;

[CreateAssetMenu(menuName = "CyberSpace/PersistenceTech", fileName = "NewPersistenceTech")]
public class PersistenceTechData : ScriptableObject
{
    [Header("Identity")]
    public string techName = "SSH Backdoor";
    [TextArea(1, 3)]
    public string description = "Install a persistent SSH key for remote access.";

    [Header("Gameplay Effect")]
    [Tooltip("Added to the ship's discovery radius when this tech is applied")]
    public float discoveryRangeBonus = 5f;
    public float scanSpeedBonus = 0f;

    [Header("Research Cost")]
    public float researchMoneyCost = 200f;
    public float researchTime = 60f;      // seconds

    [Header("Apply Cost")]
    public float applyMoneyCost = 50f;
    public float applyTime = 10f;

    [Header("Display")]
    public Sprite icon;
}
