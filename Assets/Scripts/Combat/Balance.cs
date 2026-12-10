using UnityEngine;

// ALL the game-balance numbers live here, in one place.
// To make the game easier or harder, change numbers in this file only.
//
// Design rules (so nothing can spiral out of control):
//  1. Enemies alive at once are CAPPED (maxAlive). Spawning pauses when the cap is reached.
//  2. Enemies are always slower than the player (player 8, enemies 3 - 4.2), and dashing makes you immune.
//  3. Difficulty ramps up over "rampSeconds" and then STOPS rising (it never grows forever).
//  4. Fuel is balanced: embers from kills roughly cover the lantern's drain, so fighting keeps you alive
//     but ignoring Shades and wandering around does not.
//  5. Every upgrade can be taken only 3 times, and the player level is capped, so power can't run away.
//  6. The number of Shades you must banish for a mission is far below what can spawn, so it can't get stuck.
public struct BalancePlan
{
    // Spawning
    public float spawnInterval0, spawnInterval1;   // seconds between spawns: start → fully ramped
    public int maxAlive0, maxAlive1;               // enemies alive at once: start → fully ramped
    public float rampSeconds;                      // time to reach full difficulty

    // Enemy strength
    public float enemyHealth0, enemyHealth1;
    public float enemySpeed0, enemySpeed1;
    public float eliteChance, eliteStartTime;
    public int maxElitesAlive;

    // Player economy
    public float lanternDrainPerSecond;   // fuel burned each second
    public float fuelPerHit;              // fuel lost when a Shade touches you
    public float emberFuel;               // fuel gained per ember

    // Missions
    public int banishTarget;              // "Banish X Shades" mission
}

public static class Balance
{
    public const float PlayerMaxFuel = 100f;
    public const float PlayerInvincibleSeconds = 1.2f;    // after a hit (and dashing is also safe)
    public const int MaxPlayerLevel = 8;
    public const int MaxUpgradeStacks = 3;                // each upgrade can be picked at most 3 times
    public const float MaxSpawnDistanceFromPlayer = 40f;  // Shades further away than this are removed

    // Night 1: gentle introduction.  Night 2: busier and tougher.  Night 3: dangerous, then the boss.
    static readonly BalancePlan Night1 = new BalancePlan
    {
        spawnInterval0 = 2.4f, spawnInterval1 = 1.8f, rampSeconds = 150f,
        maxAlive0 = 6, maxAlive1 = 10,
        enemyHealth0 = 30f, enemyHealth1 = 30f,
        enemySpeed0 = 2.8f, enemySpeed1 = 3.1f,
        eliteChance = 0f, eliteStartTime = 9999f, maxElitesAlive = 0,
        lanternDrainPerSecond = 1.2f, fuelPerHit = 10f, emberFuel = 4f,
        banishTarget = 12
    };

    static readonly BalancePlan Night2 = new BalancePlan
    {
        spawnInterval0 = 2.2f, spawnInterval1 = 1.7f, rampSeconds = 150f,
        maxAlive0 = 7, maxAlive1 = 11,
        enemyHealth0 = 38f, enemyHealth1 = 45f,
        enemySpeed0 = 3.1f, enemySpeed1 = 3.5f,
        eliteChance = 0.08f, eliteStartTime = 40f, maxElitesAlive = 1,
        lanternDrainPerSecond = 1.4f, fuelPerHit = 10f, emberFuel = 5f,
        banishTarget = 20
    };

    static readonly BalancePlan Night3 = new BalancePlan
    {
        spawnInterval0 = 1.9f, spawnInterval1 = 1.4f, rampSeconds = 150f,
        maxAlive0 = 9, maxAlive1 = 14,
        enemyHealth0 = 40f, enemyHealth1 = 48f,
        enemySpeed0 = 3.1f, enemySpeed1 = 3.5f,
        eliteChance = 0.1f, eliteStartTime = 30f, maxElitesAlive = 2,
        lanternDrainPerSecond = 1.7f, fuelPerHit = 11f, emberFuel = 5f,
        banishTarget = 28
    };

    // Endless: starts easy and ramps over 10 minutes, then holds steady (the cap stops it getting impossible)
    static readonly BalancePlan Endless = new BalancePlan
    {
        spawnInterval0 = 2.2f, spawnInterval1 = 0.9f, rampSeconds = 600f,
        maxAlive0 = 8, maxAlive1 = 26,
        enemyHealth0 = 30f, enemyHealth1 = 65f,
        enemySpeed0 = 3.0f, enemySpeed1 = 4.2f,
        eliteChance = 0.06f, eliteStartTime = 60f, maxElitesAlive = 3,
        lanternDrainPerSecond = 1.5f, fuelPerHit = 12f, emberFuel = 4f,
        banishTarget = 0
    };

    public static BalancePlan Current
    {
        get
        {
            if (GameSettings.Mode == GameMode.Endless) return WithPace(Endless, GameSettings.EndlessPace);
            switch (GameSettings.Night)
            {
                case 1: return Night1;
                case 2: return Night2;
                default: return Night3;
            }
        }
    }

    // Endless "Enemy pace" choice from the menu: fewer/weaker Shades (Relaxed) or more/tougher (Fierce).
    // Speeds stay well below the player's 8, and the caps still apply.
    static BalancePlan WithPace(BalancePlan p, int pace)
    {
        float alive = pace == 0 ? 0.7f : pace == 2 ? 1.25f : 1f;
        float hp = pace == 0 ? 0.85f : pace == 2 ? 1.2f : 1f;
        float speed = pace == 0 ? 0.92f : pace == 2 ? 1.05f : 1f;
        p.maxAlive0 = Mathf.Max(3, Mathf.RoundToInt(p.maxAlive0 * alive));
        p.maxAlive1 = Mathf.Max(5, Mathf.RoundToInt(p.maxAlive1 * alive));
        p.enemyHealth0 *= hp; p.enemyHealth1 *= hp;
        p.enemySpeed0 *= speed; p.enemySpeed1 *= speed;
        return p;
    }

    // How long you have before the darkness wins (Story Mode). Generous, so new players can finish.
    public static float NightSeconds
    {
        get
        {
            if (GameSettings.Mode == GameMode.Endless) return 0f;
            return GameSettings.Night == 1 ? 300f : GameSettings.Night == 2 ? 360f : 480f;
        }
    }

    // 0 at the start of a night, 1 once fully ramped (and it stays at 1: difficulty never grows forever)
    public static float Difficulty(float secondsElapsed, BalancePlan plan)
    {
        return Mathf.Clamp01(secondsElapsed / plan.rampSeconds);
    }
}
