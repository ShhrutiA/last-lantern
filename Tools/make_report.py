"""Builds docs/Last_Lantern_Report.docx  (python3 Tools/make_report.py, needs python-docx)."""
import os
from docx import Document
from docx.shared import Pt, Cm, RGBColor
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.enum.table import WD_TABLE_ALIGNMENT
from docx.oxml.ns import qn
from docx.oxml import OxmlElement

ROOT = os.path.join(os.path.dirname(__file__), "..")
SHOTS = os.path.join(ROOT, "docs", "screenshots")
GOLD = RGBColor(0xB5, 0x6A, 0x00)

doc = Document()
sec = doc.sections[0]
sec.left_margin = sec.right_margin = Cm(2.2)
sec.top_margin = sec.bottom_margin = Cm(2.0)

st = doc.styles["Normal"]; st.font.name = "Calibri"; st.font.size = Pt(11)
for name, size in (("Heading 1", 18), ("Heading 2", 14), ("Heading 3", 12)):
    h = doc.styles[name]; h.font.name = "Calibri"; h.font.size = Pt(size); h.font.color.rgb = GOLD; h.font.bold = True

def shade(cell, hex_):
    tcPr = cell._tc.get_or_add_tcPr(); s = OxmlElement("w:shd")
    s.set(qn("w:val"), "clear"); s.set(qn("w:color"), "auto"); s.set(qn("w:fill"), hex_); tcPr.append(s)

def para(text, bold=False, italic=False, size=None, align=None, space=6):
    p = doc.add_paragraph(); r = p.add_run(text); r.bold = bold; r.italic = italic
    if size: r.font.size = Pt(size)
    if align: p.alignment = align
    p.paragraph_format.space_after = Pt(space)
    return p

def bullets(items):
    for it in items:
        p = doc.add_paragraph(style="List Bullet"); p.paragraph_format.space_after = Pt(2)
        if isinstance(it, tuple):
            r = p.add_run(it[0]); r.bold = True; p.add_run(it[1])
        else:
            p.add_run(it)

def table(headers, rows, widths=None, font=10):
    t = doc.add_table(rows=1, cols=len(headers)); t.style = "Table Grid"; t.alignment = WD_TABLE_ALIGNMENT.CENTER
    for i, h in enumerate(headers):
        c = t.rows[0].cells[i]; c.text = ""; r = c.paragraphs[0].add_run(h); r.bold = True; r.font.size = Pt(font)
        r.font.color.rgb = RGBColor(255, 255, 255); shade(c, "7A4A00")
    for row in rows:
        cells = t.add_row().cells
        for i, v in enumerate(row):
            cells[i].text = ""; r = cells[i].paragraphs[0].add_run(str(v)); r.font.size = Pt(font)
    if widths:
        for row in t.rows:
            for i, w in enumerate(widths): row.cells[i].width = Cm(w)
    doc.add_paragraph().paragraph_format.space_after = Pt(4)
    return t

def shot(file, caption, width=14.5):
    path = os.path.join(SHOTS, file)
    if not os.path.exists(path): return
    p = doc.add_paragraph(); p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p.add_run().add_picture(path, width=Cm(width))
    c = doc.add_paragraph(); c.alignment = WD_ALIGN_PARAGRAPH.CENTER
    r = c.add_run(caption); r.italic = True; r.font.size = Pt(9)

# ───────────── Cover ─────────────
for _ in range(3): doc.add_paragraph()
para("LAST LANTERN", bold=True, size=40, align=WD_ALIGN_PARAGRAPH.CENTER).runs[0].font.color.rgb = GOLD
para("A 2D Top-Down Survival Adventure built with Unity 6", size=16, align=WD_ALIGN_PARAGRAPH.CENTER)
para("Immersive Technology - Final Project Report", size=14, align=WD_ALIGN_PARAGRAPH.CENTER, space=2)
para("Track: Game Development 2D", size=12, align=WD_ALIGN_PARAGRAPH.CENTER, space=24)
shot("01_home_screen.png", "Figure 1 - The Last Lantern home screen", 13)
para("Made by", bold=True, size=13, align=WD_ALIGN_PARAGRAPH.CENTER, space=4)
table(["Name", "Roll number", "Area of ownership"], [
    ["SHRUTI ANUBOLU", "SE24UARI105", "Player and World"],
    ["RISHABH CHATURVEDI", "SE24UCSE234", "Combat and Balance"],
    ["TANAY REDDY", "SE24UCSE167", "Story, Missions and UI"],
], widths=[6, 4, 6], font=11)
para("December 2026", align=WD_ALIGN_PARAGRAPH.CENTER)
doc.add_page_break()

