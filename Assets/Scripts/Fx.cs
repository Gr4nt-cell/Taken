using System.Collections.Generic;
using UnityEngine;

namespace Taken
{
    // Pooled ember/spark particles drawn as tiny sprites.
    public class Fx : MonoBehaviour
    {
        class Particle
        {
            public Transform T;
            public SpriteRenderer Sr;
            public Vector2 Vel;
            public float Life, Max, Size;
            public Color Color;
        }

        readonly List<Particle> live = new();
        readonly Stack<Particle> pool = new();

        public void Burst(Vector2 pos, Color color, int count, float speed, float size = 0.2f)
        {
            for (int i = 0; i < count; i++)
            {
                var p = pool.Count > 0 ? pool.Pop() : Create();
                float ang = Random.value * Mathf.PI * 2f;
                float spd = speed * Random.Range(0.35f, 1f);
                p.Vel = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * spd;
                p.Max = p.Life = Random.Range(0.25f, 0.6f);
                p.Size = size * Random.Range(0.6f, 1.2f);
                p.Color = color;
                p.T.position = pos;
                p.Sr.enabled = true;
                live.Add(p);
            }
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
        }

        public void Tick(float dt)
        {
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
                p.Vel *= Mathf.Exp(-4f * dt);
                p.T.position += (Vector3)(p.Vel * dt);
                p.T.localScale = Vector3.one * p.Size * k;
                var c = p.Color;
                c.a = k;
                p.Sr.color = c;
            }
        }
    }
}
