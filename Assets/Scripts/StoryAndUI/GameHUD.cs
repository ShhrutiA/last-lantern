using UnityEngine;
using UnityEngine.UI;

// The on-screen info during play: XP bar, level, timer, kills, wanderers saved,
// "Press E" hints, pop-up messages and a warning when the lantern is almost out.
public class GameHUD : MonoBehaviour
{
    public static GameHUD Instance;

    [SerializeField] private Slider xpBar;
    [SerializeField] private Text levelText;
    [SerializeField] private Text timerText;
    [SerializeField] private Text killsText;
    [SerializeField] private Text wanderersText;
    [SerializeField] private Text promptText;
    [SerializeField] private Text messageText;
    [SerializeField] private Text lowFuelText;
    [SerializeField] private PlayerHealth playerHealth;

    private Object promptOwner;   // which NPC is currently showing the prompt
    private float messageTimer;

    void Awake()
    {
        Instance = this;
        promptText.text = "";
        messageText.text = "";
    }

    void Update()
    {
        GameManager gm = GameManager.Instance;
        if (gm != null)
        {
            bool story = gm.TimeLeft >= 0f;
            int t = Mathf.FloorToInt(story ? gm.TimeLeft : gm.ElapsedTime);
            timerText.text = (story ? "Darkness wins in  " : "Survived  ") + (t / 60).ToString("00") + ":" + (t % 60).ToString("00");
            timerText.color = story && gm.TimeLeft < 60f ? new Color(1f, 0.35f, 0.3f) : Color.white;
            killsText.text = "Shades  " + gm.Kills;
            wanderersText.text = story ? "Night  " + GameSettings.Night + " / " + GameSettings.TotalNights : "Endless Night";
        }

        // Flashing warning when fuel is low
        bool low = playerHealth != null && playerHealth.FuelPercent < 0.25f && playerHealth.CurrentFuel > 0f;
        lowFuelText.enabled = low && Mathf.Repeat(Time.unscaledTime, 0.8f) < 0.5f;

        // Pop-up messages fade after a few seconds
        if (messageTimer > 0f)
        {
            messageTimer -= Time.unscaledDeltaTime;
            Color c = messageText.color;
            c.a = Mathf.Clamp01(messageTimer);
            messageText.color = c;
        }
    }

    public void SetXP(int xp, int xpNeeded, int level)
    {
        xpBar.maxValue = xpNeeded;
        xpBar.value = xp;
        levelText.text = "LV " + level;
    }

    // owner = the NPC asking. Only the owner can clear its own prompt.
    public void SetPrompt(string text, Object owner)
    {
        if (string.IsNullOrEmpty(text))
        {
            if (promptOwner == owner)
            {
                promptText.text = "";
                promptOwner = null;
            }
            return;
        }
        promptText.text = text;
        promptOwner = owner;
    }

    public void ShowMessage(string text)
    {
        messageText.text = text;
        messageTimer = 3f;
    }
}
