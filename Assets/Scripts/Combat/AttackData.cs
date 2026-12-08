using UnityEngine;

namespace Taken
{
    public enum Act { None, Light, Heavy, Kick, Dodge, Grab, Special }
    public enum Stagger { Flinch, Stagger, Launch, Knockdown }
    public enum HitResult { Ignored, Hit, Blocked, Parried, Dodged }

    public struct HitInfo
    {
        public Fighter Attacker;
        public float Damage;
        public Stagger Stagger;
        public Vector3 Knock;      // world-space push direction/strength
        public float Hitstop;      // seconds the world freezes on impact
        public float Shake;        // camera shake strength
        public bool Heavy, Finisher, Unblockable;
        public bool Chip;          // hazard damage: ignores block, causes no flinch
        public Vector3 Point;      // where to spawn impact effects
    }

    // One move: timing, damage, reach and the three poses that make it look right.
    public class AttackData
    {
        public string Name;
        public float Startup, Active, Recovery;
        public float Damage;
        public Stagger Kind = Stagger.Flinch;
        public float Reach = 1.1f, Depth = 0.75f, Y0 = 0.8f, Y1 = 1.7f;
        public float Lunge;
        public float KnockX = 2f;
        public float Hitstop = 0.05f, Shake = 0.1f;
        public bool Heavy, Finisher, Unblockable;
        public bool Weapon;      // uses up the held weapon's durability when it connects
        public Pose Wind, Strike, Rec = Poses.Stance;
        public AttackData NextLight, NextHeavy, NextKick;

        public float Total => Startup + Active + Recovery;

        public void Evaluate(float t, Pose into)
        {
            float end = Startup + Active;
            if (t < Startup)
            {
                Pose.Lerp(Poses.Stance, Wind, Poses.Smooth(Startup > 0f ? t / Startup : 1f), into);
            }
            else if (t < end)
            {
                float k = Active > 0f ? (t - Startup) / (Active * 0.6f) : 1f;
                Pose.Lerp(Wind, Strike, Poses.EaseOut(k), into);
            }
            else
            {
                float k = Recovery > 0f ? (t - end) / Recovery : 1f;
                Pose.Lerp(Strike, Rec, Poses.Smooth(k), into);
            }
        }

        public HitInfo BuildHit(Fighter atk, Fighter tgt)
        {
            float dir = atk.Dir;
            return new HitInfo
            {
                Attacker = atk,
                Damage = Damage * atk.DamageScale * atk.AttackMul(this),
                Stagger = Kind,
                Knock = new Vector3(dir * KnockX, 0f, 0f),
                Hitstop = Hitstop,
                Shake = Shake,
                Heavy = Heavy,
                Finisher = Finisher,
                Unblockable = Unblockable,
                Point = new Vector3(tgt.Pos.x - dir * 0.1f, atk.Pos.y + Mathf.Lerp(Y0, Y1, 0.5f), -0.4f)
            };
        }
    }

    // The player's move set and combo tree. Chains of up to six hits:
    //   Light x5 (Jab, Cross, Hook, Elbow, Knee) then Heavy finisher (Sledge)
    //   Heavy and Kick can branch off most links to finish early.
    public static class Attacks
    {
        public static readonly AttackData Root = new() { Name = "Root" };
        public static readonly AttackData Jab, Cross, Hook, Elbow, Knee;
        public static readonly AttackData Overhand, Uppercut, Haymaker, Sledge;
        public static readonly AttackData FrontKick, Roundhouse, SpinKick;
        public static readonly AttackData EnemySwing, EnemySmash;

