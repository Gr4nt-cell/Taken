# TAKEN

A gritty 2.5D side-scrolling beat 'em up for Android, built in Unity (C#, URP, IL2CPP, ARM64, min Android 8 / API 26).
Marcus Hale (placeholder name) fights up a tower to get his daughter back. Tone is grim and bruising, not gory.
All characters and story are original.

## Status: Milestone 5 of 7 (the full tower, progression and balance)

The game now has **300 levels in 30 tiers**, a **unique boss on every level**, **30 major story bosses** (every tenth level), 16 enemy types
(humans, animals and aliens), elite modifiers, floor hazards, a **tower-map level select**, rewards, XP, a skill tree, weapon upgrades, armor,
supplies, outfits, a bestiary and weapon codex, four difficulty modes with an adaptive assist, an Endless Arena, a daily challenge, bonus gauntlets,
story beats for every tier, and two endings. Progress is saved locally.
Everything from M1 to M4 still works: the intro, the training yard (pause menu > Training yard), weapons, enemies and bosses.
It is written without access to a Unity Editor, so it has been syntax-checked but **never compiled or run**.
Expect to fix a few compile or tuning problems the first time you open it (see "First open").
Run **Taken > Validate Content** (content rules plus the balance model) and **Taken > Balance Report** in the Editor to check the whole tower as a set.

| # | Milestone | State |
|---|-----------|-------|
| 1 | Player controller and combat feel | done (branch `claude/m1-player-combat`) |
| 2 | Enemy AI, weapons, one finished level with a boss | done (branch `claude/m2-enemies-level`) |
| 3 | Intro cinematic and story flow | done (branch `claude/m3-intro-story`) |
| 4 | Modular boss system and the first 3 tiers | done (branch `claude/m4-bosses-tiers`) |
| 5 | Full 300-level tower, progression and balance | **this branch** (`claude/m5-tower`) |
| 6 | Visual polish and audio | |
| 7 | Optimization and release build | |

## First open

1. Install **Unity 6 (6000.0.x)** with the **Android Build Support** module (OpenJDK + SDK/NDK).
   `ProjectSettings/ProjectVersion.txt` pins `6000.0.58f2`; if you have a different 6000.0 patch, let Unity upgrade it.
2. Open the folder in Unity Hub. Package Manager pulls the Input System, uGUI and URP (17.0.3).
3. On first load `Assets/Editor/TakenSetup.cs` runs once. It sets Android settings, landscape-only orientation, switches
   input handling to **Both** (then asks to restart Unity), tries to create a URP asset, adds the runtime shaders to
   Always Included Shaders, and creates `Assets/Scenes/Main.unity`. Re-run it any time from **Taken > Apply Project Setup**.
4. Press Play. The arena builds itself from code, so any scene works, including an empty one.

If the URP asset could not be created automatically, the console says so and the game runs on the Built-in pipeline.
To use URP: Create > Rendering > URP Asset (with Universal Renderer), then assign it in Project Settings > Graphics and in every Quality level.

## Controls

| Action | Keyboard | Xbox | PlayStation | Touch |
|---|---|---|---|---|
| Move | WASD / arrows | Left stick / d-pad | Left stick / d-pad | Floating joystick (left half) |
| Light | J | X | Square | LIGHT |
| Heavy | K | Y | Triangle | HEAVY |
| Kick | L | RB | R1 | KICK |
| Dodge-roll | Space | A | Cross | DODGE |
| Block (hold) | Shift | B | Circle | BLOCK |
| Grab / pick up / swap weapon | E | LB | L1 | GRAB |
| Drop weapon | R | R3 (right stick click) | R3 | DROP (shows while armed) |
| Special (hold, release) | Q | RT | R2 | SPECIAL |
| Pause | Esc / P | Start | Options | II button |

Controls hot-swap: touch buttons hide when a pad or keyboard is used, and the on-screen hints follow the active device.
Remapping, repositionable touch controls, settings and haptics options come in a later milestone (rumble is already wired for pads).

## Combat

- **Combos:** Light, Heavy and Kick branch into each other. The longest chain is 6 hits (for example Jab, Cross, Hook, Elbow, Knee, Sledge).
  Inputs are buffered for 0.22 s, and a move can be chained early once it connects.
