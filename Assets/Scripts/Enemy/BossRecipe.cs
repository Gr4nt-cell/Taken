using System;
using System.Collections.Generic;
using UnityEngine;

namespace Taken
{
    // ---- Modular boss system ------------------------------------------------------------------------------------
    // A boss is a recipe: body archetype + signature attack set + 1 to 3 mechanics + a material variant + name and
    // intro line. Majors (levels 10, 20, 30...) add three phases and one unique mechanic. Recipes are plain data built
    // by Bosses.Get(level); BossFighter turns the data into behaviour.

    public enum BossBody { Human, Beast, Alien, Mech, Hybrid }

    [Flags]
    public enum BossMech { None = 0, Summon = 1, Shield = 2, Charge = 4, Barrage = 8, Slam = 16, Cloak = 32, Enrage = 64 }

    public enum BossLook { Plain, Rust, Chrome, Chitin, Bone, Neon }

    public enum AttackSet { Brawler, Blades, Heavy, Gunner, Claws }

    // Unique mechanics of the major bosses.
    [Flags]
    public enum BossUnique { None = 0, Bodyguards = 1, Crossfire = 2, Overclock = 4, Stormfront = 8, Decoys = 16, Siphon = 32 }

    public class BossDef
    {
        public int Level;
        public string Name, Title, Intro;
        public BossBody Archetype;
        public AttackSet Set;
        public BossMech Mechs;
        public BossLook Look;
        public BossUnique Unique;

        public EnemyDef Body;                       // stats, colours and the full attack list (moves carry MinPhase)
        public EnemyDef Minion;                     // summoned by the Summon mechanic
        public int MinionsPerSummon = 2;
        public float[] SummonAt = { 0.6f, 0.3f };   // health fractions that trigger a summon
        public float EnrageAt = 0.5f;               // health fraction that enrages (Enrage mechanic, single-phase bosses)
        public float[] ShieldAt = { 1.01f, 0.5f };  // health fractions at which the shield is raised (Shield mechanic)
        public float ShieldHp = 140f;

        public int Phases = 1;                      // majors: 3
        public float[] PhaseAt = { 0.66f, 0.33f };  // health fractions at which phase 2 and 3 begin
        public EnemyDef[][] Guards;                 // Bodyguards: who escorts the boss in each phase

        public bool Major => Phases > 1;
        public bool Has(BossMech m) => (Mechs & m) != 0;
        public bool HasU(BossUnique u) => (Unique & u) != 0;
        public string Key => Archetype + ":" + (int)Mechs + ":" + (int)Unique;

        public int MechCount
        {
            get
            {
                int n = 0;
                for (int v = (int)Mechs; v != 0; v >>= 1) n += v & 1;
                return n;
            }
        }
    }

    public static class Bosses
    {
        static readonly List<BossDef> cache = new();

        // Deterministic: the same level always yields the same boss, and a boss is never the same archetype and
        // mechanic combination as the one before it.
        public static BossDef Get(int level)
        {
            level = Mathf.Max(1, level);
            while (cache.Count < level) cache.Add(Generate(cache.Count + 1, cache.Count > 0 ? cache[cache.Count - 1] : null));
            return cache[level - 1];
        }

        public static BossDef Doorman => Get(1);

        // ---- generation ----

        static readonly BossMech[] AllMechs =
            { BossMech.Summon, BossMech.Shield, BossMech.Charge, BossMech.Barrage, BossMech.Slam, BossMech.Cloak, BossMech.Enrage };

        // One new mechanic at a time through the first nine levels.
        static readonly BossMech[] Ramp =
        {
            BossMech.None,
            BossMech.Slam, BossMech.Charge, BossMech.Summon, BossMech.Enrage, BossMech.Barrage, BossMech.Shield, BossMech.Cloak,
            BossMech.Charge | BossMech.Summon, BossMech.Shield | BossMech.Barrage
        };

        static BossDef Generate(int level, BossDef prev)
        {
            if (level == 1) return Doorman1();
            if (level % 10 == 0) return Major(level);

            var rng = new System.Random(level * 7919 + 13);
            BossMech mechs = MechsFor(level, rng);
            var pool = ArchetypePool(level);

            BossDef def = null;
            for (int tries = 0; tries < 16; tries++)
            {
                var arch = pool[rng.Next(pool.Count)];
                if (prev != null && arch == prev.Archetype && pool.Count > 1) continue;
                def = Build(level, arch, mechs, BossUnique.None, rng);
                if (prev == null || def.Key != prev.Key) return def;
            }

            // Fallback: force a different combination.
            def = Build(level, pool[(prev != null ? ((int)prev.Archetype + 1) : 0) % pool.Count], mechs, BossUnique.None, rng);
            if (prev != null && def.Key == prev.Key) def = Build(level, def.Archetype, mechs ^ BossMech.Enrage, BossUnique.None, rng);
            return def;
        }

        static BossMech MechsFor(int level, System.Random rng)
        {
            if (level <= 9) return Ramp[level];

            int n = level < 14 ? 1 : level < 20 ? 2 : level < 31 ? (level % 3 == 0 ? 3 : 2) : level < 101 ? (level % 2 == 0 ? 3 : 2) : level < 201 ? (level % 4 == 0 ? 2 : 3) : 3;
            var picks = new List<BossMech>(AllMechs);
            BossMech m = BossMech.None;
            for (int i = 0; i < n; i++)
            {
                int k = rng.Next(picks.Count);
                m |= picks[k];
                picks.RemoveAt(k);
            }
            return m;
        }