# ───────────── Contents ─────────────
doc.add_heading("Contents", 1)
for line in ["1  Abstract", "2  Introduction and objectives", "3  Game concept and story", "4  Gameplay and features",
             "5  Levels (the three nights and Endless Mode)", "6  Technology stack", "7  System design",
             "8  Development timeline (3 weeks)", "9  Team contributions", "10  Balance and testing",
             "11  Challenges and how we solved them", "12  Limitations and future work",
             "13  Tools and acknowledgements", "14  Conclusion", "Appendix A  How to run the project",
             "Appendix B  Screenshot gallery"]:
    para(line, space=2)
doc.add_page_break()

# ───────────── 1 Abstract ─────────────
doc.add_heading("1  Abstract", 1)
para("Last Lantern is a 2D top-down survival adventure developed in Unity 6 using the Universal Render Pipeline's 2D lighting. "
     "The world is covered in darkness and the player's lantern is both their light and their health: it burns down over time, "
     "Shades (living shadows) drain it, and embers dropped by defeated Shades refuel it. Across three nights the player must complete "
     "missions - gathering firewood, relighting a beacon, banishing Shades and rescuing lost wanderers - before the night timer runs out, "
     "a duel called COMBAT TIME! against a Shadow Guardian that holds the first wanderer captive, and finally defeats a boss, the Hollow King. The game includes a character creator, a home screen with settings and a how-to-play page, "
     "an interactive tutorial, dialogue with choices, ally gifts, level-up upgrades and an Endless Mode. This report describes the idea, the "
     "technology, the design of the code, how the three-member team divided the work over three weeks, and how the game was balanced and tested.")

# ───────────── 2 Introduction ─────────────
doc.add_heading("2  Introduction and objectives", 1)
para("The project brief was: \"Development of a 2D adventure game using Unity, featuring character interactions, engaging gameplay mechanics, "
     "customisable environments and an interactive user interface.\" We wanted a game that is simple enough to explain, but has a clear idea "
     "that makes it feel like a real game rather than a tutorial. The idea we chose is: **light is life**.")
table(["Brief requirement", "How Last Lantern meets it"], [
    ["Character interactions", "Talkable Keeper and wanderers (dialogue with typewriter text and choices); wanderers follow the player, are rescued, and give permanent gifts."],
    ["Engaging gameplay mechanics", "Light-as-health, auto-firing lantern, dash with invincibility, embers, level-up upgrades, missions with a night timer, a boss fight."],
    ["Customisable environments", "Three world themes (Forest, Snow, Crimson), darkness levels, enemy pace, weather and a themed procedural world in Endless Mode."],
    ["Interactive user interface", "Home screen, character creator with live preview, settings, how-to-play, HUD, mission list, level-up cards, dialogue choices, pause, dawn and game-over screens."],
], widths=[4.5, 11.5])

# ───────────── 3 Concept ─────────────
doc.add_heading("3  Game concept and story", 1)
para("The Long Night has swallowed the world. The only safe place left is the Bonfire, tended by the Keeper. The player is a Lanternling - a small "
     "lantern-bearer - sent out into the dark. Three people are lost out there: Mira, Old Tobin and Little Pip. Each night the player must finish a list "
     "of missions (similar in spirit to the tasks in Among Us) before the darkness wins, and bring one lost wanderer home. "
     "On the third night the Hollow King, the heart of the darkness, rises and must be defeated.")
para("The core design idea is that the player's health is shown as light. As fuel drops the lantern's glow shrinks and flickers nervously, so the player "
     "feels the danger without reading a number. This is our link to the \"immersive\" theme of the course: lighting, darkness, camera shake and "
     "responsive characters create atmosphere with very simple graphics.")
shot("07_night1_camp.png", "Figure 2 - Night 1: the camp, the Keeper, the mission list and the lantern's glow")

