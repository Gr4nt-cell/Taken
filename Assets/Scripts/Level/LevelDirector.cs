using System.Collections.Generic;
using UnityEngine;

namespace Taken
{
    // Runs a level: walk right, camera locks for each wave, kill everyone, GO arrow, boss, results.
    // On death the player continues from the last checkpoint with the current wave reset.
    public class LevelDirector : MonoBehaviour
    {
        enum Phase { Walk, Wave, Boss, Won, Down }

        public LevelDef Def { get; private set; }
        public int WaveIndex { get; private set; }
        public int WaveCount => Def.Waves.Length;
        public float Elapsed { get; private set; }
        public bool Complete => phase == Phase.Won;

        PlayerFighter player;
        Phase phase;
        int deaths;
        float checkpointX;
        float timer;                // phase-local timer
        float cleared = -99f;       // when the last wave was cleared (for the GO arrow)

        struct Pending { public float At; public SpawnDef Spawn; }
        readonly List<Pending> queue = new();
        readonly List<EnemyFighter> alive = new();
        BossFighter boss;
        bool resultsShown;

        float HW => SideCamera.HalfWidth - 0.3f;

        public static LevelDirector Begin(Transform root, LevelDef def, PlayerFighter p)
        {
            var go = new GameObject("LevelDirector");
            go.transform.SetParent(root, false);
            var d = go.AddComponent<LevelDirector>();
            d.Def = def;
            d.player = p;
            d.checkpointX = def.StartX + 2f;
            d.BuildWorld(root);
            d.Restart(true);
            return d;
        }

        // ---- flow ----

        void Restart(bool fresh)
        {
            Combat.MaxAttackers = Balance.Attackers(Def.Index);
            Combat.ResetTokens();
            ClearEnemies();
            WeaponPickup.ClearAll();
            queue.Clear();
            resultsShown = false;

            if (fresh)
            {
                WaveIndex = 0;
                Elapsed = 0f;
                deaths = 0;
                checkpointX = Def.StartX + 2f;
                player.DamageTaken = 0;
                player.BestCombo = 0;
            }

            player.DropWeapon(false);
            player.Revive(new Vector3(checkpointX, 0f, 0f));
            player.Fury = 100f;
            player.ComboCount = 0;
            player.Sm.Change(new RiseState());

            // Floor weapons that are still ahead of the checkpoint.
            foreach (var pk in Def.Pickups)
                if (pk.X > checkpointX) WeaponPickup.Spawn(new WeaponInstance(pk.Weapon), new Vector3(pk.X, 0f, 0.4f), 0f, 0f);

            Unlock();
            phase = Phase.Walk;
            boss = null;
            GameDirector.I.Boss = null;
            if (fresh) BrawlerHud.I?.Banner("LEVEL " + Def.Index + ": " + Def.Name, Def.Tier, 2.6f);
            else BrawlerHud.I?.Status("CONTINUE", Palette.Gold);
        }

        // Fighters may roam from the level start up to the screen of the next fight, so waves cannot be skipped.
        void Unlock()
        {
            float nextLock = WaveIndex < Def.Waves.Length ? Def.Waves[WaveIndex].LockX : Def.BossLockX;
            Arena.Set(Def.StartX, nextLock + HW);
        }

        void LockArena(float x) { Arena.Set(x - HW, x + HW); }

        void ClearEnemies()
        {
            alive.Clear();
            for (int i = Fighter.All.Count - 1; i >= 0; i--)
            {
                var f = Fighter.All[i];
                if (f.Team == 1) Destroy(f.gameObject);
            }
        }

        void Update()
        {
            if (!TimeFx.Paused && phase != Phase.Won) Elapsed += Time.unscaledDeltaTime;
            if (TimeFx.Paused) return;

            switch (phase)
            {
                case Phase.Walk: TickWalk(); break;
                case Phase.Wave: TickWave(); break;
                case Phase.Boss: TickBoss(); break;
                case Phase.Won: TickWon(); break;
                case Phase.Down: TickDown(); break;
            }
        }

        void TickWalk()
        {
            if (WaveIndex < Def.Waves.Length)
            {
                var w = Def.Waves[WaveIndex];
                if (player.Pos.x >= w.LockX - 0.4f) StartWave(w);
                BrawlerHud.I?.Go(Time.time - cleared > 0.8f && player.Pos.x < w.LockX - 4f);
            }
            else
            {
                if (player.Pos.x >= Def.BossLockX - 0.4f) StartBoss();
                BrawlerHud.I?.Go(Time.time - cleared > 0.8f && player.Pos.x < Def.BossLockX - 4f);
            }
        }

