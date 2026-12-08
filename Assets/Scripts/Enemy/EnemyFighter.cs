using System.Collections.Generic;
using UnityEngine;

namespace Taken
{
    // Data-driven enemy. Behaviour: close in (or hold range, for gunmen), wait for an attack token so only a couple
    // of enemies strike at once, telegraph, strike, recover. All numbers come from EnemyDef.
    public class EnemyFighter : Fighter
    {
        public EnemyDef Def;

        protected EnemyAttack plan;
        protected float nextAttackAt;
        float slotZ, slotX;
        protected float poise;
        protected Vector3 acidAim;
        float barShow;
        Transform barRoot;
        SpriteRenderer barFill;

        public override bool IsAttacking => Sm.Current is TelegraphState || Sm.Current is StrikeState || Sm.Current is BearHugState;
        public override bool IsGrabbing => Sm.Current is BearHugState;

        public static EnemyFighter Create(EnemyDef def, Vector3 at, float hpScale = 1f, float damageScale = 1f, EliteMod elite = EliteMod.None)
        {
            var e = Create<EnemyFighter>(def, at, hpScale, damageScale);
            e.ApplyElite(elite);
            return e;
        }

        public static T Create<T>(EnemyDef def, Vector3 at, float hpScale, float damageScale) where T : EnemyFighter
        {
            var go = new GameObject(def.Name);
            go.transform.position = at;
            var e = go.AddComponent<T>();
            e.Def = def;
            e.Team = 1;
            e.MaxHp = def.Hp * hpScale;
            e.DamageScale = damageScale;
            e.Radius = def.Radius;
            e.FacingRight = false;
            e.poise = def.Poise;
            e.slotZ = def.Flank ? (Random.value < 0.5f ? -1.4f : 1.4f) : Random.Range(-0.5f, 0.5f);
            e.slotX = Random.Range(-0.4f, 0.4f);
            e.guardHp = def.GuardHp > 0f ? def.GuardHp : 60f;
            e.nextAttackAt = Time.time + Random.Range(0.6f, 1.6f);
            e.Build(def.Skin, def.Cloth, def.Pants, def.Accent);
            e.Puppet.Size = def.Size;
            EnemyLooks.Decorate(e);
            if (def.Held != null) e.Puppet.SetProp(def.Held);
            e.BuildBar();
            e.PickPlan();
            e.OnCreated();
            return e;
        }

        public override void EnterNeutral() { Sm.Change(new ThinkState()); }


        // Which state runs once the warning is over. Bosses add their own for slams, charges and summons.
        protected virtual FState BeginAttack(EnemyAttack a) => a.Grab ? new BearHugState(a) : a.Special == EnemySpecial.Acid ? new AcidState(a) : new StrikeState(a);

        // Shared end-of-attack bookkeeping.
        protected void EndAttack()
        {
            nextAttackAt = Time.time + Random.Range(Def.Gap.x, Def.Gap.y) * gapMul;
            PickPlan();
            EnterNeutral();
        }

        // ---- plan and targeting ----

        protected Fighter Target => GameDirector.I != null && GameDirector.I.Player != null && GameDirector.I.Player.Alive ? GameDirector.I.Player : null;

        protected virtual void PickPlan()
        {
            float total = 0f;
            foreach (var a in Def.Attacks) total += a.Weight;
            float r = Random.value * total;
            foreach (var a in Def.Attacks)
            {
                if (a.Weight <= 0f) continue;
                r -= a.Weight;
                if (r <= 0f) { plan = a; return; }
            }
            plan = Def.Attacks[0];
        }

        // Bosses scale these when enraged.
        protected virtual float TelegraphScale => 1f;
        protected virtual float MoveSpeed => Def.Speed * speedMul;

        // ---- elite modifiers ----

        public EliteMod Elite { get; private set; }
        protected float speedMul = 1f, gapMul = 1f, armorMul = 1f;
        float regenAt;

