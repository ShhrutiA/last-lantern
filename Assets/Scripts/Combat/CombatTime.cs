using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

// COMBAT TIME!  A 1v1 boss duel that happens IN the normal game view: same forest, same lantern light, same camera.
//
//   * You keep full control: WASD to move, SPACE to dash (the dash is your DODGE: you cannot be hurt while dashing).
//   * J = punch (quick, weak)   K = kick (slow, strong)   L = push (shoves the boss and BLOCKS an attack that is winding up).
//   * Your lantern fuel is your health, exactly like the rest of the game (no second health system).
//   * The boss follows simple states:  Idle -> Warning (red area on the ground) -> Attacking -> Recovery.
//   * While the duel runs, the automatic sparks and the Shade spawner are switched off, so it is 1 vs 1.
//   * Walk far away, or run low on fuel, and the duel ends safely (the guardian heals and waits).
//
// ShadowGuardian starts it with CombatTime.Begin(...) and gets a callback when the player wins or leaves.
public class CombatConfig
{
    public string bossName = "SHADOW GUARDIAN";
    public float bossHealth = 150f;
    public float damageScale = 1f;       // multiplies the damage the boss deals (in lantern hits)
    public Transform bossObject;         // the boss that already stands in the world
}

public class CombatTime : MonoBehaviour
{
    public static bool Active { get; private set; }
    public static void ForceReset() { Active = false; }   // called when a night starts, in case a previous play session left it on

    enum Phase { Intro, Idle, Warning, Attacking, Recovery, Over }

    // ── tuning numbers (all distances are in world units; the player is about 1 unit tall) ──
    const float PunchDamage = 6f,  PunchCooldown = 0.35f, PunchReach = 3.0f;
    const float KickDamage = 14f,  KickCooldown = 0.9f,   KickReach = 3.5f;
    const float PushDamage = 3f,   PushCooldown = 3.0f,   PushReach = 3.3f;
    const float SwipeRange = 6.5f, SwipeWidth = 2.6f;
    const float SlamRadius = 2.7f;
    const float PulseRadius = 5.0f;
    const float BossSpeed = 2.6f;
    const float LeashRadius = 18f;       // walk further than this from the guardian and the duel ends
    const float DuelCameraSize = 6.4f;   // the camera pulls back a little so the boss and its red zones fit on screen

    CombatConfig cfg;
    System.Action onVictory, onLeave;
    Phase phase = Phase.Intro;
    bool ending;

    // world objects
    Transform boss, playerT;
    Rigidbody2D playerRb;
    PlayerHealth playerHealth;
    PlayerMovement playerMove;
    Camera cam;
    float camHomeSize;
    SpriteRenderer[] renderers;
    Color[] colors;
    readonly List<Transform> eyes = new List<Transform>();
    readonly List<AutoWeaponBase> disabledWeapons = new List<AutoWeaponBase>();
    readonly List<GameObject> temp = new List<GameObject>();   // red zones, glow, shadow, light
    bool spawnerWasOn;

    // boss data
    Vector3 homePos, homeScale, bossBase;
    Vector2 bossOffset, bossKnockVelocity;
    float bossLift, scaleMul = 1f, speedMul = 1f, timeMul = 1f;
    float bossHP;
    bool interrupted, enraged, slamming;
    GameObject shadow, aura;
    Light2D arenaLight;

    // player cooldowns
    float cdPunch, cdKick, cdPush;

    // UI
    Canvas canvas;
    Image barFill, barChip;
    Button[] buttons = new Button[3];
    readonly string[] buttonNames = { "J  PUNCH", "K  KICK", "L  PUSH" };

    // ───────────────────────── entry point ─────────────────────────

    public static void Begin(CombatConfig config, System.Action victory, System.Action leave)
    {
        if (Active) return;
        Active = true;
        var go = new GameObject("CombatTime");
        var c = go.AddComponent<CombatTime>();
        c.cfg = config; c.onVictory = victory; c.onLeave = leave;
        c.StartCoroutine(c.Run());
    }

    IEnumerator Wait(float seconds)   // scaled time: pausing the game (Esc) pauses the duel too
    {
        while (seconds > 0f) { seconds -= Time.deltaTime; yield return null; }
    }

    // ───────────────────────── setup ─────────────────────────

