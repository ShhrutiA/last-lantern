using UnityEngine;

// The choices for the current run. "static" means the values survive when we load another scene.
public enum GameMode { Story, Endless }
public enum WorldTheme { Forest, Snow, Crimson }
public enum DarknessLevel { Dim, Dark, PitchBlack }

public static class GameSettings
{
    public static GameMode Mode = GameMode.Story;
    public static int Night = 1;                      // Story Mode: 1, 2 or 3
    public const int TotalNights = 3;

    // Endless Mode lets the player choose these in the menu
    public static WorldTheme EndlessTheme = WorldTheme.Forest;
    public static DarknessLevel EndlessDarkness = DarknessLevel.Dark;
    public static int EndlessPace = 1;                // 0 Relaxed, 1 Normal, 2 Fierce

    // In Story Mode each night has its own world: Forest → Snow → Crimson
    public static WorldTheme Theme =>
        Mode == GameMode.Story ? (WorldTheme)Mathf.Clamp(Night - 1, 0, 2) : EndlessTheme;

    // How bright the world is outside your lantern. Each story night gets darker.
    public static float WorldBrightness
    {
        get
        {
            if (Mode == GameMode.Story)
                return Night == 1 ? 0.18f : Night == 2 ? 0.08f : 0.03f;

            switch (EndlessDarkness)
            {
                case DarknessLevel.Dim: return 0.2f;
                case DarknessLevel.PitchBlack: return 0.015f;
                default: return 0.06f;
            }
        }
    }

    // Brightness for the menu preview (uses the Endless darkness choice)
    public static float EndlessBrightness =>
        EndlessDarkness == DarknessLevel.Dim ? 0.2f : EndlessDarkness == DarknessLevel.PitchBlack ? 0.015f : 0.06f;

    public static string NightTitle
    {
        get
        {
            if (Mode == GameMode.Endless) return "ENDLESS NIGHT";
            switch (Night)
            {
                case 1: return "NIGHT 1  -  THE WHISPERING FOREST";
                case 2: return "NIGHT 2  -  THE FROZEN WASTES";
                default: return "NIGHT 3  -  THE CRIMSON HOLLOW";
            }
        }
    }

    // Start a fresh Story run from Night 1
    public static void StartStory()
    {
        Mode = GameMode.Story;
        Night = 1;
        RunData.Reset();
    }

    public static void StartEndless()
    {
        Mode = GameMode.Endless;
        Night = 1;
        RunData.Reset();
    }

    // All the colours for one theme in one place
    public struct ThemeColors
    {
        public Color floor;      // ground colour
        public Color decor;      // trees / rocks / ice
        public Color glow;       // glowing mushrooms / crystals / embers on the ground
        public Color ambient;    // colour of the darkness (moonlight tint)
        public Color lantern;    // colour of your lantern
    }

    public static ThemeColors Colors => GetColors(Theme);

    public static ThemeColors GetColors(WorldTheme theme)
    {
        switch (theme)
        {
            case WorldTheme.Snow:
                return new ThemeColors
                {
                    floor = new Color(0.82f, 0.88f, 0.95f),
                    decor = new Color(0.55f, 0.68f, 0.85f),
                    glow = new Color(0.4f, 0.8f, 1f),
                    ambient = new Color(0.6f, 0.75f, 1f),
                    lantern = new Color(1f, 0.85f, 0.6f)
                };
            case WorldTheme.Crimson:
                return new ThemeColors
                {
                    floor = new Color(0.42f, 0.16f, 0.16f),
                    decor = new Color(0.25f, 0.06f, 0.08f),
                    glow = new Color(1f, 0.35f, 0.2f),
                    ambient = new Color(1f, 0.45f, 0.45f),
                    lantern = new Color(1f, 0.6f, 0.35f)
                };
            default: // Forest
                return new ThemeColors
                {
                    floor = new Color(0.28f, 0.45f, 0.26f),
                    decor = new Color(0.12f, 0.3f, 0.14f),
                    glow = new Color(0.3f, 1f, 0.75f),
                    ambient = new Color(0.55f, 0.7f, 1f),
                    lantern = new Color(1f, 0.72f, 0.38f)
                };
        }
    }
}