        // Late-tower tempo: faster movement, shorter pauses between attacks (Balance curves), on top of any elite modifier.
        public void ScaleTempo(float speed, float gap) { speedMul *= speed; gapMul *= gap; }

        void ApplyElite(EliteMod m)
        {
            Elite = m;
            if (m == EliteMod.None) return;
            if ((m & EliteMod.Armored) != 0) { MaxHp *= 1.5f; armorMul = 0.8f; }
            if ((m & EliteMod.Swift) != 0) { speedMul = 1.3f; gapMul = 0.7f; }
            if ((m & EliteMod.Brutal) != 0) DamageScale *= 1.4f;
            Hp = MaxHp;
            var c = EnemyLooks.ModColor(m);
            Decor.Add(Puppet.Head, PrimitiveType.Sphere, new Vector3(0f, 0.55f, 0f), Vector3.one * 0.11f, c, true);
            Decor.Add(Puppet.Chest, PrimitiveType.Cube, new Vector3(0f, 0.28f, 0f), new Vector3(0.34f, 0.04f, 0.42f), c * 0.8f, true);
        }

        // ---- floating health bar ----

        void BuildBar()
        {
            barRoot = new GameObject("Bar").transform;
            barRoot.SetParent(transform, false);
            barRoot.localPosition = new Vector3(0f, 1.95f * Def.Size, -0.7f);
            var bg = Art.Make("BarBg", Art.Square, new Color(0f, 0f, 0f, 0.7f), 1f, 20, barRoot);
            bg.transform.localScale = new Vector3(0.9f, 0.1f, 1f);
            barFill = Art.Make("BarFill", Art.Square, Palette.Blood, 1f, 21, barRoot);
            barFill.transform.localScale = new Vector3(0.86f, 0.06f, 1f);
            barRoot.gameObject.SetActive(false);
        }

        protected override void OnTick(float dt)
        {
            if (Def.Poise > 0f) poise = Mathf.Min(Def.Poise, poise + 10f * dt);
            if ((Elite & EliteMod.Vital) != 0 && Alive && Time.time >= regenAt) Hp = Mathf.Min(MaxHp, Hp + MaxHp * 0.02f * dt);
            if (Def.Cloaks) TickCloak();

            if (barRoot != null)
            {
                barShow -= dt;
                bool show = Alive && barShow > 0f;
                if (barRoot.gameObject.activeSelf != show) barRoot.gameObject.SetActive(show);
                if (show)
                {
                    float f = Mathf.Clamp01(Hp / MaxHp);
                    barFill.transform.localScale = new Vector3(0.86f * f, 0.06f, 1f);
                    barFill.transform.localPosition = new Vector3(-0.43f * (1f - f), 0f, 0f);
                    // Keep the bar upright and readable when the body flips to face left.
                    barRoot.localScale = new Vector3(1f, 1f, 1f);
                }
            }
        }

        // ---- hit reactions ----

        // Riot guard: the shield soaks light hits from the front. Heavies chip it faster; once it breaks the guard is gone.
        protected float guardHp = 60f;
        GameObject shieldProp;

        // Stalkers: invisible except for a brief shimmer, until they attack or are hit.
        Renderer[] cloakRenderers;
        float revealUntil;

        void TickCloak()
        {
            if (cloakRenderers == null) cloakRenderers = Puppet.GetComponentsInChildren<Renderer>();
            bool striking = IsAttacking;
            bool visible = !Alive || striking || Time.time < revealUntil || Mathf.Repeat(Time.time * 1.7f + GetInstanceID() * 0.37f, 1f) < 0.1f;
            foreach (var r in cloakRenderers) if (r != null) r.enabled = visible;
        }

