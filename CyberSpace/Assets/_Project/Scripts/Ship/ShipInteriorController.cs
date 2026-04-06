using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Controls the player character walking around the ship interior.
/// WASD moves the character between stations when in Ship mode.
/// Interacting (E) with a station opens that bay's UI.
///
/// Sprite layout (Player1.png, 3x2 grid):
///   [0] idle_front   [1] walk_side1  [2] walk_back
///   [3] walk_side2   [4] walk_side3  [5] laptop
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class ShipInteriorController : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 4f;

    [Header("Visual")]
    [SerializeField] private SpriteRenderer characterRenderer;

    [Header("Animation")]
    [SerializeField] private Sprite[] sprites;       // all 6 frames, in sheet order
    [SerializeField] private float   frameRate = 8f; // frames per second while walking

    // Frame index constants matching sheet order
    private const int IDLE       = 0;
    private const int WALK_SIDE1 = 1;
    private const int WALK_BACK  = 2;
    private const int WALK_SIDE2 = 3;
    private const int WALK_SIDE3 = 4;

    // Single walk frame — guarantees no left/right alternation from inconsistent GPT sprite sheets
    private static readonly int[] WalkSideFrames = { WALK_SIDE1 };
    private static readonly int[] WalkBackFrames = { WALK_BACK };

    private Rigidbody2D rb;
    private Vector2 moveInput;
    private bool active = false;

    private float animTimer;
    private int   walkCycleIndex;

    private System.Action<ShipStation> onStationOpened;
    private System.Action<ShipStation> onStationClosed;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
    }

    void Start()
    {
        onStationOpened = _ => SetAtBay(true);
        onStationClosed = _ => SetAtBay(false);

        EventBus.OnViewModeChanged += OnViewModeChanged;
        EventBus.OnStationOpened   += onStationOpened;
        EventBus.OnStationClosed   += onStationClosed;
        active = ViewModeManager.Instance == null ||
                 ViewModeManager.Instance.CurrentMode == ViewModeManager.ViewMode.Ship;
    }

    void OnDestroy()
    {
        EventBus.OnViewModeChanged -= OnViewModeChanged;
        EventBus.OnStationOpened   -= onStationOpened;
        EventBus.OnStationClosed   -= onStationClosed;
    }

    private void OnViewModeChanged(ViewModeManager.ViewMode mode)
    {
        active = mode == ViewModeManager.ViewMode.Ship;
        if (!active) rb.linearVelocity = Vector2.zero;
    }

    void Update()
    {
        if (!active || atBay) return;
        var kb = Keyboard.current;
        if (kb == null) return;
        moveInput = new Vector2(
            (kb.dKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed ? 1f : 0f),
            (kb.wKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed ? 1f : 0f)
        ).normalized;

        UpdateAnimation();
    }

    void FixedUpdate()
    {
        if (!active || atBay) return;
        rb.linearVelocity = moveInput * moveSpeed;
    }

    // ── Bay open/close pose ────────────────────────────────────────────────────

    private bool atBay = false;
    private const int LAPTOP = 5;

    public void SetAtBay(bool open)
    {
        atBay = open;
        moveInput = Vector2.zero;
        if (open) rb.linearVelocity = Vector2.zero;
        if (characterRenderer == null || sprites == null || sprites.Length < 6) return;
        if (open) SetFrame(LAPTOP);
        else      SetFrame(IDLE);
    }

    // ── Animation ─────────────────────────────────────────────────────────────

    private void UpdateAnimation()
    {
        if (characterRenderer == null || sprites == null || sprites.Length < 5) return;
        if (atBay) return; // frozen at laptop pose while bay is open

        bool moving = moveInput.sqrMagnitude > 0.01f;

        if (!moving)
        {
            SetFrame(IDLE);
            characterRenderer.flipX = false;
            animTimer = 0f;
            walkCycleIndex = 0;
            return;
        }

        // Advance animation timer
        animTimer += Time.deltaTime;
        float frameDuration = 1f / frameRate;
        if (animTimer >= frameDuration)
        {
            animTimer -= frameDuration;
            walkCycleIndex++;
        }

        if (moveInput.y > 0.5f && Mathf.Abs(moveInput.x) < 0.5f)
        {
            // Moving mostly up — walk-back cycle
            int fi = walkCycleIndex % WalkBackFrames.Length;
            SetFrame(WalkBackFrames[fi]);
            characterRenderer.flipX = false;
        }
        else
        {
            // Moving horizontally (or diagonal) — side-walk cycle
            int fi = walkCycleIndex % WalkSideFrames.Length;
            SetFrame(WalkSideFrames[fi]);

            if (moveInput.x != 0)
                characterRenderer.flipX = moveInput.x > 0; // sprites face left by default
        }
    }

    private void SetFrame(int index)
    {
        if (index >= 0 && index < sprites.Length && sprites[index] != null)
            characterRenderer.sprite = sprites[index];
    }
}
