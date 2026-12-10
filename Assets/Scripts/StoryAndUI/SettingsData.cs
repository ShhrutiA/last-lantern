using UnityEngine;

// Player settings (volume, fullscreen, screen shake), saved with PlayerPrefs.
public static class SettingsData
{
    public static float MusicVolume = 0.6f;
    public static float SfxVolume = 0.8f;
    public static bool ScreenShake = true;
    public static bool Fullscreen = true;

    static bool loaded;

    public static void Load()
    {
        if (loaded) return;
        loaded = true;
        MusicVolume = PlayerPrefs.GetFloat("set_music", 0.6f);
        SfxVolume = PlayerPrefs.GetFloat("set_sfx", 0.8f);
        ScreenShake = PlayerPrefs.GetInt("set_shake", 1) == 1;
        Fullscreen = PlayerPrefs.GetInt("set_fullscreen", Screen.fullScreen ? 1 : 0) == 1;
    }

    public static void Save()
    {
        PlayerPrefs.SetFloat("set_music", MusicVolume);
        PlayerPrefs.SetFloat("set_sfx", SfxVolume);
        PlayerPrefs.SetInt("set_shake", ScreenShake ? 1 : 0);
        PlayerPrefs.SetInt("set_fullscreen", Fullscreen ? 1 : 0);
        PlayerPrefs.Save();
        Screen.fullScreen = Fullscreen;
    }

    // Endless Mode high score (seconds survived)
    public static float BestEndlessTime
    {
        get => PlayerPrefs.GetFloat("best_endless", 0f);
        set { PlayerPrefs.SetFloat("best_endless", value); PlayerPrefs.Save(); }
    }
}
