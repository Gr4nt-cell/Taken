using System.Collections.Generic;
using UnityEngine;

namespace Taken
{
    // Builds all 300 levels from the tier tables and the Balance curves. Deterministic (seeded by level number) so a level is
    // always the same, and rule-driven so ContentCheck can validate the whole set:
    //   * 3 to 5 locked waves per level (a set-piece level has a small wave and a survival stream),
    //   * one new enemy type is introduced per level at most, in a tutorial wave of its own,
    //   * elites (armored, swift, brutal, vital) appear from level 31 and never in a tutorial wave,
    //   * floor hazards from level 101,
    //   * every level ends in its boss (Bosses.Get), a major boss every tenth level.
    public static class LevelFactory
    {
        struct Roster
        {
            public EnemyKind Kind;
            public int FromLevel;       // the level that introduces it
            public float Cost;          // budget points per enemy
            public int Cap;             // base maximum per wave (grows a little with level)
            public bool Heavy;          // kept out of the survival stream
            public EnemyDef Def => Enemies.ByKind(Kind);
        }

        // One new type per level, never two. The tier mixes (Tiers.cs) decide how often each shows up once it has been introduced.
        static readonly Roster[] Types =
        {
            new Roster { Kind = EnemyKind.Thug, FromLevel = 1, Cost = 1f, Cap = 6 },
            new Roster { Kind = EnemyKind.Knife, FromLevel = 2, Cost = 1.2f, Cap = 4 },
            new Roster { Kind = EnemyKind.Gunman, FromLevel = 3, Cost = 1.4f, Cap = 3 },
            new Roster { Kind = EnemyKind.Bruiser, FromLevel = 5, Cost = 3f, Cap = 2, Heavy = true },
            new Roster { Kind = EnemyKind.Dog, FromLevel = 8, Cost = 1.1f, Cap = 4 },
            new Roster { Kind = EnemyKind.Sniper, FromLevel = 11, Cost = 1.6f, Cap = 2 },
            new Roster { Kind = EnemyKind.Riot, FromLevel = 21, Cost = 2.2f, Cap = 3, Heavy = true },
            new Roster { Kind = EnemyKind.Panther, FromLevel = 32, Cost = 1.8f, Cap = 3 },
            new Roster { Kind = EnemyKind.Enforcer, FromLevel = 41, Cost = 2.2f, Cap = 3 },
            new Roster { Kind = EnemyKind.Snake, FromLevel = 51, Cost = 1.2f, Cap = 4 },
            new Roster { Kind = EnemyKind.Spider, FromLevel = 56, Cost = 1.6f, Cap = 3 },
            new Roster { Kind = EnemyKind.Crawler, FromLevel = 151, Cost = 0.7f, Cap = 8 },
            new Roster { Kind = EnemyKind.Spitter, FromLevel = 161, Cost = 1.8f, Cap = 3 },
            new Roster { Kind = EnemyKind.Blade, FromLevel = 171, Cost = 2.4f, Cap = 3 },
            new Roster { Kind = EnemyKind.AlienBrute, FromLevel = 181, Cost = 3.6f, Cap = 2, Heavy = true },
            new Roster { Kind = EnemyKind.Stalker, FromLevel = 191, Cost = 2.4f, Cap = 2 },
        };

        // The enemy type first met on this level, if any.
        public static EnemyKind? NewTypeOn(int level)
        {
            foreach (var t in Types) if (t.FromLevel == level) return t.Kind;
            return null;
        }

        public static int IntroLevel(EnemyKind k)
        {
            foreach (var t in Types) if (t.Kind == k) return t.FromLevel;
            return 1;
        }

        public static float CostOf(EnemyKind k)
        {
            foreach (var t in Types) if (t.Kind == k) return t.Cost;
            return 1f;
        }

        public static bool IsMajor(int level) => level % 10 == 0;
        public static bool IsSetPiece(int level) => level % 5 == 0 && !IsMajor(level);

        static List<Roster> Available(int level, TierDef tier)
        {
            var avail = new List<Roster>();
            foreach (var t in Types)
                if (level >= t.FromLevel && tier.Mix[(int)t.Kind] > 0f) avail.Add(t);
            if (avail.Count == 0) avail.Add(Types[0]);
            return avail;
        }