- **Block:** hold to guard, which drains the guard meter. Tap block just before a hit lands for a **perfect block** (0.14 s window): no damage, Fury gain.
- **Dodge-roll:** brief invulnerability. Dodging an attack at the last moment triggers a slow-mo "near miss".
- **Grab and throw:** Grab a nearby enemy, Light/Kick to knee them (up to 3), Heavy or Grab again to throw. Thrown enemies hit others.
- **Special:** costs 50 Fury. Hold to charge (up to about 1.4 s), release for an unblockable shockwave. Fury builds from landing hits.
- **Feel:** hit-stop, screen shake, camera punch-ins, slow-mo finishers, rumble on pads.
- **Enemy telegraphs:** a **red** flash is a blockable swing, a **yellow** flash is an unblockable smash, so dodge it.
- **Dummy modes** (pause menu, training yard only): Passive, Aggressive, Blocker.

## Weapons

Walk over a weapon on the floor to pick it up when empty-handed. Press Grab next to one to swap. Drop discards it.
Weapons have limited uses and break at zero. Enemies sometimes drop theirs.

| Weapon | Type | Uses | Notes |
|---|---|---|---|
| Pipe | melee | 14 | Medium reach, solid damage |
| Bat | melee | 12 | Slow and heavy, big stagger, wide sweep |
| Knife | melee | 20 | Fast 4-hit chain, low stagger |
| Pistol | gun | 12 rounds | Light fires along your lane; it nudges toward the nearest enemy lane. Out of ammo it becomes a pistol-whip |
| Katana | melee | | Fast, long reach, clean cuts (from tier 2) |
| Axe | melee | | Slow, heavy chops that stagger (from tier 2) |
| Sledge | melee | | Very slow, huge stagger and damage (from tier 8) |
| SMG | gun | | Rapid fire, low damage per round (from tier 8) |
| Shotgun | gun | | Three pellets fanned across neighbouring lanes, strong at close range (from tier 8) |
| Plasma Rifle | gun | | Heavy glowing bolt that staggers (from tier 20) |

Weapons are upgraded in the Armory with weapon parts and coins (5 levels: +8% damage and +10% durability or ammo per level) once you have picked one up.

## Enemies

Each has a coloured wind-up flash: **red** is blockable, **yellow** is unblockable or a grab (dodge it).

| Enemy | HP | Behaviour |
|---|---|---|
| Thug | 70 | Jab and haymaker. Basic pressure |
| Knife fighter | 42 | Fast, lunging slashes and a quick chain |
| Gunman | 50 | Keeps distance, a laser line shows the shot, backs away, pistol-whips when cornered. Drops a pistol |
| Bruiser | 230 | Armored (takes 40% less, resists flinching until poise breaks). Overhead smash, backhand and an unblockable bear hug. Parry or break poise to stagger him |
| Sniper | 38 | Stays far back. A long red laser tracks you, then locks for a moment before a fast shot. Dodge sideways when the line stops moving. Rifle butt up close |
| Riot guard | 120 | Front shield soaks light hits (chip damage only). Heavy hits and unblockables break it faster. Shield bash and overhead baton. Get behind him or break the guard |

| Dog | | Fast low lunge, bites. Comes in packs |
| Panther | | Waits wide in depth, then pounces from the side |
| Enforcer | | Armored human with a baton and a taser lunge |
| Snake | | Low, quick strikes; stay out of its lane |
| Spider | | Skitters; a web spit slows you |
| Swarm crawler | | Tiny and many. Weak alone, dangerous in a pile |
| Acid spitter | | Lobs acid that leaves a **ground hazard** where it lands (ring first, then it burns) |
| Blade warrior | | Fast double slashes and a leaping cut |
| Shielded brute | | Slow, huge, a front shield; break it with heavies |
| Cloaking hunter | | Nearly invisible until it strikes; it flickers into view when hurt |

**Elite modifiers** (from level 31, shown by a coloured marker over the head): **Armored** (more health, less damage from light hits), **Swift** (faster, shorter pauses),
**Brutal** (hits 40% harder), **Vital** (slowly regenerates). Late levels can stack two. The first elite appears on level 31, never in a tutorial wave.

