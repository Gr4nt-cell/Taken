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
                if (boss.Archetype == BossBody.Alien && i < 151) errors.Add(at + "an alien boss before the reveal (level 151)");
                if (boss.HasU(BossUnique.Bodyguards) && (boss.Guards == null || boss.Guards.Length == 0)) errors.Add(at + "bodyguards boss has no guards");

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
                if (boss.HasU(BossUnique.Crossfire) && !specials.Contains(EnemySpecial.Crossfire)) errors.Add(at + "crossfire boss has no Crossfire attack");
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
                int cap = Balance.MaxPerWave(i);
                var intro = LevelFactory.NewTypeOn(i);
                for (int wi = 0; wi < lv.Waves.Length; wi++)
                {
                    var w = lv.Waves[wi];
                    if (!w.Stream && w.Spawns != null && w.Spawns.Length > cap + 1) errors.Add(at + "wave " + (wi + 1) + " has " + w.Spawns.Length + " enemies (cap " + cap + ")");
                    if (w.Spawns != null)
                        foreach (var sp in w.Spawns)
                        {
                            if (i <= 30 && sp.Elite != EliteMod.None) errors.Add(at + "elites before level 31");
                            if (intro.HasValue && sp.Elite != EliteMod.None && sp.Def.Kind == intro.Value) errors.Add(at + "the new enemy type is an elite on its first level");
                        }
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

                // ---- hazards, elites, bonus levels ----
                if (i <= 100 && lv.HazardEvery > 0f) errors.Add(at + "floor hazards before level 101");
                if (i > 100 && lv.HazardEvery <= 0f) errors.Add(at + "no floor hazards after level 100");
                if (i == 31)
                {
                    bool anyElite = false;
                    foreach (var w in lv.Waves) foreach (var sp in w.Spawns) if (sp.Elite != EliteMod.None) anyElite = true;
                    if (!anyElite) errors.Add(at + "the first elite should appear on level 31");
                }

                // ---- difficulty ramps up ----
                if (i > 1 && Balance.EnemyHp(i) < Balance.EnemyHp(i - 1)) errors.Add(at + "enemy health scaling goes down");
            }
            Extras(errors);
            return errors;
        }

        // Everything that is not one of the 300 ordinary levels: majors, tiers, story, bonus gauntlets, daily and endless.
        static void Extras(List<string> errors)
        {
            // Majors: 30 of them, all with different names.
            var names = new HashSet<string>();
            int majors = 0;
            for (int i = 10; i <= Levels.Max; i += 10)
            {
                var b = Levels.Get(i).Boss;
                majors++;
                if (b != null && !names.Add(b.Name)) errors.Add("Major boss name repeated: " + b.Name);
            }
            if (majors != 30) errors.Add(majors + " major bosses (need 30)");

            // Tiers: names, themes and an enemy mix that has something to spawn.
            if (Tiers.Count != 30) errors.Add(Tiers.Count + " tiers (need 30)");
            var ids = new HashSet<int>();
            for (int t = 1; t <= Tiers.Count; t++)
            {
                var tier = Tiers.All[t - 1];
                var seen = new HashSet<string>();
                foreach (var n in tier.LevelNames) if (!seen.Add(n)) errors.Add("Tier " + t + " repeats the level name " + n);
                float mix = 0f;
                foreach (var m in tier.Mix) mix += m;
                if (mix <= 0f) errors.Add("Tier " + t + " has an empty enemy mix");
                if (tier.Weapons == null || tier.Weapons.Length == 0) errors.Add("Tier " + t + " has no floor weapons");

                var beat = StoryBeats.ForTier(t);
                if (beat == null) errors.Add("Tier " + t + " has no story beat");
                else
                {
                    if (!ids.Add(beat.Id)) errors.Add("Story beat id " + beat.Id + " is used twice");
                    if (beat.Panels.Count == 0) errors.Add("Story beat " + beat.Id + " has no panels");
                }
            }
            foreach (int lv in new[] { 10, 20, 30, 150, 160, 200, 250, 290, 300 })
            {
                var beat = StoryBeats.BeforeBoss(lv);
                if (beat == null) errors.Add("No pre-boss scene for level " + lv);
                else if (!ids.Add(beat.Id)) errors.Add("Story beat id " + beat.Id + " is used twice");
            }
            if (StoryBeats.EndingAlternate == null || StoryBeats.AfterLevel(Levels.Max) == null) errors.Add("The endings are missing");

            // Bonus gauntlets: one per tier, every enemy an elite, a boss at the end.
            for (int t = 1; t <= Tiers.Count; t++)
            {
                var lv = Levels.Get(Levels.BonusId(t));
                string at = "Bonus " + t + ": ";
                if (lv.Boss == null) errors.Add(at + "no boss");
                foreach (var w in lv.Waves)
                    foreach (var sp in w.Spawns)
                        if (sp.Elite == EliteMod.None) errors.Add(at + "a non-elite enemy in a gauntlet");
            }

            // Daily challenges for a fortnight of dates, and the endless arena.
            for (int d = 0; d < 14; d++)
            {
                var lv = LevelFactory.MakeDaily(Levels.TodaySeed + d);
                if (lv.Boss == null || lv.Waves.Length < 3 || lv.ForceMod == EliteMod.None) errors.Add("Daily challenge " + d + " is not valid");
            }
            var endless = Levels.Get(Levels.EndlessId);
            if (endless.Boss != null || endless.Waves.Length != LevelFactory.EndlessWaves) errors.Add("The endless arena should have " + LevelFactory.EndlessWaves + " waves and no boss");
            foreach (var w in endless.Waves) if (w.Spawns == null || w.Spawns.Length < 2) errors.Add("An endless wave has fewer than 2 enemies");

            // Progression: skill ids are unique, the balance curves stay under their caps.
            var skillIds = new HashSet<string>();
            foreach (var sk in Progress.Skills) if (!skillIds.Add(sk.Id)) errors.Add("Skill id repeated: " + sk.Id);
            if (Balance.HpCurve(Levels.Max) > Balance.HpCap + 0.001f || Balance.DamageCurve(Levels.Max) > Balance.DamageCap + 0.001f) errors.Add("Balance curves pass their caps");
            if (Balance.Attackers(Levels.Max) > 4) errors.Add("More than 4 simultaneous attackers");

            // The balance model (see BalanceSim): the difficulty curve has no spikes or dips.
            foreach (var problem in BalanceSim.Check(BalanceSim.RunAll())) errors.Add("Balance: " + problem);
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
