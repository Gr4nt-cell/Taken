using System.Collections.Generic;
using UnityEngine;

namespace Taken
{
    // Names used in subtitles and story cards. Placeholders: change them in one place.
    public static class Cast
    {
        public const string Father = "MARCUS";
        public const string Mother = "CLAIRE";
        public const string Daughter = "MIA";
        public const string Intruder = "INTRUDER";
        public const string Dog = "Rex";
    }

    // The 90-second opening, played live in the engine on the shared cut-scene player. It is data: shots, cues,
    // subtitles, cards and a set that is built from primitives. If the project contains a pre-rendered clip at
    // Resources/Cinematics/Intro, the player uses that instead (see IntroVideo).
    public static class IntroCinematic
    {
        public const float Length = 90.3f;

        public static CinematicDef Create()
        {
            var def = new CinematicDef { Name = "Intro", Length = Length };
            var scene = new IntroScene();
            def.Build = (root, cine) => scene.Build(root, cine, def);
            Shots(def);
            Subtitles(def);
            Score(def);
            Sounds(def, scene);
            def.Video = Resources.Load<UnityEngine.Video.VideoClip>("Cinematics/Intro");
            if (def.Video != null) VideoSubtitles(def);   // the shipped 70-second clip has its own title card, fades and sound
            else def.Cards.Add(new CineCard { T0 = 83.2f, T1 = Length, Big = "TAKEN", Small = "FIND HER", Logo = true });
            def.Fade = Fade;
            return def;
        }

        // ---- fade: black at the start, hard black through the gunshot, a time-skip fade, then black for the title ----

        static float Trap(float t, float a, float b, float c, float d)
        {
            if (t < a || t > d) return 0f;
            if (t < b) return (t - a) / Mathf.Max(0.001f, b - a);
            if (t <= c) return 1f;
            return 1f - (t - c) / Mathf.Max(0.001f, d - c);
        }

        static float Fade(float t)
        {
            float v = 0f;
            v = Mathf.Max(v, t < 1.6f ? 1f - Mathf.Clamp01((t - 0.3f) / 1.3f) : 0f);   // open from black
            v = Mathf.Max(v, Trap(t, 55.98f, 56f, 58.6f, 59.3f));                       // the gunshot: cut to black, then back in
            v = Mathf.Max(v, Trap(t, 66.7f, 67.8f, 68.3f, 69.4f));                       // time passes
            v = Mathf.Max(v, Trap(t, 80.6f, 82.4f, Length + 1f, Length + 2f));           // into the title
            return v;
        }

        // ---- camera ----

        static void Shot(CinematicDef d, float t0, float t1, Vector3 pa, Vector3 la, Vector3 pb, Vector3 lb, float fa, float fb, float shake = 0f)
        {
            d.Shots.Add(new CineShot { T0 = t0, T1 = t1, PosA = pa, LookA = la, PosB = pb, LookB = lb, FovA = fa, FovB = fb, Shake = shake });
        }

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        static void Shots(CinematicDef d)
        {
            // 1. Quiet evening: slow push in, then close on the daughter, her mother's laugh, and back to a two-shot.
            Shot(d, 0f, 7f, V(0.4f, 1.55f, -6.0f), V(0f, 1.15f, 0.6f), V(0.2f, 1.4f, -4.6f), V(-0.1f, 1.15f, 0.5f), 38f, 33f);
            Shot(d, 7f, 12f, V(1.0f, 1.3f, -3.6f), V(1.7f, 1.2f, 0.7f), V(0.8f, 1.3f, -3.3f), V(1.6f, 1.2f, 0.7f), 30f, 28f);
            Shot(d, 12f, 22f, V(0.0f, 1.5f, -5.2f), V(-0.2f, 1.2f, 0.6f), V(0.0f, 1.4f, -4.3f), V(-0.4f, 1.2f, 0.6f), 36f, 31f);

            // 2. Warning signs: the dog, the father listening, the flickering room.
            Shot(d, 22f, 26f, V(-2.2f, 0.7f, -2.0f), V(-3.2f, 0.35f, -0.6f), V(-2.4f, 0.6f, -1.8f), V(-3.2f, 0.35f, -0.6f), 34f, 32f);
            Shot(d, 26f, 30f, V(-0.8f, 1.4f, -3.4f), V(-1.8f, 1.25f, 0.5f), V(-1.0f, 1.35f, -2.9f), V(-1.9f, 1.25f, 0.5f), 30f, 27f);
            Shot(d, 30f, 34f, V(0.2f, 1.6f, -5.6f), V(0f, 1.3f, 0.7f), V(0.2f, 1.55f, -5.0f), V(-0.4f, 1.3f, 0.7f), 40f, 36f, 0.15f);

            // 3. Break-in: handheld.
            Shot(d, 34f, 36.4f, V(0.5f, 1.4f, -3.0f), V(-3.8f, 1.2f, 2.9f), V(0.3f, 1.4f, -3.0f), V(-3.6f, 1.2f, 2.5f), 44f, 44f, 1.3f);
            Shot(d, 36.4f, 40f, V(-1.0f, 1.3f, -3.0f), V(-2.4f, 1.1f, 0.5f), V(-1.2f, 1.3f, -2.5f), V(-2.4f, 1.1f, 0.5f), 36f, 32f, 1.5f);
            Shot(d, 40f, 44f, V(-0.4f, 0.6f, -2.6f), V(0.6f, 0.9f, 0.5f), V(0.0f, 0.65f, -2.4f), V(0.5f, 0.95f, 0.6f), 36f, 33f, 1.2f);
            Shot(d, 44f, 48f, V(2.3f, 1.4f, -2.8f), V(3.1f, 1.3f, 0.8f), V(2.5f, 1.4f, -2.5f), V(3.1f, 1.3f, 0.8f), 32f, 30f, 0.8f);

            // 4. The stand, then the silhouette against the window.
            Shot(d, 48f, 53f, V(2.0f, 1.35f, -3.6f), V(2.4f, 1.3f, 0.7f), V(2.3f, 1.35f, -3.2f), V(2.5f, 1.3f, 0.7f), 34f, 31f, 0.4f);
            Shot(d, 53f, 59f, V(1.5f, 1.1f, -4.5f), V(3.2f, 1.4f, 3.2f), V(1.6f, 1.1f, -4.2f), V(3.2f, 1.4f, 3.2f), 36f, 34f);

            // 5. Taken.
            Shot(d, 59f, 62f, V(0.2f, 1.5f, -5.6f), V(0.4f, 1.1f, 0.7f), V(0.0f, 1.45f, -5.2f), V(0.0f, 1.1f, 0.8f), 40f, 38f, 1.0f);
            Shot(d, 62f, 64.5f, V(-1.2f, 1.35f, -2.0f), V(-1.7f, 1.3f, 0.9f), V(-3.0f, 1.35f, -1.8f), V(-3.6f, 1.3f, 0.9f), 30f, 30f, 0.6f);
            Shot(d, 64.5f, 67f, V(-0.5f, 0.5f, -3.0f), V(-1.5f, 0.4f, 0.6f), V(-0.9f, 0.5f, -2.6f), V(-2.0f, 0.4f, 1.2f), 34f, 36f, 0.6f);

            // 6. Aftermath.
            Shot(d, 68f, 71f, V(3.3f, 1.6f, -1.5f), V(3.6f, 1.8f, 3.2f), V(3.3f, 1.6f, -1.1f), V(3.6f, 1.8f, 3.2f), 36f, 33f);
            Shot(d, 71f, 76f, V(2.0f, 0.7f, -1.4f), V(2.9f, 0.35f, 0.8f), V(2.2f, 0.65f, -1.1f), V(2.9f, 0.35f, 0.8f), 30f, 26f);
            Shot(d, 76f, 78.2f, V(1.0f, 0.5f, -1.2f), V(1.9f, 0.05f, 0.2f), V(1.2f, 0.5f, -1.0f), V(1.95f, 0.05f, 0.2f), 30f, 27f);
            Shot(d, 78.2f, 83f, V(1.6f, 1.0f, -1.6f), V(2.5f, 0.9f, 0.8f), V(1.8f, 1.0f, -1.2f), V(2.5f, 0.95f, 0.8f), 26f, 20f);
        }

