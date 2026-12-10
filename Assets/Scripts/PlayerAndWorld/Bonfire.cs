using UnityEngine;
using UnityEngine.Rendering.Universal;

// The Bonfire at the centre of the world: the only safe place in the dark.
// - Shades cannot enter its safe zone (see Enemy.cs)
// - Standing near it refuels your lantern
// - Rescued wanderers come here to sit by the fire
public class Bonfire : MonoBehaviour
{
    public static Bonfire Instance;

    [SerializeField] private float safeRadius = 5f;
    [SerializeField] private float refuelPerSecond = 12f;

    [Header("Visuals")]
    [SerializeField] private Light2D fireLight;
    [SerializeField] private Transform flame;
    [SerializeField] private float flickerSpeed = 5f;

    private Transform player;
    private PlayerHealth playerHealth;
    private float baseIntensity;
    private float baseRadius;
    private Vector3 flameScale;
    private int seatsTaken;

    public float SafeRadius => safeRadius;

    // Tobin's gift: a bigger safe zone
    public void AddRadius(float amount) { safeRadius += amount; }

    void Awake()
    {
        Instance = this;
        if (fireLight != null)
        {
            baseIntensity = fireLight.intensity;
            baseRadius = fireLight.pointLightOuterRadius;
        }
        if (flame != null) flameScale = flame.localScale;
    }

    void Start()
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null)
        {
            player = p.transform;
            playerHealth = p.GetComponent<PlayerHealth>();
        }
    }

    void Update()
    {
        // Fire flicker: light and flame both wobble with Perlin noise
        float n = Mathf.PerlinNoise(Time.time * flickerSpeed, 3.7f);
        if (fireLight != null)
        {
            fireLight.intensity = baseIntensity * (0.85f + n * 0.3f);
            fireLight.pointLightOuterRadius = baseRadius * (0.95f + n * 0.1f);
        }
        if (flame != null)
        {
            flame.localScale = new Vector3(flameScale.x * (0.9f + n * 0.2f), flameScale.y * (0.85f + n * 0.3f), 1f);
        }

        // Refuel the lantern while the player is close
        if (player != null && player.gameObject.activeInHierarchy && IsInside(player.position))
        {
            playerHealth.AddFuel(refuelPerSecond * Time.deltaTime);
        }
    }

    public bool IsInside(Vector3 position)
    {
        return Vector2.Distance(position, transform.position) < safeRadius;
    }

    // Gives each rescued wanderer its own spot around the fire
    public Vector3 GetNextSeat()
    {
        float angle = 200f + seatsTaken * 65f;
        seatsTaken++;
        Vector3 offset = Quaternion.Euler(0, 0, angle) * Vector3.right * 1.8f;
        return transform.position + offset;
    }
}
