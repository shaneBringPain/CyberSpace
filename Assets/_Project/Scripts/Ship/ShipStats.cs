using UnityEngine;

/// <summary>
/// Runtime stats for the player's ship. Separate from ShipData (which is the SO definition).
/// </summary>
public class ShipStats : MonoBehaviour
{
    [Header("Movement")]
    public float thrustForce = 5f;
    public float maxSpeed = 8f;
    public float rotationSpeed = 200f;
    public float dragCoefficient = 2f;

    [Header("Scanning")]
    public float baseDiscoveryRange = 10f;

    // Runtime-modified by fleet bonuses
    [HideInInspector] public float effectiveDiscoveryRange;

    void Awake()
    {
        effectiveDiscoveryRange = baseDiscoveryRange;
    }
}
