using UnityEngine;

namespace Taken
{
    // A bullet: flies along X in one depth lane and hits the first living opponent it overlaps.
    // Dodge-rolling through it (i-frames) or sidestepping to another lane avoids it; blocking works like a melee hit.
    public class Projectile : MonoBehaviour
    {
        Fighter owner;
        int team;
        float dir, speed, damage, life = 1.4f, lane, height;
        Stagger stagger;
        Color tint;

        public static void Fire(Fighter owner, float x, float lane, float height, float dir, float damage, float speed,
            Stagger stagger, Color tint)
        {
            var sr = Art.Make("Bullet", Art.Square, tint, 1f, 8, null);
            sr.transform.position = new Vector3(x, height, -0.6f);
            sr.transform.localScale = new Vector3(0.45f, 0.05f, 1f);
            var p = sr.gameObject.AddComponent<Projectile>();
            p.owner = owner;
            p.team = owner.Team;
            p.dir = dir;
            p.speed = speed;
            p.damage = damage;
            p.lane = lane;
            p.height = height;
            p.stagger = stagger;
            p.tint = tint;

            Fx.I.Burst(new Vector3(x + dir * 0.3f, height, -0.6f), Palette.Gold, 5, 3f, 0.1f, false);
            Fx.I.Burst(new Vector3(x - dir * 0.1f, height - 0.1f, -0.6f), Palette.Ash, 2, 1f, 0.08f, true); // shell casing
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            float step = speed * dt;
            Vector3 pos = transform.position;
            float nx = pos.x + dir * step;
            transform.position = new Vector3(nx, pos.y, pos.z);

            life -= dt;
            if (life <= 0f || nx < Arena.XMin - 3f || nx > Arena.XMax + 3f)
            {
                Destroy(gameObject);
                return;
            }

            for (int i = Fighter.All.Count - 1; i >= 0; i--)
            {
                var f = Fighter.All[i];
                if (f.Team == team || !f.Alive || f.Downed) continue;
                if (Mathf.Abs(f.Pos.z - lane) > 0.5f) continue;
                // Test the whole segment travelled this frame so fast bullets cannot tunnel through.
                float lo = Mathf.Min(pos.x, nx) - f.Radius, hi = Mathf.Max(pos.x, nx) + f.Radius;
                if (f.Pos.x < lo || f.Pos.x > hi) continue;
                if (height < f.Pos.y + 0.1f || height > f.Pos.y + f.Height) continue;

                var h = new HitInfo
                {
                    Attacker = owner != null ? owner : null,
                    Damage = damage * (owner != null ? owner.DamageScale : 1f),
                    Stagger = stagger,
                    Knock = new Vector3(dir * 2.5f, 0f, 0f),
                    Hitstop = 0.05f,
                    Shake = 0.1f,
                    Point = new Vector3(f.Pos.x - dir * 0.15f, height, -0.4f)
                };
                var r = Combat.Apply(owner != null ? owner : null, f, h);
                if (r == HitResult.Dodged || r == HitResult.Ignored) continue; // sails on through a roll
                Fx.I.Burst(h.Point, tint, 4, 3f, 0.1f);
                Destroy(gameObject);
                return;
            }
        }
    }
}