        // ---- subtitles and voice hooks ----

        static void Subtitles(CinematicDef d)
        {
            Line(d, 3.2f, 6.8f, Cast.Daughter, "Daddy, look! It's all three of us.", "intro_01", null);
            Line(d, 8.0f, 11.0f, Cast.Mother, "She gave you a very handsome nose.", "intro_02", null);
            Line(d, 12.2f, 15.2f, Cast.Father, "Best one yet. This goes on the fridge.", "intro_03", null);
            Line(d, 16.5f, 18.8f, Cast.Mother, "Eat, before it gets cold.", "intro_04", null);
            Line(d, 26.6f, 28.6f, Cast.Father, Cast.Dog + " stopped barking.", "intro_05", null);
            Line(d, 31.0f, 32.6f, Cast.Mother, "Marcus?", "intro_06", null);
            Line(d, 36.2f, 38.2f, Cast.Intruder, "Down! Everybody down!", "intro_07", null);
            Line(d, 40.4f, 42.6f, Cast.Father, "Take what you want, just—", "intro_08", null);
            Line(d, 43.0f, 45.0f, Cast.Intruder, "That's not what we came for.", "intro_09", null);
            Line(d, 49.0f, 51.6f, Cast.Mother, "Take me. Leave her alone.", "intro_10", null);
            Line(d, 52.0f, 53.4f, Cast.Father, "Claire, no—", "intro_11", null);
            Line(d, 59.2f, 62.0f, Cast.Daughter, "Daddy! DADDY!", "intro_12", "cry");
            Line(d, 62.4f, 64.2f, Cast.Father, "Mia—", "intro_13", null);
            Line(d, 72.0f, 76.0f, Cast.Father, "Claire... I'm here. I'm here.", "intro_14", null);
            Line(d, 78.6f, 81.8f, Cast.Father, "I'll find her. Whatever it takes.", "intro_15", null);
        }

        // Subtitle times for the pre-rendered clip (Assets/Resources/Cinematics/Intro.mp4, seven 10 s scenes joined).
        // Taken from a speech transcript of the clip. Who says a line is a best guess: fix the names if a speaker is wrong.
        static void VideoSubtitles(CinematicDef d)
        {
            d.Subs.Clear();
            d.Cards.Clear();
            d.Cues.Clear();
            d.Sub(1.7f, 4.0f, Cast.Daughter, "Look what I made for us.");
            d.Sub(4.9f, 6.4f, Cast.Mother, "That's beautiful, sweetie.");
            d.Sub(6.8f, 8.3f, Cast.Daughter, "Look at us all together.");
            d.Sub(16.7f, 17.7f, Cast.Mother, "Marcus?");
            d.Sub(33.4f, 34.7f, Cast.Father, "Claire, no!");
            d.Sub(42.0f, 42.9f, Cast.Daughter, "Daddy!");
            d.Sub(43.6f, 44.2f, Cast.Father, "Mia!");
            d.Sub(44.7f, 45.6f, Cast.Daughter, "Daddy!");
            d.Sub(54.4f, 58.3f, Cast.Father, "I'll find her, whatever it takes.");
        }

        static void Line(CinematicDef d, float t0, float t1, string who, string text, string voiceId, string synth)
        {
            d.Sub(t0, t1, who, text);
            d.Cue(t0, c =>
            {
                if (!c.Audio.Voice(voiceId) && synth != null) c.Audio.Hit(synth);
            });
        }

        // ---- score: piano that curdles into dread, silence at the shot, piano and rain after ----