# ───────────── 4 Gameplay ─────────────
doc.add_heading("4  Gameplay and features", 1)
doc.add_heading("4.1  Controls", 2)
table(["Key", "Action"], [["W A S D", "Walk"], ["Space", "Dash (immune to damage while dashing)"], ["E", "Talk to characters / hold to relight a Beacon"],
                          ["Q", "Lantern Burst: pushes nearby Shades away (costs 10 fuel, 8 second cooldown)"],
                          ["1 / 2 / 3", "Choose an option in a dialogue choice"], ["Esc", "Pause"], ["Tab", "Skip the tutorial"],
                          ["J / K / L", "Punch / kick / push during a COMBAT TIME duel (Space dash = dodge)"]], widths=[4.6, 11.4])
doc.add_heading("4.2  Core mechanics", 2)
bullets([
    ("Lantern fuel = health. ", "Fuel drains slowly, each Shade touch costs fuel, and the Bonfire refuels the player. At zero the light goes out and the night is lost."),
    ("Automatic weapons. ", "The lantern fires Spark Bolts at the nearest Shade and sends out Lantern Flare pulses, so the player concentrates on movement."),
    ("Embers and levelling. ", "Defeated Shades drop embers that refuel the lantern and give XP. Each level-up pauses the game and offers 3 random upgrade cards; each upgrade can be taken 3 times and the player level is capped at 8."),
    ("Dash. ", "A short burst of speed with a cooldown; the player cannot be hurt while dashing."),
    ("Missions. ", "A mission list with a golden guide arrow: Gather Firewood, Relight the Beacon (hold E while Shades attack), Banish Shades, Rescue a wanderer, and on Night 3 Defeat the Hollow King."),
    ("Lantern Burst (Q). ", "An active ability: costs 10 fuel, 8 second cooldown. Physics2D.OverlapCircleAll finds every Shade in the radius and Enemy.Knockback pushes it away; a golden shockwave and particles show the area."),
    ("Lantern feedback. ", "The glow dims as fuel drops, flickers harder when low, and pulses red when critical. It flashes red when the player is hit and gold with a small particle burst when an ember is collected."),
    ("Night timer. ", "\"Darkness wins in mm:ss\" - run out of time and the night is lost. The timer pauses during the tutorial and dialogue."),
])
shot("08_level_up.png", "Figure 3 - Level-up: three random upgrade cards")
doc.add_heading("4.3  Characters and interaction", 2)
bullets([
    ("The Keeper ", "greets the player each night and offers a blessing - a real dialogue choice: Warmth (lantern burns 20% slower), Sharpness (+25% spark damage) or Swiftness (+10% speed, faster dash)."),
    ("Wanderers ", "go through three states - Lost, Following and Rescued. Each is a ScriptableObject data asset and gives a permanent ally gift: Mira - the lantern burns 25% slower; Old Tobin - a bigger safe zone around the fire; Little Pip - embers refuel more. Rescued allies sit by the fire on later nights."),
    ("Character creator. ", "The player types a name and chooses a colour (8), hat (7), eyes (4) and class: Scout (faster), Keeper (bigger light) or Hunter (+40% spark damage). The choice is saved with PlayerPrefs and used in dialogue."),
])
shot("02_character_creator.png", "Figure 4 - Character creator with live preview")
shot("06_blessing_choice.png", "Figure 5 - The Keeper's blessing: a dialogue choice")
doc.add_heading("4.4  Interface and first-time player experience", 2)
para("We designed for someone who has never played a game. The home screen has a How to Play page; Night 1 starts with an interactive tutorial that waits for the player "
     "to actually walk, dash, defeat a Shade and collect an ember; the HUD shows a low-fuel warning, \"Press E\" prompts and a golden arrow to the next objective. "
     "Settings include screen shake, fullscreen and music / effects volume.")
shot("03_how_to_play.png", "Figure 6 - How to Play page")
doc.add_heading("4.5  COMBAT TIME! - the 1v1 duel", 2)
para("On Night 1 a Shadow Guardian (a weakened projection of the Hollow King, not the real boss) stands over Mira. Walking up to it starts COMBAT TIME!: black cinematic bars and a title card appear, "
     "the camera pulls back slightly, the automatic sparks and the Shade spawner switch off, and the duel takes place right in the forest, lit by the lantern. The game view does not change: "
     "the player keeps full control and the lantern fuel is the player's health, so no second health system was added.")
