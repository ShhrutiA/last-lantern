using UnityEngine;
using UnityEngine.Rendering.Universal;

// A dead beacon. Stand next to it and HOLD E to relight it (takes 6 seconds, and Shades keep coming!).
// If you step away the progress slowly fades. Once lit it glows, and refuels you when you stand near it.
public class MissionBeacon : MonoBehaviour
{
    private const float HoldSeconds = 6f;
    private const float UseRadius = 3.2f;
    private const float RefuelRadius = 4f;
    private const float RefuelPerSecond = 6f;

    private Transform player;
    private PlayerHealth playerHealth;
    private LanternLight lantern;
    private Light2D beaconLight;
    private GameObject flame, barBg;
    private Transform barFill;

    private float progress;
    private bool showingPrompt;

    public static bool ForceHold;   // test hook: lets the automated bot "hold E"

    public bool Lit { get; private set; }

    public void Setup(Transform playerT, PlayerHealth health, LanternLight lanternLight, Light2D light,
                      GameObject flameObj, GameObject barBackground, Transform barFillTransform)
    {
        player = playerT; playerHealth = health; lantern = lanternLight;
        beaconLight = light; flame = flameObj; barBg = barBackground; barFill = barFillTransform;
    }

    void Update()
    {
        if (player == null || !player.gameObject.activeInHierarchy) return;
        float dist = Vector2.Distance(player.position, transform.position);

        if (Lit)
        {
            // A lit beacon is a small safe spot: it refuels you
            if (dist < RefuelRadius && playerHealth != null) playerHealth.AddFuel(RefuelPerSecond * Time.deltaTime);
            float flicker = 1.5f + Mathf.PerlinNoise(Time.time * 4f, 3f) * 0.3f;
            beaconLight.intensity = flicker;
            return;
        }

        bool near = dist < UseRadius && !DialogueUI.IsOpen && !LevelUpUI.IsOpen && Time.timeScale > 0f;
        bool holding = near && (Input.GetKey(KeyCode.E) || ForceHold);

        if (holding) progress += Time.deltaTime / HoldSeconds;
        else progress = Mathf.Max(0f, progress - Time.deltaTime * 0.25f);

        // Prompt + progress bar
        if (GameHUD.Instance != null && near != showingPrompt)
        {
            GameHUD.Instance.SetPrompt(near ? "HOLD  E  to relight the Beacon" : null, this);
            showingPrompt = near;
        }
        bool showBar = progress > 0.01f;
        barBg.SetActive(showBar);
        barFill.gameObject.SetActive(showBar);
        float p = Mathf.Clamp01(progress);
        barFill.localScale = new Vector3(Mathf.Max(0.001f, 2.0f * p), barFill.localScale.y, 1);
        barFill.localPosition = new Vector3(-1.0f + p, barFill.localPosition.y, 0);
        beaconLight.intensity = 0.25f + p * 0.8f;

        if (progress >= 1f) Light();
    }

    void Light()
    {
        Lit = true;
        flame.SetActive(true);
        barBg.SetActive(false);
        barFill.gameObject.SetActive(false);
        beaconLight.pointLightOuterRadius = 9f;
        if (GameHUD.Instance != null) GameHUD.Instance.SetPrompt(null, this);
        if (playerHealth != null) playerHealth.AddFuel(40f);
        if (lantern != null) lantern.AddBonusRadius(0.5f);
        if (CameraFollow.Instance != null) CameraFollow.Instance.Shake(0.25f, 0.3f);
    }
}
