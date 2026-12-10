using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

// EDITOR TOOL (not part of the game itself).
// Menu: "Last Lantern > Build Everything" — sets up prefabs, the Game scene and the Main Menu scene
// automatically, instead of doing hundreds of clicks by hand. Safe to run again: it rebuilds what it made.
public static class LastLanternBuilder
{
    const string ArtFolder = "Assets/Art";
    const string PrefabFolder = "Assets/Prefabs";
    const string SpritePkg = "Packages/com.unity.2d.sprite/Editor/ObjectMenuCreation/DefaultAssets/Textures/v2/";
    const string MatPkg = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/";

    static Sprite circle, square, triangle, capsule, glow;
    static Sprite treeArt, rockArt, mushroomArt, logArt, cobbleArt, shadeArt;
    static Material lit, unlit;
    static Font font;

    // Colours used across the UI
    static readonly Color Gold = new Color(1f, 0.78f, 0.35f);
    static readonly Color PanelDark = new Color(0.05f, 0.05f, 0.09f, 0.88f);
    static readonly Color ButtonDark = new Color(0.15f, 0.15f, 0.2f, 0.9f);

    [MenuItem("Last Lantern/Build Everything")]
    public static void BuildAll()
    {
        LoadArt();
        BuildPrefabs();
        BuildGameScene();
        BuildMenuScene();

        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene("Assets/Scenes/MainMenu.unity", true),
            new EditorBuildSettingsScene("Assets/Scenes/Game.unity", true)
        };
        AssetDatabase.SaveAssets();
        Debug.Log("[LastLantern] Build Everything finished.");
    }

    // ───────────────────────────── ART ─────────────────────────────

    static void LoadArt()
    {
        if (!AssetDatabase.IsValidFolder(ArtFolder)) AssetDatabase.CreateFolder("Assets", "Art");

        circle = CopySprite("Circle");
        square = CopySprite("Square");
        triangle = CopySprite("Triangle");
        capsule = CopySprite("Capsule");
        treeArt = LoadArt("Tree"); rockArt = LoadArt("Rock"); mushroomArt = LoadArt("Mushroom");
        logArt = LoadArt("Log"); cobbleArt = LoadArt("Cobble"); shadeArt = LoadArt("Shade");
        glow = MakeGlowSprite();

        lit = AssetDatabase.LoadAssetAtPath<Material>(MatPkg + "Sprite-Lit-Default.mat");
        unlit = AssetDatabase.LoadAssetAtPath<Material>(MatPkg + "Sprite-Unlit-Default.mat");
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
    }

    // Our own drawn sprites (made by Tools/make_art.py): make sure they import as Sprites
    static Sprite LoadArt(string name)
    {
        string path = ArtFolder + "/" + name + ".png";
        AssetDatabase.ImportAsset(path);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        if (imp.textureType != TextureImporterType.Sprite || imp.spritePixelsPerUnit != 256f)
        {
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = 256f;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = false;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static Sprite CopySprite(string name)
    {
        string dest = ArtFolder + "/" + name + ".png";
        if (!File.Exists(dest)) AssetDatabase.CopyAsset(SpritePkg + name + ".png", dest);
        return AssetDatabase.LoadAssetAtPath<Sprite>(dest);
    }

    // A soft round glow (white in the middle, fading to transparent)
    static Sprite MakeGlowSprite()
    {
        string path = ArtFolder + "/Glow.png";
        if (!File.Exists(path))
        {
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(size / 2f - 0.5f, size / 2f - 0.5f)) / (size / 2f);
                    float a = Mathf.Clamp01(1f - d);
                    tex.SetPixel(x, y, new Color(1, 1, 1, a * a));
                }
            File.WriteAllBytes(path, tex.EncodeToPNG());
            AssetDatabase.ImportAsset(path);
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsPerUnit = size;
            ti.alphaIsTransparency = true;
            ti.mipmapEnabled = false;
            ti.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    // ─────────────────────────── PREFABS ───────────────────────────

    static GameObject emberPrefab, burstPrefab;
    static Wanderer wandererPrefab;

    // An Animator + AnimationClip + AnimatorController: the "!" over a wanderer's head bobs up and down
    static void AddMarkerAnimator(GameObject marker)
    {
        if (!AssetDatabase.IsValidFolder("Assets/Animation")) AssetDatabase.CreateFolder("Assets", "Animation");
        AssetDatabase.DeleteAsset("Assets/Animation/QuestMarkerBob.anim");
        AssetDatabase.DeleteAsset("Assets/Animation/QuestMarker.controller");

        var clip = new AnimationClip { name = "QuestMarkerBob", frameRate = 30 };
        float y = marker.transform.localPosition.y;
        clip.SetCurve("", typeof(Transform), "localPosition.y",
            new AnimationCurve(new Keyframe(0f, y), new Keyframe(0.6f, y + 0.18f), new Keyframe(1.2f, y)));
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        AssetDatabase.CreateAsset(clip, "Assets/Animation/QuestMarkerBob.anim");

        var controller = UnityEditor.Animations.AnimatorController.CreateAnimatorControllerAtPathWithClip(
            "Assets/Animation/QuestMarker.controller", clip);
        marker.AddComponent<Animator>().runtimeAnimatorController = controller;
    }

    // ScriptableObject assets: the three wanderers as data files
    static WandererData[] BuildWandererData()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Data")) AssetDatabase.CreateFolder("Assets", "Data");
        var list = new System.Collections.Generic.List<WandererData>();
        void Make(string file, string name, string[] lines, int color, int hat, int eyes, float dist, AllyGift gift, string desc)
        {
            string path = "Assets/Data/" + file + ".asset";
            AssetDatabase.DeleteAsset(path);
            var d = ScriptableObject.CreateInstance<WandererData>();
            d.displayName = name; d.storyLines = lines; d.colorIndex = color; d.hatIndex = hat; d.eyesIndex = eyes;
            d.distanceFromFire = dist; d.gift = gift; d.giftDescription = desc;
            AssetDatabase.CreateAsset(d, path);
            list.Add(d);
        }
        Make("Wanderer_Mira", "Mira", new[] {
            "Is... is that a light? I thought I'd never see one again.",
            "My lantern died hours ago. The Shades have been circling me.",
            "Please, take me back to the fire!" }, 3, 5, 2, 22f, AllyGift.Warmth, "Mira's warmth: your lantern burns 25% slower");
        Make("Wanderer_Tobin", "Old Tobin", new[] {
            "Hah! A lantern-bearer. The Keeper still sends you young ones out, eh?",
            "These old legs can still walk. Lead on, and keep that light burning." }, 6, 2, 0, 32f, AllyGift.Shelter, "Tobin's shelter: the safe zone around the fire is bigger");
        Make("Wanderer_Pip", "Little Pip", new[] {
            "*sniff* I followed a glowing mushroom and got lost...",
            "You won't let the shadows get me, right? Promise?" }, 1, 1, 1, 38f, AllyGift.Lucky, "Pip's luck: every ember refuels more");
        return list.ToArray();
    }

    // The campfire's stone floor, painted with a Tilemap (shows the size of the safe zone)
    static void BuildCamp()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Data")) AssetDatabase.CreateFolder("Assets", "Data");
        AssetDatabase.DeleteAsset("Assets/Data/CobbleTile.asset");
        var tile = ScriptableObject.CreateInstance<UnityEngine.Tilemaps.Tile>();
        tile.sprite = cobbleArt;
        tile.flags = UnityEngine.Tilemaps.TileFlags.None;
        AssetDatabase.CreateAsset(tile, "Assets/Data/CobbleTile.asset");

        var gridObj = new GameObject("CampGrid");
        gridObj.AddComponent<Grid>();
        gridObj.transform.position = new Vector3(-0.5f, -0.5f, 0);   // so tiles are centred on whole numbers
        var tmObj = new GameObject("CampTilemap");
        tmObj.transform.SetParent(gridObj.transform, false);
        var tm = tmObj.AddComponent<UnityEngine.Tilemaps.Tilemap>();
        var r = tmObj.AddComponent<UnityEngine.Tilemaps.TilemapRenderer>();
        r.sharedMaterial = lit;
        r.sortingOrder = -5;

        var rng = new System.Random(5);
        for (int x = -6; x <= 6; x++)
            for (int y = -6; y <= 6; y++)
            {
                float d = Mathf.Sqrt(x * x + y * y);
                if (d > 5.2f) continue;
                var cell = new Vector3Int(x, y, 0);
                tm.SetTile(cell, tile);
                float v = 0.55f + (float)rng.NextDouble() * 0.2f - (d > 4.2f ? 0.1f : 0f);
                tm.SetColor(cell, new Color(v, v * 0.95f, v * 0.9f));
            }
    }

    static void BuildPrefabs()
    {
        // Ember: glowing pickup
        var ember = new GameObject("Ember");
        ember.transform.localScale = Vector3.one * 0.7f;
        Sprite(ember, glow, unlit, new Color(1f, 0.55f, 0.15f), 2);
        Child(ember, "Core", circle, unlit, new Color(1f, 0.95f, 0.7f), 3, Vector2.zero, 0.25f);
        AddPointLight(ember, new Color(1f, 0.6f, 0.2f), 0.7f, 1.4f);
        ember.AddComponent<Ember>();
        emberPrefab = SavePrefab(ember, "Ember");

        // DeathBurst: particle explosion when a Shade dies
        burstPrefab = SavePrefab(MakeParticles("DeathBurst", false), "DeathBurst");

        // Wanderer: a lost NPC carrying a small blue candle
        var w = new GameObject("Wanderer");
        w.transform.localScale = Vector3.one * 0.75f;
        var wsr = w.AddComponent<SpriteRenderer>();   // empty: the Lanternling look draws the body
        AddLook(w, false, 6, 1, 0, 1);
        var candle = Child(w, "Candle", glow, unlit, new Color(0.5f, 0.8f, 1f), 2, new Vector2(0.45f, 0.1f), 0.5f);
        AddPointLight(candle, new Color(0.5f, 0.75f, 1f), 1f, 3f);
        var marker = Child(w, "QuestMarker", square, unlit, Gold, 5, new Vector2(0, 1.1f), 0.3f);
        marker.transform.rotation = Quaternion.Euler(0, 0, 45);
        AddMarkerAnimator(marker);
        w.AddComponent<NPCDialogue>();
        var wanderer = w.AddComponent<Wanderer>();
        SetRef(wanderer, "questMarker", marker);
        wandererPrefab = SavePrefab(w, "Wanderer").GetComponent<Wanderer>();

        // Enemy ("Shade"): dark body + glowing red eyes, drops embers
        EditPrefab("Enemy", root =>
        {
            root.tag = "Enemy";   // weapons only hit objects tagged "Enemy"
            RemoveChildren(root, "Eye");
            var sr = root.GetComponent<SpriteRenderer>();
            sr.sprite = shadeArt;
            sr.color = new Color(0.4f, 0.26f, 0.6f);
            Child(root, "Eye", circle, unlit, new Color(1f, 0.25f, 0.2f), 1, new Vector2(-0.17f, 0.1f), 0.16f);
            Child(root, "Eye", circle, unlit, new Color(1f, 0.25f, 0.2f), 1, new Vector2(0.17f, 0.1f), 0.16f);
            var health = root.GetComponent<EnemyHealth>();
            SetRef(health, "emberPrefab", emberPrefab);
            SetRef(health, "deathBurstPrefab", burstPrefab);
        });

        // Projectile ("Spark Bolt"): glowing and lights up the dark as it flies
        EditPrefab("Projectile", root =>
        {
            var sr = root.GetComponent<SpriteRenderer>();
            sr.sprite = glow;
            sr.sharedMaterial = unlit;
            sr.color = new Color(1f, 0.9f, 0.5f);
            root.transform.localScale = Vector3.one * 0.5f;
            if (root.GetComponent<Light2D>() == null) AddPointLight(root, new Color(1f, 0.8f, 0.4f), 0.8f, 1.6f);
        });

        // FloorChunk: themed colours + decorations
        EditPrefab("FloorChunk", root =>
        {
            foreach (var sr in root.GetComponentsInChildren<SpriteRenderer>()) sr.sprite = square;
            var decor = GetOrAdd<FloorChunkDecor>(root);
            SetRef(decor, "treeSprite", treeArt);
            SetRef(decor, "rockSprite", rockArt);
            SetRef(decor, "glowSprite", mushroomArt);
            SetRef(decor, "unlitMaterial", unlit);
        });
    }

    static GameObject MakeParticles(string name, bool looping)
    {
        var go = new GameObject(name);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.loop = looping;
        main.duration = looping ? 2f : 0.5f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.gravityModifier = 0f;

        var emission = ps.emission;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;

        if (looping)   // Bonfire sparks: float upwards
        {
            main.startLifetime = new ParticleSystem.MinMaxCurve(1f, 2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.18f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.8f, 0.3f), new Color(1f, 0.4f, 0.1f));
            emission.rateOverTime = 10f;
            shape.radius = 0.4f;
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-0.3f, 0.3f);
            vel.y = new ParticleSystem.MinMaxCurve(1f, 2f);
            vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
        }
        else           // Death burst: quick explosion
        {
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.3f, 0.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.2f, 0.45f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.7f, 0.35f, 1f), new Color(1f, 0.55f, 0.2f));
            main.stopAction = ParticleSystemStopAction.Destroy;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 18) });
            shape.radius = 0.2f;
        }

        var col = ps.colorOverLifetime;
        col.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                     new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) });
        col.color = grad;

        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1, 1, 0));

        var sheet = ps.textureSheetAnimation;
        sheet.enabled = true;
        sheet.mode = ParticleSystemAnimationMode.Sprites;
        if (sheet.spriteCount > 0) sheet.SetSprite(0, glow); else sheet.AddSprite(glow);

        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = unlit;
        r.sortingOrder = 4;
        return go;
    }

    // ────────────────────────── GAME SCENE ──────────────────────────

    static void BuildGameScene()
    {
        const string gamePath = "Assets/Scenes/Game.unity";
        if (!File.Exists(gamePath)) AssetDatabase.MoveAsset("Assets/Scenes/SampleScene.unity", gamePath);
        var scene = EditorSceneManager.OpenScene(gamePath);

        foreach (string n in new[] { "Bonfire", "Keeper", "GameManager", "GuideArrow", "Canvas", "Enemy", "CampGrid" })
            DestroyAll(n);

        // Camera: pure black behind everything
        var cam = Camera.main;
        cam.backgroundColor = Color.black;

        // Player: a warm lantern-bearer
        var player = GameObject.FindGameObjectWithTag("Player");
        player.transform.position = new Vector3(0, -2.5f, 0);
        var psr = player.GetComponent<SpriteRenderer>();
        psr.sprite = null;                 // CharacterLook draws the body; this renderer only carries the hit-blink alpha
        psr.color = Color.white;
        AddLook(player, true, 0, 1, 0, 1);
        RemoveChildren(player, "LanternSprite");
        Child(player, "LanternSprite", glow, unlit, new Color(1f, 0.7f, 0.3f), 2, new Vector2(0.45f, -0.1f), 0.45f);

        var lantern = GetOrAdd<LanternLight>(player);
        GetOrAdd<PlayerLevel>(player);
        var flare = player.GetComponent<AreaPulseWeapon>();
        SetRef(flare, "pulseMaterial", unlit);
        var so = new SerializedObject(flare);
        so.FindProperty("pulseColor").colorValue = new Color(1f, 0.75f, 0.35f, 0.75f);
        so.ApplyModifiedPropertiesWithoutUndo();

        BuildCamp();

        // Guide arrow
        var arrow = new GameObject("GuideArrow");
        Sprite(arrow, triangle, unlit, new Color(1f, 0.85f, 0.4f, 0.9f), 10);
        var guide = arrow.AddComponent<GuideArrow>();
        SetRef(guide, "player", player.transform);

        // Bonfire
        var fire = new GameObject("Bonfire");
        var warmth = Child(fire, "GroundGlow", glow, unlit, new Color(1f, 0.5f, 0.2f, 0.12f), -6, Vector2.zero, 11f);
        var log1 = Child(fire, "Log", square, lit, new Color(0.35f, 0.2f, 0.1f), 1, new Vector2(0, -0.2f), 1f);
        log1.transform.localScale = new Vector3(1.4f, 0.3f, 1);
        log1.transform.rotation = Quaternion.Euler(0, 0, 25);
        var log2 = Object.Instantiate(log1, fire.transform);
        log2.name = "Log";
        log2.transform.rotation = Quaternion.Euler(0, 0, -25);
        var flame = Child(fire, "Flame", glow, unlit, new Color(1f, 0.5f, 0.15f), 3, new Vector2(0, 0.35f), 1f);
        flame.transform.localScale = new Vector3(1.2f, 1.7f, 1);
        Child(flame, "FlameCore", glow, unlit, new Color(1f, 0.9f, 0.5f), 4, new Vector2(0, -0.1f), 0.5f);
        var fireLightObj = new GameObject("FireLight");
        fireLightObj.transform.SetParent(fire.transform, false);
        var fireLight = AddPointLight(fireLightObj, new Color(1f, 0.6f, 0.25f), 1.5f, 9f);
        var sparks = MakeParticles("Sparks", true);
        sparks.transform.SetParent(fire.transform, false);
        sparks.transform.localPosition = new Vector3(0, 0.4f, 0);
        var bonfire = fire.AddComponent<Bonfire>();
        SetRef(bonfire, "fireLight", fireLight);
        SetRef(bonfire, "flame", flame.transform);

        // Keeper: the quest-giver by the fire
        var keeperObj = new GameObject("Keeper");
        keeperObj.transform.position = new Vector3(2.2f, 0.6f, 0);
        keeperObj.transform.localScale = Vector3.one * 0.95f;
        AddLook(keeperObj, false, 4, 6, 2, 1);
        var keeper = keeperObj.AddComponent<NPCDialogue>();
        keeper.npcName = "The Keeper";
        keeper.lines = new[]
        {
            "Ah, you're awake. The Long Night has swallowed the world. This fire is all that's left.",
            "Three wanderers are still lost out there: Mira, Old Tobin and Little Pip.",
            "Take your lantern. Its light is your life. The Shades fear it... but it burns low fast.",
            "Defeat Shades and collect their embers to keep it burning. Then bring our people home.",
            "(WASD to move,  SPACE to dash,  E to talk.  Follow the golden arrow!)"
        };

        // UI
        var canvas = BuildGameUI(player, lantern, out GameHUD hud, out DialogueUI dialogue, out LevelUpUI levelUp,
                                 out GameObject pausePanel, out GameObject overPanel, out GameObject winPanel,
                                 out Text overStats, out Text winStats, out Button resume,
                                 out Button[] restarts, out Button[] menus);

        // Game Manager
        var gmObj = new GameObject("GameManager");
        var gm = gmObj.AddComponent<GameManager>();
        SetRef(gm, "wandererPrefab", wandererPrefab);
        SetArray(gm, "wanderers", BuildWandererData());
        SetRef(gm, "keeper", keeper);
        SetRef(gm, "pausePanel", pausePanel);
        SetRef(gm, "gameOverPanel", overPanel);
        SetRef(gm, "victoryPanel", winPanel);
        SetRef(gm, "gameOverStats", overStats);
        SetRef(gm, "victoryStats", winStats);
        SetRef(gm, "resumeButton", resume);
        SetArray(gm, "restartButtons", restarts);
        SetArray(gm, "menuButtons", menus);

        // Missions (Story Mode) and the Night 1 tutorial
        var missions = gmObj.AddComponent<MissionManager>();
        SetRef(missions, "circle", circle);
        SetRef(missions, "square", square);
        SetRef(missions, "glow", glow);
        SetRef(missions, "logSprite", logArt);
        var weather = gmObj.AddComponent<WeatherFX>();
        SetRef(weather, "particleSprite", glow);
        SetRef(weather, "unlitMaterial", unlit);
        SetRef(missions, "litMaterial", lit);
        SetRef(missions, "unlitMaterial", unlit);
        gmObj.AddComponent<TutorialGuide>();

        EditorSceneManager.SaveScene(scene, gamePath);
    }

    static GameObject BuildGameUI(GameObject player, LanternLight lantern, out GameHUD hud, out DialogueUI dialogue,
                                  out LevelUpUI levelUp, out GameObject pausePanel, out GameObject overPanel,
                                  out GameObject winPanel, out Text overStats, out Text winStats,
                                  out Button resume, out Button[] restarts, out Button[] menus)
    {
        var canvas = MakeCanvas();
        var t = canvas.transform;

        // ── HUD ──
        var hudRoot = Stretch(NewUI("HUD", t));
        hud = hudRoot.gameObject.AddComponent<GameHUD>();
        var health = player.GetComponent<PlayerHealth>();

        Label(hudRoot, "LanternLabel", "LANTERN", 24, Gold, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(40, -24), new Vector2(300, 30));
        var fuelBar = Bar(hudRoot, "LanternFuelBar", new Color(1f, 0.6f, 0.2f), new Vector2(0, 1), new Vector2(40, -58), new Vector2(420, 26));
        SetRef(health, "healthSlider", fuelBar);

        var xpBar = Bar(hudRoot, "XPBar", new Color(0.45f, 0.75f, 1f), new Vector2(0.5f, 1), new Vector2(0, -22), new Vector2(700, 14));
        var level = Label(hudRoot, "LevelText", "LV 1", 24, new Color(0.6f, 0.85f, 1f), TextAnchor.UpperCenter, new Vector2(0.5f, 1), new Vector2(0, -42), new Vector2(300, 30));
        var timer = Label(hudRoot, "TimerText", "00:00", 38, Color.white, TextAnchor.UpperCenter, new Vector2(0.5f, 1), new Vector2(0, -74), new Vector2(800, 60));
        var wanderers = Label(hudRoot, "WanderersText", "Wanderers saved  0 / 3", 30, Gold, TextAnchor.UpperRight, new Vector2(1, 1), new Vector2(-40, -24), new Vector2(500, 40));
        var kills = Label(hudRoot, "KillsText", "Shades  0", 26, new Color(0.8f, 0.7f, 1f), TextAnchor.UpperRight, new Vector2(1, 1), new Vector2(-40, -64), new Vector2(500, 36));
        var message = Label(hudRoot, "MessageText", "", 36, Gold, TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0, -170), new Vector2(1400, 50));
        var lowFuel = Label(hudRoot, "LowFuelText", "YOUR LIGHT IS FADING  -  COLLECT EMBERS!", 34, new Color(1f, 0.35f, 0.25f), TextAnchor.MiddleCenter, new Vector2(0.5f, 1), new Vector2(0, -225), new Vector2(1400, 50));
        var prompt = Label(hudRoot, "PromptText", "", 32, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0), new Vector2(0, 300), new Vector2(1000, 50));
        Label(hudRoot, "ControlsText", "WASD move   SPACE dash   E talk   ESC pause", 20, new Color(1, 1, 1, 0.45f), TextAnchor.LowerLeft, new Vector2(0, 0), new Vector2(30, 20), new Vector2(800, 30));

        SetRef(hud, "xpBar", xpBar);
        SetRef(hud, "levelText", level);
        SetRef(hud, "timerText", timer);
        SetRef(hud, "killsText", kills);
        SetRef(hud, "wanderersText", wanderers);
        SetRef(hud, "promptText", prompt);
        SetRef(hud, "messageText", message);
        SetRef(hud, "lowFuelText", lowFuel);
        SetRef(hud, "playerHealth", health);

        // ── Dialogue box ──
        var dlgRoot = Stretch(NewUI("Dialogue", t));
        dialogue = dlgRoot.gameObject.AddComponent<DialogueUI>();
        var dlgPanel = Img(dlgRoot, "Panel", PanelDark);
        Place(dlgPanel.rectTransform, new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(1300, 230));
        dlgPanel.gameObject.AddComponent<Outline>().effectColor = new Color(1f, 0.7f, 0.3f, 0.6f);
        var dlgName = Label(dlgPanel.rectTransform, "Name", "Name", 34, Gold, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(40, -22), new Vector2(800, 44));
        var dlgBody = Label(dlgPanel.rectTransform, "Body", "...", 30, Color.white, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(40, -76), new Vector2(1220, 120));
        dlgBody.horizontalOverflow = HorizontalWrapMode.Wrap;
        Label(dlgPanel.rectTransform, "Hint", "[E] continue", 22, new Color(1, 1, 1, 0.5f), TextAnchor.LowerRight, new Vector2(1, 0), new Vector2(-30, 16), new Vector2(300, 30));
        SetRef(dialogue, "panel", dlgPanel.gameObject);
        SetRef(dialogue, "nameText", dlgName);
        SetRef(dialogue, "bodyText", dlgBody);

        // ── Level Up ──
        var lvlRoot = Stretch(NewUI("LevelUp", t));
        levelUp = lvlRoot.gameObject.AddComponent<LevelUpUI>();
        var lvlPanel = Img(lvlRoot, "Panel", new Color(0, 0, 0, 0.75f));
        Stretch(lvlPanel.rectTransform);
        Label(lvlPanel.rectTransform, "Title", "LEVEL UP!", 84, Gold, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 340), new Vector2(1200, 110));
        Label(lvlPanel.rectTransform, "Subtitle", "Choose an upgrade", 32, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 260), new Vector2(1200, 50));
        var cards = new Button[3];
        var cardTitles = new Text[3];
        var cardDescs = new Text[3];
        for (int i = 0; i < 3; i++)
        {
            cards[i] = Btn(lvlPanel.rectTransform, "Card" + (i + 1), "", new Vector2(0.5f, 0.5f), new Vector2((i - 1) * 440, -40), new Vector2(390, 440));
            var cardRt = (RectTransform)cards[i].transform;
            var icon = Img(cardRt, "Icon", Gold);
            icon.sprite = glow;
            Place(icon.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -40), new Vector2(150, 150));
            cardTitles[i] = Label(cardRt, "Title", "Upgrade", 40, Gold, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, -20), new Vector2(360, 60));
            cardDescs[i] = Label(cardRt, "Description", "...", 28, Color.white, TextAnchor.UpperCenter, new Vector2(0.5f, 0.5f), new Vector2(0, -125), new Vector2(340, 140));
            cardDescs[i].horizontalOverflow = HorizontalWrapMode.Wrap;
        }
        SetRef(levelUp, "panel", lvlPanel.gameObject);
        SetArray(levelUp, "cardButtons", cards);
        SetArray(levelUp, "cardTitles", cardTitles);
        SetArray(levelUp, "cardDescriptions", cardDescs);
        SetRef(levelUp, "sparkBolt", player.GetComponent<NearestEnemyShooter>());
        SetRef(levelUp, "lanternFlare", player.GetComponent<AreaPulseWeapon>());
        SetRef(levelUp, "lantern", lantern);
        SetRef(levelUp, "playerHealth", health);
        SetRef(levelUp, "playerMovement", player.GetComponent<PlayerMovement>());

        // ── Pause / Game Over / Victory ──
        pausePanel = MakeScreen(t, "PauseScreen", new Color(0, 0, 0, 0.7f), "PAUSED", Color.white, null, out _);
        resume = Btn(pausePanel.transform, "ResumeButton", "Resume", new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(380, 80));
        var pRestart = Btn(pausePanel.transform, "RestartButton", "Restart", new Vector2(0.5f, 0.5f), new Vector2(0, -60), new Vector2(380, 80));
        var pMenu = Btn(pausePanel.transform, "MenuButton", "Main Menu", new Vector2(0.5f, 0.5f), new Vector2(0, -160), new Vector2(380, 80));

        overPanel = MakeScreen(t, "GameOverScreen", new Color(0.02f, 0, 0, 0.88f), "THE LIGHT WENT OUT", new Color(1f, 0.4f, 0.3f),
                           "The darkness has taken you...", out overStats);
        var oRestart = Btn(overPanel.transform, "RetryButton", "Try Again", new Vector2(0.5f, 0.5f), new Vector2(-210, -230), new Vector2(380, 80));
        var oMenu = Btn(overPanel.transform, "MenuButton", "Main Menu", new Vector2(0.5f, 0.5f), new Vector2(210, -230), new Vector2(380, 80));

        winPanel = MakeScreen(t, "VictoryScreen", new Color(0.08f, 0.04f, 0, 0.88f), "EVERYONE IS HOME", Gold,
                          "The fire burns brighter tonight. You are a true Lantern-Bearer.", out winStats);
        var wRestart = Btn(winPanel.transform, "PlayAgainButton", "Play Again", new Vector2(0.5f, 0.5f), new Vector2(-210, -230), new Vector2(380, 80));
        var wMenu = Btn(winPanel.transform, "MenuButton", "Main Menu", new Vector2(0.5f, 0.5f), new Vector2(210, -230), new Vector2(380, 80));

        restarts = new[] { pRestart, oRestart, wRestart };
        menus = new[] { pMenu, oMenu, wMenu };
        return canvas;
    }

    // A full-screen panel with a big title, a subtitle and a stats text
    static GameObject MakeScreen(Transform parent, string name, Color bg, string title, Color titleColor, string subtitle, out Text stats)
    {
        var panel = Img(parent, name, bg);
        Stretch(panel.rectTransform);
        Label(panel.rectTransform, "Title", title, 88, titleColor, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 300), new Vector2(1600, 120));
        if (subtitle != null)
            Label(panel.rectTransform, "Subtitle", subtitle, 32, new Color(1, 1, 1, 0.8f), TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 210), new Vector2(1600, 50));
        stats = Label(panel.rectTransform, "Stats", "", 36, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 30), new Vector2(1000, 220));
        return panel.gameObject;
    }

    // ────────────────────────── MENU SCENE ──────────────────────────

    static void BuildMenuScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Camera
        var camObj = new GameObject("Main Camera");
        camObj.tag = "MainCamera";
        var cam = camObj.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 5;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        camObj.transform.position = new Vector3(0, 0, -10);

        // Moonlight
        var globalObj = new GameObject("Global Light 2D");
        var global = globalObj.AddComponent<Light2D>();
        global.lightType = Light2D.LightType.Global;

        // Preview world (recoloured live by MainMenu when you pick a theme)
        var preview = new GameObject("Preview");
        var ground = Child(preview, "Ground", square, lit, Color.gray, -10, Vector2.zero, 1f).GetComponent<SpriteRenderer>();
        ground.transform.localScale = new Vector3(40, 24, 1);

        var rng = new System.Random(7);
        var decor = new System.Collections.Generic.List<SpriteRenderer>();
        for (int i = 0; i < 26; i++)
        {
            bool tree = rng.NextDouble() < 0.6;
            var pos = new Vector2((float)(rng.NextDouble() * 18 - 9), (float)(rng.NextDouble() * 10 - 5));
            float size = tree ? (float)(0.8 + rng.NextDouble()) : (float)(0.3 + rng.NextDouble() * 0.4);
            var d = Child(preview, tree ? "Tree" : "Rock", tree ? treeArt : rockArt, lit, Color.gray, -7, pos, size);
            decor.Add(d.GetComponent<SpriteRenderer>());
        }
        var glows = new System.Collections.Generic.List<SpriteRenderer>();
        foreach (var p in new[] { new Vector2(-6, 3), new Vector2(-2, -3.5f), new Vector2(7.5f, -3), new Vector2(1, 3.8f), new Vector2(-8, -2) })
        {
            var g = Child(preview, "Glow", glow, unlit, Color.white, -6, p, 0.6f);
            AddPointLight(g, Color.white, 0.8f, 2.2f);
            glows.Add(g.GetComponent<SpriteRenderer>());
        }

        // The hero with their lantern, and Shades lurking at the edge of the light
        var hero = new GameObject("Hero");
        hero.transform.SetParent(preview.transform, false);
        hero.transform.localPosition = new Vector3(5.5f, -2.2f, 0);
        var heroLook = AddLook(hero, true, 0, 1, 0, 1);
        Child(hero, "LanternSprite", glow, unlit, new Color(1f, 0.7f, 0.3f), 3, new Vector2(0.55f, -0.1f), 0.45f);
        var heroLight = AddPointLight(hero, new Color(1f, 0.72f, 0.38f), 1.3f, 6f);
        foreach (var p in new[] { new Vector2(8.2f, 1.5f), new Vector2(1.2f, 2.6f), new Vector2(7f, -3.6f), new Vector2(0.4f, -3f) })
        {
            var shade = Child(preview, "Shade", shadeArt, lit, new Color(0.4f, 0.26f, 0.6f), 0, p, 0.8f);
            Child(shade, "Eye", circle, unlit, new Color(1f, 0.25f, 0.2f), 1, new Vector2(-0.17f, 0.1f), 0.16f);
            Child(shade, "Eye", circle, unlit, new Color(1f, 0.25f, 0.2f), 1, new Vector2(0.17f, 0.1f), 0.16f);
        }

        // Menu logic (the screens themselves are built in code by MainMenu / UIKit)
        var menuObj = new GameObject("MainMenu");
        var menu = menuObj.AddComponent<MainMenu>();
        SetRef(menu, "previewGround", ground);
        SetArray(menu, "previewDecor", decor.ToArray());
        SetArray(menu, "previewGlows", glows.ToArray());
        SetRef(menu, "previewGlobalLight", global);
        SetRef(menu, "previewLantern", heroLight);
        SetRef(menu, "hero", heroLook);

        // EventSystem so buttons can be clicked
        var es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<InputSystemUIInputModule>();

        EditorSceneManager.SaveScene(scene, "Assets/Scenes/MainMenu.unity");
    }

    // ─────────────────────────── HELPERS ───────────────────────────

    static SpriteRenderer Sprite(GameObject go, Sprite sprite, Material mat, Color color, int order)
    {
        var sr = GetOrAdd<SpriteRenderer>(go);
        sr.sprite = sprite;
        sr.sharedMaterial = mat;
        sr.color = color;
        sr.sortingOrder = order;
        return sr;
    }

    // Adds the Lanternling look (bean body, eyes, hat) to a character
    static CharacterLook AddLook(GameObject go, bool usePlayerData, int color, int hat, int eyes, int order)
    {
        var look = GetOrAdd<CharacterLook>(go);
        look.usePlayerData = usePlayerData;
        look.colorIndex = color; look.hatIndex = hat; look.eyesIndex = eyes;
        SetRef(look, "circle", circle); SetRef(look, "square", square); SetRef(look, "triangle", triangle);
        SetRef(look, "capsule", capsule);
        SetRef(look, "litMaterial", lit); SetRef(look, "unlitMaterial", unlit);
        var so = new SerializedObject(look);
        so.FindProperty("sortingOrder").intValue = order;
        so.ApplyModifiedPropertiesWithoutUndo();
        return look;
    }

    static T GetOrAdd<T>(GameObject go) where T : Component
    {
        T c = go.GetComponent<T>();
        return c != null ? c : go.AddComponent<T>();
    }

    static GameObject Child(GameObject parent, string name, Sprite sprite, Material mat, Color color, int order, Vector2 localPos, float scale)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = Vector3.one * scale;
        Sprite(go, sprite, mat, color, order);
        return go;
    }

    static Light2D AddPointLight(GameObject go, Color color, float intensity, float radius)
    {
        var l = go.AddComponent<Light2D>();
        l.lightType = Light2D.LightType.Point;
        l.color = color;
        l.intensity = intensity;
        l.pointLightOuterRadius = radius;
        l.pointLightInnerRadius = radius * 0.1f;
        l.falloffIntensity = 0.6f;
        return l;
    }

    static GameObject SavePrefab(GameObject go, string name)
    {
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, PrefabFolder + "/" + name + ".prefab");
        Object.DestroyImmediate(go);
        return prefab;
    }

    static void EditPrefab(string name, System.Action<GameObject> edit)
    {
        string path = PrefabFolder + "/" + name + ".prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        edit(root);
        PrefabUtility.SaveAsPrefabAsset(root, path);
        PrefabUtility.UnloadPrefabContents(root);
    }

    static void RemoveChildren(GameObject parent, string childName)
    {
        for (int i = parent.transform.childCount - 1; i >= 0; i--)
            if (parent.transform.GetChild(i).name == childName)
                Object.DestroyImmediate(parent.transform.GetChild(i).gameObject);
    }

    static void DestroyAll(string rootName)
    {
        foreach (var go in EditorSceneManager.GetActiveScene().GetRootGameObjects())
            if (go.name == rootName) Object.DestroyImmediate(go);
    }

    static void SetRef(Object target, string field, Object value)
    {
        var so = new SerializedObject(target);
        var prop = so.FindProperty(field);
        if (prop == null) { Debug.LogError("[LastLantern] Missing field " + field + " on " + target); return; }
        prop.objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetArray(Object target, string field, Object[] values)
    {
        var so = new SerializedObject(target);
        var prop = so.FindProperty(field);
        if (prop == null) { Debug.LogError("[LastLantern] Missing field " + field + " on " + target); return; }
        prop.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // UI helpers

    static GameObject MakeCanvas()
    {
        var go = new GameObject("Canvas");
        go.layer = LayerMask.NameToLayer("UI");
        var c = go.AddComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        go.AddComponent<GraphicRaycaster>();
        return go;
    }

    static RectTransform NewUI(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = LayerMask.NameToLayer("UI");
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    static RectTransform Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        return rt;
    }

    // Anchor + pivot at the same corner/edge, then offset by pos
    static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    static Text Label(Transform parent, string name, string text, int size, Color color, TextAnchor align, Vector2 anchor, Vector2 pos, Vector2 box)
    {
        var rt = NewUI(name, parent);
        Place(rt, anchor, pos, box);
        var t = rt.gameObject.AddComponent<Text>();
        t.font = font;
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        rt.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.8f);
        return t;
    }

    static Image Img(Transform parent, string name, Color color)
    {
        var rt = NewUI(name, parent);
        var img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        return img;
    }

    static Button Btn(Transform parent, string name, string label, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var img = Img(parent, name, ButtonDark);
        Place(img.rectTransform, anchor, pos, size);
        img.gameObject.AddComponent<Outline>().effectColor = new Color(1f, 0.75f, 0.35f, 0.5f);
        var b = img.gameObject.AddComponent<Button>();
        var colors = b.colors;
        colors.highlightedColor = new Color(1.3f, 1.2f, 1f);
        colors.pressedColor = new Color(0.8f, 0.8f, 0.8f);
        b.colors = colors;
        if (label != "")
        {
            var t = Label(img.rectTransform, "Label", label, 32, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, size);
            t.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        }
        return b;
    }

    static Slider Bar(Transform parent, string name, Color fillColor, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var bg = Img(parent, name, new Color(0, 0, 0, 0.6f));
        Place(bg.rectTransform, anchor, pos, size);
        bg.gameObject.AddComponent<Outline>().effectColor = new Color(1, 1, 1, 0.25f);

        var fillArea = Stretch(NewUI("Fill Area", bg.transform));
        var fill = Img(fillArea, "Fill", fillColor);
        Stretch(fill.rectTransform);

        var slider = bg.gameObject.AddComponent<Slider>();
        slider.fillRect = fill.rectTransform;
        slider.targetGraphic = null;
        slider.transition = Selectable.Transition.None;
        slider.interactable = false;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0;
        slider.maxValue = 1;
        slider.value = 1;
        return slider;
    }
}
