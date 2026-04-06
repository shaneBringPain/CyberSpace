using UnityEngine;

/// <summary>
/// Persistent singleton that routes game events (via EventBus) to procedurally
/// generated sound effects (via SynthSFX).  Attach to a single GameObject in the
/// bootstrap scene; it will survive scene loads via DontDestroyOnLoad.
///
/// Two AudioSources are managed internally:
///   _oneshotSource  – plays short, non-looping clips (most SFX).
///   _engineSource   – plays a looping engine-hum clip; driven by SetEngineIntensity().
/// </summary>
public class AudioManager : MonoBehaviour
{
    // ── Singleton ─────────────────────────────────────────────────────────────

    public static AudioManager Instance { get; private set; }

    // ── Inspector ─────────────────────────────────────────────────────────────

    [SerializeField]
    [Tooltip("Master volume multiplier applied to all one-shot playback.")]
    private float masterVolume = 0.8f;

    // ── Private State ─────────────────────────────────────────────────────────

    private AudioSource _oneshotSource;
    private AudioSource _engineSource;

    /// <summary>Last unscaled time a Typewriter sound was played (for throttling).</summary>
    private float _lastTypewriterTime = -999f;

    /// <summary>Minimum gap (seconds, unscaled) between consecutive Typewriter sounds.</summary>
    private const float TypewriterThrottle = 0.08f;

    // ── Unity Lifecycle ───────────────────────────────────────────────────────

    private void Awake()
    {
        // Enforce singleton.
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        // Create the one-shot AudioSource.
        _oneshotSource = gameObject.AddComponent<AudioSource>();
        _oneshotSource.playOnAwake = false;
        _oneshotSource.loop = false;

        // Create the looping engine-hum AudioSource.
        _engineSource = gameObject.AddComponent<AudioSource>();
        _engineSource.playOnAwake = false;
        _engineSource.loop = true;
        _engineSource.clip = SynthSFX.Get(SynthType.Drone);
        _engineSource.volume = 0f;   // starts silent; use SetEngineIntensity() to drive it.
    }

    private void OnEnable()
    {
        // Terminal
        EventBus.OnTerminalOpened    += HandleTerminalOpened;
        EventBus.OnTerminalClosed    += HandleTerminalClosed;
        EventBus.OnTerminalLineAdded += HandleTerminalLineAdded;

        // Hack flow
        EventBus.OnToolRunStarted    += HandleToolRunStarted;
        EventBus.OnToolRunCompleted  += HandleToolRunCompleted;
        EventBus.OnStageCompleted    += HandleStageCompleted;
        EventBus.OnHackCompleted     += HandleHackCompleted;
        EventBus.OnHackFailed        += HandleHackFailed;

        // World / combat
        EventBus.OnEnemyDiscovered   += HandleEnemyDiscovered;

        // Decision
        EventBus.OnChoiceMade        += HandleChoiceMade;
    }

    private void OnDisable()
    {
        // Unsubscribe in the same order to keep the code easy to audit.
        EventBus.OnTerminalOpened    -= HandleTerminalOpened;
        EventBus.OnTerminalClosed    -= HandleTerminalClosed;
        EventBus.OnTerminalLineAdded -= HandleTerminalLineAdded;

        EventBus.OnToolRunStarted    -= HandleToolRunStarted;
        EventBus.OnToolRunCompleted  -= HandleToolRunCompleted;
        EventBus.OnStageCompleted    -= HandleStageCompleted;
        EventBus.OnHackCompleted     -= HandleHackCompleted;
        EventBus.OnHackFailed        -= HandleHackFailed;

        EventBus.OnEnemyDiscovered   -= HandleEnemyDiscovered;

        EventBus.OnChoiceMade        -= HandleChoiceMade;
    }

    // ── EventBus Handlers ─────────────────────────────────────────────────────

    private void HandleTerminalOpened()                                       => PlayOneShot(SynthType.Beep);
    private void HandleTerminalClosed()                                       => PlayOneShot(SynthType.BeepLow);
    private void HandleToolRunStarted(HackSession s, ToolData t)              => PlayOneShot(SynthType.Sweep);
    private void HandleStageCompleted(HackSession s, HackPhase p)             => PlayOneShot(SynthType.Chord);
    private void HandleHackCompleted(ShipInstance ship)                       => PlayOneShot(SynthType.Fanfare);
    private void HandleHackFailed(ShipInstance ship)                          => PlayOneShot(SynthType.Drone);
    private void HandleEnemyDiscovered(ShipInstance ship)                     => PlayOneShot(SynthType.Ping);

    private void HandleToolRunCompleted(HackSession s, ToolData t, bool ok)
        => PlayOneShot(ok ? SynthType.Chord : SynthType.Buzz);

    private void HandleChoiceMade(HackSession s, DecisionNodeData n, bool correct)
        => PlayOneShot(SynthType.Click);

    /// <summary>
    /// Typewriter sound, throttled to at most once per <see cref="TypewriterThrottle"/> seconds
    /// so rapid terminal output doesn't become a harsh noise wall.
    /// Uses Time.unscaledTime so it works correctly when the game is paused.
    /// </summary>
    private void HandleTerminalLineAdded(string line)
    {
        float now = Time.unscaledTime;
        if (now - _lastTypewriterTime >= TypewriterThrottle)
        {
            _lastTypewriterTime = now;
            PlayOneShot(SynthType.Typewriter);
        }
    }

    // ── Public API ────────────────────────────────────────────────────────────

    /// <summary>
    /// Plays a one-shot SFX clip.  Volume is scaled by <see cref="masterVolume"/>.
    /// </summary>
    public void PlayOneShot(SynthType type, float volume = 0.7f)
    {
        AudioClip clip = SynthSFX.Get(type);
        if (clip == null) return;
        _oneshotSource.PlayOneShot(clip, volume * masterVolume);
    }

    /// <summary>
    /// Starts the looping engine-hum AudioSource.
    /// Call <see cref="SetEngineIntensity"/> to shape its pitch and volume.
    /// </summary>
    public void StartEngineHum()
    {
        if (!_engineSource.isPlaying)
            _engineSource.Play();
    }

    /// <summary>Stops the looping engine-hum AudioSource immediately.</summary>
    public void StopEngineHum()
    {
        if (_engineSource.isPlaying)
            _engineSource.Stop();
    }

    /// <summary>
    /// Adjusts engine-hum intensity.
    /// </summary>
    /// <param name="t">Normalised intensity in [0, 1].
    ///   0 = idle (quiet, low pitch).
    ///   1 = full throttle (loud, high pitch).
    /// </param>
    public void SetEngineIntensity(float t)
    {
        t = Mathf.Clamp01(t);
        _engineSource.pitch  = Mathf.Lerp(0.8f, 1.5f, t);
        _engineSource.volume = Mathf.Lerp(0.05f, 0.3f, t) * masterVolume;
    }
}
