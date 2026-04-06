using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// W thrusts the ship forward in its facing direction. Ship rotates toward mouse cursor.
/// Requires: Rigidbody2D, ShipStats.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(ShipStats))]
public class PlayerShipController : MonoBehaviour
{
    private Rigidbody2D rb;
    private ShipStats stats;
    private Camera mainCam;

    private bool  moveForward;
    private bool  inMapMode = false;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        stats = GetComponent<ShipStats>();
        rb.gravityScale   = 0f;
        rb.linearDamping  = stats.dragCoefficient;
        rb.angularDamping = 10f;
    }

    void Start()
    {
        mainCam = Camera.main;
        EventBus.OnViewModeChanged += OnViewModeChanged;
        inMapMode = ViewModeManager.Instance?.CurrentMode == ViewModeManager.ViewMode.Map;
        AudioManager.Instance?.StartEngineHum();
    }

    void OnDestroy()
    {
        EventBus.OnViewModeChanged -= OnViewModeChanged;
    }

    private void OnViewModeChanged(ViewModeManager.ViewMode mode)
    {
        inMapMode = mode == ViewModeManager.ViewMode.Map;
        if (!inMapMode)
        {
            moveForward = false;
            rb.linearVelocity = Vector2.zero;
        }
    }

    void Update()
    {
        if (!inMapMode) return;
        var kb = Keyboard.current;
        moveForward = kb != null && kb.wKey.isPressed;
        RotateTowardMouse();
        EventBus.RaisePlayerMoved(transform.position);

        // Drive engine hum intensity from current speed
        float speedT = stats.maxSpeed > 0 ? rb.linearVelocity.magnitude / stats.maxSpeed : 0f;
        AudioManager.Instance?.SetEngineIntensity(speedT);
    }

    void FixedUpdate()
    {
        if (!inMapMode || !moveForward) return;

        // Thrust in the direction the ship is facing
        Vector2 forward = transform.up;
        rb.AddForce(forward * stats.thrustForce, ForceMode2D.Force);

        if (rb.linearVelocity.magnitude > stats.maxSpeed)
            rb.linearVelocity = rb.linearVelocity.normalized * stats.maxSpeed;
    }

    private void RotateTowardMouse()
    {
        if (mainCam == null) return;
        Vector2 mouseWorld = mainCam.ScreenToWorldPoint(Mouse.current.position.ReadValue());
        Vector2 dir = mouseWorld - (Vector2)transform.position;
        float targetAngle  = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
        float currentAngle = rb.rotation;
        rb.rotation = Mathf.MoveTowardsAngle(currentAngle, targetAngle, stats.rotationSpeed * Time.deltaTime);
    }
}
