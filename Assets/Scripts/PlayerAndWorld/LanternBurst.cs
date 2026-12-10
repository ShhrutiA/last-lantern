using UnityEngine;
using UnityEngine.UI;

// ACTIVE ABILITY: press Q to unleash a burst of lantern light.
//   * costs 10 fuel          * 8 second cooldown
//   * every Shade inside the radius is thrown backwards (physics knockback, see Enemy.Knockback)
//   * a golden shockwave + particles show the area
// GameManager adds this component to the player at the start of a night, so there is nothing to set up.
public class LanternBurst : MonoBehaviour
{
    [SerializeField] private float radius = 6f;
    [SerializeField] private float fuelCost = 10f;
    [SerializeField] private float cooldown = 8f;
    [SerializeField] private float knockSpeed = 16f;
    [SerializeField] private float knockSeconds = 0.35f;

    private PlayerHealth health;
    private float cooldownLeft;
    private float lastWarning = -10f;
    private Text hud;

    void Start()
    {
        health = GetComponent<PlayerHealth>();
        Canvas canvas = UIKit.MakeCanvas("BurstCanvas", 5);
        hud = UIKit.Label(canvas.transform, "", 30, UIKit.Gold, TextAnchor.MiddleRight,
                          new Vector2(1f, 0f), new Vector2(-30, 110), new Vector2(420, 40));
        hud.rectTransform.pivot = new Vector2(1f, 0f);
    }

    void Update()
    {
        if (Time.timeScale <= 0f) return;
        if (cooldownLeft > 0f) cooldownLeft -= Time.deltaTime;

        if (hud != null)
        {
            bool ready = cooldownLeft <= 0f;
            hud.text = ready ? "Q  Lantern Burst  READY" : "Q  Lantern Burst  " + Mathf.CeilToInt(cooldownLeft) + "s";
            hud.color = ready ? UIKit.Gold : new Color(1f, 1f, 1f, 0.5f);
        }

        if (Input.GetKeyDown(KeyCode.Q)) Activate();
    }

    void Activate()
    {
        if (cooldownLeft > 0f) { Warn("The lantern is still cooling down"); return; }
        if (!health.TrySpendFuel(fuelCost)) { Warn("Not enough fuel for a burst"); return; }

        cooldownLeft = cooldown;

        // Find every collider in the circle, keep only Shades
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, radius);
        foreach (Collider2D hit in hits)
        {
            if (!hit.CompareTag("Enemy") || !hit.TryGetComponent(out Enemy enemy)) continue;

            Vector2 away = hit.transform.position - transform.position;
            float strength = knockSpeed;
            if (hit.TryGetComponent(out EnemyHealth eh) && eh.IsElite) strength *= 0.4f;   // big ones are heavy
            enemy.Knockback(away, strength, knockSeconds);
        }

        // Effects: golden ring, sparks, sound, lantern flash, little screen shake
        FX.Ring(transform.position, new Color(1f, 0.8f, 0.35f, 0.55f), radius, 0.5f);
        FX.Burst(transform.position, new Color(1f, 0.85f, 0.4f), 30, 8f, 0.6f, 0.2f);
        Sfx.Play(Sfx.Kind.Burst);
        if (TryGetComponent(out LanternLight lanternLight)) lanternLight.Flash(new Color(1f, 0.95f, 0.7f), 0.4f);
        if (CameraFollow.Instance != null) CameraFollow.Instance.Shake(0.25f, 0.2f);
    }

    void Warn(string text)
    {
        if (Time.time - lastWarning < 1.2f) return;   // do not spam the message
        lastWarning = Time.time;
        if (GameManager.Instance != null) GameManager.Instance.ShowMessage(text);
    }
}
