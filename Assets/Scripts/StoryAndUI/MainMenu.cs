using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// The home screen. Pages: Main, Endless options, Character creator, How to Play, Settings.
// All the UI is built in code (see UIKit). The 2D world behind it is a live preview.
public class MainMenu : MonoBehaviour
{
    [Header("Live Preview")]
    [SerializeField] private SpriteRenderer previewGround;
    [SerializeField] private SpriteRenderer[] previewDecor;
    [SerializeField] private SpriteRenderer[] previewGlows;
    [SerializeField] private Light2D previewGlobalLight;
    [SerializeField] private Light2D previewLantern;
    [SerializeField] private CharacterLook hero;   // the player's Lanternling, shown on the right

    private Transform root;
    private GameObject pageMain, pageEndless, pageCharacter, pageHowTo, pageSettings;
    private readonly Button[] themeButtons = new Button[3];
    private readonly Button[] darknessButtons = new Button[3];
    private readonly Button[] paceButtons = new Button[3];
    private readonly Button[] colorButtons = new Button[8];
    private readonly Button[] hatButtons = new Button[7];
    private readonly Button[] eyeButtons = new Button[4];
    private readonly Button[] classButtons = new Button[3];
    private Text classDescription;
    private InputField nameField;
    private Text bestTimeText;
    private Text playingAs;

    void Start()
    {
        Time.timeScale = 1f;
        CharacterData.Load();
        SettingsData.Load();
        Sfx.StartAmbience();   // music from the very first screen

        Canvas canvas = UIKit.MakeCanvas("MenuCanvas", 0);
        root = canvas.transform;

        BuildMain();
        BuildEndless();
        BuildCharacter();
        BuildHowTo();
        BuildSettings();
        ShowPage(pageMain);
        RefreshPreview();
        RefreshCharacter();
    }

    void Update()
    {
        if (previewLantern != null)
        {
            float n = Mathf.PerlinNoise(Time.time * 5f, 0f);
            previewLantern.pointLightOuterRadius = 6f + n * 0.6f;
        }
        bool typing = nameField != null && nameField.isFocused;
        if (Input.GetKeyDown(KeyCode.Escape) && !pageMain.activeSelf && !typing) GoHome();
    }

    // ───────────────────────── pages ─────────────────────────

    GameObject NewPage(string name)
    {
        return UIKit.Stretch(UIKit.NewRect(name, root)).gameObject;
    }

    void GoHome()
    {
        CharacterData.Save();
        SettingsData.Save();
        ShowPage(pageMain);
    }

    void ShowPage(GameObject page)
    {
        pageMain.SetActive(page == pageMain);
        pageEndless.SetActive(page == pageEndless);
        pageCharacter.SetActive(page == pageCharacter);
        pageHowTo.SetActive(page == pageHowTo);
        pageSettings.SetActive(page == pageSettings);

        // The hero: smaller and to the right normally, big in the Character creator
        if (hero != null)
        {
            bool big = page == pageCharacter;
            hero.transform.localPosition = big ? new Vector3(5f, -0.2f, 0) : new Vector3(5.5f, -2.2f, 0);
            hero.transform.localScale = Vector3.one * (big ? 3.4f : 1.4f);
        }

        if (page == pageMain)
        {
            playingAs.text = "Playing as  " + CharacterData.DisplayName;
            float best = SettingsData.BestEndlessTime;
            bestTimeText.text = best > 0 ? "Best Endless survival:  " + FormatTime(best) : "";
        }
    }

    static string FormatTime(float s)
    {
        int t = Mathf.FloorToInt(s);
        return (t / 60).ToString("00") + ":" + (t % 60).ToString("00");
    }

    void AddBack(GameObject page)
    {
        UIKit.Button(page.transform, "<  Back", 32, new Vector2(0, 0), new Vector2(60, 40), new Vector2(220, 64), GoHome);
    }