At most **2 enemies attack at once** (3 from level 101, 4 from level 251). The rest circle and wait.

**New enemy types arrive one at a time:** Thug 1, Knife 2, Gunman 3, Bruiser 5, Dog 8, Sniper 11, Riot guard 21, Panther 32, Enforcer 41, Snake 51, Spider 56,
then the buyers: Crawler 151, Spitter 161, Blade 171, Brute 181, Hunter 191.
The level where a type first appears opens with a small tutorial wave of just that enemy.

## Levels and tiers (milestones 4 and 5)

Levels are generated from a seed by `Level/LevelFactory.cs` (same level every time) and cached by `Levels.Get(n)`. Each tier has its own environment, enemy mix, music, ten level names, and story beat (`Level/Tiers.cs`).

- **3 to 5 waves** per level, each locking the screen until cleared, then a unique boss. Checkpoint after every wave.
- **Set-pieces** on levels ending in 5 (5, 15, 25, ...): two waves, the last a **"HOLD THE LINE"** survival stream.
- **Difficulty bands** (`Game/Balance.cs`): 1 to 30 a ramp, 31 to 100 mixed enemies and the first elites, 101 to 200 coordinated groups, **floor hazards** (acid, steam, electric, fire by theme) and multi-phase bosses, 201 to 300 high density, elites and aliens, tight timing.
  Health, damage, speed and pauses scale on saturating curves with hard caps (2.6x health, 1.9x damage, 1.25x speed), so level 300 is hard but fair.
- **Bonus gauntlets:** earn 20 of the 30 stars in a tier to open its gauntlet: every enemy is an elite, then a rematch with the tier's major boss. Double rewards.
- **Pickups** come from the tier's weapon pool. Stars: finish under par time, take little damage, reach a combo goal.

| Tiers | Levels | Place and look |
|---|---|---|
| 1 to 3 | 1 to 30 | The Street, the Rooftops, the Warehouses |
| 4 to 6 | 31 to 60 | Back Alleys (animals), Tunnels (enforcers), Sewers (snakes and spiders) |
| 7 to 10 | 61 to 100 | Night Market, Sky Gardens, Docks, Cellar Clubs |
| 11 to 15 | 101 to 150 | Freight Line, Smuggler Labs, Drowned Quarter, Casino Floor, **The Vault (the reveal)** |
| 16 to 25 | 151 to 250 | **The buyers' floors:** First Contact, Greenhouse, Blade Hall, Wall of Shields, Quiet Floor, Research Wing, Hatchery, Infested Line, Nest, Core |
| 26 to 30 | 251 to 300 | Executive Lounge, Skybridge, Boardroom, Inner Sanctum, **The Penthouse** |

Nine scenery builders cover the themes (street, rooftop, warehouse, alley, subway, sewer, lab, hive, penthouse); the tier changes fog, light, moon and music (`Level/Themes.cs`, `Level/ThemesMore.cs`, `AudioSynth.TierMusic`).
Some crates carry a ring of seven glowing dots. It foreshadows the reveal at the top of tier 15.

## Bosses (milestone 4)

Bosses are **recipes**, not hand-built scenes (`Enemy/BossRecipe.cs`): a body archetype (human, beast, alien, mech, hybrid), a signature attack set
(brawler, blades, heavy, gunner, claws), 1 to 3 mechanics, a material variant, and a name with an intro line.
`Bosses.Get(level)` builds the same boss every time. The generator makes sure **no two consecutive bosses share the same archetype and mechanics**
(`ContentCheck` verifies this). The alien archetype does not appear until tier 16 (level 151), after the reveal.

**Mechanics:** summons (backup arrives at health thresholds), shield phase (a glowing barrier you must wait out or break with heavy hits),
charge (a lane bar shows the rush; a wall hit stuns him), ranged barrage (volleys down marked lanes), area slam (floor ring), cloak (vanishes and ambushes from behind), enrage.

Levels 1 to 9 teach one mechanic each:

| Level | New mechanic |
|---|---|
| 1 | Ground slam only (Dutch Varga, "The Doorman", 520 HP) |
| 2 | Charge |
| 3 | Summon |
| 4 | Enrage |
| 5 | Ranged barrage |
| 6 | Shield phase |
| 7 | Cloak |
| 8 | Charge and summon |
| 9 | Shield and barrage |

