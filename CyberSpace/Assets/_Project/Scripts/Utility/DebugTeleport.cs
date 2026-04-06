using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Dev-only: press Space to teleport player next to the tutorial ship.
/// Attach to PlayerShip. Remove before shipping.
/// </summary>
public class DebugTeleport : MonoBehaviour
{
    [SerializeField] private Vector2 targetPosition = new Vector2(12f, 5f);
    [SerializeField] private bool autoTeleportOnStart = true;

    private Rigidbody2D rb;

    void Awake() => rb = GetComponent<Rigidbody2D>();

    void Start()
    {
        if (autoTeleportOnStart) Teleport();
    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
            Teleport();
    }

    [ContextMenu("Teleport Now")]
    public void Teleport()
    {
        rb.linearVelocity = Vector2.zero;
        rb.position = targetPosition;
        Debug.Log($"[DebugTeleport] Teleported to {targetPosition}");
    }
}
