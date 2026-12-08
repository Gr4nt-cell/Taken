using System.Collections.Generic;
using UnityEngine;

namespace Taken
{
    public enum GameState { Title, Playing, Won, Lost }

    // Owns the whole run: world setup, input, spawning, combat, win/lose and restart.
    // Everything is created in code, so any scene (even an empty one) plays.
    public class GameManager : MonoBehaviour
    {
        public const float DawnTime = 90f;   // survive this long to win
        const int MaxEnemies = 70;
        const int GridX = 19, GridY = 13;

        public GameState State { get; private set; } = GameState.Title;

        Camera cam;
        Player player;
        Hud hud;
        Fx fx;
        AudioSource sfx;
        Transform world;
        Transform[] grid;
        Vector2Int gridCell = new(int.MinValue, 0);

        readonly List<Enemy> enemies = new();
        readonly List<Bolt> bolts = new();

        Vector2 camBase;
        float elapsed, spawnTimer, fireTimer, shake, endTimer;
        int kills, tier;

        AudioClip cShoot, cHit, cKill, cHurt, cPower, cStart, cWin, cLose;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (FindFirstObjectByType<GameManager>() != null) return;
            new GameObject("Taken").AddComponent<GameManager>();
        }

        void Awake()
        {
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            world = new GameObject("World").transform;
            world.SetParent(transform, false);

            SetupCamera();
            SetupAudio();
            BuildGrid();

            fx = new GameObject("Fx").AddComponent<Fx>();
            fx.transform.SetParent(world, false);
            player = Player.Create(world);
            hud = Hud.Create();

            player.SetVisible(false);
            hud.ShowTitle();
        }

        // ---- setup ----

        void SetupCamera()
        {
            cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = go.AddComponent<Camera>();
            }
            cam.orthographic = true;
            cam.orthographicSize = 6f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Palette.Night;
            cam.transform.position = new Vector3(0f, 0f, -10f);
            if (FindFirstObjectByType<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();
        }

        void SetupAudio()
        {
            sfx = gameObject.AddComponent<AudioSource>();
            sfx.playOnAwake = false;
            cShoot = AudioSynth.Shoot();
            cHit = AudioSynth.Hit();
            cKill = AudioSynth.Kill();
            cHurt = AudioSynth.Hurt();
            cPower = AudioSynth.Power();
            cStart = AudioSynth.Start();
            cWin = AudioSynth.Win();
            cLose = AudioSynth.Lose();

            var music = gameObject.AddComponent<AudioSource>();
            music.clip = AudioSynth.Drone();
            music.loop = true;
            music.volume = 0.3f;
            music.Play();
        }

        // A field of faint dust dots that re-snaps around the camera, so movement reads on an empty ground.
        void BuildGrid()
        {
            grid = new Transform[GridX * GridY];
            for (int i = 0; i < grid.Length; i++)
                grid[i] = Art.Make("Dust", Art.Circle, Palette.Dust, 0.14f, -10, world).transform;
        }

        void UpdateGrid()
        {
            var c = new Vector2Int(Mathf.RoundToInt(cam.transform.position.x / 2f), Mathf.RoundToInt(cam.transform.position.y / 2f));
            if (c == gridCell) return;
            gridCell = c;
            for (int y = 0; y < GridY; y++)
                for (int x = 0; x < GridX; x++)
                    grid[y * GridX + x].position = new Vector3((c.x + x - GridX / 2) * 2f, (c.y + y - GridY / 2) * 2f, 0f);
        }

        // ---- loop ----

        void Update()
        {
            Inp.Poll();
            float dt = Mathf.Min(Time.deltaTime, 0.05f);

            switch (State)
            {
                case GameState.Title:
                    if (Inp.Pressed) StartRun();
                    break;
                case GameState.Playing:
                    TickPlaying(dt);
                    break;
                default:
                    endTimer -= dt;
                    if (endTimer <= 0f && Inp.Pressed) StartRun();
                    break;
            }

            fx.Tick(dt);
            hud.Tick(dt);
            UpdateCamera(dt);
            UpdateGrid();
        }

        void StartRun()
        {
            foreach (var e in enemies) if (e != null) Destroy(e.gameObject);
            foreach (var b in bolts) if (b != null) Destroy(b.gameObject);
            enemies.Clear();
            bolts.Clear();
            fx.Clear();

            player.ResetTo(Vector2.zero);
            elapsed = 0f;
            kills = 0;
            tier = 0;
            spawnTimer = 1f;
            fireTimer = 0.3f;
            State = GameState.Playing;
            hud.ShowPlaying();
            hud.Toast("Survive until dawn");
            Play(cStart, 0.6f);
        }

        void TickPlaying(float dt)
        {
            elapsed += dt;
            if (elapsed >= DawnTime)
            {
                EndRun(true);
                return;
            }

            int newTier = elapsed >= 60f ? 2 : elapsed >= 30f ? 1 : 0;
            if (newTier != tier)
            {
                tier = newTier;
                hud.Toast(tier == 1 ? "The ember burns brighter" : "Dawn is close. Hold on.");
                Play(cPower, 0.7f);
            }

            player.Tick(dt, Inp.Move);
            TickFiring(dt);
            TickSpawning(dt);
            TickEnemies(dt);
            TickBolts(dt);

            hud.Refresh(player.Hp / Player.MaxHp, elapsed, DawnTime, kills);
            if (!player.Alive) EndRun(false);
        }

