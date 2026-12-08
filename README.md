# TAKEN

A gritty 2.5D side-scrolling beat 'em up for Android, built in Unity (C#, URP, IL2CPP, ARM64, min Android 8 / API 26).
Marcus Hale (placeholder name) fights up a tower to get his daughter back. Tone is grim and bruising, not gory.
All characters and story are original.

## Status: Milestone 3 of 7 (intro cinematic and story flow)

First launch plays the **90-second intro** (not skippable the first time), a title card, then smash-cuts into **Level 1: The Street**.
After that the game opens on a **title screen**: Play, Replay intro, Training yard, Toned-down scenes, Subtitles.
Clearing level 1 for the first time plays a short **story beat** (comic-style panels) before the results.
Everything from M1 and M2 still works: the training yard (pause menu > Training yard), weapons, enemies and the boss.
It is written without access to a Unity Editor, so it has been syntax-checked but **never compiled or run**.
Expect to fix a few compile or tuning problems the first time you open it (see "First open").

| # | Milestone | State |
|---|-----------|-------|
| 1 | Player controller and combat feel | done (branch `claude/m1-player-combat`) |
| 2 | Enemy AI, weapons, one finished level with a boss | done (branch `claude/m2-enemies-level`) |
| 3 | Intro cinematic and story flow | **this branch** |
| 4 | Modular boss system and the first 3 tiers | |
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

At most **2 enemies attack at once** (3 from level 100, hard cap 4). The rest circle and wait.
Enemy health and damage scale per level with a cap (2.2x and 1.8x), then by difficulty (pause menu).

## Level 1: The Street

Four waves, the screen locks until each is cleared, then **GO >>** appears. A checkpoint is set after every wave
and before the boss (health is not restored between waves), so dying retries the current wave (or the boss) rather than the whole level.
Weapons are placed along the street (pipe, bat, knife).

**Boss: Dutch Varga, "The Doorman"** (520 HP).
- Hook, cross and finisher combo (the finisher is a knockdown).
- **Ground slam:** red ring on the floor shows the radius, jump out of it or dodge.
- **Bull rush:** a bar shows his lane. If he hits the wall he is stunned and takes +50% damage, so step aside.
- **Call backup:** at 60% and 30% health two thugs arrive.
- **Enrage** at 50%: faster and harder-hitting.

**Stars** (shown on the results screen): one for finishing under the time target (3:30), one for taking little damage (under 90), one for a best combo of 8 or more.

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
- **Pre-rendered video:** if a clip exists at `Assets/Resources/Cinematics/Intro` (for example one generated from `docs/INTRO_VIDEO_PROMPT.md`),
  the player plays it through a VideoPlayer instead of the live scene. The subtitle times in `IntroCinematic.Subtitles` then need matching to your clip.
- **Names are placeholders** (Marcus, Claire, Mia, Rex): change them in `Cast` in `IntroCinematic.cs`.

**Story beats** between tiers are `StoryBeat` data (`Story/StoryPlayer.cs`): panels with a caption, a quoted line, a motif (tower emblem, voice,
voicemail, drawing), optional voice id and auto-advance. The beat after tier 1 is written. The other 29 arrive with the tower in milestone 5.
Which beats you have seen is saved locally (`Core/SaveData.cs`).

## Project layout

```
Assets/
  Editor/        TakenSetup (project settings, URP, scene), TakenBuild (AAB build)
  Scripts/
    Core/        StateMachine, TimeFx (hit-stop, slow-mo, pause), Mats, Art, Fx, AudioSynth (procedural sound), CineAudio (cut-scene audio), SaveData
    Input/       GameInput (keyboard, gamepad, touch into one frame), TouchControls
    Character/   Puppet (procedural rig), Poses
    Story/       Cinematic (timeline-style player), IntroCinematic (intro data and set), StoryPlayer (story panels and beats)
    Combat/      Fighter, PlayerFighter, DummyEnemy, AttackData (combo tree), Combat (hit resolution, attacker cap),
                 Weapons, WeaponPickup, Projectile
    Enemy/       EnemyDef (data-driven enemy types and attacks), EnemyFighter (AI), BossFighter (+ BossDef, Doorman)
    Level/       LevelDef (waves, pickups, boss, star targets), LevelDirector (flow, checkpoints, scenery, results)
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

## Known limits (honest list)

- **Milestone 3's intro was composed without ever seeing it.** Camera positions, actor poses and timings are hand-written numbers. Expect to nudge shots, poses
  (sitting, kneeling and crawling are the riskiest) and prop placement in `IntroCinematic.cs` after you watch it once. The pre-rendered route above is the fallback.
- The intro is live in the engine on the placeholder puppets, not a pre-rendered PBR video through Timeline and Cinemachine. Those packages arrive with the visual polish milestone.
- No recorded voice acting or music: subtitles, a synthesized score and a synthesized stand-in cry are used.
- The dog is a block model with a head-bob. Story panels use simple shapes, not painted comic art.
- Only the title screen has Replay intro and the toned-down toggle. A full settings screen (graphics, audio, controls, language, accessibility) comes later.
- Only the tier 1 story beat exists.

- Level 1 shows all four enemy types at once. In the shipped tower they are introduced one at a time.
- No snipers, elites, animals or aliens yet, and no weak-point or multi-phase boss system (milestone 4 makes bosses modular).
- No quick-swap weapon wheel or drag-to-aim yet. The checkpoint after every wave is an M2 choice and may be tightened later.
- The bruiser bear hug cannot be struggled out of; you dodge it or take it.
- **Not compiled or run in Unity yet.** First-open errors are likely. Please send me the console output and I will fix them.
- Characters are a placeholder procedural rig built from primitives, with hand-authored poses and no skinned meshes or mocap.
  The spec's realistic PBR characters and animations are not in this milestone (milestones 2 and 6).
- No post-processing, no Cinemachine, no real art or music yet (sound is synthesized at runtime).
- The pinned Unity patch (6000.0.58f2) and URP version (17.0.3) were not verified against your install.
- Only the keyboard, pad and touch defaults above exist. Remapping and settings screens come later.
