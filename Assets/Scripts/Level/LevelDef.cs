using UnityEngine;

namespace Taken
{
    public class SpawnDef
    {
        public EnemyDef Def;
        public float Delay;     // seconds after the wave starts
        public int Side = 1;    // -1 enters from the left edge, +1 from the right

        public SpawnDef(EnemyDef def, float delay, int side) { Def = def; Delay = delay; Side = side; }
    }

    public class WaveDef
    {
        public float LockX;      // the camera and arena lock here when the player arrives
        public SpawnDef[] Spawns;
    }

    public class PickupDef
    {
        public float X;
        public WeaponDef Weapon;
        public PickupDef(float x, WeaponDef w) { X = x; Weapon = w; }
    }

    // One level: a long street, a few locked waves, and a boss. Data only. Levels are authored in code for now
    // and move to ScriptableObjects with the editor tools in a later milestone.
    public class LevelDef
    {
        public int Index = 1;
        public string Name, Tier;
        public float StartX = -8f;
        public WaveDef[] Waves;
        public float BossLockX;
        public BossDef Boss;
        public PickupDef[] Pickups;

        // Star goals (one star each): finish under par, take little damage, land a long combo.
        public float ParSeconds = 210f;
        public int DamageBudget = 90;
        public int ComboGoal = 8;
    }

    public static class Levels
    {
        public static readonly LevelDef Street;

        static SpawnDef S(EnemyDef d, float delay, int side) => new SpawnDef(d, delay, side);

        static Levels()
        {
            // Level 1 deliberately shows every enemy type once so milestone 2 can be tested end to end.
            // The shipped tower introduces one new type at a time across levels 1-30.
            Street = new LevelDef
            {
                Index = 1, Name = "THE STREET", Tier = "TIER 1: THE STREET CREW",
                StartX = -8f,
                Waves = new[]
                {
                    new WaveDef { LockX = 10f, Spawns = new[] { S(Enemies.Thug, 0f, 1), S(Enemies.Thug, 1.5f, -1) } },
                    new WaveDef { LockX = 28f, Spawns = new[] { S(Enemies.Thug, 0f, 1), S(Enemies.Thug, 0.5f, -1), S(Enemies.Knife, 3f, 1) } },
                    new WaveDef { LockX = 46f, Spawns = new[] { S(Enemies.Gunman, 0f, 1), S(Enemies.Thug, 1f, -1), S(Enemies.Thug, 3f, 1) } },
                    new WaveDef { LockX = 64f, Spawns = new[] { S(Enemies.Bruiser, 0f, 1), S(Enemies.Knife, 4f, -1), S(Enemies.Gunman, 6f, 1) } }
                },
                BossLockX = 82f,
                Boss = Bosses.Doorman,
                Pickups = new[]
                {
                    new PickupDef(2f, Weapons.Pipe),
                    new PickupDef(24f, Weapons.Bat),
                    new PickupDef(60f, Weapons.Knife)
                }
            };
        }
    }
}
