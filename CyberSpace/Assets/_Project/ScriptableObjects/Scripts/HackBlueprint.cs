using UnityEngine;

/// <summary>
/// Ordered sequence of hack stages for a specific enemy ship.
/// Wire up: Recon -> Enumeration -> Exploitation -> Persistence
/// </summary>
[CreateAssetMenu(menuName = "CyberSpace/Hack/Blueprint", fileName = "NewHackBlueprint")]
public class HackBlueprint : ScriptableObject
{
    [Header("Stages (ordered)")]
    public HackStageData[] stages;

    [Header("Reward")]
    [Tooltip("Money awarded on full hack completion")]
    public float moneyReward = 100f;
    public float discoveryRangeBonus = 5f;

    [Header("Difficulty Display")]
    [Range(1, 5)] public int difficultyRating = 1;
    public string flavorText = "A standard beginner target.";
}