        protected virtual void OnCreated()
        {
            if (!HasShield) return;
            shieldProp = Decor.Add(Puppet.Chest, PrimitiveType.Cube, new Vector3(0.24f, 0.28f, 0f), new Vector3(0.07f, 0.85f, 0.6f), Def.Accent);
            Decor.Add(shieldProp.transform, PrimitiveType.Cube, new Vector3(0.6f, 0.1f, 0f), new Vector3(0.4f, 0.12f, 0.7f), new Color(0.75f, 0.8f, 0.9f, 1f), true);
        }

        bool HasShield => Def.Kind == EnemyKind.Riot || Def.GuardHp > 0f;

        bool GuardAbsorbs(ref HitInfo h)
        {
            if (!HasShield || guardHp <= 0f) return false;
            bool front = h.Attacker == null || (h.Attacker.Pos.x - Pos.x) * Dir > 0f;
            if (!front) return false;

            bool breaks = h.Heavy || h.Finisher || h.Unblockable || h.Stagger >= Stagger.Launch;
            guardHp -= h.Damage * (breaks ? 2.5f : 1f);
            h.Damage *= breaks ? 0.5f : 0.08f;
            Fx.I.Burst(h.Point, Palette.Gold, 5, 3f, 0.1f);
            Sfx.Block();
            if (guardHp <= 0f)
            {
                guardHp = 0f;
                if (shieldProp != null) Destroy(shieldProp);
                Puppet.Flash(Palette.Gold, 0.3f);
                Fx.I.Burst(Pos + new Vector3(Dir * 0.4f, 1.2f, 0f), Palette.Ash, 14, 5f, 0.2f);
                BrawlerHud.I?.Status("GUARD BROKEN", Palette.Gold);
                if (h.Stagger < Stagger.Stagger) h.Stagger = Stagger.Stagger;
                return false; // the breaking hit staggers
            }
            return !breaks; // light hits bounce off without a reaction
        }

        public override bool ModifyIncoming(ref HitInfo h)
        {
            if (HasShield && GuardAbsorbs(ref h)) return true;
            float armor = Def.Armor * armorMul;
            if (armor < 1f && !h.Heavy && h.Stagger < Stagger.Launch) h.Damage *= armor;
            if (Def.Poise <= 0f) return false;

            if (h.Stagger >= Stagger.Launch) { poise = Def.Poise; return false; }
            poise -= h.Damage;
            if (poise <= 0f)
            {
                poise = Def.Poise;
                if (h.Stagger < Stagger.Stagger) h.Stagger = Stagger.Stagger;
                return false;
            }
            return true; // shrugs it off: damage lands but it keeps doing what it was doing
        }

        public override void OnDamaged(HitInfo h)
        {
            regenAt = Time.time + 3f;
            revealUntil = Time.time + 1.2f;
            barShow = 2.5f;
            nextAttackAt = Mathf.Max(nextAttackAt, Time.time + 0.5f);
        }

        public override void OnParried(HitInfo h) { }

        public override void OnDied()
        {
            GameDirector.I?.OnEnemyDied(this);
            DropLoot();
            if (barRoot != null) barRoot.gameObject.SetActive(false);
            Destroy(gameObject, 3.5f);
        }

        void DropLoot()
        {
            if (Def.Drops == null || Def.Drops.Length == 0) return;
            if (Random.value > Def.DropChance) return;
            var w = Def.Drops[Random.Range(0, Def.Drops.Length)];
            int left = Def.DropAmmo > 0 && w.Kind == WeaponKind.Gun ? Def.DropAmmo : -1;
            WeaponPickup.Spawn(new WeaponInstance(w, left), Pos + new Vector3(Random.Range(-0.3f, 0.3f), 0f, 0f));
        }

        // Keeps enemies from stacking on one spot.
        void Separate(float dt)
        {
            foreach (var o in All)
            {
                if (o == this || o.Team != Team || !o.Alive) continue;
                float dx = Pos.x - o.Pos.x, dz = Pos.z - o.Pos.z;
                if (Mathf.Abs(dx) > 0.8f || Mathf.Abs(dz) > 0.5f) continue;
                float px = dx >= 0f ? 1f : -1f, pz = dz >= 0f ? 1f : -1f;
                transform.position = ClampToArena(Pos + new Vector3(px * 1.6f * dt, 0f, pz * 1.2f * dt));
            }
        }

