using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// EDITOR TEST TOOL: a simple "bot" plays Story Mode like a cautious beginner (no dashing, no tricks)
// and writes a report, so we can check the balance without a human. Run with -executeMethod LastLanternBot.Run
public static class LastLanternBot
{
    const BindingFlags Any = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    static int night = 1;
    static float nightStart, lastLog, minFuel = 999f, sceneReady;
    static bool talked, finished;
    static StringBuilder report = new StringBuilder();
    static int hitsTaken;
    static float lastFuelSeen = 100f;
    static float endedAt = -1f, lastDiag;

    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Game.unity");
        GameSettings.StartStory();
        CharacterData.Load();
        string start = System.Environment.GetEnvironmentVariable("BOT_NIGHT");
        if (start == "2") { night = 2; GameSettings.Night = 2; RunData.Allies.Add(0); RunData.Level = 3; RunData.SaveCheckpoint(); }
        EditorApplication.update += Tick;
        EditorApplication.EnterPlaymode();
    }

    static void Tick()
    {
        if (!EditorApplication.isPlaying || finished) return;
        var gm = GameManager.Instance;
        var player = GameObject.FindGameObjectWithTag("Player");
        if (gm == null) return;
        if (player == null)   // the player died (the object is switched off), so the night is over
        {
            if (endedAt < 0) endedAt = Time.realtimeSinceStartup;
            if (Time.realtimeSinceStartup - endedAt > 3.5f) EndOfNight(gm);
            return;
        }

        if (sceneReady == 0f) { sceneReady = Time.realtimeSinceStartup; nightStart = Time.time; minFuel = 999f; hitsTaken = 0; talked = false; endedAt = -1f; }
        // The bot can't press keys, so it skips the Night 1 tutorial (a human would do it step by step)
        var tut = Object.FindFirstObjectByType<TutorialGuide>();
        if (tut != null && tut.enabled && !DialogueUI.IsOpen && Time.time - nightStart > 3f)
        {
            tut.StopAllCoroutines(); tut.enabled = false; TutorialGuide.Active = false;
            Object.Destroy(GameObject.Find("TutorialCanvas"));
            EnemySpawner.Instance.Resume();
        }
        if (Time.timeScale == 1f) Time.timeScale = 5f;   // run faster than real time
        if (Time.realtimeSinceStartup - sceneReady > 330f) { Log("TIMEOUT (bot took too long)"); Finish(); return; }

        if (Time.realtimeSinceStartup - lastDiag > 15f)
        {
            lastDiag = Time.realtimeSinceStartup;
            Debug.Log("[BotDiag] night " + night + " scale=" + Time.timeScale + " dlg=" + DialogueUI.IsOpen + " lvl=" + LevelUpUI.IsOpen + " over=" + gm.IsOver + " fuel=" + Mathf.RoundToInt(player.GetComponent<PlayerHealth>().CurrentFuel));
        }

        // Menus the bot must click through
        if (DialogueUI.IsOpen) { ClickThroughDialogue(); return; }
        if (LevelUpUI.IsOpen)
        {
            var cards = (UnityEngine.UI.Button[])typeof(LevelUpUI).GetField("cardButtons", Any).GetValue(LevelUpUI.Instance);
            foreach (var c in cards) if (c.gameObject.activeSelf) { c.onClick.Invoke(); break; }
            return;
        }

        var health = player.GetComponent<PlayerHealth>();
        minFuel = Mathf.Min(minFuel, health.CurrentFuel);
        if (health.CurrentFuel < lastFuelSeen - 5f && health.CurrentFuel > 0) hitsTaken++;   // a big drop = a Shade hit
        lastFuelSeen = health.CurrentFuel;

        if (gm.IsOver)
        {
            if (endedAt < 0) endedAt = Time.realtimeSinceStartup;
            if (Time.realtimeSinceStartup - endedAt > 3.5f) EndOfNight(gm);
            return;
        }

        if (Time.time - lastLog > 30f)
        {
            lastLog = Time.time;
            Debug.Log("[Bot] night " + night + "  t=" + Mathf.RoundToInt(Time.time - nightStart) + "s  fuel=" + Mathf.RoundToInt(health.CurrentFuel) +
                      "  kills=" + gm.Kills + "  left=" + Mathf.RoundToInt(gm.TimeLeft));
        }

        Drive(player, health);
    }

    static void Drive(GameObject player, PlayerHealth health)
    {
        player.GetComponent<PlayerMovement>().enabled = false;
        float speed = player.GetComponent<PlayerMovement>().moveSpeed;
        Vector2 pos = player.transform.position;
        MissionBeacon.ForceHold = false;

        // 1. grab a nearby ember (always, they are fuel + XP)
        Vector2? goal = null;
        float best = health.FuelPercent < 0.7f ? 5f : 0f;   // only detour for embers when fuel is not full
        foreach (var e in Object.FindObjectsByType<Ember>())
        {
            float d = Vector2.Distance(pos, e.transform.position);
            if (d < best) { best = d; goal = e.transform.position; }
        }

        // 2. otherwise the next mission
        if (goal == null && MissionManager.Instance != null)
        {
            Transform t = MissionManager.Instance.CurrentTarget;
            if (t != null)
            {
                float d = Vector2.Distance(pos, t.position);
                var beacon = t.GetComponent<MissionBeacon>();
                if (beacon != null && d < 2.6f) { MissionBeacon.ForceHold = true; goal = pos; }
                else
                {
                    var npc = t.GetComponent<NPCDialogue>();
                    if (npc != null && d < 1.8f && !talked) { talked = true; npc.Talk(); return; }
                    goal = t.position;
                }
            }
        }

        // 3. nothing to walk to (banish / boss): hunt the nearest Shade, or wait by the fire
        if (goal == null)
        {
            Transform nearest = null; float nd = 14f;
            foreach (var e in GameObject.FindGameObjectsWithTag("Enemy"))
            {
                float d = Vector2.Distance(pos, e.transform.position);
                if (d < nd) { nd = d; nearest = e.transform; }
            }
            if (nearest != null && nd > 4f) goal = nearest.position;     // get within spark range, not into melee
            else goal = pos;
        }
        // low fuel and nothing urgent: go to the fire
        if (health.FuelPercent < 0.3f && Bonfire.Instance != null) goal = Bonfire.Instance.transform.position;

        Vector2 move = goal.Value - pos;
        move = move.magnitude > 0.2f ? move.normalized : Vector2.zero;

        // keep away from Shades that get too close
        foreach (var e in GameObject.FindGameObjectsWithTag("Enemy"))
        {
            Vector2 away = pos - (Vector2)e.transform.position;
            float d = away.magnitude;
            if (d < 2.6f && d > 0.01f) move += away.normalized * (2.6f - d) * 0.9f;
        }
        if (move.magnitude > 1f) move.Normalize();
        player.GetComponent<Rigidbody2D>().MovePosition(pos + move * speed * Time.deltaTime);
    }

    static void ClickThroughDialogue()
    {
        var ui = DialogueUI.Instance;
        var choice = (GameObject)typeof(DialogueUI).GetField("choiceRoot", Any).GetValue(ui);
        if (choice != null && choice.activeSelf) { typeof(DialogueUI).GetMethod("PickChoice", Any).Invoke(ui, new object[] { 0 }); return; }
        typeof(DialogueUI).GetMethod("Close", Any).Invoke(ui, null);
    }

    static void EndOfNight(GameManager gm)
    {
        var overPanel = (GameObject)typeof(GameManager).GetField("gameOverPanel", Any).GetValue(gm);
        bool lost = overPanel.activeSelf;
        Log("NIGHT " + night + ": " + (lost ? "LOST" : "WON") + "  time=" + Mathf.RoundToInt(Time.time - nightStart) + "s of " + Mathf.RoundToInt(Balance.NightSeconds) +
            "  shades=" + gm.Kills + "  lowestFuel=" + Mathf.RoundToInt(minFuel) + "  bigHits~" + hitsTaken + "  level=" + RunData.Level);
        if (night >= 3) { Finish(); return; }
        night++;
        GameSettings.Night = night;
        RunData.SaveCheckpoint();
        sceneReady = 0f;
        SceneManager.LoadScene("Game");
    }

    static void Log(string line) { report.AppendLine(line); Debug.Log("[BotReport] " + line); }

    static void Finish()
    {
        finished = true;
        File.WriteAllText("bot_report.txt", report.ToString());
        EditorApplication.update -= Tick;
        EditorApplication.Exit(0);
    }
}
