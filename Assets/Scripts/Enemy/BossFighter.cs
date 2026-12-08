using System.Collections.Generic;
using UnityEngine;

namespace Taken
{
    // Data for a boss: a body (an EnemyDef with its attack list) plus the story dressing.
    // Milestone 4 turns this into the modular ScriptableObject boss system; the fields here are its first draft.
    public class BossDef
    {
        public string Name, Title, Intro;
        public EnemyDef Body;
        public EnemyDef Minion;
        public int MinionsPerSummon = 2;
        public float[] SummonAt = { 0.6f, 0.3f };   // health fractions that trigger a summon
        public float EnrageAt = 0.5f;               // health fraction that starts phase 2
    }

    public static class Bosses
    {
        public static readonly BossDef Doorman;

        static AttackData E(string name, float startup, float active, float recovery, float damage, Stagger kind,
            float reach, float lunge, float knock, Pose wind, Pose strike, bool heavy = false, bool unblockable = false)
        {
            return new AttackData
            {
                Name = name, Startup = startup, Active = active, Recovery = recovery, Damage = damage, Kind = kind,
                Reach = reach, Depth = 0.9f, Y0 = 0.5f, Y1 = 2.2f, Lunge = lunge, KnockX = knock,
                Hitstop = heavy ? 0.12f : 0.07f, Shake = heavy ? 0.3f : 0.14f, Heavy = heavy, Unblockable = unblockable,
                Wind = wind, Strike = strike
            };
        }

        static Bosses()
        {
            var backhand = Pose.Make(-6, 0, 20, 100, 150, 20, 12, -10, -20, -15, -0.06f, -0.05f);
            var swingEnd = Pose.Make(30, 0, 25, 100, 95, 10, 10, -12, -32, -10, 0.34f, -0.08f);
            var punch = Pose.Make(25, 0, 25, 100, 95, 15, 10, -12, -30, -10, 0.3f, -0.08f);
            var slamEnd = Pose.Make(35, 5, 70, 5, 70, 5, 10, -12, -35, -10, 0.38f, -0.2f);
            var charge = Pose.Make(30, 10, -35, 40, -45, 50, 40, -30, -30, -40, 0.2f, -0.2f);

            var finisher = new EnemyAttack
            {
                Data = E("Varga Finisher", 0.1f, 0.12f, 0.55f, 18, Stagger.Knockdown, 1.8f, 0.5f, 5f, Poses.BothUp, slamEnd, true),
                Telegraph = 0.32f, MaxRange = 2f
            };
            var second = new EnemyAttack
            {
                Data = E("Varga Cross", 0.06f, 0.1f, 0.3f, 11, Stagger.Stagger, 1.7f, 0.4f, 3f, backhand, punch),
                Telegraph = 0.25f, MaxRange = 2f, Chain = finisher, ChainChance = 0.8f
            };

            var body = new EnemyDef
            {
                Name = "Dutch Varga", Kind = EnemyKind.Bruiser, Hp = 520f, Speed = 1.9f, Size = 1.3f, Radius = 0.55f,
                Standoff = 1.6f, Gap = new Vector2(0.6f, 1.3f), Armor = 0.75f, Poise = 90f,
                Skin = new Color(0.58f, 0.43f, 0.35f), Cloth = new Color(0.45f, 0.08f, 0.1f), Pants = new Color(0.1f, 0.1f, 0.12f), Accent = new Color(0.75f, 0.58f, 0.2f)
            };
            body.Attacks.Add(new EnemyAttack
            {
                Data = E("Varga Hook", 0.1f, 0.12f, 0.3f, 11, Stagger.Stagger, 1.8f, 0.4f, 3f, backhand, swingEnd),
                Telegraph = 0.6f, MaxRange = 2f, Weight = 1.6f, Chain = second, ChainChance = 0.85f
            });
            body.Attacks.Add(new EnemyAttack
            {
                Data = E("Ground Slam", 0.15f, 0.1f, 0.8f, 20, Stagger.Knockdown, 0f, 0f, 5f, Poses.BothUp, slamEnd, true, true),
                Telegraph = 1.0f, MaxRange = 3.2f, Weight = 0.9f, Unblockable = true, Special = EnemySpecial.Slam, AoeRadius = 3.2f
            });
            body.Attacks.Add(new EnemyAttack
            {
                Data = E("Bull Rush", 0.1f, 0.9f, 0.7f, 18, Stagger.Knockdown, 1.3f, 0f, 6f, charge, charge, true, true),
                Telegraph = 0.85f, MinRange = 3.4f, MaxRange = 10f, Weight = 1.1f, Unblockable = true, Special = EnemySpecial.Charge
            });
            body.Attacks.Add(new EnemyAttack
            {
                Data = E("Call Backup", 0.1f, 0.1f, 0.4f, 0, Stagger.Flinch, 0f, 0f, 0f, Poses.BothUp, Poses.BothUp),
                Telegraph = 0.9f, MaxRange = 99f, Weight = 0f, Special = EnemySpecial.Summon, AnyLane = true
            });

            Doorman = new BossDef
            {
                Name = "DUTCH VARGA", Title = "THE DOORMAN",
                Intro = "Nobody gets up the stairs without paying the toll.",
                Body = body, Minion = Enemies.Thug, MinionsPerSummon = 2
            };
        }
    }

