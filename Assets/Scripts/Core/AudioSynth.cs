using UnityEngine;

namespace Taken
{
    // Procedural sound so M1 needs no audio files. Real layered SFX and voice arrive with the audio milestone.
    public static class AudioSynth
    {
        const int Rate = 44100;

        public static AudioClip Whoosh(float dur, float vol, float pitch)
        {
            var rng = new System.Random(3);
            float lp = 0f;
            return Make("whoosh", dur, t =>
            {
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                float k = Mathf.Lerp(0.05f, 0.35f * pitch, t / dur);
                lp += (white - lp) * k;
                return lp * Mathf.Sin(Mathf.PI * t / dur) * vol * 2.4f;
            });
        }

        public static AudioClip Impact(float dur, float f0, float f1, float noiseVol, float vol)
        {
            var rng = new System.Random(11);
            float lp = 0f;
            return Make("impact", dur, t =>
            {
                float env = 1f - t / dur;
                float phase = 2f * Mathf.PI * (f0 * t + (f1 - f0) * t * t / (2f * dur));
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (white - lp) * 0.25f;
                return (Mathf.Sin(phase) * env * env + lp * env * env * env * noiseVol) * vol;
            });
        }

        public static AudioClip Ring(float dur, float f, float vol)
        {
            var rng = new System.Random(5);
            return Make("ring", dur, t =>
            {
                float env = Mathf.Exp(-t * 14f);
                float tone = Mathf.Sin(2f * Mathf.PI * f * t) + 0.5f * Mathf.Sin(2f * Mathf.PI * f * 1.5f * t) + 0.3f * Mathf.Sin(2f * Mathf.PI * f * 2.76f * t);
                float click = (float)(rng.NextDouble() * 2.0 - 1.0) * Mathf.Exp(-t * 120f) * 0.6f;
                return (tone * 0.4f * env + click) * vol;
            });
        }

        public static AudioClip Rise(float dur, float f0, float f1, float vol)
        {
            return Make("rise", dur, t =>
            {
                float phase = 2f * Mathf.PI * (f0 * t + (f1 - f0) * t * t / (2f * dur));
                float trem = 0.7f + 0.3f * Mathf.Sin(2f * Mathf.PI * 14f * t);
                float env = Mathf.Clamp01(t / 0.1f) * Mathf.Clamp01((dur - t) / 0.1f);
                return Mathf.Sin(phase) * trem * env * vol;
            });
        }

        public static AudioClip Ping(float dur, float f, float vol)
        {
            return Make("ping", dur, t => Mathf.Sin(2f * Mathf.PI * f * t) * (1f - t / dur) * vol);
        }

        // 4 s loop built from whole cycles so it repeats without a click.
        public static AudioClip Drone()
        {
            return Make("drone", 4f, t =>
            {
                float trem = 0.75f + 0.25f * Mathf.Sin(2f * Mathf.PI * 0.5f * t);
                float a = Mathf.Sin(2f * Mathf.PI * 55f * t);
                float b = Mathf.Sin(2f * Mathf.PI * 82.5f * t) * 0.6f;
                float c = Mathf.Sin(2f * Mathf.PI * 110.25f * t) * 0.25f;
                return (a + b + c) * 0.3f * trem;
            });
        }


