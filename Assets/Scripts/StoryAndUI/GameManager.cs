using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Runs one night (Story Mode) or one Endless run: places the wanderer, plays the Keeper's intro,
// counts down the night timer, applies the player's class perk, and handles Pause, Dawn, Game Over and Victory.
public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    [Header("Wanderers")]
    [SerializeField] private Wanderer wandererPrefab;
    [SerializeField] private WandererData[] wanderers;   // ScriptableObject assets: Mira, Tobin, Pip

    [Header("Intro")]
    [SerializeField] private NPCDialogue keeper;

    [Header("Screens")]
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private GameObject victoryPanel;
    [SerializeField] private Text gameOverStats;
    [SerializeField] private Text victoryStats;

    [Header("Buttons")]
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button[] restartButtons;
    [SerializeField] private Button[] menuButtons;

    private bool isOver;
    private bool isPaused;
    private GameObject dawnPanel;
    private Text dawnStats;

    public float ElapsedTime { get; private set; }
    public float TimeLeft { get; private set; } = -1f;   // Story Mode: seconds until the darkness wins
    public int Kills { get; private set; }
    public int Rescued { get; private set; }
    public bool IsOver => isOver;

    public string WandererNameFor(int night) => wanderers[Mathf.Clamp(night - 1, 0, wanderers.Length - 1)].displayName;

    void Awake()
    {
        Instance = this;
        CombatTime.ForceReset();
        Time.timeScale = 1f;
        SettingsData.Load();
        CharacterData.Load();

        pausePanel.SetActive(false);
        gameOverPanel.SetActive(false);
        victoryPanel.SetActive(false);

        resumeButton.onClick.AddListener(TogglePause);
        foreach (Button b in restartButtons) b.onClick.AddListener(Restart);
        foreach (Button b in menuButtons) b.onClick.AddListener(GoToMenu);

        if (GameSettings.Mode == GameMode.Story) TimeLeft = Balance.NightSeconds;
    }

    void Start()
    {
        ApplyClassPerk();
        Sfx.StartAmbience();
        if (GameSettings.Mode == GameMode.Story && GameSettings.Night == 2) IcePatch.Scatter(9);   // Night 2: slippery ice patches
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null && playerObj.GetComponent<LanternBurst>() == null) { playerObj.AddComponent<LanternBurst>(); playerObj.AddComponent<PlayerMelee>(); }   // Q ability
        if (GameSettings.Mode == GameMode.Story) SpawnWanderer();
        SetKeeperLines();
        if (keeper != null) keeper.OnDialogueFinished += OfferBlessing;
        BuildDawnPanel();
        StartCoroutine(PlayIntro());
    }

    // ───────────────────────── setup ─────────────────────────

    void ApplyClassPerk()
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p == null) return;

        switch (CharacterData.ClassIndex)
        {
            case 0:   // Scout: quick on their feet
                PlayerMovement move = p.GetComponent<PlayerMovement>();
                move.moveSpeed *= 1.12f;
                move.dashCooldown *= 0.8f;
                break;
            case 1:   // Keeper: a brighter flame
                LanternLight lantern = p.GetComponent<LanternLight>();
                if (lantern != null) lantern.AddBonusRadius(1f);
                break;
            default:  // Hunter: sparks hit harder
                NearestEnemyShooter bolt = p.GetComponent<NearestEnemyShooter>();
                if (bolt != null) bolt.MultiplyDamage(1.4f);
                break;
        }
    }

    void SpawnWanderer()
    {
        // Allies rescued on earlier nights are already sitting by the fire, and their gifts are active
        foreach (int ally in RunData.Allies)
        {
            Wanderer seated = CreateWanderer(wanderers[ally], Vector3.zero);
            seated.StartRescued();
            ApplyGift(wanderers[ally].gift, false);
        }

        int i = Mathf.Clamp(GameSettings.Night - 1, 0, wanderers.Length - 1);
        float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
        Vector3 pos = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * wanderers[i].distanceFromFire;
        Wanderer lost = CreateWanderer(wanderers[i], pos);
        if (GameSettings.Night == 1) ShadowGuardian.Spawn(lost);   // Night 1: a guardian holds Mira (1v1 COMBAT TIME)
    }

    Wanderer CreateWanderer(WandererData data, Vector3 pos)
    {
        Wanderer w = Instantiate(wandererPrefab, pos, Quaternion.identity);
        w.name = "Wanderer - " + data.displayName;
        NPCDialogue d = w.GetComponent<NPCDialogue>();
        d.npcName = data.displayName;
        d.lines = data.storyLines;
        string hero = CharacterData.DisplayName;
        w.followingLines = new[] { "Lead the way, " + hero + ". I'm right behind you." };
        w.rescuedLines = new[] { "Thank you, " + hero + "... it's so warm here.  (" + data.giftDescription + ")" };

        CharacterLook look = w.GetComponent<CharacterLook>();
        if (look != null)
        {
            look.colorIndex = data.colorIndex;
            look.hatIndex = data.hatIndex;
            look.eyesIndex = data.eyesIndex;
        }
        return w;
    }

    // The gift a rescued wanderer gives you for the rest of the run
    void ApplyGift(AllyGift gift, bool announce)
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        switch (gift)
        {
            case AllyGift.Warmth:
                if (p != null) p.GetComponent<PlayerHealth>().ScaleDrain(0.75f);
                break;
            case AllyGift.Shelter:
                if (Bonfire.Instance != null) Bonfire.Instance.AddRadius(1.5f);
                break;
            case AllyGift.Lucky:
                break;   // handled by RunData.EmberBonus (read by every Ember)
        }
    }

    // ── The Keeper's nightly blessing (a dialogue choice) ──
    bool blessingOffered;

    void OfferBlessing()
    {
        if (blessingOffered || DialogueUI.Instance == null) return;
        blessingOffered = true;
        DialogueUI.Instance.ShowChoice("The Keeper", "Choose a blessing for tonight, " + CharacterData.DisplayName + ".",
            new[]
            {
                "Warmth  -  your lantern burns 20% slower",
                "Sharpness  -  your sparks hit 25% harder",
                "Swiftness  -  move 10% faster and dash more often"
            },
            ApplyBlessing);
    }

    void ApplyBlessing(int choice)
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p == null) return;
        switch (choice)
        {
            case 0: p.GetComponent<PlayerHealth>().ScaleDrain(0.8f); break;
            case 1:
                NearestEnemyShooter bolt = p.GetComponent<NearestEnemyShooter>();
                if (bolt != null) bolt.MultiplyDamage(1.25f);
                break;
            default:
                PlayerMovement move = p.GetComponent<PlayerMovement>();
                move.moveSpeed *= 1.1f;
                move.dashCooldown *= 0.85f;
                break;
        }
        ShowMessage("Blessing received");
    }

    void SetKeeperLines()
    {
        if (keeper == null) return;
        string hero = CharacterData.DisplayName;

        if (GameSettings.Mode == GameMode.Endless)
        {
            keeper.lines = new[]
            {
                "No missions tonight, " + hero + ". Just survive.",
                "The Shades never stop coming. How long can your light last?",
                "(WASD to move,  SPACE to dash.  Collect embers to keep your lantern burning!)"
            };
            return;
        }

        switch (GameSettings.Night)
        {
            case 1:
                keeper.lines = new[]
                {
                    "Ah, " + hero + ", you're awake. The Long Night has swallowed the world. This fire is all that's left.",
                    "Your lantern's light is your life. The Shades fear it... but it burns low fast.",
                    "Mira is lost out there. Find her, bring her home, and finish the missions on your list before the darkness wins.",
                    "(Follow the golden arrow.  Missions are listed on the right.)"
                };
                break;
            case 2:
                keeper.lines = new[]
                {
                    "You survived the forest, " + hero + ". But the cold is rising. This is the Frozen Wastes.",
                    "Old Tobin is out there somewhere. And the old Beacon must be relit, or we'll lose our way.",
                    "The Shades are stronger now. Keep your lantern burning."
                };
                break;
            default:
                keeper.lines = new[]
                {
                    "The last night, " + hero + ". The Crimson Hollow. Little Pip is lost out there... and something far worse.",
                    "Gather firewood, relight the Beacon, and bring Pip home.",
                    "Then the Hollow King will come for us. Be brave. The whole camp is counting on you."
                };
                break;
        }
    }

    IEnumerator PlayIntro()
    {
        // Night 1 starts quietly: no Shades until the tutorial reaches the fighting step
        if (GameSettings.Mode == GameMode.Story && GameSettings.Night == 1 && EnemySpawner.Instance != null)
            EnemySpawner.Instance.Stop(false);

        yield return new WaitForSeconds(0.6f);
        if (keeper != null) keeper.Talk();
    }

    // ───────────────────────── every frame ─────────────────────────

    void Update()
    {
        if (isOver) return;

        if (Input.GetKeyDown(KeyCode.Escape) && !DialogueUI.IsOpen && !LevelUpUI.IsOpen)
        {
            TogglePause();
        }

        ElapsedTime += Time.deltaTime;   // stops automatically while paused (timeScale = 0)

        // The darkness is closing in
        if (TimeLeft > 0f && !DialogueUI.IsOpen && !TutorialGuide.Active)
        {
            TimeLeft -= Time.deltaTime;
            if (TimeLeft <= 0f)
            {
                TimeLeft = 0f;
                GameOver("The darkness has won this night...");
            }
        }
    }

    public void AddKill() { Kills++; }

    public void ShowMessage(string text)
    {
        if (GameHUD.Instance != null) GameHUD.Instance.ShowMessage(text);
    }

    public void WandererRescued(string wandererName)
    {
        Rescued++;
        for (int i = 0; i < wanderers.Length; i++)
        {
            if (wanderers[i].displayName != wandererName) continue;
            if (!RunData.Allies.Contains(i)) RunData.Allies.Add(i);
            ApplyGift(wanderers[i].gift, true);
            ShowMessage(wandererName + " is safe!  Gift: " + wanderers[i].giftDescription);
            return;
        }
        ShowMessage(wandererName + " is safe by the fire!");
    }

    // ───────────────────────── end of a night ─────────────────────────

    // All missions finished
    public void NightComplete()
    {
        if (isOver) return;
        isOver = true;
        StartCoroutine(DawnRoutine());
    }

    IEnumerator DawnRoutine()
    {
        if (EnemySpawner.Instance != null) EnemySpawner.Instance.Stop(true);   // Shades melt away in the light
        ShowMessage("DAWN BREAKS");
        yield return new WaitForSeconds(1.6f);
        Time.timeScale = 0f;

        if (GameSettings.Night >= GameSettings.TotalNights)
        {
            victoryStats.text = StatsText();
            victoryPanel.SetActive(true);
        }
        else
        {
            dawnStats.text = StatsText();
            dawnPanel.SetActive(true);
        }
    }

    public void GameOver(string reason = null)
    {
        if (isOver) return;
        isOver = true;
        StartCoroutine(ShowGameOver(reason));
    }

    IEnumerator ShowGameOver(string reason)
    {
        if (CameraFollow.Instance != null) CameraFollow.Instance.Shake(0.5f, 0.6f);
        if (EnemySpawner.Instance != null) EnemySpawner.Instance.Stop(false);
        yield return new WaitForSeconds(1.2f);   // let the darkness sink in
        Time.timeScale = 0f;

        string extra = "";
        if (GameSettings.Mode == GameMode.Endless && ElapsedTime > SettingsData.BestEndlessTime)
        {
            SettingsData.BestEndlessTime = ElapsedTime;
            extra = "\nNEW BEST TIME!";
        }
        gameOverStats.text = (string.IsNullOrEmpty(reason) ? "Your light went out." : reason) + "\n\n" + StatsText() + extra;
        gameOverPanel.SetActive(true);
    }

    string StatsText()
    {
        int t = Mathf.FloorToInt(ElapsedTime);
        string s = "Time  " + (t / 60).ToString("00") + ":" + (t % 60).ToString("00") +
                   "\nShades defeated  " + Kills;
        if (GameSettings.Mode == GameMode.Story)
            s = GameSettings.NightTitle + "\n" + s + "\nWanderers saved  " + GameSettings.Night + " / " + GameSettings.TotalNights;
        else
            s += "\nBest time  " + (Mathf.FloorToInt(Mathf.Max(SettingsData.BestEndlessTime, ElapsedTime)) / 60).ToString("00") +
                 ":" + (Mathf.FloorToInt(Mathf.Max(SettingsData.BestEndlessTime, ElapsedTime)) % 60).ToString("00");
        return s;
    }

    // The "Dawn" screen between nights, built in code
    void BuildDawnPanel()
    {
        Canvas canvas = UIKit.MakeCanvas("DawnCanvas", 40);
        dawnPanel = canvas.gameObject;
        var c = new Vector2(0.5f, 0.5f);
        UIKit.Panel(canvas.transform, "Dim", new Color(0.02f, 0.02f, 0.05f, 0.9f), c, Vector2.zero, new Vector2(2400, 1400));
        UIKit.Label(canvas.transform, "DAWN BREAKS", 100, new Color(1f, 0.85f, 0.45f), TextAnchor.MiddleCenter, c, new Vector2(0, 300), new Vector2(1500, 130));
        UIKit.Label(canvas.transform, "The Shades melt away in the light. You survived the night!", 36, Color.white, TextAnchor.MiddleCenter, c, new Vector2(0, 210), new Vector2(1500, 50));
        dawnStats = UIKit.Label(canvas.transform, "", 34, new Color(1, 1, 1, 0.9f), TextAnchor.MiddleCenter, c, new Vector2(0, 40), new Vector2(1200, 220));
        string next = "CONTINUE TO NIGHT " + (GameSettings.Night + 1);
        var cont = UIKit.Button(canvas.transform, next, 40, c, new Vector2(0, -200), new Vector2(720, 100), NextNight);
        cont.image.color = new Color(1f, 0.6f, 0.2f, 0.95f);
        UIKit.Button(canvas.transform, "Main Menu", 32, c, new Vector2(0, -320), new Vector2(320, 70), GoToMenu);
        dawnPanel.SetActive(false);
    }

    void NextNight()
    {
        GameSettings.Night++;
        RunData.SaveCheckpoint();   // "Try Again" on the next night returns to this point
        Time.timeScale = 1f;
        SceneManager.LoadScene("Game");
    }

    // ───────────────────────── pause / restart ─────────────────────────

    void TogglePause()
    {
        isPaused = !isPaused;
        pausePanel.SetActive(isPaused);
        Time.timeScale = isPaused ? 0f : 1f;
    }

    void Restart()
    {
        Time.timeScale = 1f;
        if (GameSettings.Mode == GameMode.Story) RunData.LoadCheckpoint();   // same level and upgrades as at the start of this night
        else RunData.Reset();
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    void GoToMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("MainMenu");
    }
}
