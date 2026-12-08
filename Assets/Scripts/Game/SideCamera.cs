using UnityEngine;

namespace Taken
{
    // Side-on 2.5D camera: follows the player with look-ahead, shakes on impacts and punches in on heavy hits.
    // (Cinemachine takes over for cut-scenes in the cinematics milestone.)
    public class SideCamera : MonoBehaviour
    {
        static SideCamera I;

        public Transform Target;

        Camera cam;
        float shake, punch;
        float x, lookAhead;

        const float BaseDistance = 7.8f;
        const float BaseFov = 34f;

        // Half the visible width at the fighting plane, so levels can lock the arena to exactly what is on screen.
        public static float HalfWidth => I != null && I.cam != null
            ? Mathf.Tan(BaseFov * 0.5f * Mathf.Deg2Rad) * BaseDistance * I.cam.aspect
            : 4.2f;

        // Points the camera at a new fighter (a new level or mode) and snaps to it.
        public static void Retarget(Transform target)
        {
            if (I == null || target == null) return;
            I.Target = target;
            I.x = target.position.x;
        }

        // Cut-scenes drive the camera themselves; turn the follow camera off while they play.
        public static void SetActive(bool on)
        {
            if (I == null) return;
            I.enabled = on;
            if (on && I.Target != null) I.x = I.Target.position.x;
        }

        public static void Shake(float amount)
        {
            if (I != null) I.shake = Mathf.Max(I.shake, amount);
        }

        public static void Punch(float amount)
        {
            if (I != null) I.punch = Mathf.Max(I.punch, Mathf.Clamp01(amount));
        }

        public static SideCamera Setup(Camera camera, Transform target)
        {
            var sc = camera.gameObject.GetComponent<SideCamera>();
            if (sc == null) sc = camera.gameObject.AddComponent<SideCamera>();
            sc.cam = camera;
            sc.Target = target;
            sc.x = target.position.x;
            camera.orthographic = false;
            camera.fieldOfView = BaseFov;
            camera.nearClipPlane = 0.3f;
            camera.farClipPlane = 80f;
            I = sc;
            return sc;
        }

        void LateUpdate()
        {
            if (Target == null) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);

            var f = Target.GetComponent<Fighter>();
            float wantAhead = f != null ? f.Dir * 1.4f : 0f;
            lookAhead = Mathf.Lerp(lookAhead, wantAhead, 1f - Mathf.Exp(-2f * dt));

            float halfView = HalfWidth;
            float lo = Arena.XMin + halfView, hi = Arena.XMax - halfView;
            float want = Target.position.x + lookAhead;
            float targetX = lo > hi ? (Arena.XMin + Arena.XMax) * 0.5f : Mathf.Clamp(want, lo, hi);
            x = Mathf.Lerp(x, targetX, 1f - Mathf.Exp(-5f * dt));

            punch = Mathf.Max(0f, punch - dt * 2.5f);
            shake *= Mathf.Exp(-7f * dt);

            float dist = BaseDistance - punch * 1.6f;
            float lift = Mathf.Max(0f, Target.position.y) * 0.25f;
            Vector3 focus = new Vector3(x, 1.15f + lift, 0f);
            Vector3 pos = focus + new Vector3(0f, 0.55f, -dist);

            float t = Time.unscaledTime;
            Vector3 jitter = new Vector3(Mathf.PerlinNoise(t * 40f, 0f) - 0.5f, Mathf.PerlinNoise(0f, t * 40f) - 0.5f, 0f) * (shake * 0.7f);
            float roll = (Mathf.PerlinNoise(t * 25f, 7f) - 0.5f) * shake * 3f;

            transform.position = pos + jitter;
            transform.rotation = Quaternion.LookRotation(focus - pos, Vector3.up) * Quaternion.Euler(0f, 0f, roll);
            cam.fieldOfView = Mathf.Lerp(BaseFov, BaseFov - 5f, punch);
        }

        void OnDestroy()
        {
            if (I == this) I = null;
        }
    }
}