    // A tier boss: heavy poise, a charge that crashes into walls, a ground slam, and calls for backup at health thresholds.
    public class BossFighter : EnemyFighter
    {
        public BossDef BossDef;
        public bool Enraged { get; private set; }

        int summonsDone;
        bool summonDue;
        EnemyAttack lastPlan;

        public bool Stunned => Sm.Current is StunState;
        public override bool IsAttacking => base.IsAttacking || Sm.Current is SlamState || Sm.Current is ChargeState || Sm.Current is SummonState;
        protected override float TelegraphScale => Enraged ? 0.75f : 1f;
        protected override float MoveSpeed => Def.Speed * (Enraged ? 1.25f : 1f);

        public static BossFighter Create(BossDef def, Vector3 at, float hpScale = 1f, float damageScale = 1f)
        {
            var b = Create<BossFighter>(def.Body, at, hpScale, damageScale);
            b.BossDef = def;
            return b;
        }

        protected override void OnTick(float dt)
        {
            base.OnTick(dt);
            if (!Alive || BossDef == null) return;

            float frac = Hp / MaxHp;
            if (!Enraged && frac <= BossDef.EnrageAt)
            {
                Enraged = true;
                Puppet.Flash(Palette.Blood, 0.6f);
                Sfx.Boom();
                SideCamera.Shake(0.5f);
                BrawlerHud.I?.Status("ENRAGED", Palette.Blood);
            }
            if (summonsDone < BossDef.SummonAt.Length && frac <= BossDef.SummonAt[summonsDone])
            {
                summonsDone++;
                summonDue = true;
            }
            if (Enraged) Puppet.Hold(Palette.Blood, 0.12f);
        }

        // Never the same move twice in a row, and calls backup the moment it is due.
        protected override void PickPlan()
        {
            if (summonDue && BossDef != null)
            {
                foreach (var a in Def.Attacks) if (a.Special == EnemySpecial.Summon) { plan = a; return; }
            }
            base.PickPlan();
            for (int i = 0; i < 4 && plan == lastPlan && Def.Attacks.Count > 2; i++) base.PickPlan();
            lastPlan = plan;
        }

        // While stunned from a wall crash it takes extra damage and cannot be interrupted.
        public override bool ModifyIncoming(ref HitInfo h)
        {
            if (Stunned)
            {
                h.Damage *= 1.5f;
                return true;
            }
            if (Sm.Current is SummonState || Sm.Current is SlamState) return true; // busy casting: no flinch
            return base.ModifyIncoming(ref h);
        }

        public override void OnDied()
        {
            base.OnDied();
            TimeFx.SlowMo(0.2f, 1.5f);
            SideCamera.Punch(1f);
            Fx.I.Burst(Pos + new Vector3(0f, 1.2f, 0f), Palette.Gold, 30, 8f, 0.2f);
            GameDirector.I?.OnBossDied(this);
        }

        protected override FState BeginAttack(EnemyAttack a)
        {
            switch (a.Special)
            {
                case EnemySpecial.Slam: return new SlamState(a);
                case EnemySpecial.Charge: return new ChargeState(a);
                case EnemySpecial.Summon: return new SummonState(a);
                default: return base.BeginAttack(a);
            }
        }

        // ---- special states ----

        class SlamState : FState
        {
            readonly EnemyAttack a;
            bool fired;
            BossFighter B => (BossFighter)F;

            public SlamState(EnemyAttack a) { this.a = a; }

            public override void Tick(float dt)
            {
                var d = a.Data;
                if (!fired && T >= d.Startup)
                {
                    fired = true;
                    Fx.I.Shockwave(F.Pos, Palette.Ember, a.AoeRadius);
                    Fx.I.Burst(F.Pos + new Vector3(0f, 0.2f, 0f), Palette.Dust, 20, 7f, 0.25f);
                    Sfx.Boom();
                    SideCamera.Shake(0.6f);
                    SideCamera.Punch(0.6f);
                    GameInput.Rumble(0.6f, 0.9f, 0.25f);
                    Combat.Burst(F, a.AoeRadius, new HitInfo
                    {
                        Attacker = F, Damage = d.Damage * F.DamageScale, Stagger = Stagger.Knockdown,
                        Knock = new Vector3(5f, 0f, 0f), Hitstop = 0.12f, Shake = 0.4f, Heavy = true, Unblockable = true
                    });
                }
                if (T < d.Startup) Pose.Lerp(Poses.BothUp, d.Strike, Poses.EaseOut(T / d.Startup), F.Cur);
                else Pose.Lerp(d.Strike, Poses.Stance, Poses.Smooth((T - d.Startup) / (d.Active + d.Recovery)), F.Cur);

                if (T >= d.Total) B.EndAttack();
            }
        }