        static void Score(CinematicDef d)
        {
            // Chords in A minor: Am, F, C, G, one every 3.2 s, rolled as an arpeggio.
            int[][] chords =
            {
                new[] { 45, 57, 60, 64, 60, 64, 69, 64 },
                new[] { 41, 53, 57, 60, 57, 60, 65, 60 },
                new[] { 48, 55, 60, 64, 60, 64, 67, 64 },
                new[] { 43, 55, 59, 62, 59, 62, 67, 62 },
            };
            float t = 0.8f;
            int bar = 0;
            while (t < 21f)
            {
                var ch = chords[bar % 4];
                for (int i = 0; i < ch.Length; i++)
                {
                    int n = ch[i];
                    float vol = i == 0 ? 0.9f : 0.55f + 0.1f * (i % 3);
                    d.Cue(t + i * 0.4f, c => c.Audio.Piano(n, vol));
                }
                t += 3.2f;
                bar++;
            }

            // Sparse, wrong notes under the warning signs.
            float[] sparse = { 22.5f, 25.5f, 28.5f, 31.5f };
            int[] low = { 45, 44, 43, 42 };
            for (int i = 0; i < sparse.Length; i++)
            {
                int n = low[i];
                d.Cue(sparse[i], c => c.Audio.Piano(n, 0.8f));
            }

            d.Cue(0.4f, c => c.Audio.Bed("padWarm", 0.22f, 3f));
            d.Cue(21f, c => c.Audio.Bed("rain", 0.3f, 6f));
            d.Cue(25f, c => c.Audio.Bed("padWarm", 0f, 5f));
            d.Cue(27f, c => c.Audio.Bed("padDark", 0.3f, 6f));
            d.Cue(44f, c => c.Audio.Bed("padDark", 0.55f, 9f));
            d.Cue(55.9f, c => c.Audio.Bed("padDark", 0f, 0.08f));
            d.Cue(55.9f, c => c.Audio.Bed("rain", 0.12f, 0.1f));

            // Heartbeat and percussion build from the door crash to the shot.
            float hb = 34.9f, gap = 1.15f;
            while (hb < 55.5f)
            {
                float at = hb;
                float v = Mathf.Lerp(0.35f, 0.9f, (at - 34.9f) / 20f);
                d.Cue(at, c => c.Audio.Hit("heart", v));
                d.Cue(at + 0.28f, c => c.Audio.Hit("heart", v * 0.7f));
                gap = Mathf.Max(0.55f, gap - 0.035f);
                hb += gap;
            }
            for (float p = 44f; p < 55.5f; p += 2f)
            {
                float v = Mathf.Lerp(0.5f, 1f, (p - 44f) / 11f);
                d.Cue(p, c => c.Audio.Hit("boom", v));
            }

            // After the shot: rain, sirens, a lone piano.
            d.Cue(65f, c => c.Audio.Bed("siren", 0.22f, 3f));
            d.Cue(68.2f, c => c.Audio.Bed("rain", 0.4f, 2f));
            d.Cue(68.5f, c => c.Audio.Bed("padDark", 0.25f, 4f));
            int[] lone = { 57, 60, 64, 62, 60, 57, 55, 57 };
            for (int i = 0; i < lone.Length; i++)
            {
                int n = lone[i];
                d.Cue(69f + i * 1.9f, c => c.Audio.Piano(n, 0.7f));
            }
            d.Cue(79.5f, c => c.Audio.Bed("siren", 0f, 3f));
            d.Cue(81f, c => c.Audio.FadeAll(1.6f));
            d.Cue(83.2f, c => { c.Audio.Hit("boom", 1f); c.Audio.Hit("sting", 0.8f); });
        }

        static void Sounds(CinematicDef d, IntroScene s)
        {
            d.Cue(2.0f, c => c.Audio.Hit("clink", 0.7f));
            d.Cue(6.0f, c => c.Audio.Hit("clink", 0.6f));
            d.Cue(13.5f, c => c.Audio.Hit("clink", 0.7f));
            d.Cue(19.0f, c => c.Audio.Hit("clink", 0.6f));

            d.Cue(22.4f, c => c.Audio.Hit("bark", 0.8f));
            d.Cue(23.1f, c => c.Audio.Hit("bark", 0.9f));
            d.Cue(23.9f, c => c.Audio.Hit("bark", 0.7f));
            d.Cue(24.0f, c => c.Audio.Hit("car", 0.7f));
            d.Cue(29.4f, c => c.Audio.Bed("buzz", 0.3f, 0.2f));
            d.Cue(33.8f, c => c.Audio.Bed("buzz", 0f, 0.3f));

            d.Cue(34.7f, c => { c.Audio.Hit("door", 1f); s.Door(c, true); });
            d.Cue(36.4f, c => c.Audio.Hit("scuffle", 0.8f));
            d.Cue(37.7f, c => c.Audio.Hit("thud", 0.8f));
            d.Cue(39.2f, c => c.Audio.Hit("scuffle", 0.8f));
            d.Cue(41.2f, c => c.Audio.Hit("thud", 1f));

            d.Cue(56.0f, c => { c.Audio.Hit("gun", 1f); });
            d.Cue(56.5f, c => c.Audio.Hit("scream", 1f));
            d.Cue(59.2f, c => s.DropDrawing());
            d.Cue(65.6f, c => { c.Audio.Hit("slam", 1f); s.Door(c, false); });
        }
    }

    // The set and the actors for the intro. Built once per playthrough from primitives.
    public class IntroScene
    {
        class Actor
        {
            public Puppet P;
            public bool Right;
            public Vector3 Pos;
            readonly List<(float t, Pose pose)> poseKeys = new();
            readonly List<(float t, Vector3 pos, bool right, int walk)> moves = new();
            readonly List<(float a, float b)> shown = new();
            readonly Pose tmp = new Pose();

            public Actor(Puppet p) { P = p; }

            public Actor Key(float t, Pose p) { poseKeys.Add((t, p)); poseKeys.Sort((x, y) => x.t.CompareTo(y.t)); return this; }
            public Actor Go(float t, Vector3 pos, bool right, int walk = 0) { moves.Add((t, pos, right, walk)); return this; }
            public Actor Show(float a, float b) { shown.Add((a, b)); return this; }