**Major bosses** (cinematic intro the first time, **3 phases**, health bar ticks at the phase changes, 2.4x health, a unique mechanic introduced phase by phase):

| Level | Boss | Unique mechanic |
|---|---|---|
| 10 | Sal Marrow, "The Landlord" | **Bodyguards:** fight his guards first, he is protected while they live; more arrive each phase |
| 20 | Elsa Voss, "The Crossfire" | **Crossfire:** floor lanes are marked, then fire comes in from both walls. Cloaks in later phases |
| 30 | The Foreman, "Overclock" | **Overclock:** he heats up and hits harder, then vents into a stun you can punish. Slams, charges and summons |

The boss bar shows the phase (PHASE 2/3), a shield bar, and PROTECTED or OVERCLOCKED when it applies.

**Majors 40 to 300** are authored in a table (`Authored` in `Enemy/BossRecipe.cs`): name, title, intro line, body, attack set, mechanics and unique mechanics. Three more unique mechanics join the first three,
and a unique can combine with others (the final boss, "The Leader" on level 300, uses Overclock, Siphon and Stormfront together):

| Unique | What it does |
|---|---|
| Bodyguards | He is protected while his guards live; heavier guards each phase |
| Crossfire | Marked lanes, then fire from both walls |
| Overclock | Heats up, hits harder, then vents into a stun |
| **Stormfront** | The floor attacks: hazard patches (by tier theme) drop on you in phases 2 and 3 |
| **Decoys** | Echo copies of the boss appear. They look the same but are weak; the real one is the big one |
| **Siphon** | Every hit he lands heals him; blocked and parried hits do not. Block or dodge |

## Progression and menus (milestone 5)

- **Title menu:** Play or Continue, **Tower map**, **Armory**, **Codex**, Training yard, Settings.
- **Tower map:** all 30 tiers as rows (top floor first) with ten level cells, boss and set-piece tags, locks, stars, a bonus gauntlet cell, and each tier's story state.
  Drag to scroll, tap a cell to select, tap again or START to play. Buttons: Back, **Endless Arena**, **Daily Challenge**. Pad and keyboard: up and down change level, confirm plays.
- **Rewards** (per level, shown on the results screen): coins, weapon parts, XP, skill points. The first clear pays double, replays half, bonus and daily levels double again, and the mode scales it.
  A level-up and a perfect first-time rating each pay a skill point. There is **nothing to buy with real money.**
- **Skills** (Armory > Skills, 3 branches of 3, five ranks each): Melee (damage, health, heavy damage), Firearms (damage, ammo, rate of fire), Survival (fury gain, regeneration, weapon durability).
- **Armory:** weapon upgrades (parts and coins), **armor plating** (5 levels, -5% damage taken each), **supplies** (Medkit, Adrenaline; used automatically at the start of the next level), outfits (one per cleared tier).
- **Codex:** a bestiary (people, animals, the buyers) that fills in as you defeat enemies, and a weapon codex for what you have picked up.
- **Modes:** Easy, Normal, Hard, Nightmare (health, damage, speed, pauses and reward scale). **Adaptive assist:** after 3 defeats in a row on one level the next attempt is a little softer, after 6 softer again.
  It resets on a clear and can be turned off in Settings.
- **Endless Arena** (clear level 10 to open it): one life, up to 100 waves, each from a harder level than the last; a fresh weapon every third wave. Your best wave is saved.
- **Daily Challenge:** the same level and modifier for everyone each day (UTC): armored, swift, brutal or regenerating enemies. Double rewards once a day and a streak counter.
- **Story:** a beat after every tier (`Story/StoryBeats.cs`), pre-boss scenes for levels 10, 20, 30, 150, 160, 200, 250, 290 and 300. Beats are saved one key each.
  The tower's reveal lands after level 150. **The ending** plays after level 300; finishing level 300 on **Nightmare without the assist** unlocks the hidden **"The Eighth Dot"** ending after it.
- Saves live in PlayerPrefs (`taken.*` and `taken.p.*` keys). Level 1 to 300 unlock one after another.