table(["Key", "Action", "Notes"], [
    ["W A S D", "Move", "Free movement in the whole arena"],
    ["J", "Punch", "Quick, low damage, short cooldown"],
    ["K", "Kick", "Slower, high damage, longer cooldown"],
    ["L", "Push", "Shoves the boss back; also BLOCKS an attack that is winding up"],
    ["Space", "Dash = dodge", "The player cannot be hurt while dashing; shows DODGED!"],
    ["Q", "Lantern Burst", "Still available during the duel"],
    ["Esc", "Pause", "Normal pause menu; walking far away also ends the duel safely"],
], widths=[2.5, 3, 10.5])
para("The boss uses a simple state machine: Idle, Warning, Attacking, Recovery. It never attacks continuously. Each attack is telegraphed with a red area drawn on the ground:")
bullets([
    ("Swipe: ", "the boss rears back and a red strip shows its reach, then it lunges in that direction."),
    ("Ground slam: ", "a red circle appears where the player stands and the boss rises into the air; leave the circle or dash before it lands."),
    ("Dark pulse: ", "the boss trembles and a purple ring shows the range; get out of the ring or dash."),
])
para("Feedback: hits show floating damage numbers and white sparks, the boss flashes, the camera shakes, and attacks that are avoided show DODGED! or BLOCKED!. "
     "Below half health the boss becomes enraged (red eyes, shorter warnings, faster movement). If the lantern runs very low or the player walks away, the duel ends safely: "
     "the guardian heals and waits a few seconds before challenging again. When the boss falls, a victory message plays, the guardian crumbles, Mira is freed in a golden burst of light "
     "and her normal dialogue begins, after which the existing follow-and-rescue logic and her permanent gift apply.")
doc.add_heading("4.6  Endless Mode", 2)
para("A mode without missions: survive as long as possible. The player chooses the world theme, the darkness level (Dim, Dark, Pitch Black) and the enemy pace "
     "(Relaxed, Normal, Fierce). The best survival time is saved.")
shot("04_endless_options.png", "Figure 7 - Endless Mode options with a live preview of the chosen world")

# ───────────── 5 Levels ─────────────
doc.add_heading("5  Levels (the three nights and Endless Mode)", 1)
para("Each night is a separate level with its own theme, darkness, missions, enemy strength and weather. Level and upgrades carry over between nights; if the player loses, "
     "\"Try Again\" restores the state from the start of that night.")
table(["", "Night 1", "Night 2", "Night 3"], [
    ["Name", "The Whispering Forest", "The Frozen Wastes", "The Crimson Hollow"],
    ["Look / weather", "Green forest, fireflies", "Icy blue, snow", "Red hollow, rising embers"],
    ["Darkness", "Dim (0.18)", "Darker (0.08)", "Very dark (0.03)"],
    ["Missions", "Firewood x3, Banish 12 Shades, Rescue Mira", "Relight the Beacon, Banish 20, Rescue Old Tobin",
     "Firewood x3, Beacon, Banish 28, Rescue Little Pip, Defeat the Hollow King"],
    ["Night timer", "5:00", "6:00", "8:00"],
    ["Shade health", "30", "38 -> 45", "40 -> 48"],
    ["Shade speed (player = 8)", "2.8 -> 3.1", "3.1 -> 3.5", "3.1 -> 3.5"],
    ["Max Shades alive", "6 -> 10", "7 -> 11", "9 -> 14"],
    ["Elite Shades", "none", "8% chance, max 1", "10% chance, max 2"],
    ["Special", "Tutorial; Shadow Guardian duel (COMBAT TIME!) to free Mira", "Keeper's blessing; 9 slippery ice patches; Mira's gift active", "Giant Hollow King with entrance, glowing eyes and a telegraphed ground slam; 2 phases; Mira + Tobin gifts active"],
], widths=[3.2, 4.2, 4.3, 4.5], font=9)
shot("11_night2_beacon.png", "Figure 8 - Night 2: the Frozen Wastes with snowfall and a mission list")
shot("19_ice_patches.png", "Figure - Night 2: pale blue ice patches make the player slide")
shot("10_dawn_screen.png", "Figure 10 - The Dawn screen between nights")
para("**Endless Mode** has one rolling level whose difficulty ramps up over 10 minutes and then stays constant. Enemy health ranges from 30 to 65 and speed from 3.0 to 4.2 "
     "(always below the player's 8), with a cap of 26 Shades alive at once.")

