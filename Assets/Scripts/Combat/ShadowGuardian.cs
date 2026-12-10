using System.Collections;
using UnityEngine;

// Night 1: a Shadow Guardian (a small "projection" of the Hollow King, NOT the real boss) stands over Mira.
// Walk up to it and COMBAT TIME! begins. Win, and Mira is freed: a golden burst, then her normal dialogue,
// after which the existing Wanderer code makes her follow you home (and later gives her permanent gift).
//
// Nothing here needs the Inspector: GameManager calls ShadowGuardian.Spawn(...) from code.
public class ShadowGuardian : MonoBehaviour
{
    const float TriggerDistance = 7f;
    const float RetryDelay = 6f;   // after you leave a fight, it waits a few seconds before challenging you again

    Wanderer mira;
    NPCDialogue miraDialogue;
    Transform player;
    Transform visual;
    float readyAt;
    bool warned, finished;

    public static void Spawn(Wanderer mira)
    {
        if (mira == null || EnemySpawner.Instance == null || EnemySpawner.Instance.EnemyPrefab == null) return;
        var sr = EnemySpawner.Instance.EnemyPrefab.GetComponent<SpriteRenderer>();
        if (sr == null) return;

        // Stand between Mira and the Bonfire so you meet the guardian first
        Vector3 toFire = (Vector3.zero - mira.transform.position).normalized;
        var go = new GameObject("Shadow Guardian");
        go.transform.position = mira.transform.position + toFire * 3f;
        var g = go.AddComponent<ShadowGuardian>();
        g.mira = mira;
        g.miraDialogue = mira.GetComponent<NPCDialogue>();
        g.miraDialogue.locked = true;     // cannot talk to Mira until the guardian is beaten
        g.BuildVisual(sr);
    }

    // The guardian is built from the Shade sprite: bigger, purple, with a small crown and glowing eyes
    void BuildVisual(SpriteRenderer shade)
    {
        var v = new GameObject("Visual");
        v.transform.SetParent(transform, false);
        visual = v.transform;
        visual.localScale = Vector3.one * 2.3f;

        var body = v.AddComponent<SpriteRenderer>();
        body.sprite = shade.sprite;
        body.sharedMaterial = shade.sharedMaterial;
        body.color = new Color(0.4f, 0.12f, 0.6f);
        body.sortingOrder = shade.sortingOrder + 1;

        for (int i = -1; i <= 1; i++)
        {
            var spike = new GameObject("Crown");
            spike.transform.SetParent(visual, false);
            spike.transform.localPosition = new Vector3(i * 0.28f, 0.5f + (i == 0 ? 0.1f : 0f), 0);
            spike.transform.localScale = new Vector3(0.16f, 0.28f, 1);
            var sr = spike.AddComponent<SpriteRenderer>();
            sr.sprite = shade.sprite;
            sr.sharedMaterial = shade.sharedMaterial;
            sr.color = new Color(1f, 0.8f, 0.3f);
            sr.sortingOrder = shade.sortingOrder + 3;
        }
        for (int side = -1; side <= 1; side += 2)
        {
            var eye = new GameObject("Eye");
            eye.transform.SetParent(visual, false);
            eye.transform.localPosition = new Vector3(side * 0.17f, 0.08f, 0);
            eye.transform.localScale = Vector3.one * 0.2f;
            var sr = eye.AddComponent<SpriteRenderer>();
            sr.sprite = FX.Circle;
            sr.sharedMaterial = FX.Unlit;      // unlit = glows even in the dark
            sr.color = new Color(1f, 0.3f, 0.25f);
            sr.sortingOrder = shade.sortingOrder + 4;
        }
    }

    void Start()
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;
    }

    void Update()
    {
        if (finished || player == null || !player.gameObject.activeInHierarchy) return;

        // Gentle hover so it feels alive
        if (visual != null) visual.localPosition = new Vector3(0, Mathf.Sin(Time.time * 2f) * 0.12f, 0);

        float distance = Vector2.Distance(player.position, transform.position);
        if (!warned && distance < 14f && Time.timeScale > 0f)
        {
            warned = true;
            if (GameManager.Instance != null) GameManager.Instance.ShowMessage("A Shadow Guardian holds Mira captive!");
        }

        bool busy = DialogueUI.IsOpen || LevelUpUI.IsOpen || TutorialGuide.Active || CombatTime.Active || Time.timeScale <= 0f;
        if (distance < TriggerDistance && !busy && Time.time >= readyAt)
        {
            // The duel costs lantern fuel (that is the player's health), so do not start it with an almost empty lantern
            PlayerHealth ph = player.GetComponent<PlayerHealth>();
            if (ph != null && ph.FuelPercent < 0.4f)
            {
                readyAt = Time.time + 5f;
                if (GameManager.Instance != null) GameManager.Instance.ShowMessage("Your lantern is too weak to duel. Refuel first!");
                return;
            }
            readyAt = float.MaxValue;   // do not trigger twice
            var cfg = new CombatConfig { bossName = "SHADOW GUARDIAN", bossHealth = 150f, damageScale = 0.8f, bossObject = transform };
            CombatTime.Begin(cfg, OnVictory, OnLeave);
        }
    }

    void OnLeave()
    {
        // The duel ends when the player walks away or runs low on fuel: the guardian heals and waits a few seconds
        readyAt = Time.time + RetryDelay + 4f;
    }

    void OnVictory()
    {
        finished = true;
        FX.Burst(transform.position, new Color(0.7f, 0.3f, 1f), 40, 6f, 1f, 0.25f);
        if (visual != null) visual.gameObject.SetActive(false);
        if (CameraFollow.Instance != null) CameraFollow.Instance.Shake(0.5f, 0.5f);
        StartCoroutine(RescueSequence());
    }

    // Victory message -> Mira's burst of light -> her dialogue -> (Wanderer script takes over: she follows you)
    IEnumerator RescueSequence()
    {
        if (GameManager.Instance != null) GameManager.Instance.ShowMessage("The Shadow Guardian is defeated!");
        yield return new WaitForSeconds(1.0f);

        if (mira != null)
        {
            Sfx.Play(Sfx.Kind.Burst);
            FX.Ring(mira.transform.position, new Color(1f, 0.85f, 0.4f, 0.6f), 4f, 1.0f);
            FX.Burst(mira.transform.position, new Color(1f, 0.85f, 0.4f), 40, 5f, 1.0f, 0.22f);

            // A little "pop" of joy
            Vector3 normal = mira.transform.localScale;
            for (float t = 0; t < 0.5f; t += Time.deltaTime)
            {
                mira.transform.localScale = normal * (1f + 0.3f * Mathf.Sin(t / 0.5f * Mathf.PI));
                yield return null;
            }
            mira.transform.localScale = normal;
            if (GameManager.Instance != null) GameManager.Instance.ShowMessage("Mira is free!");
            yield return new WaitForSeconds(0.6f);

            miraDialogue.locked = false;
            miraDialogue.Talk();     // the normal story dialogue; when it ends Mira starts following
        }
        Destroy(gameObject);
    }
}
