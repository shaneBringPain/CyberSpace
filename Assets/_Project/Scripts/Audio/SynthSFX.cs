using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Available synthesized sound effect types.
/// </summary>
public enum SynthType
{
    Beep,
    BeepLow,
    Sweep,
    Chord,
    Click,
    Drone,
    Fanfare,
    Ping,
    Buzz,
    Typewriter
}

/// <summary>
/// Procedurally generates and caches AudioClips for each SynthType.
/// All clips are mono, 44100 Hz, built with basic oscillators and linear envelopes.
/// Call SynthSFX.Get(SynthType.X) to retrieve a clip (generated lazily on first request).
/// </summary>
public static class SynthSFX
{
    private const int SampleRate = 44100;

    // Lazy cache: populated on first call to Get().
    private static readonly Dictionary<SynthType, AudioClip> _cache =
        new Dictionary<SynthType, AudioClip>();

    // ── Public API ────────────────────────────────────────────────────────────

    /// <summary>
    /// Returns the AudioClip for the given type, generating it once if not yet cached.
    /// </summary>
    public static AudioClip Get(SynthType type)
    {
        if (!_cache.TryGetValue(type, out AudioClip clip))
        {
            clip = Generate(type);
            _cache[type] = clip;
        }
        return clip;
    }

    // ── Generator Dispatch ────────────────────────────────────────────────────

    private static AudioClip Generate(SynthType type)
    {
        switch (type)
        {
            case SynthType.Beep:       return GenerateBeep();
            case SynthType.BeepLow:    return GenerateBeepLow();
            case SynthType.Sweep:      return GenerateSweep();
            case SynthType.Chord:      return GenerateChord();
            case SynthType.Click:      return GenerateClick();
            case SynthType.Drone:      return GenerateDrone();
            case SynthType.Fanfare:    return GenerateFanfare();
            case SynthType.Ping:       return GeneratePing();
            case SynthType.Buzz:       return GenerateBuzz();
            case SynthType.Typewriter: return GenerateTypewriter();
            default:
                throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown SynthType.");
        }
    }

    // ── Envelope Helpers ──────────────────────────────────────────────────────

    /// <summary>
    /// Linear ADSR envelope (sustain level = 1). Returns amplitude in [0, 1].
    /// </summary>
    /// <param name="t">Normalised time in [0, 1] over the full clip duration.</param>
    /// <param name="attack">Fraction of duration spent rising to full amplitude.</param>
    /// <param name="release">Fraction of duration spent decaying to zero at the end.</param>
    private static float Envelope(float t, float attack, float release)
    {
        if (t < attack)
            return t / attack;                      // linear rise
        if (t > 1f - release)
            return (1f - t) / release;              // linear fall
        return 1f;                                  // sustain at full amplitude
    }

    /// <summary>
    /// Writes a segment of sine wave into <paramref name="buffer"/> starting at <paramref name="offset"/>.
    /// </summary>
    private static void WriteSine(float[] buffer, int offset, int length,
                                  float frequency, float amplitude,
                                  float attackFrac, float releaseFrac,
                                  float phaseOffset = 0f)
    {
        for (int i = 0; i < length; i++)
        {
            float t = (float)i / length;
            float env = Envelope(t, attackFrac, releaseFrac);
            float phase = 2f * Mathf.PI * frequency * i / SampleRate + phaseOffset;
            buffer[offset + i] += Mathf.Sin(phase) * amplitude * env;
        }
    }

    // ── Individual Generators ─────────────────────────────────────────────────

    /// <summary>Beep: 880 Hz sine, 0.15 s, quick attack/decay.</summary>
    private static AudioClip GenerateBeep()
    {
        int samples = Mathf.RoundToInt(0.15f * SampleRate);
        float[] data = new float[samples];
        WriteSine(data, 0, samples, 880f, 0.8f, attackFrac: 0.05f, releaseFrac: 0.4f);
        return CreateClip("Beep", data);
    }

    /// <summary>BeepLow: 440 Hz sine, 0.15 s, quick attack/decay.</summary>
    private static AudioClip GenerateBeepLow()
    {
        int samples = Mathf.RoundToInt(0.15f * SampleRate);
        float[] data = new float[samples];
        WriteSine(data, 0, samples, 440f, 0.8f, attackFrac: 0.05f, releaseFrac: 0.4f);
        return CreateClip("BeepLow", data);
    }