        // ---- ordinary levels ----

        public static LevelDef Make(int index)
        {
            var tier = Tiers.For(index);
            int w = (index - 1) % Tiers.PerTier;
            bool major = IsMajor(index), setPiece = IsSetPiece(index);
            var rng = new System.Random(index * 6151 + 3);

            int waveCount = major ? 3 : setPiece ? 2 : (w < 3 ? 3 : w < 6 ? 4 : 5);
            var waves = new WaveDef[waveCount];
            for (int i = 0; i < waveCount; i++)
                waves[i] = MakeWave(index, index, i, setPiece ? 0 : 1, 10f + 18f * i, tier, rng, major, setPiece && i == waveCount - 1, EliteMod.None);

            // The first elites arrive on level 31: one armored enemy in the second wave, so they can be learned.
            if (index == 31 && waves.Length > 1) ForceElite(waves[1], EliteMod.Armored);

            float bossLock = waves[waves.Length - 1].LockX + 18f;
            var pickups = Pickups(index, tier, rng, bossLock, major);

            return new LevelDef
            {
                Index = index, Level = index, Name = Tiers.LevelName(index), Tier = tier.Name, TierInfo = tier,
                StartX = -8f, Waves = waves, BossLockX = bossLock, Boss = Bosses.Get(index), Pickups = pickups,
                SetPiece = setPiece,
                Hazard = tier.Hazard, HazardEvery = Balance.HazardEvery(index), HazardCap = Balance.HazardCap(index),
                ParSeconds = 90f + 38f * waveCount + (major ? 80f : 0f) + (setPiece ? 40f : 0f) + 60f * Mathf.Clamp01(index / 300f),
                DamageBudget = Mathf.Min(240, 80 + 4 * Mathf.Min(index, 40) + Mathf.Max(0, index - 40)),
                ComboGoal = Mathf.Min(16, 6 + index / 10)
            };
        }

        static PickupDef[] Pickups(int index, TierDef tier, System.Random rng, float bossLock, bool major)
        {
            var pickups = new List<PickupDef>();
            int n = 2 + (index % 3 == 0 ? 1 : 0);
            for (int p = 0; p < n; p++)
                pickups.Add(new PickupDef(2f + (bossLock - 10f) * (p + 0.5f) / n, tier.Weapons[rng.Next(tier.Weapons.Length)]));
            if (major) pickups.Add(new PickupDef(bossLock - 8f, tier.Weapons[rng.Next(tier.Weapons.Length)]));
            return pickups.ToArray();
        }

        // ---- bonus gauntlets: unlocked by stars, one per tier, elites only, then a rematch with the tier's major ----

        public static LevelDef MakeBonus(int tierNo)
        {
            int last = tierNo * Tiers.PerTier;
            var tier = Tiers.For(last);
            var rng = new System.Random(tierNo * 7919 + 11);
            int level = last - 4;   // difficulty of the tier's middle
            var waves = new WaveDef[3];
            for (int i = 0; i < 3; i++)
            {
                waves[i] = MakeWave(level, level, i, -1, 10f + 18f * i, tier, rng, false, false, EliteMod.None);
                MakeAllElite(waves[i], rng, i == 2 ? 2 : 1);
            }
            float bossLock = waves[2].LockX + 18f;
            return new LevelDef
            {
                Index = Levels.BonusBase + tierNo, Level = level, Bonus = true,
                Name = "GAUNTLET: " + tier.Name.Substring(tier.Name.IndexOf(':') + 2), Tier = "BONUS LEVEL", TierInfo = tier,
                StartX = -8f, Waves = waves, BossLockX = bossLock, Boss = Bosses.Get(last), Pickups = Pickups(level, tier, rng, bossLock, true),
                Hazard = tier.Hazard, HazardEvery = Mathf.Max(6f, Balance.HazardEvery(level)), HazardCap = 2,
                Note = "EVERY ENEMY IS AN ELITE. DOUBLE REWARDS.",
                ParSeconds = 300f, DamageBudget = 200, ComboGoal = 12
            };
        }

        // ---- daily challenge ----