# ───────────── 6 Tech stack ─────────────
doc.add_heading("6  Technology stack", 1)
table(["Area", "Technology and how we used it"], [
    ["Engine and language", "Unity 6 (6000.5.8f1), C#"],
    ["Rendering", "Universal Render Pipeline with the 2D Renderer: Global Light 2D for the darkness, Point Light 2D for the lantern, fire, beacon and glowing plants; lit and unlit sprite materials"],
    ["Physics", "Unity 2D physics: Rigidbody2D, Collider2D, tags for enemy detection"],
    ["World", "Procedural infinite floor made of chunks; Tilemap for the campfire floor; trees, rocks and mushrooms scattered by script"],
    ["Animation", "Animator + AnimationClip + AnimatorController (quest marker); procedural animation in code (waddle, breathing, flicker, camera shake, dash afterimages)"],
    ["Data", "ScriptableObject assets for wanderers; static classes and PlayerPrefs for settings, character and run progress"],
    ["User interface", "Unity UI (uGUI): HUD, menus, dialogue, choices, level-up cards, mission list, boss bar; most built in code via a small helper class (UIKit)"],
    ["Effects", "Particle System: bonfire sparks, death bursts, weather (fireflies, snow, embers), ember and rescue bursts, lantern burst shockwave"],
    ["Audio", "Sound effects and an ambient drone generated in code (AudioClip.Create + AudioSource), driven by the Settings volume sliders - no audio files needed"],
    ["Input", "Keyboard (legacy Input API) with the Input System package enabled for UI"],
    ["Art", "Sprites drawn by a Python (Pillow) script: tree, rock, mushroom, log, cobblestone, Shade; Unity's built-in shapes for the rest. A deliberate minimalist style"],
    ["Editor tooling", "Custom editor scripts: a one-click scene/prefab builder, a screenshot test that plays the whole game, and a bot that tests the balance"],
    ["Version control", "Git and GitHub"],
], widths=[4, 12])

# ───────────── 7 System design ─────────────
doc.add_heading("7  System design", 1)
para("The code (about 45 scripts) is split into three folders, matching the three areas the team members owned, so we could work without editing the same files.")
table(["Module", "Key scripts", "Responsibility"], [
    ["PlayerAndWorld", "PlayerMovement, PlayerHealth, LanternLight, LanternBurst, IcePatch, CameraFollow, InfiniteFloor, FloorChunkDecor, Bonfire, GuideArrow, CharacterLook, WeatherFX, FX, Sfx",
     "Moving, dashing, lantern fuel and light, camera, endless world, safe zone, character appearance, weather"],
    ["Combat", "Enemy, EnemyHealth, EnemySpawner, AutoWeaponBase, NearestEnemyShooter, AreaPulseWeapon, Projectile, Ember, PlayerLevel, LevelUpUI, BossFight, CombatTime, ShadowGuardian, Balance",
     "Enemies, spawning, weapons, XP and upgrades, boss, the COMBAT TIME duel, and all balance numbers"],
    ["StoryAndUI", "GameManager, MissionManager, MissionBeacon, NPCDialogue, Wanderer, WandererData, DialogueUI, GameHUD, MainMenu, TutorialGuide, UIKit, GameSettings, RunData, CharacterData, SettingsData",
     "Game flow, missions, dialogue, menus, HUD, tutorial, saved data"],
], widths=[3, 7, 6], font=9)
doc.add_heading("Programming concepts used", 2)
bullets([
    ("Inheritance and abstraction: ", "AutoWeaponBase is abstract; NearestEnemyShooter and AreaPulseWeapon override how to fire."),
    ("Singletons: ", "GameManager, GameHUD, DialogueUI, EnemySpawner, Bonfire and others provide one easy access point."),
    ("Events: ", "NPCDialogue.OnDialogueFinished lets the Wanderer and the GameManager react when a conversation ends."),
    ("Coroutines: ", "typewriter text, dash afterimages, hit blinking, the dawn sequence, the tutorial steps."),
    ("ScriptableObjects: ", "WandererData describes each wanderer as an editable asset."),
    ("State machines and coroutines: ", "the COMBAT TIME boss moves through Idle, Warning, Attacking and Recovery using coroutines; Time.timeScale = 0 freezes the world during a duel while the duel itself runs on unscaled time."),
    ("Static data classes: ", "carry the chosen mode, night, character and upgrades from scene to scene."),
    ("Central configuration: ", "Balance.cs holds every tuning number in one place."),
])
doc.add_heading("Safeguards against unreasonable behaviour", 2)
para("Because uncontrolled spawning or looping is a classic bug, the game has hard limits: Shades alive at once are capped; elite Shades are capped; "
     "difficulty ramps up and then stops rising; enemies are always slower than the player; Shades that wander too far are removed; the boss may summon only four helpers per phase; "
     "each upgrade can be taken at most three times and the player level is capped at eight; and the night has a timer so a run cannot last forever.")

