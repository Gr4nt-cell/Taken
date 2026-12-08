using UnityEngine;

namespace Taken
{
    public enum Difficulty { Easy, Normal, Hard, Nightmare }

    // One place for every difficulty number. Late levels scale smoothly and then hit a hard cap so they stay fair.
    // The full 300-level curve and the automated balance test come in milestone 5; this is its first draft.
    public static class Balance
    {
        public static Difficulty Mode = Difficulty.Normal;

        static float ModeHp => Mode == Difficulty.Easy ? 0.8f : Mode == Difficulty.Hard ? 1.3f : Mode == Difficulty.Nightmare ? 1.7f : 1f;
        static float ModeDmg => Mode == Difficulty.Easy ? 0.7f : Mode == Difficulty.Hard ? 1.25f : Mode == Difficulty.Nightmare ? 1.6f : 1f;

        // Enemy health multiplier for a level (1-based): +5 percent per level, capped at 2.2x before the mode multiplier.
        public static float EnemyHp(int level) => Mathf.Min(2.2f, 1f + 0.05f * (level - 1)) * ModeHp;

        // Enemy damage multiplier: +3 percent per level, capped at 1.8x.
        public static float EnemyDamage(int level) => Mathf.Min(1.8f, 1f + 0.03f * (level - 1)) * ModeDmg;

        // How many enemies may attack at once: 2 early, up to 3 deep in the tower (never more than 4).
        public static int Attackers(int level) => level < 100 ? 2 : 3;
    }
}
