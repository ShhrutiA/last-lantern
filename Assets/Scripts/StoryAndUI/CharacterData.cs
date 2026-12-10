using UnityEngine;

// The player's Lanternling: name, colour, hat, eyes and class.
// Saved with PlayerPrefs so it is remembered after closing the game.
public static class CharacterData
{
    public static readonly string[] ColorNames = { "Ember", "Sky", "Mint", "Rose", "Sun", "Violet", "Snow", "Coal" };
    public static readonly Color[] Colors =
    {
        new Color(1f, 0.55f, 0.25f), new Color(0.35f, 0.65f, 1f), new Color(0.35f, 0.9f, 0.6f),
        new Color(1f, 0.45f, 0.65f), new Color(1f, 0.85f, 0.3f), new Color(0.65f, 0.45f, 1f),
        new Color(0.92f, 0.94f, 1f), new Color(0.3f, 0.3f, 0.35f)
    };

    public static readonly string[] HatNames = { "None", "Leaf", "Beanie", "Crown", "Horns", "Flower", "Hood" };
    public static readonly string[] EyeNames = { "Normal", "Happy", "Sleepy", "Angry" };

    public static readonly string[] ClassNames = { "Scout", "Keeper", "Hunter" };
    public static readonly string[] ClassDescriptions =
    {
        "Quick on their feet.\nFaster movement and dash.",
        "Born with a bright flame.\nBigger lantern light.",
        "Sharp and deadly.\nSpark Bolts hit 40% harder."
    };

    public static string Name = "";
    public static int ColorIndex, HatIndex, EyesIndex, ClassIndex;

    public static bool HasCharacter => PlayerPrefs.HasKey("char_name");
    public static string DisplayName => string.IsNullOrWhiteSpace(Name) ? "Lanternling" : Name;

    static bool loaded;

    public static void Load()
    {
        if (loaded) return;
        loaded = true;
        Name = PlayerPrefs.GetString("char_name", "");
        ColorIndex = PlayerPrefs.GetInt("char_color", 0);
        HatIndex = PlayerPrefs.GetInt("char_hat", 1);
        EyesIndex = PlayerPrefs.GetInt("char_eyes", 0);
        ClassIndex = PlayerPrefs.GetInt("char_class", 0);
    }

    public static void Save()
    {
        PlayerPrefs.SetString("char_name", Name);
        PlayerPrefs.SetInt("char_color", ColorIndex);
        PlayerPrefs.SetInt("char_hat", HatIndex);
        PlayerPrefs.SetInt("char_eyes", EyesIndex);
        PlayerPrefs.SetInt("char_class", ClassIndex);
        PlayerPrefs.Save();
    }
}
