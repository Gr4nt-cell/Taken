# TAKEN

A gritty 2.5D side-scrolling beat 'em up for Android, built in Unity (C#, URP, IL2CPP, ARM64, min Android 8 / API 26).
Marcus Hale (placeholder name) fights up a tower to get his daughter back. Tone is grim and bruising, not gory.
All characters and story are original.

## Status: Milestone 4 of 7 (modular bosses and the first 3 tiers)

The game now has **30 levels in 3 tiers** (10 levels each), a **unique boss on every level**, three **major story bosses** (levels 10, 20, 30)
and a **level-select title screen**. Progress is saved locally.
Everything from M1 to M3 still works: the intro, the training yard (pause menu > Training yard), weapons and enemies.
It is written without access to a Unity Editor, so it has been syntax-checked but **never compiled or run**.
Expect to fix a few compile or tuning problems the first time you open it (see "First open").
Run **Taken > Validate Content** in the Editor to check the generated levels and bosses as a set.

| # | Milestone | State |
|---|-----------|-------|
| 1 | Player controller and combat feel | done (branch `claude/m1-player-combat`) |
| 2 | Enemy AI, weapons, one finished level with a boss | done (branch `claude/m2-enemies-level`) |
| 3 | Intro cinematic and story flow | done (branch `claude/m3-intro-story`) |
| 4 | Modular boss system and the first 3 tiers | **this branch** (`claude/m4-bosses-tiers`) |
| 5 | Full 300-level tower, progression and balance | |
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

At most **2 enemies attack at once** (3 from level 100, hard cap 4). The rest circle and wait.
Enemy health and damage scale per level with a cap (2.2x and 1.8x), then by difficulty (pause menu).

**New enemy types arrive one at a time:** Thug on level 1, Knife 2, Gunman 3, Bruiser 5, Sniper 11, Riot guard 21.
The level where a type first appears opens with a small tutorial wave of just that enemy.

## Levels and tiers (milestone 4)

Levels are generated from a seed by `Level/LevelFactory.cs` (same level every time) and cached by `Levels.Get(n)`.

- **3 to 5 waves** per level (more waves deeper into a tier), each locking the screen until cleared, then a unique boss. Checkpoint after every wave.
- **Set-pieces** on levels 5, 15, 25: two waves, the last one a **"HOLD THE LINE"** survival stream of enemies arriving over about 28 seconds.
- **Difficulty 1 to 30 is a ramp:** one new enemy type or one new boss mechanic at a time, with enemy health and damage scaling per level.
- **Pickups** come from the tier's weapon pool. Stars: finish under par time, take little damage, reach a combo goal.

| Tier | Levels | Place | Look and mix |
|---|---|---|---|
| 1 | 1 to 10 | The Street | Wet night street, thugs and knives, then gunmen and bruisers. Industrial-lit, low rumble music |
| 2 | 11 to 20 | The Rooftops | Skyline layers, water tanks, AC units, antennas. Wind, snipers join, higher fog and moon. Quicker, thinner music |
| 3 | 21 to 30 | The Warehouse | Ribs, trusses, racks, crates, conveyors, hard work lights. Riot guards join. Low drone, slower pulse |

Some crates in the warehouse carry a ring of seven glowing dots. It is a foreshadowing mark for the alien reveal later in the tower.
Each tier changes fog, ambient light, moon and music (`Level/Tiers.cs`, `Level/Themes.cs`, `AudioSynth.TierMusic`).

## Bosses (milestone 4)

Bosses are **recipes**, not hand-built scenes (`Enemy/BossRecipe.cs`): a body archetype (human, beast, alien, mech, hybrid), a signature attack set
(brawler, blades, heavy, gunner, claws), 1 to 3 mechanics, a material variant, and a name with an intro line.
`Bosses.Get(level)` builds the same boss every time. The generator makes sure **no two consecutive bosses share the same archetype and mechanics**
(`ContentCheck` verifies this). The alien archetype does not appear until tier 4, after the reveal.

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

## Progression and menus

- The title screen opens on the next level you have not cleared. Items: **Play: level N**, **Level select** (left/right through the levels you have unlocked, with stars),
  Replay intro, Training yard, Toned-down scenes, Subtitles. The pause menu also has **Title screen**.
