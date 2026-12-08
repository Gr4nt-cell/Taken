using System;
using System.Collections.Generic;
using UnityEngine;

namespace Taken
{
    public class MenuEntry
    {
        public Func<string> Label;
        public Action Do;
        public MenuEntry(Func<string> label, Action @do) { Label = label; Do = @do; }
        public MenuEntry(string label, Action @do) { Label = () => label; Do = @do; }
    }

    // Boots the game: shared systems (time, input, audio, camera, HUD) once, then a mode (the level or the training
    // yard) that can be torn down and rebuilt. Everything a mode creates lives under one root so it is easy to discard.
    public class GameDirector : MonoBehaviour
    {
        public static GameDirector I;

        public enum GameMode { Title, Level, Training }

        public PlayerFighter Player;
        public BossFighter Boss;
        public LevelDirector Level;
        public GameMode Mode { get; private set; }

        Transform modeRoot;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (I != null) return;
            var go = new GameObject("GameDirector");
            I = go.AddComponent<GameDirector>();
            I.Setup();
        }

        void Setup()
        {
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Screen.autorotateToPortrait = false;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;
            Screen.orientation = ScreenOrientation.AutoRotation;

            gameObject.AddComponent<TimeFx>();
            var fxGo = new GameObject("Fx");
            fxGo.transform.SetParent(transform, false);
            fxGo.AddComponent<Fx>();
            Sfx.Init();

            var input = new GameObject("Input").AddComponent<GameInput>();
            input.transform.SetParent(transform, false);
            GameInput.Touch = TouchControls.Create();

            var cam = Camera.main;
            if (cam == null)
            {
                var cg = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = cg.AddComponent<Camera>();
                cg.AddComponent<AudioListener>();
            }
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Palette.Night;
            // The camera needs a target before the first mode builds; the player replaces it below.
            var temp = new GameObject("CameraTarget").transform;
            temp.SetParent(transform, false);
            SideCamera.Setup(cam, temp);

            BrawlerHud.Create();
            Balance.Mode = SaveData.Mode;
            selectedLevel = SaveData.Unlocked;
            // First launch: the intro, then straight into the first fight. After that: the title screen.
            if (!SaveData.IntroSeen) PlayIntro(true);
            else ShowTitle();
        }

        // ---- modes ----

        void NewRoot(string name)
        {
            if (modeRoot != null) Destroy(modeRoot.gameObject);
            Fx.I?.Clear();
            WeaponPickup.ClearAll();
            Combat.ResetTokens();
            TimeFx.Paused = false;
            GameInput.Suppress = false;
            Player = null;
            Boss = null;
            Level = null;
            modeRoot = new GameObject(name).transform;
            modeRoot.SetParent(transform, false);
        }

        int selectedLevel = 1;

        public void StartLevel() { StartLevel(Levels.Get(selectedLevel)); }

        public void StartLevel(LevelDef def)
        {
            if (def.Index <= Levels.Max) selectedLevel = def.Index;
            Mode = GameMode.Level;
            TowerMap.Close();
            NewRoot("Level");
            MakePlayer(new Vector3(def.StartX + 2f, 0f, 0f));
            Player.TrainingMode = false;
            Level = LevelDirector.Begin(modeRoot, def, Player);
            BrawlerHud.I?.CloseMenu();
        }

        public void StartTraining()
        {
            Mode = GameMode.Training;
            NewRoot("Training");
            MakePlayer(new Vector3(-3.5f, 0f, 0f));
            TrainingArena.Begin(modeRoot, Player);
            BrawlerHud.I?.CloseMenu();
            BrawlerHud.I?.Go(false);
        }

        // ---- title and cinematic ----

        public void ShowTitle()
        {
            Mode = GameMode.Title;
            NewRoot("Title");
            selectedLevel = Mathf.Clamp(selectedLevel, 1, SaveData.Unlocked);
            Sfx.SetMusic(0);
            Sfx.MusicLevel(1f);
            TitleScene.Begin(modeRoot);
            GameInput.Suppress = true;
            BrawlerHud.I?.Go(false);
            BrawlerHud.I?.OpenMenu("TAKEN", "A father's climb", TitleItems(), false, false);
        }

