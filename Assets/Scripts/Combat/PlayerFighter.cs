using System.Collections.Generic;
using UnityEngine;

namespace Taken
{
    // Marcus Hale (placeholder). A state-machine controller: locomotion, 3-6 hit combos, block/parry,
    // dodge-roll, grab and throw, and a charged special.
    public class PlayerFighter : Fighter
    {
        const float BufferWindow = 0.22f;
        const float SpecialCost = 50f;
        const float MaxCharge = 1.4f;

        public float Fury = 100f;
        public int ComboCount;
        public bool TrainingMode = true;

        Act buffered = Act.None;
        float bufferedAt;
        float lastHitAt;
        float dodgeReadyAt;
        float gunReadyAt;

        public WeaponInstance Weapon;
        public int DamageTaken;
        public int BestCombo;

        public override bool IsBlocking => Sm.Current is BlockState;
        public override float BlockAge => Sm.Current is BlockState ? Sm.Current.T : 99f;
        public override bool Invulnerable => Sm.Current is DodgeState && Sm.Current.T > 0.04f && Sm.Current.T < 0.36f;
        public override bool IsGrabbing => Sm.Current is GrabState;
        public override bool IsAttacking => Sm.Current is AttackState || Sm.Current is SpecialState;

        // ---- weapons ----

        public void Equip(WeaponInstance w)
        {
            Weapon = w;
            if (w != null) Progress.RecordWeapon(w.Def.Name);
            Puppet.SetProp(w?.Def);
            if (w != null)
            {
                Sfx.Ping();
                BrawlerHud.I?.Status(w.Def.Name.ToUpper(), Palette.Gold);
            }
        }

        // Throws the held weapon onto the floor where the player stands (or just discards it).
        public void DropWeapon(bool leaveOnFloor)
        {
            if (Weapon == null) return;
            if (leaveOnFloor && Weapon.Left > 0)
                WeaponPickup.Spawn(Weapon, Pos + new Vector3(Dir * 0.5f, 0f, 0f), 0.8f);
            Equip(null);
        }

        // Called once per connecting weapon swing or fired round.
        void SpendWeapon()
        {
            if (Weapon == null) return;
            Weapon.Left--;
            if (Weapon.Left > 0) return;
            string name = Weapon.Def.Name;
            Fx.I.Burst(Pos + new Vector3(Dir * 0.8f, 1.1f, 0f), Palette.Ash, 10, 4f, 0.12f);
            Sfx.Block();
            BrawlerHud.I?.Status(Weapon.Def.Kind == WeaponKind.Gun ? "OUT OF AMMO" : name.ToUpper() + " BROKE", Palette.Ash);
            Equip(null);
        }

        AttackData StartAttack(Act act)
        {
            if (Weapon != null)
            {
                if (Weapon.Def.Kind == WeaponKind.Melee) return Attacks.Next(Weapon.Def.Root, act);
                if (act == Act.Heavy) return Weapon.Def.Whip;
            }
            return Attacks.Next(Attacks.Root, act);
        }

        public static PlayerFighter Create(Vector3 at)
        {
            var go = new GameObject("Marcus");
            go.transform.position = at;
            var p = go.AddComponent<PlayerFighter>();
            p.Team = 0;
            p.MaxHp = 120f * Progress.HpMul;
            p.Build(new Color(0.72f, 0.55f, 0.42f), Progress.OutfitColor(Progress.Outfit), new Color(0.12f, 0.13f, 0.16f), new Color(0.55f, 0.2f, 0.12f));
            return p;
        }

        public override void EnterNeutral() { Sm.Change(new LocoState()); }

        // ---- input buffering ----

        protected override void OnFrameInput()
        {
            if (TimeFx.Paused)
            {
                buffered = Act.None;
                return;
            }
            var f = GameInput.F;
            if (f.Light) Buffer(Act.Light);
            else if (f.Heavy) Buffer(Act.Heavy);
            else if (f.Kick) Buffer(Act.Kick);
            else if (f.Dodge) Buffer(Act.Dodge);
            else if (f.Grab) Buffer(Act.Grab);
            else if (f.SpecialPressed) Buffer(Act.Special);
        }

        void Buffer(Act a)
        {
            buffered = a;
            bufferedAt = Time.time;
        }

        bool Peek(out Act a)
        {
            a = buffered;
            return buffered != Act.None && Time.time - bufferedAt <= BufferWindow;
        }

