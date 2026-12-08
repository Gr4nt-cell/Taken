using System.Collections.Generic;
using UnityEngine;

namespace Taken
{
    // Audio for cut-scenes: a piano voice pool, looping bed layers (pad, rain, siren, buzz) with fades, one-shot effects,
    // and a voice hook. Everything is synthesized for now; drop recorded clips in Resources/Voice/<id> to replace the voice stand-ins.
    public class CineAudio : MonoBehaviour
    {
        class Layer
        {
            public AudioSource Src;
            public float Target, Rate, Base;
        }

        readonly Dictionary<string, AudioClip> cache = new();
        readonly Dictionary<string, Layer> layers = new();
        AudioSource[] oneShots;
        int nextShot;

        // Multiplies the loud effects (gunshot, scream, door, percussion) and the score. Set from the toned-down setting.
        public float Soft = 1f;

        public static CineAudio Create(Transform parent, bool tonedDown)
        {
            var go = new GameObject("CineAudio");
            go.transform.SetParent(parent, false);
            var a = go.AddComponent<CineAudio>();
            a.Soft = tonedDown ? 0.45f : 1f;
            a.oneShots = new AudioSource[12];
            for (int i = 0; i < a.oneShots.Length; i++)
            {
                a.oneShots[i] = go.AddComponent<AudioSource>();
                a.oneShots[i].playOnAwake = false;
            }
            return a;
        }

        AudioClip Get(string key, System.Func<AudioClip> make)
        {
            if (!cache.TryGetValue(key, out var c)) cache[key] = c = make();
            return c;
        }

        static float Hz(int midi) => 440f * Mathf.Pow(2f, (midi - 69) / 12f);

        public void Piano(int midi, float vol = 0.8f)
        {
            var clip = Get("piano" + midi, () => AudioSynth.Piano(Hz(midi), 3.2f, 1f));
            One(clip, vol * (0.6f + 0.4f * Soft), 0.01f);
        }

        // Named one-shot effects. "loud" ones are scaled down in toned-down mode.
        public void Hit(string id, float vol = 1f)
        {
            bool loud = false;
            AudioClip c;
            switch (id)
            {
                case "door": c = Get(id, () => AudioSynth.Impact(0.7f, 150f, 32f, 1f, 1f)); loud = true; break;
                case "bark": c = Get(id, () => AudioSynth.Bark(0.8f)); break;
                case "boom": c = Get(id, () => AudioSynth.Impact(1.0f, 72f, 24f, 0.7f, 1f)); loud = true; break;
                case "heart": c = Get(id, () => AudioSynth.Impact(0.3f, 64f, 36f, 0.12f, 1f)); loud = true; break;
                case "gun": c = Get(id, () => AudioSynth.Impact(1.2f, 760f, 50f, 1f, 1f)); loud = true; break;
                case "scream": c = Get(id, () => AudioSynth.Cry(1.5f, 620f, 880f, 0.9f, true)); loud = true; break;
                case "cry": c = Get(id, () => AudioSynth.Cry(1.0f, 520f, 420f, 0.7f, false)); break;
                case "clink": c = Get(id, () => AudioSynth.Ring(0.3f, 2600f, 0.35f)); break;
                case "thud": c = Get(id, () => AudioSynth.Impact(0.28f, 130f, 48f, 0.6f, 1f)); loud = true; break;
                case "scuffle": c = Get(id, () => AudioSynth.Whoosh(0.35f, 0.5f, 0.5f)); break;
                case "car": c = Get(id, () => AudioSynth.Whoosh(1.6f, 0.5f, 0.3f)); break;
                case "sting": c = Get(id, () => AudioSynth.Rise(1.2f, 90f, 420f, 0.5f)); loud = true; break;
                case "slam": c = Get(id, () => AudioSynth.Impact(1.4f, 90f, 22f, 1f, 1f)); loud = true; break;
                default: return;
            }
            One(c, vol * (loud ? Soft : 1f), 0.04f);
        }

        // Voice line: plays a recorded clip if the project has one, otherwise nothing (the subtitle carries it).
        public bool Voice(string id)
        {
            var clip = Resources.Load<AudioClip>("Voice/" + id);
            if (clip == null) return false;
            One(clip, 1f, 0f);
            return true;
        }

        // Looping bed. Fades to volume over fade seconds; volume 0 stops it after the fade.
        public void Bed(string id, float volume, float fade)
        {
            if (!layers.TryGetValue(id, out var l))
            {
                if (volume <= 0f) return;
                var src = gameObject.AddComponent<AudioSource>();
                src.loop = true;
                src.playOnAwake = false;
                src.volume = 0f;
                src.clip = BedClip(id);
                src.Play();
                l = new Layer { Src = src };
                layers[id] = l;
            }
            l.Base = volume;
            l.Target = volume * (id == "rain" || id == "siren" ? 1f : Soft);
            l.Rate = Mathf.Abs(l.Target - l.Src.volume) / Mathf.Max(0.01f, fade);
        }

        AudioClip BedClip(string id)
        {
            switch (id)
            {
                case "padWarm": return Get(id, () => AudioSynth.Pad(new[] { 110f, 164.75f, 220f, 261.75f }, 0.5f, 0.25f));
                case "padDark": return Get(id, () => AudioSynth.Pad(new[] { 55f, 58.25f, 82.5f, 110.25f, 116.5f }, 0.6f, 0.75f));
                case "rain": return Get(id, () => AudioSynth.Rain(0.8f));
                case "siren": return Get(id, () => AudioSynth.Siren(4f, 0.5f));
                case "buzz": return Get(id, () => AudioSynth.Buzz(4f, 0.6f));
                default: return Get("padDark", () => AudioSynth.Pad(new[] { 55f, 82.5f }, 0.5f));
            }
        }

        void One(AudioClip c, float vol, float pitchVar)
        {
            if (c == null || oneShots == null) return;
            var s = oneShots[nextShot++ % oneShots.Length];
            s.pitch = 1f + Random.Range(-pitchVar, pitchVar);
            s.PlayOneShot(c, Mathf.Clamp01(vol));
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            foreach (var l in layers.Values)
                l.Src.volume = Mathf.MoveTowards(l.Src.volume, l.Target, l.Rate * dt);
        }

        public void FadeAll(float seconds)
        {
            foreach (var kv in layers) Bed(kv.Key, 0f, seconds);
        }
    }
}