        // ---- states ----

        // Moving, waiting for a turn, then committing to the planned attack.
        protected class ThinkState : FState
        {
            float phase;
            EnemyFighter E => (EnemyFighter)F;

            public override void Tick(float dt)
            {
                var t = E.Target;
                var def = E.Def;
                float speed01 = 0f;

                if (t == null)
                {
                    Poses.Locomotion(F.Cur, 0f, 0f, Time.time + F.GetInstanceID() * 0.1f);
                    return;
                }

                float dx = t.Pos.x - F.Pos.x;
                float dz = t.Pos.z - F.Pos.z;
                F.Face(dx);
                float adx = Mathf.Abs(dx), adz = Mathf.Abs(dz);
                var a = E.plan;
                bool ready = Time.time >= E.nextAttackAt && !t.Downed;
                Vector2 move = Vector2.zero;

                if (def.Ranged) move = GunmanMove(a, t, dx, dz, adx, adz, ready);
                else move = MeleeMove(a, dx, dz, adx, adz, ready);

                F.Walk(move, E.MoveSpeed, dt);
                E.Separate(dt);
                speed01 = Mathf.Clamp01(move.magnitude);
                phase += dt * 10f * speed01;
                Poses.Locomotion(F.Cur, phase, speed01, Time.time + F.GetInstanceID() * 0.1f);
                if (def.Ranged && def.Held != null) Pose.Lerp(F.Cur, Poses.GunAim, 0.5f, F.Cur);
                else if (def.Beast) Pose.Lerp(F.Cur, Poses.Beast, 0.85f, F.Cur);

                // Attack if the plan fits and a token is free.
                if (ready && InRange(a, adx, adz) && Combat.TryToken(F))
                {
                    F.Sm.Change(new TelegraphState(a));
                    return;
                }

                // Waited too long out of range or without a token: re-plan so it does not get stuck on one move.
                if (ready && T > 4f) { E.PickPlan(); T = 0f; }
            }

            bool InRange(EnemyAttack a, float adx, float adz)
            {
                float zTol = a.AnyLane ? 99f : a.Shoot ? 0.3f : 0.45f;
                return adx >= a.MinRange && adx <= a.MaxRange && adz <= zTol;
            }

            Vector2 MeleeMove(EnemyAttack a, float dx, float dz, float adx, float adz, bool ready)
            {
                float sx = Mathf.Sign(dx), sz = Mathf.Sign(dz);
                Vector2 m = Vector2.zero;

                if (ready)
                {
                    // Walk to the plan's range and line up in depth.
                    float want = Mathf.Max(a.MinRange + 0.2f, a.MaxRange * 0.8f);
                    if (adx > a.MaxRange * 0.95f) m.x = sx;
                    else if (adx < a.MinRange) m.x = -sx;
                    if (adz > 0.3f) m.y = sz;
                    return m;
                }

                // Hover near the player and drift sideways so the group spreads out.
                float stand = E.Def.Standoff + E.slotX;
                if (adx > stand + 0.4f) m.x = sx * 0.8f;
                else if (adx < stand - 0.4f) m.x = -sx * 0.6f;
                float wantZ = t_z(dz) + E.slotZ;
                if (Mathf.Abs(wantZ) > 0.25f) m.y = Mathf.Sign(wantZ) * 0.5f;
                return m;
            }

            static float t_z(float dz) => dz;

