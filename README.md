# Taken

A top-down action-survival game for Android, built in Unity 6.

The dark took everyone else. You carry the last ember. Drag to move; it fires on its own at the nearest Taken. Survive 90 seconds until dawn.

- **Controls:** drag anywhere to move (floating joystick). WASD / arrows and mouse drag work in the Editor.
- **Pressure:** Wisps (fast, weak) and Brutes (slow, tough) spawn faster over time.
- **Progression:** the ember gains an extra bolt at 0:30 and again at 1:00.
- **Win / lose:** reach dawn, or lose all health. Tap to restart.

## Open it

1. Open the folder in Unity Hub. It targets Unity 6 (`6000.0.x`, see `ProjectSettings/ProjectVersion.txt`); Hub offers to upgrade if you have a different 6.x.
2. Let it import. On first open `Assets/Editor/TakenSetup.cs` creates `Assets/Scenes/Main.unity`, adds it to Build Settings and sets the Android settings (package `com.gr4ntcell.taken`, IL2CPP, ARM64, min API 26, landscape).
3. Press Play. The game builds itself in code, so it runs in any scene.

## Build for Android

Install the Android Build Support module, then use the menu **Taken > Build Android AAB**. Output: `Builds/Taken.aab`.

Headless: `Unity -batchmode -quit -projectPath . -buildTarget Android -executeMethod Taken.Editor.TakenBuild.BuildAndroid`

Sign the bundle with your own keystore in Player Settings before uploading to Play.

## Layout

| Path | What it does |
|---|---|
| `Assets/Scripts/GameManager.cs` | Run state, spawning, combat, win/lose, camera |
| `Assets/Scripts/Player.cs`, `Enemy.cs`, `Bolt.cs` | Gameplay objects |
| `Assets/Scripts/Hud.cs` | Health, timer, joystick, title and end screens |
| `Assets/Scripts/Inp.cs` | Touch / mouse / keyboard input (legacy Input Manager or Input System) |
| `Assets/Scripts/Art.cs`, `Fx.cs`, `AudioSynth.cs` | Generated sprites, particles and sound |
| `Assets/Editor/` | First-open setup and Android build menu |

All art and audio is generated at runtime, so there are no imported assets yet. Swap in real sprites and sounds as you go.

## Status

First scaffold, written without the Unity Editor available. It has not been opened or play-tested in Unity yet, so expect to fix small compile or tuning issues on first import.
