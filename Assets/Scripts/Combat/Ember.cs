using UnityEngine;

// A glowing ember dropped by a defeated Shade.
// When the player gets close it flies to them (magnet), then refuels the lantern and gives XP.
public class Ember : MonoBehaviour
{
    [SerializeField] private float fuelAmount = 4f;
    [SerializeField] private int xpAmount = 1;
    [SerializeField] private float magnetRadius = 3f;
    [SerializeField] private float pickupRadius = 0.5f;
    [SerializeField] private float maxFlySpeed = 18f;
    [SerializeField] private float lifeTime = 25f;   // fades away if never collected

    private Transform player;
    private float flySpeed;
    private Vector3 baseScale;

    void Start()
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;
        baseScale = transform.localScale;
        fuelAmount = Balance.Current.emberFuel + RunData.EmberBonus;
        Destroy(gameObject, lifeTime);
    }

    void Update()
    {
        // Gentle pulsing glow
        float pulse = 1f + Mathf.Sin(Time.time * 6f + transform.position.x) * 0.12f;
        transform.localScale = baseScale * pulse;

        if (player == null || !player.gameObject.activeInHierarchy) return;

        float dist = Vector2.Distance(transform.position, player.position);

        // Magnet: once in range, accelerate towards the player
        if (dist < magnetRadius || flySpeed > 0f)
        {
            flySpeed = Mathf.Min(maxFlySpeed, flySpeed + 40f * Time.deltaTime);
            transform.position = Vector3.MoveTowards(transform.position, player.position, flySpeed * Time.deltaTime);
        }

        if (dist < pickupRadius)
        {
            Collect();
        }
    }

    void Collect()
    {
        if (player.TryGetComponent(out PlayerHealth health)) health.AddFuel(fuelAmount);
        FX.Burst(player.position, new Color(1f, 0.85f, 0.35f), 10, 3f, 0.5f, 0.14f);   // a little golden burst
        if (player.TryGetComponent(out LanternLight lanternLight)) lanternLight.Flash(new Color(1f, 0.9f, 0.5f), 0.3f);   // the lantern brightens as it refuels
        Sfx.Play(Sfx.Kind.Ember, 0.8f);
        if (player.TryGetComponent(out PlayerLevel level)) level.AddXP(xpAmount);
        Destroy(gameObject);
    }
}
