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

        public enum GameMode { Level, Training }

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
            StartLevel();
        }

        // ---- modes ----

        void NewRoot(string name)
        {
            if (modeRoot != null) Destroy(modeRoot.gameObject);
            Fx.I?.Clear();
            WeaponPickup.ClearAll();
            Combat.ResetTokens();
            TimeFx.Paused = false;
            Boss = null;
            Level = null;
            modeRoot = new GameObject(name).transform;
            modeRoot.SetParent(transform, false);
        }

        public void StartLevel() { StartLevel(Levels.Street); }

        public void StartLevel(LevelDef def)
        {
            Mode = GameMode.Level;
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

        void MakePlayer(Vector3 at)
        {
            Player = PlayerFighter.Create(at);
            Player.transform.SetParent(modeRoot, true);
            SideCamera.Retarget(Player.transform);
        }

        public void Restart()
        {
            if (Mode == GameMode.Level) StartLevel(Level != null ? Level.Def : Levels.Street);
            else StartTraining();
        }

        // ---- spawning and events ----

        public EnemyFighter SpawnEnemy(EnemyDef def, float x, float z)
        {
            int level = Level != null ? Level.Def.Index : 1;
            var e = EnemyFighter.Create(def, new Vector3(x, 0f, Mathf.Clamp(z, Arena.ZMin, Arena.ZMax)),
                Balance.EnemyHp(level), Balance.EnemyDamage(level));
            e.transform.SetParent(modeRoot, true);
            e.FacingRight = x < (Arena.XMin + Arena.XMax) * 0.5f;
            Fx.I.Burst(new Vector3(x, 0.2f, z), Palette.Dust, 6, 2.5f, 0.2f, false);
            Level?.Track(e);
            return e;
        }

        public void OnEnemyDied(EnemyFighter e) { }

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
            return items;
        }

        void CycleDifficulty()
        {
            Balance.Mode = (Difficulty)(((int)Balance.Mode + 1) % 4);
            BrawlerHud.I?.Status("APPLIES FROM NEXT SPAWN", Palette.Ash);
        }

        public void ShowResults(string title, string info)
        {
            var items = new List<MenuEntry>
            {
                new MenuEntry("Play again", () => StartLevel(Level != null ? Level.Def : Levels.Street)),
                new MenuEntry("Training yard", () => StartTraining())
            };
            BrawlerHud.I?.OpenMenu(title, info, items);
        }
    }
}