        void Consume() { buffered = Act.None; }

        public override float IncomingMul => Progress.ArmorMul;

        // Supplies bought in the armory are used on the way into a level.
        bool medkit;
        float furyBoost = 1f;

        public void UseSupplies()
        {
            medkit = Progress.TakeSupply("medkit");
            if (Progress.TakeSupply("adrenaline")) { furyBoost = 1.5f; Fury = 100f; }
            else furyBoost = 1f;
            if (medkit || furyBoost > 1f) BrawlerHud.I?.Status((medkit ? "MEDKIT READY" : "") + (medkit && furyBoost > 1f ? "  " : "") + (furyBoost > 1f ? "ADRENALINE" : ""), Palette.Gold);
        }
        float lastHurtAt;

        public override float AttackMul(AttackData a)
        {
            float m = Progress.MeleeMul;
            if (a.Heavy) m *= Progress.HeavyMul;
            if (a.Weapon && Weapon != null) m *= Progress.WeaponDamageMul(Weapon.Def);
            return m;
        }

        protected override void OnTick(float dt)
        {
            if (medkit && Alive && Hp < MaxHp * 0.25f)
            {
                medkit = false;
                Hp = Mathf.Min(MaxHp, Hp + MaxHp * 0.5f);
                BrawlerHud.I?.Status("MEDKIT USED", Palette.Gold);
                Sfx.Ping();
            }
            if (Alive && Progress.RegenPerSecond > 0f && Time.time - lastHurtAt > 4f && Hp < MaxHp) Hp = Mathf.Min(MaxHp, Hp + Progress.RegenPerSecond * dt);
            if (TrainingMode && Alive && !(Sm.Current is ChargeState)) Fury = Mathf.Min(100f, Fury + 4f * dt);
            if (ComboCount > 0 && Time.time - lastHitAt > 2f) ComboCount = 0;

            if (Weapon == null && Alive && Sm.Current is LocoState)
            {
                var pk = WeaponPickup.Near(Pos);
                if (pk != null)
                {
                    Equip(pk.Item);
                    Destroy(pk.gameObject);
                }
            }
        }

        // ---- feedback hooks ----

        public override void OnHitLanded(Fighter target, HitInfo h, HitResult r)
        {
            if (r == HitResult.Hit)
            {
                ComboCount++;
                if (ComboCount > BestCombo) BestCombo = ComboCount;
                lastHitAt = Time.time;
                Fury = Mathf.Min(100f, Fury + 8f * Progress.FuryMul * furyBoost);
                GameInput.Rumble(0.2f, h.Heavy ? 0.7f : 0.3f, h.Heavy ? 0.15f : 0.07f);
                BrawlerHud.I?.Combo(ComboCount);
                if (!target.Alive) BrawlerHud.I?.Status("KO", Palette.Ember);
            }
            else if (r == HitResult.Blocked)
            {
                BrawlerHud.I?.Status("BLOCKED", Palette.Ash);
            }
        }

        public override void OnParried(HitInfo h)
        {
            Fury = Mathf.Min(100f, Fury + 15f * Progress.FuryMul * furyBoost);
            GameInput.Rumble(0.4f, 0.4f, 0.12f);
            BrawlerHud.I?.Status("PERFECT BLOCK", Palette.Gold);
        }

        public override void OnDodged(HitInfo h)
        {
            if (Sm.Current is DodgeState d && !d.SlowMoUsed)
            {
                d.SlowMoUsed = true;
                TimeFx.SlowMo(0.3f, 0.5f);
                BrawlerHud.I?.Status("NEAR MISS", Palette.Wraith);
            }
        }

        public override void OnDamaged(HitInfo h)
        {
            ComboCount = 0;
            lastHurtAt = Time.time;
            DamageTaken += Mathf.RoundToInt(h.Damage);
            Fury = Mathf.Min(100f, Fury + 3f * Progress.FuryMul * furyBoost);
            SideCamera.Shake(0.35f);
            GameInput.Rumble(0.6f, 0.9f, 0.2f);
            BrawlerHud.I?.HurtFlash();
            Sfx.Hurt();
        }

        public override void OnDied()
        {
            BrawlerHud.I?.Status("YOU WERE TAKEN", Palette.Blood);
            GameDirector.I?.OnPlayerDied();
        }

        // ---- states ----