        public void PlayIntro(bool firstRun)
        {
            NewRoot("Cinema");
            BrawlerHud.I?.CloseMenu();
            BrawlerHud.I?.Go(false);
            // The first viewing cannot be skipped; replays can.
            Cinematic.Play(IntroCinematic.Create(), SaveData.IntroSeen, skipped =>
            {
                SaveData.IntroSeen = true;
                if (firstRun)
                {
                    StartLevel();
                    // Smash cut into the first fight.
                    TimeFx.Hitstop(0.09f);
                    SideCamera.Shake(0.9f);
                    Sfx.Boom();
                }
                else ShowTitle();
            });
        }

        List<MenuEntry> TitleItems()
        {
            return new List<MenuEntry>
            {
                new MenuEntry(() => (SaveData.Stars(selectedLevel) > 0 || selectedLevel > 1 ? "Continue: level " : "Play: level ") + selectedLevel + "  " + Tiers.LevelName(selectedLevel),
                    () => { if (!SaveData.IntroSeen) PlayIntro(true); else StartLevel(); }),
                new MenuEntry(() => "Tower map   " + SaveData.TotalStars() + " stars", () => ShowTowerMap(() => ShowTitle())),
                new MenuEntry("Armory", () => Armory.Open(() => ShowTitle())),
                new MenuEntry("Codex", () => Armory.Codex(() => ShowTitle())),
                new MenuEntry("Training yard", () => StartTraining()),
                new MenuEntry("Settings", () => SettingsMenu(() => ShowTitle())),
            };
        }

        void SettingsMenu(Action back)
        {
            var items = new List<MenuEntry>
            {
                new MenuEntry(() => "Difficulty: " + Balance.Mode, () => CycleDifficulty()),
                new MenuEntry(() => "Adaptive assist: " + (SaveData.AssistOn ? "ON" : "OFF"), () => SaveData.AssistOn = !SaveData.AssistOn),
                new MenuEntry(() => "Toned-down scenes: " + (SaveData.TonedDown ? "ON" : "OFF"), () => SaveData.TonedDown = !SaveData.TonedDown),
                new MenuEntry(() => "Subtitles: " + (SaveData.Subtitles ? "ON" : "OFF"), () => SaveData.Subtitles = !SaveData.Subtitles),
                new MenuEntry("Replay intro", () => PlayIntro(false)),
                new MenuEntry("Back", back)
            };
            BrawlerHud.I?.OpenMenu("SETTINGS", "Assist softens enemies a little after repeated defeats on one level.\nNightmare without assist unlocks a hidden ending.", items, false, false);
        }

        // Opens the tower map. `back` says where Back goes (the title screen or the results menu).
        void ShowTowerMap(Action back)
        {
            BrawlerHud.I?.CloseMenu();
            BrawlerHud.I?.Go(false);
            GameInput.Suppress = true;
            TowerMap.Show(selectedLevel, def => StartLevel(def), () =>
            {
                GameInput.Suppress = Mode == GameMode.Title;
                back();
            });
        }

        static string Stars(int level)
        {
            int n = SaveData.Stars(level);
            return new string('*', n) + new string('-', 3 - n);
        }

        void MakePlayer(Vector3 at)
        {
            Player = PlayerFighter.Create(at);
            Player.transform.SetParent(modeRoot, true);
            SideCamera.SetActive(true);
            SideCamera.Retarget(Player.transform);
        }

        public void Restart()
        {
            if (Mode == GameMode.Level) StartLevel(Level != null ? Level.Def : Levels.Get(selectedLevel));
            else if (Mode == GameMode.Training) StartTraining();
        }

        // ---- spawning and events ----

        public EnemyFighter SpawnEnemy(EnemyDef def, float x, float z, EliteMod elite = EliteMod.None)
        {
            int level = Level != null ? Level.ScaleLevel : 1;
            if (Level != null) elite |= Level.Def.ForceMod;
            var e = EnemyFighter.Create(def, new Vector3(x, 0f, Mathf.Clamp(z, Arena.ZMin, Arena.ZMax)),
                Balance.EnemyHp(level), Balance.EnemyDamage(level), elite);
            e.ScaleTempo(Balance.EnemySpeed(level), Balance.EnemyGap(level));
            e.transform.SetParent(modeRoot, true);
            e.FacingRight = x < (Arena.XMin + Arena.XMax) * 0.5f;
            Fx.I.Burst(new Vector3(x, 0.2f, z), Palette.Dust, 6, 2.5f, 0.2f, false);
            Level?.Track(e);
            return e;
        }

