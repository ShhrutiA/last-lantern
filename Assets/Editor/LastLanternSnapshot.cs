using System.Collections;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// EDITOR TEST TOOL: plays the whole Story automatically (3 nights, every mission, the boss) and saves
// screenshots of key moments. Run from the command line with -executeMethod LastLanternSnapshot.Run
public static class LastLanternSnapshot
{
    static string outDir;
    static IEnumerator script;
    static float waitUntil;
    const BindingFlags Any = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;

    public static void Run()
    {
        outDir = System.Environment.GetEnvironmentVariable("SNAP_DIR") ?? "Snapshots";
        Directory.CreateDirectory(outDir);
        EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");
        script = Script();
        EditorApplication.update += Tick;
        EditorApplication.EnterPlaymode();
    }

    static void Tick()
    {
        if (!EditorApplication.isPlaying) return;
        if (Time.realtimeSinceStartup < waitUntil) return;
        try
        {
            if (!script.MoveNext()) Finish(0);
        }
        catch (System.Exception e)
        {
            Debug.LogError("[Snapshot] FAILED: " + e);
            Finish(1);
        }
    }

    static void Finish(int code)
    {
        EditorApplication.update -= Tick;
        EditorApplication.Exit(code);
    }

    static object W(float seconds)
    {
        waitUntil = Time.realtimeSinceStartup + seconds;
        return null;
    }

    static IEnumerator Script()
    {
        // ── Menu pages ──
        yield return W(1.5f);
        Shot("01_menu_main");
        foreach (var page in new[] { "pageCharacter", "pageHowTo", "pageSettings", "pageEndless" })
        {
            ShowMenuPage(page);
            yield return W(0.6f);
            Shot("02_menu_" + page);
        }
        // Customize the character a bit, then start the Story
        CharacterData.Name = "Shruti";
        CharacterData.ColorIndex = 3; CharacterData.HatIndex = 3; CharacterData.EyesIndex = 1; CharacterData.ClassIndex = 2;
        CharacterData.Save();
        GameSettings.StartStory();
        SceneManager.LoadScene("Game");

        for (int night = 1; night <= 3; night++)
        {
            yield return W(3f);
            Shot("n" + night + "_a_keeper");
            CloseDialogue();
            yield return W(night == 1 ? 1.5f : 6f);
            Shot("n" + night + "_b_missions");

            if (night == 1)
            {
                // Tutorial: skip it (keys can't be pressed here) and let the Shades come
                var tut = Object.FindFirstObjectByType<TutorialGuide>();
                if (tut != null) { tut.StopAllCoroutines(); Object.Destroy(GameObject.Find("TutorialCanvas")); }
                EnemySpawner.Instance.Resume();
                yield return W(10f);
                Shot("n1_c_combat");
                Player().GetComponent<PlayerLevel>().AddXP(6);
                yield return W(1f);
                Shot("n1_d_levelup");
                var cards = (UnityEngine.UI.Button[])typeof(LevelUpUI).GetField("cardButtons", Any).GetValue(LevelUpUI.Instance);
                cards[0].onClick.Invoke();
            }

            // ── Do the missions ──
            var logPositions = new System.Collections.Generic.List<Vector3>();
            foreach (var log in GameObject.FindObjectsByType<Transform>())
                if (log.name == "Firewood") logPositions.Add(log.position);
            foreach (var pos in logPositions)
            {
                Player().transform.position = pos;
                yield return W(0.3f);
            }
            var beacon = Object.FindFirstObjectByType<MissionBeacon>();
            if (beacon != null)
            {
                Player().transform.position = beacon.transform.position + Vector3.left * 1.5f;
                Camera.main.transform.position = new Vector3(Player().transform.position.x, Player().transform.position.y, -10);
                yield return W(0.8f);
                Shot("n" + night + "_c_beacon");
                typeof(MissionBeacon).GetField("progress", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(beacon, 5f);
                yield return W(1f);
            }
            int target = Balance.Current.banishTarget;
            for (int i = 0; i < target; i++) GameManager.Instance.AddKill();
            yield return W(0.5f);
            Shot("n" + night + "_d_progress");

            // Rescue the wanderer
            Wanderer w = Wanderer.All.Find(x => x.IsLost);
            Player().transform.position = w.transform.position + Vector3.left * 1.2f;
            Camera.main.transform.position = new Vector3(Player().transform.position.x, Player().transform.position.y, -10);
            yield return W(0.8f);
            w.GetComponent<NPCDialogue>().Talk();
            yield return W(0.5f);
            Shot("n" + night + "_e_wanderer");
            CloseDialogue();
            Player().transform.position = new Vector3(0, -2.5f, 0);
            w.transform.position = new Vector3(0, -4f, 0);
            yield return W(2.5f);

            if (night == 3)
            {
                // Boss appears
                GameObject boss = null;
                for (int tries = 0; tries < 30 && boss == null; tries++) { yield return W(0.5f); boss = GameObject.Find("The Hollow King"); }
                if (boss != null) Player().transform.position = boss.transform.position + new Vector3(-5f, -2f, 0);
                if (boss != null) Camera.main.transform.position = new Vector3(Player().transform.position.x, Player().transform.position.y, -10);
                yield return W(0.8f);
                Shot("n3_f_boss");
                if (boss != null)
                {
                    boss.GetComponent<EnemyHealth>().TakeDamage(BossFight.BossHealth * 0.4f);
                    yield return W(1f);
                    Shot("n3_g_boss_phase2");
                    boss.GetComponent<EnemyHealth>().TakeDamage(99999f);
                }
                yield return W(4f);
                Shot("n3_h_victory");
            }
            else
            {
                yield return W(2.5f);
                Shot("n" + night + "_f_dawn");
                typeof(GameManager).GetMethod("NextNight", Any).Invoke(GameManager.Instance, null);
            }
        }

        // Game over screen (Endless) for a look
        GameSettings.StartEndless();
        SceneManager.LoadScene("Game");
        yield return W(8f);
        Shot("endless");
        Player().GetComponent<PlayerHealth>().TakeDamage(100);
        yield return W(3f);
        Shot("endless_gameover");
    }

    static GameObject Player() { return GameObject.FindGameObjectWithTag("Player"); }

    static void ShowMenuPage(string field)
    {
        var menu = Object.FindFirstObjectByType<MainMenu>();
        var page = (GameObject)typeof(MainMenu).GetField(field, Any).GetValue(menu);
        typeof(MainMenu).GetMethod("ShowPage", Any).Invoke(menu, new object[] { page });
    }

    static void CloseDialogue()
    {
        if (DialogueUI.Instance == null || !DialogueUI.IsOpen) return;
        typeof(DialogueUI).GetMethod("Close", Any).Invoke(DialogueUI.Instance, null);

        // The Keeper then offers a blessing (a dialogue choice): photograph it, then pick the first option
        var choice = (GameObject)typeof(DialogueUI).GetField("choiceRoot", Any).GetValue(DialogueUI.Instance);
        if (choice != null && choice.activeSelf)
        {
            Shot("blessing_night" + GameSettings.Night);
            typeof(DialogueUI).GetMethod("PickChoice", Any).Invoke(DialogueUI.Instance, new object[] { 0 });
        }
    }

    // Renders the camera (and the UI) into a PNG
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
        Debug.Log("[Snapshot] " + name);
    }
}