        static List<BossBody> ArchetypePool(int level)
        {
            int tier = (level - 1) / 10;
            var p = new List<BossBody> { BossBody.Human, BossBody.Beast };
            if (tier >= 1) p.Add(BossBody.Hybrid);
            if (tier >= 2) p.Add(BossBody.Mech);
            if (tier >= 15) { p.Add(BossBody.Alien); p.Add(BossBody.Alien); } // the reveal comes midway up the tower (tier 15), not before
            return p;
        }

        // Level 1: the Doorman from milestone 2, now a recipe with a single mechanic (the ground slam).
        static BossDef Doorman1()
        {
            var def = new BossDef
            {
                Level = 1, Name = "DUTCH VARGA", Title = "THE DOORMAN",
                Intro = "Nobody gets up the stairs without paying the toll.",
                Archetype = BossBody.Human, Set = AttackSet.Brawler, Mechs = BossMech.Slam, Look = BossLook.Plain,
                Minion = Enemies.Thug
            };
            def.Body = Body("Dutch Varga", BossBody.Human, BossLook.Plain, 1, 520f,
                new Color(0.58f, 0.43f, 0.35f), new Color(0.45f, 0.08f, 0.1f), new Color(0.1f, 0.1f, 0.12f), new Color(0.75f, 0.58f, 0.2f));
            BossAttacks.Build(def, false);
            return def;
        }

        static BossDef Major(int level)
        {
            int n = (level / 10) % 3; // 1 = bodyguards, 2 = crossfire, 0 = overclock
            var rng = new System.Random(level * 104729 + 7);
            BossDef def;

            if (level == 10)
            {
                def = Build(level, BossBody.Human, BossMech.Slam | BossMech.Charge, BossUnique.Bodyguards, rng, AttackSet.Heavy, BossLook.Rust);
                def.Name = "SAL MARROW"; def.Title = "THE LANDLORD"; def.Intro = "Everyone on this block pays rent to me.";
            }
            else if (level == 20)
            {
                def = Build(level, BossBody.Human, BossMech.Barrage | BossMech.Cloak, BossUnique.Crossfire, rng, AttackSet.Gunner, BossLook.Plain);
                def.Name = "ELSA VOSS"; def.Title = "THE CROSSFIRE"; def.Intro = "Every roof is a firing line.";
            }
            else if (level == 30)
            {
                def = Build(level, BossBody.Mech, BossMech.Slam | BossMech.Charge | BossMech.Summon, BossUnique.Overclock, rng, AttackSet.Heavy, BossLook.Rust);
                def.Name = "THE FOREMAN"; def.Title = "OVERCLOCK"; def.Intro = "Shift never ends.";
            }
            else
            {
                var m = Authored[level / 10 - 1];
                def = Build(level, m.Body, m.Mechs, m.Unique, rng, m.Set, m.Look);
                def.Name = m.Name; def.Title = m.Title; def.Intro = m.Intro;
            }

            def.Body.Name = def.Name;
            def.Phases = 3;
            def.Body.Hp *= 2.4f;
            def.SummonAt = Array.Empty<float>();
            def.EnrageAt = 0f;
            if (def.HasU(BossUnique.Bodyguards))
            {
                def.Guards = level <= 30 ? new[]
                {
                    new[] { Enemies.Thug, Enemies.Thug },
                    new[] { Enemies.Knife, Enemies.Thug },
                    new[] { Enemies.Bruiser }
                } : GuardSet(level);
            }
            else if (def.HasU(BossUnique.Decoys))
            {
                var echo = Echo(def.Body);
                def.Guards = new[] { new EnemyDef[0], new[] { echo, echo }, new[] { echo, echo, echo } };
            }
            // A major introduces its mechanics one per phase: the first is live at once, the rest unlock later.
            BossAttacks.Build(def, true);
            return def;
        }

        // ---- authored majors (levels 40 to 300; 10, 20 and 30 are above) ----

        struct MajorRow
        {
            public string Name, Title, Intro;
            public BossBody Body; public AttackSet Set; public BossMech Mechs; public BossUnique Unique; public BossLook Look;
        }

        const BossMech Sl = BossMech.Slam, Ch = BossMech.Charge, Su = BossMech.Summon, Ba = BossMech.Barrage, Cl = BossMech.Cloak, Sh = BossMech.Shield;
        const BossUnique Bg = BossUnique.Bodyguards, Cf = BossUnique.Crossfire, Oc = BossUnique.Overclock, St = BossUnique.Stormfront, Dc = BossUnique.Decoys, Sp = BossUnique.Siphon;

        static MajorRow M(string name, string title, string intro, BossBody b, AttackSet set, BossMech m, BossUnique u, BossLook look)
            => new MajorRow { Name = name, Title = title, Intro = intro, Body = b, Set = set, Mechs = m, Unique = u, Look = look };