        static Attacks()
        {
            // ---- lights ----
            Jab = new AttackData
            {
                Name = "Jab", Startup = 0.07f, Active = 0.08f, Recovery = 0.16f, Damage = 6, Kind = Stagger.Flinch,
                Reach = 1.15f, Y0 = 0.9f, Y1 = 1.7f, Lunge = 0.25f, KnockX = 1.5f, Hitstop = 0.05f, Shake = 0.08f,
                Wind = Pose.Make(10, 0, 45, 125, 65, 105, 15, -10, -20, -15, -0.05f, -0.04f),
                Strike = Pose.Make(16, 2, 92, 5, 65, 105, 20, -8, -25, -12, 0.18f, -0.04f)
            };
            Cross = new AttackData
            {
                Name = "Cross", Startup = 0.09f, Active = 0.08f, Recovery = 0.2f, Damage = 8, Kind = Stagger.Flinch,
                Reach = 1.25f, Y0 = 0.9f, Y1 = 1.7f, Lunge = 0.35f, KnockX = 2f, Hitstop = 0.06f, Shake = 0.1f,
                Wind = Pose.Make(6, 0, 75, 95, 25, 135, 15, -10, -20, -15, -0.05f, -0.05f),
                Strike = Pose.Make(22, 3, 75, 95, 92, 3, 10, -12, -35, -10, 0.28f, -0.06f)
            };
            Hook = new AttackData
            {
                Name = "Hook", Startup = 0.11f, Active = 0.09f, Recovery = 0.22f, Damage = 10, Kind = Stagger.Stagger,
                Reach = 1.2f, Depth = 0.85f, Y0 = 0.9f, Y1 = 1.8f, Lunge = 0.3f, KnockX = 2.5f, Hitstop = 0.07f, Shake = 0.13f,
                Wind = Pose.Make(0, 0, 75, 95, -20, 80, 15, -10, -20, -15, -0.06f, -0.06f),
                Strike = Pose.Make(24, 0, 75, 95, 100, 75, 10, -10, -30, -12, 0.22f, -0.06f)
            };
            Elbow = new AttackData
            {
                Name = "Elbow", Startup = 0.1f, Active = 0.08f, Recovery = 0.2f, Damage = 10, Kind = Stagger.Stagger,
                Reach = 1.0f, Y0 = 0.9f, Y1 = 1.7f, Lunge = 0.35f, KnockX = 2.5f, Hitstop = 0.07f, Shake = 0.14f,
                Wind = Pose.Make(5, 0, 30, 150, 65, 105, 15, -10, -20, -15, -0.08f, -0.06f),
                Strike = Pose.Make(20, 0, 85, 150, 65, 105, 15, -10, -28, -12, 0.3f, -0.06f)
            };
            Knee = new AttackData
            {
                Name = "Rising Knee", Startup = 0.12f, Active = 0.1f, Recovery = 0.26f, Damage = 12, Kind = Stagger.Stagger,
                Reach = 1.0f, Y0 = 0.4f, Y1 = 1.4f, Lunge = 0.3f, KnockX = 3f, Hitstop = 0.08f, Shake = 0.16f,
                Wind = Pose.Make(5, 0, 110, 100, 105, 100, 15, -10, -10, -15, -0.04f, -0.06f),
                Strike = Pose.Make(-8, 0, 120, 100, 115, 100, 10, -5, 95, -30, 0.2f, 0.02f)
            };

            // ---- heavies ----
            Overhand = new AttackData
            {
                Name = "Overhand", Startup = 0.22f, Active = 0.1f, Recovery = 0.35f, Damage = 18, Kind = Stagger.Stagger,
                Reach = 1.3f, Y0 = 0.8f, Y1 = 1.9f, Lunge = 0.5f, KnockX = 4f, Hitstop = 0.1f, Shake = 0.25f, Heavy = true,
                Wind = Pose.Make(-8, 0, 75, 95, 175, 50, 15, -10, -20, -15, -0.05f, -0.08f),
                Strike = Pose.Make(28, 5, 75, 95, 60, 5, 10, -12, -35, -10, 0.32f, -0.12f)
            };
            Uppercut = new AttackData
            {
                Name = "Uppercut", Startup = 0.16f, Active = 0.1f, Recovery = 0.34f, Damage = 20, Kind = Stagger.Launch,
                Reach = 1.15f, Depth = 0.8f, Y0 = 0.6f, Y1 = 2.0f, Lunge = 0.3f, KnockX = 3f, Hitstop = 0.11f, Shake = 0.28f, Heavy = true,
                Wind = Pose.Make(15, 0, 75, 95, -15, 100, 25, -30, -30, -25, -0.05f, -0.22f),
                Strike = Pose.Make(-10, 0, 75, 95, 165, 20, 5, -5, -10, -5, 0.18f, 0.06f)
            };
            Haymaker = new AttackData
            {
                Name = "Haymaker", Startup = 0.2f, Active = 0.12f, Recovery = 0.38f, Damage = 24, Kind = Stagger.Knockdown,
                Reach = 1.35f, Depth = 0.9f, Y0 = 0.8f, Y1 = 1.9f, Lunge = 0.45f, KnockX = 5f, Hitstop = 0.14f, Shake = 0.32f, Heavy = true, Finisher = true,
                Wind = Pose.Make(-10, 0, 75, 95, -70, 15, 15, -10, -20, -15, -0.1f, -0.08f),
                Strike = Pose.Make(30, 0, 75, 95, 105, 15, 10, -12, -35, -10, 0.35f, -0.1f)
            };
            Sledge = new AttackData
            {
                Name = "Sledge", Startup = 0.2f, Active = 0.1f, Recovery = 0.4f, Damage = 26, Kind = Stagger.Knockdown,
                Reach = 1.3f, Depth = 0.9f, Y0 = 0.6f, Y1 = 2.0f, Lunge = 0.4f, KnockX = 5.5f, Hitstop = 0.15f, Shake = 0.36f, Heavy = true, Finisher = true,
                Wind = Pose.Make(-15, 0, 170, 40, 170, 40, 15, -10, -20, -15, -0.05f, -0.05f),
                Strike = Pose.Make(35, 5, 70, 5, 70, 5, 10, -12, -35, -10, 0.35f, -0.18f)
            };

            // ---- kicks ----
            FrontKick = new AttackData
            {
                Name = "Front Kick", Startup = 0.12f, Active = 0.08f, Recovery = 0.26f, Damage = 11, Kind = Stagger.Stagger,
                Reach = 1.55f, Y0 = 0.4f, Y1 = 1.5f, Lunge = 0.2f, KnockX = 3.5f, Hitstop = 0.07f, Shake = 0.14f,
                Wind = Pose.Make(-4, 0, 75, 95, 65, 105, 15, -10, 70, -110, 0, -0.04f),
                Strike = Pose.Make(-14, 0, 75, 95, 65, 105, 15, -10, 95, -2, 0.1f, -0.02f)
            };
            Roundhouse = new AttackData
            {
                Name = "Roundhouse", Startup = 0.15f, Active = 0.1f, Recovery = 0.3f, Damage = 14, Kind = Stagger.Stagger,
                Reach = 1.6f, Depth = 0.9f, Y0 = 0.7f, Y1 = 1.8f, Lunge = 0.25f, KnockX = 4f, Hitstop = 0.09f, Shake = 0.2f, Heavy = true,
                Wind = Pose.Make(0, 0, 75, 95, 65, 105, 15, -10, 40, -90, -0.05f, -0.05f),
                Strike = Pose.Make(-28, 0, 75, 95, 65, 105, 15, -10, 105, -10, 0.15f, -0.02f)
            };
            SpinKick = new AttackData
            {
                Name = "Spin Kick", Startup = 0.2f, Active = 0.12f, Recovery = 0.38f, Damage = 20, Kind = Stagger.Knockdown,
                Reach = 1.7f, Depth = 0.95f, Y0 = 0.6f, Y1 = 1.9f, Lunge = 0.4f, KnockX = 5f, Hitstop = 0.13f, Shake = 0.3f, Heavy = true, Finisher = true,
                Wind = Pose.Make(10, 0, 75, 95, 65, 105, 15, -10, 20, -60, -0.05f, -0.1f),
                Strike = Pose.Make(-20, 0, 75, 95, 65, 105, 15, -10, 100, -5, 0.15f, -0.04f, 0, 200),
                Rec = Pose.Make(8, 0, 75, 95, 65, 105, 15, -10, -20, -15, 0, -0.04f, 0, 360)
            };

            // ---- training enemy moves (telegraphed; the dummy waits before using them) ----
            EnemySwing = new AttackData
            {
                Name = "Swing", Startup = 0.08f, Active = 0.12f, Recovery = 0.4f, Damage = 8, Kind = Stagger.Flinch,
                Reach = 1.3f, Y0 = 0.8f, Y1 = 1.8f, Lunge = 0.3f, KnockX = 2f, Hitstop = 0.06f, Shake = 0.12f,
                Wind = Poses.Telegraph,
                Strike = Pose.Make(25, 0, 25, 100, 95, 15, 10, -12, -30, -10, 0.3f, -0.08f)
            };
            EnemySmash = new AttackData
            {
                Name = "Smash", Startup = 0.1f, Active = 0.14f, Recovery = 0.55f, Damage = 16, Kind = Stagger.Knockdown,
                Reach = 1.45f, Depth = 0.85f, Y0 = 0.6f, Y1 = 2.0f, Lunge = 0.4f, KnockX = 4f, Hitstop = 0.1f, Shake = 0.25f, Heavy = true, Unblockable = true,
                Wind = Pose.Make(-15, 0, 170, 40, 170, 40, 15, -10, -20, -15, -0.08f, -0.05f),
                Strike = Pose.Make(35, 5, 70, 5, 70, 5, 10, -12, -35, -10, 0.38f, -0.18f)
            };

            // ---- combo tree (Root = first press) ----
            Root.NextLight = Jab; Root.NextHeavy = Overhand; Root.NextKick = FrontKick;

            Jab.NextLight = Cross; Jab.NextHeavy = Haymaker; Jab.NextKick = Roundhouse;
            Cross.NextLight = Hook; Cross.NextHeavy = Uppercut; Cross.NextKick = Roundhouse;
            Hook.NextLight = Elbow; Hook.NextHeavy = Haymaker; Hook.NextKick = SpinKick;
            Elbow.NextLight = Knee; Elbow.NextHeavy = Sledge; Elbow.NextKick = SpinKick;
            Knee.NextHeavy = Sledge; Knee.NextKick = SpinKick;

            FrontKick.NextLight = Cross; FrontKick.NextHeavy = Overhand; FrontKick.NextKick = Roundhouse;
            Roundhouse.NextLight = Hook; Roundhouse.NextHeavy = Haymaker; Roundhouse.NextKick = SpinKick;
        }

        public static AttackData Next(AttackData from, Act act)
        {
            switch (act)
            {
                case Act.Light: return from.NextLight;
                case Act.Heavy: return from.NextHeavy;
                case Act.Kick: return from.NextKick;
                default: return null;
            }
        }
    }
}