        // Walking, idle breathing, and the gateway to every action.
        class LocoState : FState
        {
            float phase;
            PlayerFighter P => (PlayerFighter)F;

            public override void Tick(float dt)
            {
                var f = GameInput.F;
                Vector2 m = f.Move;
                float speed01 = Mathf.Clamp01(m.magnitude);
                F.Walk(m, 4.2f, dt);
                if (Mathf.Abs(m.x) > 0.2f) F.Face(m.x);
                phase += dt * 11f * speed01;
                Poses.Locomotion(F.Cur, phase, speed01, Time.time);

                if (f.BlockHeld) { F.Sm.Change(new BlockState()); return; }

                if (f.Drop && P.Weapon != null) { P.DropWeapon(true); }

                if (P.Peek(out var act))
                {
                    switch (act)
                    {
                        case Act.Light:
                            if (P.Weapon != null && P.Weapon.Def.Kind == WeaponKind.Gun)
                            {
                                if (Time.time < P.gunReadyAt) break; // keep it buffered until the gun is ready
                                P.Consume();
                                F.Sm.Change(new ShootState());
                                return;
                            }
                            goto case Act.Kick;
                        case Act.Heavy:
                        case Act.Kick:
                            P.Consume();
                            var first = P.StartAttack(act);
                            if (first != null) F.Sm.Change(new AttackState(first));
                            return;
                        case Act.Dodge:
                            if (Time.time >= P.dodgeReadyAt)
                            {
                                P.Consume();
                                F.Sm.Change(new DodgeState());
                                return;
                            }
                            break;
                        case Act.Grab:
                            P.Consume();
                            var floor = WeaponPickup.Near(F.Pos);
                            if (floor != null)
                            {
                                var held = P.Weapon;
                                P.Equip(floor.Item);
                                Destroy(floor.gameObject);
                                if (held != null && held.Left > 0) WeaponPickup.Spawn(held, F.Pos + new Vector3(F.Dir * 0.5f, 0f, 0f), 0.8f);
                                return;
                            }
                            var target = P.FindGrabTarget();
                            F.Sm.Change(target != null ? new GrabState(target) : new WhiffState());
                            return;
                        case Act.Special:
                            if (P.Fury >= SpecialCost)
                            {
                                P.Consume();
                                F.Sm.Change(new ChargeState());
                                return;
                            }
                            P.Consume();
                            BrawlerHud.I?.Status("NEED FURY", Palette.Ash);
                            break;
                    }
                }
            }
        }

        class AttackState : FState
        {
            readonly AttackData a;
            readonly HashSet<Fighter> hit = new();
            bool connected, whooshed;
            float hitTime;
            PlayerFighter P => (PlayerFighter)F;

            public AttackState(AttackData a) { this.a = a; }

            public override void Enter()
            {
                var m = GameInput.F.Move;
                if (Mathf.Abs(m.x) > 0.3f) F.Face(m.x);
                else
                {
                    var n = F.NearestEnemy(2f);
                    if (n != null) F.Face(n.Pos.x - F.Pos.x);
                }
            }

            public override void Tick(float dt)
            {
                float end = a.Startup + a.Active;

                if (T < end)
                {
                    // Lunge forward, and drift into the enemy's lane so swings connect.
                    F.transform.position += new Vector3(F.Dir * (a.Lunge / end) * dt, 0f, 0f);
                    var n = F.NearestEnemy(2.2f, 1.1f);
                    if (n != null)
                    {
                        float dz = Mathf.Clamp(n.Pos.z - F.Pos.z, -1f, 1f);
                        F.transform.position += new Vector3(0f, 0f, dz * 3f * dt);
                    }
                    F.transform.position = Fighter.ClampToArena(F.transform.position);
                }

                if (!whooshed && T >= a.Startup)
                {
                    whooshed = true;
                    Sfx.Whoosh(a.Heavy);
                }

                if (T >= a.Startup && T < end)
                {
                    if (Combat.Strike(F, a, hit) > 0 && !connected)
                    {
                        connected = true;
                        hitTime = T;
                        if (a.Weapon) P.SpendWeapon();
                    }
                }

                a.Evaluate(T, F.Cur);

                // Chain into the next move: quickly after a hit, later if the swing whiffed.
                float cancelAt = connected ? Mathf.Max(hitTime + 0.03f, a.Startup + a.Active * 0.5f) : end + a.Recovery * 0.35f;
                if (T >= cancelAt && P.Peek(out var act))
                {
                    var next = Attacks.Next(a, act);
                    if (next != null)
                    {
                        P.Consume();
                        F.Sm.Change(new AttackState(next));
                        return;
                    }
                }

                // Dodge-cancel out of recovery.
                if (T >= end && P.Peek(out var d) && d == Act.Dodge && Time.time >= P.dodgeReadyAt)
                {
                    P.Consume();
                    F.Sm.Change(new DodgeState());
                    return;
                }

                if (T >= a.Total) F.EnterNeutral();
            }
        }

