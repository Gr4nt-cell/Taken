using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Taken
{
    // The automated balance test. There is no way to play 300 levels on every change, so this runs a simple fight model over every
    // level and boss and reports how hard each one is relative to a player who has kept pace with the tower. It does not replace
    // playtesting: its absolute numbers rest on the assumptions below. What it is good for is the SHAPE of the curve: no level that
    // is wildly harder than its neighbours, no dips, a steady climb from level 1 to level 300. Run it from the editor
    // (Taken > Balance Report) after changing any number in Balance, the enemy defs or the level factory.
    //
    // Model, per level: the player kills the enemies of each wave in turn at PlayerDps. While an enemy lives, up to
    // Balance.Attackers of the remaining enemies attack, each at its average damage per second; the player avoids half of it
    // (blocks, dodges, spacing). The boss is one more enemy with its own average attack. Pressure is the expected damage taken as a
    // fraction of the player's health, with the player's skills, weapons and armor growing along the tower.
    public static class BalanceSim
    {
        public struct Row
        {
            public int Level;
            public bool Major;
            public float HpScale, DamageScale, Seconds, Damage, Pressure, Par;
            public int Enemies;
        }

        // Assumptions (tune these if playtesting disagrees).
        public const float Uptime = 0.7f;      // fraction of time the player is actually hitting
        public const float Exposure = 0.45f;   // fraction of incoming damage that gets through block, dodge and spacing

        // Skills, weapon upgrades and better weapons: a player who keeps pace roughly doubles their damage output by level 300 (saturating, like the enemy curves).
        public static float PlayerDpsAt(int level) => Balance.PlayerDps * (1f + 1.2f * (1f - Mathf.Exp(-level / 150f)));
        public static float PlayerHpAt(int level) => 120f * (1f + 0.0012f * level);
        public static float ArmorAt(int level) => 1f - 0.05f * Mathf.Min(5, level / 50);

        // Average damage per second one enemy deals while it is attacking, from its attack list.
        public static float Dps(EnemyDef d, int level, EliteMod elite = EliteMod.None, int phase = 0)
        {
            float wsum = 0f, dmg = 0f, cycle = 0f;
            foreach (var a in d.Attacks)
            {
                if (a.Data == null || a.Weight <= 0f || a.MinPhase > phase) continue;
                wsum += a.Weight;
                dmg += a.Weight * a.Data.Damage;
                cycle += a.Weight * (a.Telegraph + a.Data.Startup + a.Data.Active + a.Data.Recovery);
            }
            if (wsum <= 0f) return 0f;
            dmg /= wsum;
            cycle /= wsum;
            float gap = (d.Gap.x + d.Gap.y) * 0.5f * Balance.GapCurve(level);
            float mult = Balance.DamageCurve(level);
            if ((elite & EliteMod.Brutal) != 0) mult *= 1.4f;
            if ((elite & EliteMod.Swift) != 0) gap *= 0.7f;
            return dmg * mult / Mathf.Max(0.3f, cycle + gap);
        }

        static float Hp(EnemyDef d, int level, EliteMod elite)
        {
            float hp = d.Hp * Balance.HpCurve(level);
            if ((elite & EliteMod.Armored) != 0) hp *= 1.5f / 0.8f;   // 50% more health and 20% less damage from light hits
            if ((elite & EliteMod.Vital) != 0) hp *= 1.25f;           // regenerates
            return hp;
        }

        static void Fight(List<(float hp, float dps)> foes, int level, ref float seconds, ref float damage)
        {
            float pd = PlayerDpsAt(level) * Uptime;
            int attackers = Balance.Attackers(level);
            for (int i = 0; i < foes.Count; i++)
            {
                float t = foes[i].hp / pd;
                int remaining = foes.Count - i;
                float sum = 0f;
                for (int k = i; k < foes.Count; k++) sum += foes[k].dps;
                float avg = sum / remaining;
                damage += t * Exposure * avg * Mathf.Min(remaining, attackers);
                seconds += t;
            }
        }

        public static Row Simulate(int index)
        {
            var lv = Levels.Get(index);
            int L = lv.Level;
            float seconds = 0f, damage = 0f;
            int count = 0;

            foreach (var w in lv.Waves)
            {
                var foes = new List<(float, float)>();
                foreach (var s in w.Spawns)
                    foes.Add((Hp(s.Def, L, s.Elite), Dps(s.Def, L, s.Elite)));
                // The wave stream arrives over about 30 seconds, so it is fought in pieces: scale the pile-up down.
                if (w.Stream) { float s0 = 0f, d0 = 0f; Fight(foes, L, ref s0, ref d0); seconds += s0; damage += d0 * 0.55f; }
                else Fight(foes, L, ref seconds, ref damage);
                count += w.Spawns.Length;
            }

            if (lv.Boss != null)
            {
                var b = lv.Boss;
                float hp = b.Body.Hp * Balance.HpCurve(L);
                float dps = 0f;
                for (int p = 0; p < Mathf.Max(1, b.Phases); p++) dps += Dps(b.Body, L, EliteMod.None, p);
                dps = dps / Mathf.Max(1, b.Phases) * (b.Major ? 1.25f : 1.1f);   // pressure from minions, guards and floor effects
                var foes = new List<(float, float)> { (hp, dps) };
                Fight(foes, L, ref seconds, ref damage);
                count++;
            }

            float pressure = damage * ArmorAt(L) / PlayerHpAt(L);
            return new Row { Level = index, Major = lv.Boss != null && lv.Boss.Major, HpScale = Balance.HpCurve(L), DamageScale = Balance.DamageCurve(L), Seconds = seconds, Damage = damage, Pressure = pressure, Par = lv.ParSeconds, Enemies = count };
        }

        public static List<Row> RunAll()
        {
            var rows = new List<Row>(Levels.Max);
            for (int i = 1; i <= Levels.Max; i++) rows.Add(Simulate(i));
            return rows;
        }

        public static string ToCsv(List<Row> rows)
        {
            var sb = new StringBuilder("level,major,enemies,hp_scale,dmg_scale,est_seconds,par_seconds,est_damage,pressure\n");
            foreach (var r in rows)
                sb.Append(r.Level).Append(',').Append(r.Major ? 1 : 0).Append(',').Append(r.Enemies).Append(',').Append(r.HpScale.ToString("0.00")).Append(',').Append(r.DamageScale.ToString("0.00")).Append(',')
                  .Append(r.Seconds.ToString("0")).Append(',').Append(r.Par.ToString("0")).Append(',').Append(r.Damage.ToString("0")).Append(',').Append(r.Pressure.ToString("0.00")).Append('\n');
            return sb.ToString();
        }

        // Shape checks. Returns problems; empty means the curve climbs smoothly.
        public static List<string> Check(List<Row> rows)
        {
            var problems = new List<string>();
            for (int i = 0; i < rows.Count; i++)
            {
                var r = rows[i];
                // Each level against the average of the five before it (majors and set-pieces may spike, ordinary levels may not).
                if (i >= 5)
                {
                    float avg = 0f;
                    for (int k = i - 5; k < i; k++) avg += rows[k].Pressure;
                    avg /= 5f;
                    float limit = r.Major ? 2.4f : 2.0f;
                    if (r.Pressure > avg * limit && r.Pressure > 0.25f) problems.Add("Level " + r.Level + " is " + (r.Pressure / avg).ToString("0.0") + "x harder than the five levels before it");
                }
                if (r.Seconds > r.Par * 2.2f) problems.Add("Level " + r.Level + ": the estimated clear time " + r.Seconds.ToString("0") + "s is far over par " + r.Par.ToString("0") + "s");
            }
            // The long climb: a ten-level block may be a breather (a tier of fast, weak enemies) but never more than 25% easier than the one before it.
            for (int b = 10; b + 10 <= rows.Count; b += 10)
            {
                float prev = 0f, cur = 0f;
                for (int k = 0; k < 10; k++) { prev += rows[b - 10 + k].Pressure; cur += rows[b + k].Pressure; }
                if (cur < prev * 0.75f) problems.Add("Levels " + (b + 1) + " to " + (b + 10) + " are easier than the ten before them");
            }
            return problems;
        }
    }
}
