using System.Collections.Generic;
using UnityEngine;

namespace Taken
{
    public static class Arena
    {
        public static float XMin = -13.5f, XMax = 13.5f;
        public const float ZMin = -1.6f, ZMax = 1.6f;

        public static void Set(float xMin, float xMax) { XMin = xMin; XMax = xMax; }
    }

    // Hit queries and resolution, plus the cap on simultaneous enemy attackers.
    public static class Combat
    {
        public const float ParryWindow = 0.14f;

        // How many enemies may be mid-attack at once. Late levels raise this a little, never past the cap.
        public static int MaxAttackers = 2;
        const int HardCap = 4;

        static readonly List<Fighter> holders = new();

        public static void ResetTokens() { holders.Clear(); }

        // Enemies ask before they start a telegraph. Holders are dropped as soon as they stop attacking or die.
        public static bool TryToken(Fighter f)
        {
            for (int i = holders.Count - 1; i >= 0; i--)
            {
                var h = holders[i];
                if (h == null || !h.Alive || (h != f && !h.IsAttacking)) holders.RemoveAt(i);
            }
            if (holders.Contains(f)) return true;
            if (holders.Count >= Mathf.Min(MaxAttackers, HardCap)) return false;
            holders.Add(f);
            return true;
        }

        // Tests the attack's hit volume against every enemy-team fighter not already hit by this swing.
        public static int Strike(Fighter atk, AttackData a, HashSet<Fighter> already)
        {
            int hits = 0;
            float dir = atk.Dir;
            Vector3 p = atk.Pos;

            for (int i = Fighter.All.Count - 1; i >= 0; i--)
            {
                var f = Fighter.All[i];
                if (f == atk || f.Team == atk.Team || !f.Alive || already.Contains(f)) continue;

                Vector3 d = f.Pos - p;
                float forward = d.x * dir;
                if (forward < -0.15f || forward > a.Reach + f.Radius) continue;
                if (Mathf.Abs(d.z) > a.Depth) continue;
                if (p.y + a.Y1 < f.Pos.y || p.y + a.Y0 > f.Pos.y + f.Height) continue;

                already.Add(f);
                Apply(atk, f, a.BuildHit(atk, f));
                hits++;
            }
            return hits;
        }

        // Area hit around the attacker (charged special).
        public static int Burst(Fighter atk, float radius, HitInfo template)
        {
            int hits = 0;
            for (int i = Fighter.All.Count - 1; i >= 0; i--)
            {
                var f = Fighter.All[i];
                if (f == atk || f.Team == atk.Team || !f.Alive) continue;
                Vector3 d = f.Pos - atk.Pos;
                d.y = 0f;
                if (d.magnitude > radius + f.Radius) continue;

                var h = template;
                float side = d.x >= 0f ? 1f : -1f;
                h.Knock = new Vector3(side * Mathf.Abs(template.Knock.x), 0f, 0f);
                h.Point = new Vector3(f.Pos.x, f.Pos.y + 1.1f, -0.4f);
                Apply(atk, f, h);
                hits++;
            }
            return hits;
        }

        public static HitResult Apply(Fighter atk, Fighter tgt, HitInfo h)
        {
            var r = tgt.ReceiveHit(h);

            switch (r)
            {
                case HitResult.Hit:
                    TimeFx.Hitstop(h.Hitstop);
                    SideCamera.Shake(h.Shake);
                    if (h.Heavy) SideCamera.Punch(0.5f);
                    if (h.Finisher)
                    {
                        TimeFx.SlowMo(0.28f, 0.5f);
                        SideCamera.Punch(1f);
                    }
                    Fx.I.Burst(h.Point, h.Heavy ? Palette.Ember : Palette.Ash, h.Heavy ? 14 : 7, h.Heavy ? 6f : 4f);
                    Sfx.Hit(h.Heavy, h.Finisher);
                    break;

                case HitResult.Blocked:
                    TimeFx.Hitstop(0.04f);
                    SideCamera.Shake(0.12f);
                    Fx.I.Burst(h.Point, Palette.Gold, 6, 3f, 0.12f);
                    Sfx.Block();
                    break;

                case HitResult.Parried:
                    TimeFx.Hitstop(0.1f);
                    TimeFx.SlowMo(0.35f, 0.35f);
                    SideCamera.Punch(0.4f);
                    SideCamera.Shake(0.2f);
                    Fx.I.Burst(h.Point, Palette.Gold, 16, 5f, 0.18f);
                    Sfx.Parry();
                    break;
            }

            atk?.OnHitLanded(tgt, h, r);
            return r;
        }
    }
}
