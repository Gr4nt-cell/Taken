using UnityEngine;

namespace Taken
{
    public enum Difficulty { Easy, Normal, Hard, Nightmare }

    // One place for every difficulty number. Late levels scale smoothly (saturating curves, not straight lines) and then hit a hard cap
    // so levels 200 to 300 stay fair. The tower has four bands:
    //   1 to 30      tutorial and ramp-up, one new thing at a time
    //   31 to 100    mixed enemies and the first elite modifiers
    //   101 to 200   coordinated groups, floor hazards, harder bosses
    //   201 to 300   high density, elites and aliens, strict timing
    // BalanceReport (Editor menu) prints these curves and the expected fight length, so changes can be judged without playing 300 levels.
    public static class Balance
    {
        public static Difficulty Mode = Difficulty.Normal;

        static float ModeHp => Mode == Difficulty.Easy ? 0.8f : Mode == Difficulty.Hard ? 1.3f : Mode == Difficulty.Nightmare ? 1.7f : 1f;
        static float ModeDmg => Mode == Difficulty.Easy ? 0.7f : Mode == Difficulty.Hard ? 1.25f : Mode == Difficulty.Nightmare ? 1.6f : 1f;

        public const float HpCap = 2.6f, DamageCap = 1.9f, SpeedCap = 1.25f;

        // Smooth saturation: rises quickly early, then flattens, never passes `to`.
        static float Sat(float level, float to, float k) => 1f + (to - 1f) * (1f - Mathf.Exp(-level / k));

        public static int Band(int level) => level <= 30 ? 0 : level <= 100 ? 1 : level <= 200 ? 2 : 3;

        // Pure curves (no mode, no assist): what the report prints.
        public static float HpCurve(int level) => Mathf.Min(HpCap, Sat(level - 1, 2.6f, 90f));
        public static float DamageCurve(int level) => Mathf.Min(DamageCap, Sat(level - 1, 1.9f, 110f));
        public static float SpeedCurve(int level) => Mathf.Min(SpeedCap, 1f + 0.2f * Mathf.Clamp01((level - 1) / 299f));
        public static float GapCurve(int level) => 1f - 0.3f * Mathf.Clamp01((level - 1) / 299f);   // smaller = shorter pauses between attacks

        // With the player's adaptive assist (after repeated failures) enemies are a little softer.
        static float AssistHp => 1f - 0.1f * Assist;
        static float AssistDmg => 1f - 0.15f * Assist;
        public static int Assist;   // 0 off, 1 or 2, set by LevelDirector from SaveData.Fails

        public static float EnemyHp(int level) => HpCurve(level) * ModeHp * AssistHp;
        public static float EnemyDamage(int level) => DamageCurve(level) * ModeDmg * AssistDmg;
        public static float EnemySpeed(int level) => SpeedCurve(level) * (Mode == Difficulty.Easy ? 0.92f : Mode == Difficulty.Nightmare ? 1.08f : 1f);
        public static float EnemyGap(int level) => GapCurve(level) * (Mode == Difficulty.Easy ? 1.25f : Mode == Difficulty.Hard ? 0.9f : Mode == Difficulty.Nightmare ? 0.75f : 1f);

        // How many enemies may attack at once: 2 early, 3 from level 101, 4 (the hard cap) from level 251.
        public static int Attackers(int level) => level < 101 ? 2 : level < 251 ? 3 : 4;

        // Enemies per wave are a budget of "cost" points (see LevelFactory). It saturates so level 300 is dense but not absurd.
        public static float WaveBudget(int level, int wave) => 3f + 8.5f * (1f - Mathf.Exp(-level / 100f)) + wave * 1f;
        public static int MaxPerWave(int level) => level <= 30 ? 6 : level <= 100 ? 8 : level <= 200 ? 9 : 11;

        // Chance that an enemy is an elite, and how many modifiers it may carry.
        public static float EliteChance(int level) => level <= 30 ? 0f : Mathf.Min(0.4f, 0.05f + 0.35f * (level - 31) / 269f);
        public static int EliteMods(int level, float roll) => level < 101 ? 1 : level < 201 ? (roll < 0.2f ? 2 : 1) : (roll < 0.45f ? 2 : 1);

        // Floor hazards from level 101: seconds between new zones during a wave (0 = none).
        public static float HazardEvery(int level) => level <= 100 ? 0f : Mathf.Lerp(9f, 4.5f, Mathf.Clamp01((level - 101) / 199f));
        public static int HazardCap(int level) => level <= 100 ? 0 : level <= 200 ? 2 : 3;   // live at once

        // Expected player power curve, used by the report: how long a typical wave should take with default weapons.
        public static float PlayerDps => 22f;   // measured against the dummy in the training yard: a decent combo chain, no weapon
        public static float ExpectedBossSeconds(int level, float bossHp) => bossHp * HpCurve(level) / PlayerDps;
    }
}