            Vector2 GunmanMove(EnemyAttack a, Fighter t, float dx, float dz, float adx, float adz, bool ready)
            {
                float sx = Mathf.Sign(dx), sz = Mathf.Sign(dz);
                Vector2 m = Vector2.zero;

                // Back off if the player closes in, unless cornered against the arena edge: then pistol-whip.
                bool cornered = (F.Pos.x - sx * 1f) <= Arena.XMin + 0.4f && sx > 0f || (F.Pos.x - sx * 1f) >= Arena.XMax - 0.4f && sx < 0f;
                float close = E.Def.Kind == EnemyKind.Sniper ? 4.2f : 2.4f;
                if (adx < close && !cornered) { m.x = -sx; E.plan = E.Def.Attacks[0]; return m + new Vector2(0f, adz > 0.7f ? sz * 0.4f : 0f); }
                if (adx < close && cornered) { E.plan = E.Def.Attacks[1]; if (adx > 1.1f) m.x = sx; if (adz > 0.3f) m.y = sz; return m; }

                if (adx > E.Def.Standoff + 1.5f) m.x = sx * 0.8f;
                else if (adx < E.Def.Standoff - 1.5f) m.x = -sx * 0.6f;
                if (ready) { if (adz > 0.25f) m.y = sz; }
                else if (adz > 0.9f) m.y = sz * 0.5f;
                return m;
            }
        }

        // The warning: colour flash, wind-up pose and (for gunmen) a laser along the firing lane.
        protected class TelegraphState : FState
        {
            readonly EnemyAttack a;
            float Dur => a.Telegraph * ((EnemyFighter)F).TelegraphScale;
            SpriteRenderer laser;
            EnemyFighter E => (EnemyFighter)F;

            public TelegraphState(EnemyAttack a) { this.a = a; }

            SpriteRenderer ring;
            public Vector3 aim;

            public override void Enter()
            {
                Sfx.Ping();
                if (a.Shoot)
                    laser = Art.Make("Laser", Art.Square, new Color(1f, 0.15f, 0.2f, 0.6f), 1f, 9, null);
                else if (a.Special == EnemySpecial.Charge)
                    laser = Art.Make("ChargeLane", Art.Square, new Color(Palette.Gold.r, Palette.Gold.g, Palette.Gold.b, 0.4f), 1f, 9, null);
                if (a.Special == EnemySpecial.Acid)
                {
                    ring = Art.Make("AcidMark", Art.Ring, new Color(0.5f, 1f, 0.2f, 0.4f), 1f, 3, null);
                    ring.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                    ring.transform.localScale = Vector3.one * a.AoeRadius * 2f;
                    var tgt = E.Target;
                    aim = tgt != null ? tgt.Pos : F.Pos + new Vector3(F.Dir * 4f, 0f, 0f);
                    ring.transform.position = new Vector3(aim.x, 0.05f, aim.z);
                }
                if (a.Special == EnemySpecial.Slam)
                {
                    ring = Art.Make("SlamRing", Art.Ring, new Color(Palette.Gold.r, Palette.Gold.g, Palette.Gold.b, 0.3f), 1f, 3, null);
                    ring.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                    ring.transform.position = new Vector3(F.Pos.x, 0.05f, F.Pos.z);
                    ring.transform.localScale = Vector3.one * a.AoeRadius * 2f;
                }
            }

