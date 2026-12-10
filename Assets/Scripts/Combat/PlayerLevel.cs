using UnityEngine;

// Tracks XP from embers. Each level needs a bit more XP than the last.
// On level up, the Level Up screen opens and the player picks an upgrade.
public class PlayerLevel : MonoBehaviour
{
    [SerializeField] private int baseXPToLevel = 5;
    [SerializeField] private int extraXPPerLevel = 4;

    private int level = 1;
    private int xp;

    public int Level => level;
    public int XP => xp;
    public int XPToNextLevel => baseXPToLevel + (level - 1) * extraXPPerLevel;

    void Start()
    {
        // Story Mode: carry your level and XP from night to night
        if (GameSettings.Mode == GameMode.Story) { level = RunData.Level; xp = RunData.XP; }
        RefreshHUD();
    }

    public void AddXP(int amount)
    {
        // At the maximum level, embers still refuel you but no more levels are given
        if (level >= Balance.MaxPlayerLevel) return;

        xp += amount;

        // A big pile of XP can give several levels at once (the loop ends at the level cap)
        while (xp >= XPToNextLevel && level < Balance.MaxPlayerLevel)
        {
            xp -= XPToNextLevel;
            level++;
            Sfx.Play(Sfx.Kind.LevelUp);
            if (LevelUpUI.Instance != null) LevelUpUI.Instance.QueueLevelUp();
        }

        RunData.Level = level;
        RunData.XP = xp;
        RefreshHUD();
    }

    void RefreshHUD()
    {
        if (GameHUD.Instance != null) GameHUD.Instance.SetXP(xp, XPToNextLevel, level);
    }
}
