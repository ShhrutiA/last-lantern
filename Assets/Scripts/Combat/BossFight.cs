using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// The Hollow King: the Night 3 boss. A giant crimson Shade with a health bar.
// It is slow (the player is much faster), but touching it hurts twice as much.
// Phase 2 (66% health): it calls 4 Shades.   Phase 3 (33% health): it speeds up.
// Everything is capped: only 4 extra Shades per phase, and normal spawning keeps its normal limit.
public class BossFight : MonoBehaviour
{
    public const float BossHealth = 450f;
    public const float BossSpeed = 2.6f;
    const float BossSize = 5f;            // the player is about 1 unit tall: the King towers over you
    const float SlamRadius = 2.4f;        // world units
    const int SlamHits = 2;               // each hit costs the usual fuel amount

    private EnemyHealth health;
    private Enemy enemy;
    private Image barFill;
    private GameObject barRoot;
    private bool phase2, phase3;
    private float speedNow = BossSpeed;   // the speed the boss uses when it is NOT winding up an attack
    private Transform player;
    private Image barChip;                 // the pale "damage trail" behind the health bar

    public bool Defeated { get; private set; }

    public void Begin(Transform player)
    {
        GameObject prefab = EnemySpawner.Instance != null ? EnemySpawner.Instance.EnemyPrefab : null;
        if (prefab == null) { Defeated = true; return; }

        this.player = player;
        Vector2 dir = Random.insideUnitCircle.normalized;
        Vector3 pos = player.position + (Vector3)(dir * 14f);
        GameObject boss = Instantiate(prefab, pos, Quaternion.identity);
        boss.name = "The Hollow King";
        boss.transform.localScale = Vector3.one * 0.8f;   // starts small and GROWS during the entrance

        health = boss.GetComponent<EnemyHealth>();
        enemy = boss.GetComponent<Enemy>();
        health.SetMaxHealth(BossHealth);
        health.MakeElite(1f, 10, new Color(0.7f, 0.1f, 0.2f));   // 10 embers when it falls
        enemy.SetBaseSpeed(BossSpeed);
        enemy.SetContactDamage(2);

        // A crown of three little spikes
        var sprite = boss.GetComponent<SpriteRenderer>();
        for (int i = -1; i <= 1; i++)
        {
            var spike = new GameObject("Crown");
            spike.transform.SetParent(boss.transform, false);
            spike.transform.localPosition = new Vector3(i * 0.3f, 0.55f + (i == 0 ? 0.12f : 0f), 0);
            spike.transform.localScale = new Vector3(0.18f, 0.3f, 1);
            var sr = spike.AddComponent<SpriteRenderer>();
            sr.sprite = sprite.sprite;
            sr.sharedMaterial = sprite.sharedMaterial;
            sr.color = new Color(1f, 0.8f, 0.3f);
            sr.sortingOrder = sprite.sortingOrder + 2;
        }

        // Glowing eyes: unlit circles, so they shine even in the dark
        for (int side = -1; side <= 1; side += 2)
        {
            var eye = new GameObject("GlowingEye");
            eye.transform.SetParent(boss.transform, false);
            eye.transform.localPosition = new Vector3(side * 0.17f, 0.08f, 0);
            eye.transform.localScale = new Vector3(0.2f, 0.14f, 1);
            var er = eye.AddComponent<SpriteRenderer>();
            er.sprite = FX.Circle;
            er.sharedMaterial = FX.Unlit;
            er.color = new Color(1f, 0.15f, 0.1f);
            er.sortingOrder = sprite.sortingOrder + 4;
        }

        Sfx.StartAmbience("boss");
        BuildBar();
        StartCoroutine(Entrance(boss));
        StartCoroutine(SlamLoop());
    }

    // DRAMATIC ENTRANCE: the King rises out of the ground, growing and shaking the screen. It cannot move or hurt you yet.
    IEnumerator Entrance(GameObject boss)
    {
        enemy.SetBaseSpeed(0f);
        enemy.SetContactDamage(0);
        if (GameManager.Instance != null) GameManager.Instance.ShowMessage("THE HOLLOW KING RISES!   J punch   K kick   L push   Space dodge");
        Sfx.Play(Sfx.Kind.CombatIntro);

        const float seconds = 2.5f;
        for (float t = 0; t < seconds && boss != null; t += Time.deltaTime)
        {
            float k = t / seconds;
            boss.transform.localScale = Vector3.one * Mathf.Lerp(0.8f, BossSize, k * k);
            if (CameraFollow.Instance != null && Random.value < 0.08f) CameraFollow.Instance.Shake(0.25f, 0.2f);
            yield return null;
        }
        if (boss == null) yield break;
        boss.transform.localScale = Vector3.one * BossSize;
        FX.Burst(boss.transform.position, new Color(1f, 0.3f, 0.2f), 40, 7f, 1f, 0.3f);
        if (CameraFollow.Instance != null) CameraFollow.Instance.Shake(0.6f, 0.6f);
        enemy.SetBaseSpeed(speedNow);
        enemy.SetContactDamage(2);
        entranceDone = true;
    }

    private bool entranceDone;