    void BuildMain()
    {
        pageMain = NewPage("Main");
        Transform t = pageMain.transform;
        Vector2 left = new Vector2(0, 0.5f);
        UIKit.Label(t, "LAST LANTERN", 120, UIKit.Gold, TextAnchor.MiddleLeft, left, new Vector2(110, 360), new Vector2(1200, 150));
        UIKit.Label(t, "The world is dark. Your light is your life.", 34, new Color(1, 1, 1, 0.8f),
                    TextAnchor.MiddleLeft, left, new Vector2(115, 270), new Vector2(1200, 50));
        playingAs = UIKit.Label(t, "", 30, UIKit.Gold, TextAnchor.MiddleLeft, left, new Vector2(115, 205), new Vector2(900, 40));

        var story = UIKit.Button(t, "STORY MODE", 44, left, new Vector2(115, 100), new Vector2(560, 90), () =>
        {
            CharacterData.Save();
            GameSettings.StartStory();
            SceneManager.LoadScene("Game");
        });
        story.image.color = new Color(1f, 0.6f, 0.2f, 0.95f);
        UIKit.Button(t, "Endless Mode", 34, left, new Vector2(115, -5), new Vector2(560, 70), () => ShowPage(pageEndless));
        UIKit.Button(t, "Customize Character", 34, left, new Vector2(115, -90), new Vector2(560, 70), () => ShowPage(pageCharacter));
        UIKit.Button(t, "How to Play", 34, left, new Vector2(115, -175), new Vector2(270, 70), () => ShowPage(pageHowTo));
        UIKit.Button(t, "Settings", 34, left, new Vector2(405, -175), new Vector2(270, 70), () => ShowPage(pageSettings));
        UIKit.Button(t, "Quit", 30, left, new Vector2(115, -260), new Vector2(270, 60), Application.Quit);

        bestTimeText = UIKit.Label(t, "", 26, new Color(1, 1, 1, 0.6f), TextAnchor.MiddleLeft, left, new Vector2(115, -330), new Vector2(900, 40));
        UIKit.Label(t, "New here?  Open  How to Play  first.      WASD move    SPACE dash    E talk    ESC pause", 24,
                    new Color(1, 1, 1, 0.5f), TextAnchor.LowerLeft, new Vector2(0, 0), new Vector2(115, 30), new Vector2(1500, 40));
    }

    void BuildEndless()
    {
        pageEndless = NewPage("Endless");
        Transform t = pageEndless.transform;
        Vector2 left = new Vector2(0, 0.5f);
        UIKit.Label(t, "ENDLESS MODE", 80, UIKit.Gold, TextAnchor.MiddleLeft, left, new Vector2(110, 330), new Vector2(1200, 110));
        UIKit.Label(t, "No missions. Survive as long as you can. Your best time is saved.", 30, new Color(1, 1, 1, 0.8f),
                    TextAnchor.MiddleLeft, left, new Vector2(115, 250), new Vector2(1300, 50));

        UIKit.Label(t, "WORLD THEME", 28, new Color(1, 1, 1, 0.7f), TextAnchor.MiddleLeft, left, new Vector2(115, 160), new Vector2(600, 40));
        string[] themes = { "Forest", "Snow", "Crimson" };
        for (int i = 0; i < 3; i++)
        {
            WorldTheme theme = (WorldTheme)i;
            themeButtons[i] = UIKit.Button(t, themes[i], 32, left, new Vector2(115 + i * 230, 95), new Vector2(210, 70),
                                           () => { GameSettings.EndlessTheme = theme; RefreshPreview(); });
        }
        UIKit.Label(t, "DARKNESS", 28, new Color(1, 1, 1, 0.7f), TextAnchor.MiddleLeft, left, new Vector2(115, 10), new Vector2(600, 40));
        string[] darks = { "Dim", "Dark", "Pitch Black" };
        for (int i = 0; i < 3; i++)
        {
            DarknessLevel level = (DarknessLevel)i;
            darknessButtons[i] = UIKit.Button(t, darks[i], 32, left, new Vector2(115 + i * 230, -55), new Vector2(210, 70),
                                              () => { GameSettings.EndlessDarkness = level; RefreshPreview(); });
        }
        UIKit.Label(t, "ENEMY PACE", 28, new Color(1, 1, 1, 0.7f), TextAnchor.MiddleLeft, left, new Vector2(115, -130), new Vector2(600, 40));
        string[] paces = { "Relaxed", "Normal", "Fierce" };
        for (int i = 0; i < 3; i++)
        {
            int pace = i;
            paceButtons[i] = UIKit.Button(t, paces[i], 32, left, new Vector2(115 + i * 230, -195), new Vector2(210, 70),
                                          () => { GameSettings.EndlessPace = pace; RefreshPreview(); });
        }
        var play = UIKit.Button(t, "PLAY", 48, left, new Vector2(115, -330), new Vector2(670, 100), () =>
        {
            CharacterData.Save();
            GameSettings.StartEndless();
            SceneManager.LoadScene("Game");
        });
        play.image.color = new Color(1f, 0.6f, 0.2f, 0.95f);
        AddBack(pageEndless);
    }

