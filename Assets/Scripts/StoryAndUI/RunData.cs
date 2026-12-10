using System.Collections.Generic;

// Your progress during one Story run, carried from night to night:
// your level, XP and every upgrade you picked.
public static class RunData
{
    public static int Level = 1;
    public static int XP = 0;
    public static List<int> Upgrades = new List<int>();   // index of each upgrade picked, in order
    public static List<int> Allies = new List<int>();     // wanderers rescued on earlier nights (their gifts stay with you)

    // Pip's gift: every ember refuels a bit more
    public static float EmberBonus => Allies.Contains((int)AllyGift.Lucky) ? 1.5f : 0f;

    // A copy taken at the start of each night, so "Try Again" restarts the night fairly
    static int savedLevel = 1, savedXP;
    static List<int> savedUpgrades = new List<int>();
    static List<int> savedAllies = new List<int>();

    public static void Reset()
    {
        Level = 1;
        XP = 0;
        Upgrades.Clear();
        Allies.Clear();
        SaveCheckpoint();
    }

    public static void SaveCheckpoint()
    {
        savedLevel = Level;
        savedXP = XP;
        savedUpgrades = new List<int>(Upgrades);
        savedAllies = new List<int>(Allies);
    }

    public static void LoadCheckpoint()
    {
        Level = savedLevel;
        XP = savedXP;
        Upgrades = new List<int>(savedUpgrades);
        Allies = new List<int>(savedAllies);
    }
}
