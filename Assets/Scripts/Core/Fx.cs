using System.Collections.Generic;
using UnityEngine;

namespace Taken
{
    // Sparks, dust and ground shockwaves drawn as sprites in the 3D scene (in front of the fighters).
    public class Fx : MonoBehaviour
    {
        public static Fx I;

        class Particle
        {
            public Transform T;
            public SpriteRenderer Sr;
            public Vector3 Vel;
            public float Life, Max, Size;
            public Color Color;
            public bool Gravity;
        }

        class Ring
        {
            public Transform T;
            public SpriteRenderer Sr;
            public float Life, Max, Radius;
            public Color Color;
        }

        readonly List<Particle> live = new();
        readonly Stack<Particle> pool = new();
        readonly List<Ring> rings = new();

        void Awake() { I = this; }

        public void Burst(Vector3 pos, Color color, int count, float speed, float size = 0.16f, bool gravity = true)
        {
            for (int i = 0; i < count; i++)
            {
                var p = pool.Count > 0 ? pool.Pop() : Create();
                float ang = Random.value * Mathf.PI * 2f;
                float spd = speed * Random.Range(0.35f, 1f);
                p.Vel = new Vector3(Mathf.Cos(ang) * spd, Mathf.Sin(ang) * spd * 0.8f + (gravity ? speed * 0.25f : 0f), Random.Range(-0.5f, 0.2f));
                p.Max = p.Life = Random.Range(0.25f, 0.6f);
                p.Size = size * Random.Range(0.6f, 1.2f);
                p.Color = color;
                p.Gravity = gravity;
                p.T.position = new Vector3(pos.x, pos.y, Mathf.Min(pos.z, -0.5f));
                p.Sr.enabled = true;
                live.Add(p);
            }
        }

        public void Shockwave(Vector3 pos, Color color, float radius)
        {
            var sr = Art.Make("Shockwave", Art.Ring, color, 0.1f, 3, transform);
            sr.transform.position = new Vector3(pos.x, 0.06f, pos.z);
            sr.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            rings.Add(new Ring { T = sr.transform, Sr = sr, Life = 0.45f, Max = 0.45f, Radius = radius, Color = color });
        }

        Particle Create()
        {
            var sr = Art.Make("fx", Art.Circle, Color.white, 0.2f, 12, transform);
            return new Particle { T = sr.transform, Sr = sr };
        }

        public void Clear()
        {
            foreach (var p in live)
            {
                p.Sr.enabled = false;
                pool.Push(p);
            }
            live.Clear();
            foreach (var r in rings) if (r.T != null) Destroy(r.T.gameObject);
            rings.Clear();
        }

        void Update()
        {
            float dt = Time.deltaTime;

            for (int i = live.Count - 1; i >= 0; i--)
            {
                var p = live[i];
                p.Life -= dt;
                if (p.Life <= 0f)
                {
                    p.Sr.enabled = false;
                    pool.Push(p);
                    live.RemoveAt(i);
                    continue;
                }
                float k = p.Life / p.Max;
                if (p.Gravity) p.Vel.y -= 14f * dt;
                p.Vel.x *= Mathf.Exp(-2.5f * dt);
                p.T.position += p.Vel * dt;
                p.T.localScale = Vector3.one * p.Size * k;
                var c = p.Color;
                c.a = k;
                p.Sr.color = c;
            }

            for (int i = rings.Count - 1; i >= 0; i--)
            {
                var r = rings[i];
                r.Life -= dt;
                if (r.Life <= 0f)
                {
                    Destroy(r.T.gameObject);
                    rings.RemoveAt(i);
                    continue;
                }
                float k = 1f - r.Life / r.Max;
                float s = r.Radius * 2f * (1f - (1f - k) * (1f - k));
                r.T.localScale = new Vector3(s, s, 1f);
                var c = r.Color;
                c.a = (1f - k) * 0.8f;
                r.Sr.color = c;
            }
        }
    }
}