        // Per-tier ambient bed: a slow drone plus a pulse. Frequencies and pulse rates are whole cycles of the 4 s loop.
        // Looping 4-second bed per tier. Each theme has its own root, pulse and overtone; the tier number detunes it a little so
        // two tiers on the same theme do not sound identical. Every frequency is a multiple of 0.25 Hz, so the loop is seamless.
        public static AudioClip TierMusic(int tier)
        {
            if (tier <= 0) return Drone();
            var th = Tiers.All[Mathf.Min(tier, Tiers.Count - 1)].Theme;
            float root, pulse, metal, dis = 0f;
            switch (th)
            {
                case Theme.Rooftop: root = 62f; pulse = 1.5f; metal = 3.01f; break;
                case Theme.Warehouse: root = 49f; pulse = 2f; metal = 4.5f; break;
                case Theme.Alley: root = 55f; pulse = 1.75f; metal = 2.5f; break;
                case Theme.Subway: root = 46f; pulse = 2.25f; metal = 3.5f; break;
                case Theme.Sewer: root = 41.5f; pulse = 1.25f; metal = 2.0f; break;
                case Theme.Lab: root = 58f; pulse = 2.5f; metal = 5.0f; break;
                case Theme.Hive: root = 43.5f; pulse = 1.0f; metal = 1.41f; dis = 0.18f; break;
                case Theme.Penthouse: root = 65.5f; pulse = 1.5f; metal = 2.99f; break;
                default: root = 55f; pulse = 1.75f; metal = 3f; break;
            }
            root += (tier % 4) * 0.5f;
            float rootR = Mathf.Round(root * 4f) / 4f;
            return Make("tier" + tier, 4f, t =>
            {
                float trem = 0.8f + 0.2f * Mathf.Sin(2f * Mathf.PI * 0.25f * t);
                float a = Mathf.Sin(2f * Mathf.PI * rootR * t);
                float b = Mathf.Sin(2f * Mathf.PI * rootR * 1.5f * t) * 0.5f;
                float c = Mathf.Sin(2f * Mathf.PI * Mathf.Round(rootR * metal * 4f) / 4f * t) * 0.1f;
                float d = dis * Mathf.Sin(2f * Mathf.PI * Mathf.Round(rootR * 1.414f * 4f) / 4f * t);   // tritone: the aliens' tiers sound wrong
                float beat = Mathf.Pow(Mathf.Abs(Mathf.Sin(Mathf.PI * pulse * t)), 12f);
                float thump = Mathf.Sin(2f * Mathf.PI * 41f * t) * beat * 0.55f;
                return (a + b + c + d) * 0.26f * trem + thump * 0.3f;
            });
        }

        // ---- cinematic sounds (milestone 3) ----

        // Soft piano-ish note: a few decaying partials with a slow attack so it never clicks.
        public static AudioClip Piano(float f, float dur, float vol)
        {
            return Make("piano", dur, t =>
            {
                float env = Mathf.Clamp01(t / 0.012f) * Mathf.Exp(-t * 1.9f) * Mathf.Clamp01((dur - t) / 0.3f);
                float w = Mathf.Sin(2f * Mathf.PI * f * t)
                        + 0.42f * Mathf.Sin(2f * Mathf.PI * f * 2f * t) * Mathf.Exp(-t * 2.5f)
                        + 0.2f * Mathf.Sin(2f * Mathf.PI * f * 3f * t) * Mathf.Exp(-t * 4f)
                        + 0.08f * Mathf.Sin(2f * Mathf.PI * f * 4.01f * t) * Mathf.Exp(-t * 6f);
                return w * env * vol * 0.5f;
            });
        }

        // Looping pad from partials snapped to quarter-hertz so the 4 s loop is seamless.
        public static AudioClip Pad(float[] freqs, float vol, float tremolo = 0.5f)
        {
            var snapped = new float[freqs.Length];
            for (int i = 0; i < freqs.Length; i++) snapped[i] = Mathf.Round(freqs[i] * 4f) / 4f;
            return Make("pad", 4f, t =>
            {
                float s = 0f;
                for (int i = 0; i < snapped.Length; i++) s += Mathf.Sin(2f * Mathf.PI * snapped[i] * t) / (1f + i * 0.4f);
                float trem = 0.8f + 0.2f * Mathf.Sin(2f * Mathf.PI * tremolo * t);
                return s * vol * trem / Mathf.Max(1, snapped.Length) * 1.6f;
            });
        }

        // Looping rain: filtered noise with a cross-faded seam.
        public static AudioClip Rain(float vol)
        {
            const float dur = 4f;
            int n = (int)(Rate * dur);
            var rng = new System.Random(21);
            var data = new float[n];
            float lp = 0f, lp2 = 0f;
            for (int i = 0; i < n; i++)
            {
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (white - lp) * 0.38f;
                lp2 += (lp - lp2) * 0.5f;
                data[i] = (lp - lp2) * 2.2f * vol;
            }
            int x = Rate / 5;
            for (int i = 0; i < x; i++)
            {
                float k = i / (float)x;
                data[n - x + i] = data[n - x + i] * (1f - k) + data[i] * k;
            }
            var clip = AudioClip.Create("rain", n - x, 1, Rate, false);
            var cut = new float[n - x];
            System.Array.Copy(data, cut, n - x);
            clip.SetData(cut, 0);
            return clip;
        }