        // Index = level / 10 - 1. Entries 0 to 2 are placeholders: those three majors are built in Major() above.
        static readonly MajorRow[] Authored =
        {
            default, default, default,
            M("MADAME CASTILE", "THE COLLECTOR", "Debts are collected in full.", BossBody.Human, AttackSet.Blades, Ch | Cl, Sp, BossLook.Plain),
            M("BRAM OKORO", "THE SIGNALMAN", "The line runs where I say.", BossBody.Human, AttackSet.Gunner, Ba | Sh, St, BossLook.Rust),
            M("MOTHER GNASH", "QUEEN OF THE SEWERS", "Mine are everywhere.", BossBody.Beast, AttackSet.Claws, Su | Ch, Dc, BossLook.Bone),
            M("JOSS PIKE", "THE CAPTAIN", "The market closes when I say.", BossBody.Human, AttackSet.Brawler, Sl | Su, Bg, BossLook.Neon),
            M("WREN LINDQVIST", "THE GARDENER", "Everything that grows here is mine.", BossBody.Hybrid, AttackSet.Blades, Cl | Ba, St, BossLook.Chrome),
            M("UNIT 90 HAULER", "THE DOCKMASTER", "Nothing leaves without my stamp.", BossBody.Mech, AttackSet.Heavy, Sl | Ch | Su, Oc, BossLook.Rust),
            M("ISIDORE HAAS", "THE HOST", "Welcome. Stay as long as you can.", BossBody.Human, AttackSet.Gunner, Ba | Cl | Sh, Cf, BossLook.Neon),
            M("BLACK MAW", "THE FREIGHT BARON", "Everything moves through me.", BossBody.Beast, AttackSet.Claws, Ch | Sl, Sp, BossLook.Rust),
            M("MARA VANCE", "THE CHEMIST", "I know what is in your blood.", BossBody.Hybrid, AttackSet.Blades, Sh | Su, Dc, BossLook.Chrome),
            M("OLD BRINDLE", "THE DROWNED", "The water keeps what it takes.", BossBody.Beast, AttackSet.Claws, Su | Cl, St, BossLook.Bone),
            M("TOBIAS STRAND", "THE HOUSE", "The house always wins.", BossBody.Human, AttackSet.Gunner, Ba | Su, Bg, BossLook.Plain),
            M("THE TREASURER", "KEEPER OF THE VAULT", "Your daughter was the price. The buyer pays well.", BossBody.Hybrid, AttackSet.Heavy, Sl | Sh | Ba, Cf, BossLook.Chrome),
            M("THE HANDLER", "FIRST CONTACT", "You were never meant to see us.", BossBody.Alien, AttackSet.Claws, Ch | Su, Dc, BossLook.Chitin),
            M("THE GROWER", "KEEPER OF THE GREENHOUSE", "Everything here is cultivated.", BossBody.Alien, AttackSet.Blades, Cl | Sl, St, BossLook.Chitin),
            M("HONOUR GUARD PRIME", "FIRST BLADE", "Few reach me. None leave.", BossBody.Alien, AttackSet.Blades, Ch | Ba | Sh, Sp, BossLook.Neon),
            M("WARDEN ALPHA", "THE WALL", "Nothing passes the wall.", BossBody.Alien, AttackSet.Heavy, Sl | Sh | Su, Bg, BossLook.Bone),
            M("THE QUIET ONE", "THE SILENCE", "...", BossBody.Alien, AttackSet.Claws, Cl | Ba | Ch, Cf, BossLook.Neon),
            M("CHIEF RESEARCHER", "THE SURGEON", "You will make a fine specimen.", BossBody.Hybrid, AttackSet.Gunner, Ba | Sh | Su, St, BossLook.Chrome),
            M("THE BREEDER", "MOTHER OF THE HATCHERY", "There are always more.", BossBody.Alien, AttackSet.Claws, Su | Sl | Ch, Dc, BossLook.Chitin),
            M("UNIT 230 WARDEN", "THE LINE WARDEN", "The line holds.", BossBody.Mech, AttackSet.Heavy, Sl | Ba | Sh, Oc, BossLook.Chrome),
            M("THE NEST KEEPER", "THE SWARM", "We are many.", BossBody.Alien, AttackSet.Heavy, Sl | Su | Cl, Sp, BossLook.Bone),
            M("UNIT 250 SENTRY", "CORE GUARD", "Core integrity is not negotiable.", BossBody.Mech, AttackSet.Gunner, Ba | Ch | Sh, Cf, BossLook.Neon),
            M("ODELL ROURKE", "THE EXECUTIVE", "I was paid to stop you at the door.", BossBody.Human, AttackSet.Blades, Cl | Ch | Su, Bg, BossLook.Plain),
            M("SABLE MOREAU", "THE BRIDGE KEEPER", "Nothing crosses without a toll.", BossBody.Hybrid, AttackSet.Heavy, Ch | Sl | Ba, St, BossLook.Rust),
            M("CATO BRANDT", "THE CHAIRMAN", "Sit. The meeting is not over.", BossBody.Human, AttackSet.Gunner, Ba | Sh | Cl, Dc, BossLook.Chrome),
            M("VOR-SHEK", "THE ENVOY", "Our arrangement ends tonight.", BossBody.Alien, AttackSet.Blades, Cl | Su | Ba, Sp, BossLook.Neon),
            M("THE LEADER", "WHO ORDERED IT", "You climbed for a child. I climbed for a world.", BossBody.Hybrid, AttackSet.Blades, Sl | Ba | Cl, Oc | Sp | St, BossLook.Neon),
        };