            public void Eval(float t)
            {
                bool vis = shown.Count == 0;
                foreach (var s in shown) if (t >= s.a && t <= s.b) vis = true;
                if (P.gameObject.activeSelf != vis) P.gameObject.SetActive(vis);
                if (!vis || moves.Count == 0) return;

                // Position and facing: segment i is the move that arrives at key i.
                int j = 0;
                while (j < moves.Count && moves[j].t <= t) j++;       // first key after t
                Vector3 pos; bool right; int walk = 0;
                if (j == 0) { pos = moves[0].pos; right = moves[0].right; }
                else if (j >= moves.Count) { pos = moves[moves.Count - 1].pos; right = moves[moves.Count - 1].right; }
                else
                {
                    var a = moves[j - 1]; var b = moves[j];
                    float k = Mathf.InverseLerp(a.t, b.t, t);
                    pos = Vector3.Lerp(a.pos, b.pos, b.walk > 0 ? k : Mathf.SmoothStep(0f, 1f, k));
                    right = b.right; walk = b.walk;
                }
                Pos = pos; Right = right;

                if (walk > 0)
                {
                    Poses.Locomotion(tmp, t * (walk == 2 ? 13f : 8f), 1f, t);
                    if (walk == 2) tmp.A[(int)J.Torso] += 14f;
                }
                else EvalPose(t);

                P.transform.position = pos;
                P.Face(right);
                P.Apply(tmp);
            }

            void EvalPose(float t)
            {
                if (poseKeys.Count == 0) { tmp.CopyFrom(CinePoses.Idle); return; }
                int j = 0;
                while (j < poseKeys.Count && poseKeys[j].t <= t) j++;
                if (j == 0) tmp.CopyFrom(poseKeys[0].pose);
                else if (j >= poseKeys.Count) tmp.CopyFrom(poseKeys[poseKeys.Count - 1].pose);
                else
                {
                    var a = poseKeys[j - 1]; var b = poseKeys[j];
                    Pose.Lerp(a.pose, b.pose, Poses.Smooth(Mathf.InverseLerp(a.t, b.t, t)), tmp);
                }
            }
        }

        static readonly Pose HoldDrawing = Pose.Make(0, 0, 55, 70, 6, 10, 3, -3, -3, -3);

        Transform root;
        Actor father, wife, child, leader, thug2, thug3;
        Transform doorPivot, paper, dogHead, emblem;
        Light lamp, headlight, fill, flash1, flash2, blueFill;
        Material glow;
        Transform[] rainWin, rainDoor;
        float doorFrom, doorTo, doorT0, doorDur = 0.01f;
        Cinematic cine;

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        public void Door(Cinematic c, bool open)
        {
            doorFrom = open ? 0f : -105f;
            doorTo = open ? -105f : 0f;
            doorT0 = Time.unscaledTime;
            doorDur = open ? 0.35f : 0.25f;
        }

        public void DropDrawing()
        {
            if (paper == null) return;
            paper.SetParent(root, false);
            paper.position = V(2.0f, 0.02f, 0.2f);
            paper.rotation = Quaternion.Euler(90f, 15f, 0f);
            paper.localScale = new Vector3(0.3f, 0.38f, 0.012f);
        }

        // ---- build ----

        public void Build(Transform r, Cinematic c, CinematicDef def)
        {
            root = r;
            cine = c;
            WorldKit.Atmosphere();
            RenderSettings.fogDensity = 0.008f;
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional) { l.intensity = 0.12f; l.color = new Color(0.5f, 0.6f, 1f); }

            BuildRoom();
            BuildActors();
            BuildLights();
            RegisterEvals(def);
        }

