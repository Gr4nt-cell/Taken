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

            var music = gameObject.AddComponent<AudioSource>();
            music.clip = AudioSynth.Drone();
            music.loop = true;
            music.volume = 0.22f;
            music.Play();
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