        static EnemyDef MinionFor(int level)
        {
            if (level < 11) return Enemies.Thug;
            if (level < 21) return Enemies.Knife;
            if (level < 41) return Enemies.Riot;
            if (level < 151) return level % 2 == 0 ? Enemies.ByKind(EnemyKind.Enforcer) : Enemies.ByKind(EnemyKind.Dog);
            return level % 2 == 0 ? Enemies.ByKind(EnemyKind.Crawler) : Enemies.ByKind(EnemyKind.Blade);
        }

        // Escorts of the Bodyguards unique in tier 4 and beyond: light, middle and heavy escorts for phases 1 to 3.
        static EnemyDef[][] GuardSet(int level)
        {
            if (level < 151)
                return new[]
                {
                    new[] { Enemies.ByKind(EnemyKind.Enforcer), Enemies.Riot },
                    new[] { Enemies.ByKind(EnemyKind.Enforcer), Enemies.Gunman, Enemies.Gunman },
                    new[] { Enemies.Bruiser, Enemies.ByKind(EnemyKind.Enforcer) }
                };
            return new[]
            {
                new[] { Enemies.ByKind(EnemyKind.Blade), Enemies.ByKind(EnemyKind.Crawler), Enemies.ByKind(EnemyKind.Crawler) },
                new[] { Enemies.ByKind(EnemyKind.Blade), Enemies.ByKind(EnemyKind.Spitter) },
                new[] { Enemies.ByKind(EnemyKind.AlienBrute) }
            };
        }

        // A weak copy of the boss for the Decoys unique: looks the same, hits like an ordinary enemy.
        static EnemyDef Echo(EnemyDef b)
        {
            var e = new EnemyDef
            {
                Name = b.Name + " (echo)", Kind = b.Kind, Look = b.Look, Hp = 70f, Speed = b.Speed * 1.1f, Size = b.Size * 0.85f, Radius = b.Radius * 0.8f,
                Standoff = b.Standoff, Gap = new Vector2(0.9f, 1.8f), Skin = b.Skin, Cloth = b.Cloth, Pants = b.Pants, Accent = b.Accent, Held = b.Held
            };
            foreach (var a in b.Attacks)
                if (a.Special == EnemySpecial.None && a.Weight > 0f && a.MinPhase == 0 && !a.Grab) { e.Attacks.Add(a); break; }
            if (e.Attacks.Count == 0) e.Attacks.Add(b.Attacks[0]);
            return e;
        }

        static BossDef Build(int level, BossBody arch, BossMech mechs, BossUnique unique, System.Random rng,
            AttackSet? forcedSet = null, BossLook? forcedLook = null)
        {
            var set = forcedSet ?? PickSet(arch, mechs, rng);
            var look = forcedLook ?? PickLook(arch, rng);
            var def = new BossDef
            {
                Level = level, Archetype = arch, Set = set, Mechs = mechs, Look = look, Unique = unique,
                Minion = MinionFor(level), MinionsPerSummon = 2 + level / 110
            };

            Names.Fill(def, rng);
            Color skin, cloth, pants, accent;
            Names.Colours(arch, rng, out skin, out cloth, out pants, out accent);
            float hp = 480f * (arch == BossBody.Mech ? 1.4f : arch == BossBody.Beast ? 0.85f : arch == BossBody.Hybrid ? 1.1f : 1f);
            def.Body = Body(def.Name, arch, look, level, hp, skin, cloth, pants, accent);
            if (set == AttackSet.Gunner) def.Body.Held = Weapons.Pistol;
            if ((mechs & BossMech.Shield) != 0) def.ShieldHp = 120f + level * 4f;
            BossAttacks.Build(def, false);
            return def;
        }

        static AttackSet PickSet(BossBody arch, BossMech mechs, System.Random rng)
        {
            if ((mechs & BossMech.Barrage) != 0 && arch != BossBody.Beast) return AttackSet.Gunner;
            switch (arch)
            {
                case BossBody.Beast: return AttackSet.Claws;
                case BossBody.Mech: return rng.Next(2) == 0 ? AttackSet.Heavy : AttackSet.Gunner;
                case BossBody.Alien: return rng.Next(2) == 0 ? AttackSet.Blades : AttackSet.Claws;
                case BossBody.Hybrid: return rng.Next(2) == 0 ? AttackSet.Blades : AttackSet.Heavy;
                default: return (AttackSet)rng.Next(0, 3); // Brawler, Blades or Heavy
            }
        }

        static BossLook PickLook(BossBody arch, System.Random rng)
        {
            BossLook[] opts;
            switch (arch)
            {
                case BossBody.Beast: opts = new[] { BossLook.Bone, BossLook.Rust, BossLook.Plain }; break;
                case BossBody.Hybrid: opts = new[] { BossLook.Chrome, BossLook.Neon, BossLook.Rust }; break;
                case BossBody.Mech: opts = new[] { BossLook.Chrome, BossLook.Rust, BossLook.Neon }; break;
                case BossBody.Alien: opts = new[] { BossLook.Chitin, BossLook.Bone, BossLook.Neon }; break;
                default: opts = new[] { BossLook.Plain, BossLook.Rust, BossLook.Bone }; break;
            }
            return opts[rng.Next(opts.Length)];
        }

