using UnityEngine;

// Spawns Shades just outside the camera view.
// All numbers come from Balance.cs. Safety limits:
//  - never more than "maxAlive" Shades at once (the spawn timer simply waits)
//  - difficulty ramps up and then stops rising
//  - Stop() ends spawning completely (used at dawn, on game over and during the boss fight)
public class EnemySpawner : MonoBehaviour
{
    public static EnemySpawner Instance;

    [SerializeField] private GameObject enemyPrefab;
    [SerializeField] private Camera targetCamera;
    [SerializeField] private float spawnMargin = 2.0f;
    [SerializeField] private Color eliteColor = new Color(0.85f, 0.2f, 0.35f);

    private BalancePlan plan;
    private float timer;
    private float elapsed;
    private bool spawning = true;
    private int aliveCount;
    private float recountTimer;

    public bool IsSpawning => spawning;
    public GameObject EnemyPrefab => enemyPrefab;

    // Start spawning again (used after the tutorial's quiet start)
    public void Resume() { spawning = true; }

    // The boss calls a fixed number of helpers around itself (a one-off, not a loop)
    public void SpawnExtra(int count, Vector3 around)
    {
        for (int i = 0; i < count; i++)
        {
            Vector3 pos = around + (Vector3)(Random.insideUnitCircle.normalized * 3f);
            GameObject e = Instantiate(enemyPrefab, pos, Quaternion.identity);
            float d = Balance.Difficulty(elapsed, plan);
            e.GetComponent<EnemyHealth>().SetMaxHealth(Mathf.Lerp(plan.enemyHealth0, plan.enemyHealth1, d));
            e.GetComponent<Enemy>().SetBaseSpeed(Mathf.Lerp(plan.enemySpeed0, plan.enemySpeed1, d));
        }
    }

    private void Awake()
    {
        Instance = this;
        plan = Balance.Current;
        if (targetCamera == null) targetCamera = Camera.main;
    }

    private void Update()
    {
        if (!spawning || enemyPrefab == null || targetCamera == null) return;

        elapsed += Time.deltaTime;
        float difficulty = Balance.Difficulty(elapsed, plan);
        float interval = Mathf.Lerp(plan.spawnInterval0, plan.spawnInterval1, difficulty);
        int maxAlive = Mathf.RoundToInt(Mathf.Lerp(plan.maxAlive0, plan.maxAlive1, difficulty));

        // Count the living Shades twice a second (cheaper than every frame)
        recountTimer -= Time.deltaTime;
        if (recountTimer <= 0f)
        {
            recountTimer = 0.5f;
            aliveCount = GameObject.FindGameObjectsWithTag("Enemy").Length;
        }

        timer += Time.deltaTime;
        if (timer >= interval && aliveCount < maxAlive)
        {
            timer = 0f;
            Spawn(difficulty);
            aliveCount++;
        }
    }

    // Stop spawning. If clearExisting is true, all Shades vanish in a burst of light (dawn).
    public void Stop(bool clearExisting)
    {
        spawning = false;
        if (!clearExisting) return;
        foreach (GameObject e in GameObject.FindGameObjectsWithTag("Enemy"))
        {
            EnemyHealth h = e.GetComponent<EnemyHealth>();
            if (h != null) h.Banish(); else Destroy(e);
        }
    }

    private void Spawn(float difficulty)
    {
        float halfHeight = targetCamera.orthographicSize;
        float halfWidth = halfHeight * targetCamera.aspect;
        Vector3 camCenter = targetCamera.transform.position;

        float angle = Random.Range(0f, Mathf.PI * 2f);
        float x = camCenter.x + Mathf.Cos(angle) * (halfWidth + spawnMargin);
        float y = camCenter.y + Mathf.Sin(angle) * (halfHeight + spawnMargin);

        GameObject enemy = Instantiate(enemyPrefab, new Vector3(x, y, 0f), Quaternion.identity);

        float health = Mathf.Lerp(plan.enemyHealth0, plan.enemyHealth1, difficulty);
        float speed = Mathf.Lerp(plan.enemySpeed0, plan.enemySpeed1, difficulty);
        enemy.GetComponent<EnemyHealth>().SetMaxHealth(health);
        enemy.GetComponent<Enemy>().SetBaseSpeed(speed);

        // Sometimes an elite: bigger, slower, tougher, drops 3 embers. Limited to maxElitesAlive.
        if (elapsed > plan.eliteStartTime && Random.value < plan.eliteChance && CountElites() < plan.maxElitesAlive)
        {
            enemy.transform.localScale *= 1.8f;
            enemy.GetComponent<Enemy>().SetSpeedMultiplier(0.75f);
            enemy.GetComponent<EnemyHealth>().MakeElite(4f, 3, eliteColor);
        }
    }

    private int CountElites()
    {
        int count = 0;
        foreach (EnemyHealth h in FindObjectsByType<EnemyHealth>())
            if (h.IsElite) count++;
        return count;
    }
}