        // Two-tone distant siren, lowpassed so it reads as far away.
        public static AudioClip Siren(float dur, float vol)
        {
            float lp = 0f, phase = 0f;
            return Make("siren", dur, t =>
            {
                float f = 620f + 180f * Mathf.Sin(2f * Mathf.PI * 0.42f * t);
                phase += 2f * Mathf.PI * f / Rate;
                float raw = Mathf.Sign(Mathf.Sin(phase)) * 0.5f + Mathf.Sin(phase) * 0.5f;
                lp += (raw - lp) * 0.06f;
                float env = Mathf.Clamp01(t / 1.2f) * Mathf.Clamp01((dur - t) / 1.5f);
                return lp * env * vol;
            });
        }

        // Electrical buzz for flickering lights.
        public static AudioClip Buzz(float dur, float vol)
        {
            var rng = new System.Random(9);
            return Make("buzz", dur, t =>
            {
                float gate = ((int)(t * 18f) % 3 == 0 || rng.NextDouble() < 0.02) ? 0.2f : 1f;
                float env = Mathf.Clamp01(t / 0.05f) * Mathf.Clamp01((dur - t) / 0.2f);
                float w = Mathf.Sin(2f * Mathf.PI * 100f * t) + 0.5f * Mathf.Sin(2f * Mathf.PI * 200f * t) + 0.25f * Mathf.Sin(2f * Mathf.PI * 300f * t);
                return w * 0.3f * gate * env * vol;
            });
        }

        // A bark-ish noise burst with a falling pitch. Placeholder for a recorded dog.
        public static AudioClip Bark(float vol)
        {
            var rng = new System.Random(17);
            float phase = 0f, lp = 0f;
            return Make("bark", 0.28f, t =>
            {
                float f = Mathf.Lerp(480f, 260f, t / 0.28f);
                phase += 2f * Mathf.PI * f / Rate;
                float env = Mathf.Exp(-t * 11f) * Mathf.Clamp01(t / 0.01f);
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (white - lp) * 0.3f;
                return (Mathf.Sin(phase) * 0.6f + Mathf.Sin(phase * 2f) * 0.3f + lp * 0.5f) * env * vol;
            });
        }

        // Vowel-like cry: harmonics of a gliding pitch shaped by two formants. A stand-in for recorded voice acting.
        public static AudioClip Cry(float dur, float f0, float f1, float vol, bool scream)
        {
            float phi = 0f;
            var rng = new System.Random(31);
            return Make("cry", dur, t =>
            {
                float k = t / dur;
                float f = Mathf.Lerp(f0, f1, k) * (1f + 0.02f * Mathf.Sin(2f * Mathf.PI * 6f * t));
                phi += 2f * Mathf.PI * f / Rate;
                float s = 0f;
                for (int h = 1; h <= 18; h++)
                {
                    float hf = h * f;
                    float a = Mathf.Exp(-Mathf.Pow((hf - 900f) / 380f, 2f)) + 0.6f * Mathf.Exp(-Mathf.Pow((hf - 2000f) / 700f, 2f));
                    s += Mathf.Sin(phi * h) * a / h;
                }
                float breath = (float)(rng.NextDouble() * 2.0 - 1.0) * (scream ? 0.12f : 0.04f);
                float env = Mathf.Clamp01(t / 0.05f) * Mathf.Clamp01((dur - t) / (scream ? 0.4f : 0.2f));
                return (s * 0.55f + breath) * env * vol;
            });
        }