        static EnemyDef Body(string name, BossBody arch, BossLook look, int level, float hp, Color skin, Color cloth, Color pants, Color accent)
        {
            float size, speed, armor, poise, radius;
            switch (arch)
            {
                case BossBody.Beast: size = 1.22f; speed = 2.6f; armor = 0.85f; poise = 60f; radius = 0.55f; break;
                case BossBody.Mech: size = 1.45f; speed = 1.6f; armor = 0.7f; poise = 130f; radius = 0.65f; break;
                case BossBody.Alien: size = 1.38f; speed = 2.3f; armor = 0.85f; poise = 80f; radius = 0.5f; break;
                case BossBody.Hybrid: size = 1.32f; speed = 2.2f; armor = 0.8f; poise = 90f; radius = 0.55f; break;
                default: size = 1.3f; speed = 1.9f; armor = 0.75f; poise = 90f; radius = 0.55f; break;
            }

            return new EnemyDef
            {
                Name = name, Kind = EnemyKind.Bruiser, Hp = hp, Speed = speed, Size = size, Radius = radius,
                Standoff = 1.6f, Gap = level < 5 ? new Vector2(0.9f, 1.8f) : new Vector2(0.6f, 1.3f),
                Armor = armor, Poise = poise,
                Skin = Looks.Tint(skin, look), Cloth = Looks.Tint(cloth, look), Pants = Looks.Tint(pants, look), Accent = Looks.Tint(accent, look)
            };
        }
    }

    // Material variants and the little silhouette props that make archetypes read at a glance.
    public static class Looks
    {
        public static Color Tint(Color c, BossLook look)
        {
            switch (look)
            {
                case BossLook.Rust: return Color.Lerp(c, new Color(0.55f, 0.25f, 0.1f), 0.35f);
                case BossLook.Chrome: { float g = (c.r + c.g + c.b) / 3f; return Color.Lerp(c, new Color(g + 0.18f, g + 0.2f, g + 0.26f), 0.6f); }
                case BossLook.Chitin: return Color.Lerp(c, new Color(0.12f, 0.1f, 0.18f), 0.55f);
                case BossLook.Bone: return Color.Lerp(c, new Color(0.78f, 0.74f, 0.66f), 0.4f);
                case BossLook.Neon: return Color.Lerp(c, new Color(0.06f, 0.08f, 0.14f), 0.5f);
                default: return c;
            }
        }

        static Color Glow(BossBody a, BossLook look)
        {
            if (look == BossLook.Neon) return new Color(0.2f, 0.9f, 1f);
            if (a == BossBody.Alien) return Palette.Wraith;
            if (a == BossBody.Hybrid) return new Color(0.3f, 0.95f, 0.9f);
            return Palette.Ember;
        }

        public static void Decorate(BossFighter b, BossDef d)
        {
            var chest = b.Puppet.Chest;
            var head = b.Puppet.Head;
            var dark = Tint(new Color(0.12f, 0.12f, 0.15f), d.Look);
            var glow = Glow(d.Archetype, d.Look);

            switch (d.Archetype)
            {
                case BossBody.Human:
                    Decor.Add(chest, PrimitiveType.Cube, new Vector3(0f, 0.52f, 0f), new Vector3(0.3f, 0.1f, 0.5f), dark);
                    break;
                case BossBody.Beast:
                    Decor.Add(chest, PrimitiveType.Sphere, new Vector3(-0.1f, 0.42f, 0f), new Vector3(0.42f, 0.3f, 0.56f), dark);
                    Decor.Add(head, PrimitiveType.Capsule, new Vector3(0f, 0.3f, 0.1f), new Vector3(0.06f, 0.12f, 0.06f), dark);
                    Decor.Add(head, PrimitiveType.Capsule, new Vector3(0f, 0.3f, -0.1f), new Vector3(0.06f, 0.12f, 0.06f), dark);
                    Decor.Add(head, PrimitiveType.Sphere, new Vector3(0.13f, 0.12f, 0.06f), Vector3.one * 0.04f, glow, true);
                    break;
                case BossBody.Mech:
                    Decor.Add(chest, PrimitiveType.Cube, new Vector3(0f, 0.5f, 0.3f), new Vector3(0.24f, 0.16f, 0.2f), dark);
                    Decor.Add(chest, PrimitiveType.Cube, new Vector3(0f, 0.5f, -0.3f), new Vector3(0.24f, 0.16f, 0.2f), dark);
                    Decor.Add(head, PrimitiveType.Cube, new Vector3(0.13f, 0.12f, 0f), new Vector3(0.05f, 0.07f, 0.2f), glow, true);
                    Decor.Add(head, PrimitiveType.Cylinder, new Vector3(-0.05f, 0.36f, 0.06f), new Vector3(0.02f, 0.18f, 0.02f), dark);
                    break;
                case BossBody.Hybrid:
                    Decor.Add(head, PrimitiveType.Cube, new Vector3(0.05f, 0.14f, 0.05f), new Vector3(0.14f, 0.2f, 0.1f), dark);
                    Decor.Add(head, PrimitiveType.Sphere, new Vector3(0.13f, 0.14f, 0.07f), Vector3.one * 0.05f, glow, true);
                    Decor.Add(chest, PrimitiveType.Sphere, new Vector3(0.17f, 0.25f, 0f), Vector3.one * 0.12f, glow, true);
                    break;
                case BossBody.Alien:
                    Decor.Add(head, PrimitiveType.Capsule, new Vector3(-0.04f, 0.22f, 0f), new Vector3(0.14f, 0.3f, 0.14f), d.Body.Skin);
                    Decor.Add(head, PrimitiveType.Sphere, new Vector3(0.13f, 0.12f, 0.06f), Vector3.one * 0.05f, glow, true);
                    Decor.Add(head, PrimitiveType.Sphere, new Vector3(0.13f, 0.12f, -0.06f), Vector3.one * 0.05f, glow, true);
                    break;
            }
        }
    }

