using System.Collections;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// EDITOR TEST TOOL for the combat upgrade: plays the Night 1 guardian fight (win + defeat/retry),
// the Hollow King entrance and slam warning, the Lantern Burst and the Night 2 ice patches.
// Run with:  Unity -batchmode -projectPath ... -executeMethod LastLanternCombatTest.Run   (needs graphics, no -nographics)
public static class LastLanternCombatTest
{
    static string outDir;
    static IEnumerator script;
    static float waitUntil;
    const BindingFlags Any = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;

    public static void Run()
    {
        outDir = System.Environment.GetEnvironmentVariable("SNAP_DIR") ?? "Snapshots/combat";
        Directory.CreateDirectory(outDir);
        EditorSceneManager.OpenScene("Assets/Scenes/Game.unity");
        CharacterData.Name = "Shruti"; CharacterData.ColorIndex = 3; CharacterData.HatIndex = 3; CharacterData.EyesIndex = 1; CharacterData.ClassIndex = 2;
        GameSettings.StartStory();
        EditorSceneManager.playModeStartScene = null;   // the test starts in the Game scene on purpose
        script = Script();
        EditorApplication.update += Tick;
        EditorApplication.EnterPlaymode();
    }

    static void Tick()
    {
        if (!EditorApplication.isPlaying) return;
        if (Time.realtimeSinceStartup < waitUntil) return;
        try { if (!script.MoveNext()) Finish(0); }
        catch (System.Exception e) { Debug.LogError("[CombatTest] FAILED: " + e); Finish(1); }
    }

    static void Finish(int code) { EditorApplication.update -= Tick; Debug.Log("[CombatTest] exit " + code); EditorApplication.Exit(code); }
    static object W(float s) { waitUntil = Time.realtimeSinceStartup + s; return null; }
    static void Check(bool ok, string what) { if (!ok) throw new System.Exception("CHECK FAILED: " + what); Debug.Log("[CombatTest] ok: " + what); }
    static GameObject Player() => GameObject.FindGameObjectWithTag("Player");
    static object Get(object o, string f) => o.GetType().GetField(f, Any).GetValue(o);
    static void Set(object o, string f, object v) => o.GetType().GetField(f, Any).SetValue(o, v);
    static void Call(object o, string m, params object[] a) => o.GetType().GetMethod(m, Any).Invoke(o, a);

    static void SkipIntro()
    {
        if (DialogueUI.IsOpen) typeof(DialogueUI).GetMethod("Close", Any).Invoke(DialogueUI.Instance, null);
        var choice = (GameObject)typeof(DialogueUI).GetField("choiceRoot", Any).GetValue(DialogueUI.Instance);
        if (choice != null && choice.activeSelf) typeof(DialogueUI).GetMethod("PickChoice", Any).Invoke(DialogueUI.Instance, new object[] { 0 });
        var tut = Object.FindFirstObjectByType<TutorialGuide>();
        if (tut != null) { tut.StopAllCoroutines(); Object.Destroy(GameObject.Find("TutorialCanvas")); TutorialGuide.Active = false; }
        EnemySpawner.Instance.Resume();
    }