        void BuildRoom()
        {
            var wall = new Color(0.34f, 0.27f, 0.22f);
            var wood = new Color(0.27f, 0.18f, 0.12f);
            WorldKit.Box(root, "Backdrop", V(0f, 2f, 4.3f), V(40f, 12f, 0.2f), new Color(0.04f, 0.06f, 0.1f));
            WorldKit.Box(root, "Floor", V(0f, -0.05f, 0.8f), V(22f, 0.1f, 9f), wood);
            WorldKit.Box(root, "Rug", V(0f, 0.005f, 0.7f), V(3.6f, 0.012f, 2.4f), new Color(0.36f, 0.13f, 0.12f));

            // Back wall in pieces so the door and the window are real openings.
            Rect("WallL", -9f, -4.55f, 0f, 4.2f, wall);
            Rect("WallMid", -3.45f, 2.8f, 0f, 4.2f, wall);
            Rect("WallR", 4.4f, 9f, 0f, 4.2f, wall);
            Rect("DoorTop", -4.55f, -3.45f, 2.2f, 4.2f, wall);
            Rect("WinBelow", 2.8f, 4.4f, 0f, 1.0f, wall);
            Rect("WinAbove", 2.8f, 4.4f, 2.6f, 4.2f, wall);

            // Door.
            var pivot = new GameObject("DoorPivot");
            pivot.transform.SetParent(root, false);
            pivot.transform.position = V(-4.55f, 0f, 2.95f);
            doorPivot = pivot.transform;
            var slab = WorldKit.Box(root, "Door", V(-4.0f, 1.1f, 2.95f), V(1.1f, 2.2f, 0.08f), new Color(0.3f, 0.2f, 0.13f));
            slab.transform.SetParent(doorPivot, true);

            // Window: a glowing pane behind a cross of frame bars, with rain between.
            var g = WorldKit.Box(root, "WindowGlow", V(3.6f, 1.8f, 3.7f), V(1.8f, 1.8f, 0.05f), new Color(0.05f, 0.07f, 0.14f), true);
            glow = g.GetComponent<Renderer>().material;
            WorldKit.Box(root, "BarV", V(3.6f, 1.8f, 3.12f), V(0.06f, 1.6f, 0.06f), wood);
            WorldKit.Box(root, "BarH", V(3.6f, 1.8f, 3.12f), V(1.6f, 0.06f, 0.06f), wood);

            var rainCol = new Color(0.55f, 0.65f, 0.85f);
            rainWin = new Transform[40];
            for (int i = 0; i < rainWin.Length; i++)
                rainWin[i] = WorldKit.Box(root, "RainW", V(Mathf.Lerp(2.9f, 4.3f, Hash(i)), 1.8f, 3.45f), V(0.012f, 0.3f, 0.012f), rainCol, true).transform;
            rainDoor = new Transform[30];
            for (int i = 0; i < rainDoor.Length; i++)
                rainDoor[i] = WorldKit.Box(root, "RainD", V(Mathf.Lerp(-4.5f, -3.5f, Hash(i + 50)), 1.1f, 3.5f), V(0.012f, 0.3f, 0.012f), rainCol, true).transform;

            // Table, chairs, food, pendant lamp.
            WorldKit.Box(root, "Table", V(0f, 0.75f, 0.7f), V(2.2f, 0.08f, 1.2f), new Color(0.32f, 0.2f, 0.12f));
            foreach (float lx in new[] { -1.0f, 1.0f })
                foreach (float lz in new[] { 0.2f, 1.2f })
                    WorldKit.Box(root, "Leg", V(lx, 0.37f, lz), V(0.08f, 0.74f, 0.08f), new Color(0.25f, 0.16f, 0.1f));
            foreach (float cx in new[] { -1.9f, 1.9f })
            {
                WorldKit.Box(root, "Seat", V(cx, 0.48f, 0.7f), V(0.5f, 0.06f, 0.5f), new Color(0.22f, 0.14f, 0.1f));
                WorldKit.Box(root, "ChairBack", V(cx + (cx < 0f ? -0.23f : 0.23f), 0.85f, 0.7f), V(0.05f, 0.75f, 0.5f), new Color(0.22f, 0.14f, 0.1f));
            }
            WorldKit.Box(root, "PlateF", V(-0.7f, 0.8f, 0.7f), V(0.35f, 0.02f, 0.35f), new Color(0.85f, 0.82f, 0.75f));
            WorldKit.Box(root, "PlateW", V(0.7f, 0.8f, 0.7f), V(0.35f, 0.02f, 0.35f), new Color(0.85f, 0.82f, 0.75f));
            WorldKit.Box(root, "PlateM", V(0f, 0.8f, 0.3f), V(0.35f, 0.02f, 0.35f), new Color(0.85f, 0.82f, 0.75f));
            WorldKit.Box(root, "Pot", V(0f, 0.9f, 0.95f), V(0.4f, 0.2f, 0.4f), new Color(0.35f, 0.35f, 0.38f));
            WorldKit.Box(root, "Cord", V(0f, 3.4f, 0.7f), V(0.02f, 1.7f, 0.02f), new Color(0.1f, 0.1f, 0.1f));
            WorldKit.Box(root, "Shade", V(0f, 2.55f, 0.7f), V(0.75f, 0.18f, 0.75f), new Color(1f, 0.72f, 0.4f), true);

            // Dressing: fridge, sofa, shelves, frames.
            WorldKit.Box(root, "Fridge", V(-6.6f, 1.0f, 2.5f), V(0.95f, 2.0f, 0.8f), new Color(0.7f, 0.72f, 0.74f));
            WorldKit.Box(root, "Sofa", V(6.4f, 0.35f, 1.9f), V(2.1f, 0.7f, 0.95f), new Color(0.15f, 0.25f, 0.2f));
            WorldKit.Box(root, "Shelf", V(-1.5f, 2.3f, 3.0f), V(1.6f, 0.05f, 0.25f), wood);
            WorldKit.Box(root, "FrameA", V(1.0f, 2.5f, 3.0f), V(0.6f, 0.45f, 0.04f), new Color(0.6f, 0.5f, 0.3f));
            WorldKit.Box(root, "FrameB", V(-0.2f, 2.5f, 3.0f), V(0.4f, 0.5f, 0.04f), new Color(0.5f, 0.4f, 0.3f));

            // The dog.
            WorldKit.Box(root, "DogBody", V(-3.2f, 0.3f, -0.6f), V(0.75f, 0.3f, 0.26f), new Color(0.45f, 0.3f, 0.2f));
            var head = WorldKit.Box(root, "DogHead", V(-3.7f, 0.42f, -0.6f), V(0.26f, 0.22f, 0.22f), new Color(0.5f, 0.35f, 0.24f));
            dogHead = head.transform;
            WorldKit.Box(root, "DogTail", V(-2.75f, 0.38f, -0.6f), V(0.25f, 0.06f, 0.06f), new Color(0.45f, 0.3f, 0.2f));
            WorldKit.Box(root, "DogLegA", V(-3.4f, 0.1f, -0.6f), V(0.08f, 0.2f, 0.08f), new Color(0.4f, 0.27f, 0.18f));
            WorldKit.Box(root, "DogLegB", V(-3.0f, 0.1f, -0.6f), V(0.08f, 0.2f, 0.08f), new Color(0.4f, 0.27f, 0.18f));
        }

        static float Hash(int i) => Mathf.Repeat(Mathf.Sin(i * 12.9898f) * 43758.5453f, 1f);

