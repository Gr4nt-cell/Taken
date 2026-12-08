using UnityEngine;

namespace Taken
{
    // Procedural sound so the game ships with no audio files.
    public static class AudioSynth
    {
        const int Rate = 44100;

        public static AudioClip Shoot() => Sweep("shoot", 900f, 320f, 0.11f, 0.35f);
        public static AudioClip Hit() => Noise("hit", 0.09f, 0.4f, 1200f);
        public static AudioClip Kill() => Sweep("kill", 260f, 70f, 0.18f, 0.5f);
        public static AudioClip Hurt() => Sweep("hurt", 140f, 45f, 0.3f, 0.7f);
        public static AudioClip Power() => Arpeggio("power", new[] { 392f, 523f, 659f }, 0.09f, 0.35f);
        public static AudioClip Start() => Arpeggio("start", new[] { 262f, 330f, 392f }, 0.1f, 0.35f);
        public static AudioClip Win() => Arpeggio("win", new[] { 392f, 494f, 587f, 784f }, 0.16f, 0.45f);
        public static AudioClip Lose() => Arpeggio("lose", new[] { 330f, 262f, 196f, 131f }, 0.22f, 0.5f);

        // 4 s loop built from whole cycles so it repeats without a click.
        public static AudioClip Drone()
        {
            const float dur = 4f;
            return Make("drone", dur, t =>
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

        static AudioClip Sweep(string name, float f0, float f1, float dur, float vol)
        {
            return Make(name, dur, t =>
            {
                float phase = 2f * Mathf.PI * (f0 * t + (f1 - f0) * t * t / (2f * dur));
                float env = 1f - t / dur;
                return Mathf.Sin(phase) * env * env * vol;
            });
        }

        static AudioClip Noise(string name, float dur, float vol, float cutoff)
        {
            var rng = new System.Random(7);
            float last = 0f;
            float k = Mathf.Clamp01(cutoff / Rate * 6f);
            return Make(name, dur, t =>
            {
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                last += (white - last) * k;
                float env = 1f - t / dur;
                return last * env * env * vol * 2f;
            });
        }

        static AudioClip Arpeggio(string name, float[] notes, float step, float vol)
        {
            float dur = step * notes.Length + 0.12f;
            return Make(name, dur, t =>
            {
                int i = Mathf.Min((int)(t / step), notes.Length - 1);
                float local = t - i * step;
                float env = Mathf.Clamp01(1f - local / (step + 0.12f));
                float tone = Mathf.Sin(2f * Mathf.PI * notes[i] * t) + 0.3f * Mathf.Sin(4f * Mathf.PI * notes[i] * t);
                return tone * env * vol * 0.7f;
            });
        }
    }
}
