using System.Collections.Generic;
using UnityEngine;

namespace Taken
{
    // Builds levels 1-30 from the tier tables. Deterministic (seeded by level number) so a level is always the same,
    // and rule-driven so ContentCheck can validate the whole set:
    //   * 3 to 5 locked waves per level (a set-piece level has a small wave and a survival stream),
    //   * one new enemy type is introduced per level at most, in a tutorial wave of its own,
    //   * every level ends in its boss (Bosses.Get), a major boss on levels 10, 20, 30.
    public static class LevelFactory
    {
        struct Roster
        {
            public EnemyDef Def;
            public EnemyKind Kind;
            public int FromLevel;
            public float Cost;
            public int MaxPerWave;
        }

        static readonly Roster[] Types =
        {
            new Roster { Def = Enemies.Thug, Kind = EnemyKind.Thug, FromLevel = 1, Cost = 1f, MaxPerWave = 6 },
            new Roster { Def = Enemies.Knife, Kind = EnemyKind.Knife, FromLevel = 2, Cost = 1.2f, MaxPerWave = 4 },
            new Roster { Def = Enemies.Gunman, Kind = EnemyKind.Gunman, FromLevel = 3, Cost = 1.4f, MaxPerWave = 3 },
            new Roster { Def = Enemies.Bruiser, Kind = EnemyKind.Bruiser, FromLevel = 5, Cost = 3f, MaxPerWave = 2 },
            new Roster { Def = Enemies.Sniper, Kind = EnemyKind.Sniper, FromLevel = 11, Cost = 1.6f, MaxPerWave = 2 },
            new Roster { Def = Enemies.Riot, Kind = EnemyKind.Riot, FromLevel = 21, Cost = 2.2f, MaxPerWave = 3 },
        };

        // The enemy type first met on this level, if any.
        public static EnemyKind? NewTypeOn(int level)
        {
            foreach (var t in Types) if (t.FromLevel == level) return t.Kind;
            return null;
        }

        public static bool IsMajor(int level) => level % 10 == 0;
        public static bool IsSetPiece(int level) => level % 5 == 0 && !IsMajor(level);

        public static LevelDef Make(int index)
        {
            var tier = Tiers.For(index);
            int w = (index - 1) % Tiers.PerTier;
            bool major = IsMajor(index), setPiece = IsSetPiece(index);
            var rng = new System.Random(index * 6151 + 3);

            int waveCount = major ? 3 : setPiece ? 2 : (w < 3 ? 3 : w < 6 ? 4 : 5);
            var waves = new WaveDef[waveCount];
            for (int i = 0; i < waveCount; i++)
                waves[i] = MakeWave(index, i, setPiece ? 0 : 1, 10f + 18f * i, tier, rng, major, setPiece && i == waveCount - 1);

            float bossLock = waves[waves.Length - 1].LockX + 18f;

            var pickups = new List<PickupDef>();
            int n = 2 + (index % 3 == 0 ? 1 : 0);
            for (int p = 0; p < n; p++)
                pickups.Add(new PickupDef(2f + (bossLock - 10f) * (p + 0.5f) / n, tier.Weapons[rng.Next(tier.Weapons.Length)]));
            if (major) pickups.Add(new PickupDef(bossLock - 8f, tier.Weapons[rng.Next(tier.Weapons.Length)]));

            return new LevelDef
            {
                Index = index, Name = Tiers.LevelName(index), Tier = tier.Name, TierInfo = tier,
                StartX = -8f, Waves = waves, BossLockX = bossLock, Boss = Bosses.Get(index), Pickups = pickups.ToArray(),
                SetPiece = setPiece,
                ParSeconds = 90f + 38f * waveCount + (major ? 80f : 0f) + (setPiece ? 40f : 0f),
                DamageBudget = Mathf.Min(220, 80 + 4 * index),
                ComboGoal = Mathf.Min(14, 6 + index / 4)
            };
        }