        void Rect(string n, float x0, float x1, float y0, float y1, Color c)
        {
            WorldKit.Box(root, n, V((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, 3.2f), V(x1 - x0, y1 - y0, 0.3f), c);
        }

        Actor Make(string name, Color skin, Color cloth, Color pants, Color hair, float size = 1f)
        {
            var p = Puppet.Create(root, skin, cloth, pants, hair);
            p.name = name;
            p.Size = size;
            return new Actor(p);
        }

        // ---- actors ----

        void BuildActors()
        {
            father = Make("Marcus", new Color(0.8f, 0.62f, 0.5f), new Color(0.42f, 0.2f, 0.12f), new Color(0.15f, 0.17f, 0.25f), new Color(0.1f, 0.07f, 0.05f), 1.05f);
            wife = Make("Claire", new Color(0.86f, 0.7f, 0.6f), new Color(0.78f, 0.7f, 0.58f), new Color(0.2f, 0.2f, 0.28f), new Color(0.35f, 0.2f, 0.12f), 0.97f);
            child = Make("Mia", new Color(0.86f, 0.7f, 0.6f), new Color(0.92f, 0.76f, 0.2f), new Color(0.25f, 0.25f, 0.4f), new Color(0.12f, 0.08f, 0.06f), 0.55f);
            var dark = new Color(0.06f, 0.06f, 0.07f);
            leader = Make("Leader", dark, new Color(0.1f, 0.1f, 0.11f), dark, dark, 1.1f);
            thug2 = Make("Intruder2", dark, new Color(0.08f, 0.08f, 0.09f), dark, dark, 1.0f);
            thug3 = Make("Intruder3", dark, new Color(0.09f, 0.09f, 0.1f), dark, dark, 1.0f);

            // Marcus.
            father.Go(0f, V(-1.7f, 0f, 0.7f), true).Go(27f, V(-1.7f, 0f, 0.7f), true).Go(27.8f, V(-1.9f, 0f, 0.5f), false)
                  .Go(34.9f, V(-1.9f, 0f, 0.5f), false).Go(36.1f, V(-2.6f, 0f, 0.5f), false, 1).Go(40.6f, V(-2.6f, 0f, 0.5f), false)
                  .Go(44f, V(0.5f, 0f, 0.8f), false).Go(59.5f, V(0.5f, 0f, 0.8f), false)
                  .Go(66.4f, V(-1.4f, 0f, 0.8f), false).Go(68f, V(-1.4f, 0f, 0.8f), false).Go(68.01f, V(2.5f, 0f, 0.8f), true);
            Alternate(father, 0f, 11.5f, CinePoses.SitEat, CinePoses.SitBite, 1.6f);
            father.Key(12.0f, CinePoses.SitLean).Key(15.0f, CinePoses.SitEat);
            Alternate(father, 16f, 25.5f, CinePoses.SitBite, CinePoses.SitEat, 1.6f);
            father.Key(26.2f, CinePoses.SitListen).Key(27f, CinePoses.SitListen).Key(27.9f, CinePoses.Alert).Key(35.2f, CinePoses.Alert)
                  .Key(36.1f, CinePoses.Punch).Key(36.9f, CinePoses.Restrain).Key(37.7f, CinePoses.Punch).Key(38.5f, CinePoses.Restrain)
                  .Key(39.3f, CinePoses.Punch).Key(40.3f, Poses.Flinch).Key(41.2f, Poses.StaggerP).Key(42.4f, CinePoses.KneelHeld)
                  .Key(58.8f, CinePoses.KneelHeld).Key(59.6f, CinePoses.CrawlA);
            for (float t = 60.1f; t < 66.3f; t += 0.5f)
                father.Key(t, ((int)((t - 60.1f) / 0.5f) % 2 == 0) ? CinePoses.CrawlB : CinePoses.CrawlA);
            father.Key(66.6f, Poses.Lying).Key(68f, Poses.Lying).Key(68.01f, CinePoses.KneelBowed).Key(77.2f, CinePoses.KneelBowed)
                  .Key(78.6f, CinePoses.KneelHeadUp);

            // Claire.
            wife.Go(0f, V(1.7f, 0f, 0.7f), false).Go(31f, V(1.7f, 0f, 0.7f), false).Go(32.8f, V(3.0f, 0f, 0.9f), true, 1)
                .Go(33.2f, V(3.0f, 0f, 0.9f), false).Go(56f, V(3.0f, 0f, 0.9f), false).Go(56.01f, V(3.35f, 0f, 0.9f), false);
            Alternate(wife, 0f, 7f, CinePoses.SitEat, CinePoses.SitBite, 2.0f);
            wife.Key(7.6f, CinePoses.SitEat).Key(8.2f, CinePoses.SitLaugh).Key(11f, CinePoses.SitLaugh).Key(11.8f, CinePoses.SitEat);
            Alternate(wife, 13f, 25.5f, CinePoses.SitBite, CinePoses.SitEat, 2.0f);
            wife.Key(26.2f, CinePoses.SitListen).Key(30.8f, CinePoses.SitListen).Key(31.8f, CinePoses.Afraid).Key(48.2f, CinePoses.Afraid)
                .Key(49f, CinePoses.Plead).Key(55.8f, CinePoses.Plead).Key(56f, CinePoses.Lying);

            // Mia.
            child.Go(0f, V(-0.2f, 0f, -0.35f), false).Go(28f, V(-0.2f, 0f, -0.35f), false).Go(29.5f, V(-1.3f, 0f, 0f), false)
                 .Go(31.4f, V(-1.3f, 0f, 0f), false).Go(34f, V(3.9f, 0f, 0.95f), true, 2).Go(34.4f, V(3.9f, 0f, 0.95f), false)
                 .Go(59.2f, V(3.9f, 0f, 0.95f), false).Show(0f, 65.3f);
            child.Key(0f, CinePoses.Idle).Key(2.4f, CinePoses.ShowDrawing).Key(9.5f, CinePoses.ShowDrawing).Key(10.6f, HoldDrawing)
                 .Key(27.5f, HoldDrawing).Key(28.5f, CinePoses.Afraid).Key(59f, CinePoses.Afraid).Key(59.3f, CinePoses.Dangle);

            // The three intruders.
            leader.Show(34.5f, 66f).Go(34.6f, V(-4.0f, 0f, 2.7f), true).Go(36f, V(-2.8f, 0f, 0.5f), true, 2).Go(41f, V(-2.8f, 0f, 0.5f), true)
                  .Go(44f, V(-0.5f, 0f, 0.8f), true, 1).Go(46f, V(-0.5f, 0f, 0.8f), true).Go(49f, V(1.9f, 0f, 0.9f), true, 1)
                  .Go(57.5f, V(1.9f, 0f, 0.9f), true).Go(65f, V(-4.0f, 0f, 2.7f), false, 1);
            leader.Key(36f, CinePoses.Restrain).Key(37.8f, CinePoses.Punch).Key(39f, CinePoses.Restrain).Key(46f, CinePoses.Alert)
                  .Key(51.4f, CinePoses.Alert).Key(52.2f, CinePoses.Aim).Key(55.9f, CinePoses.Aim).Key(56f, CinePoses.Recoil).Key(57.2f, CinePoses.Alert);

            thug2.Show(34.7f, 63.5f).Go(34.8f, V(-4.0f, 0f, 2.9f), true).Go(36.4f, V(-0.9f, 0f, 1.5f), true, 2).Go(40.8f, V(-0.9f, 0f, 1.5f), true)
                 .Go(44f, V(-0.1f, 0f, 0.8f), true, 1).Go(57.5f, V(-0.1f, 0f, 0.8f), true).Go(63f, V(-4.0f, 0f, 2.9f), false, 1);
            thug2.Key(36.4f, CinePoses.Alert).Key(44.2f, CinePoses.Restrain).Key(57.4f, CinePoses.Restrain);

            thug3.Show(34.8f, 65.4f).Go(34.9f, V(-4.2f, 0f, 2.8f), true).Go(36.6f, V(-1.0f, 0f, -0.3f), true, 2).Go(42f, V(-1.0f, 0f, -0.3f), true)
                 .Go(48f, V(4.7f, 0f, 0.3f), true, 1).Go(59.2f, V(4.7f, 0f, 0.3f), true).Go(65.2f, V(-4.1f, 0f, 2.8f), false, 1);
            thug3.Key(36.6f, CinePoses.Alert).Key(48.4f, CinePoses.Restrain).Key(59.1f, CinePoses.Restrain);

            // Props that ride on actors: the drawing in Mia's hand, the syndicate emblem on the leader's coat.
            var drawing = WorldKit.Box(root, "Drawing", V(0f, 0f, 0f), V(1f, 1f, 1f), new Color(0.95f, 0.92f, 0.8f));
            paper = drawing.transform;
            paper.SetParent(child.P.Hand, false);
            paper.localPosition = new Vector3(0f, -0.4f, 0.02f);
            paper.localRotation = Quaternion.identity;
            paper.localScale = new Vector3(0.5f, 0.62f, 0.02f);
            AddFigure(paper, -0.26f, new Color(0.8f, 0.2f, 0.2f));
            AddFigure(paper, 0f, new Color(0.2f, 0.35f, 0.8f));
            AddFigure(paper, 0.26f, new Color(0.9f, 0.75f, 0.2f));

            var em = new GameObject("Emblem");
            em.transform.SetParent(root, false);
            emblem = em.transform;
            var gold = new Color(0.95f, 0.75f, 0.25f);
            var ringSr = Art.Make("Ring", Art.Ring, gold, 0.34f, 6, emblem);
            var tower = Art.Make("Tower", Art.Square, gold, 1f, 7, emblem);
            tower.transform.localScale = new Vector3(0.035f, 0.2f, 1f);
            var cap = Art.Make("Cap", Art.Square, gold, 1f, 7, emblem);
            cap.transform.localScale = new Vector3(0.11f, 0.03f, 1f);
            cap.transform.localPosition = new Vector3(0f, 0.1f, 0f);
            // The ring is broken at the top, as in the game logo.
            var gap = Art.Make("Gap", Art.Square, new Color(0.1f, 0.1f, 0.11f), 1f, 8, emblem);
            gap.transform.localScale = new Vector3(0.05f, 0.05f, 1f);
            gap.transform.localPosition = new Vector3(0f, 0.155f, 0f);
        }

        static void AddFigure(Transform paper, float x, Color c)
        {
            var f = WorldKit.Box(paper, "Fig", Vector3.zero, Vector3.one, c);
            f.transform.SetParent(paper, false);
            f.transform.localPosition = new Vector3(x, -0.05f, -0.6f);
            f.transform.localScale = new Vector3(0.1f, 0.34f, 0.6f);
            var head = WorldKit.Box(paper, "FigHead", Vector3.zero, Vector3.one, c);
            head.transform.SetParent(paper, false);
            head.transform.localPosition = new Vector3(x, 0.17f, -0.6f);
            head.transform.localScale = new Vector3(0.14f, 0.1f, 0.6f);
        }

        static void Alternate(Actor a, float t0, float t1, Pose p0, Pose p1, float period)
        {
            bool flip = false;
            for (float t = t0; t < t1; t += period)
            {
                a.Key(t, flip ? p1 : p0);
                flip = !flip;
            }
        }

        // ---- lights ----

        Light MakeLight(string name, LightType type, Color c, float intensity, float range)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            var l = go.AddComponent<Light>();
            l.type = type;
            l.color = c;
            l.intensity = intensity;
            l.range = range;
            return l;
        }