## Editor tools

| Menu | What it does |
|---|---|
| Taken > Validate Content | Checks all 300 levels, 30 majors, 30 tiers, bonus levels, daily challenges, the endless arena, story beats and the balance model shape |
| Taken > Balance Report | Prints the difficulty model (est. clear time, damage as a fraction of player health) every 5 levels and writes `BalanceReport.csv` |
| Taken > Level And Boss Inspector | Type a level number: see every wave, enemy, elite, hazard and the boss recipe with its attack list. In Play mode: play that level, unlock all, give test coins |
| Taken > Print Level And Boss List | One line per level to the console |
| `-executeMethod Taken.Editor.TakenValidate.RunBatch` | Same checks for a build server; exit code 0 means pass |

The balance model (`Level/BalanceSim.cs`) is a fight model, not a replacement for playing: it assumes how fast the player grows (skills, weapon upgrades, armor) and how much damage they avoid.
Its absolute numbers rest on those assumptions; what it checks is the **shape** of the curve (no spikes, no dips, a steady climb). Tune the constants at the top of the file after playtesting.

## Intro and story (milestone 3)

**The intro** plays live in the engine on a small Timeline-style player (`Story/Cinematic.cs`). Shots, subtitles, sound cues and the set are data
in `Story/IntroCinematic.cs`; actors are the same procedural puppets as the fights. It follows the seven beats of the spec:
quiet dinner, warning signs (headlights, the dog goes silent, the lights flicker), the break-in (handheld, low-key), the stand and the silhouette
(a gunshot over black, then a scream, nothing shown), Mia carried out with the tower-in-a-broken-ring emblem on the leader's coat, the aftermath
(rain, sirens, the dropped drawing, Marcus lifting his head), then the TAKEN title card and a smash cut into the first fight.
The score is synthesized (piano that curdles into heartbeat and percussion, silence at the shot, piano and rain after).

- **Skip:** first viewing cannot be skipped. On replays, tap / Enter / Start once to show "Press again to skip", then again to skip.
- **Replay intro:** title screen menu.
- **Toned-down scenes (title screen toggle):** quieter gunshot, scream, door and percussion, softer camera shake, no flashing police lights.
- **Subtitles (title screen toggle):** on by default. Speaker names are in gold.
- **Voice acting:** the project ships subtitles only. Drop recorded clips into `Assets/Resources/Voice/` named `intro_01` to `intro_15`,
  `story1_claire` and `story1_mia` and they play automatically; "Daddy!" uses a synthesized stand-in cry until a clip exists.
- **Pre-rendered video:** the project ships your seven generated scenes joined into one 70-second clip at `Assets/Resources/Cinematics/Intro.mp4`
  (720p H.264, 24 fps). When that file exists the game plays it through a VideoPlayer instead of the live scene; delete it to get the live version back.
  The clip carries its own picture, sound and TAKEN title card. Subtitles for it are in `IntroCinematic.VideoSubtitles` (times from a speech transcript;
  the speaker names are best guesses). The Gemini sparkle mark in the corner is baked into the clip: regenerate or crop it before release.

- **Names are placeholders** (Marcus, Claire, Mia, Rex): change them in `Cast` in `IntroCinematic.cs`.

**Story beats** between tiers are `StoryBeat` data (`Story/StoryPlayer.cs`): panels with a caption, a quoted line, a motif (tower emblem, voice,
voicemail, drawing), optional voice id and auto-advance. The beat after tier 1 is written. The other 29 arrive with the tower in milestone 5.
Which beats you have seen is saved locally (`Core/SaveData.cs`).

## Project layout