- Clearing a level unlocks the next and saves your stars. Results offer Next level, Play again, Training yard and Title screen.
- Story beats play after levels 1, 10, 20 and 30 and before each major boss (`Story/StoryBeats.cs`). Saved with `taken.unlocked` and `taken.stars.N` in PlayerPrefs.
- After level 30 the game says the tower continues; the other 270 levels arrive in milestone 5.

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
  Editor/        TakenSetup (project settings, URP, scene), TakenBuild (AAB build), TakenValidate (Taken menu: validate content, print list)
  Scripts/
    Core/        StateMachine, TimeFx (hit-stop, slow-mo, pause), Mats, Art, Fx, AudioSynth (procedural sound), CineAudio (cut-scene audio), SaveData
    Input/       GameInput (keyboard, gamepad, touch into one frame), TouchControls
    Character/   Puppet (procedural rig), Poses, Decor (build silhouettes from primitives)
    Story/       Cinematic (timeline-style player), IntroCinematic (intro data and set), StoryPlayer (story panels), StoryBeats (which beat plays when)
    Combat/      Fighter, PlayerFighter, DummyEnemy, AttackData (combo tree), Combat (hit resolution, attacker cap),
                 Weapons, WeaponPickup, Projectile
    Enemy/       EnemyDef (data-driven enemy types and attacks), EnemyFighter (AI), BossRecipe (boss data, generator, looks), BossFighter (phases, mechanics, attack states)
    Level/       LevelDef, LevelFactory (seeded level generator), Tiers (tier data), Themes (street, rooftop, warehouse scenery),
                 LevelDirector (flow, checkpoints, results), ContentCheck (validator)
    Game/        GameDirector (boot, title, modes, spawning), TrainingArena, TitleScene, SideCamera, Balance (difficulty), WorldKit
    UI/          BrawlerHud (bars, weapon, boss bar, banners, menus)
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

## Known limits (honest list)

- **Milestone 3's intro was composed without ever seeing it, and nothing from M4 has been seen either.** Camera positions, actor poses and timings are hand-written numbers. Expect to nudge shots, poses
  (sitting, kneeling and crawling are the riskiest) and prop placement in `IntroCinematic.cs` after you watch it once. The pre-rendered route above is the fallback.
- The intro is live in the engine on the placeholder puppets, not a pre-rendered PBR video through Timeline and Cinemachine. Those packages arrive with the visual polish milestone.
- No recorded voice acting or music: subtitles, a synthesized score and a synthesized stand-in cry are used.
- The dog is a block model with a head-bob. Story panels use simple shapes, not painted comic art.
- Only the title screen has Replay intro and the toned-down toggle. A full settings screen (graphics, audio, controls, language, accessibility) comes later.
- Only the beats for levels 1, 10, 20 and 30 and the three major-boss intros exist. The rest arrive in milestone 5.
- **Milestone 4 content is generated from seeds, not hand-built:** expect to tune boss health, attack weights, wave sizes and the level scenery after playing.
  Level and boss data are plain C#, not ScriptableObjects. There is no boss designer or level editor yet.
- Only 30 of the 300 levels exist, and there is no level-select map screen yet (a simple left/right selector on the title screen).
- No elites, animals or aliens as enemies yet. The alien boss body exists in the recipes but is held back until tier 4.
- No quick-swap weapon wheel or drag-to-aim yet. The checkpoint after every wave is an M2 choice and may be tightened later.
- The bruiser bear hug cannot be struggled out of; you dodge it or take it.
- **Not compiled or run in Unity yet.** First-open errors are likely. Please send me the console output and I will fix them.
- Characters are a placeholder procedural rig built from primitives, with hand-authored poses and no skinned meshes or mocap.
  The spec's realistic PBR characters and animations are not in this milestone (milestones 2 and 6).
- No post-processing, no Cinemachine, no real art or music yet (sound is synthesized at runtime).
- The pinned Unity patch (6000.0.58f2) and URP version (17.0.3) were not verified against your install.
- Only the keyboard, pad and touch defaults above exist. Remapping and settings screens come later.