        static WaveDef MakeWave(int index, int wi, int tutorialWave, float lockX, TierDef tier, System.Random rng, bool major, bool stream)
        {
            var avail = new List<Roster>();
            Roster? fresh = null;
            foreach (var t in Types)
            {
                if (index < t.FromLevel || tier.Mix[(int)t.Kind] <= 0f) continue;
                avail.Add(t);
                if (t.FromLevel == index) fresh = t;
            }

            var wave = new WaveDef { LockX = lockX, Stream = stream };
            var spawns = new List<SpawnDef>();

            // A new enemy type gets a wave to itself with a thug for company, so it can be learned (the first wave, or the
            // second on ordinary levels so the opening wave stays familiar).
            if (fresh.HasValue && wi == tutorialWave && !stream)
            {
                var f = fresh.Value;
                int copies = f.Cost >= 2f ? 1 : 2;
                for (int k = 0; k < copies; k++) spawns.Add(new SpawnDef(f.Def, k * 1.5f, k % 2 == 0 ? 1 : -1));
                if (f.Kind != EnemyKind.Thug) spawns.Add(new SpawnDef(Enemies.Thug, 3f, -1));
                wave.Spawns = spawns.ToArray();
                return wave;
            }

            if (stream)
            {
                int count = 10 + index / 3;
                float step = 28f / count;
                for (int k = 0; k < count; k++)
                {
                    var r = Pick(avail, tier, rng, null, k % 6 == 5, null);
                    spawns.Add(new SpawnDef(r.Def, k * step, k % 2 == 0 ? 1 : -1));
                }
                wave.Spawns = spawns.ToArray();
                return wave;
            }

            float budget = (3f + index * 0.28f + wi * 1.2f) * (major ? 0.7f : 1f);
            var counts = new Dictionary<EnemyKind, int>();
            float spent = 0f;
            var list = new List<Roster>();
            while (spent < budget && list.Count < 7)
            {
                // The new type stays out of the waves before its tutorial wave.
                var r = Pick(avail, tier, rng, counts, false, wi < tutorialWave ? fresh : null);
                if (spent + r.Cost > budget + 0.8f && list.Count >= 2) break;
                list.Add(r);
                spent += r.Cost;
                counts[r.Kind] = counts.TryGetValue(r.Kind, out var c) ? c + 1 : 1;
            }
            while (list.Count < 2) list.Add(avail[0]);

            for (int k = 0; k < list.Count; k++)
            {
                float delay = k < 2 ? k * 0.6f : k * 1.1f + (float)rng.NextDouble() * 1.2f;
                int side = k < 2 ? (k == 0 ? 1 : -1) : (rng.Next(2) == 0 ? 1 : -1);
                spawns.Add(new SpawnDef(list[k].Def, delay, side));
            }
            wave.Spawns = spawns.ToArray();
            return wave;
        }

        // Weighted pick by the tier's mix, respecting per-wave caps. Stream waves avoid heavies except on request.
        static Roster Pick(List<Roster> avail, TierDef tier, System.Random rng, Dictionary<EnemyKind, int> counts, bool allowHeavy, Roster? exclude)
        {
            float total = 0f;
            var weights = new float[avail.Count];
            for (int i = 0; i < avail.Count; i++)
            {
                var r = avail[i];
                float wgt = tier.Mix[(int)r.Kind];
                if (exclude.HasValue && exclude.Value.Kind == r.Kind) wgt = 0f;
                if (counts != null && counts.TryGetValue(r.Kind, out var c) && c >= r.MaxPerWave) wgt = 0f;
                bool heavy = r.Kind == EnemyKind.Bruiser || r.Kind == EnemyKind.Riot;
                if (counts == null && heavy && !allowHeavy) wgt = 0f;   // stream wave
                weights[i] = wgt;
                total += wgt;
            }
            if (total <= 0f) return avail[0];

            float roll = (float)rng.NextDouble() * total;
            for (int i = 0; i < avail.Count; i++)
            {
                roll -= weights[i];
                if (roll <= 0f && weights[i] > 0f) return avail[i];
            }
            return avail[0];
        }
    }
}