    // TELEGRAPHED GROUND SLAM (Idle -> Warning -> Attacking -> Recovery):
    // the King stops, a red circle shows where it will land (on YOU), you get ~1.3 seconds to leave it, then it slams.
    IEnumerator SlamLoop()
    {
        while (!entranceDone) yield return null;

        while (health != null)
        {
            // IDLE: it chases you for a while
            float idle = phase3 ? 4f : 6f;
            for (float t = 0; t < idle && health != null; t += Time.deltaTime) yield return null;
            if (health == null || player == null || !player.gameObject.activeInHierarchy) yield break;

            // WARNING: it stops and marks the ground
            enemy.SetBaseSpeed(0f);
            Vector3 target = player.position;
            var zone = new GameObject("SlamWarning");
            zone.transform.position = target;
            zone.transform.localScale = Vector3.one * SlamRadius * 2f;
            var sr = zone.AddComponent<SpriteRenderer>();
            sr.sprite = FX.Circle;
            sr.sharedMaterial = FX.Unlit;
            sr.sortingOrder = 2;
            if (GameManager.Instance != null) GameManager.Instance.ShowMessage("Move! The King is about to slam!");
            Sfx.Play(Sfx.Kind.Warning);

            float warn = phase3 ? 1.0f : 1.4f;
            for (float t = 0; t < warn && health != null; t += Time.deltaTime)
            {
                sr.color = new Color(1f, 0.1f, 0.1f, 0.2f + 0.3f * Mathf.Abs(Mathf.Sin(t * 10f)));
                yield return null;
            }

            // ATTACKING: the slam lands
            if (health != null)
            {
                Sfx.Play(Sfx.Kind.Slam);
                FX.Burst(target, new Color(1f, 0.4f, 0.2f), 30, 6f, 0.7f, 0.25f);
                if (CameraFollow.Instance != null) CameraFollow.Instance.Shake(0.5f, 0.5f);
                if (player != null && player.gameObject.activeInHierarchy && Vector2.Distance(player.position, target) < SlamRadius)
                {
                    PlayerMovement mv = player.GetComponent<PlayerMovement>();
                    if (mv == null || !mv.IsDashing) player.GetComponent<PlayerHealth>().TakeDamage(SlamHits);
                }
            }
            sr.color = new Color(1f, 0.8f, 0.4f, 0.7f);
            yield return new WaitForSeconds(0.25f);
            Destroy(zone);

            // RECOVERY: it is stuck for a moment: your chance to attack
            for (float t = 0; t < 1.3f && health != null; t += Time.deltaTime) yield return null;
            if (health != null) enemy.SetBaseSpeed(speedNow);
        }
    }

    void BuildBar()
    {
        Canvas canvas = UIKit.MakeCanvas("BossCanvas", 6);
        var top = new Vector2(0.5f, 0f);
        barRoot = canvas.gameObject;
        UIKit.Label(canvas.transform, "THE HOLLOW KING", 30, new Color(1f, 0.4f, 0.4f), TextAnchor.MiddleCenter, top, new Vector2(0, 100), new Vector2(800, 40));
        var bg = UIKit.Panel(canvas.transform, "BossBar", new Color(0, 0, 0, 0.7f), top, new Vector2(0, 70), new Vector2(800, 26));
        bg.rectTransform.pivot = new Vector2(0.5f, 0f);
        barChip = UIKit.Panel(bg.transform, "Chip", new Color(1f, 0.85f, 0.85f, 0.8f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(800, 26));
        barChip.rectTransform.pivot = new Vector2(0, 0.5f);
        barFill = UIKit.Panel(bg.transform, "Fill", new Color(0.85f, 0.15f, 0.25f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(800, 26));
        barFill.rectTransform.pivot = new Vector2(0, 0.5f);
    }

    void Update()
    {
        if (Defeated) return;

        if (health == null)
        {
            // The boss is gone: defeated!
            Defeated = true;
            Sfx.StartAmbience("night");
            if (barRoot != null) Destroy(barRoot);
            if (CameraFollow.Instance != null) CameraFollow.Instance.Shake(0.5f, 0.8f);
            return;
        }
        float pct = health.HealthPercent;
        barFill.rectTransform.sizeDelta = new Vector2(800f * pct, 26f);
        float chip = Mathf.MoveTowards(barChip.rectTransform.sizeDelta.x, 800f * pct, 260f * Time.deltaTime);   // trails behind: shows how much you just took
        barChip.rectTransform.sizeDelta = new Vector2(chip, 26f);

        if (!phase2 && pct <= 0.66f)
        {
            phase2 = true;
            CallShades(4);
            GameManager.Instance.ShowMessage("The King calls the Shades!");
        }
        if (!phase3 && pct <= 0.33f)
        {
            phase3 = true;
            speedNow = BossSpeed * 1.3f;
            if (entranceDone) enemy.SetBaseSpeed(speedNow);
            GameManager.Instance.ShowMessage("The King is enraged!");
            if (CameraFollow.Instance != null) CameraFollow.Instance.Shake(0.4f, 0.5f);
        }
    }

    void CallShades(int count)
    {
        if (EnemySpawner.Instance == null) return;
        EnemySpawner.Instance.SpawnExtra(count, health.transform.position);
    }

    void OnDestroy()
    {
        if (barRoot != null) Destroy(barRoot);
    }
}
