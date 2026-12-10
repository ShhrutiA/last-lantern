using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// The "LEVEL UP!" screen: pauses the game and shows 3 random upgrade cards.
public class LevelUpUI : MonoBehaviour
{
    public static LevelUpUI Instance;

    [SerializeField] private GameObject panel;
    [SerializeField] private Button[] cardButtons;   // 3 cards
    [SerializeField] private Text[] cardTitles;
    [SerializeField] private Text[] cardDescriptions;

    [Header("Player references")]
    [SerializeField] private NearestEnemyShooter sparkBolt;
    [SerializeField] private AreaPulseWeapon lanternFlare;
    [SerializeField] private LanternLight lantern;
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private PlayerMovement playerMovement;

    // One upgrade = a title, a description and what it does when picked
    private class Upgrade
    {
        public string title;
        public string description;
        public System.Action apply;
        public bool unlimited;   // unlimited upgrades never run out (used for the refuel option)
        public int timesPicked;
        public int index;
    }

    private readonly List<Upgrade> allUpgrades = new List<Upgrade>();
    private int pendingLevelUps;

    public static bool IsOpen { get; private set; }

    void Awake()
    {
        Instance = this;
        IsOpen = false;
        panel.SetActive(false);

        allUpgrades.Add(new Upgrade
        {
            title = "Spark Bolt",
            description = "Bolts hit harder and fire faster",
            apply = () => sparkBolt.LevelUp()
        });
        allUpgrades.Add(new Upgrade
        {
            title = "Lantern Flare",
            description = "Bigger, stronger pulse of light",
            apply = () => lanternFlare.LevelUp()
        });
        allUpgrades.Add(new Upgrade
        {
            title = "Brighter Lantern",
            description = "+1 light radius and refuel 30",
            apply = () => { lantern.AddBonusRadius(1f); playerHealth.AddFuel(30f); }
        });
        allUpgrades.Add(new Upgrade
        {
            title = "Swift Boots",
            description = "Move 10% faster, dash more often",
            apply = () =>
            {
                playerMovement.moveSpeed *= 1.10f;
                playerMovement.dashCooldown *= 0.88f;
            }
        });
        allUpgrades.Add(new Upgrade
        {
            title = "Ember Heart",
            description = "Instantly refuel your lantern by 40",
            unlimited = true,
            apply = () => playerHealth.AddFuel(40f)
        });
    }

    // Later nights: re-apply the upgrades picked earlier in this Story run
    System.Collections.IEnumerator Start()
    {
        for (int i = 0; i < allUpgrades.Count; i++) allUpgrades[i].index = i;
        if (GameSettings.Mode != GameMode.Story) yield break;
        yield return null;   // let the other scripts finish their own setup first
        foreach (int i in RunData.Upgrades)
        {
            allUpgrades[i].apply();
            allUpgrades[i].timesPicked++;
        }
    }

    public void QueueLevelUp()
    {
        pendingLevelUps++;
        if (!IsOpen) Open();
    }

    void Open()
    {
        IsOpen = true;
        Time.timeScale = 0f;   // pause the game while choosing
        panel.SetActive(true);
        if (CameraFollow.Instance != null) CameraFollow.Instance.Shake(0.15f, 0.2f);

        // Only offer upgrades that are not maxed out yet (each can be taken MaxUpgradeStacks times)
        List<Upgrade> choices = new List<Upgrade>();
        foreach (Upgrade u in allUpgrades)
            if (u.unlimited || u.timesPicked < Balance.MaxUpgradeStacks) choices.Add(u);

        // Shuffle and show up to 3
        for (int i = 0; i < choices.Count; i++)
        {
            int j = Random.Range(i, choices.Count);
            (choices[i], choices[j]) = (choices[j], choices[i]);
        }

        for (int i = 0; i < cardButtons.Length; i++)
        {
            bool hasChoice = i < choices.Count;
            cardButtons[i].gameObject.SetActive(hasChoice);
            if (!hasChoice) continue;

            Upgrade upgrade = choices[i];
            cardTitles[i].text = upgrade.unlimited || upgrade.timesPicked == 0
                ? upgrade.title
                : upgrade.title + "  (" + upgrade.timesPicked + "/" + Balance.MaxUpgradeStacks + ")";
            cardDescriptions[i].text = upgrade.description;

            cardButtons[i].onClick.RemoveAllListeners();
            cardButtons[i].onClick.AddListener(() => Choose(upgrade));
        }
    }

    void Choose(Upgrade upgrade)
    {
        upgrade.apply();
        upgrade.timesPicked++;
        RunData.Upgrades.Add(upgrade.index);
        pendingLevelUps--;

        if (pendingLevelUps > 0)
        {
            Open();   // more level-ups waiting: show new cards
            return;
        }

        panel.SetActive(false);
        IsOpen = false;
        Time.timeScale = 1f;
    }
}