        void BuildLights()
        {
            lamp = MakeLight("Lamp", LightType.Point, new Color(1f, 0.74f, 0.5f), 2.4f, 10f);
            lamp.transform.position = V(0f, 2.3f, 0.2f);
            lamp.shadows = LightShadows.Soft;

            headlight = MakeLight("Headlight", LightType.Spot, new Color(1f, 0.97f, 0.88f), 0f, 30f);
            headlight.spotAngle = 55f;

            fill = MakeLight("Fill", LightType.Point, new Color(0.55f, 0.65f, 0.9f), 0.5f, 9f);

            flash1 = MakeLight("Flashlight1", LightType.Spot, new Color(0.9f, 0.95f, 1f), 0f, 12f);
            flash1.spotAngle = 40f;
            flash2 = MakeLight("Flashlight2", LightType.Spot, new Color(0.9f, 0.95f, 1f), 0f, 12f);
            flash2.spotAngle = 40f;

            blueFill = MakeLight("Window", LightType.Point, new Color(0.3f, 0.4f, 0.9f), 0f, 8f);
            blueFill.transform.position = V(3.4f, 1.8f, 2.4f);
        }

        // ---- per-frame evaluation, all pure functions of time ----

        void RegisterEvals(CinematicDef def)
        {
            def.Evals.Add(t =>
            {
                father.Eval(t); wife.Eval(t); child.Eval(t); leader.Eval(t); thug2.Eval(t); thug3.Eval(t);

                // Mia is carried out over a shoulder.
                if (t >= 59.2f && t <= 65.2f)
                {
                    float dir = thug3.Right ? 1f : -1f;
                    child.P.transform.position = thug3.Pos + new Vector3(0.12f * dir, 1.15f, -0.05f);
                    child.P.Face(thug3.Right);
                }

                if (emblem != null)
                {
                    emblem.gameObject.SetActive(leader.P.gameObject.activeSelf);
                    emblem.position = leader.P.Chest.TransformPoint(new Vector3(0f, 0.3f, -0.26f));
                }
            });

            def.Evals.Add(t =>
            {
                // Door swing.
                float k = Mathf.Clamp01((Time.unscaledTime - doorT0) / doorDur);
                doorPivot.localRotation = Quaternion.Euler(0f, Mathf.Lerp(doorFrom, doorTo, Mathf.SmoothStep(0f, 1f, k)), 0f);

                // The dog barks, then goes quiet.
                float bark = (t > 22.3f && t < 24.3f) ? Mathf.Abs(Mathf.Sin(t * 9f)) * 0.07f : 0f;
                float still = (t > 24.3f) ? -0.05f : 0f;
                dogHead.position = V(-3.7f, 0.42f + bark + still, -0.6f);

                // Rain on the window and in the doorway, from the first headlights on.
                bool rainOn = t > 20f;
                for (int i = 0; i < rainWin.Length; i++)
                {
                    rainWin[i].gameObject.SetActive(rainOn);
                    float y = 2.6f - Mathf.Repeat(t * (3.2f + Hash(i) * 1.4f) + Hash(i + 9) * 1.6f, 1.6f);
                    rainWin[i].position = new Vector3(rainWin[i].position.x, y, rainWin[i].position.z);
                }
                bool doorRain = t > 34.6f && t < 65.5f;
                for (int i = 0; i < rainDoor.Length; i++)
                {
                    rainDoor[i].gameObject.SetActive(doorRain);
                    float y = 2.2f - Mathf.Repeat(t * (3.2f + Hash(i) * 1.4f) + Hash(i + 4) * 2.2f, 2.2f);
                    rainDoor[i].position = new Vector3(rainDoor[i].position.x, y, rainDoor[i].position.z);
                }
            });

            def.Evals.Add(t =>
            {
                bool soft = cine != null && cine.Soft;

                // Ambient: warm home, then cold and dark.
                float cold = Mathf.InverseLerp(33f, 35.5f, t);
                float dark = Mathf.InverseLerp(52f, 53.5f, t);
                var ambient = Color.Lerp(new Color(0.3f, 0.23f, 0.18f), new Color(0.07f, 0.09f, 0.15f), cold);
                RenderSettings.ambientLight = Color.Lerp(ambient, new Color(0.02f, 0.025f, 0.04f), dark);

                // Pendant lamp: steady, flickering from 29.5, dead from 35.2.
                float li = 2.4f;
                if (t > 29.5f && t < 35.2f)
                    li = Mathf.PerlinNoise(t * (soft ? 6f : 22f), 3f) < 0.5f ? 0.15f : 2.4f;
                if (t >= 35.2f) li = 0f;
                lamp.intensity = li;

                // Headlights sweep the room from 24 to 27.5.
                float hk = Mathf.InverseLerp(24f, 27.5f, t);
                headlight.intensity = (t > 24f && t < 27.5f) ? 3.2f : 0f;
                var hp = V(Mathf.Lerp(-11f, 11f, hk), 1.2f, 9f);
                headlight.transform.position = hp;
                headlight.transform.rotation = Quaternion.LookRotation(V(hp.x * 0.35f, 1.6f, 3.0f) - hp);

                // Flashlights from the intruders, off for the silhouette and after.
                bool beams = t > 35.2f && t < 53.4f;
                flash1.intensity = beams ? 3f : 0f;
                flash2.intensity = beams ? 2.4f : 0f;
                if (beams)
                {
                    flash1.transform.position = thug2.Pos + V(0f, 1.4f, -0.3f);
                    flash1.transform.rotation = Quaternion.LookRotation(father.Pos + V(0f, 1f, 0f) - flash1.transform.position);
                    flash2.transform.position = thug3.Pos + V(0f, 1.4f, -0.3f);
                    flash2.transform.rotation = Quaternion.LookRotation(wife.Pos + V(0f, 1.2f, 0f) - flash2.transform.position);
                }

                // The window: dark night, bright for the silhouette, then rain-blue with distant police light.
                Color gc = new Color(0.05f, 0.07f, 0.14f);
                if (t > 53.2f && t < 56f) gc = Color.Lerp(gc, new Color(0.95f, 0.97f, 1f), Mathf.InverseLerp(53.2f, 54.2f, t));
                else if (t >= 56f) gc = new Color(0.08f, 0.1f, 0.2f);
                float blueI = 0f;
                Color blueC = new Color(0.3f, 0.4f, 0.9f);
                if (t > 66f)
                {
                    float pulse = soft ? 0.5f : (Mathf.Sin(t * 5f) > 0f ? 1f : 0f);
                    blueC = soft ? new Color(0.3f, 0.4f, 0.8f) : Color.Lerp(new Color(0.9f, 0.15f, 0.15f), new Color(0.2f, 0.35f, 1f), pulse);
                    blueI = 1.1f;
                    gc = Color.Lerp(gc, blueC * 0.5f, 0.5f);
                }
                if (t >= 53.2f && t < 56f) blueI = 0f;
                Mats.SetColor(glow, gc);
                blueFill.color = blueC;
                blueFill.intensity = blueI;

                // A soft fill that follows the camera so faces read in the dark scenes, and goes for the silhouette.
                var cam = Camera.main;
                if (cam != null) fill.transform.position = cam.transform.position + cam.transform.forward * 0.5f;
                fill.intensity = (t > 53.2f && t < 56.2f) ? 0f : (t < 33f ? 0.25f : 0.6f);
            });
        }
    }
}
