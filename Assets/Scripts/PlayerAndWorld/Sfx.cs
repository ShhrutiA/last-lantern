using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Simple sound effects that are GENERATED in code (no audio files needed).
// Each sound is a short wave (sine / square / noise) that we calculate once and play with an AudioSource.
// Volumes come from the Settings sliders (SettingsData.SfxVolume / MusicVolume).
public static class Sfx
{
    public enum Kind { Ember, Hurt, Hit, Swing, Slam, Warning, Defeat, CombatIntro, Burst, Click, Victory, Pickup, Mission, LevelUp, EnemyDie, Shoot }

    static AudioSource source;
    static AudioSource music;
    static readonly Dictionary<Kind, AudioClip> clips = new Dictionary<Kind, AudioClip>();
    const int Rate = 22050;

    public static void Play(Kind kind, float volume = 1f)
    {
        if (SettingsData.SfxVolume <= 0.01f) return;
        EnsureSources();
        if (!clips.TryGetValue(kind, out AudioClip clip)) clips[kind] = clip = Load(kind) ?? Build(kind);
        // sound effects are loud and clear: the music is always quieter than them
        source.PlayOneShot(clip, Mathf.Clamp01(volume * 1.4f) * SettingsData.SfxVolume);
    }

    // SOFT, EERIE BACKGROUND MUSIC (generated in code, 24-second seamless loop):
    // slow minor-key pad chords (Am - Fmaj7 - Dm - E) with a wobble, plus a few sparse, bell-like notes.
    // Plays in the menu AND in the game. The key changes a little with the world theme.
    static WorldTheme musicTheme;
    static bool customMusic;
    static string track = "";
    // track: "menu", "night" (in the game) or "boss" (Hollow King). Does nothing if that track is already playing.
    public static void StartAmbience(string trackName = null)
    {
        EnsureSources();
        FixListener();
        if (trackName == null) trackName = SceneManager.GetActiveScene().name == "Game" ? "night" : "menu";
        if (music.isPlaying && music.clip != null && track == trackName && musicTheme == GameSettings.Theme) { RefreshVolume(); return; }
        track = trackName;
        musicTheme = GameSettings.Theme;

        // The music files live in Assets/Resources/Music: music_menu, music_night, music_boss. If one is missing we generate a soft loop instead.
        AudioClip custom = Resources.Load<AudioClip>("Music/music_" + track);
        if (custom != null)
        {
            customMusic = true; music.clip = custom; music.loop = true; RefreshVolume(); music.Play();
            return;
        }
        int shift = musicTheme == WorldTheme.Snow ? 2 : musicTheme == WorldTheme.Crimson ? -2 : 0;   // semitones
        const int seconds = 24;
        int length = Rate * seconds;
        var data = new float[length];

        // chord notes (MIDI numbers), 6 seconds each
        int[][] chords = {
            new[] { 45, 52, 57, 60 },   // A  E  A  C   (A minor)
            new[] { 41, 48, 57, 64 },   // F  C  A  E   (F major 7)
            new[] { 38, 50, 57, 62 },   // D  D  A  D   (D minor)
            new[] { 40, 52, 56, 59 },   // E  E  G# B   (E major: tense)
        };
        for (int c = 0; c < 4; c++)
        {
            float start = c * 6f;
            foreach (int note in chords[c])
            {
                float f = Snap(note + shift, seconds);
                for (int i = 0; i < Rate * 8; i++)             // 8 s long: 1 s fade-in, 6 s hold, 1 s fade-out (overlaps the next chord)
                {
                    float t = i / (float)Rate;
                    float env = Mathf.Clamp01(t / 1.5f) * Mathf.Clamp01((8f - t) / 1.5f);
                    int idx = (int)((start + t) * Rate) % length;
                    float abs = start + t;
                    float tone = Mathf.Sin(2f * Mathf.PI * f * abs) + 0.35f * Mathf.Sin(2f * Mathf.PI * f * 2f * abs) + 0.15f * Mathf.Sin(2f * Mathf.PI * f * 3f * abs);
                    data[idx] += tone * env * 0.04f;
                }
            }
        }
        // slow volume wobble (6 whole cycles in 24 s, so it loops cleanly)
        for (int i = 0; i < length; i++) data[i] *= 0.8f + 0.2f * Mathf.Sin(2f * Mathf.PI * 0.25f * i / Rate);

        // sparse bell notes (A minor pentatonic), each rings and fades away
        int[] bellNotes = { 69, 72, 76, 74, 69, 67, 72, 64 };
        float[] bellTimes = { 1.0f, 4.5f, 8.0f, 11.5f, 14.0f, 17.0f, 20.0f, 22.5f };
        for (int b = 0; b < bellNotes.Length; b++)
        {
            float f = Snap(bellNotes[b] + shift, seconds);
            for (int i = 0; i < Rate * 4; i++)
            {
                float t = i / (float)Rate;
                float env = Mathf.Exp(-t * 1.3f) * Mathf.Clamp01(t / 0.01f);
                float tone = Mathf.Sin(2f * Mathf.PI * f * t) + 0.25f * Mathf.Sin(2f * Mathf.PI * f * 2.76f * t);
                int idx = ((int)(bellTimes[b] * Rate) + i) % length;     // the tail wraps round to the start of the loop
                data[idx] += tone * env * 0.018f;
            }
        }
        for (int i = 0; i < length; i++) data[i] = Mathf.Clamp(data[i], -1f, 1f);

        customMusic = false;
        var clip = AudioClip.Create("Music", length, 1, Rate, false);
        clip.SetData(data, 0);
        music.clip = clip;
        music.loop = true;
        RefreshVolume();
        music.Play();
    }