    void SetupWorld()
    {
        cam = Camera.main;
        camHomeSize = cam.orthographicSize;

        boss = cfg.bossObject;
        homePos = boss.position;
        homeScale = boss.localScale;
        bossBase = homePos;
        bossHP = cfg.bossHealth;

        GameObject p = GameObject.FindGameObjectWithTag("Player");
        playerT = p.transform;
        playerRb = p.GetComponent<Rigidbody2D>();
        playerHealth = p.GetComponent<PlayerHealth>();
        playerMove = p.GetComponent<PlayerMovement>();

        renderers = boss.GetComponentsInChildren<SpriteRenderer>();
        colors = new Color[renderers.Length];
        for (int i = 0; i < renderers.Length; i++)
        {
            colors[i] = renderers[i].color;
            if (renderers[i].name == "Eye") eyes.Add(renderers[i].transform);
        }

        // 1 vs 1: no automatic sparks, no Shade spawning, and the Shades that are around are cleared
        foreach (AutoWeaponBase w in p.GetComponents<AutoWeaponBase>())
            if (w.enabled) { disabledWeapons.Add(w); w.enabled = false; }
        if (EnemySpawner.Instance != null)
        {
            spawnerWasOn = EnemySpawner.Instance.IsSpawning;
            EnemySpawner.Instance.Stop(true);
        }

        // A soft shadow under the boss, a pulsing dark-purple aura and a purple light make it look important
        shadow = MakeDisc("BossShadow", new Color(0, 0, 0, 0.4f), FX.Circle, 3.2f, 1.2f, 0);
        aura = MakeDisc("BossAura", new Color(0.55f, 0.15f, 0.8f, 0.16f), FX.Circle, 11f, 11f, 1);
        var lightGo = new GameObject("GuardianLight");
        lightGo.transform.SetParent(boss, false);
        arenaLight = lightGo.AddComponent<Light2D>();
        arenaLight.lightType = Light2D.LightType.Point;
        arenaLight.color = new Color(0.7f, 0.3f, 1f);
        arenaLight.intensity = 1.0f;
        arenaLight.pointLightOuterRadius = 9f;
        arenaLight.pointLightInnerRadius = 1.5f;
        temp.Add(lightGo);
    }

