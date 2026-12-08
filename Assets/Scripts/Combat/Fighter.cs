using System.Collections.Generic;
using UnityEngine;

namespace Taken
{
    // Shared base for the player and enemies: health, guard, movement, hit reception and the
    // reaction states (hurt, airborne, knockdown, get-up, held, thrown, dead).
    public abstract class Fighter : MonoBehaviour
    {
        public static readonly List<Fighter> All = new();

        public int Team;
        public float MaxHp = 100f;
        public float Hp;
        public float Guard = MaxGuard;
        public const float MaxGuard = 100f;
        public float Radius = 0.35f;
        public float DamageScale = 1f;
        public bool FacingRight = true;
        public Vector3 Vel;
        public Puppet Puppet;
        public readonly Pose Cur = new();
        public StateMachine Sm;

        Transform shadow;

        public Vector3 Pos => transform.position;
        public bool Alive => Hp > 0f;
        public float Dir => FacingRight ? 1f : -1f;
        public bool Downed => Sm.Current is KnockdownState || Sm.Current is GetUpState || Sm.Current is DeadState;
        public float Height => Downed ? 0.5f : 1.85f;

        public virtual bool IsBlocking => false;
        public virtual float BlockAge => 99f;
        public virtual bool Invulnerable => false;
        public virtual bool IsAttacking => false;
        public virtual bool IsGrabbing => false;

        // Lets armored enemies and bosses soak or shrug off a hit. Return true to suppress the hit reaction
        // (damage still applies). May edit the hit, for example to turn a flinch into a stagger when poise breaks.
        public virtual bool ModifyIncoming(ref HitInfo h) => false;
        public virtual bool CanBeGrabbed =>
            Alive && !Downed && !(Sm.Current is HeldState) && !(Sm.Current is ThrownState) && !(Sm.Current is AirState);

        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        protected void Build(Color skin, Color cloth, Color pants, Color accent)
        {
            Puppet = Puppet.Create(transform, skin, cloth, pants, accent);
            Sm = new StateMachine(this);
            Hp = MaxHp;
            Guard = MaxGuard;
            Cur.CopyFrom(Poses.Stance);

            var blob = Art.Make("Shadow", Art.Circle, new Color(0f, 0f, 0f, 0.5f), 1.1f, 2, null);
            blob.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            shadow = blob.transform;

            EnterNeutral();
        }

        public abstract void EnterNeutral();

        // ---- per-frame ----

        void Update()
        {
            float dt = Time.deltaTime;
            OnFrameInput();
            if (dt > 0f)
            {
                if (!IsBlocking) Guard = Mathf.Min(MaxGuard, Guard + 18f * dt);
                OnTick(dt);
                Sm.Tick(dt);
            }
            Puppet.Face(FacingRight);
            Puppet.Apply(Cur);
        }

        void LateUpdate()
        {
            if (shadow == null) return;
            float h = Mathf.Max(0f, Pos.y);
            shadow.position = new Vector3(Pos.x, 0.03f, Pos.z);
            float s = 1.1f / (1f + h * 0.6f);
            shadow.localScale = new Vector3(s, s, 1f);
        }

        void OnDestroy()
        {
            if (shadow != null) Destroy(shadow.gameObject);
        }

        protected virtual void OnFrameInput() { }
        protected virtual void OnTick(float dt) { }
        public virtual void OnHitLanded(Fighter target, HitInfo h, HitResult r) { }
        public virtual float IncomingMul => 1f;                 // the player's armor lives here
        public virtual float AttackMul(AttackData a) => 1f;     // skills and weapon upgrades
        public virtual void OnDodged(HitInfo h) { }
        public virtual void OnDamaged(HitInfo h) { }
        public virtual void OnParried(HitInfo h) { }
        public virtual void OnDied() { }

        // ---- movement helpers ----

        public void Face(float dx)
        {
            if (dx > 0.01f) FacingRight = true;
            else if (dx < -0.01f) FacingRight = false;
        }

        public void Walk(Vector2 dir, float speed, float dt)
        {
            Vector3 p = transform.position;
            p.x += dir.x * speed * dt;
            p.z += dir.y * speed * 0.65f * dt;
            transform.position = ClampToArena(p);
        }

        public static Vector3 ClampToArena(Vector3 p)
        {
            p.x = Mathf.Clamp(p.x, Arena.XMin, Arena.XMax);
            p.z = Mathf.Clamp(p.z, Arena.ZMin, Arena.ZMax);
            return p;
        }

        // Applies knockback/launch velocity with gravity and ground friction. True on the frame it lands.
        public bool Integrate(float dt)
        {
            Vector3 p = transform.position + Vel * dt;
            bool landed = false;
            if (p.y <= 0f)
            {
                landed = Vel.y < -0.5f;
                p.y = 0f;
                Vel.y = 0f;
            }
            else
            {
                Vel.y -= 24f * dt;
            }

            if (p.y <= 0.001f)
            {
                float f = Mathf.Exp(-9f * dt);
                Vel.x *= f;
                Vel.z *= f;
            }

            transform.position = ClampToArena(p);
            return landed;
        }