```
Assets/
  Editor/        TakenSetup (project settings, URP, scene), TakenBuild (AAB build), TakenValidate (validate, balance report, batch check), TakenLevelWindow (level and boss inspector)
  Scripts/
    Core/        StateMachine, TimeFx (hit-stop, slow-mo, pause), Mats, Art, Fx, AudioSynth (procedural sound), CineAudio (cut-scene audio), SaveData, Progress (wallet, XP, skills, upgrades, bestiary)
    Input/       GameInput (keyboard, gamepad, touch into one frame), TouchControls
    Character/   Puppet (procedural rig), Poses, Decor (build silhouettes from primitives)
    Story/       Cinematic (timeline-style player), IntroCinematic (intro data and set), StoryPlayer (story panels), StoryBeats (which beat plays when)
    Combat/      Fighter, PlayerFighter, DummyEnemy, AttackData (combo tree), Combat (hit resolution, attacker cap),
                 Weapons, WeaponPickup, Projectile
    Enemy/       EnemyDef (data-driven enemy types and attacks), EnemyFighter (AI), BossRecipe (boss data, generator, looks), BossFighter (phases, mechanics, attack states)
    Level/       LevelDef, LevelFactory (seeded 300-level generator, bonus, daily, endless), Tiers (30 tiers), Themes and ThemesMore (nine scenery builders), HazardZone (floor hazards),
                 LevelDirector (flow, checkpoints, results), ContentCheck (validator), BalanceSim (balance model)
    Game/        GameDirector (boot, title, modes, spawning), TrainingArena, TitleScene, SideCamera, Balance (difficulty), WorldKit
    UI/          BrawlerHud (bars, weapon, boss bar, banners, menus), TowerMap (level select), Armory (skills, upgrades, supplies, codex menus)
```

## Build for Android

- Editor: **Taken > Build Android AAB** writes `Builds/Taken.aab`.
- Batch: `Unity -batchmode -quit -projectPath . -executeMethod Taken.Editor.TakenBuild.BuildAndroid`.
- Signing keystore setup and the Play Store listing come in milestone 7.

## Test checklist

Touch (phone or tablet, landscape, also try rotating 180 degrees):
- [ ] Joystick appears wherever the left thumb lands and walks smoothly in all 4 directions, including depth lanes.
- [ ] Every button fires on first touch, and two buttons can be held at once (move plus block, move plus attack).
- [ ] Buttons are reachable with thumbs and not hidden under notch, cut-out or gesture bars.
- [ ] Combo of 6 hits can be chained by tapping, and a fast tap during recovery is not dropped.
- [ ] Hold SPECIAL charges (glow and rising sound), release fires. Releasing early cancels with no Fury spent.
- [ ] Pause button opens the menu, taps on Resume, Dummy mode and Restart work, and time resumes.
- [ ] Plugging in a pad or keyboard hides touch controls. Touching the screen brings them back.
- [ ] Frame rate stays near 60 with all three dummies fighting.

Controller (Xbox and PlayStation if possible):
- [ ] Layout matches the table above, and on-screen hints show the right button names for each pad.
- [ ] Stick dead-zone feels right, with no drift while standing still.
- [ ] Triggers charge and fire the special, and rumble fires on hits and when hurt.
- [ ] D-pad and A/Cross navigate the pause menu. Start/Options toggles pause.
- [ ] Hot-swap between pad, keyboard and touch mid-fight with no stuck inputs.

Combat feel (any input):
- [ ] Hits feel weighty: hit-stop, shake and sound line up. Heavy and finisher hits are clearly stronger than light ones.
- [ ] Red telegraph is blockable, yellow is not, and the wind-up is readable at about 0.5 to 0.85 s.
- [ ] Perfect block and near-miss dodge are achievable but not trivial.
- [ ] One enemy attacks at a time (attack-token) so the player is never swarmed unfairly.
- [ ] Grab, knee, throw and thrown-enemy collisions behave. Pausing mid-hit-stop does not leave time frozen.

## M2 test checklist

- [ ] The game boots into Level 1 with a "LEVEL 1" banner, and the player can reach both screen edges (an M1 camera bug that blocked this was fixed).
- [ ] Each wave locks the screen, spawns enemies from the sides, and **GO >>** appears only after the last one dies.
- [ ] No more than 2 enemies attack at once; the others circle.
- [ ] Every telegraph is readable: red for blockable, yellow for unblockable or grab, laser for the gun, floor ring for the slam, lane bar for the charge.
- [ ] Bruiser armor: light hits barely flinch him, parry or heavy hits stagger him, the bear hug can be dodged.
- [ ] Weapons: auto-pickup, swap with Grab, drop with R / R3 / DROP, break at zero, gunmen drop a pistol, the pistol shoots the lane you aim at.
- [ ] Boss: slam ring, rush into wall causes a stun with bonus damage, backup at 60% and 30%, enrage at 50%, slow-mo on the kill.
- [ ] Dying mid-wave retries from the last checkpoint; dying to the boss retries the boss.
- [ ] Results show time, damage, best combo and 0 to 3 stars, and Play again and Training yard both work.
- [ ] Pause > Training yard and Back to level both work. Touch menu taps work.
- [ ] Frame rate near 60 with 4 enemies plus projectiles and the boss on a mid-range phone.