    GameObject MakeDisc(string name, Color color, Sprite sprite, float width, float height, int order)
    {
        var go = new GameObject(name);
        go.transform.localScale = new Vector3(width, height, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sharedMaterial = FX.Unlit;
        sr.color = color;
        sr.sortingOrder = order;
        temp.Add(go);
        return go;
    }

    void BuildUI()
    {
        canvas = UIKit.MakeCanvas("DuelCanvas", 8);
        canvas.transform.SetParent(transform, false);

        // Boss name and health bar, bottom centre (same place as the Hollow King's bar)
        var bottom = new Vector2(0.5f, 0f);
        UIKit.Label(canvas.transform, cfg.bossName, 30, new Color(1f, 0.5f, 0.6f), TextAnchor.MiddleCenter, bottom, new Vector2(0, 112), new Vector2(800, 40));
        var bg = UIKit.Panel(canvas.transform, "BossBarBg", new Color(0, 0, 0, 0.7f), bottom, new Vector2(0, 76), new Vector2(800, 26));
        barChip = UIKit.Panel(bg.transform, "Chip", new Color(1f, 0.85f, 0.85f, 0.8f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(800, 26));
        barChip.rectTransform.pivot = new Vector2(0, 0.5f);
        barFill = UIKit.Panel(bg.transform, "Fill", new Color(0.7f, 0.25f, 0.9f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(800, 26));
        barFill.rectTransform.pivot = new Vector2(0, 0.5f);

        // Attack buttons (click them, or use the keys)
        for (int i = 0; i < 3; i++)
        {
            int type = i;
            buttons[i] = UIKit.Button(canvas.transform, buttonNames[i], 28, bottom, new Vector2(-220 + i * 220, 160), new Vector2(200, 64), () => Melee(type));
        }
        UIKit.Label(canvas.transform, "SPACE  dash = dodge      Q  lantern burst      ESC  pause", 24, new Color(1f, 1f, 1f, 0.8f),
                    TextAnchor.MiddleCenter, bottom, new Vector2(0, 232), new Vector2(1200, 34));
    }

    // ───────────────────────── main loop ─────────────────────────

    IEnumerator Run()
    {
        SetupWorld();
        BuildUI();
        yield return Intro();

        while (phase != Phase.Over)
        {
            // IDLE: follow the player for a moment
            phase = Phase.Idle;
            float idle = Random.Range(0.9f, 1.6f) * timeMul;
            while (idle > 0f && phase != Phase.Over)
            {
                Vector3 target = playerT.position;
                if (Vector2.Distance(bossBase, target) > 3.4f)
                    bossBase = Vector3.MoveTowards(bossBase, target, BossSpeed * speedMul * Time.deltaTime);
                idle -= Time.deltaTime;
                yield return null;
            }
            if (phase == Phase.Over) yield break;

            // Choose an attack: far away = ground slam only; close = any
            float distance = Vector2.Distance(bossBase, playerT.position);
            float roll = Random.value;
            int pick = distance > 7f ? 1 : (roll < 0.4f ? 0 : roll < 0.7f ? 1 : 2);

            interrupted = false;
            phase = Phase.Warning;
            if (pick == 0) yield return Swipe();
            else if (pick == 1) yield return GroundSlam();
            else yield return DarkPulse();
            bossOffset = Vector2.zero; bossLift = 0f; scaleMul = 1f;
            if (phase == Phase.Over) yield break;

            // RECOVERY: the boss is tired: this is your chance to hit it
            phase = Phase.Recovery;
            yield return Wait((interrupted ? 1.1f : 1.3f) * timeMul);
        }
    }

    // The announcement: letterbox bars, "COMBAT TIME!" slams in, the guardian rears up. You can already move.
    IEnumerator Intro()
    {
        phase = Phase.Intro;
        Sfx.Play(Sfx.Kind.CombatIntro);
        if (CameraFollow.Instance != null) CameraFollow.Instance.Shake(0.5f, 0.5f);

        var c = new Vector2(0.5f, 0.5f);
        Image top = UIKit.Panel(canvas.transform, "BarTop", new Color(0, 0, 0, 0.85f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(2400, 0));
        Image low = UIKit.Panel(canvas.transform, "BarLow", new Color(0, 0, 0, 0.85f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(2400, 0));
        Text title = UIKit.Label(canvas.transform, "COMBAT TIME!", 150, new Color(1f, 0.4f, 0.2f), TextAnchor.MiddleCenter, c, new Vector2(0, 30), new Vector2(1800, 220));
        Text sub = UIKit.Label(canvas.transform, cfg.bossName + " blocks your path", 40, Color.white, TextAnchor.MiddleCenter, c, new Vector2(0, -90), new Vector2(1500, 60));

        for (float t = 0; t < 0.35f; t += Time.deltaTime)
        {
            float k = t / 0.35f;
            title.rectTransform.localScale = Vector3.one * Mathf.Lerp(3f, 1f, k * k);
            top.rectTransform.sizeDelta = new Vector2(2400, 130 * k);
            low.rectTransform.sizeDelta = new Vector2(2400, 130 * k);
            scaleMul = 1f + 0.25f * Mathf.Sin(k * Mathf.PI);     // the guardian rears up
            foreach (Transform e in eyes) e.localScale = Vector3.one * Mathf.Lerp(0.2f, 0.34f, k);
            yield return null;
        }
        title.rectTransform.localScale = Vector3.one;
        scaleMul = 1f;
        yield return Wait(1.1f);

        for (float t = 0; t < 0.4f; t += Time.deltaTime)
        {
            float k = t / 0.4f;
            title.color = new Color(1f, 0.4f, 0.2f, 1f - k);
            sub.color = new Color(1, 1, 1, 1f - k);
            top.rectTransform.sizeDelta = new Vector2(2400, 130 * (1f - k));
            low.rectTransform.sizeDelta = new Vector2(2400, 130 * (1f - k));
            foreach (Transform e in eyes) e.localScale = Vector3.one * Mathf.Lerp(0.34f, 0.2f, k);
            yield return null;
        }
        Destroy(title.gameObject); Destroy(sub.gameObject); Destroy(top.gameObject); Destroy(low.gameObject);
        Float("FIGHT!", playerT.position + Vector3.up * 2f, new Color(1f, 0.85f, 0.3f), 80);
    }

    // ───────────────────────── every frame ─────────────────────────

    void Update()
    {
        if (cam == null) return;

        // The camera pulls back during the duel and returns afterwards
        float wantedSize = ending ? camHomeSize : DuelCameraSize;
        cam.orthographicSize = Mathf.MoveTowards(cam.orthographicSize, wantedSize, 4f * Time.unscaledDeltaTime);
        if (ending) return;

        if (Time.timeScale <= 0f) return;   // game paused (Esc): freeze the duel

        // The player's lantern went out, or the night ended: stop the duel
        if (playerT == null || !playerT.gameObject.activeInHierarchy || (GameManager.Instance != null && GameManager.Instance.IsOver))
        {
            End(false, null);
            return;
        }

        // Boss bar
        float pct = Mathf.Clamp01(bossHP / cfg.bossHealth);
        barFill.rectTransform.sizeDelta = new Vector2(800f * pct, 26f);
        barChip.rectTransform.sizeDelta = new Vector2(Mathf.MoveTowards(barChip.rectTransform.sizeDelta.x, 800f * pct, 260f * Time.deltaTime), 26f);

        // Cooldowns and buttons
        cdPunch -= Time.deltaTime; cdKick -= Time.deltaTime; cdPush -= Time.deltaTime;
        UpdateButton(0, cdPunch); UpdateButton(1, cdKick); UpdateButton(2, cdPush);
        if (!DialogueUI.IsOpen && !LevelUpUI.IsOpen)
        {
            if (Input.GetKeyDown(KeyCode.J)) Melee(0);
            if (Input.GetKeyDown(KeyCode.K)) Melee(1);
            if (Input.GetKeyDown(KeyCode.L)) Melee(2);
        }

        // Boss: recoil from a push, then draw it
        bossBase += (Vector3)(bossKnockVelocity * Time.deltaTime);
        bossKnockVelocity = Vector2.Lerp(bossKnockVelocity, Vector2.zero, 8f * Time.deltaTime);
        boss.position = bossBase + (Vector3)bossOffset + Vector3.up * bossLift;
        boss.localScale = homeScale * scaleMul;
        shadow.transform.position = bossBase + (Vector3)bossOffset + new Vector3(0, -0.9f, 0);
        float shadowScale = Mathf.Lerp(1f, 0.6f, bossLift);
        shadow.transform.localScale = new Vector3(3.2f * shadowScale, 1.2f * shadowScale, 1f);
        aura.transform.position = bossBase;
        aura.transform.localScale = Vector3.one * (11f + Mathf.Sin(Time.time * 2.5f) * 0.6f);

        // Safety exits
        if (Vector2.Distance(playerT.position, homePos) > LeashRadius) End(false, "You left the guardian's ground. It waits...");
        else if (phase != Phase.Over && playerHealth.FuelPercent < 0.15f) End(false, "Your light is nearly out! Retreat and refuel at the bonfire.");
    }

    void UpdateButton(int i, float cooldown)
    {
        bool ready = cooldown <= 0f;
        UIKit.SetButtonLabel(buttons[i], ready ? buttonNames[i] : buttonNames[i] + "  " + cooldown.ToString("0.0"));
        buttons[i].image.color = ready ? UIKit.ButtonDark : new Color(0.3f, 0.1f, 0.1f, 0.9f);
    }

    // ───────────────────────── player attacks ─────────────────────────

    // 0 = punch, 1 = kick, 2 = push. The attack always swings towards the boss.
    void Melee(int type)
    {
        if (phase == Phase.Over || ending || Time.timeScale <= 0f) return;
        float cooldown = type == 0 ? cdPunch : type == 1 ? cdKick : cdPush;
        if (cooldown > 0f) return;

        Vector2 toBoss = (Vector2)(bossBase - playerT.position);
        float distance = toBoss.magnitude;
        Vector2 dir = distance > 0.01f ? toBoss / distance : Vector2.right;

        float reach = type == 0 ? PunchReach : type == 1 ? KickReach : PushReach;
        float damage = type == 0 ? PunchDamage : type == 1 ? KickDamage : PushDamage;
        if (type == 0) cdPunch = PunchCooldown; else if (type == 1) cdKick = KickCooldown; else cdPush = PushCooldown;

        // A little step forward and a swoosh in the air
        if (playerRb != null && !playerMove.IsDashing) playerRb.position += dir * (type == 1 ? 0.7f : 0.4f);
        Sfx.Play(Sfx.Kind.Swing, 0.7f);
        float size = type == 1 ? 1.6f : type == 2 ? 2.2f : 1.1f;
        FX.Ring(playerT.position + (Vector3)(dir * 1.3f), type == 2 ? new Color(0.6f, 0.9f, 1f, 0.6f) : new Color(1f, 1f, 1f, 0.55f), size, 0.18f);

        if (distance > reach) { Float("MISS", playerT.position + Vector3.up * 1.6f, new Color(0.8f, 0.8f, 0.8f), 34); return; }

        HitBoss(damage, dir);
        if (type == 2)
        {
            bossKnockVelocity = dir * 28f;                    // shoved back
            if (phase == Phase.Warning && !slamming)          // a push BLOCKS swipe and pulse (the slam is too heavy)
            {
                interrupted = true;
                Float("BLOCKED!", boss.position + Vector3.up * 2.6f, new Color(0.5f, 0.9f, 1f), 56);
            }
        }
    }

    void HitBoss(float damage, Vector2 fromDir)
    {
        if (phase == Phase.Over) return;
        bossHP = Mathf.Max(0f, bossHP - damage);
        Sfx.Play(Sfx.Kind.Hit);
        FX.Burst(boss.position - (Vector3)(fromDir * 1.0f), new Color(1f, 0.95f, 0.8f), 10, 4f, 0.35f, 0.16f);
        Float("-" + damage, boss.position + new Vector3(Random.Range(-0.6f, 0.6f), 2.2f, 0), new Color(1f, 0.9f, 0.4f), 46);
        StartCoroutine(FlashBoss());
        if (CameraFollow.Instance != null) CameraFollow.Instance.Shake(0.12f, 0.12f);

        if (!enraged && bossHP <= cfg.bossHealth * 0.5f && bossHP > 0f)
        {
            enraged = true; timeMul = 0.8f; speedMul = 1.3f;
            foreach (SpriteRenderer r in renderers) if (r.name == "Eye") r.color = new Color(1f, 0.05f, 0.05f);
            Float("ENRAGED!", boss.position + Vector3.up * 3.4f, new Color(1f, 0.3f, 0.2f), 70);
            if (CameraFollow.Instance != null) CameraFollow.Instance.Shake(0.4f, 0.4f);
            Sfx.Play(Sfx.Kind.Slam, 0.8f);
        }
        if (bossHP <= 0f) StartCoroutine(Victory());
    }

    // The boss hurts the player with the NORMAL lantern damage (so shake, red flash and sound come for free).
    // A dash makes you immune: that is the dodge.
    void HurtPlayer(int hits)
    {
        if (phase == Phase.Over) return;
        if (playerMove.IsDashing)
        {
            Float("DODGED!", playerT.position + Vector3.up * 1.6f, new Color(0.5f, 1f, 0.8f), 54);
            return;
        }
        playerHealth.TakeDamage(Mathf.Max(1, Mathf.RoundToInt(hits * cfg.damageScale)));
    }

    // ───────────────────────── boss attacks (each one: warn -> strike) ─────────────────────────

    // A red area on the ground: a soft fill plus a crisp outline
    GameObject Zone(Color color, Vector3 centre, float width, float height, float angle)
    {
        var root = new GameObject("DangerZone");
        root.transform.position = centre;
        root.transform.rotation = Quaternion.Euler(0, 0, angle);
        root.transform.localScale = new Vector3(width, height, 1f);
        for (int i = 0; i < 2; i++)
        {
            var part = new GameObject(i == 0 ? "Fill" : "Edge");
            part.transform.SetParent(root.transform, false);
            var sr = part.AddComponent<SpriteRenderer>();
            sr.sprite = i == 0 ? FX.Circle : FX.RingSprite;
            sr.sharedMaterial = FX.Unlit;
            sr.sortingOrder = 2 + i;
            sr.color = color;
        }
        temp.Add(root);
        return root;
    }

    void PulseZone(GameObject zone, Color color, float t, float speed)
    {
        if (zone == null) return;
        float k = 0.5f + 0.5f * Mathf.Sin(t * speed);
        SpriteRenderer[] parts = zone.GetComponentsInChildren<SpriteRenderer>();
        parts[0].color = new Color(color.r, color.g, color.b, 0.18f + 0.22f * k);
        parts[1].color = new Color(color.r, color.g, color.b, 0.7f + 0.3f * k);
    }

    // SWIPE: the boss rears back; a red strip shows exactly how far it reaches; then it lunges.
    IEnumerator Swipe()
    {
        Vector3 origin = bossBase;
        Vector2 dir = ((Vector2)(playerT.position - origin)).normalized;
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        Color red = new Color(1f, 0.15f, 0.1f);
        GameObject zone = Zone(red, origin + (Vector3)(dir * SwipeRange / 2f), SwipeRange, SwipeWidth, angle);
        Sfx.Play(Sfx.Kind.Warning, 0.7f);

        float warn = 0.9f * timeMul;
        for (float t = 0; t < warn && !interrupted && phase != Phase.Over; t += Time.deltaTime)
        {
            bossOffset = -dir * Mathf.Lerp(0f, 0.8f, t / warn);       // leans back
            scaleMul = 1f + 0.12f * (t / warn);
            PulseZone(zone, red, t, 16f);
            yield return null;
        }
        if (interrupted || phase == Phase.Over) { Destroy(zone); yield break; }

        phase = Phase.Attacking;
        Sfx.Play(Sfx.Kind.Swing);
        for (float t = 0; t < 0.1f; t += Time.deltaTime) { bossOffset = Vector2.Lerp(-dir * 0.8f, dir * 2.6f, t / 0.1f); yield return null; }
        Vector2 rel = (Vector2)playerT.position - (Vector2)origin;
        float along = Vector2.Dot(rel, dir);
        float side = Mathf.Abs(rel.x * dir.y - rel.y * dir.x);
        if (along > 0f && along < SwipeRange && side < SwipeWidth / 2f + 0.3f) HurtPlayer(1);
        if (CameraFollow.Instance != null) CameraFollow.Instance.Shake(0.25f, 0.2f);
        Destroy(zone);
        yield return Wait(0.2f);
    }

    // GROUND SLAM: a red circle appears where you stand. Leave it (or dash) before the boss comes down.
    IEnumerator GroundSlam()
    {
        slamming = true;
        Vector3 target = playerT.position;
        Color red = new Color(1f, 0.15f, 0.1f);
        GameObject zone = Zone(red, target, SlamRadius * 2f, SlamRadius * 2f, 0f);
        Sfx.Play(Sfx.Kind.Warning, 0.7f);

        float warn = 1.2f * timeMul;
        for (float t = 0; t < warn && phase != Phase.Over; t += Time.deltaTime)
        {
            bossLift = Mathf.Lerp(0f, 1.1f, t / warn);                 // rises into the air
            PulseZone(zone, red, t, 12f);
            yield return null;
        }
        if (phase == Phase.Over) { Destroy(zone); slamming = false; yield break; }

        phase = Phase.Attacking;
        bossLift = 0f;
        Sfx.Play(Sfx.Kind.Slam);
        if (CameraFollow.Instance != null) CameraFollow.Instance.Shake(0.5f, 0.35f);
        FX.Ring(target, new Color(1f, 0.6f, 0.3f, 0.6f), SlamRadius, 0.35f);
        FX.Burst(target, new Color(1f, 0.5f, 0.2f), 24, 6f, 0.6f, 0.22f);
        if (Vector2.Distance(playerT.position, target) <= SlamRadius + 0.2f) HurtPlayer(2);
        yield return Wait(0.25f);
        Destroy(zone);
        slamming = false;
    }

    // DARK PULSE: the boss gathers darkness; a purple ring shows the range. Get out of the ring (or dash).
    IEnumerator DarkPulse()
    {
        Color purple = new Color(0.75f, 0.2f, 1f);
        GameObject zone = Zone(purple, bossBase, PulseRadius * 2f, PulseRadius * 2f, 0f);
        Sfx.Play(Sfx.Kind.Warning, 0.7f);

        float warn = 1.0f * timeMul;
        for (float t = 0; t < warn && !interrupted && phase != Phase.Over; t += Time.deltaTime)
        {
            scaleMul = 1f + 0.08f * Mathf.Sin(t * 22f);               // trembles
            zone.transform.position = bossBase;
            PulseZone(zone, purple, t, 14f);
            yield return null;
        }
        scaleMul = 1f;
        if (interrupted || phase == Phase.Over) { Destroy(zone); yield break; }

        phase = Phase.Attacking;
        Sfx.Play(Sfx.Kind.Slam, 0.8f);
        if (CameraFollow.Instance != null) CameraFollow.Instance.Shake(0.35f, 0.3f);
        FX.Ring(bossBase, new Color(0.8f, 0.3f, 1f, 0.6f), PulseRadius, 0.4f);
        if (Vector2.Distance(playerT.position, bossBase) <= PulseRadius) HurtPlayer(1);
        yield return Wait(0.25f);
        Destroy(zone);
    }

    // ───────────────────────── feedback ─────────────────────────

    IEnumerator FlashBoss()
    {
        foreach (SpriteRenderer r in renderers) if (r != null) r.color = Color.white;
        yield return Wait(0.07f);
        if (phase == Phase.Over) yield break;
        for (int i = 0; i < renderers.Length; i++)
            if (renderers[i] != null) renderers[i].color = (enraged && renderers[i].name == "Eye") ? new Color(1f, 0.05f, 0.05f) : colors[i];
    }

    // Text that floats up from a point in the world
    void Float(string text, Vector3 worldPos, Color color, int size)
    {
        if (canvas == null) return;
        Text label = UIKit.Label(canvas.transform, text, size, color, TextAnchor.MiddleCenter, Vector2.zero, Vector2.zero, new Vector2(600, size + 20));
        StartCoroutine(FloatRoutine(label, worldPos));
    }

    IEnumerator FloatRoutine(Text label, Vector3 worldPos)
    {
        const float seconds = 0.9f;
        for (float t = 0; t < seconds && label != null; t += Time.deltaTime)
        {
            Vector3 screen = cam.WorldToScreenPoint(worldPos + Vector3.up * (t / seconds) * 1.2f);
            label.rectTransform.anchoredPosition = new Vector2(screen.x, screen.y) / canvas.scaleFactor - new Vector2(300f, 0f);
            Color c = label.color; c.a = 1f - t / seconds; label.color = c;
            yield return null;
        }
        if (label != null) Destroy(label.gameObject);
    }

    // ───────────────────────── ending ─────────────────────────

    IEnumerator Victory()
    {
        phase = Phase.Over;
        foreach (GameObject g in temp) if (g != null && g.name == "DangerZone") Destroy(g);
        bossOffset = Vector2.zero; bossLift = 0f; scaleMul = 1f;
        Sfx.Play(Sfx.Kind.Defeat);
        Float("VICTORY!", playerT.position + Vector3.up * 2.4f, new Color(1f, 0.85f, 0.3f), 110);

        for (int i = 0; i < 4; i++)   // flashes
        {
            foreach (SpriteRenderer r in renderers) if (r != null) r.color = i % 2 == 0 ? Color.white : new Color(1f, 0.3f, 0.3f);
            yield return Wait(0.12f);
        }
        for (float t = 0; t < 1.2f; t += Time.deltaTime)   // crumbles away
        {
            float k = t / 1.2f;
            for (int i = 0; i < renderers.Length; i++)
                if (renderers[i] != null) { Color c = colors[i]; c.a = 1f - k; renderers[i].color = c; }
            boss.localScale = homeScale * (1f - 0.4f * k);
            yield return null;
        }
        FX.Burst(boss.position, new Color(0.7f, 0.3f, 1f), 40, 6f, 1f, 0.25f);
        Sfx.Play(Sfx.Kind.Victory);
        yield return Wait(0.9f);
        End(true, null);
    }

    void End(bool won, string message)
    {
        if (ending) return;
        ending = true;
        phase = Phase.Over;
        Active = false;
        StopAllCoroutines();

        foreach (GameObject g in temp) if (g != null) Destroy(g);
        if (canvas != null) Destroy(canvas.gameObject);
        foreach (AutoWeaponBase w in disabledWeapons) if (w != null) w.enabled = true;
        if (EnemySpawner.Instance != null && spawnerWasOn) EnemySpawner.Instance.Resume();

        if (!won)
        {
            // The guardian heals and goes back to its post
            boss.position = homePos;
            boss.localScale = homeScale;
            for (int i = 0; i < renderers.Length; i++) if (renderers[i] != null) renderers[i].color = colors[i];
            if (message != null && GameManager.Instance != null) GameManager.Instance.ShowMessage(message);
        }

        System.Action callback = won ? onVictory : onLeave;
        Destroy(gameObject, 1.5f);   // stays alive a moment so the camera can zoom back smoothly
        callback?.Invoke();
    }
}