        public Fighter NearestEnemy(float maxDx, float maxDz = 1.3f)
        {
            Fighter best = null;
            float bestD = float.MaxValue;
            foreach (var f in All)
            {
                if (f == this || f.Team == Team || !f.Alive || f.Downed) continue;
                float dx = Mathf.Abs(f.Pos.x - Pos.x);
                float dz = Mathf.Abs(f.Pos.z - Pos.z);
                if (dx > maxDx || dz > maxDz) continue;
                float d = dx + dz;
                if (d < bestD) { bestD = d; best = f; }
            }
            return best;
        }

        public void Revive(Vector3 at)
        {
            Hp = MaxHp;
            Guard = MaxGuard;
            Vel = Vector3.zero;
            transform.position = at;
            EnterNeutral();
        }

        public void Recover()
        {
            if (!Alive) Sm.Change(new DeadState());
            else EnterNeutral();
        }

        public void Staggered(float duration, Vector3 push)
        {
            if (!Alive) return;
            Vel = push;
            Sm.Change(new HurtState(Stagger.Stagger, duration));
        }

        // ---- being hit ----

        public HitResult ReceiveHit(HitInfo h)
        {
            if (!Alive) return HitResult.Ignored;
            if (Invulnerable)
            {
                OnDodged(h);
                return HitResult.Dodged;
            }
            if (Downed) return HitResult.Ignored;

            Vector3 to = h.Attacker != null ? h.Attacker.Pos - Pos : -h.Knock;
            bool attackerInFront = (to.x >= 0f) == FacingRight;
            float away = to.x >= 0f ? -1f : 1f;

            // Held targets just take the damage: they stay in the grab.
            if (Sm.Current is HeldState || h.Chip)
            {
                Hp -= h.Damage * IncomingMul;
                Puppet.Flash(Color.white, 0.12f);
                if (!Alive) Sm.Change(new AirState());
                OnDamaged(h);
                return HitResult.Hit;
            }

            if (IsBlocking && attackerInFront && !h.Unblockable)
            {
                if (BlockAge <= Combat.ParryWindow)
                {
                    Guard = Mathf.Min(MaxGuard, Guard + 10f);
                    Puppet.Flash(Palette.Gold, 0.15f);
                    Vel = new Vector3(away * 1f, 0f, 0f);
                    if (h.Attacker != null && h.Attacker != this)
                        h.Attacker.Staggered(0.8f, new Vector3(-away * 2.5f, 0f, 0f));
                    OnParried(h);
                    return HitResult.Parried;
                }

                Guard -= h.Damage * 2.2f;
                Hp = Mathf.Max(1f, Hp - h.Damage * 0.12f);
                Vel = new Vector3(away * 2.5f, 0f, 0f);
                Puppet.Flash(Palette.Gold, 0.08f);

                if (Guard <= 0f)
                {
                    Guard = 0f;
                    Puppet.Flash(Palette.Blood, 0.25f);
                    Sm.Change(new HurtState(Stagger.Stagger, 0.8f));
                    OnDamaged(h);
                    return HitResult.Hit;
                }
                return HitResult.Blocked;
            }

            // Clean hit.
            bool noReaction = ModifyIncoming(ref h);
            Hp -= h.Damage * IncomingMul;
            if (h.Attacker != null) FacingRight = to.x >= 0f;
            Puppet.Flash(Color.white, 0.12f);

            Stagger s = h.Stagger;
            if (!Alive && s < Stagger.Knockdown) s = Stagger.Knockdown;
            if (noReaction && Alive)
            {
                OnDamaged(h);
                return HitResult.Hit;
            }

            switch (s)
            {
                case Stagger.Flinch:
                    Vel = h.Knock * 0.5f;
                    Sm.Change(new HurtState(Stagger.Flinch, 0.3f));
                    break;
                case Stagger.Stagger:
                    Vel = h.Knock;
                    Sm.Change(new HurtState(Stagger.Stagger, 0.5f));
                    break;
                case Stagger.Launch:
                    Vel = new Vector3(h.Knock.x * 0.6f, 8f, h.Knock.z);
                    Sm.Change(new AirState());
                    break;
                default:
                    Vel = new Vector3(h.Knock.x * 1.2f, 4.5f, 0f);
                    Sm.Change(new AirState());
                    break;
            }

            OnDamaged(h);
            return HitResult.Hit;
        }

        public void TakeDirect(float dmg)
        {
            Hp -= dmg;
            Puppet.Flash(Color.white, 0.1f);
        }
    }

    // ---- shared reaction states ----

    public class HurtState : FState
    {
        readonly Stagger kind;
        readonly float dur;

        public HurtState(Stagger kind, float dur) { this.kind = kind; this.dur = dur; }

        public override void Tick(float dt)
        {
            F.Integrate(dt);
            Pose target = kind == Stagger.Flinch ? Poses.Flinch : Poses.StaggerP;
            float inK = Poses.EaseOut(T / 0.06f);
            float outK = Poses.Smooth((T - dur * 0.7f) / (dur * 0.3f));
            Pose.Lerp(Poses.Stance, target, inK * (1f - outK), F.Cur);
            if (T >= dur) F.Recover();
        }
    }

