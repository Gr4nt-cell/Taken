using UnityEngine;

namespace Taken
{
    public enum HazardKind { Acid, Steam, Electric, Fire }

    // A patch of floor that hurts. It shows a pulsing ring first (harmless), then turns solid and ticks damage for a while.
    // Hazard hits ignore block but never flinch or stagger, so a hazard cannot stun-lock; a dodge-roll's i-frames still avoid the tick.
    public class HazardZone : MonoBehaviour
    {
        float radius, warn, life, dps, t, tickAt;
        HazardKind kind;
        SpriteRenderer ring, fill;
        static readonly System.Collections.Generic.List<HazardZone> live = new();
        public static int Live { get { live.RemoveAll(z => z == null); return live.Count; } }

        public static void ClearAll()
        {
            for (int i = live.Count - 1; i >= 0; i--) if (live[i] != null) Destroy(live[i].gameObject);
            live.Clear();
        }

        public static Color ColorOf(HazardKind k) => k switch
        {
            HazardKind.Acid => new Color(0.5f, 1f, 0.2f),
            HazardKind.Steam => new Color(0.8f, 0.85f, 0.9f),
            HazardKind.Electric => new Color(0.4f, 0.8f, 1f),
            _ => new Color(1f, 0.5f, 0.1f)
        };

        public static HazardZone Spawn(Vector3 at, float radius, HazardKind kind, float warn, float life, float dps)
        {
            var go = new GameObject("Hazard_" + kind);
            go.transform.position = new Vector3(Mathf.Clamp(at.x, Arena.XMin, Arena.XMax), 0.04f, Mathf.Clamp(at.z, Arena.ZMin, Arena.ZMax));
            var z = go.AddComponent<HazardZone>();
            live.Add(z);
            z.radius = radius; z.warn = warn; z.life = life; z.dps = dps; z.kind = kind;
            var c = ColorOf(kind);
            z.ring = Art.Make("Ring", Art.Ring, new Color(c.r, c.g, c.b, 0.5f), 1f, 3, go.transform);
            z.ring.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            z.ring.transform.localScale = Vector3.one * radius * 2f;
            z.fill = Art.Make("Fill", Art.Circle, new Color(c.r, c.g, c.b, 0f), 1f, 2, go.transform);
            z.fill.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            z.fill.transform.localScale = Vector3.one * radius * 2f;
            return z;
        }

        public bool Active => t >= warn && t < warn + life;

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            t += dt;

            var c = ColorOf(kind);
            if (t < warn)
            {
                ring.color = new Color(c.r, c.g, c.b, 0.25f + 0.5f * Mathf.Abs(Mathf.Sin(t * 16f)));
                fill.color = new Color(c.r, c.g, c.b, 0f);
                return;
            }

            float left = warn + life - t;
            if (left <= 0f) { Destroy(gameObject); return; }
            float fade = Mathf.Clamp01(left / 0.8f);
            ring.color = new Color(c.r, c.g, c.b, 0.9f * fade);
            fill.color = new Color(c.r, c.g, c.b, (0.3f + 0.12f * Mathf.Sin(t * 9f)) * fade);

            if (Time.time >= tickAt)
            {
                tickAt = Time.time + 0.5f;
                for (int i = Fighter.All.Count - 1; i >= 0; i--)
                {
                    var f = Fighter.All[i];
                    if (f.Team != 0 || !f.Alive || f.Pos.y > 0.6f) continue;   // a jump clears it
                    float dx = f.Pos.x - transform.position.x, dz = (f.Pos.z - transform.position.z) * 1.6f;
                    if (dx * dx + dz * dz > radius * radius) continue;
                    var h = new HitInfo { Damage = dps * 0.5f, Chip = true, Stagger = Stagger.Flinch, Point = f.Pos + Vector3.up };
                    if (f.ReceiveHit(h) == HitResult.Hit) Fx.I.Burst(f.Pos + Vector3.up * 0.6f, c, 4, 2f, 0.08f);
                }
            }
        }
    }
}