# ───────────── 8 Timeline ─────────────
doc.add_heading("8  Development timeline (3 weeks)", 1)
para("The work was organised into three weekly milestones. In each week every team member worked on their own area, and the last days were used to join the parts together.")
table(["Week", "Goal", "Shruti (Player and World)", "Rishabh (Combat)", "Tanay (Story and UI)"], [
    ["Week 1\nFoundations", "Project set-up and a playable character in a dark world",
     "Unity project with 2D URP; player movement; dash with afterimages; lantern fuel and Light2D; camera follow; infinite floor",
     "Enemy chase behaviour; health and damage; auto-firing Spark Bolt; first spawner",
     "Project folders and Git; dialogue box with typewriter text; first Keeper conversation; basic HUD"],
    ["Week 2\nGameplay loop", "Combat, progression and the first full night",
     "Bonfire safe zone and Tilemap camp; camera shake; themed decorations; character look (bean, eyes, hats)",
     "Embers; XP and level-up cards; Lantern Flare weapon; elite Shades; central Balance file with caps; boss",
     "Wanderers (lost / following / rescued); guide arrow; Game Over, Victory and pause screens; mission system; night timer"],
    ["Week 3\nContent and polish", "Three nights, menus and testing",
     "Weather effects; Animator for quest marker; sprite art; ally buffs on the player; Lantern Burst (Q); lantern feedback; Night 2 ice patches; generated sound; testing and screenshots",
     "Boss phases; Endless pace option; balance tuning; automated bot test; COMBAT TIME duel (punch, kick, push, dodge, boss attacks and warnings); giant Hollow King",
     "Home screen, character creator, settings, how-to-play, tutorial; dialogue choices; ScriptableObject wanderers; Shadow Guardian trigger and Mira rescue sequence; report, video and README"],
], widths=[2.2, 3, 3.7, 3.6, 3.7], font=8.5)
para("Integration was done through Git: each person committed to their own folder, which avoided most merge conflicts. "
     "A scene-builder editor script recreated the prefabs and scenes after each merge so everyone had the same set-up.", italic=True)

# ───────────── 9 Contributions ─────────────
doc.add_heading("9  Team contributions", 1)
table(["Member", "Roll number", "Contribution"], [
    ["Shruti Anubolu", "SE24UARI105", "Player movement and dash, lantern fuel, lighting and lantern feedback, Lantern Burst, camera, infinite world and decorations, Bonfire and Tilemap camp, ice patches, character appearance (CharacterLook), weather, sound, sprite art"],
    ["Rishabh Chaturvedi", "SE24UCSE234", "Enemy AI, spawner with caps, weapons and projectiles, embers, XP and upgrade cards, boss fight, COMBAT TIME duel and giant Hollow King, balance plan, automated tests"],
    ["Tanay Reddy", "SE24UCSE167", "Game manager and nights, missions and beacon, dialogue and choices, wanderers and gifts, Shadow Guardian trigger and Mira rescue, menus, character creator, settings, tutorial, HUD"],
], widths=[3.8, 3, 9.2])