    // Launched or knocked off the feet: gravity until it lands, then it goes down.
    public class AirState : FState
    {
        public override void Tick(float dt)
        {
            bool landed = F.Integrate(dt);
            Pose.Lerp(Poses.Stance, Poses.Air, Poses.EaseOut(T / 0.12f), F.Cur);
            F.Cur.Roll = Mathf.Lerp(20f, 80f, Mathf.Clamp01(T / 0.6f));
            if (landed || (T > 0.1f && F.Pos.y <= 0.001f))
            {
                if (!F.Alive) F.Sm.Change(new DeadState());
                else F.Sm.Change(new KnockdownState());
            }
        }
    }

    public class KnockdownState : FState
    {
        public override void Enter()
        {
            Sfx.Hurt();
            SideCamera.Shake(0.1f);
            Fx.I.Burst(new Vector3(F.Pos.x, 0.1f, F.Pos.z), Palette.Dust, 6, 2.5f, 0.2f, false);
        }

        public override void Tick(float dt)
        {
            F.Integrate(dt);
            Pose.Lerp(Poses.Air, Poses.Lying, Poses.EaseOut(T / 0.15f), F.Cur);
            if (T >= 1f) F.Sm.Change(new GetUpState());
        }
    }

    public class GetUpState : FState
    {
        const float Dur = 0.5f;

        public override void Tick(float dt)
        {
            Pose.Lerp(Poses.Lying, Poses.Stance, Poses.Smooth(T / Dur), F.Cur);
            if (T >= Dur) F.Recover();
        }
    }

    public class DeadState : FState
    {
        public override void Enter() { F.OnDied(); }

        public override void Tick(float dt)
        {
            F.Integrate(dt);
            Pose.Lerp(Poses.Air, Poses.Lying, Poses.EaseOut(T / 0.15f), F.Cur);
        }
    }

    // Being gripped by another fighter.
    public class HeldState : FState
    {
        readonly Fighter holder;

        public HeldState(Fighter holder) { this.holder = holder; }

        public override void Enter() { F.Vel = Vector3.zero; }

        public override void Tick(float dt)
        {
            if (holder == null || !holder.Alive || !holder.IsGrabbing)
            {
                F.Recover();
                return;
            }
            F.Face(holder.Pos.x - F.Pos.x);
            Vector3 target = holder.Pos + new Vector3(holder.Dir * 0.85f, 0f, 0f);
            F.transform.position = Vector3.Lerp(F.Pos, target, 1f - Mathf.Exp(-22f * dt));
            Pose.Lerp(Poses.Stance, Poses.Held, Poses.EaseOut(T / 0.1f), F.Cur);
            F.Cur.RootX += Mathf.Sin(Time.time * 30f) * 0.01f;
        }
    }

    // Flung through the air: damages anything it hits on the way and lands hard.
    public class ThrownState : FState
    {
        readonly Fighter thrower;
        readonly Vector3 launch;
        readonly HashSet<Fighter> struck = new();

        public ThrownState(Fighter thrower, Vector3 launch)
        {
            this.thrower = thrower;
            this.launch = launch;
        }

        public override void Enter()
        {
            F.Vel = launch;
            Sfx.Throw();
        }

        public override void Tick(float dt)
        {
            bool landed = F.Integrate(dt);

            Pose.Lerp(Poses.Stance, Poses.Air, 1f, F.Cur);
            F.Cur.Roll = Mathf.Sign(launch.x) * -T * 540f;

            foreach (var o in Fighter.All)
            {
                if (o == F || o == thrower || !o.Alive || o.Downed || struck.Contains(o)) continue;
                Vector3 d = o.Pos - F.Pos;
                if (new Vector2(d.x, d.z * 1.5f).magnitude > 0.95f || Mathf.Abs(d.y) > 1.3f) continue;

                struck.Add(o);
                Combat.Apply(thrower, o, new HitInfo
                {
                    Attacker = thrower,
                    Damage = 12f,
                    Stagger = Stagger.Knockdown,
                    Knock = new Vector3(Mathf.Sign(launch.x) * 3f, 0f, 0f),
                    Hitstop = 0.08f,
                    Shake = 0.2f,
                    Heavy = true,
                    Point = new Vector3(o.Pos.x, o.Pos.y + 1.1f, -0.4f)
                });
            }

            if (landed || (T > 0.1f && F.Pos.y <= 0.001f))
            {
                F.TakeDirect(14f);
                SideCamera.Shake(0.3f);
                SideCamera.Punch(0.5f);
                Fx.I.Shockwave(F.Pos, Palette.Ash, 1.4f);
                Sfx.Hit(true, false);
                F.Vel = new Vector3(F.Vel.x * 0.3f, 0f, 0f);
                if (!F.Alive) F.Sm.Change(new DeadState());
                else F.Sm.Change(new KnockdownState());
            }
        }
    }
}