    static IEnumerator Script()
    {
        // ═══ MENU MUSIC ═══
        SceneManager.LoadScene("MainMenu");
        yield return W(2.5f);
        var ms = (AudioSource)typeof(Sfx).GetField("music", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
        Check(ms != null && ms.isPlaying && ms.clip != null && ms.clip.name == "music_menu", "menu plays music_menu (" + (ms != null && ms.clip != null ? ms.clip.name : "none") + ")");
        int listeners = 0; foreach (var l in Object.FindObjectsByType<AudioListener>()) if (l.enabled) listeners++;
        Check(listeners == 1, "exactly one active AudioListener in the menu (" + listeners + ")");
        Check(ms.volume > 0.3f && !ms.mute, "menu music volume " + ms.volume);
        var loadM = typeof(Sfx).GetMethod("Load", BindingFlags.NonPublic | BindingFlags.Static);
        foreach (Sfx.Kind k in new[] { Sfx.Kind.Ember, Sfx.Kind.Pickup, Sfx.Kind.Mission, Sfx.Kind.LevelUp, Sfx.Kind.EnemyDie, Sfx.Kind.Shoot, Sfx.Kind.Hit })
            Check(loadM.Invoke(null, new object[] { k }) != null, "sound file found for " + k);
        SceneManager.LoadScene("Game");
        // ═══ NIGHT 1: Shadow Guardian ═══
        yield return W(3f);
        Check(ms.clip.name == "music_night" && ms.isPlaying, "game plays music_night (" + ms.clip.name + ")");
        listeners = 0; foreach (var l in Object.FindObjectsByType<AudioListener>()) if (l.enabled) listeners++;
        Check(listeners == 1, "exactly one active AudioListener in the game (" + listeners + ")");
        SkipIntro();
        yield return W(0.5f);
        var guardian = Object.FindFirstObjectByType<ShadowGuardian>();
        Check(guardian != null, "Shadow Guardian exists on night 1");
        var mira = Wanderer.All.Find(x => x.IsLost);
        Check(mira != null && mira.GetComponent<NPCDialogue>().locked, "Mira is locked until the guardian is beaten");
        Check(Object.FindFirstObjectByType<LanternBurst>() != null, "LanternBurst was added to the player");

        Sfx.Play(Sfx.Kind.Pickup);
        yield return W(0.05f);
        var sfxSrc = (AudioSource)typeof(Sfx).GetField("source", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
        Check(sfxSrc.isPlaying, "a sound effect plays through the audio source");
        Vector3 guardianHome = guardian.transform.position;
        float normalZoom = Camera.main.orthographicSize;
        Player().transform.position = guardianHome + new Vector3(-6f, 0, 0);
        Player().GetComponent<Rigidbody2D>().position = Player().transform.position;
        Camera.main.transform.position = new Vector3(Player().transform.position.x, Player().transform.position.y, -10);
        yield return W(0.9f);
        Check(CombatTime.Active, "walking up to the guardian starts COMBAT TIME");
        Check(Time.timeScale == 1f, "the game is NOT frozen: the duel happens in the normal view");
        yield return W(0.35f);
        Shot("d1_combat_time_intro");
        yield return W(2.4f);
        Shot("d2_duel_start");

        var ct = Object.FindFirstObjectByType<CombatTime>();
        foreach (var w in Player().GetComponents<AutoWeaponBase>()) Check(!w.enabled, "auto weapon " + w.GetType().Name + " is off during the duel");
        Check(!EnemySpawner.Instance.IsSpawning, "Shade spawning is off during the duel");
        Check(Camera.main.orthographicSize > normalZoom, "camera pulls back a little (" + Camera.main.orthographicSize + ")");

        // Stand next to the guardian and fight
        var bossT = guardian.transform;
        var rbp = Player().GetComponent<Rigidbody2D>();
        Vector3 near = bossT.position + new Vector3(-2.3f, 0, 0);
        Player().transform.position = near; rbp.position = near;
        yield return W(0.1f);
        float hp0 = (float)Get(ct, "bossHP");
        Call(ct, "Melee", 1);                                   // kick
        yield return W(0.12f);
        Shot("d3_kick_hit");
        float hp1 = (float)Get(ct, "bossHP");
        Check(hp1 < hp0, "kick damaged the boss (" + hp1 + "/150)");
        Call(ct, "Melee", 1);                                   // on cooldown
        Check((float)Get(ct, "bossHP") == hp1, "cooldown blocks a second kick");
        Call(ct, "Melee", 0);                                   // punch is separate
        Check((float)Get(ct, "bossHP") < hp1, "punch works while kick cools down");

        // A telegraphed attack: wait for the warning phase and photograph the red zone
        float limit = Time.realtimeSinceStartup + 14f;
        while (Get(ct, "phase").ToString() != "Warning" && Time.realtimeSinceStartup < limit) yield return W(0.05f);
        Check(Get(ct, "phase").ToString() == "Warning", "the boss enters the Warning phase before attacking");
        yield return W(0.35f);
        Shot("d4_attack_warning");

        // Being hit costs lantern fuel (the existing health system)
        var hp = Player().GetComponent<PlayerHealth>();
        yield return W(2.5f);                                   // let the boss finish this attack and any hit invincibility pass
        float fuelBefore = hp.CurrentFuel;
        Call(ct, "HurtPlayer", 1);
        Check(hp.CurrentFuel < fuelBefore - 5f, "a boss hit costs lantern fuel (" + fuelBefore + " -> " + hp.CurrentFuel + ")");
        Shot("d5_player_hit");

        // Walking away ends the duel safely
        Vector3 far = guardianHome + new Vector3(-25f, 0, 0);
        Player().transform.position = far; rbp.position = far;
        yield return W(0.6f);
        Check(!CombatTime.Active, "walking far away ends the duel");
        foreach (var w in Player().GetComponents<AutoWeaponBase>()) Check(w.enabled, "auto weapon " + w.GetType().Name + " is back on");
        Check(EnemySpawner.Instance.IsSpawning, "Shade spawning resumed");
        Check(Vector3.Distance(guardian.transform.position, guardianHome) < 0.05f, "the guardian is back at its post");
        yield return W(1.2f);
        Check(Mathf.Abs(Camera.main.orthographicSize - normalZoom) < 0.05f, "camera zoom restored (" + Camera.main.orthographicSize + ")");
        hp.AddFuel(100f);

        // Challenge again after the wait, then WIN
        yield return W(11f);
        Player().transform.position = guardianHome + new Vector3(-6f, 0, 0); rbp.position = Player().transform.position;
        yield return W(0.9f);
        Check(CombatTime.Active, "the guardian challenges again");
        yield return W(2.3f);
        ct = Object.FindFirstObjectByType<CombatTime>();
        Vector3 close = guardian.transform.position + new Vector3(-2f, 0, 0);
        Player().transform.position = close; rbp.position = close;
        Set(ct, "bossHP", 3f);
        Call(ct, "Melee", 0);
        yield return W(0.9f);
        Shot("d6_victory");
        limit = Time.realtimeSinceStartup + 10f;
        while (CombatTime.Active && Time.realtimeSinceStartup < limit) yield return W(0.1f);
        Check(!CombatTime.Active, "duel ends after the victory");
        yield return W(1.0f);
        Shot("d7_mira_freed");
        limit = Time.realtimeSinceStartup + 8f;
        while (!DialogueUI.IsOpen && Time.realtimeSinceStartup < limit) yield return W(0.1f);
        Check(DialogueUI.IsOpen, "Mira's rescue dialogue opens after the victory");
        Shot("d8_mira_dialogue");
        typeof(DialogueUI).GetMethod("Close", Any).Invoke(DialogueUI.Instance, null);
        yield return W(0.3f);
        Check(mira.IsFollowing, "Mira follows the player (existing rescue logic)");

        // ═══ Lantern Burst ═══
        var shadePrefab = EnemySpawner.Instance.EnemyPrefab;
        for (int i = 0; i < 5; i++) Object.Instantiate(shadePrefab, Player().transform.position + (Vector3)(Random.insideUnitCircle.normalized * 3f), Quaternion.identity);
        yield return W(0.3f);
        var health = Player().GetComponent<PlayerHealth>();
        float fuel = health.CurrentFuel;
        var burst = Player().GetComponent<LanternBurst>();
        Call(burst, "Activate");
        Check(health.CurrentFuel <= fuel - 9.5f, "burst costs about 10 fuel");
        yield return W(0.15f);
        Shot("l1_lantern_burst");
        float before = health.CurrentFuel;
        Call(burst, "Activate");
        Check(health.CurrentFuel >= before - 0.5f, "burst on cooldown does not spend fuel");
        Shot("l2_lantern_low_fuel_prep");

        // Lantern feedback at low fuel
        health.TrySpendFuel(health.CurrentFuel - 8f);
        yield return W(0.6f);
        Shot("l3_critical_fuel");
        health.AddFuel(100f);

        // ═══ NIGHT 2: ice ═══
        GameSettings.Night = 2;
        SceneManager.LoadScene("Game");
        yield return W(3f);
        Check(Object.FindObjectsByType<IcePatch>().Length == 9, "9 ice patches on night 2");
        SkipIntro();
        var ice = Object.FindFirstObjectByType<IcePatch>();
        Player().transform.position = ice.transform.position;
        Camera.main.transform.position = new Vector3(Player().transform.position.x, Player().transform.position.y, -10);
        yield return W(0.6f);
        Check(Player().GetComponent<PlayerMovement>().IceContacts > 0, "standing on ice is detected");
        Shot("i1_ice_patches");

        // ═══ NIGHT 3: the Hollow King ═══
        GameSettings.Night = 3;
        SceneManager.LoadScene("Game");
        yield return W(3f);
        SkipIntro();
        var bossObj = new GameObject("BossTest").AddComponent<BossFight>();
        bossObj.Begin(Player().transform);
        yield return W(0.3f);
        var king = GameObject.Find("The Hollow King");
        Check(king != null, "Hollow King spawned");
        king.transform.position = Player().transform.position + new Vector3(7f, 3f, 0);
        Camera.main.orthographicSize = 14f;
        yield return W(1.0f);
        Shot("b1_entrance_growing");
        yield return W(2.0f);
        Shot("b2_king_full_size");
        Check(king.transform.localScale.x > 4.5f, "king is huge after the entrance");
        // J/K/L melee works against the King, and the music is playing
        var melee = Player().GetComponent<PlayerMelee>();
        Check(melee != null, "player has PlayerMelee");
        king.transform.position = Player().transform.position + new Vector3(3.5f, 0, 0);
        yield return W(0.2f);
        var kh = king.GetComponent<EnemyHealth>();
        float kp0 = kh.HealthPercent;
        Call(melee, "Hit", 3.5f, 14f, 1.6f, false);
        Check(kh.HealthPercent < kp0, "kick hurts the Hollow King (" + kp0 + " -> " + kh.HealthPercent + ")");
        var musicSrc = (AudioSource)typeof(Sfx).GetField("music", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
        Check(musicSrc != null && musicSrc.isPlaying, "music is playing in game");
        Check(musicSrc.clip.length > 5f && musicSrc.volume > 0.3f && musicSrc.clip.name == "music_boss", "music clip length " + musicSrc.clip.length + " volume " + musicSrc.volume);
        var smp = new float[musicSrc.clip.samples]; musicSrc.clip.GetData(smp, 0);
        float peak = 0, sq = 0; foreach (var v in smp) { peak = Mathf.Max(peak, Mathf.Abs(v)); sq += v * v; }
        Check(peak > 0.1f && peak < 1f, "music peak " + peak + " rms " + Mathf.Sqrt(sq / smp.Length));
        
        limit = Time.realtimeSinceStartup + 14f;
        while (GameObject.Find("SlamWarning") == null && Time.realtimeSinceStartup < limit) yield return W(0.1f);
        Check(GameObject.Find("SlamWarning") != null, "king telegraphs a ground slam");
        yield return W(0.5f);
        Shot("b3_slam_warning");
    }

    static void Shot(string name)
    {
        var cam = Camera.main;
        foreach (var c in Object.FindObjectsByType<Canvas>())
        {
            c.renderMode = RenderMode.ScreenSpaceCamera;
            c.worldCamera = cam;
            c.planeDistance = 1f;
        }
        Canvas.ForceUpdateCanvases();
        var rt = new RenderTexture(1600, 900, 24);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
        tex.Apply();
        cam.targetTexture = null;
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(outDir, name + ".png"), tex.EncodeToPNG());
        foreach (var c in Object.FindObjectsByType<Canvas>()) c.renderMode = RenderMode.ScreenSpaceOverlay;
        Debug.Log("[CombatTest] shot " + name);
    }
}
