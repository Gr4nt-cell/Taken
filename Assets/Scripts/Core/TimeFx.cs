using UnityEngine;

namespace Taken
{
    // Owns Time.timeScale: hit-stop freezes, slow-mo finishers and pause.
    [DefaultExecutionOrder(-200)]
    public class TimeFx : MonoBehaviour
    {
        public static bool Paused;

        static TimeFx I;
        float hitstop, slowTime, slowScale = 1f;

        public static void Hitstop(float seconds)
        {
            if (I != null) I.hitstop = Mathf.Max(I.hitstop, seconds);
        }

        public static void SlowMo(float scale, float seconds)
        {
            if (I == null) return;
            I.slowScale = scale;
            I.slowTime = Mathf.Max(I.slowTime, seconds);
        }

        void Awake()
        {
            I = this;
            Paused = false;
        }

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            hitstop = Mathf.Max(0f, hitstop - dt);
            slowTime = Mathf.Max(0f, slowTime - dt);

            float s = 1f;
            if (Paused || hitstop > 0f) s = 0f;
            else if (slowTime > 0f) s = Mathf.Lerp(1f, slowScale, Mathf.Clamp01(slowTime / 0.2f)); // eases back to 1 over the last 0.2 s
            Time.timeScale = s;
        }

        void OnDestroy()
        {
            Time.timeScale = 1f;
            if (I == this) I = null;
        }
    }
}