    // Names, titles, intro lines and palettes. All characters here are original placeholders.
    static class Names
    {
        static readonly string[] First = { "Rook", "Ines", "Marlow", "Cato", "Bram", "Sable", "Tobias", "Wren", "Isidore", "Mara", "Joss", "Odell", "Ilse", "Teodor", "Nadia", "Hollis", "Perrin", "Corvin", "Delphine", "Anselm", "Greta", "Lazar", "Maren", "Quill" };
        static readonly string[] Last = { "Kessel", "Drummond", "Pike", "Okoro", "Lindqvist", "Brandt", "Moreau", "Haas", "Vance", "Strand", "Castile", "Rourke", "Falk", "Varga", "Soto", "Ashby", "Renner", "Dacosta", "Holm", "Ivers", "Kowal", "Lund", "Marsh", "Nkemelu" };
        static readonly string[] BeastNames = { "GRAVEL", "MONGREL KING", "SCRAPPER", "RAZORBACK", "SCARHIDE", "IRON JAW", "DUSTMAW", "HOLLOW EYE" };
        static readonly string[] BeastTag = { "THE FIRST", "OF THE PIT", "THE LAME", "THE LOUD", "THE OLD", "THE HUNGRY", "THE LEAN", "THE PALE" };
        static readonly string[] Syl = { "VOR", "SHEK", "ULL", "TAZ", "KRIN", "OSS", "VEH", "DRAAL", "ZIR", "MUUN", "THEK", "AUR" };
        static readonly string[] MechTag = { "LOADER", "WARDEN", "HAULER", "SENTRY", "BREAKER", "STEVEDORE" };

        static readonly Dictionary<AttackSet, string[]> Titles = new()
        {
            { AttackSet.Brawler, new[] { "THE ENFORCER", "THE COLLECTOR", "THE BOUNCER" } },
            { AttackSet.Blades, new[] { "THE CUTTER", "THE TAILOR", "THE RAZOR" } },
            { AttackSet.Heavy, new[] { "THE WRECKER", "THE ANVIL", "THE LANDLORD'S HAND" } },
            { AttackSet.Gunner, new[] { "THE MARKSMAN", "THE CLOSER", "THE DEADLINE" } },
            { AttackSet.Claws, new[] { "THE HOUND", "THE RAVAGER", "THE SCAVENGER" } }
        };

        static readonly Dictionary<BossMech, string> Lines = new()
        {
            { BossMech.Slam, "Floors are cheap to fix." },
            { BossMech.Charge, "Don't stand in the doorway." },
            { BossMech.Summon, "I never fight alone." },
            { BossMech.Enrage, "You have not seen me angry." },
            { BossMech.Barrage, "Run if you like. Bullets are faster." },
            { BossMech.Shield, "Nothing gets through this." },
            { BossMech.Cloak, "You won't see me coming." }
        };

        public static void Fill(BossDef d, System.Random rng)
        {
            switch (d.Archetype)
            {
                case BossBody.Beast: d.Name = BeastNames[rng.Next(BeastNames.Length)] + " " + BeastTag[rng.Next(BeastTag.Length)]; break;
                case BossBody.Alien: d.Name = Syl[rng.Next(Syl.Length)] + "-" + Syl[rng.Next(Syl.Length)] + (rng.Next(3) == 0 ? "-" + Syl[rng.Next(Syl.Length)] : ""); break;
                case BossBody.Mech: d.Name = "UNIT " + (10 + rng.Next(90)) + " " + MechTag[rng.Next(MechTag.Length)]; break;
                default: d.Name = (First[rng.Next(First.Length)] + " " + Last[rng.Next(Last.Length)]).ToUpper(); break;
            }
            var t = Titles[d.Set];
            d.Title = t[rng.Next(t.Length)];

            d.Intro = "This is my floor.";
            foreach (var m in new[] { BossMech.Cloak, BossMech.Shield, BossMech.Barrage, BossMech.Summon, BossMech.Charge, BossMech.Slam, BossMech.Enrage })
                if (d.Has(m)) { d.Intro = Lines[m]; break; }
        }

        public static void Colours(BossBody a, System.Random rng, out Color skin, out Color cloth, out Color pants, out Color accent)
        {
            float v = (float)rng.NextDouble();
            skin = new Color(0.5f + 0.18f * v, 0.38f + 0.12f * v, 0.3f + 0.1f * v);
            cloth = Color.HSVToRGB((float)rng.NextDouble(), 0.5f, 0.3f);
            pants = new Color(0.1f, 0.1f, 0.12f);
            accent = Color.HSVToRGB((float)rng.NextDouble(), 0.6f, 0.7f);

            switch (a)
            {
                case BossBody.Beast: skin = new Color(0.36f + 0.1f * v, 0.28f + 0.08f * v, 0.22f); break;
                case BossBody.Mech: skin = new Color(0.4f, 0.42f, 0.46f); pants = new Color(0.16f, 0.17f, 0.2f); break;
                case BossBody.Alien: skin = new Color(0.5f, 0.66f, 0.62f); break;
                case BossBody.Hybrid: skin = new Color(0.62f, 0.55f, 0.5f); break;
            }
        }
    }