    // Unity only plays sound if the scene has an AudioListener. The menu scene had none (so it was silent),
    // so our persistent "Audio" object carries a listener that is switched on only when no other one is active.
    static AudioListener ownListener;
    static void FixListener()
    {
        if (ownListener == null) ownListener = source.gameObject.AddComponent<AudioListener>();
        ownListener.enabled = false;
        foreach (var l in Object.FindObjectsByType<AudioListener>())
            if (l != ownListener && l.enabled && l.gameObject.activeInHierarchy) return;
        ownListener.enabled = true;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (source != null) FixListener();
    }

    // call after the music slider changes
    public static void RefreshVolume()
    {
        if (music != null) music.volume = SettingsData.MusicVolume * (customMusic ? 1f : 0.45f);   // the generated loop is kept extra soft
    }

    // MIDI note -> frequency, nudged so a whole number of cycles fits in the loop (seamless looping)
    static float Snap(int midi, int seconds)
    {
        float f = 440f * Mathf.Pow(2f, (midi - 69) / 12f);
        return Mathf.Round(f * seconds) / seconds;
    }

    static void EnsureSources()
    {
        if (source != null) return;
        var go = new GameObject("Audio");
        Object.DontDestroyOnLoad(go);
        source = go.AddComponent<AudioSource>();
        music = go.AddComponent<AudioSource>();
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    // Sound files in Assets/Resources/Sfx (sfx_pickup, sfx_mission...) are used when present; otherwise we generate the sound.
    static AudioClip Load(Kind kind)
    {
        switch (kind)
        {
            case Kind.Ember:    return Resources.Load<AudioClip>("Sfx/sfx_ember");
            case Kind.Hit:      return Resources.Load<AudioClip>("Sfx/sfx_hit");
            case Kind.Hurt:     return Resources.Load<AudioClip>("Sfx/sfx_hit");   // getting hit used a low "thump"; now it is the same short, light hit sound
            case Kind.Click:    return Resources.Load<AudioClip>("Sfx/sfx_blip");
            case Kind.Pickup:   return Resources.Load<AudioClip>("Sfx/sfx_pickup");
            case Kind.Mission:  return Resources.Load<AudioClip>("Sfx/sfx_mission");
            case Kind.LevelUp:  return Resources.Load<AudioClip>("Sfx/sfx_level_up");
            // EnemyDie: the file sweeps DOWN to a low "bwoom", so we use a bright little pop (generated) instead
            case Kind.Shoot:    return Resources.Load<AudioClip>("Sfx/sfx_shoot");
        }
        return null;
    }

    // ── building the waveforms ──
    static AudioClip Build(Kind kind)
    {
        switch (kind)
        {
            case Kind.Ember:       return Make(0.14f, (t, n) => Sine(t, Mathf.Lerp(700, 1500, n)) * Fade(n, 2f));
            case Kind.Hurt:        return Make(0.3f,  (t, n) => (Square(t, Mathf.Lerp(200, 80, n)) * 0.5f + Noise() * 0.4f) * Fade(n, 2f));
            case Kind.Hit:         return Make(0.12f, (t, n) => (Noise() * 0.6f + Sine(t, 160) * 0.6f) * Fade(n, 3f));
            case Kind.Swing:       return Make(0.22f, (t, n) => Noise() * 0.35f * Mathf.Sin(n * Mathf.PI));
            case Kind.Slam:        return Make(0.5f,  (t, n) => (Sine(t, Mathf.Lerp(110, 35, n)) * 0.9f + Noise() * 0.4f * (1 - n)) * Fade(n, 2f));
            case Kind.Warning:     return Make(0.4f,  (t, n) => Square(t, 440f) * 0.25f * (n % 0.5f < 0.25f ? 1f : 0f));
            case Kind.Defeat:      return Make(1.0f,  (t, n) => (Sine(t, Mathf.Lerp(420, 60, n)) + Noise() * 0.2f) * Fade(n, 1.5f));
            case Kind.CombatIntro: return Make(1.0f,  (t, n) => (Sine(t, Mathf.Lerp(90, 260, n)) * 0.7f + Square(t, Mathf.Lerp(90, 260, n)) * 0.2f) * Mathf.Sin(n * Mathf.PI * 0.9f));
            case Kind.Burst:       return Make(0.35f, (t, n) => (Sine(t, Mathf.Lerp(300, 1000, n)) * 0.6f + Noise() * 0.3f) * Fade(n, 2f));
            case Kind.Victory:     return Make(0.7f,  (t, n) => Sine(t, n < 0.33f ? 523f : n < 0.66f ? 659f : 784f) * Fade(n % 0.33f / 0.33f, 1.5f));
            case Kind.Pickup:      return Make(0.2f, (t, n) => Sine(t, Mathf.Lerp(500, 900, n)) * Fade(n, 2f));
            case Kind.Mission:     return Make(0.6f, (t, n) => Sine(t, n < 0.5f ? 523f : 784f) * Fade(n % 0.5f / 0.5f, 1.5f));
            case Kind.LevelUp:     return Make(0.6f, (t, n) => Sine(t, Mathf.Lerp(400, 1200, n)) * Fade(n, 1.5f));
            case Kind.EnemyDie:    return Make(0.12f, (t, n) => (Sine(t, Mathf.Lerp(700, 1600, n)) * 0.7f + Noise() * 0.12f) * Fade(n, 2.5f));
            case Kind.Shoot:       return Make(0.1f, (t, n) => Sine(t, Mathf.Lerp(1200, 600, n)) * Fade(n, 2f));
            default:               return Make(0.05f, (t, n) => Sine(t, 900f) * Fade(n, 1f));   // Click
        }
    }

    static AudioClip Make(float seconds, System.Func<float, float, float> wave)
    {
        int length = Mathf.CeilToInt(Rate * seconds);
        var data = new float[length];
        for (int i = 0; i < length; i++) data[i] = Mathf.Clamp(wave(i / (float)Rate, i / (float)length) * 0.6f, -1f, 1f);
        var clip = AudioClip.Create("sfx", length, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    static float Sine(float t, float freq) => Mathf.Sin(2f * Mathf.PI * freq * t);
    static float Square(float t, float freq) => Mathf.Sign(Mathf.Sin(2f * Mathf.PI * freq * t));
    static float Noise() => Random.value * 2f - 1f;
    static float Fade(float n, float power) => Mathf.Pow(1f - n, power);   // loud at the start, silent at the end
}
