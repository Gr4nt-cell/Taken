using System.Collections.Generic;
using UnityEngine;

namespace Taken
{
    // Runs a BossDef recipe. The recipe says which mechanics a boss has; this class supplies the behaviour for each:
    //   Slam, Charge, Summon, Barrage, Cloak are attacks (states below). Shield and Enrage are passive. Majors add
    //   three phases and one unique mechanic (bodyguards, crossfire lanes, overclock).
    public class BossFighter : EnemyFighter
    {
        public BossDef BossDef;
        public int Phase { get; private set; }
        public int PhaseCount => BossDef != null ? BossDef.Phases : 1;
        public bool Enraged => BossDef != null && (BossDef.Major ? Phase >= BossDef.Phases - 1 : enrageFlag);
        public bool ShieldUp { get; private set; }
        public float ShieldFrac => ShieldUp && BossDef != null ? Mathf.Clamp01(shield / BossDef.ShieldHp) : -1f;
        public bool Protected => BossDef != null && BossDef.HasU(BossUnique.Bodyguards) && guardsAlive > 0;
        public bool Overclocked { get; private set; }

        bool enrageFlag, summonDue, hidden, ventPending;
        int summonsDone, shieldIdx, guardsAlive;
        float shield, guardCheck, overT, protectMsgAt;
        EnemyAttack lastPlan;
        SpriteRenderer shieldRing;

        public bool Stunned => Sm.Current is StunState;
        public override bool Invulnerable => hidden || Sm.Current is PhaseShiftState;
        public override bool IsAttacking => base.IsAttacking || Sm.Current is SlamState || Sm.Current is ChargeState
            || Sm.Current is SummonState || Sm.Current is BarrageState || Sm.Current is CrossfireState || Sm.Current is CloakState;
        protected override float TelegraphScale => (Enraged ? 0.75f : 1f) * (Overclocked ? 0.7f : 1f);
        protected override float MoveSpeed => Def.Speed * (Enraged ? 1.25f : 1f) * (Overclocked ? 1.45f : 1f);

        public static BossFighter Create(BossDef def, Vector3 at, float hpScale = 1f, float damageScale = 1f)
        {
            var b = Create<BossFighter>(def.Body, at, hpScale, damageScale);
            b.BossDef = def;
            b.Begin();
            return b;
        }

        void Begin()
        {
            Looks.Decorate(this, BossDef);
            if (BossDef.HasU(BossUnique.Bodyguards)) SpawnGuards(0);
        }

        // ---- per-frame rules: phases, passives, unique mechanics ----

        protected override void OnTick(float dt)
        {
            base.OnTick(dt);
            if (!Alive || BossDef == null) return;

            float frac = Hp / MaxHp;

            // Majors change phase at health thresholds, but never in the middle of being launched or knocked down.
            if (BossDef.Major && Phase < BossDef.Phases - 1 && frac <= BossDef.PhaseAt[Phase]
                && !Downed && !(Sm.Current is AirState) && !(Sm.Current is HurtState) && !(Sm.Current is PhaseShiftState))
            {
                Phase++;
                Sm.Change(new PhaseShiftState());
            }

            if (!BossDef.Major && BossDef.Has(BossMech.Enrage) && !enrageFlag && frac <= BossDef.EnrageAt)
            {
                enrageFlag = true;
                Puppet.Flash(Palette.Blood, 0.6f);
                Sfx.Boom();
                SideCamera.Shake(0.5f);
                BrawlerHud.I?.Status("ENRAGED", Palette.Blood);
            }

            if (BossDef.Has(BossMech.Summon) && summonsDone < BossDef.SummonAt.Length && frac <= BossDef.SummonAt[summonsDone])
            {
                summonsDone++;
                summonDue = true;
            }

            if (BossDef.Has(BossMech.Shield) && shieldIdx < BossDef.ShieldAt.Length && frac <= BossDef.ShieldAt[shieldIdx])
            {
                shieldIdx++;
                RaiseShield();
            }

            if (BossDef.HasU(BossUnique.Bodyguards) || BossDef.HasU(BossUnique.Decoys))
            {
                guardCheck -= dt;
                if (guardCheck <= 0f) { guardCheck = 0.3f; CountGuards(); }
            }
            if (BossDef.HasU(BossUnique.Overclock) && Phase >= 1) TickOverclock(dt);
            if (BossDef.HasU(BossUnique.Stormfront) && Phase >= 1) TickStorm(dt);

            if (Enraged) Puppet.Hold(Palette.Blood, 0.12f);
            if (Protected) Puppet.Hold(Palette.Wraith, 0.18f);
            if (shieldRing != null)
            {
                shieldRing.enabled = ShieldUp && !hidden;
                if (ShieldUp)
                {
                    var c = shieldRing.color;
                    c.a = 0.25f + 0.35f * ShieldFrac + 0.1f * Mathf.Sin(Time.time * 7f);
                    shieldRing.color = c;
                }
            }
        }