        // A straight-line rush. Hits hard, then crashes into the wall and is stunned if it misses: bait it.
        class ChargeState : FState
        {
            readonly EnemyAttack a;
            readonly HashSet<Fighter> hit = new();
            float dir;
            BossFighter B => (BossFighter)F;

            public ChargeState(EnemyAttack a) { this.a = a; }

            public override void Enter()
            {
                dir = F.Dir;
                Sfx.Roll();
            }

            public override void Tick(float dt)
            {
                var d = a.Data;
                float speed = B.Enraged ? 13f : 11f;
                F.transform.position = ClampToArena(F.transform.position + new Vector3(dir * speed * dt, 0f, 0f));
                Pose.Lerp(Poses.Stance, d.Wind, 1f, F.Cur);
                if (Random.value < 0.5f) Fx.I.Burst(new Vector3(F.Pos.x - dir * 0.4f, 0.1f, F.Pos.z), Palette.Dust, 1, 2f, 0.2f, false);

                if (Combat.Strike(F, d, hit) > 0)
                {
                    F.Sm.Change(new ChargeEnd(a, false));
                    return;
                }

                bool atWall = (dir > 0f && F.Pos.x >= Arena.XMax - 0.05f) || (dir < 0f && F.Pos.x <= Arena.XMin + 0.05f);
                if (atWall)
                {
                    F.Sm.Change(new StunState());
                    return;
                }
                if (T >= 1.1f) F.Sm.Change(new ChargeEnd(a, false));
            }
        }

        // Short recovery after a rush that connected or ran out of room.
        class ChargeEnd : FState
        {
            readonly EnemyAttack a;
            public ChargeEnd(EnemyAttack a, bool _) { this.a = a; }

            public override void Tick(float dt)
            {
                Pose.Lerp(a.Data.Wind, Poses.Stance, Poses.Smooth(T / 0.7f), F.Cur);
                if (T >= 0.7f) ((BossFighter)F).EndAttack();
            }
        }

        // Dazed against the wall: a long window for free, bonus-damage hits.
        class StunState : FState
        {
            public override void Enter()
            {
                Sfx.Boom();
                SideCamera.Shake(0.5f);
                TimeFx.Hitstop(0.1f);
                Fx.I.Shockwave(F.Pos, Palette.Ash, 2f);
                Fx.I.Burst(F.Pos + new Vector3(F.Dir * 0.6f, 1.2f, 0f), Palette.Dust, 18, 5f, 0.2f);
                BrawlerHud.I?.Status("STUNNED: ATTACK!", Palette.Gold);
            }

            public override void Tick(float dt)
            {
                Pose.Lerp(Poses.Stance, Poses.StaggerP, Poses.EaseOut(T / 0.15f), F.Cur);
                F.Puppet.Hold(Palette.Gold, 0.25f);
                float stun = ((BossFighter)F).Enraged ? 1.5f : 2f;
                if (T >= stun) ((BossFighter)F).EndAttack();
            }
        }

        class SummonState : FState
        {
            readonly EnemyAttack a;
            bool called;
            public SummonState(EnemyAttack a) { this.a = a; }

            public override void Tick(float dt)
            {
                var b = (BossFighter)F;
                Pose.Lerp(Poses.Stance, Poses.BothUp, Poses.EaseOut(T / 0.4f), F.Cur);
                F.Puppet.Hold(Palette.Wraith, 0.3f);

                if (!called && T >= 0.6f)
                {
                    called = true;
                    b.summonDue = false;
                    Sfx.Boom();
                    SideCamera.Shake(0.3f);
                    BrawlerHud.I?.Status("BACKUP!", Palette.Wraith);
                    for (int i = 0; i < b.BossDef.MinionsPerSummon; i++)
                    {
                        float x = (i % 2 == 0) ? Arena.XMin + 0.4f : Arena.XMax - 0.4f;
                        GameDirector.I?.SpawnEnemy(b.BossDef.Minion, x, Random.Range(-1.2f, 1.2f));
                    }
                }
                if (T >= a.Data.Startup + 1.2f) b.EndAttack();
            }
        }
    }
}