    /// <summary>Sweep: sine sweep from 200 Hz to 1800 Hz over 0.5 s (scanning feel).</summary>
    private static AudioClip GenerateSweep()
    {
        int samples = Mathf.RoundToInt(0.5f * SampleRate);
        float[] data = new float[samples];
        float phase = 0f;
        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / samples;
            float freq = Mathf.Lerp(200f, 1800f, t);       // rising frequency
            float env = Envelope(t, attackFrac: 0.05f, releaseFrac: 0.15f);
            data[i] = Mathf.Sin(phase) * 0.7f * env;
            phase += 2f * Mathf.PI * freq / SampleRate;
            // Keep phase in range to avoid float precision drift on long clips.
            if (phase > 2f * Mathf.PI) phase -= 2f * Mathf.PI;
        }
        return CreateClip("Sweep", data);
    }

    /// <summary>Chord: C5 (523 Hz) + E5 (659 Hz) + G5 (784 Hz), 0.4 s, decay.</summary>
    private static AudioClip GenerateChord()
    {
        int samples = Mathf.RoundToInt(0.4f * SampleRate);
        float[] data = new float[samples];
        // Mix three sines at equal amplitude; combined peak ~0.9 after normalisation below.
        WriteSine(data, 0, samples, 523f, 0.3f, attackFrac: 0.02f, releaseFrac: 0.5f);
        WriteSine(data, 0, samples, 659f, 0.3f, attackFrac: 0.02f, releaseFrac: 0.5f);
        WriteSine(data, 0, samples, 784f, 0.3f, attackFrac: 0.02f, releaseFrac: 0.5f);
        return CreateClip("Chord", data);
    }

    /// <summary>Click: 800 Hz square wave burst, 0.05 s.</summary>
    private static AudioClip GenerateClick()
    {
        int samples = Mathf.RoundToInt(0.05f * SampleRate);
        float[] data = new float[samples];
        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / samples;
            float env = Envelope(t, attackFrac: 0.01f, releaseFrac: 0.5f);
            // Square wave: sign of sine.
            float phase = 2f * Mathf.PI * 800f * i / SampleRate;
            data[i] = Mathf.Sign(Mathf.Sin(phase)) * 0.6f * env;
        }
        return CreateClip("Click", data);
    }

    /// <summary>Drone: 120 Hz sine, 0.8 s, slow fade in and out.</summary>
    private static AudioClip GenerateDrone()
    {
        int samples = Mathf.RoundToInt(0.8f * SampleRate);
        float[] data = new float[samples];
        WriteSine(data, 0, samples, 120f, 0.7f, attackFrac: 0.3f, releaseFrac: 0.3f);
        return CreateClip("Drone", data);
    }

    /// <summary>
    /// Fanfare: ascending notes 523→659→784→1047 Hz, each 0.1 s (0.4 s total).
    /// </summary>
    private static AudioClip GenerateFanfare()
    {
        float[] freqs = { 523f, 659f, 784f, 1047f };
        float noteDuration = 0.1f;
        int noteSamples = Mathf.RoundToInt(noteDuration * SampleRate);
        int totalSamples = noteSamples * freqs.Length;
        float[] data = new float[totalSamples];

        for (int n = 0; n < freqs.Length; n++)
        {
            int offset = n * noteSamples;
            WriteSine(data, offset, noteSamples, freqs[n], 0.7f,
                      attackFrac: 0.05f, releaseFrac: 0.3f);
        }
        return CreateClip("Fanfare", data);
    }

    /// <summary>Ping: 1200 Hz sine, 0.25 s, fast attack and sharp decay.</summary>
    private static AudioClip GeneratePing()
    {
        int samples = Mathf.RoundToInt(0.25f * SampleRate);
        float[] data = new float[samples];
        WriteSine(data, 0, samples, 1200f, 0.8f, attackFrac: 0.01f, releaseFrac: 0.85f);
        return CreateClip("Ping", data);
    }

    /// <summary>Buzz: 200 Hz sawtooth, 0.3 s — harsh failure sound.</summary>
    private static AudioClip GenerateBuzz()
    {
        int samples = Mathf.RoundToInt(0.3f * SampleRate);
        float[] data = new float[samples];
        float period = (float)SampleRate / 200f;   // samples per cycle
        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / samples;
            float env = Envelope(t, attackFrac: 0.05f, releaseFrac: 0.2f);
            // Sawtooth: ramps from -1 to +1 within each period.
            float saw = 2f * ((i % period) / period) - 1f;
            data[i] = saw * 0.6f * env;
        }
        return CreateClip("Buzz", data);
    }

    /// <summary>Typewriter: 1000 Hz square wave, 0.03 s, very short key-tap.</summary>
    private static AudioClip GenerateTypewriter()
    {
        int samples = Mathf.RoundToInt(0.03f * SampleRate);
        float[] data = new float[samples];
        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / samples;
            float env = Envelope(t, attackFrac: 0.01f, releaseFrac: 0.6f);
            float phase = 2f * Mathf.PI * 1000f * i / SampleRate;
            data[i] = Mathf.Sign(Mathf.Sin(phase)) * 0.5f * env;
        }
        return CreateClip("Typewriter", data);
    }

    // ── Utility ───────────────────────────────────────────────────────────────

    /// <summary>
    /// Creates an AudioClip from a sample buffer.  Clips samples to [-1, 1] to
    /// prevent distortion when multiple oscillators are summed.
    /// </summary>
    private static AudioClip CreateClip(string clipName, float[] data)
    {
        // Hard-clip to avoid over-driven output.
        for (int i = 0; i < data.Length; i++)
            data[i] = Mathf.Clamp(data[i], -1f, 1f);

        AudioClip clip = AudioClip.Create(clipName, data.Length,
                                          channels: 1, frequency: SampleRate,
                                          stream: false);
        clip.SetData(data, offsetSamples: 0);
        return clip;
    }
}