        // ---- stormfront: the floor itself attacks. Zones are marked first, then burn. ----

        float stormAt;

        void TickStorm(float dt)
        {
            if (Time.time < stormAt || Sm.Current is PhaseShiftState) return;
            stormAt = Time.time + (Phase >= 2 ? 3.2f : 5f);
            var t = Target;
            if (t == null) return;
            var kind = Tiers.For(BossDef.Level).Hazard;
            int n = Phase >= 2 ? 2 : 1;
            for (int i = 0; i < n; i++)
                HazardZone.Spawn(new Vector3(t.Pos.x + Random.Range(-2.2f, 2.2f) * i, 0f, Mathf.Clamp(t.Pos.z + Random.Range(-0.8f, 0.8f) * i, Arena.ZMin, Arena.ZMax)),
                    1.4f, kind, 1.0f, 4.5f, 7f * DamageScale);
        }

        // ---- siphon: landed hits heal the boss. Blocked and parried hits do not. ----

        bool siphonTold;

        public override void OnHitLanded(Fighter target, HitInfo h, HitResult r)
        {
            base.OnHitLanded(target, h, r);
            if (BossDef == null || !BossDef.HasU(BossUnique.Siphon) || r != HitResult.Hit || h.Damage <= 0f) return;
            Hp = Mathf.Min(MaxHp, Hp + h.Damage * 1.2f);
            Puppet.Flash(new Color(0.3f, 1f, 0.5f), 0.2f);
            if (!siphonTold) { siphonTold = true; BrawlerHud.I?.Status("IT HEALS WHEN IT HITS: BLOCK", new Color(0.3f, 1f, 0.5f)); }
        }

        // ---- shield ----

        void RaiseShield()
        {
            shield = BossDef.ShieldHp;
            ShieldUp = true;
            if (shieldRing == null)
            {
                shieldRing = Art.Make("Shield", Art.Ring, new Color(Palette.Wraith.r, Palette.Wraith.g, Palette.Wraith.b, 0.5f), 1f, 12, transform);
                shieldRing.transform.localPosition = new Vector3(0f, 1.15f * Def.Size, -0.3f);
                shieldRing.transform.localScale = Vector3.one * 2.5f * Def.Size;
            }
            Sfx.Ping();
            Puppet.Flash(Palette.Wraith, 0.3f);
            BrawlerHud.I?.Status("SHIELD UP: BREAK IT", Palette.Wraith);
        }

        void BreakShield()
        {
            ShieldUp = false;
            Sfx.Boom();
            SideCamera.Shake(0.4f);
            TimeFx.Hitstop(0.08f);
            Fx.I.Burst(Pos + new Vector3(0f, 1.2f * Def.Size, 0f), Palette.Wraith, 22, 6f, 0.2f);
            Sm.Change(new StunState("SHIELD BROKEN: ATTACK!", 2.2f));
        }