    void BuildCharacter()
    {
        pageCharacter = NewPage("Character");
        Transform t = pageCharacter.transform;
        Vector2 tl = new Vector2(0, 1);
        UIKit.Label(t, "YOUR LANTERNLING", 64, UIKit.Gold, TextAnchor.MiddleLeft, tl, new Vector2(80, -30), new Vector2(1000, 90));

        // Name
        UIKit.Label(t, "NAME", 26, new Color(1, 1, 1, 0.7f), TextAnchor.MiddleLeft, tl, new Vector2(85, -135), new Vector2(300, 36));
        var fieldBg = UIKit.Panel(t, "NameField", new Color(0, 0, 0, 0.6f), tl, new Vector2(85, -175), new Vector2(520, 64));
        fieldBg.gameObject.AddComponent<Outline>().effectColor = new Color(1f, 0.75f, 0.35f, 0.5f);
        Text input = UIKit.Label(fieldBg.transform, "", 32, Color.white, TextAnchor.MiddleLeft, new Vector2(0, 0.5f), new Vector2(16, 0), new Vector2(490, 60));
        input.horizontalOverflow = HorizontalWrapMode.Overflow;
        Text hint = UIKit.Label(fieldBg.transform, "Type a name...", 32, new Color(1, 1, 1, 0.35f), TextAnchor.MiddleLeft, new Vector2(0, 0.5f), new Vector2(16, 0), new Vector2(490, 60));
        nameField = fieldBg.gameObject.AddComponent<InputField>();
        nameField.textComponent = input;
        nameField.placeholder = hint;
        nameField.characterLimit = 12;
        nameField.text = CharacterData.Name;
        nameField.onValueChanged.AddListener(v => CharacterData.Name = v.Trim());

        // Colour swatches
        UIKit.Label(t, "COLOUR", 26, new Color(1, 1, 1, 0.7f), TextAnchor.MiddleLeft, tl, new Vector2(85, -265), new Vector2(300, 36));
        for (int i = 0; i < 8; i++)
        {
            int idx = i;
            colorButtons[i] = UIKit.Button(t, "", 20, tl, new Vector2(85 + i * 68, -305), new Vector2(60, 60),
                                           () => { CharacterData.ColorIndex = idx; RefreshCharacter(); });
            colorButtons[i].GetComponent<Image>().color = CharacterData.Colors[i];
            colorButtons[i].GetComponent<Outline>().effectDistance = new Vector2(3, -3);
        }

        // Hats / eyes
        UIKit.Label(t, "HAT", 26, new Color(1, 1, 1, 0.7f), TextAnchor.MiddleLeft, tl, new Vector2(85, -395), new Vector2(300, 36));
        for (int i = 0; i < 7; i++)
        {
            int idx = i;
            hatButtons[i] = UIKit.Button(t, CharacterData.HatNames[i], 22, tl, new Vector2(85 + i * 106, -435), new Vector2(98, 56),
                                         () => { CharacterData.HatIndex = idx; RefreshCharacter(); });
        }
        UIKit.Label(t, "EYES", 26, new Color(1, 1, 1, 0.7f), TextAnchor.MiddleLeft, tl, new Vector2(85, -510), new Vector2(300, 36));
        for (int i = 0; i < 4; i++)
        {
            int idx = i;
            eyeButtons[i] = UIKit.Button(t, CharacterData.EyeNames[i], 24, tl, new Vector2(85 + i * 140, -550), new Vector2(130, 56),
                                         () => { CharacterData.EyesIndex = idx; RefreshCharacter(); });
        }

        // Class
        UIKit.Label(t, "CLASS  (a small perk for the whole game)", 26, new Color(1, 1, 1, 0.7f), TextAnchor.MiddleLeft, tl, new Vector2(85, -625), new Vector2(800, 36));
        for (int i = 0; i < 3; i++)
        {
            int idx = i;
            classButtons[i] = UIKit.Button(t, CharacterData.ClassNames[i], 28, tl, new Vector2(85 + i * 190, -665), new Vector2(180, 60),
                                           () => { CharacterData.ClassIndex = idx; RefreshCharacter(); });
        }
        classDescription = UIKit.Label(t, "", 26, new Color(1, 1, 1, 0.85f), TextAnchor.UpperLeft, tl, new Vector2(85, -740), new Vector2(700, 90));

        var done = UIKit.Button(t, "DONE", 40, new Vector2(0, 0), new Vector2(85, 40), new Vector2(300, 80), GoHome);
        done.image.color = new Color(1f, 0.6f, 0.2f, 0.95f);
    }

