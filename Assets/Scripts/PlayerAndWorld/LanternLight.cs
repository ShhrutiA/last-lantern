using UnityEngine;
using UnityEngine.Rendering.Universal;

// LAST LANTERN: makes the world dark and gives the player a glowing lantern.
// The lantern's size follows the fuel in PlayerHealth: less fuel = smaller circle of light.
// It creates the light by itself, so you only need to add this component to the Player.
[RequireComponent(typeof(PlayerHealth))]
public class LanternLight : MonoBehaviour
{
    [Header("Lantern")]
    [SerializeField] private float intensity = 1.3f;
    [SerializeField] private float minRadius = 2f;    // radius when fuel is almost empty
    [SerializeField] private float maxRadius = 7f;    // radius when fuel is full
    [SerializeField] private float radiusSmoothing = 4f;

    [Header("Flicker")]
    [SerializeField] private float flickerSpeed = 6f;
    [SerializeField] private float flickerAmount = 0.06f;       // normal flicker
    [SerializeField] private float lowFuelFlickerAmount = 0.3f; // nervous flicker when fuel is low
    [SerializeField] private float lowFuelThreshold = 0.25f;

    private PlayerHealth fuel;
    private Light2D lantern;
    private float currentRadius;
    private float bonusRadius;
    private Color baseColor;
    private Color flashColor;
    private float flashLeft, flashTotal = 0.3f;   // permanent extra light from "Brighter Lantern" upgrades

    // Enemies read this: Shades are slowed down inside the light
    public float Radius => currentRadius;

    void Awake()
    {
        fuel = GetComponent<PlayerHealth>();
        GameSettings.ThemeColors colors = GameSettings.Colors;

        // 1) Darken the world: turn down the scene's Global Light 2D (the "moonlight")
        foreach (Light2D light in FindObjectsByType<Light2D>())
        {
            if (light.lightType == Light2D.LightType.Global)
            {
                light.intensity = GameSettings.WorldBrightness;
                light.color = colors.ambient;
            }
        }

        // 2) Create the lantern: a point light that is a child of the player
        GameObject lanternObj = new GameObject("Lantern Light");
        lanternObj.transform.SetParent(transform, false);

        lantern = lanternObj.AddComponent<Light2D>();
        lantern.lightType = Light2D.LightType.Point;
        lantern.color = colors.lantern;
        baseColor = colors.lantern;
        lantern.intensity = intensity;
        lantern.falloffIntensity = 0.6f;

        currentRadius = maxRadius;
        ApplyRadius(currentRadius);
    }

    void Update()
    {
        // Radius follows fuel (smoothly, so it shrinks/grows instead of jumping)
        float targetRadius = Mathf.Lerp(minRadius, maxRadius, fuel.FuelPercent) + bonusRadius;
        currentRadius = Mathf.Lerp(currentRadius, targetRadius, radiusSmoothing * Time.deltaTime);

        // Flicker like a real flame; flickers harder when fuel is running out.
        // High fuel: steady.  Low fuel: nervous.  CRITICAL (under 12%): wild flicker + a red warning pulse.
        bool critical = fuel.FuelPercent < 0.12f;
        float amount = critical ? lowFuelFlickerAmount * 1.8f : fuel.FuelPercent < lowFuelThreshold ? lowFuelFlickerAmount : flickerAmount;
        float noise = Mathf.PerlinNoise(Time.time * flickerSpeed, 0f) - 0.5f;   // -0.5..0.5
        float flicker = 1f + noise * 2f * amount;

        ApplyRadius(currentRadius * flicker);
        // Less fuel = a dimmer glow too (100% fuel -> full brightness, 0% -> about half)
        float brightness = Mathf.Lerp(0.55f, 1f, Mathf.Clamp01(fuel.FuelPercent / 0.6f));
        Color tint = baseColor;
        if (critical) tint = Color.Lerp(baseColor, new Color(1f, 0.25f, 0.2f), 0.5f + 0.5f * Mathf.Sin(Time.time * 9f));   // warning pulse

        // A short flash (taking damage = red, collecting an ember = gold + a brighter glow)
        float boost = 1f;
        if (flashLeft > 0f)
        {
            flashLeft -= Time.deltaTime;
            float k = Mathf.Clamp01(flashLeft / flashTotal);
            tint = Color.Lerp(tint, flashColor, k);
            boost = 1f + 0.6f * k;
        }
        lantern.color = tint;
        lantern.intensity = intensity * flicker * brightness * boost;
    }

    void ApplyRadius(float radius)
    {
        lantern.pointLightOuterRadius = radius;
        lantern.pointLightInnerRadius = radius * 0.25f;
    }

    // Quick colour flash: red when hurt, gold when refuelled
    public void Flash(Color color, float seconds = 0.3f)
    {
        flashColor = color;
        flashTotal = seconds;
        flashLeft = seconds;
    }

    // Upgrade: "Brighter Lantern"
    public void AddBonusRadius(float amount)
    {
        bonusRadius += amount;
    }
}