        // ---- bodyguards ----

        void SpawnGuards(int phase)
        {
            if (BossDef.Guards == null || BossDef.Guards.Length == 0) return;
            var g = BossDef.Guards[Mathf.Min(phase, BossDef.Guards.Length - 1)];
            if (g.Length == 0) return;
            for (int i = 0; i < g.Length; i++)
            {
                float x = (i % 2 == 0) ? Arena.XMin + 0.5f : Arena.XMax - 0.5f;
                GameDirector.I?.SpawnEnemy(g[i], x, Random.Range(-1.2f, 1.2f));
            }
            guardsAlive = g.Length;
            guardCheck = 0.4f;
            if (BossDef.HasU(BossUnique.Bodyguards)) BrawlerHud.I?.Status("PROTECTED: DEFEAT THE GUARDS", Palette.Wraith);
            else BrawlerHud.I?.Status("ECHOES: THE REAL ONE IS THE BIG ONE", Palette.Wraith);
        }

        void CountGuards()
        {
            int n = 0;
            for (int i = 0; i < All.Count; i++)
            {
                var f = All[i];
                if (f != this && f.Team == 1 && f.Alive) n++;
            }
            if (guardsAlive > 0 && n == 0)
            {
                Sfx.Ping();
                BrawlerHud.I?.Status("EXPOSED", Palette.Gold);
            }
            guardsAlive = n;
        }

        // ---- overclock (major 30): runs hot for a few seconds, then must vent and is helpless ----

        void TickOverclock(float dt)
        {
            if (Sm.Current is StunState || Sm.Current is PhaseShiftState) return;
            overT += dt;

            if (!Overclocked)
            {
                float every = Phase >= 2 ? 8f : 12f;
                if (overT >= every)
                {
                    Overclocked = true;
                    overT = 0f;
                    Sfx.Boom();
                    SideCamera.Shake(0.4f);
                    BrawlerHud.I?.Status("OVERCLOCK", Palette.Ember);
                }
                return;
            }

            Puppet.Hold(Palette.Ember, 0.3f);
            if (Random.value < 0.3f) Fx.I.Burst(Pos + new Vector3(0f, 1.8f * Def.Size, 0f), Palette.Ember, 1, 2f, 0.2f, false);
            if (overT >= 6f) ventPending = true;
            if (ventPending && Sm.Current is ThinkState)
            {
                ventPending = false;
                Overclocked = false;
                overT = 0f;
                Sm.Change(new StunState("OVERHEATED: ATTACK!", 2.6f));
            }
        }

        // ---- plan selection ----

        bool Usable(EnemyAttack a) => a.Weight > 0f && a.MinPhase <= Phase;

        EnemyAttack Draw()
        {
            float total = 0f;
            foreach (var a in Def.Attacks) if (Usable(a)) total += a.Weight;
            float r = Random.value * total;
            foreach (var a in Def.Attacks)
            {
                if (!Usable(a)) continue;
                r -= a.Weight;
                if (r <= 0f) return a;
            }
            return Def.Attacks[0];
        }

        // Never the same move twice in a row, and calls backup the moment it is due.
        protected override void PickPlan()
        {
            if (BossDef == null) { base.PickPlan(); return; }

            if (summonDue)
            {
                foreach (var a in Def.Attacks) if (a.Special == EnemySpecial.Summon && a.MinPhase <= Phase) { plan = a; return; }
                summonDue = false;
            }
            plan = Draw();
            for (int i = 0; i < 4 && plan == lastPlan && Def.Attacks.Count > 2; i++) plan = Draw();
            lastPlan = plan;
        }

