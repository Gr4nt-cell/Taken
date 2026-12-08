using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Taken
{
    public class CineShot
    {
        public float T0, T1;
        public Vector3 PosA, PosB, LookA, LookB;
        public float FovA = 40f, FovB = 40f;
        public float Shake;          // handheld amount, 0 for a locked-off tripod shot
        public bool Smooth = true;   // ease the move; false for a constant-speed push
    }

    public class CineCue { public float T; public Action<Cinematic> Do; public bool Fired; }
    public class CineSub { public float T0, T1; public string Who, Text; }
    public class CineCard { public float T0, T1; public string Big, Small; public bool Logo; }

    // Everything a cut-scene is made of. Evals are pure functions of time that pose actors, props and lights,
    // so a scene is deterministic and can be skipped or scrubbed. This is the engine-side stand-in for a
    // Timeline asset: swap the data for a Timeline + Cinemachine rig later without touching the player.
    public class CinematicDef
    {
        public string Name;
        public float Length;
        public readonly List<CineShot> Shots = new();
        public readonly List<CineCue> Cues = new();
        public readonly List<CineSub> Subs = new();
        public readonly List<CineCard> Cards = new();
        public readonly List<Action<float>> Evals = new();
        public Func<float, float> Fade = t => 0f;   // black overlay, 0 clear .. 1 black
        public Action<Transform, Cinematic> Build;  // creates the set under the given root
        public float LetterboxStart = 0f;
        // A pre-rendered clip (Resources/Cinematics/<name>). When present it replaces the in-engine scene and plays through a VideoPlayer;
        // subtitles still come from Subs, so keep their times matched to the clip.
        public UnityEngine.Video.VideoClip Video;

        public void Cue(float t, Action<Cinematic> a) { Cues.Add(new CineCue { T = t, Do = a }); }
        public void Sub(float t0, float t1, string who, string text) { Subs.Add(new CineSub { T0 = t0, T1 = t1, Who = who, Text = text }); }
    }

    // Plays a CinematicDef: drives the camera through its shots, evaluates the scene, fires audio cues,
    // draws letterbox bars, subtitles, title cards and the fade, and handles skipping.
    public class Cinematic : MonoBehaviour
    {
        public static bool Active { get; set; }

        public CineAudio Audio;
        public bool Soft;                    // toned-down mode: gentler shake, no flashes
        public float Time01 => def != null ? t / def.Length : 0f;

        CinematicDef def;
        Camera cam;
        float t;
        float skipPromptUntil;
        bool skippable, done;
        Action<bool> onDone;
        Transform worldRoot;
        UnityEngine.Video.VideoPlayer video;
        Image barTop, barBot, fade, ring;
        Text sub, skipHint, cardBig, cardSmall;
        float shakeSeed;

        public static Cinematic Play(CinematicDef def, bool skippable, Action<bool> onDone)
        {
            var go = new GameObject("Cinematic");
            var c = go.AddComponent<Cinematic>();
            c.Begin(def, skippable, onDone);
            return c;
        }

        void Begin(CinematicDef d, bool canSkip, Action<bool> finished)
        {
            def = d;
            skippable = canSkip;
            onDone = finished;
            Soft = SaveData.TonedDown;
            Active = true;
            GameInput.Suppress = true;
            shakeSeed = UnityEngine.Random.value * 100f;

            cam = Camera.main;
            SideCamera.SetActive(false);
            Sfx.MusicLevel(0f);
            TimeFx.Paused = false;

            worldRoot = new GameObject("CineWorld").transform;
            worldRoot.SetParent(transform, false);
            Audio = CineAudio.Create(transform, Soft);
            BuildUi();
            if (d.Video != null && cam != null)
            {
                // Pre-rendered path: the clip supplies picture, sound, title and fades.
                d.Length = (float)d.Video.length;
                var src = gameObject.AddComponent<AudioSource>();
                video = cam.gameObject.AddComponent<UnityEngine.Video.VideoPlayer>();
                video.playOnAwake = false;
                video.clip = d.Video;
                video.isLooping = false;
                video.renderMode = UnityEngine.Video.VideoRenderMode.CameraNearPlane;
                video.targetCamera = cam;
                video.audioOutputMode = UnityEngine.Video.VideoAudioOutputMode.AudioSource;
                video.SetTargetAudioSource(0, src);
                video.loopPointReached += _ => Finish(false);
                video.Play();
                barTop.enabled = barBot.enabled = fade.enabled = false;
            }
            else
            {
                d.Build?.Invoke(worldRoot, this);
                Apply(0f);
            }
        }

        // ---- UI ----

        void BuildUi()
        {
            var cv = new GameObject("CineCanvas");
            cv.transform.SetParent(transform, false);
            var canvas = cv.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 200;
            var root = cv.GetComponent<RectTransform>();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            float h = Screen.height;

            barTop = Img(root, "BarTop", Color.black);
            barTop.rectTransform.anchorMin = new Vector2(0f, 1f); barTop.rectTransform.anchorMax = new Vector2(1f, 1f);
            barTop.rectTransform.pivot = new Vector2(0.5f, 1f); barTop.rectTransform.sizeDelta = new Vector2(0f, h * 0.11f);
            barBot = Img(root, "BarBottom", Color.black);
            barBot.rectTransform.anchorMin = new Vector2(0f, 0f); barBot.rectTransform.anchorMax = new Vector2(1f, 0f);
            barBot.rectTransform.pivot = new Vector2(0.5f, 0f); barBot.rectTransform.sizeDelta = new Vector2(0f, h * 0.11f);

            sub = Txt(root, "Sub", font, (int)(h * 0.042f), TextAnchor.MiddleCenter, Palette.Ash);
            Place(sub.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, h * 0.055f), new Vector2(Screen.width * 0.9f, h * 0.1f));
            sub.horizontalOverflow = HorizontalWrapMode.Wrap;

            // Title card: ring behind big text.
            ring = Img(root, "CardRing", Color.clear);
            ring.sprite = Art.Ring;
            Place(ring.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, h * 0.02f), new Vector2(h * 0.95f, h * 0.95f));
            cardBig = Txt(root, "CardBig", font, (int)(h * 0.2f), TextAnchor.MiddleCenter, Palette.Ash);
            Place(cardBig.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, h * 0.03f), new Vector2(Screen.width, h * 0.3f));
            cardSmall = Txt(root, "CardSmall", font, (int)(h * 0.04f), TextAnchor.MiddleCenter, Palette.Ember);
            Place(cardSmall.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -h * 0.17f), new Vector2(Screen.width, h * 0.08f));

            fade = Img(root, "Fade", Color.black);
            fade.rectTransform.anchorMin = Vector2.zero; fade.rectTransform.anchorMax = Vector2.one;
            fade.rectTransform.offsetMin = fade.rectTransform.offsetMax = Vector2.zero;

            skipHint = Txt(root, "Skip", font, (int)(h * 0.032f), TextAnchor.UpperRight, Palette.Ash);
            Place(skipHint.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-h * 0.04f, -h * 0.13f), new Vector2(h * 1.2f, h * 0.06f));
            skipHint.text = "";
        }

        static Image Img(RectTransform root, string name, Color c)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(root, false);
            var i = go.AddComponent<Image>();
            i.sprite = Art.Square;
            i.color = c;
            i.raycastTarget = false;
            return i;
        }

        static Text Txt(RectTransform root, string name, Font f, int size, TextAnchor a, Color c)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(root, false);
            var t = go.AddComponent<Text>();
            t.font = f; t.fontSize = size; t.alignment = a; t.color = c;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        static void Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        // ---- per frame ----

        void Update()
        {
            if (done) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            t = video != null ? (float)video.time : t + dt;
            HandleSkip();
            if (done) return;
            if (video != null) { ApplyVideoSubs(t); return; }
            if (t >= def.Length) { Finish(false); return; }

            foreach (var c in def.Cues)
            {
                if (c.Fired || c.T > t) continue;
                c.Fired = true;
                c.Do?.Invoke(this);
            }
            Apply(t);
        }

        void ApplyVideoSubs(float time)
        {
            string line = "";
            if (SaveData.Subtitles)
                foreach (var s in def.Subs)
                    if (time >= s.T0 && time <= s.T1)
                        line += (line.Length > 0 ? "\n" : "") + (string.IsNullOrEmpty(s.Who) ? "" : "<color=#ffd27a>" + s.Who + "</color>  ") + s.Text;
            sub.text = line;
        }

        void HandleSkip()
        {
            if (!skippable) { skipHint.text = ""; return; }
            bool press = GameInput.F.Pause || GameInput.F.MenuConfirm;
            foreach (var p in GameInput.Pointers) if (p.Began) press = true;
            if (press)
            {
                if (Time.unscaledTime < skipPromptUntil) { Finish(true); return; }
                skipPromptUntil = Time.unscaledTime + 2.5f;
            }
            skipHint.text = Time.unscaledTime < skipPromptUntil ? "Press again to skip" : "";
        }

        void Apply(float time)
        {
            foreach (var e in def.Evals) e(time);
            DriveCamera(time);

            // Letterbox slides in over the first second.
            float bar = Mathf.Clamp01((time - def.LetterboxStart) / 1f);
            float h = Screen.height * 0.11f * Poses.Smooth(bar);
            barTop.rectTransform.sizeDelta = new Vector2(0f, h);
            barBot.rectTransform.sizeDelta = new Vector2(0f, h);

            var fc = fade.color; fc.a = Mathf.Clamp01(def.Fade(time)); fade.color = fc;

            string line = "";
            if (SaveData.Subtitles)
                foreach (var s in def.Subs)
                    if (time >= s.T0 && time <= s.T1)
                        line += (line.Length > 0 ? "\n" : "") + (string.IsNullOrEmpty(s.Who) ? "" : "<color=#ffd27a>" + s.Who + "</color>  ") + s.Text;
            sub.text = line;

            CineCard card = null;
            foreach (var c in def.Cards) if (time >= c.T0 && time <= c.T1) card = c;
            if (card != null)
            {
                float a = Mathf.Clamp01((time - card.T0) / 0.5f);
                cardBig.text = card.Big ?? "";
                cardSmall.text = card.Small ?? "";
                var bc = Palette.Ash; bc.a = a; cardBig.color = bc;
                var sc = Palette.Ember; sc.a = a; cardSmall.color = sc;
                var rc = card.Logo ? Palette.Ember : Color.clear; rc.a = card.Logo ? a * 0.85f : 0f; ring.color = rc;
            }
            else { cardBig.text = ""; cardSmall.text = ""; ring.color = Color.clear; }
        }

        void DriveCamera(float time)
        {
            if (cam == null) return;
            CineShot shot = null;
            foreach (var s in def.Shots) if (time >= s.T0) shot = s;
            if (shot == null) return;

            float k = Mathf.Clamp01((time - shot.T0) / Mathf.Max(0.01f, shot.T1 - shot.T0));
            if (shot.Smooth) k = Mathf.SmoothStep(0f, 1f, k);
            Vector3 pos = Vector3.Lerp(shot.PosA, shot.PosB, k);
            Vector3 look = Vector3.Lerp(shot.LookA, shot.LookB, k);
            float fov = Mathf.Lerp(shot.FovA, shot.FovB, k);

            float amp = shot.Shake * (Soft ? 0.4f : 1f);
            Vector3 jitter = Vector3.zero;
            float roll = 0f;
            if (amp > 0f)
            {
                float n = time * 1.7f + shakeSeed;
                jitter = new Vector3(Mathf.PerlinNoise(n, 0f) - 0.5f, Mathf.PerlinNoise(0f, n) - 0.5f, Mathf.PerlinNoise(n, n) - 0.5f) * 0.12f * amp;
                roll = (Mathf.PerlinNoise(n, 9f) - 0.5f) * 2.5f * amp;
            }

            cam.transform.position = pos + jitter;
            cam.transform.rotation = Quaternion.LookRotation(look - pos, Vector3.up) * Quaternion.Euler(0f, 0f, roll);
            cam.fieldOfView = fov;
        }

        void Finish(bool skipped)
        {
            if (done) return;
            done = true;
            Active = false;
            GameInput.Suppress = false;
            SideCamera.SetActive(true);
            Sfx.MusicLevel(1f);
            if (video != null) Destroy(video);
            var cb = onDone;
            Destroy(gameObject);
            cb?.Invoke(skipped);
        }

        void OnDestroy()
        {
            if (!done) { Active = false; GameInput.Suppress = false; }
        }
    }
}
