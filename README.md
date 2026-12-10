# Last Lantern

**A 2D top-down survival adventure made in Unity 6 (URP 2D).**
The Long Night has fallen. Your lantern's light is your life: it slowly burns down, Shades (living shadows) drain it,
and you must finish missions, rescue lost wanderers and survive three nights before the darkness wins.

> Final project - Immersive Technology (Game Development 2D track)
> **Team:** Shruti Anubolu (SE24UARI105), Rishabh Chaturvedi (SE24UCSE234), Tanay Reddy (SE24UCSE167)

![Home screen](docs/screenshots/01_home_screen.png)

---

## 1. How to run it (for the evaluator)

**Requirements:** Unity **6000.5.8f1** (Unity 6.5) installed through Unity Hub. macOS or Windows.

1. Clone the repository: `git clone https://github.com/ShhrutiA/last-lantern.git`
2. Open **Unity Hub** -> *Add* -> *Add project from disk* -> choose the cloned folder.
   If Hub says the editor version is missing, install **6000.5.8f1** (a newer 6000.x editor also works; accept the upgrade prompt).
3. Wait for the first import (1-3 minutes).
4. Open the scene **`Assets/Scenes/MainMenu.unity`** and press **Play**.

*Optional - build an app:* **File -> Build Profiles -> Add the two scenes (MainMenu, Game) -> Build**.

*If scenes ever look broken:* use the menu **Last Lantern -> Build Everything**. It rebuilds the prefabs and both scenes from code.

## 2. Controls

| Key | Action |
|---|---|
| **W A S D** | Walk |
| **Space** | Dash (you cannot be hurt while dashing) |
| **E** | Talk / hold to relight a Beacon |
| **1 / 2 / 3** | Pick an option in a dialogue choice |
| **Q** | Lantern Burst: pushes nearby Shades away (10 fuel, 8 s cooldown) |
| **Esc** | Pause |
| **Tab** | Skip the Night 1 tutorial |

**COMBAT TIME! duel keys:** WASD move, **J** punch, **K** kick, **L** push (blocks an attack), **Space** dash = dodge. Your lantern fuel is your health; walk away to leave the duel.

Your lantern shoots sparks at the nearest Shade by itself - you only move.

## 3. The game in one minute

* **Light = health.** The orange bar is your lantern fuel. It burns down slowly and Shades hurt it. Defeated Shades drop **embers** that refuel you.
* **Missions** (like tasks in Among Us) are listed on screen and a golden arrow points the way: *gather firewood, relight the Beacon (hold E), banish Shades, rescue a lost wanderer.* Finish them before the **night timer** runs out.
* **3 Nights** - Whispering Forest, Frozen Wastes, Crimson Hollow. Each is darker and harder; Night 3 ends with the boss **The Hollow King**.
* **COMBAT TIME!** On Night 1 a Shadow Guardian holds Mira captive. Walk up to it and a 1v1 duel starts in the same world: punch, kick, push and dodge its telegraphed attacks (swipe, ground slam, dark pulse). Win and Mira is freed. Night 3's Hollow King is a giant boss with an entrance and a red-circle ground slam.
* **Lantern Burst (Q)** and a lantern that dims, flickers and pulses red as fuel runs low. Night 2 has slippery ice patches.
* **Allies:** every wanderer you rescue gives a permanent gift (Mira: slower lantern burn, Old Tobin: bigger safe zone, Little Pip: embers refuel more).
* **The Keeper's blessing:** a dialogue choice at the start of each night (Warmth / Sharpness / Swiftness).
* **Level up** by collecting embers; pick 1 of 3 upgrades. Progress carries from night to night.
* **Endless Mode** - no missions, survive as long as you can. Choose the world theme, darkness level and enemy pace; your best time is saved.
* **Customise your Lanternling:** name, colour, hat, eyes and class (Scout / Keeper / Hunter).

| Character creator | Night 1 camp | Duel |
|---|---|---|
| ![](docs/screenshots/02_character_creator.png) | ![](docs/screenshots/07_night1_camp.png) | ![](docs/screenshots/15_combat_fight.png) |

## 4. Tech stack

| Area | Technology |
|---|---|
| Engine | Unity 6 (6000.5.8f1), C# |
| Rendering | Universal Render Pipeline (2D Renderer), `Light2D` point and global lights |
| Physics | Unity 2D physics (`Rigidbody2D`, colliders) |
| World | Procedural infinite floor (chunks), `Tilemap` camp floor |
| Animation | `Animator` + `AnimationClip` (quest marker), code animation (waddle, flicker, shake) |
| Data | `ScriptableObject` assets (wanderers), `PlayerPrefs` (saved character and settings) |
| UI | Unity UI (uGUI) - HUD, menus, dialogue, choices - mostly built in code (`UIKit`) |
| Effects | `ParticleSystem` (bonfire sparks, death bursts, weather, bursts) |
| Audio | Sound effects and ambience generated in code (`AudioClip.Create`) |
| Input | Legacy `Input` (keyboard) with the Input System package enabled |
| Tooling | Editor scripts that auto-build the scenes, plus Python (Pillow) to draw the sprites |
| Version control | Git + GitHub |

## 5. Project structure

```
Assets/
  Scenes/            MainMenu.unity, Game.unity
  Scripts/
    PlayerAndWorld/  PlayerMovement, PlayerHealth (lantern fuel), LanternLight, CameraFollow,
                     InfiniteFloor, FloorChunkDecor, Bonfire, GuideArrow, CharacterLook, WeatherFX,
                     LanternBurst, IcePatch, FX, Sfx
    Combat/          Enemy, EnemyHealth, EnemySpawner, AutoWeaponBase, NearestEnemyShooter,
                     AreaPulseWeapon, Projectile, Ember, PlayerLevel, LevelUpUI, BossFight, CombatTime, ShadowGuardian, Balance
    StoryAndUI/      GameManager, MissionManager, MissionBeacon, NPCDialogue, Wanderer, WandererData,
                     DialogueUI, GameHUD, MainMenu, TutorialGuide, UIKit,
                     GameSettings, RunData, CharacterData, SettingsData
  Editor/            LastLanternBuilder (builds everything), LastLanternSnapshot, LastLanternBot (test tools)
  Art/  Prefabs/  Data/  Animation/
Tools/make_art.py    draws the sprites (python3, Pillow)
docs/                report, screenshots
```

All game-balance numbers (spawn rates, enemy health and speed, fuel costs, mission targets, night timers) are in **`Assets/Scripts/Combat/Balance.cs`**.

## 6. How the work was split

| Member | Area | Main scripts |
|---|---|---|
| Shruti Anubolu | Player and World | PlayerMovement, PlayerHealth, LanternLight, CameraFollow, InfiniteFloor, Bonfire, CharacterLook |
| Rishabh Chaturvedi | Combat and Balance | Enemy, EnemySpawner, weapons, Ember, PlayerLevel, LevelUpUI, BossFight, Balance |
| Tanay Reddy | Story and UI | GameManager, MissionManager, Dialogue, MainMenu, HUD, character creator, settings |

The full report is in [`docs/Last_Lantern_Report.docx`](docs/Last_Lantern_Report.docx).

## 7. Known limitations

* Sound is simple and generated in code; recorded music would improve it.
* The art is drawn from simple shapes and generated sprites (a deliberate minimalist style).
* Balance for Nights 2 and 3 has been tested with an automated bot but needs more human playtesting.