    void BuildHowTo()
    {
        pageHowTo = NewPage("HowTo");
        Transform t = pageHowTo.transform;
        var c = new Vector2(0.5f, 0.5f);
        UIKit.Panel(t, "Dim", new Color(0, 0, 0, 0.78f), c, Vector2.zero, new Vector2(1560, 940));
        UIKit.Label(t, "HOW TO PLAY", 64, UIKit.Gold, TextAnchor.MiddleCenter, c, new Vector2(0, 410), new Vector2(1400, 90));
        string text =
            "<color=#FFC759><b>THE STORY</b></color>\nA Long Night has fallen. Your lantern's light is your life. Finish the missions before the darkness wins.\n\n" +
            "<color=#FFC759><b>CONTROLS</b></color>\n" +
            "W A S D  -  walk          SPACE  -  dash (you can't be hurt while dashing)          E  -  talk / hold to light a beacon          Q  -  Lantern Burst (10 fuel)          ESC  -  pause\n\n" +
            "COMBAT TIME (1v1 duels):   A / D  move     J  punch     K  kick     L  push (blocks an attack)     SPACE  dodge\n\n" +
            "<color=#FFC759><b>YOUR LANTERN</b></color>\n" +
            "The orange bar is your lantern fuel. It slowly burns down, and Shades hurt it when they touch you.\n" +
            "Your lantern fires sparks at nearby Shades by itself - you just move!\n" +
            "Shades drop glowing EMBERS. Walk over them to refuel and gain XP.  Stand by the Bonfire to refuel - Shades can't enter its light.\n\n" +
            "<color=#FFC759><b>MISSIONS</b></color>\n" +
            "The list on the right shows what to do, and a golden arrow points the way.\n" +
            "Banish Shades  -  Gather firewood  -  Relight the Beacon (hold E)  -  Rescue a wanderer (talk, then lead them to the fire).\n" +
            "Finish them all before the night timer runs out. Night 3 ends with a boss!\n\n" +
            "<color=#FFC759><b>LEVEL UP</b></color>\n" +
            "Collect enough XP and pick 1 of 3 upgrades. Your upgrades carry over from night to night.";
        var body = UIKit.Label(t, text, 29, Color.white, TextAnchor.UpperLeft, new Vector2(0.5f, 1f), new Vector2(-720, -170), new Vector2(1440, 760));
        body.supportRichText = true;
        body.rectTransform.pivot = new Vector2(0f, 1f);
        body.rectTransform.anchoredPosition = new Vector2(-720, -170);
        AddBack(pageHowTo);
    }

    void BuildSettings()
    {
        pageSettings = NewPage("Settings");
        Transform t = pageSettings.transform;
        var c = new Vector2(0.5f, 0.5f);
        UIKit.Panel(t, "Dim", new Color(0, 0, 0, 0.78f), c, Vector2.zero, new Vector2(1100, 760));
        UIKit.Label(t, "SETTINGS", 64, UIKit.Gold, TextAnchor.MiddleCenter, c, new Vector2(0, 290), new Vector2(1000, 90));

        MakeVolumeRow(t, "Music volume", 160, SettingsData.MusicVolume, v => { SettingsData.MusicVolume = v; Sfx.RefreshVolume(); });
        MakeVolumeRow(t, "Sound effects", 40, SettingsData.SfxVolume, v => SettingsData.SfxVolume = v);

        Button shake = null, full = null;
        shake = UIKit.Button(t, "", 32, c, new Vector2(0, -90), new Vector2(560, 70), () =>
        {
            SettingsData.ScreenShake = !SettingsData.ScreenShake;
            UIKit.SetButtonLabel(shake, "Screen shake:  " + (SettingsData.ScreenShake ? "ON" : "OFF"));
        });
        full = UIKit.Button(t, "", 32, c, new Vector2(0, -180), new Vector2(560, 70), () =>
        {
            SettingsData.Fullscreen = !SettingsData.Fullscreen;
            UIKit.SetButtonLabel(full, "Fullscreen:  " + (SettingsData.Fullscreen ? "ON" : "OFF"));
        });
        UIKit.SetButtonLabel(shake, "Screen shake:  " + (SettingsData.ScreenShake ? "ON" : "OFF"));
        UIKit.SetButtonLabel(full, "Fullscreen:  " + (SettingsData.Fullscreen ? "ON" : "OFF"));
        UIKit.Label(t, "(Music and sound effects are coming soon)", 24, new Color(1, 1, 1, 0.4f), TextAnchor.MiddleCenter, c, new Vector2(0, -250), new Vector2(900, 40));

        var back = UIKit.Button(t, "< Back", 34, c, new Vector2(0, -320), new Vector2(300, 70), GoHome);
        back.image.color = new Color(1f, 0.6f, 0.2f, 0.95f);
    }

