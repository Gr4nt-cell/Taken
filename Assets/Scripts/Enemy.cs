using UnityEngine;

namespace Taken
{
    // A Taken: someone the dark already took, still coming for the ember.
    public class Enemy : MonoBehaviour
    {
        public bool Brute { get; private set; }
        public float Radius { get; private set; }
        public float Damage { get; private set; }
        public int Hp { get; private set; }
        public Vector2 Pos => transform.position;

        float speed, phase, hitTimer;
        Vector2 knock;
        SpriteRenderer body;
        Color baseColor;

        public static Enemy Spawn(Vector2 pos, bool brute, float difficulty, Transform parent)
        {
            var go = new GameObject(brute ? "Brute" : "Wisp");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var e = go.AddComponent<Enemy>();
            e.Brute = brute;
            e.Radius = brute ? 0.55f : 0.32f;
            e.Damage = brute ? 20f : 10f;
            e.Hp = brute ? 4 : 1;
            e.speed = brute ? 1.6f : Mathf.Lerp(2.1f, 3.2f, difficulty);
            e.phase = Random.value * 10f;
            e.baseColor = brute ? Palette.Brute : Palette.Wraith;

            float size = e.Radius * 2f;
            e.body = Art.Make("Body", Art.Circle, e.baseColor, size, 5, go.transform);
            float eye = size * 0.16f;
            float off = size * 0.18f;
            var l = Art.Make("EyeL", Art.Circle, Palette.Gold, eye, 6, go.transform);
            var r = Art.Make("EyeR", Art.Circle, Palette.Gold, eye, 6, go.transform);
            l.transform.localPosition = new Vector3(-off, off * 0.5f, 0f);
            r.transform.localPosition = new Vector3(off, off * 0.5f, 0f);
            return e;
        }

        // Returns true if this hit killed it.
        public bool Hit(int damage, Vector2 dir)
        {
            Hp -= damage;
            hitTimer = 0.1f;
            knock += dir * (Brute ? 2.5f : 6f);
            return Hp <= 0;
        }

        public void Tick(float dt, Vector2 target)
        {
            Vector2 pos = transform.position;
            Vector2 dir = target - pos;
            float dist = dir.magnitude;
            if (dist > 0.001f) dir /= dist;

            Vector2 side = new Vector2(-dir.y, dir.x);
            float sway = Brute ? 0f : Mathf.Sin(Time.time * 3f + phase) * 0.6f;
            Vector2 vel = dir * speed + side * sway + knock;
            knock *= Mathf.Exp(-8f * dt);
            transform.position = pos + vel * dt;

            if (hitTimer > 0f)
            {
                hitTimer -= dt;
                body.color = Color.Lerp(baseColor, Palette.Ash, Mathf.Clamp01(hitTimer / 0.1f));
            }
            else
            {
                body.color = baseColor;
            }
        }
    }
}