    // The signature attack sets and the mechanic moves.
    static class BossAttacks
    {
        static readonly Pose Backhand = Pose.Make(-6, 0, 20, 100, 150, 20, 12, -10, -20, -15, -0.06f, -0.05f);
        static readonly Pose SwingEnd = Pose.Make(30, 0, 25, 100, 95, 10, 10, -12, -32, -10, 0.34f, -0.08f);
        static readonly Pose Punch = Pose.Make(25, 0, 25, 100, 95, 15, 10, -12, -30, -10, 0.3f, -0.08f);
        static readonly Pose SlamEnd = Pose.Make(35, 5, 70, 5, 70, 5, 10, -12, -35, -10, 0.38f, -0.2f);
        static readonly Pose Rush = Pose.Make(30, 10, -35, 40, -45, 50, 40, -30, -30, -40, 0.2f, -0.2f);

        static AttackData D(string name, float startup, float active, float recovery, float damage, Stagger kind,
            float reach, float lunge, float knock, Pose wind, Pose strike, bool heavy = false, bool unblockable = false)
        {
            return new AttackData
            {
                Name = name, Startup = startup, Active = active, Recovery = recovery, Damage = damage, Kind = kind,
                Reach = reach, Depth = 0.9f, Y0 = 0.5f, Y1 = 2.2f, Lunge = lunge, KnockX = knock,
                Hitstop = heavy ? 0.12f : 0.07f, Shake = heavy ? 0.3f : 0.14f, Heavy = heavy, Unblockable = unblockable,
                Wind = wind, Strike = strike
            };
        }

        public static void Build(BossDef def, bool major)
        {
            var list = def.Body.Attacks;
            list.Clear();
            AddSet(list, def.Set);

            // Mechanic moves. In a major each one unlocks a phase later than the one before.
            int order = 0;
            foreach (var m in new[] { BossMech.Slam, BossMech.Charge, BossMech.Summon, BossMech.Barrage, BossMech.Cloak })
            {
                if (!def.Has(m)) continue;
                var a = MechMove(m);
                a.MinPhase = major ? Mathf.Min(order, def.Phases - 1) : 0;
                list.Add(a);
                order++;
            }

            if (def.HasU(BossUnique.Crossfire))
            {
                list.Add(new EnemyAttack
                {
                    Data = D("Crossfire", 0.1f, 0.1f, 0.6f, 9, Stagger.Stagger, 0f, 0f, 2f, Poses.BothUp, Poses.BothUp),
                    Telegraph = 0.5f, MaxRange = 99f, Weight = 0.9f, Special = EnemySpecial.Crossfire, AnyLane = true, MinPhase = 1
                });
            }
        }