            public override void Tick(float dt)
            {
                var t = E.Target;
                if (t != null) F.Face(t.Pos.x - F.Pos.x);

                // Gunmen keep tracking the player's lane until the last moment so the shot can still be read and dodged.
                if (a.Shoot && t != null && T < Dur - a.LockTime)
                {
                    float dz = t.Pos.z - F.Pos.z;
                    if (Mathf.Abs(dz) > 0.08f) F.Walk(new Vector2(0f, Mathf.Sign(dz) * 0.9f), E.Def.Speed, dt);
                }

                float k = Poses.EaseOut(T / Dur);
                Pose.Lerp(Poses.Stance, a.Data.Wind, k, F.Cur);

                bool warn = a.Unblockable || a.Grab;
                float blink = 0.5f + 0.5f * Mathf.Sin(T * 28f);
                F.Puppet.Hold(warn ? Palette.Gold : Palette.Blood, 0.3f + 0.4f * blink);

                if (laser != null)
                {
                    bool lane = a.Special == EnemySpecial.Charge;
                    float len = 14f;
                    float x0 = F.Pos.x + F.Dir * (lane ? 0.4f : 0.85f);
                    laser.transform.position = new Vector3(x0 + F.Dir * len * 0.5f, lane ? 0.12f : F.Pos.y + 1.28f, -0.55f);
                    laser.transform.localScale = new Vector3(len, lane ? 0.2f : 0.03f + 0.03f * (T / Dur), 1f);
                    var c = laser.color;
                    c.a = (lane ? 0.2f : 0.25f) + 0.5f * (T / Dur);
                    laser.color = c;
                }
                if (ring != null && a.Special == EnemySpecial.Acid)
                {
                    // The mark follows the player until the last third of the warning, then locks so it can be read and left.
                    if (t != null && T < Dur * 0.65f) aim = Vector3.Lerp(aim, t.Pos, 0.15f);
                    ring.transform.position = new Vector3(aim.x, 0.05f, aim.z);
                    var c = ring.color;
                    c.a = 0.25f + 0.5f * Mathf.Abs(Mathf.Sin(T * 14f));
                    ring.color = c;
                    E.acidAim = aim;
                }
                else if (ring != null)
                {
                    ring.transform.position = new Vector3(F.Pos.x, 0.05f, F.Pos.z);
                    var c = ring.color;
                    c.a = 0.25f + 0.5f * Mathf.Abs(Mathf.Sin(T * 14f));
                    ring.color = c;
                }

                if (T >= Dur) F.Sm.Change(E.BeginAttack(a));
            }

            public override void Exit()
            {
                if (laser != null) Destroy(laser.gameObject);
                if (ring != null) Destroy(ring.gameObject);
            }
        }

        protected class StrikeState : FState
        {
            readonly EnemyAttack a;
            readonly HashSet<Fighter> hit = new();
            bool fired;
            EnemyFighter E => (EnemyFighter)F;

            public StrikeState(EnemyAttack a) { this.a = a; }

            public override void Tick(float dt)
            {
                var d = a.Data;
                float end = d.Startup + d.Active;

                if (a.Shoot)
                {
                    if (!fired && T >= d.Startup)
                    {
                        fired = true;
                        Projectile.Fire(F, F.Pos.x + F.Dir * 0.85f, F.Pos.z, F.Pos.y + 1.28f, F.Dir, d.Damage, a.ProjSpeed, d.Kind, E.Def.BulletTint);
                        Sfx.Shot();
                        SideCamera.Shake(0.06f);
                    }
                    if (T < d.Startup + 0.05f) Pose.Lerp(Poses.GunAim, Poses.GunRecoil, 1f, F.Cur);
                    else Pose.Lerp(Poses.GunRecoil, Poses.GunAim, Poses.Smooth((T - d.Startup) / d.Recovery), F.Cur);
                }
                else
                {
                    if (T < end)
                    {
                        F.transform.position = ClampToArena(F.transform.position + new Vector3(F.Dir * (d.Lunge / end) * dt, 0f, 0f));
                        if (T >= d.Startup) Combat.Strike(F, d, hit);
                    }
                    d.Evaluate(T, F.Cur);
                }

                if (T >= d.Total) Finish();
            }

            void Finish()
            {
                if (a.Chain != null && Random.value < a.ChainChance && E.Target != null)
                {
                    float dx = Mathf.Abs(E.Target.Pos.x - F.Pos.x), dz = Mathf.Abs(E.Target.Pos.z - F.Pos.z);
                    if (dx <= a.Chain.MaxRange && dz <= 0.6f && !E.Target.Downed)
                    {
                        F.Sm.Change(new TelegraphState(a.Chain));
                        return;
                    }
                }
                E.EndAttack();
            }
        }

