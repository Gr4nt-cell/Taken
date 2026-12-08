using System.Collections.Generic;
using UnityEngine;

namespace Taken
{
    public class SpawnDef
    {
        public EnemyDef Def;
        public float Delay;     // seconds after the wave starts
        public int Side = 1;    // -1 enters from the left edge, +1 from the right
        public EliteMod Elite;  // elite modifiers carried by this enemy (levels 31 and up)

        public SpawnDef(EnemyDef def, float delay, int side, EliteMod elite = EliteMod.None) { Def = def; Delay = delay; Side = side; Elite = elite; }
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
        public int Index = 1;       // identity: 1 to 300, 1001 to 1030 bonus gauntlets, 2000 daily, 3000 endless
        public int Level = 1;       // the tower level whose difficulty this level uses (equals Index for ordinary levels)
        public string Name, Tier;
        public TierDef TierInfo;
        public float StartX = -8f;
        public WaveDef[] Waves;
        public float BossLockX;
        public BossDef Boss;
        public PickupDef[] Pickups;
        public bool SetPiece;
        public bool Bonus, Endless, Daily;
        public EliteMod ForceMod;           // daily challenge modifier applied to every enemy
        public string Note;                 // one line shown on the banner (daily modifier, bonus rules)
        public HazardKind Hazard;           // what the floor does here
        public float HazardEvery;           // seconds between new floor hazards during a wave (0 = none)
        public int HazardCap;

        // Star goals (one star each): finish under par, take little damage, land a long combo.
        public float ParSeconds = 210f;
        public int DamageBudget = 90;
        public int ComboGoal = 8;
    }

    public static class Levels
    {
        public const int Max = 300;
        public const int BonusBase = 1000, DailyId = 2000, EndlessId = 3000;

        static readonly Dictionary<int, LevelDef> cache = new();

        public static bool IsBonus(int index) => index > BonusBase && index <= BonusBase + Tiers.Count;
        public static int BonusId(int tier) => BonusBase + tier;   // tier is 1-based

        public static LevelDef Get(int index)
        {
            if (index == DailyId) return Daily();
            if (index == EndlessId) return LevelFactory.Endless();
            if (IsBonus(index))
            {
                if (!cache.TryGetValue(index, out var b)) cache[index] = b = LevelFactory.MakeBonus(index - BonusBase);
                return b;
            }
            index = Mathf.Clamp(index, 1, Max);
            if (!cache.TryGetValue(index, out var def)) cache[index] = def = LevelFactory.Make(index);
            return def;
        }

        // The daily challenge: same for everyone on the same date (UTC), a different level and modifier each day.
        static LevelDef daily;
        static int dailySeed = -1;
        public static int TodaySeed => (int)(System.DateTime.UtcNow.Date - new System.DateTime(2024, 1, 1)).TotalDays;   // days since 2024-01-01, UTC
        public static LevelDef Daily()
        {
            int seed = TodaySeed;
            if (daily == null || dailySeed != seed) { daily = LevelFactory.MakeDaily(seed); dailySeed = seed; }
            return daily;
        }

        public static LevelDef Street => Get(1);
    }
}