        static void AddSet(List<EnemyAttack> list, AttackSet set)
        {
            switch (set)
            {
                case AttackSet.Brawler:
                {
                    var finisher = new EnemyAttack
                    {
                        Data = D("Finisher", 0.1f, 0.12f, 0.55f, 18, Stagger.Knockdown, 1.8f, 0.5f, 5f, Poses.BothUp, SlamEnd, true),
                        Telegraph = 0.32f, MaxRange = 2f
                    };
                    var second = new EnemyAttack
                    {
                        Data = D("Cross", 0.06f, 0.1f, 0.3f, 11, Stagger.Stagger, 1.7f, 0.4f, 3f, Backhand, Punch),
                        Telegraph = 0.25f, MaxRange = 2f, Chain = finisher, ChainChance = 0.8f
                    };
                    list.Add(new EnemyAttack
                    {
                        Data = D("Hook", 0.1f, 0.12f, 0.3f, 11, Stagger.Stagger, 1.8f, 0.4f, 3f, Backhand, SwingEnd),
                        Telegraph = 0.6f, MaxRange = 2f, Weight = 1.6f, Chain = second, ChainChance = 0.85f
                    });
                    break;
                }
                case AttackSet.Blades:
                {
                    var follow = new EnemyAttack
                    {
                        Data = D("Slash 2", 0.05f, 0.08f, 0.28f, 8, Stagger.Flinch, 1.7f, 0.35f, 1.6f, Backhand, Punch),
                        Telegraph = 0.18f, MaxRange = 2f
                    };
                    list.Add(new EnemyAttack
                    {
                        Data = D("Slash", 0.05f, 0.08f, 0.28f, 9, Stagger.Flinch, 1.7f, 0.4f, 1.6f, Poses.Telegraph, Punch),
                        Telegraph = 0.4f, MaxRange = 2f, Weight = 1.4f, Chain = follow, ChainChance = 0.7f
                    });
                    list.Add(new EnemyAttack
                    {
                        Data = D("Dash Stab", 0.08f, 0.14f, 0.5f, 14, Stagger.Stagger, 1.4f, 3f, 3f, Poses.Telegraph, Punch),
                        Telegraph = 0.55f, MinRange = 2.2f, MaxRange = 5f, Weight = 1f
                    });
                    break;
                }
                case AttackSet.Heavy:
                    list.Add(new EnemyAttack
                    {
                        Data = D("Overhead", 0.1f, 0.14f, 0.7f, 20, Stagger.Knockdown, 1.9f, 0.45f, 5f, Poses.BothUp, SlamEnd, true, true),
                        Telegraph = 1.0f, MaxRange = 2.1f, Weight = 1f, Unblockable = true
                    });
                    list.Add(new EnemyAttack
                    {
                        Data = D("Sweep", 0.1f, 0.14f, 0.5f, 14, Stagger.Stagger, 2.1f, 0.4f, 4f, Backhand, SwingEnd, true),
                        Telegraph = 0.7f, MaxRange = 2.2f, Weight = 1.2f
                    });
                    list.Add(new EnemyAttack
                    {
                        Data = D("Bear Hug", 0.1f, 0.1f, 0.5f, 0, Stagger.Flinch, 1.6f, 0.5f, 0f, Poses.GrabHold, Poses.GrabHold),
                        Telegraph = 0.85f, MaxRange = 1.6f, Weight = 0.6f, Unblockable = true, Grab = true
                    });
                    break;
                case AttackSet.Gunner:
                    list.Add(new EnemyAttack
                    {
                        Data = D("Shot", 0.05f, 0.05f, 0.5f, 11, Stagger.Stagger, 0f, 0f, 2.5f, Poses.GunAim, Poses.GunRecoil),
                        Telegraph = 0.75f, MinRange = 3f, MaxRange = 10f, Weight = 1.3f, Shoot = true, ProjSpeed = 24f, LockTime = 0.25f
                    });
                    list.Add(new EnemyAttack
                    {
                        Data = D("Pistol Whip", 0.08f, 0.1f, 0.4f, 10, Stagger.Stagger, 1.7f, 0.3f, 3f, Poses.Telegraph, Punch),
                        Telegraph = 0.4f, MaxRange = 1.8f, Weight = 0.9f
                    });
                    break;
                case AttackSet.Claws:
                {
                    var third = new EnemyAttack
                    {
                        Data = D("Rake 3", 0.06f, 0.1f, 0.4f, 12, Stagger.Knockdown, 1.8f, 0.5f, 4f, Backhand, SwingEnd, true),
                        Telegraph = 0.2f, MaxRange = 2f
                    };
                    var second = new EnemyAttack
                    {
                        Data = D("Rake 2", 0.05f, 0.08f, 0.26f, 8, Stagger.Flinch, 1.7f, 0.3f, 1.6f, Backhand, Punch),
                        Telegraph = 0.18f, MaxRange = 2f, Chain = third, ChainChance = 0.7f
                    };
                    list.Add(new EnemyAttack
                    {
                        Data = D("Rake", 0.05f, 0.08f, 0.26f, 8, Stagger.Flinch, 1.7f, 0.4f, 1.6f, Poses.Telegraph, Punch),
                        Telegraph = 0.35f, MaxRange = 2f, Weight = 1.4f, Chain = second, ChainChance = 0.8f
                    });
                    list.Add(new EnemyAttack
                    {
                        Data = D("Pounce", 0.1f, 0.16f, 0.6f, 15, Stagger.Knockdown, 1.5f, 3.4f, 4f, Poses.Telegraph, Rush, true),
                        Telegraph = 0.55f, MinRange = 2.2f, MaxRange = 5.5f, Weight = 1.1f
                    });
                    break;
                }
            }
        }

        static EnemyAttack MechMove(BossMech m)
        {
            switch (m)
            {
                case BossMech.Slam:
                    return new EnemyAttack
                    {
                        Data = D("Ground Slam", 0.15f, 0.1f, 0.8f, 20, Stagger.Knockdown, 0f, 0f, 5f, Poses.BothUp, SlamEnd, true, true),
                        Telegraph = 1.0f, MaxRange = 3.2f, Weight = 0.9f, Unblockable = true, Special = EnemySpecial.Slam, AoeRadius = 3.2f
                    };
                case BossMech.Charge:
                    return new EnemyAttack
                    {
                        Data = D("Bull Rush", 0.1f, 0.9f, 0.7f, 18, Stagger.Knockdown, 1.3f, 0f, 6f, Rush, Rush, true, true),
                        Telegraph = 0.85f, MinRange = 3.4f, MaxRange = 10f, Weight = 1.1f, Unblockable = true, Special = EnemySpecial.Charge
                    };
                case BossMech.Summon:
                    return new EnemyAttack
                    {
                        Data = D("Call Backup", 0.1f, 0.1f, 0.4f, 0, Stagger.Flinch, 0f, 0f, 0f, Poses.BothUp, Poses.BothUp),
                        Telegraph = 0.9f, MaxRange = 99f, Weight = 0f, Special = EnemySpecial.Summon, AnyLane = true
                    };
                case BossMech.Barrage:
                    return new EnemyAttack
                    {
                        Data = D("Barrage", 0.1f, 0.1f, 0.5f, 8, Stagger.Stagger, 0f, 0f, 2f, Poses.GunAim, Poses.GunRecoil),
                        Telegraph = 0.4f, MinRange = 2.5f, MaxRange = 14f, Weight = 0.9f, Special = EnemySpecial.Barrage, AnyLane = true
                    };
                default: // Cloak: vanish, reappear behind the target, unblockable ambush
                    return new EnemyAttack
                    {
                        Data = D("Ambush", 0.05f, 0.12f, 0.55f, 16, Stagger.Stagger, 1.9f, 0.6f, 4f, Backhand, SwingEnd, false, true),
                        Telegraph = 0.3f, MaxRange = 99f, Weight = 0.8f, Unblockable = true, Special = EnemySpecial.Cloak, AnyLane = true
                    };
            }
        }
    }
}