        // Bruiser grab: if the player is in reach and not rolling, clamp on, squeeze, then slam them down.
        protected class BearHugState : FState
        {
            readonly EnemyAttack a;
            Fighter victim;
            bool thrown;
            EnemyFighter E => (EnemyFighter)F;

            public BearHugState(EnemyAttack a) { this.a = a; }

            public override void Tick(float dt)
            {
                if (victim == null)
                {
                    // One short window to connect.
                    Pose.Lerp(Poses.Stance, Poses.GrabHold, Poses.EaseOut(T / 0.1f), F.Cur);
                    var t = E.Target;
                    if (t != null && T >= 0.08f && T <= 0.3f)
                    {
                        float fwd = (t.Pos.x - F.Pos.x) * F.Dir;
                        if (fwd > -0.2f && fwd < a.Data.Reach + t.Radius && Mathf.Abs(t.Pos.z - F.Pos.z) < 0.6f
                            && !t.Invulnerable && t.CanBeGrabbed)
                        {
                            victim = t;
                            t.Sm.Change(new HeldState(F));
                            Sfx.Hit(true, false);
                            SideCamera.Shake(0.25f);
                            T = 0.3f;
                        }
                    }
                    if (T > 0.3f && victim == null)
                    {
                        // Missed: a long, punishable recovery.
                        Pose.Lerp(Poses.GrabHold, Poses.Stance, Poses.Smooth((T - 0.3f) / 0.5f), F.Cur);
                        if (T >= 0.8f) Done();
                    }
                    return;
                }

                // Holding: squeeze, then throw.
                Pose.Lerp(Poses.Stance, Poses.GrabHold, 1f, F.Cur);
                F.Cur.RootX += Mathf.Sin(Time.time * 35f) * 0.012f;
                if (victim == null || !victim.Alive || !(victim.Sm.Current is HeldState)) { Done(); return; }

                if (!thrown && T >= 0.3f + 0.55f)
                {
                    thrown = true;
                    victim.Sm.Change(new ThrownState(F, new Vector3(F.Dir * 5f, 4f, 0f)));
                    F.Sm.Change(new StrikeRecovery());
                }
            }

            void Done() { E.EndAttack(); }

            public override void Exit()
            {
                if (victim != null && victim.Alive && victim.Sm.Current is HeldState) victim.Recover();
            }
        }

        // Spitter: the acid lands on the marked spot and leaves a pool.
        protected class AcidState : FState
        {
            readonly EnemyAttack a;
            bool lobbed;
            EnemyFighter E => (EnemyFighter)F;

            public AcidState(EnemyAttack a) { this.a = a; }

            public override void Tick(float dt)
            {
                if (!lobbed && T >= a.Data.Startup)
                {
                    lobbed = true;
                    HazardZone.Spawn(E.acidAim, a.AoeRadius, HazardKind.Acid, 0.7f, 4.5f, 6f * F.DamageScale);
                    Fx.I.Burst(F.Pos + new Vector3(F.Dir * 0.6f, 1.3f, 0f), new Color(0.5f, 1f, 0.2f), 6, 3f, 0.1f, false);
                    Sfx.Ping();
                }
                Pose.Lerp(Poses.BothUp, Poses.GunRecoil, Poses.Smooth(T / 0.3f), F.Cur);
                if (T >= a.Data.Startup + a.Data.Active + a.Data.Recovery) E.EndAttack();
            }
        }

        // Short pause after a throw.
        protected class StrikeRecovery : FState
        {
            public override void Tick(float dt)
            {
                Pose.Lerp(Poses.ThrowStrike, Poses.Stance, Poses.Smooth(T / 0.5f), F.Cur);
                if (T >= 0.5f) ((EnemyFighter)F).EndAttack();
            }
        }
    }
}