        public void OnEnemyDied(EnemyFighter e)
        {
            if (Mode == GameMode.Level && e != null && e.Def != null) Progress.RecordKill(e.Def.Kind);
        }

        public void OnBossDied(BossFighter b)
        {
            Level?.BossDown();
        }

        public void OnPlayerDied()
        {
            if (Mode == GameMode.Level) Level?.PlayerDown();
            else TrainingArena.I?.PlayerDown();
        }

        // ---- menus ----

        public List<MenuEntry> PauseItems()
        {
            var items = new List<MenuEntry>
            {
                new MenuEntry("Resume", () => BrawlerHud.I.CloseMenu()),
                new MenuEntry("Restart", () => Restart())
            };
            if (Mode == GameMode.Training)
            {
                items.Add(new MenuEntry(() => "Dummy: " + DummyEnemy.Mode, () => DummyEnemy.CycleMode()) { });
                items.Add(new MenuEntry("Back to level", () => StartLevel()));
            }
            else
            {
                items.Add(new MenuEntry(() => "Difficulty: " + Balance.Mode, () => CycleDifficulty()));
                items.Add(new MenuEntry("Training yard", () => StartTraining()));
            }
            items.Add(new MenuEntry("Title screen", () => ShowTitle()));
            return items;
        }

        void CycleDifficulty()
        {
            SaveData.Mode = (Difficulty)(((int)SaveData.Mode + 1) % 4);
            Balance.Mode = SaveData.Mode;
            BrawlerHud.I?.Status(Mode == GameMode.Level ? "APPLIES FROM NEXT SPAWN" : "DIFFICULTY SET", Palette.Ash);
        }

        public void ShowResults(string title, string info)
        {
            var def = Level != null ? Level.Def : Levels.Get(selectedLevel);
            bool normal = !def.Bonus && !def.Daily && !def.Endless;
            var items = new List<MenuEntry>();
            Action reopen = null;
            reopen = () => BrawlerHud.I?.OpenMenu(title, info, items);

            if (normal && def.Index < Levels.Max) items.Add(new MenuEntry("Next level: " + (def.Index + 1) + "  " + Tiers.LevelName(def.Index + 1), () => StartLevel(Levels.Get(def.Index + 1))));
            else if (normal) info += "\nYou reached the top. The tower stays open: replay floors, hunt stars, or try Nightmare.";
            items.Add(new MenuEntry(def.Endless ? "Try again" : "Play again", () => StartLevel(def)));
            items.Add(new MenuEntry("Tower map", () => ShowTowerMap(reopen)));
            items.Add(new MenuEntry("Armory", () => Armory.Open(reopen)));
            items.Add(new MenuEntry("Title screen", () => ShowTitle()));
            if (normal && def.Index < Levels.Max) selectedLevel = def.Index + 1; // the title screen's Play continues from here

            // Story beats come first, then the results: the tier's beat the first time a tier is cleared, and the endings after level 300.
            var beats = new List<StoryBeat>();
            if (normal && Level != null && Level.Complete)
            {
                var beat = StoryBeats.AfterLevel(def.Index);
                if (beat != null && !SaveData.BeatSeen(beat.Id)) beats.Add(beat);
                if (def.Index == Levels.Max && SaveData.NightmareClear && !SaveData.BeatSeen(StoryBeats.EndingAlternate.Id)) beats.Add(StoryBeats.EndingAlternate);
            }
            PlayBeats(beats, 0, reopen);
        }

        void PlayBeats(List<StoryBeat> beats, int i, Action done)
        {
            if (i >= beats.Count) { done(); return; }
            BrawlerHud.I?.CloseMenu();
            StoryPlayer.Play(beats[i], () =>
            {
                if (beats[i].Id == 90) SaveData.MarkEnding(false);
                if (beats[i].Id == 91) SaveData.MarkEnding(true);
                PlayBeats(beats, i + 1, done);
            });
        }
    }
}
