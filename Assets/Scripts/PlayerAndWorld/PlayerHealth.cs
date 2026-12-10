using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// LAST LANTERN: the player's health IS the lantern's fuel.
// Fuel slowly burns away over time, and every enemy hit costs a chunk.
// Embers dropped by enemies refill it (AddFuel). Fuel hits 0 = the light goes out.
[RequireComponent(typeof(SpriteRenderer))]
public class PlayerHealth : MonoBehaviour
{
    [Header("Lantern Fuel")]
    [SerializeField] private float maxFuel = 100f;
    [SerializeField] private float drainPerSecond = 1.5f; // the lantern always burns
    [SerializeField] private float fuelPerHit = 15f;      // cost of one enemy hit

    [Header("After Getting Hit")]
    [SerializeField] private float invincibilityDuration = 1.0f;
    [SerializeField] private float blinkInterval = 0.1f;

    [Header("UI")]
    [SerializeField] private Slider healthSlider;

    private float currentFuel;
    private bool isInvincible;
    private SpriteRenderer spriteRenderer;
    private PlayerMovement movement;

    public float CurrentFuel => currentFuel;
    public float MaxFuel => maxFuel;
    public float FuelPercent => currentFuel / maxFuel;   // 0..1, used by LanternLight

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        movement = GetComponent<PlayerMovement>();
        // The numbers come from Balance.cs so the whole game is tuned in one place
        BalancePlan plan = Balance.Current;
        maxFuel = Balance.PlayerMaxFuel;
        drainPerSecond = plan.lanternDrainPerSecond;
        fuelPerHit = plan.fuelPerHit;
        invincibilityDuration = Balance.PlayerInvincibleSeconds;

        currentFuel = maxFuel;
        UpdateHealthUI();
    }

    private void Update()
    {
        // The lantern burns fuel every second, so the player can never just stand still.
        LoseFuel(drainPerSecond * Time.deltaTime);
    }

    // Gifts and blessings can make the lantern burn slower (0.75 = 25% slower)
    public void ScaleDrain(float factor) { drainPerSecond *= factor; }

    // Called by Enemy on contact. "amount" = number of hits.
    public void TakeDamage(int amount)
    {
        if (isInvincible || currentFuel <= 0 || amount <= 0) return;
        if (movement != null && movement.IsDashing) return;   // dashing through enemies is safe

        LoseFuel(amount * fuelPerHit);
        Sfx.Play(Sfx.Kind.Hurt);
        FX.Burst(transform.position, new Color(1f, 0.3f, 0.25f), 10, 3f, 0.4f, 0.14f);
        if (TryGetComponent(out LanternLight lanternLight)) lanternLight.Flash(new Color(1f, 0.15f, 0.1f), 0.35f);   // the lantern flashes red
        if (CameraFollow.Instance != null) CameraFollow.Instance.Shake(0.3f, 0.25f);
        if (currentFuel > 0) StartCoroutine(InvincibilityRoutine());
    }

    // The Lantern Burst pays with fuel. Returns false (and spends nothing) if there is not enough.
    public bool TrySpendFuel(float amount)
    {
        if (currentFuel <= amount) return false;
        LoseFuel(amount);
        return true;
    }

    // Called by embers and the Bonfire to refill the lantern.
    public void AddFuel(float amount)
    {
        currentFuel = Mathf.Min(maxFuel, currentFuel + amount);
        UpdateHealthUI();
    }

    private void LoseFuel(float amount)
    {
        if (currentFuel <= 0) return;

        currentFuel = Mathf.Max(0, currentFuel - amount);
        UpdateHealthUI();

        if (currentFuel == 0)
        {
            // The light went out: hide the player and tell the GameManager
            gameObject.SetActive(false);
            if (GameManager.Instance != null) GameManager.Instance.GameOver();
        }
    }

    private IEnumerator InvincibilityRoutine()
    {
        isInvincible = true;
        float elapsed = 0f;
        bool visible = true;

        while (elapsed < invincibilityDuration)
        {
            visible = !visible;
            Color c = spriteRenderer.color;
            c.a = visible ? 1f : 0.35f;
            spriteRenderer.color = c;

            yield return new WaitForSeconds(blinkInterval);
            elapsed += blinkInterval;
        }

        Color restored = spriteRenderer.color;
        restored.a = 1f;
        spriteRenderer.color = restored;
        isInvincible = false;
    }

    private void UpdateHealthUI()
    {
        if (healthSlider != null)
        {
            healthSlider.maxValue = maxFuel;
            healthSlider.value = currentFuel;
        }
    }
}