        // Soaks hits while protected or shielded; while stunned it takes extra damage and cannot be interrupted.
        public override bool ModifyIncoming(ref HitInfo h)
        {
            if (Protected)
            {
                h.Damage = 0f;
                Puppet.Flash(Palette.Wraith, 0.1f);
                Sfx.Block();
                if (Time.time > protectMsgAt)
                {
                    protectMsgAt = Time.time + 2.5f;
                    if (BossDef.HasU(BossUnique.Bodyguards)) BrawlerHud.I?.Status("PROTECTED: DEFEAT THE GUARDS", Palette.Wraith);
            else BrawlerHud.I?.Status("ECHOES: THE REAL ONE IS THE BIG ONE", Palette.Wraith);
                }
                return true;
            }
            if (ShieldUp)
            {
                shield -= h.Damage * (h.Heavy ? 1.6f : 1f);
                h.Damage = 0f;
                Puppet.Flash(Palette.Wraith, 0.1f);
                Sfx.Block();
                if (shield <= 0f) BreakShield();
                return true;
            }
            if (Stunned)
            {
                h.Damage *= 1.5f;
                return true;
            }
            if (Sm.Current is SummonState || Sm.Current is SlamState || Sm.Current is BarrageState || Sm.Current is CrossfireState) return true; // busy: no flinch
            return base.ModifyIncoming(ref h);
        }

        public override void OnDied()
        {
            base.OnDied();
            if (shieldRing != null) Destroy(shieldRing.gameObject);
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
                case EnemySpecial.Barrage: return new BarrageState(a);
                case EnemySpecial.Crossfire: return new CrossfireState(a);
                case EnemySpecial.Cloak: return new CloakState(a);
                default: return base.BeginAttack(a);
            }
        }

        // What the banner says when a major changes phase.
        string PhaseLine()
        {
            if (BossDef.HasU(BossUnique.Bodyguards)) return Phase == 1 ? "He calls in more muscle." : "He stops holding back.";
            if (BossDef.HasU(BossUnique.Crossfire)) return Phase == 1 ? "Stay in the safe lanes." : "No more warnings.";
            if (BossDef.HasU(BossUnique.Overclock)) return Phase == 1 ? "The machine runs hot." : "Full output.";
            if (BossDef.HasU(BossUnique.Stormfront)) return Phase == 1 ? "The floor is not safe." : "The whole room turns on you.";
            if (BossDef.HasU(BossUnique.Decoys)) return Phase == 1 ? "Which one is real?" : "Too many of them.";
            if (BossDef.HasU(BossUnique.Siphon)) return Phase == 1 ? "Every hit feeds it. Block." : "It is feeding.";
            return Phase == 1 ? "It changes tactics." : "It is done playing.";
        }

        // A lane strip on the floor, for attacks that fire along a depth lane.
        static SpriteRenderer Strip(float z, float x0, float x1, Color c)
        {
            var sr = Art.Make("Lane", Art.Square, c, 1f, 3, null);
            sr.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            sr.transform.position = new Vector3((x0 + x1) * 0.5f, 0.06f, z);
            sr.transform.localScale = new Vector3(Mathf.Abs(x1 - x0), 0.8f, 1f);
            return sr;
        }

        static readonly float[] Lanes = { -1.4f, -0.7f, 0f, 0.7f, 1.4f };

        // n distinct lanes out of five, always including the lane nearest to z.
        static List<float> PickLanes(float z, int n)
        {
            int near = 0;
            for (int i = 1; i < Lanes.Length; i++) if (Mathf.Abs(Lanes[i] - z) < Mathf.Abs(Lanes[near] - z)) near = i;
            var idx = new List<int> { near };
            while (idx.Count < n)
            {
                int k = Random.Range(0, Lanes.Length);
                if (!idx.Contains(k)) idx.Add(k);
            }
            var res = new List<float>();
            foreach (var i in idx) res.Add(Lanes[i]);
            return res;
        }

        static void Fade(List<SpriteRenderer> strips, float a)
        {
            foreach (var s in strips)
            {
                if (s == null) continue;
                var c = s.color;
                c.a = a;
                s.color = c;
            }
        }

