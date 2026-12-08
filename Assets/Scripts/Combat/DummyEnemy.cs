using System.Collections.Generic;
using UnityEngine;

namespace Taken
{
    public enum DummyMode { Passive, Aggressive, Blocker }

    // Training enemy for M1: lets you test combos, block, parry, dodge, grab and throw.
    // Real enemy AI (thugs, gunmen, animals, aliens) arrives in milestone 2.
    // Red flash = blockable swing. Yellow flash = unblockable smash: dodge it.
    public class DummyEnemy : Fighter
    {
        public static DummyMode Mode = DummyMode.Aggressive;

        public static void CycleMode() { Mode = (DummyMode)(((int)Mode + 1) % 3); }

        float nextAttackAt;
        int attackCount;

        public override bool IsBlocking => Mode == DummyMode.Blocker && Sm.Current is IdleState;
        public override bool IsAttacking => Sm.Current is TelegraphState || Sm.Current is StrikeState;

        public static DummyEnemy Create(Vector3 at, int index)
        {
            var go = new GameObject("Thug " + index);
            go.transform.position = at;
            var e = go.AddComponent<DummyEnemy>();
            e.Team = 1;
            e.MaxHp = 90f;
            e.FacingRight = false;
            e.nextAttackAt = Time.time + 1.5f + index * 0.7f;
            e.Build(new Color(0.65f, 0.5f, 0.4f), new Color(0.3f, 0.12f, 0.12f), new Color(0.14f, 0.14f, 0.16f), new Color(0.35f, 0.35f, 0.4f));
            return e;
        }

        public override void EnterNeutral() { Sm.Change(new IdleState()); }

        public override void OnDied()
        {
            TrainingArena.I?.RespawnSoon(this);
        }

        // ---- states ----

        public class IdleState : FState
        {
            DummyEnemy D => (DummyEnemy)F;

            public override void Tick(float dt)
            {
                Poses.Locomotion(F.Cur, 0f, 0f, Time.time + F.GetInstanceID() * 0.1f);
                if (Mode == DummyMode.Blocker) Pose.Lerp(F.Cur, Poses.Block, 1f, F.Cur);

                var player = TrainingArena.I != null ? TrainingArena.I.Player : null;
                if (player == null || !player.Alive || Mode == DummyMode.Passive)
                {
                    if (player != null) F.Face(player.Pos.x - F.Pos.x);
                    return;
                }

                F.Face(player.Pos.x - F.Pos.x);
                if (Mode == DummyMode.Blocker) return;

                float dx = player.Pos.x - F.Pos.x;
                float dz = player.Pos.z - F.Pos.z;
                bool inRange = Mathf.Abs(dx) < 1.15f && Mathf.Abs(dz) < 0.5f;

                if (!inRange)
                {
                    var dir = new Vector2(Mathf.Abs(dx) > 1.0f ? Mathf.Sign(dx) : 0f, Mathf.Abs(dz) > 0.3f ? Mathf.Sign(dz) : 0f);
                    F.Walk(dir, 2.0f, dt);
                    Poses.Locomotion(F.Cur, Time.time * 8f, 0.6f, Time.time);
                }
                else if (Time.time >= D.nextAttackAt && !player.Downed && Combat.TryToken(F))
                {
                    D.attackCount++;
                    F.Sm.Change(new TelegraphState(D.attackCount % 3 == 0));
                }
            }
        }

        // Wind-up with a colour warning so the player can read it.
        public class TelegraphState : FState
        {
            readonly bool unblockable;
            readonly float dur;

            public TelegraphState(bool unblockable)
            {
                this.unblockable = unblockable;
                dur = unblockable ? 0.85f : 0.55f;
            }

            public override void Enter() { Sfx.Ping(); }

            public override void Tick(float dt)
            {
                var atk = unblockable ? Attacks.EnemySmash : Attacks.EnemySwing;
                Pose.Lerp(Poses.Stance, atk.Wind, Poses.EaseOut(T / dur), F.Cur);
                float blink = 0.5f + 0.5f * Mathf.Sin(T * 28f);
                F.Puppet.Hold(unblockable ? Palette.Gold : Palette.Blood, 0.35f + 0.4f * blink);

                var player = TrainingArena.I != null ? TrainingArena.I.Player : null;
                if (player != null) F.Face(player.Pos.x - F.Pos.x);

                if (T >= dur) F.Sm.Change(new StrikeState(atk));
            }
        }

        public class StrikeState : FState
        {
            readonly AttackData a;
            readonly HashSet<Fighter> hit = new();

            public StrikeState(AttackData a) { this.a = a; }

            public override void Tick(float dt)
            {
                float end = a.Startup + a.Active;
                if (T < end)
                {
                    F.transform.position = Fighter.ClampToArena(F.transform.position + new Vector3(F.Dir * (a.Lunge / end) * dt, 0f, 0f));
                    if (T >= a.Startup) Combat.Strike(F, a, hit);
                }
                a.Evaluate(T, F.Cur);

                if (T >= a.Total)
                {
                    ((DummyEnemy)F).nextAttackAt = Time.time + Random.Range(1.0f, 2.2f);
                    F.EnterNeutral();
                }
            }
        }
    }
}