        public static readonly string[] DailyNotes =
        {
            "ARMORED ENEMIES", "SWIFT ENEMIES", "BRUTAL ENEMIES", "ENEMIES RECOVER HEALTH"
        };

        public static LevelDef MakeDaily(int seed)
        {
            var rng = new System.Random(seed * 31 + 5);
            int level = 20 + rng.Next(0, 250);
            var tier = Tiers.For(level);
            int mod = rng.Next(4);
            var force = mod == 0 ? EliteMod.Armored : mod == 1 ? EliteMod.Swift : mod == 2 ? EliteMod.Brutal : EliteMod.Vital;
            int waveCount = 4;
            var waves = new WaveDef[waveCount];
            for (int i = 0; i < waveCount; i++)
                waves[i] = MakeWave(level, level, i, -1, 10f + 18f * i, tier, rng, false, false, EliteMod.None);
            float bossLock = waves[waveCount - 1].LockX + 18f;
            return new LevelDef
            {
                Index = Levels.DailyId, Level = level, Daily = true, Name = "DAILY: " + Tiers.LevelName(level), Tier = "DAILY CHALLENGE", TierInfo = tier,
                StartX = -8f, Waves = waves, BossLockX = bossLock, Boss = Bosses.Get(level), Pickups = Pickups(level, tier, rng, bossLock, false),
                ForceMod = force, Note = DailyNotes[mod] + ". DOUBLE REWARDS.",
                Hazard = tier.Hazard, HazardEvery = Balance.HazardEvery(level), HazardCap = Balance.HazardCap(level),
                ParSeconds = 400f, DamageBudget = 180, ComboGoal = 12
            };
        }

        // ---- endless arena: no boss, waves keep coming and get harder, one life ----

        public const int EndlessWaves = 100;

        public static LevelDef Endless()
        {
            var tier = Tiers.For(100);   // the mixed middle of the tower
            var rng = new System.Random(424242);
            var waves = new WaveDef[EndlessWaves];
            for (int i = 0; i < waves.Length; i++)
            {
                // Each wave is drawn from a harder level. Every enemy type is available as the arena climbs past its introduction.
                int lv = Mathf.Min(300, 10 + i * 3);
                var t = Tiers.For(lv);
                waves[i] = MakeWave(lv, lv, i, -1, 10f, t, rng, false, false, EliteMod.None);
            }
            return new LevelDef
            {
                Index = Levels.EndlessId, Level = 10, Endless = true, Name = "ENDLESS ARENA", Tier = "HOW LONG CAN YOU HOLD?", TierInfo = tier,
                StartX = 0f, Waves = waves, BossLockX = 10f, Boss = null, Pickups = new PickupDef[0],
                Note = "ONE LIFE. EVERY WAVE IS HARDER.",
                Hazard = tier.Hazard, HazardEvery = 0f, HazardCap = 0, ParSeconds = 99999f, DamageBudget = 9999, ComboGoal = 99
            };
        }

        // ---- waves ----

        static void ForceElite(WaveDef wave, EliteMod mod)
        {
            foreach (var s in wave.Spawns)
                if (s.Def.Kind != EnemyKind.Bruiser && s.Elite == EliteMod.None) { s.Elite = mod; return; }
        }

        static void MakeAllElite(WaveDef wave, System.Random rng, int mods)
        {
            foreach (var s in wave.Spawns) s.Elite = RollMods(rng, mods);
        }

        static EliteMod RollMods(System.Random rng, int count)
        {
            var m = EliteMod.None;
            for (int i = 0; i < count; i++) m |= (EliteMod)(1 << rng.Next(4));
            return m;
        }