## M3 test checklist

- [ ] Fresh install (or clear app data): the intro plays automatically, cannot be skipped, and the screen shows letterbox bars and subtitles.
- [ ] The seven beats are readable: dinner, headlights and the quiet dog, door crash, silhouette at the window, Mia carried out, aftermath, title card.
- [ ] Gunshot cuts to black, scream plays over black, nothing violent is ever drawn. Characters stay on screen and in the right rooms (cameras are hand-placed and unverified, see below).
- [ ] After the title card the game smash-cuts into level 1 with a hit-stop and the level banner.
- [ ] Relaunch: the title screen shows (rain, the tower, Marcus). Play starts level 1, Replay intro plays the intro, and a tap then a second tap skips it back to the title.
- [ ] Toned-down on: gunshot, scream and door are clearly quieter, and the police lights do not flash. Subtitles off hides the text.
- [ ] Touch: menu taps work on the title screen, touch controls and the HUD are hidden during the intro, no stray pause menu opens.
- [ ] Controller and keyboard: d-pad or W/S and A or Enter move through the title menu.
- [ ] Clear level 1 for the first time: four story panels play (tap to advance, they also advance on their own), then the results menu. The second time they are skipped.
- [ ] Rotate the phone during the intro and on the title screen: bars, subtitles and the title card stay centred.

## M4 test checklist

- [ ] Editor: **Taken > Validate Content** logs "content OK" (no red errors). **Taken > Print Level And Boss List** shows 30 lines with different boss recipes.
- [ ] Title screen: Play shows "level 1", Level select moves through unlocked levels only, and stars show.
- [ ] Level 1: Dutch Varga only slams (no charge, summon or enrage). Beat him: the story beat plays, then results with Next level.
- [ ] Levels 2 to 9: each adds one boss mechanic from the table above, and each level has 3 to 5 waves plus its boss.
- [ ] Levels 2, 3, 5: a small tutorial wave of the new enemy type appears first. Level 5 is a set-piece with "HOLD THE LINE".
- [ ] Level 10: the Landlord intro plays once. His guards must fall before he can be hurt (PROTECTED shows). Three phases, with ticks on the boss bar.
- [ ] Levels 11 to 20: rooftop scenery, snipers show a long laser then fire. Level 20: the Crossfire lane warnings are readable and dodgeable.
- [ ] Levels 21 to 30: warehouse scenery, riot guards soak front hits, a heavy hit or going behind them works. Level 30: Overclock heats, vents, then stuns him.
- [ ] A boss never repeats the previous boss's look and mechanics back to back.
- [ ] After level 30 the results say the tower continues. Quit and relaunch: unlocked level and stars persist.
- [ ] Pause menu: Title screen works from a level. Phone: 7-item menus still fit.
- [ ] Frame rate near 60 with a rooftop or warehouse set, 4 enemies, projectiles and a major boss.

## M5 test checklist

