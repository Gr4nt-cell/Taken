using System.Collections.Generic;
using UnityEngine;

namespace Taken
{
    // Validates the authored content as a set: boss recipes, wave counts, enemy introductions. Run from the editor
    // menu (Taken > Validate Content). Returns human-readable problems; empty means the content passes.
    public static class ContentCheck
    {
        public static List<string> Run()
        {
            var errors = new List<string>();
            var seen = new HashSet<EnemyKind>();
            BossDef prev = null;

            for (int i = 1; i <= Levels.Max; i++)
            {
                var lv = Levels.Get(i);
                var boss = lv.Boss;
                string at = "Level " + i + " (" + lv.Name + "): ";

                // ---- boss ----
                if (boss == null) { errors.Add(at + "no boss"); continue; }
                if (boss.MechCount < 1 || boss.MechCount > 3) errors.Add(at + "boss has " + boss.MechCount + " mechanics (need 1 to 3)");
                if (prev != null && prev.Archetype == boss.Archetype && prev.Mechs == boss.Mechs && prev.Unique == boss.Unique)
                    errors.Add(at + "same archetype and mechanics as level " + (i - 1));
                if (LevelFactory.IsMajor(i) != boss.Major) errors.Add(at + "major flag is " + boss.Major + " but level " + i + (LevelFactory.IsMajor(i) ? " is" : " is not") + " a major");
                if (boss.Major && (boss.Phases != 3 || boss.Unique == BossUnique.None)) errors.Add(at + "a major boss needs 3 phases and a unique mechanic");
                if (!boss.Major && boss.Unique != BossUnique.None) errors.Add(at + "only majors may have a unique mechanic");
                if (boss.Unique == BossUnique.Bodyguards && (boss.Guards == null || boss.Guards.Length == 0)) errors.Add(at + "bodyguards boss has no guards");

                bool opener = false;
                var specials = new HashSet<EnemySpecial>();
                foreach (var a in boss.Body.Attacks)
                {
                    if (a.Telegraph <= 0f) errors.Add(at + a.Data.Name + " has no telegraph");
                    if (a.Weight > 0f && a.MinPhase == 0) opener = true;
                    specials.Add(a.Special);
                }
                if (!opener) errors.Add(at + "boss has no attack usable in phase 1");
                Need(errors, at, boss, BossMech.Slam, EnemySpecial.Slam, specials);
                Need(errors, at, boss, BossMech.Charge, EnemySpecial.Charge, specials);
                Need(errors, at, boss, BossMech.Summon, EnemySpecial.Summon, specials);
                Need(errors, at, boss, BossMech.Barrage, EnemySpecial.Barrage, specials);
                Need(errors, at, boss, BossMech.Cloak, EnemySpecial.Cloak, specials);
                if (boss.Unique == BossUnique.Crossfire && !specials.Contains(EnemySpecial.Crossfire)) errors.Add(at + "crossfire boss has no Crossfire attack");
                prev = boss;

                // ---- waves ----
                int n = lv.Waves.Length;
                if (lv.SetPiece)
                {
                    if (n != 2 || !lv.Waves[n - 1].Stream) errors.Add(at + "a set-piece level needs a small wave and a survival stream");
                }
                else if (n < 3 || n > 5) errors.Add(at + n + " waves (need 3 to 5)");

                float lastLock = float.MinValue;
                var kinds = new HashSet<EnemyKind>();
                foreach (var w in lv.Waves)
                {
                    if (w.LockX <= lastLock) errors.Add(at + "wave locks are not increasing");
                    lastLock = w.LockX;
                    if (w.Spawns == null || w.Spawns.Length < 2) errors.Add(at + "a wave has fewer than 2 enemies");
                    else foreach (var s in w.Spawns) kinds.Add(s.Def.Kind);
                }
                if (lv.BossLockX <= lastLock) errors.Add(at + "boss arena is before the last wave");

                // ---- one new enemy type at a time ----
                int fresh = 0;
                foreach (var k in kinds) if (seen.Add(k)) fresh++;
                var expected = LevelFactory.NewTypeOn(i);
                if (fresh > 1) errors.Add(at + fresh + " new enemy types at once");
                if (expected.HasValue && !kinds.Contains(expected.Value)) errors.Add(at + expected.Value + " should be introduced here but does not appear");
                if (!expected.HasValue && fresh > 0 && i > 1) errors.Add(at + "an enemy type appears before its introduction level");

                // ---- difficulty ramps up ----
                if (i > 1 && Balance.EnemyHp(i) < Balance.EnemyHp(i - 1)) errors.Add(at + "enemy health scaling goes down");
            }
            return errors;
        }

        static void Need(List<string> errors, string at, BossDef b, BossMech m, EnemySpecial s, HashSet<EnemySpecial> have)
        {
            if (b.Has(m) && !have.Contains(s)) errors.Add(at + "boss declares " + m + " but has no such attack");
            if (!b.Has(m) && have.Contains(s)) errors.Add(at + "boss has a " + s + " attack but does not declare " + m);
        }

        // One line per level for the log: boss recipe, waves and enemy types.
        public static string Summary(int level)
        {
            var lv = Levels.Get(level);
            var b = lv.Boss;
            var kinds = new SortedSet<string>();
            foreach (var w in lv.Waves) foreach (var s in w.Spawns) kinds.Add(s.Def.Kind.ToString());
            return "L" + level + " " + lv.Name + " | " + lv.Waves.Length + " waves" + (lv.SetPiece ? " (set-piece)" : "") + " [" + string.Join(",", kinds) + "] | "
                   + b.Name + " " + b.Archetype + "/" + b.Set + "/" + b.Look + " mechs=" + b.Mechs + (b.Unique != BossUnique.None ? " unique=" + b.Unique : "");
        }
    }
}