        // `level` drives the budget, `diff` is the same here (kept separate so the endless arena can mix levels later).
        static WaveDef MakeWave(int level, int diff, int wi, int tutorialWave, float lockX, TierDef tier, System.Random rng, bool major, bool stream, EliteMod _)
        {
            var avail = Available(level, tier);
            Roster? fresh = null;
            foreach (var t in avail) if (t.FromLevel == level) fresh = t;

            var wave = new WaveDef { LockX = lockX, Stream = stream };
            var spawns = new List<SpawnDef>();

            // A new enemy type gets a wave to itself with a thug for company, so it can be learned (the first wave, or the
            // second on ordinary levels so the opening wave stays familiar).
            if (fresh.HasValue && wi == tutorialWave && !stream)
            {
                var f = fresh.Value;
                int copies = f.Cost >= 2f ? 1 : f.Kind == EnemyKind.Crawler ? 3 : 2;
                for (int k = 0; k < copies; k++) spawns.Add(new SpawnDef(f.Def, k * 1.5f, k % 2 == 0 ? 1 : -1));
                if (f.Kind != EnemyKind.Thug) spawns.Add(new SpawnDef(Enemies.Thug, 3f, -1));
                wave.Spawns = spawns.ToArray();
                return wave;
            }

            float eliteChance = Balance.EliteChance(level);
            int cap = Balance.MaxPerWave(level);

            if (stream)
            {
                int count = Mathf.Min(32, 10 + level / 3);
                float total = 28f + Mathf.Max(0, count - 13) * 0.8f;
                float step = total / count;
                for (int k = 0; k < count; k++)
                {
                    var r = Pick(avail, tier, rng, level, null, k % 6 == 5, null);
                    var elite = eliteChance > 0f && rng.NextDouble() < eliteChance * 0.6 && !r.Heavy ? RollMods(rng, 1) : EliteMod.None;
                    spawns.Add(new SpawnDef(r.Def, k * step, k % 2 == 0 ? 1 : -1, elite));
                }
                wave.Spawns = spawns.ToArray();
                return wave;
            }

            float budget = Balance.WaveBudget(level, wi) * (major ? 0.7f : 1f);
            // Early levels keep the original gentle ramp so the first tier teaches before it tests.
            if (level <= 30) budget = (3f + level * 0.28f + wi * 1.2f) * (major ? 0.7f : 1f);

            var counts = new Dictionary<EnemyKind, int>();
            float spent = 0f;
            var list = new List<Roster>();
            while (spent < budget && list.Count < cap)
            {
                // The new type stays out of the waves before its tutorial wave.
                var r = Pick(avail, tier, rng, level, counts, false, wi < tutorialWave ? fresh : null);
                if (spent + r.Cost > budget + 0.8f && list.Count >= 2) break;
                list.Add(r);
                spent += r.Cost;
                counts[r.Kind] = counts.TryGetValue(r.Kind, out var c) ? c + 1 : 1;
            }
            while (list.Count < 2) list.Add(avail[0]);

            // Elites cost extra and never appear in the first wave of a level that introduces a new type.
            for (int k = 0; k < list.Count; k++)
            {
                float delay = k < 2 ? k * 0.6f : k * (level > 200 ? 0.8f : 1.1f) + (float)rng.NextDouble() * 1.2f;
                int side = k < 2 ? (k == 0 ? 1 : -1) : (rng.Next(2) == 0 ? 1 : -1);
                var elite = EliteMod.None;
                bool allowed = !(fresh.HasValue && wi <= tutorialWave) && !(list[k].Kind == EnemyKind.Bruiser && level < 101) && !(fresh.HasValue && list[k].Kind == fresh.Value.Kind);
                if (allowed && eliteChance > 0f && rng.NextDouble() < eliteChance) elite = RollMods(rng, Balance.EliteMods(level, (float)rng.NextDouble()));
                spawns.Add(new SpawnDef(list[k].Def, delay, side, elite));
            }
            wave.Spawns = spawns.ToArray();
            return wave;
        }

        // Weighted pick by the tier's mix, respecting per-wave caps. Stream waves avoid heavies except on request.
        static Roster Pick(List<Roster> avail, TierDef tier, System.Random rng, int level, Dictionary<EnemyKind, int> counts, bool allowHeavy, Roster? exclude)
        {
            float total = 0f;
            var weights = new float[avail.Count];
            for (int i = 0; i < avail.Count; i++)
            {
                var r = avail[i];
                float wgt = tier.Mix[(int)r.Kind];
                if (exclude.HasValue && exclude.Value.Kind == r.Kind) wgt = 0f;
                int cap = Mathf.RoundToInt(r.Cap * (1f + level / 200f));
                if (counts != null && counts.TryGetValue(r.Kind, out var c) && c >= cap) wgt = 0f;
                if (counts == null && r.Heavy && !allowHeavy) wgt = 0f;   // stream wave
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
