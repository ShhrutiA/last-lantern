using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

// The night's to-do list (Story Mode). Like the tasks in Among Us: finish them all before the darkness wins.
// Night 1: firewood, banish Shades, rescue Mira.  Night 2: beacon, banish, rescue Tobin.
// Night 3: firewood, beacon, banish, rescue Pip, then the boss.
public class MissionManager : MonoBehaviour
{
    public static MissionManager Instance;

    [Header("Shapes (set by the builder)")]
    [SerializeField] private Sprite circle;
    [SerializeField] private Sprite square;
    [SerializeField] private Sprite glow;
    [SerializeField] private Sprite logSprite;
    [SerializeField] private Material litMaterial;
    [SerializeField] private Material unlitMaterial;

    private class Mission
    {
        public string title;
        public int target;
        public System.Func<int> progress;
        public System.Func<Transform> marker;   // where the golden arrow should point (can be null)
        public bool needsAllOthers;              // the boss unlocks after every other mission is done
        public bool done;
        public Text line;
    }

    private readonly List<Mission> missions = new List<Mission>();
    private readonly List<Transform> logs = new List<Transform>();
    private MissionBeacon beacon;
    private BossFight boss;
    private Transform player;
    private PlayerHealth playerHealth;
    private LanternLight lantern;
    private int logsCollected, logsTotal;
    private bool finished;
    private float refreshTimer;

    public bool HasMissions => missions.Count > 0;

    void Awake() { Instance = this; }

    void Start()
    {
        if (GameSettings.Mode != GameMode.Story) { enabled = false; return; }

        GameObject p = GameObject.FindGameObjectWithTag("Player");
        player = p.transform;
        playerHealth = p.GetComponent<PlayerHealth>();
        lantern = p.GetComponent<LanternLight>();

        BuildMissionList();
        BuildPanel();
    }

    void BuildMissionList()
    {
        int night = GameSettings.Night;
        string wanderer = GameManager.Instance.WandererNameFor(night);

        if (night == 1 || night == 3)
        {
            SpawnLogs(3);
            missions.Add(new Mission
            {
                title = "Gather firewood", target = 3, progress = () => logsCollected,
                marker = NearestLog
            });
        }
        if (night >= 2)
        {
            SpawnBeacon();
            missions.Add(new Mission
            {
                title = "Relight the Beacon (hold E)", target = 1, progress = () => beacon != null && beacon.Lit ? 1 : 0,
                marker = () => beacon != null && !beacon.Lit ? beacon.transform : null
            });
        }

        int banish = Balance.Current.banishTarget;
        missions.Add(new Mission { title = "Banish Shades", target = banish, progress = () => GameManager.Instance.Kills });

        missions.Add(new Mission
        {
            title = "Rescue " + wanderer, target = 1, progress = () => GameManager.Instance.Rescued,
            marker = WandererMarker
        });

        if (night == 3)
        {
            missions.Add(new Mission
            {
                title = "Defeat the Hollow King", target = 1, needsAllOthers = true,
                progress = () => boss != null && boss.Defeated ? 1 : 0,
                marker = () => boss != null ? boss.transform : null
            });
        }
    }

    // ───────────────────────── world objects ─────────────────────────