    void MakeVolumeRow(Transform parent, string label, float y, float value, UnityEngine.Events.UnityAction<float> onChange)
    {
        var c = new Vector2(0.5f, 0.5f);
        UIKit.Label(parent, label, 32, Color.white, TextAnchor.MiddleLeft, c, new Vector2(-480, y + 25), new Vector2(380, 50));
        var bg = UIKit.Panel(parent, "Slider", new Color(0, 0, 0, 0.7f), c, new Vector2(60, y), new Vector2(560, 30));
        bg.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        var fillArea = UIKit.Stretch(UIKit.NewRect("Fill Area", bg.transform));
        var fill = UIKit.Panel(fillArea, "Fill", UIKit.Selected, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        UIKit.Stretch(fill.rectTransform);
        var handleArea = UIKit.Stretch(UIKit.NewRect("Handle Area", bg.transform));
        var handle = UIKit.Panel(handleArea, "Handle", Color.white, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(24, 50));
        handle.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        var slider = bg.gameObject.AddComponent<Slider>();
        slider.fillRect = fill.rectTransform;
        slider.handleRect = handle.rectTransform;
        slider.targetGraphic = handle;
        slider.minValue = 0; slider.maxValue = 1;
        slider.value = value;
        slider.onValueChanged.AddListener(onChange);
    }

    // ───────────────────────── refresh ─────────────────────────

    // Selected buttons turn orange with dark text
    static void Mark(Button b, bool selected)
    {
        b.image.color = selected ? UIKit.Selected : UIKit.ButtonDark;
        b.GetComponentInChildren<Text>().color = selected ? new Color(0.1f, 0.06f, 0.02f) : Color.white;
    }

    void RefreshCharacter()
    {
        for (int i = 0; i < 8; i++) colorButtons[i].GetComponent<Outline>().effectColor = i == CharacterData.ColorIndex ? Color.white : new Color(0, 0, 0, 0.5f);
        for (int i = 0; i < 7; i++) Mark(hatButtons[i], i == CharacterData.HatIndex);
        for (int i = 0; i < 4; i++) Mark(eyeButtons[i], i == CharacterData.EyesIndex);
        for (int i = 0; i < 3; i++) Mark(classButtons[i], i == CharacterData.ClassIndex);
        classDescription.text = CharacterData.ClassDescriptions[CharacterData.ClassIndex];
        if (hero != null) hero.Build();
    }

    void RefreshPreview()
    {
        for (int i = 0; i < 3; i++)
        {
            Mark(themeButtons[i], (int)GameSettings.EndlessTheme == i);
            Mark(darknessButtons[i], (int)GameSettings.EndlessDarkness == i);
            Mark(paceButtons[i], GameSettings.EndlessPace == i);
        }

        GameSettings.ThemeColors colors = GameSettings.GetColors(GameSettings.EndlessTheme);
        if (previewGround != null) previewGround.color = colors.floor;
        foreach (SpriteRenderer d in previewDecor) d.color = colors.decor;
        foreach (SpriteRenderer g in previewGlows) g.color = colors.glow;
        if (previewGlobalLight != null)
        {
            previewGlobalLight.color = colors.ambient;
            previewGlobalLight.intensity = GameSettings.EndlessBrightness;
        }
        if (previewLantern != null) previewLantern.color = colors.lantern;
    }
}