        // Fires one round. Aim assist snaps the bullet to the depth lane of the nearest enemy in front.
        class ShootState : FState
        {
            static readonly Pose Aim = Pose.Make(10, 0, 92, 0, 65, 105, 18, -10, -26, -12, 0.1f, -0.05f);
            static readonly Pose Recoil = Pose.Make(6, 0, 105, 8, 65, 105, 18, -10, -26, -12, 0.04f, -0.05f);
            bool fired;
            PlayerFighter P => (PlayerFighter)F;

            public override void Enter()
            {
                var m = GameInput.F.Move;
                if (Mathf.Abs(m.x) > 0.3f) F.Face(m.x);
                else
                {
                    var n = F.NearestEnemy(7f, 1.4f);
                    if (n != null) F.Face(n.Pos.x - F.Pos.x);
                }
            }

            public override void Tick(float dt)
            {
                var def = P.Weapon != null ? P.Weapon.Def : null;
                if (def == null) { F.EnterNeutral(); return; }

                if (!fired && T >= 0.08f)
                {
                    fired = true;
                    float lane = F.Pos.z;
                    Fighter best = null;
                    float bestD = float.MaxValue;
                    foreach (var o in All)
                    {
                        if (o.Team == F.Team || !o.Alive || o.Downed) continue;
                        float fwd = (o.Pos.x - F.Pos.x) * F.Dir;
                        float dz = Mathf.Abs(o.Pos.z - F.Pos.z);
                        if (fwd < 0.3f || dz > 1.0f) continue;
                        float d = fwd + dz * 2f;
                        if (d < bestD) { bestD = d; best = o; }
                    }
                    if (best != null) lane = best.Pos.z;

                    for (int pel = 0; pel < def.Pellets; pel++)
                    {
                        float offset = def.Pellets == 1 ? 0f : (pel - (def.Pellets - 1) * 0.5f) * 0.6f;
                        Projectile.Fire(F, F.Pos.x + F.Dir * 0.85f, Mathf.Clamp(lane + offset, Arena.ZMin, Arena.ZMax), F.Pos.y + 1.28f, F.Dir, def.Damage * Progress.GunMul * Progress.WeaponDamageMul(def), def.BulletSpeed, def.Impact, def.Tracer);
                    }
                    Sfx.Shot();
                    SideCamera.Shake(0.1f);
                    GameInput.Rumble(0.1f, 0.4f, 0.06f);
                    P.gunReadyAt = Time.time + def.Cooldown * Progress.CooldownMul;
                    P.SpendWeapon();
                }

                if (T < 0.08f) Pose.Lerp(Poses.Stance, Aim, Poses.EaseOut(T / 0.08f), F.Cur);
                else Pose.Lerp(Recoil, Aim, Poses.Smooth((T - 0.08f) / 0.2f), F.Cur);

                if (T >= 0.2f && P.Peek(out var act) && act == Act.Light && Time.time >= P.gunReadyAt && P.Weapon != null)
                {
                    P.Consume();
                    F.Sm.Change(new ShootState());
                    return;
                }
                if (T >= 0.32f) F.EnterNeutral();
            }
        }

        class BlockState : FState
        {
            PlayerFighter P => (PlayerFighter)F;

            public override void Tick(float dt)
            {
                var f = GameInput.F;
                F.Walk(f.Move * 0.3f, 4.2f, dt);
                Pose.Lerp(Poses.Stance, Poses.Block, Poses.EaseOut(T / 0.06f), F.Cur);

                if (P.Peek(out var act) && act == Act.Dodge && Time.time >= P.dodgeReadyAt)
                {
                    P.Consume();
                    F.Sm.Change(new DodgeState());
                    return;
                }
                if (!f.BlockHeld) F.EnterNeutral();
            }
        }