        static void Clear(List<SpriteRenderer> strips)
        {
            foreach (var s in strips) if (s != null) Destroy(s.gameObject);
            strips.Clear();
        }

        // ---- states ----

        // A major's phase change: a roar, a shove, brief invulnerability, then new rules.
        class PhaseShiftState : FState
        {
            BossFighter B => (BossFighter)F;

            public override void Enter()
            {
                Sfx.Boom();
                SideCamera.Shake(0.7f);
                SideCamera.Punch(0.6f);
                TimeFx.Hitstop(0.08f);
                Fx.I.Shockwave(F.Pos, Palette.Blood, 4f);
                B.Puppet.Flash(Palette.Blood, 0.5f);
                BrawlerHud.I?.Banner("PHASE " + (B.Phase + 1), B.PhaseLine(), 2f);
                B.shield = 0f;
                B.ShieldUp = false;
                Combat.Burst(F, 3f, new HitInfo
                {
                    Attacker = F, Damage = 0f, Stagger = Stagger.Stagger, Knock = new Vector3(6f, 0f, 0f),
                    Hitstop = 0.05f, Shake = 0.2f, Unblockable = true
                });
            }

            public override void Tick(float dt)
            {
                Pose.Lerp(Poses.Stance, Poses.BothUp, Poses.EaseOut(T / 0.5f), F.Cur);
                F.Puppet.Hold(Palette.Blood, 0.4f);
                if (T < 1.4f) return;

                if (B.BossDef.HasU(BossUnique.Bodyguards) || B.BossDef.HasU(BossUnique.Decoys)) B.SpawnGuards(B.Phase);
                if (B.BossDef.Has(BossMech.Summon))
                    foreach (var a in B.Def.Attacks) if (a.Special == EnemySpecial.Summon && a.MinPhase == B.Phase) B.summonDue = true;
                B.EndAttack();
            }
        }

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
                    F.Sm.Change(new ChargeEnd(a));
                    return;
                }

                bool atWall = (dir > 0f && F.Pos.x >= Arena.XMax - 0.05f) || (dir < 0f && F.Pos.x <= Arena.XMin + 0.05f);
                if (atWall)
                {
                    F.Sm.Change(new StunState());
                    return;
                }
                if (T >= 1.1f) F.Sm.Change(new ChargeEnd(a));
            }
        }

        // Short recovery after a rush that connected or ran out of room.
        class ChargeEnd : FState
        {
            readonly EnemyAttack a;
            public ChargeEnd(EnemyAttack a) { this.a = a; }

            public override void Tick(float dt)
            {
                Pose.Lerp(a.Data.Wind, Poses.Stance, Poses.Smooth(T / 0.7f), F.Cur);
                if (T >= 0.7f) ((BossFighter)F).EndAttack();
            }
        }

        // Dazed: a long window for free, bonus-damage hits (wall crash, shield break, overheat).
        class StunState : FState
        {
            readonly string msg;
            readonly float dur;

            public StunState(string msg = "STUNNED: ATTACK!", float dur = -1f) { this.msg = msg; this.dur = dur; }

            public override void Enter()
            {
                Sfx.Boom();
                SideCamera.Shake(0.5f);
                TimeFx.Hitstop(0.1f);
                Fx.I.Shockwave(F.Pos, Palette.Ash, 2f);
                Fx.I.Burst(F.Pos + new Vector3(F.Dir * 0.6f, 1.2f, 0f), Palette.Dust, 18, 5f, 0.2f);
                BrawlerHud.I?.Status(msg, Palette.Gold);
            }

            public override void Tick(float dt)
            {
                Pose.Lerp(Poses.Stance, Poses.StaggerP, Poses.EaseOut(T / 0.15f), F.Cur);
                F.Puppet.Hold(Palette.Gold, 0.25f);
                float stun = dur > 0f ? dur : (((BossFighter)F).Enraged ? 1.5f : 2f);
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

        // Three floor lanes light up in front of the boss, then it fires down all of them. Two safe lanes: move.
        class BarrageState : FState
        {
            const float Aim = 0.8f, Gap = 0.28f;
            readonly EnemyAttack a;
            readonly List<SpriteRenderer> strips = new();
            List<float> lanes;
            int volleys, fired;
            BossFighter B => (BossFighter)F;

            public BarrageState(EnemyAttack a) { this.a = a; }

            public override void Enter()
            {
                var t = B.Target;
                if (t != null) F.Face(t.Pos.x - F.Pos.x);
                lanes = PickLanes(t != null ? t.Pos.z : 0f, 3);
                volleys = B.Enraged ? 3 : 2;
                float x0 = F.Pos.x + F.Dir * 0.8f, x1 = x0 + F.Dir * 16f;
                foreach (var z in lanes) strips.Add(Strip(z, x0, x1, new Color(1f, 0.15f, 0.2f, 0.3f)));
                Sfx.Ping();
            }

            public override void Tick(float dt)
            {
                Pose.Lerp(Poses.Stance, Poses.GunAim, Poses.EaseOut(T / 0.4f), F.Cur);
                F.Puppet.Hold(Palette.Blood, 0.25f);
                if (T < Aim) Fade(strips, 0.2f + 0.45f * (T / Aim));

                while (fired < volleys && T >= Aim + fired * Gap)
                {
                    fired++;
                    foreach (var z in lanes)
                        Projectile.Fire(F, F.Pos.x + F.Dir * 0.85f, z, 1.2f, F.Dir, a.Data.Damage, 20f, a.Data.Kind, Palette.Blood);
                    Sfx.Shot();
                    SideCamera.Shake(0.12f);
                    Pose.Lerp(Poses.GunAim, Poses.GunRecoil, 1f, F.Cur);
                }
                if (fired >= volleys) Fade(strips, 0.1f);
                if (T >= Aim + volleys * Gap + 0.6f) B.EndAttack();
            }

            public override void Exit() { Clear(strips); }
        }

        // Major 20: bullets from both walls along lanes that were marked a moment before. Stand in a safe lane.
        class CrossfireState : FState
        {
            const float Step = 1.7f, Warn = 1.1f;
            readonly EnemyAttack a;
            readonly List<SpriteRenderer> strips = new();
            readonly List<float> hitLanes = new();
            int armed, fired, rounds;
            BossFighter B => (BossFighter)F;

            public CrossfireState(EnemyAttack a) { this.a = a; }

            public override void Enter()
            {
                rounds = B.Phase >= 2 ? 2 : 1;
                Sfx.Ping();
            }

            void Arm()
            {
                Clear(strips);
                hitLanes.Clear();
                var t = B.Target;
                // Always mark the lane the player is standing in, plus two others: two lanes stay safe.
                hitLanes.AddRange(PickLanes(t != null ? t.Pos.z : 0f, 3));
                float x0 = Arena.XMin - 0.5f, x1 = Arena.XMax + 0.5f;
                foreach (var z in Lanes)
                {
                    bool hot = hitLanes.Contains(z);
                    strips.Add(Strip(z, x0, x1, hot ? new Color(1f, 0.15f, 0.2f, 0.3f) : new Color(Palette.Gold.r, Palette.Gold.g, Palette.Gold.b, 0.1f)));
                }
                Sfx.Ping();
            }

            void Fire()
            {
                foreach (var z in hitLanes)
                {
                    Projectile.Fire(F, Arena.XMin - 0.6f, z, 1.1f, 1f, a.Data.Damage, 20f, a.Data.Kind, Palette.Blood);
                    Projectile.Fire(F, Arena.XMax + 0.6f, z, 1.1f, -1f, a.Data.Damage, 20f, a.Data.Kind, Palette.Blood);
                }
                Sfx.Shot();
                SideCamera.Shake(0.25f);
                Clear(strips);
            }

            public override void Tick(float dt)
            {
                Pose.Lerp(Poses.Stance, Poses.BothUp, Poses.EaseOut(T / 0.4f), F.Cur);
                F.Puppet.Hold(Palette.Blood, 0.2f);

                if (armed < rounds && T >= armed * Step) { Arm(); armed++; }
                if (armed > 0 && fired < armed)
                {
                    float k = Mathf.Clamp01((T - (armed - 1) * Step) / Warn);
                    for (int i = 0; i < strips.Count; i++)
                    {
                        if (strips[i] == null) continue;
                        bool hot = hitLanes.Contains(Lanes[i]);
                        var c = strips[i].color;
                        c.a = hot ? 0.2f + 0.5f * k * (0.6f + 0.4f * Mathf.Abs(Mathf.Sin(T * 18f))) : 0.1f;
                        strips[i].color = c;
                    }
                    if (T >= (armed - 1) * Step + Warn) { Fire(); fired++; }
                }
                if (fired >= rounds && T >= (rounds - 1) * Step + Warn + 0.7f) B.EndAttack();
            }

            public override void Exit() { Clear(strips); }
        }

        // Vanishes (its shadow stays), reappears behind the target and strikes after a short, unblockable warning.
        class CloakState : FState
        {
            const float Hide = 0.15f, Appear = 1.1f, Warn = 0.5f;
            readonly EnemyAttack a;
            readonly HashSet<Fighter> hit = new();
            Renderer[] rs;
            bool vanished, appeared;
            BossFighter B => (BossFighter)F;

            public CloakState(EnemyAttack a) { this.a = a; }

            void Show(bool on)
            {
                if (rs == null) return;
                foreach (var r in rs) if (r != null) r.enabled = on;
            }

            public override void Enter()
            {
                rs = F.Puppet.GetComponentsInChildren<Renderer>();
                Sfx.Roll();
                Fx.I.Burst(F.Pos + new Vector3(0f, 1f, 0f), Palette.Wraith, 14, 4f, 0.25f);
            }

            public override void Tick(float dt)
            {
                var d = a.Data;
                if (!vanished && T >= Hide)
                {
                    vanished = true;
                    B.hidden = true;
                    Show(false);
                }

                if (!appeared)
                {
                    if (T >= Appear)
                    {
                        appeared = true;
                        var t = B.Target;
                        if (t == null) { B.EndAttack(); return; }
                        float side = t.FacingRight ? -1f : 1f;
                        float x = Mathf.Clamp(t.Pos.x + side * 1.5f, Arena.XMin + 0.3f, Arena.XMax - 0.3f);
                        if (Mathf.Abs(x - t.Pos.x) < 0.9f) x = Mathf.Clamp(t.Pos.x - side * 1.5f, Arena.XMin + 0.3f, Arena.XMax - 0.3f);
                        F.transform.position = new Vector3(x, 0f, t.Pos.z);
                        F.Face(t.Pos.x - x);
                        B.hidden = false;
                        Show(true);
                        B.Puppet.Flash(Palette.Wraith, 0.3f);
                        Fx.I.Shockwave(F.Pos, Palette.Wraith, 1.6f);
                        Sfx.Ping();
                    }
                    return;
                }

                float u = T - Appear;
                if (u < Warn)
                {
                    Pose.Lerp(Poses.Stance, d.Wind, Poses.EaseOut(u / Warn), F.Cur);
                    F.Puppet.Hold(Palette.Gold, 0.3f + 0.4f * (0.5f + 0.5f * Mathf.Sin(u * 28f)));
                    return;
                }

                float s = u - Warn;
                if (s >= d.Startup && s < d.Startup + d.Active) Combat.Strike(F, d, hit);
                d.Evaluate(s, F.Cur);
                if (s >= d.Total) B.EndAttack();
            }

            public override void Exit()
            {
                B.hidden = false;
                Show(true);
            }
        }
    }
}
