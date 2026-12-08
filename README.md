# TAKEN

A gritty 2.5D side-scrolling beat 'em up for Android, built in Unity (C#, URP, IL2CPP, ARM64, min Android 8 / API 26).
Marcus Hale (placeholder name) fights up a tower to get his daughter back. Tone is grim and bruising, not gory.
All characters and story are original.

## Status: Milestone 1 of 7 (player controller and combat feel)

This milestone is a playable **training yard**: one fighter, three punching-bag enemies, no levels yet.
It is written without access to a Unity Editor, so it has been syntax-checked but **never run**.
Expect to fix a few compile or tuning problems the first time you open it (see "First open").

| # | Milestone | State |
|---|-----------|-------|
| 1 | Player controller and combat feel | **this branch** |
| 2 | Enemy AI, weapons, one finished level with a boss | next |
| 3 | Intro cinematic and story flow | |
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
| Grab | E | LB | L1 | GRAB |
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
- **Dummy modes** (pause menu): Passive, Aggressive, Blocker.

## Project layout

```
Assets/
  Editor/        TakenSetup (project settings, URP, scene), TakenBuild (AAB build)
  Scripts/
    Core/        StateMachine, TimeFx (hit-stop, slow-mo, pause), Mats, Art, Fx, AudioSynth (procedural sound)
    Input/       GameInput (keyboard, gamepad, touch into one frame), TouchControls
    Character/   Puppet (procedural rig), Poses
    Combat/      Fighter, PlayerFighter, DummyEnemy, AttackData (combo tree), Combat (hit resolution)
    Game/        TrainingArena (boot and arena), SideCamera
    UI/          BrawlerHud (bars, combo, pause menu)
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

## Known limits (honest list)

- **Not compiled or run in Unity yet.** First-open errors are likely. Please send me the console output and I will fix them.
- Characters are a placeholder procedural rig built from primitives, with hand-authored poses and no skinned meshes or mocap.
  The spec's realistic PBR characters and animations are not in this milestone (milestones 2 and 6).
- No post-processing, no Cinemachine, no real art or music yet (sound is synthesized at runtime).
- The pinned Unity patch (6000.0.58f2) and URP version (17.0.3) were not verified against your install.
- Only the keyboard, pad and touch defaults above exist. Remapping and settings screens come later.