        class DodgeState : FState
        {
            const float Dur = 0.5f;
            Vector2 dir;
            float sign;
            public bool SlowMoUsed;
            PlayerFighter P => (PlayerFighter)F;

            public override void Enter()
            {
                var m = GameInput.F.Move;
                if (m.sqrMagnitude < 0.04f) m = new Vector2(-F.Dir, 0f); // no input: back-step
                dir = m.normalized;
                bool forward = Mathf.Abs(dir.x) < 0.2f || Mathf.Sign(dir.x) == F.Dir;
                sign = forward ? -1f : 1f; // a forward roll turns head-first toward the enemy (negative roll)
                P.dodgeReadyAt = Time.time + 0.45f;
                Sfx.Roll();
                Fx.I.Burst(new Vector3(F.Pos.x, 0.1f, F.Pos.z), Palette.Dust, 5, 2.5f, 0.18f, false);
            }

            public override void Tick(float dt)
            {
                float k = Mathf.Clamp01(T / Dur);
                float speed = Mathf.Lerp(7.5f, 1f, k);
                F.Walk(new Vector2(dir.x * speed / 4.2f, dir.y * speed / 4.2f), 4.2f, dt);

                Pose.Lerp(Poses.Stance, Poses.DodgeTuck, Poses.EaseOut(Mathf.Min(1f, T / 0.08f)), F.Cur);
                if (k > 0.8f) Pose.Lerp(Poses.DodgeTuck, Poses.Stance, (k - 0.8f) / 0.2f, F.Cur);
                F.Cur.Roll = sign * 360f * Poses.Smooth(k); // ends at 360, which looks identical to 0

                if (T >= Dur) F.EnterNeutral();
            }
        }

        class WhiffState : FState
        {
            public override void Tick(float dt)
            {
                Pose.Lerp(Poses.Stance, Poses.Whiff, Poses.Smooth(Mathf.Sin(Mathf.Clamp01(T / 0.35f) * Mathf.PI)), F.Cur);
                if (T >= 0.35f) F.EnterNeutral();
            }
        }

        // Holding an enemy: Light = knee strike, Heavy / Grab = throw.
        class GrabState : FState
        {
            readonly Fighter target;
            int knees;
            float kneeT = -1f;
            PlayerFighter P => (PlayerFighter)F;

            public GrabState(Fighter target) { this.target = target; }

            public override void Enter()
            {
                F.Face(target.Pos.x - F.Pos.x);
                target.Sm.Change(new HeldState(F));
                Sfx.Ping();
            }

            public override void Tick(float dt)
            {
                if (target == null || !target.Alive || !(target.Sm.Current is HeldState))
                {
                    F.EnterNeutral();
                    return;
                }

                if (kneeT >= 0f)
                {
                    kneeT += dt;
                    Pose.Lerp(Poses.GrabHold, Poses.GrabKnee, Mathf.Sin(Mathf.Clamp01(kneeT / 0.22f) * Mathf.PI), F.Cur);
                    if (kneeT >= 0.22f) kneeT = -1f;
                }
                else
                {
                    Pose.Lerp(Poses.Stance, Poses.GrabHold, Poses.EaseOut(T / 0.1f), F.Cur);
                }

                if (P.Peek(out var act))
                {
                    if ((act == Act.Light || act == Act.Kick) && kneeT < 0f && knees < 3)
                    {
                        P.Consume();
                        knees++;
                        kneeT = 0f;
                        Combat.Apply(F, target, new HitInfo
                        {
                            Attacker = F, Damage = 7f * F.DamageScale, Stagger = Stagger.Flinch,
                            Knock = Vector3.zero, Hitstop = 0.06f, Shake = 0.12f,
                            Point = new Vector3(target.Pos.x, target.Pos.y + 1f, -0.4f)
                        });
                        if (!target.Alive) { F.EnterNeutral(); return; }
                    }
                    else if (act == Act.Heavy || act == Act.Grab)
                    {
                        P.Consume();
                        Throw();
                        return;
                    }
                }

                if (T > 2.4f) Throw();
            }

            void Throw()
            {
                float m = GameInput.F.Move.x;
                float dir = Mathf.Abs(m) > 0.3f ? Mathf.Sign(m) : F.Dir;
                F.Face(dir);
                target.Sm.Change(new ThrownState(F, new Vector3(dir * 9f, 4.5f, 0f)));
                F.Sm.Change(new ThrowState());
            }

