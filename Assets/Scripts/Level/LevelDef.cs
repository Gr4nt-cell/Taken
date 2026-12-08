using System.Collections.Generic;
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
        public bool Stream;      // set-piece survival wave: a long trickle of enemies from both sides
    }

    public class PickupDef
    {
        public float X;
        public WeaponDef Weapon;
        public PickupDef(float x, WeaponDef w) { X = x; Weapon = w; }
    }

    // One level: a long stretch of the tier's environment, 3 to 5 locked waves (or a set-piece), and a boss.
    // Data only; LevelFactory generates levels 1-30 from the tier tables so they can be validated as a set.
    public class LevelDef
    {
        public int Index = 1;
        public string Name, Tier;
        public TierDef TierInfo;
        public float StartX = -8f;
        public WaveDef[] Waves;
        public float BossLockX;
        public BossDef Boss;
        public PickupDef[] Pickups;
        public bool SetPiece;

        // Star goals (one star each): finish under par, take little damage, land a long combo.
        public float ParSeconds = 210f;
        public int DamageBudget = 90;
        public int ComboGoal = 8;
    }

    public static class Levels
    {
        public const int Max = 30;   // authored so far; the full tower arrives in milestone 5

        static readonly Dictionary<int, LevelDef> cache = new();

        public static LevelDef Get(int index)
        {
            index = Mathf.Clamp(index, 1, Max);
            if (!cache.TryGetValue(index, out var def)) cache[index] = def = LevelFactory.Make(index);
            return def;
        }

        public static LevelDef Street => Get(1);
    }
}