        static AudioClip Make(string name, float dur, System.Func<float, float> f)
        {
            int n = (int)(Rate * dur);
            var data = new float[n];
            for (int i = 0; i < n; i++) data[i] = Mathf.Clamp(f(i / (float)Rate), -1f, 1f);
            var clip = AudioClip.Create(name, n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }

    // Plays the synthesized clips with a little pitch variation.
    public class Sfx : MonoBehaviour
    {
        static Sfx I;
        AudioSource[] voices;
        AudioSource musicSrc;
        const float MusicBase = 0.22f;

        // 0 silences the ambient drone (cut-scenes bring their own score); 1 is the normal level.
        // Swaps the ambient bed to the one for a tier (0 street, 1 rooftops, 2 warehouses).
        public static void SetMusic(int tier)
        {
            if (I == null || I.musicSrc == null) return;
            tier = Mathf.Clamp(tier, 0, Tiers.Count - 1);
            if (I.musicTier == tier && I.musicSrc.isPlaying) return;
            I.musicTier = tier;
            I.musicSrc.clip = AudioSynth.TierMusic(tier);
            I.musicSrc.Play();
        }

        int musicTier;
        public static void MusicLevel(float k) { if (I != null && I.musicSrc != null) I.musicSrc.volume = MusicBase * Mathf.Clamp01(k); }
        int next;
        AudioClip shot, whooshL, whooshH, hitL, hitH, hitF, block, parry, roll, charge, boom, ping, hurt, thrown;

        public static void Init()
        {
            if (I != null) return;
            var go = new GameObject("Sfx");
            I = go.AddComponent<Sfx>();
            I.Build();
        }

        void Build()
        {
            voices = new AudioSource[10];
            for (int i = 0; i < voices.Length; i++)
            {
                voices[i] = gameObject.AddComponent<AudioSource>();
                voices[i].playOnAwake = false;
            }
            shot = AudioSynth.Impact(0.2f, 520f, 110f, 1f, 0.7f);
            whooshL = AudioSynth.Whoosh(0.16f, 0.3f, 1f);
            whooshH = AudioSynth.Whoosh(0.28f, 0.45f, 0.6f);
            hitL = AudioSynth.Impact(0.16f, 220f, 70f, 0.5f, 0.8f);
            hitH = AudioSynth.Impact(0.3f, 150f, 40f, 0.8f, 1f);
            hitF = AudioSynth.Impact(0.6f, 100f, 28f, 1f, 1f);
            block = AudioSynth.Ring(0.25f, 880f, 0.7f);
            parry = AudioSynth.Ring(0.4f, 1320f, 0.9f);
            roll = AudioSynth.Whoosh(0.35f, 0.25f, 0.4f);
            charge = AudioSynth.Rise(1.4f, 120f, 620f, 0.35f);
            boom = AudioSynth.Impact(0.8f, 90f, 24f, 1f, 1f);
            ping = AudioSynth.Ping(0.15f, 700f, 0.4f);
            hurt = AudioSynth.Impact(0.25f, 180f, 60f, 0.6f, 0.9f);
            thrown = AudioSynth.Whoosh(0.3f, 0.4f, 0.5f);

            musicSrc = gameObject.AddComponent<AudioSource>();
            musicSrc.clip = AudioSynth.Drone();
            musicSrc.loop = true;
            musicSrc.volume = MusicBase;
            musicSrc.Play();
        }

        static void Play(AudioClip c, float vol = 1f, float pitchVar = 0.08f)
        {
            if (I == null || c == null) return;
            var v = I.voices[I.next++ % I.voices.Length];
            v.pitch = 1f + Random.Range(-pitchVar, pitchVar);
            v.PlayOneShot(c, vol);
        }

        public static void Whoosh(bool heavy) => Play(heavy ? I?.whooshH : I?.whooshL, 0.8f);
        public static void Hit(bool heavy, bool finisher) => Play(finisher ? I?.hitF : heavy ? I?.hitH : I?.hitL, 1f);
        public static void Shot() => Play(I?.shot, 0.9f, 0.05f);
        public static void Block() => Play(I?.block, 0.8f);
        public static void Parry() => Play(I?.parry, 1f, 0.02f);
        public static void Roll() => Play(I?.roll, 0.7f);
        public static void Charge() => Play(I?.charge, 0.8f, 0f);
        public static void Boom() => Play(I?.boom, 1f);
        public static void Ping() => Play(I?.ping, 0.8f, 0.02f);
        public static void Hurt() => Play(I?.hurt, 1f);
        public static void Throw() => Play(I?.thrown, 0.9f);
    }
}