# ───────────── 10 Balance ─────────────
doc.add_heading("10  Balance and testing", 1)
para("Balance was a design goal from the start: enemy spawn rate, enemy and player health, damage and buffs had to feel fair and never grow without limit.")
bullets([
    ("One file of numbers. ", "Balance.cs holds a plan for each night and for Endless Mode (spawn interval, maximum alive, health, speed, fuel drain, fuel lost per hit, fuel per ember, mission target, night timer)."),
    ("Fuel economy. ", "Killing Shades yields embers that roughly cover the lantern's drain, so fighting keeps you alive but wandering without fighting does not."),
    ("Mission targets. ", "The number of Shades to banish (12 / 20 / 28) is far below the number that can spawn during the night, so a mission cannot become impossible."),
    ("Automated play-through. ", "An editor test plays all three nights and the boss, takes screenshots and fails on errors; this is where the screenshots in this report come from."),
    ("Balance bot. ", "A simple bot that never dashes plays like a cautious beginner. It beat Night 1 comfortably (about 2.5 minutes of 5, never below 68 fuel), but results on Nights 2 and 3 varied from run to run, so we eased those nights (fewer Shades alive at once, slower spawns, less fuel lost per hit, more fuel per ember). A human can dash and dodge, so the bot is a pessimistic test."),
    ("Still needed. ", "A real human playtest of the tutorial and Nights 2-3. A checklist is in the repository."),
])

# ───────────── 11 Challenges ─────────────
doc.add_heading("11  Challenges and how we solved them", 1)
table(["Challenge", "Solution"], [
    ["Different Unity versions on teammates' machines; a newer version's packages did not match", "Settled on one editor version and trimmed the package list to what the project needs; documented the version in the README."],
    ["Weapons did not hit anything", "The Enemy prefab was missing the \"Enemy\" tag, so the weapon search ignored it. We set the tag in the prefab builder."],
    ["Trees were drawn on top of characters", "Floor decorations now start from the lowest sorting order so characters always draw above them."],
    ["Rescuing a wanderer sometimes did not trigger", "Followers walk behind the player, so the rescue distance was widened slightly beyond the safe zone."],
    ["Enemies could pile up and slow the game", "Introduced caps on enemies alive, removal of distant Shades and a separate cap for elites."],
    ["Player hit-blink broke after replacing the sprite with the character look", "CharacterLook copies the transparency of the hidden root renderer to every body part."],
    ["Too much clicking to set up scenes", "Wrote an editor builder that creates everything with one menu command."],
], widths=[7, 9])

# ───────────── 12 Limitations ─────────────
doc.add_heading("12  Limitations and future work", 1)
bullets([
    "Sound is simple and generated in code; recorded music and effects would improve immersion.",
    "Art is minimalist and procedurally drawn; hand-drawn sprite sheets and character animation would improve the look.",
    "More night hazards (for example lava patches) and more mission types; more COMBAT TIME duels for Nights 2 and 3.",
    "Controller and touch support.",
    "More human playtesting to fine-tune difficulty.",
])

# ───────────── 13 Tools ─────────────
doc.add_heading("13  Tools and acknowledgements", 1)
para("Tools: Unity 6 and Unity Hub, Visual Studio Code, Git and GitHub, Python with Pillow (sprite drawing) and python-docx (this report).")

# ───────────── 14 Conclusion ─────────────
doc.add_heading("14  Conclusion", 1)
para("Last Lantern turns one simple idea - the lantern's light is your life - into a complete small game with characters, missions, three levels, a boss, customisation and a polished interface. "
     "Along the way the team learned how to structure a Unity project, use 2D lighting as a mechanic, build systems with safe limits, keep tuning numbers in one place, and work together with Git. "
     "With music, sound and more art, we believe it could grow into a full indie game.")

# ───────────── Appendices ─────────────
doc.add_page_break()
doc.add_heading("Appendix A  How to run the project", 1)
bullets([
    "Install Unity Hub and the Unity editor version 6000.5.8f1 (Unity 6.5).",
    "Clone the repository from GitHub and add the folder in Unity Hub (Add project from disk).",
    "Open Assets/Scenes/MainMenu.unity and press Play. (If scenes look broken, use the menu Last Lantern > Build Everything.)",
    "To make an application: File > Build Profiles, add the MainMenu and Game scenes, then Build.",
])
doc.add_heading("Appendix B  Screenshot gallery", 1)
for f, c in [("05_keeper_dialogue.png", "The Keeper's introduction"), ("09_wanderer_dialogue.png", "Talking to a lost wanderer"),
             ("13_victory.png", "Victory screen after defeating the Hollow King"), ("14_game_over.png", "Game over screen")]:
    shot(f, "Figure - " + c, 13.5)

doc.core_properties.author = "Shruti Anubolu, Rishabh Chaturvedi, Tanay Reddy"
doc.core_properties.title = "Last Lantern - Final Project Report"
out = os.path.join(ROOT, "docs", "Last_Lantern_Report.docx")
doc.save(out); print("saved", out)