        void TickFiring(float dt)
        {
            fireTimer -= dt;
            if (fireTimer > 0f) return;

            var target = Nearest(player.Pos, 9f);
            if (target == null) return;

            float progress = elapsed / DawnTime;
            fireTimer = Mathf.Lerp(0.5f, 0.24f, progress);

            Vector2 dir = (target.Pos - player.Pos).normalized;
            int shots = 1 + tier;
            for (int i = 0; i < shots; i++)
            {
                float angle = (i - (shots - 1) * 0.5f) * 12f;
                Vector2 d = Rotate(dir, angle);
                bolts.Add(Bolt.Create(player.Pos + d * 0.5f, d * 14f, 1, world));
            }
            Play(cShoot, 0.35f);
        }

        void TickSpawning(float dt)
        {
            spawnTimer -= dt;
            if (spawnTimer > 0f || enemies.Count >= MaxEnemies) return;

            float t = elapsed / DawnTime;
            spawnTimer = Mathf.Lerp(1.1f, 0.25f, t);

            bool brute = Random.value < Mathf.Lerp(0.05f, 0.3f, t);
            float ang = Random.value * Mathf.PI * 2f;
            Vector2 pos = player.Pos + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * Random.Range(12f, 14f);
            enemies.Add(Enemy.Spawn(pos, brute, t, world));
        }

        void TickEnemies(float dt)
        {
            for (int i = 0; i < enemies.Count; i++)
            {
                var e = enemies[i];
                e.Tick(dt, player.Pos);

                float reach = e.Radius + 0.4f;
                if ((e.Pos - player.Pos).sqrMagnitude < reach * reach && player.Hurt(e.Damage))
                {
                    shake = 0.5f;
                    hud.Flash();
                    fx.Burst(player.Pos, Palette.Blood, 12, 5f);
                    Play(cHurt, 0.8f);
                }
            }
        }

        void TickBolts(float dt)
        {
            for (int i = bolts.Count - 1; i >= 0; i--)
            {
                var b = bolts[i];
                b.Tick(dt);

                bool spent = b.Life <= 0f;
                if (!spent)
                {
                    for (int j = enemies.Count - 1; j >= 0; j--)
                    {
                        var e = enemies[j];
                        float reach = e.Radius + 0.12f;
                        if ((e.Pos - b.Pos).sqrMagnitude > reach * reach) continue;

                        spent = true;
                        fx.Burst(b.Pos, Palette.Gold, 4, 3f, 0.14f);
                        if (e.Hit(b.Damage, b.Velocity.normalized))
                        {
                            kills++;
                            shake = Mathf.Max(shake, 0.12f);
                            fx.Burst(e.Pos, e.Brute ? Palette.Brute : Palette.Wraith, e.Brute ? 18 : 10, 4.5f);
                            Play(cKill, 0.5f);
                            Destroy(e.gameObject);
                            enemies.RemoveAt(j);
                        }
                        else
                        {
                            Play(cHit, 0.4f);
                        }
                        break;
                    }
                }

                if (spent)
                {
                    Destroy(b.gameObject);
                    bolts.RemoveAt(i);
                }
            }
        }

        void EndRun(bool won)
        {
            State = won ? GameState.Won : GameState.Lost;
            endTimer = 0.8f;
            hud.ShowEnd(won, kills, elapsed);

            if (won)
            {
                foreach (var e in enemies)
                {
                    fx.Burst(e.Pos, Palette.Gold, 8, 4f);
                    Destroy(e.gameObject);
                }
                enemies.Clear();
                Play(cWin, 0.8f);
            }
            else
            {
                fx.Burst(player.Pos, Palette.Ember, 28, 6f, 0.28f);
                player.SetVisible(false);
                shake = 0.7f;
                Play(cLose, 0.8f);
            }
        }

        // ---- helpers ----

        Enemy Nearest(Vector2 from, float maxRange)
        {
            Enemy best = null;
            float bestSqr = maxRange * maxRange;
            foreach (var e in enemies)
            {
                float s = (e.Pos - from).sqrMagnitude;
                if (s < bestSqr)
                {
                    bestSqr = s;
                    best = e;
                }
            }
            return best;
        }

        static Vector2 Rotate(Vector2 v, float degrees)
        {
            float r = degrees * Mathf.Deg2Rad;
            float c = Mathf.Cos(r), s = Mathf.Sin(r);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }

        void UpdateCamera(float dt)
        {
            Vector2 target = player.Pos;
            float follow = 1f - Mathf.Exp(-8f * dt);
            camBase = Vector2.Lerp(camBase, target, follow);
            shake *= Mathf.Exp(-6f * dt);
            Vector2 p = camBase + Random.insideUnitCircle * shake;
            cam.transform.position = new Vector3(p.x, p.y, -10f);
        }

        void Play(AudioClip clip, float volume)
        {
            sfx.PlayOneShot(clip, volume);
        }
    }
}