    void SpawnLogs(int count)
    {
        float baseAngle = Random.Range(0f, 360f);
        for (int i = 0; i < count; i++)
        {
            float angle = (baseAngle + i * 120f + Random.Range(-20f, 20f)) * Mathf.Deg2Rad;
            float dist = Random.Range(11f, 20f);
            Vector3 pos = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0) * dist;

            var log = new GameObject("Firewood");
            log.transform.position = pos;
            var body = Part(log, "Log", logSprite != null ? logSprite : square, litMaterial, new Color(0.7f, 0.45f, 0.25f), 1, Vector3.zero, new Vector3(1.3f, 1.3f, 1));
            body.transform.rotation = Quaternion.Euler(0, 0, Random.Range(-30f, 30f));
            Part(log, "Glow", glow, unlitMaterial, new Color(1f, 0.6f, 0.2f, 0.45f), 0, Vector3.zero, Vector3.one * 1.8f);
            logs.Add(log.transform);
        }
        logsTotal = count;
    }

    void SpawnBeacon()
    {
        float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
        Vector3 pos = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0) * Random.Range(15f, 22f);
        var go = new GameObject("Beacon");
        go.transform.position = pos;
        Part(go, "Stone", square, litMaterial, new Color(0.35f, 0.35f, 0.4f), 1, new Vector3(0, 0.3f, 0), new Vector3(0.9f, 1.6f, 1));
        Part(go, "Bowl", circle, litMaterial, new Color(0.25f, 0.25f, 0.3f), 2, new Vector3(0, 1.2f, 0), new Vector3(1.3f, 0.6f, 1));
        var flame = Part(go, "Flame", glow, unlitMaterial, new Color(1f, 0.6f, 0.2f), 3, new Vector3(0, 1.6f, 0), new Vector3(1.2f, 1.6f, 1));
        flame.gameObject.SetActive(false);

        var lightObj = new GameObject("BeaconLight");
        lightObj.transform.SetParent(go.transform, false);
        lightObj.transform.localPosition = new Vector3(0, 1.4f, 0);
        var light = lightObj.AddComponent<Light2D>();
        light.lightType = Light2D.LightType.Point;
        light.color = new Color(1f, 0.7f, 0.35f);
        light.intensity = 0.25f;
        light.pointLightOuterRadius = 2.5f;

        // Progress bar under the beacon
        var barBg = Part(go, "BarBg", square, unlitMaterial, new Color(0, 0, 0, 0.7f), 5, new Vector3(0, -1.0f, 0), new Vector3(2.2f, 0.28f, 1));
        var barFill = Part(go, "BarFill", square, unlitMaterial, new Color(1f, 0.75f, 0.3f), 6, new Vector3(-1.0f, -1.0f, 0), new Vector3(0.001f, 0.18f, 1));
        barBg.gameObject.SetActive(false);
        barFill.gameObject.SetActive(false);

        beacon = go.AddComponent<MissionBeacon>();
        beacon.Setup(player, playerHealth, lantern, light, flame.gameObject, barBg.gameObject, barFill.transform);
    }

    SpriteRenderer Part(GameObject parent, string name, Sprite sprite, Material mat, Color color, int order, Vector3 pos, Vector3 scale)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sharedMaterial = mat;
        sr.color = color;
        sr.sortingOrder = order;
        return sr;
    }

    Transform NearestLog()
    {
        Transform best = null;
        float bestDist = float.MaxValue;
        foreach (Transform l in logs)
        {
            if (l == null) continue;
            float d = Vector2.Distance(player.position, l.position);
            if (d < bestDist) { bestDist = d; best = l; }
        }
        return best;
    }

    Transform WandererMarker()
    {
        foreach (Wanderer w in Wanderer.All)
            if (w.IsFollowing && Bonfire.Instance != null) return Bonfire.Instance.transform;
        foreach (Wanderer w in Wanderer.All)
            if (w.IsLost) return w.transform;
        return null;
    }

    // ───────────────────────── the list on screen ─────────────────────────

    private Image panelBg;
    private Text header;

    void BuildPanel()
    {
        Canvas canvas = UIKit.MakeCanvas("MissionCanvas", 4);
        var tr = new Vector2(1, 1);
        float height = 70 + missions.Count * 46;
        panelBg = UIKit.Panel(canvas.transform, "MissionPanel", new Color(0.04f, 0.04f, 0.08f, 0.75f), tr, new Vector2(-30, -150), new Vector2(560, height));
        header = UIKit.Label(panelBg.transform, "MISSIONS", 30, UIKit.Gold, TextAnchor.MiddleLeft, new Vector2(0, 1), new Vector2(20, -8), new Vector2(500, 40));
        for (int i = 0; i < missions.Count; i++)
        {
            missions[i].line = UIKit.Label(panelBg.transform, "", 26, Color.white, TextAnchor.MiddleLeft,
                                           new Vector2(0, 1), new Vector2(20, -58 - i * 46), new Vector2(520, 40));
            missions[i].line.supportRichText = true;
            missions[i].line.horizontalOverflow = HorizontalWrapMode.Overflow;
        }
        RefreshPanel();
    }

    void RefreshPanel()
    {
        bool othersDone = true;
        foreach (Mission m in missions) if (!m.needsAllOthers && !m.done) othersDone = false;

        foreach (Mission m in missions)
        {
            int progress = Mathf.Min(m.progress(), m.target);
            bool locked = m.needsAllOthers && !othersDone;
            string count = m.target > 1 ? "   " + progress + " / " + m.target : "";
            if (m.done) m.line.text = "<color=#7CFFA0>DONE   " + m.title + "</color>";
            else if (locked) m.line.text = "<color=#888888>?   " + m.title + "</color>";
            else m.line.text = "<color=#FFC759>-</color>   " + m.title + count;
        }
    }

    // ───────────────────────── every frame ─────────────────────────

    void Update()
    {
        if (finished || missions.Count == 0 || GameManager.Instance == null) return;

        // Pick up firewood
        for (int i = logs.Count - 1; i >= 0; i--)
        {
            if (logs[i] == null) { logs.RemoveAt(i); continue; }
            if (player.gameObject.activeInHierarchy && Vector2.Distance(player.position, logs[i].position) < 1.4f)
            {
                Destroy(logs[i].gameObject);
                logs.RemoveAt(i);
                logsCollected++;
                playerHealth.AddFuel(8f);
                Sfx.Play(Sfx.Kind.Pickup);
                GameManager.Instance.ShowMessage("Firewood  " + logsCollected + " / " + logsTotal);
            }
        }

        // Boss: appears once everything else is finished
        bool othersDone = true;
        foreach (Mission m in missions) if (!m.needsAllOthers && !m.done) othersDone = false;
        if (othersDone && boss == null && GameSettings.Night == 3) SpawnBoss();

        // Mark missions done
        bool allDone = true;
        foreach (Mission m in missions)
        {
            if (!m.done && (!m.needsAllOthers || othersDone) && m.progress() >= m.target)
            {
                m.done = true;
                GameManager.Instance.ShowMessage("Mission complete:  " + m.title);
                Sfx.Play(Sfx.Kind.Mission);
                if (CameraFollow.Instance != null) CameraFollow.Instance.Shake(0.1f, 0.2f);
                RefreshPanel();
            }
            if (!m.done) allDone = false;
        }

        refreshTimer -= Time.deltaTime;
        if (refreshTimer <= 0f) { refreshTimer = 0.25f; RefreshPanel(); }

        if (allDone)
        {
            finished = true;
            GameManager.Instance.NightComplete();
        }
    }

    void SpawnBoss()
    {
        var obj = new GameObject("BossFight");
        boss = obj.AddComponent<BossFight>();
        boss.Begin(player);
    }

    // The golden arrow follows this
    public Transform CurrentTarget
    {
        get
        {
            if (player == null) return null;
            bool othersDone = true;
            foreach (Mission m in missions) if (!m.needsAllOthers && !m.done) othersDone = false;

            // The nearest-needed mission with a marker; the rescue mission has priority once wanderers follow you
            foreach (Wanderer w in Wanderer.All)
                if (w.IsFollowing && Bonfire.Instance != null) return Bonfire.Instance.transform;

            foreach (Mission m in missions)
            {
                if (m.done || m.marker == null || (m.needsAllOthers && !othersDone)) continue;
                Transform t = m.marker();
                if (t != null) return t;
            }
            return null;
        }
    }
}