        void StartWave(WaveDef w)
        {
            phase = Phase.Wave;
            timer = 0f;
            LockArena(w.LockX);
            BrawlerHud.I?.Go(false);
            BrawlerHud.I?.Status("WAVE " + (WaveIndex + 1) + "/" + WaveCount, Palette.Gold);
            foreach (var s in w.Spawns) queue.Add(new Pending { At = s.Delay, Spawn = s });
        }

        void TickWave()
        {
            timer += Time.deltaTime;
            for (int i = queue.Count - 1; i >= 0; i--)
            {
                if (timer < queue[i].At) continue;
                var s = queue[i].Spawn;
                queue.RemoveAt(i);
                float x = Arena.XMin + 0.2f + (s.Side > 0 ? (Arena.XMax - Arena.XMin - 0.4f) : 0f);
                GameDirector.I.SpawnEnemy(s.Def, x, Random.Range(-1.2f, 1.2f));
            }

            alive.RemoveAll(e => e == null || !e.Alive);
            if (queue.Count == 0 && alive.Count == 0) WaveCleared();
        }

        void WaveCleared()
        {
            WaveIndex++;
            cleared = Time.time;
            checkpointX = Mathf.Max(checkpointX, player.Pos.x);
            phase = Phase.Walk;
            Unlock();
            BrawlerHud.I?.Status(WaveIndex >= Def.Waves.Length ? "BOSS AHEAD" : "CLEAR", Palette.Gold);
            Sfx.Ping();
        }

        // ---- boss ----

        void StartBoss()
        {
            phase = Phase.Boss;
            timer = 0f;
            LockArena(Def.BossLockX);
            BrawlerHud.I?.Go(false);
            BrawlerHud.I?.Banner(Def.Boss.Name, Def.Boss.Title + "\n\"" + Def.Boss.Intro + "\"", 3.2f);
            Sfx.Boom();
            SideCamera.Shake(0.3f);

            float x = Arena.XMax - 0.3f;
            boss = BossFighter.Create(Def.Boss, new Vector3(x, 0f, 0f), Balance.EnemyHp(Def.Index), Balance.EnemyDamage(Def.Index));
            boss.transform.SetParent(transform.parent, true);
            GameDirector.I.Boss = boss;
        }

        // Registered by GameDirector for every enemy it spawns.
        public void Track(EnemyFighter e) { alive.Add(e); }

        void TickBoss() { timer += Time.deltaTime; }

        public void BossDown()
        {
            if (phase != Phase.Boss) return;
            phase = Phase.Won;
            timer = 0f;
            // The henchmen go down with their boss.
            foreach (var e in alive) if (e != null && e.Alive) { e.Hp = 0f; e.Sm.Change(new DeadState()); }
            alive.Clear();
            BrawlerHud.I?.Banner("LEVEL CLEAR", Def.Boss.Name + " is down", 2.4f);
        }

        void TickWon()
        {
            timer += Time.unscaledDeltaTime;
            if (timer > 3f && !resultsShown)
            {
                resultsShown = true;
                ShowResults();
            }
        }

        void ShowResults()
        {
            bool fast = Elapsed <= Def.ParSeconds;
            bool clean = player.DamageTaken <= Def.DamageBudget;
            bool combo = player.BestCombo >= Def.ComboGoal;
            int stars = (fast ? 1 : 0) + (clean ? 1 : 0) + (combo ? 1 : 0);
            int m = (int)(Elapsed / 60f), s = (int)(Elapsed % 60f);

            var lines = new[]
            {
                (fast ? "[*] " : "[ ] ") + "Time " + m + ":" + s.ToString("00") + "  (par " + (int)(Def.ParSeconds / 60f) + ":" + ((int)(Def.ParSeconds % 60f)).ToString("00") + ")",
                (clean ? "[*] " : "[ ] ") + "Damage taken " + player.DamageTaken + "  (max " + Def.DamageBudget + ")",
                (combo ? "[*] " : "[ ] ") + "Best combo " + player.BestCombo + "  (goal " + Def.ComboGoal + ")",
                "Continues used " + deaths
            };
            GameDirector.I.ShowResults("LEVEL CLEAR  " + stars + "/3 STARS", string.Join("\n", lines));
        }

        // ---- player death ----