- [ ] Editor: **Taken > Validate Content** logs "content OK". If it lists balance problems, run **Taken > Balance Report** and look at the levels it names.
- [ ] **Taken > Level And Boss Inspector**: look at levels 1, 31, 101, 151, 201, 300. Check the elite, hazard and boss lines against the README.
- [ ] Title: Tower map opens, scrolls by dragging, locks show "-", cleared cells go gold with stars, the selected cell has a frame, info text shows the boss. START plays it.
- [ ] Level 1 plays as before. After clearing it: coins, parts and XP show on the results screen. The Armory shows the new coins.
- [ ] Armory: spend a skill point (Melee > Iron Fists) and feel +6% damage. Upgrade a weapon after you have picked it up. Buy armor. Buy a Medkit and start a level: "MEDKIT READY".
- [ ] Die three times on one level: the next attempt says ASSIST ON. Clear it: the counter resets. Turn assist off in Settings.
- [ ] Level 31: an armored elite appears in wave 2 (coloured marker, takes more hits). Level 32: a panther tutorial wave. Check each new enemy (see the list above) has a tutorial wave.
- [ ] Levels 101+: marked floor patches appear every few seconds during waves, ring first and then burning; a dodge-roll or a jump avoids the tick.
- [ ] Level 161: acid spitter lobs acid that leaves a patch. Level 191: the hunter flickers invisible and shows when hit.
- [ ] Level 40, 50, 60 majors: Siphon (he heals when he hits you: block), Stormfront (patches drop on you), Decoys (small copies appear). Level 150 plays the vault reveal beat.
- [ ] Open a tier's bonus gauntlet after 20 stars in it. Try the Daily Challenge twice (the second pays half). Try the Endless Arena: wave counter, weapon every third wave, one life.
- [ ] Clear the top of the tower (use the inspector's Unlock all): the ending plays after level 300. On Nightmare without assist, "The Eighth Dot" follows.
- [ ] Pause menu still works in a level and not over the tower map. Quit and relaunch: stars, rewards, skills and story beats persist.
- [ ] Frame rate near 60 on a phone with level 250 (many enemies, hazards, acid) and level 300's boss.

## Known limits (honest list)

- **Milestone 3's intro was composed without ever seeing it, and nothing from M4 has been seen either.** Camera positions, actor poses and timings are hand-written numbers. Expect to nudge shots, poses
  (sitting, kneeling and crawling are the riskiest) and prop placement in `IntroCinematic.cs` after you watch it once. The pre-rendered route above is the fallback.
- The intro is live in the engine on the placeholder puppets, not a pre-rendered PBR video through Timeline and Cinemachine. Those packages arrive with the visual polish milestone.
- No recorded voice acting or music: subtitles, a synthesized score and a synthesized stand-in cry are used.
- The dog is a block model with a head-bob. Story panels use simple shapes, not painted comic art.
- Only the title screen has Replay intro and the toned-down toggle. A full settings screen (graphics, audio, controls, language, accessibility) comes later.
- Story beats now cover every tier and the main bosses, but they are comic panels with simple shapes and no recorded voice, and the writing is a first pass.
- **Milestone 4 content is generated from seeds, not hand-built:** expect to tune boss health, attack weights, wave sizes and the level scenery after playing.
  Level and boss data are plain C#, not ScriptableObjects. There is no boss designer or level editor yet.
- **All 300 levels are generated, not hand-built, and nothing about the balance has been played.** The curves, enemy stats, reward sizes, skill values and elite strengths are first guesses; the balance model only checks the curve's shape.
- The tower map is a drawn UI of rows and cells, not painted art. Gauntlet, daily and endless levels reuse the tier scenery.
- Animals and aliens are the same procedural rig dressed up (low stance, extra limbs and tints), not new skeletons. Expect to refine their silhouettes in the polish milestone.
- Menus are text lists on one overlay; there is no shop with item art, no cosmetics preview, no rebinding and no cloud save.
- Consumables are only the Medkit and Adrenaline, used automatically. There is no in-level item slot yet.
- The daily challenge uses the device clock (UTC), so it can be cheated; fine for a single-player offline game, not for a leaderboard.
- No quick-swap weapon wheel or drag-to-aim yet. The checkpoint after every wave is an M2 choice and may be tightened later.
- The bruiser bear hug cannot be struggled out of; you dodge it or take it.
- **Not compiled or run in Unity yet.** First-open errors are likely. Please send me the console output and I will fix them.
- Characters are a placeholder procedural rig built from primitives, with hand-authored poses and no skinned meshes or mocap.
  The spec's realistic PBR characters and animations are not in this milestone (milestones 2 and 6).
- No post-processing, no Cinemachine, no real art or music yet (sound is synthesized at runtime).
- The pinned Unity patch (6000.0.58f2) and URP version (17.0.3) were not verified against your install.
- Only the keyboard, pad and touch defaults above exist. Remapping and settings screens come later.
