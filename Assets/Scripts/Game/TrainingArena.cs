using System.Collections;
using UnityEngine;

namespace Taken
{
    // Milestone 1 sandbox: a street-corner arena with a player and training dummies.
    // Everything is built at runtime from code, so any empty scene boots into it.
    // (Milestone 2 replaces the dummies with real enemies and a finished level.)
    public class TrainingArena : MonoBehaviour
    {
        public static TrainingArena I;

        public PlayerFighter Player;

        static readonly Vector3 PlayerStart = new Vector3(-3.5f, 0f, 0f);
        static readonly Vector3[] DummyStarts =
        {
            new Vector3(2.5f, 0f, -0.7f),
            new Vector3(5.5f, 0f, 0.6f),
            new Vector3(8.5f, 0f, 0f)
        };

        readonly System.Collections.Generic.List<DummyEnemy> dummies = new();
        Transform world;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (I != null) return;
            var go = new GameObject("TrainingArena");
            I = go.AddComponent<TrainingArena>();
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

            BuildWorld();

            Player = PlayerFighter.Create(PlayerStart);
            for (int i = 0; i < DummyStarts.Length; i++)
                dummies.Add(DummyEnemy.Create(DummyStarts[i], i + 1));

            var cam = Camera.main;
            if (cam == null)
            {
                var cg = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = cg.AddComponent<Camera>();
                cg.AddComponent<AudioListener>();
            }
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Palette.Night;
            SideCamera.Setup(cam, Player.transform);

            BrawlerHud.Create();
            BrawlerHud.I.Status("TRAINING YARD", Palette.Gold);
        }

        // ---- world ----

        void BuildWorld()
        {
            world = new GameObject("World").transform;
            world.SetParent(transform, false);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.22f, 0.19f, 0.3f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = Palette.Night;
            RenderSettings.fogDensity = 0.018f;

            // Reuse the scene's directional light if there is one, otherwise make a cold moon light.
            Light sun = null;
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional) { sun = l; break; }
            if (sun == null) sun = new GameObject("Moon").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(0.55f, 0.6f, 0.9f);
            sun.intensity = 0.9f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(38f, -25f, 0f);

            // Ground, back wall, side walls.
            Box("Ground", new Vector3(0f, -0.1f, 0f), new Vector3(34f, 0.2f, 7.5f), Palette.Dust);
            Box("Curb", new Vector3(0f, 0.05f, 2.9f), new Vector3(34f, 0.12f, 0.5f), new Color(0.2f, 0.17f, 0.25f));
            Box("BackWall", new Vector3(0f, 3.5f, 3.8f), new Vector3(34f, 7f, 0.4f), new Color(0.12f, 0.1f, 0.17f));
            Box("WallL", new Vector3(Arena.XMin - 1.2f, 3f, 0f), new Vector3(0.4f, 6f, 8f), new Color(0.1f, 0.08f, 0.14f));
            Box("WallR", new Vector3(Arena.XMax + 1.2f, 3f, 0f), new Vector3(0.4f, 6f, 8f), new Color(0.1f, 0.08f, 0.14f));

            // Lane markings, a quiet hint of depth.
            for (int i = -6; i <= 6; i++)
                Box("Mark" + i, new Vector3(i * 2.2f, 0.005f, -1.9f), new Vector3(1.1f, 0.01f, 0.08f), new Color(0.35f, 0.3f, 0.4f));

            // Lit windows on the back wall.
            for (int i = -5; i <= 5; i++)
            {
                if (i % 3 == 0) continue;
                Box("Window" + i, new Vector3(i * 2.8f, 3.6f, 3.55f), new Vector3(1.1f, 1.5f, 0.05f), Palette.Ember * 0.7f, true);
            }

            // Crates and barrels along the back wall.
            Box("CrateA", new Vector3(-10f, 0.5f, 3.0f), new Vector3(1f, 1f, 1f), new Color(0.3f, 0.22f, 0.18f));
            Box("CrateB", new Vector3(-9.2f, 0.4f, 2.9f), new Vector3(0.8f, 0.8f, 0.8f), new Color(0.27f, 0.2f, 0.16f));
            Box("CrateC", new Vector3(11f, 0.55f, 3.0f), new Vector3(1.1f, 1.1f, 1.1f), new Color(0.3f, 0.22f, 0.18f));
            Barrel(new Vector3(-6.5f, 0.5f, 3.1f));
            Barrel(new Vector3(6.8f, 0.5f, 3.1f));
            Barrel(new Vector3(7.7f, 0.5f, 3.0f));

            // Street lamps: the only warm light in the scene.
            Lamp(-9f); Lamp(-3f); Lamp(4f); Lamp(10.5f);
        }

        void Lamp(float x)
        {
            Box("LampPost", new Vector3(x, 2.2f, 3.2f), new Vector3(0.12f, 4.4f, 0.12f), new Color(0.1f, 0.1f, 0.12f));
            Box("LampBulb", new Vector3(x, 4.4f, 3.0f), new Vector3(0.4f, 0.25f, 0.4f), Palette.Gold, true);
            var lg = new GameObject("LampLight");
            lg.transform.SetParent(world, false);
            lg.transform.position = new Vector3(x, 4.1f, 2.2f);
            var l = lg.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.62f, 0.32f);
            l.range = 9f;
            l.intensity = 2.2f;
            l.shadows = LightShadows.None;
        }

        void Barrel(Vector3 pos)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            g.name = "Barrel";
            g.transform.SetParent(world, false);
            g.transform.position = pos;
            g.transform.localScale = new Vector3(0.7f, 0.5f, 0.7f);
            Strip(g, new Color(0.25f, 0.15f, 0.13f), false);
        }

        void Box(string name, Vector3 pos, Vector3 scale, Color color, bool emissive = false)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name = name;
            g.transform.SetParent(world, false);
            g.transform.position = pos;
            g.transform.localScale = scale;
            Strip(g, color, emissive);
        }

        static void Strip(GameObject g, Color color, bool emissive)
        {
            var col = g.GetComponent<Collider>();
            if (col != null) Destroy(col); // scenery is purely visual: all hits are resolved by Combat
            g.GetComponent<Renderer>().sharedMaterial = emissive ? Mats.Emissive(color) : Mats.Make(color, 0f, 0.15f);
        }

        // ---- flow ----

        public void Restart()
        {
            StopAllCoroutines();
            Fx.I?.Clear();
            Player.Revive(PlayerStart);
            Player.Fury = 100f;
            Player.ComboCount = 0;
            for (int i = 0; i < dummies.Count; i++)
            {
                dummies[i].Revive(DummyStarts[i]);
                dummies[i].FacingRight = false;
            }
        }

        public void RespawnSoon(DummyEnemy d) { StartCoroutine(RespawnDummy(d)); }

        IEnumerator RespawnDummy(DummyEnemy d)
        {
            yield return new WaitForSeconds(2.2f);
            // Come back in from the edge of the arena on the side the player is not looking at.
            float side = Player != null && Player.Pos.x > 0f ? Arena.XMin + 1f : Arena.XMax - 1f;
            d.Revive(new Vector3(side, 0f, Random.Range(-1.2f, 1.2f)));
            d.FacingRight = side < 0f;
        }

        public void RespawnPlayerSoon() { StartCoroutine(RespawnPlayer()); }

        IEnumerator RespawnPlayer()
        {
            yield return new WaitForSeconds(2.5f);
            Restart();
            BrawlerHud.I?.Status("GET UP", Palette.Gold);
        }
    }
}