        public void PlayerDown()
        {
            if (phase == Phase.Won) return;
            phase = Phase.Down;
            timer = 0f;
            deaths++;
            BrawlerHud.I?.Go(false);
        }

        void TickDown()
        {
            timer += Time.unscaledDeltaTime;
            if (timer < 2.4f) return;

            // Restart the current wave (or the boss fight) from the checkpoint with full health.
            if (WaveIndex >= Def.Waves.Length) checkpointX = Def.BossLockX - 4f;
            Restart(false);
        }

        // ---- scenery ----

        // Gets the player out of the lying pose after a continue.
        class RiseState : FState
        {
            public override void Tick(float dt)
            {
                Pose.Lerp(Poses.Lying, Poses.Stance, Poses.Smooth(T / 0.5f), F.Cur);
                if (T >= 0.5f) F.EnterNeutral();
            }
        }

        void BuildWorld(Transform root)
        {
            var world = new GameObject("StreetWorld").transform;
            world.SetParent(root, false);
            WorldKit.Atmosphere();

            float x0 = Def.StartX - 6f;
            float x1 = Def.BossLockX + 12f;
            float len = x1 - x0, cx = (x0 + x1) * 0.5f;
            var rng = new System.Random(11);

            WorldKit.Box(world, "Road", new Vector3(cx, -0.1f, 0f), new Vector3(len, 0.2f, 7.5f), Palette.Dust);
            WorldKit.Box(world, "Sidewalk", new Vector3(cx, 0.05f, 2.9f), new Vector3(len, 0.12f, 0.5f), new Color(0.2f, 0.17f, 0.25f));
            WorldKit.Box(world, "WallL", new Vector3(x0, 3f, 0f), new Vector3(0.4f, 6f, 8f), new Color(0.1f, 0.08f, 0.14f));
            WorldKit.Box(world, "WallR", new Vector3(x1, 3f, 0f), new Vector3(0.4f, 6f, 8f), new Color(0.1f, 0.08f, 0.14f));

            // Building facades along the back, each a different height with a few lit windows.
            float bx = x0;
            while (bx < x1)
            {
                float w = 5f + (float)rng.NextDouble() * 4f;
                float h = 5.5f + (float)rng.NextDouble() * 4f;
                float shade = 0.08f + (float)rng.NextDouble() * 0.06f;
                WorldKit.Box(world, "Building", new Vector3(bx + w * 0.5f, h * 0.5f, 3.9f), new Vector3(w, h, 0.5f), new Color(shade, shade * 0.85f, shade * 1.5f));
                int cols = Mathf.Max(1, (int)(w / 1.8f));
                for (int c = 0; c < cols; c++)
                    for (int r = 0; r < 2; r++)
                        if (rng.NextDouble() < 0.45)
                            WorldKit.Box(world, "Window", new Vector3(bx + 0.9f + c * 1.8f, 2.6f + r * 1.9f, 3.6f), new Vector3(0.9f, 1.2f, 0.05f), Palette.Ember * (0.5f + (float)rng.NextDouble() * 0.4f), true);
                bx += w + 0.2f;
            }

            // Lane marks, lamps, crates and barrels.
            for (float x = x0 + 1f; x < x1; x += 2.4f)
                WorldKit.Box(world, "Mark", new Vector3(x, 0.005f, -1.9f), new Vector3(1.1f, 0.01f, 0.08f), new Color(0.35f, 0.3f, 0.4f));
            for (float x = x0 + 4f; x < x1; x += 11f) WorldKit.Lamp(world, x);
            for (float x = x0 + 3f; x < x1; x += 7f + (float)rng.NextDouble() * 5f)
            {
                if (rng.NextDouble() < 0.5) WorldKit.Barrel(world, new Vector3(x, 0.5f, 3.0f + (float)rng.NextDouble() * 0.2f));
                else WorldKit.Box(world, "Crate", new Vector3(x, 0.45f, 3.0f), new Vector3(0.9f, 0.9f, 0.9f), new Color(0.3f, 0.22f, 0.18f));
            }

            // The stairwell door the boss guards.
            WorldKit.Box(world, "DoorFrame", new Vector3(Def.BossLockX + 6f, 1.7f, 3.55f), new Vector3(2.6f, 3.4f, 0.2f), new Color(0.05f, 0.04f, 0.07f));
            WorldKit.Box(world, "DoorGlow", new Vector3(Def.BossLockX + 6f, 1.6f, 3.4f), new Vector3(2.0f, 3.0f, 0.05f), Palette.Wraith, true);
        }
    }
}
