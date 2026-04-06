using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// WASD movement with Rigidbody2D physics. Rotates toward mouse cursor.
/// Requires: Rigidbody2D, ShipStats, Input System package.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(ShipStats))]
public class PlayerShipController : MonoBehaviour
{
    private Rigidbody2D rb;
    private ShipStats stats;
    private Camera mainCam;

    private Vector2 moveInput;
    private bool terminalOpen = false;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        stats = GetComponent<ShipStats>();
        rb.gravityScale = 0f;
        rb.linearDamping = stats.dragCoefficient;
        rb.angularDamping = 10f;
    }

    void Start()
    {
        mainCam = Camera.main;
        EventBus.OnTerminalOpened += OnTerminalToggled_Open;
        EventBus.OnTerminalClosed += OnTerminalToggled_Close;
        AudioManager.Instance?.StartEngineHum();
    }

    void OnDestroy()
    {
        EventBus.OnTerminalOpened -= OnTerminalToggled_Open;
        EventBus.OnTerminalClosed -= OnTerminalToggled_Close;
    }

    private void OnTerminalToggled_Open() => terminalOpen = true;
    private void OnTerminalToggled_Close() => terminalOpen = false;

    // Called by Input System PlayerInput component (Action: Move)
    public void OnMove(InputValue value)
    {
        moveInput = value.Get<Vector2>();
    }

    void FixedUpdate()
    {
        // Only fly in Map mode
        if (terminalOpen) return;
        if (ViewModeManager.Instance != null && ViewModeManager.Instance.CurrentMode != ViewMode.Map) return;

        // Thrust
        if (moveInput.sqrMagnitude > 0.01f)
        {
            Vector2 thrustDir = moveInput.normalized;
            rb.AddForce(thrustDir * stats.thrustForce, ForceMode2D.Force);

            // Clamp speed
            if (rb.linearVelocity.magnitude > stats.maxSpeed)
                rb.linearVelocity = rb.linearVelocity.normalized * stats.maxSpeed;
        }
    }

    void Update()
    {
        if (terminalOpen) return;
        if (ViewModeManager.Instance != null && ViewModeManager.Instance.CurrentMode != ViewMode.Map) return;

        RotateTowardMouse();
        EventBus.RaisePlayerMoved(transform.position);

        // Drive engine hum intensity from current speed
        float speedT = stats.maxSpeed > 0 ? rb.linearVelocity.magnitude / stats.maxSpeed : 0f;
        AudioManager.Instance?.SetEngineIntensity(speedT);
    }

    private void RotateTowardMouse()
    {
        if (mainCam == null || Mouse.current == null) return;
        Vector2 mouseWorld = mainCam.ScreenToWorldPoint(Mouse.current.position.ReadValue());
        Vector2 dir = mouseWorld - (Vector2)transform.position;
        float targetAngle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
        float currentAngle = rb.rotation;
        rb.rotation = Mathf.MoveTowardsAngle(currentAngle, targetAngle, stats.rotationSpeed * Time.deltaTime);
    }
}