            public override void Exit()
            {
                if (target != null && target.Alive && target.Sm.Current is HeldState) target.Recover();
            }
        }

        class ThrowState : FState
        {
            public override void Tick(float dt)
            {
                float k = T / 0.35f;
                Pose.Lerp(Poses.ThrowWind, Poses.ThrowStrike, Poses.EaseOut(k * 3f), F.Cur);
                if (T >= 0.35f) F.EnterNeutral();
            }
        }

        // Hold to charge, release to unleash a shockwave. Taking a hit interrupts it.
        class ChargeState : FState
        {
            PlayerFighter P => (PlayerFighter)F;

            public override void Enter()
            {
                Sfx.Charge();
                SideCamera.Punch(0.15f);
            }

            public override void Tick(float dt)
            {
                float charge = Mathf.Min(T, MaxCharge);
                Pose.Lerp(Poses.Stance, Poses.Charge, Poses.EaseOut(T / 0.15f), F.Cur);
                F.Cur.RootX += Mathf.Sin(Time.time * 40f) * 0.01f * charge;
                F.Puppet.Hold(Palette.Ember, 0.25f + 0.4f * Mathf.Abs(Mathf.Sin(Time.time * 12f)) * (charge / MaxCharge));
                if (Random.value < 0.4f)
                    Fx.I.Burst(F.Pos + new Vector3(Random.Range(-0.5f, 0.5f), 0.2f, 0f), Palette.Gold, 1, 1.5f, 0.12f, false);
                SideCamera.Punch(0.15f + 0.3f * charge / MaxCharge);

                if (!GameInput.F.SpecialHeld)
                {
                    if (charge < 0.3f) { F.EnterNeutral(); return; }
                    F.Sm.Change(new SpecialState(charge / MaxCharge));
                }
            }
        }

        class SpecialState : FState
        {
            readonly float power;
            bool fired;
            PlayerFighter P => (PlayerFighter)F;

            public SpecialState(float power) { this.power = power; }

            public override void Enter() { P.Fury -= SpecialCost; }

            public override void Tick(float dt)
            {
                if (!fired && T >= 0.12f)
                {
                    fired = true;
                    float radius = Mathf.Lerp(2.2f, 3.4f, power);
                    Fx.I.Shockwave(F.Pos, Palette.Ember, radius);
                    Fx.I.Burst(F.Pos + new Vector3(0f, 0.3f, 0f), Palette.Gold, 24, 7f, 0.2f);
                    Sfx.Boom();
                    SideCamera.Shake(0.6f);
                    SideCamera.Punch(1f);
                    GameInput.Rumble(0.8f, 1f, 0.35f);
                    TimeFx.Hitstop(0.1f);
                    Combat.Burst(F, radius, new HitInfo
                    {
                        Attacker = F,
                        Damage = Mathf.Lerp(22f, 55f, power) * F.DamageScale,
                        Stagger = Stagger.Launch,
                        Knock = new Vector3(5f, 0f, 0f),
                        Hitstop = 0.12f, Shake = 0.4f, Heavy = true, Finisher = power > 0.7f, Unblockable = true
                    });
                }

                float k = Mathf.Clamp01(T / 0.6f);
                if (T < 0.12f) Pose.Lerp(Poses.SpecialWind, Poses.SpecialStrike, Poses.EaseOut(T / 0.12f), F.Cur);
                else Pose.Lerp(Poses.SpecialStrike, Poses.Stance, Poses.Smooth((T - 0.25f) / 0.35f), F.Cur);
                F.Puppet.Hold(Palette.Gold, 0.5f * (1f - k));

                if (T >= 0.6f) F.EnterNeutral();
            }
        }

        // ---- helpers ----

        Fighter FindGrabTarget()
        {
            Fighter best = null;
            float bestD = float.MaxValue;
            foreach (var f in All)
            {
                if (f == this || f.Team == Team || !f.CanBeGrabbed) continue;
                float forward = (f.Pos.x - Pos.x) * Dir;
                if (forward < -0.2f || forward > 1.2f || Mathf.Abs(f.Pos.z - Pos.z) > 0.7f) continue;
                float d = Mathf.Abs(forward) + Mathf.Abs(f.Pos.z - Pos.z);
                if (d < bestD) { bestD = d; best = f; }
            }
            return best;
        }
    }
}
