using System.Collections.Generic;
using UnityEngine;

namespace Taken
{
    public enum Theme { Street, Rooftop, Warehouse, Alley, Subway, Sewer, Lab, Hive, Penthouse }

    // One tier of the tower: ten levels sharing an environment, an enemy mix, a music bed and a story thread.
    public class TierDef
    {
        public int Index;                 // 0-based
        public string Name;               // "TIER 1: THE STREET CREW"
        public string Rank;               // the rung of the syndicate it represents
        public Theme Theme;
        public string[] LevelNames;       // ten level names
        public Color Fog, Ambient, Moon;
        public float FogDensity, MoonIntensity;
        // Spawn weights per enemy kind (index = (int)EnemyKind). Zero means the tier never uses it.
        public float[] Mix;
        public WeaponDef[] Weapons;       // what lies on the floor
        public HazardKind Hazard;         // what the floor does in levels 101+
    }

    // The tower: 30 tiers of 10 levels. Everything here is data. The level factory turns it into waves.
    public static class Tiers
    {
        public const int PerTier = 10;
        public static readonly TierDef[] All;
        public static int Count => All.Length;

        // name, rank, theme, mix ("Kind:weight ..."), tint (blended into the theme palette)
        struct Row { public string Name, Rank; public Theme Theme; public string Mix; public Color Tint; public float TintAmt; }

        static Row R(string name, string rank, Theme th, string mix, Color? tint = null, float amt = 0.3f)
            => new Row { Name = name, Rank = rank, Theme = th, Mix = mix, Tint = tint ?? Color.black, TintAmt = tint.HasValue ? amt : 0f };

        static readonly Color Cold = new Color(0.1f, 0.2f, 0.5f), Warm = new Color(0.5f, 0.28f, 0.1f), Green = new Color(0.1f, 0.5f, 0.3f),
            Violet = new Color(0.4f, 0.12f, 0.5f), Red = new Color(0.5f, 0.1f, 0.12f), Gold = new Color(0.55f, 0.45f, 0.15f), Teal = new Color(0.05f, 0.45f, 0.5f);

        static readonly Row[] Rows =
        {
            R("THE STREET CREW", "Street crew", Theme.Street, "Thug:1.6 Knife:1 Gunman:.8 Bruiser:.5 Dog:.6"),
            R("THE ROOFTOPS", "Lookouts", Theme.Rooftop, "Thug:.8 Knife:1.4 Gunman:1 Bruiser:.5 Sniper:.9 Dog:.5"),
            R("THE WAREHOUSES", "Foremen", Theme.Warehouse, "Thug:.6 Knife:.7 Gunman:1 Bruiser:1 Sniper:.7 Riot:1.2 Dog:.4"),
            R("THE BACK ALLEYS", "Collectors", Theme.Alley, "Thug:1 Knife:1.2 Gunman:.7 Bruiser:.6 Dog:1 Panther:1 Riot:.6", Warm),
            R("THE TUNNELS", "Tunnel runners", Theme.Subway, "Thug:.8 Knife:1 Gunman:1.2 Bruiser:.8 Sniper:.6 Riot:.8 Panther:.6 Enforcer:1"),
            R("THE SEWERS", "Sewer rats", Theme.Sewer, "Thug:.6 Knife:.8 Gunman:.6 Bruiser:.6 Dog:.8 Panther:.4 Enforcer:.6 Snake:1.4 Spider:1"),
            R("THE NIGHT MARKET", "Market captains", Theme.Street, "Thug:1 Knife:1.2 Gunman:1 Bruiser:.7 Sniper:.7 Riot:.7 Dog:.6 Enforcer:.9 Panther:.5", Red),
            R("THE SKY GARDENS", "Garden guard", Theme.Rooftop, "Knife:1 Gunman:1.2 Sniper:1.2 Bruiser:.6 Riot:.6 Panther:.8 Enforcer:1", Green),
            R("THE DOCKS", "Dockmasters", Theme.Warehouse, "Thug:1.2 Knife:.8 Gunman:.9 Bruiser:1.2 Riot:1 Dog:.6 Enforcer:.9 Snake:.3", Cold),
            R("THE CELLAR CLUBS", "Club owners", Theme.Alley, "Thug:.7 Knife:1.2 Gunman:1 Sniper:.6 Riot:.8 Panther:.9 Enforcer:1.2 Dog:.7", Violet),
            R("THE FREIGHT LINE", "Freight barons", Theme.Subway, "Gunman:1.2 Bruiser:1 Riot:1 Enforcer:1.2 Dog:.9 Panther:.8 Snake:.5 Spider:.5", Warm),
            R("THE SMUGGLER LABS", "Chemists", Theme.Lab, "Gunman:1.2 Sniper:1 Riot:1.2 Enforcer:1.4 Bruiser:.8 Knife:.6", Teal),
            R("THE DROWNED QUARTER", "Drowned quarter", Theme.Sewer, "Snake:1.4 Spider:1.4 Dog:.9 Panther:.9 Enforcer:.9 Bruiser:.8 Knife:.5", Cold),
            R("THE CASINO FLOOR", "House managers", Theme.Penthouse, "Gunman:1.4 Sniper:1.2 Enforcer:1.4 Riot:1 Knife:1 Bruiser:.7 Panther:.5", Red),
            R("THE VAULT", "Treasurers", Theme.Lab, "Enforcer:1.5 Riot:1.3 Sniper:1.2 Bruiser:1.2 Gunman:1.2 Panther:.6", Gold),
            R("FIRST CONTACT", "Handlers", Theme.Hive, "Crawler:1.8 Enforcer:1 Gunman:.8 Riot:.8 Bruiser:.8 Panther:.4", Teal, 0.2f),
            R("THE GREENHOUSE", "Growers", Theme.Hive, "Crawler:1.4 Spitter:1.2 Enforcer:1 Sniper:.8 Riot:.8 Bruiser:.8", Green),
            R("THE BLADE HALL", "Honour guard", Theme.Hive, "Crawler:1.2 Spitter:1 Blade:1.4 Enforcer:.9 Riot:.8 Bruiser:.7", Violet),
            R("THE WALL OF SHIELDS", "Wardens", Theme.Hive, "Crawler:1 Spitter:1 Blade:1 AlienBrute:1.4 Enforcer:.8 Riot:.6 Sniper:.6", Cold),
            R("THE QUIET FLOOR", "Silent ones", Theme.Hive, "Crawler:1 Spitter:1 Blade:1 AlienBrute:1 Stalker:1.4 Enforcer:.8 Sniper:.6", Violet),
            R("THE RESEARCH WING", "Researchers", Theme.Lab, "Crawler:1.4 Spitter:1 Blade:1.2 AlienBrute:1 Stalker:1 Enforcer:.8 Sniper:.5 Riot:.5", Green),
            R("THE HATCHERY", "Breeders", Theme.Hive, "Crawler:2 Spitter:1.2 Blade:1 AlienBrute:.8 Stalker:1 Enforcer:.6", Red),
            R("THE INFESTED LINE", "Line wardens", Theme.Sewer, "Crawler:1.6 Spitter:1.2 Blade:1.2 AlienBrute:1 Stalker:1.2 Sniper:.6 Enforcer:.6", Violet),
            R("THE NEST", "Nest keepers", Theme.Hive, "Crawler:1.6 Spitter:1.4 Blade:1.2 AlienBrute:1.2 Stalker:1.2 Enforcer:.6", Teal),
            R("THE CORE", "Core guard", Theme.Hive, "Crawler:1.4 Spitter:1.2 Blade:1.4 AlienBrute:1.4 Stalker:1.4 Enforcer:.8 Sniper:.6", Red),
            R("THE EXECUTIVE LOUNGE", "Executives", Theme.Penthouse, "Enforcer:1.4 Sniper:1 Riot:1 Blade:1 AlienBrute:.8 Stalker:.8 Spitter:.6 Gunman:.6", Gold),
            R("THE SKYBRIDGE", "Bridge guard", Theme.Rooftop, "Enforcer:1.2 Sniper:1.4 Blade:1.2 Stalker:1 Spitter:1 Crawler:.8 Panther:.5", Cold),
            R("THE BOARDROOM", "The board", Theme.Penthouse, "Enforcer:1.4 Riot:1.2 Blade:1.2 AlienBrute:1.2 Stalker:1 Sniper:1 Spitter:.8", Violet),
            R("THE INNER SANCTUM", "Inner circle", Theme.Lab, "Crawler:1 Spitter:1 Blade:1.4 AlienBrute:1.4 Stalker:1.4 Enforcer:1 Sniper:.8", Teal),
            R("THE PENTHOUSE", "The leader", Theme.Penthouse, "Enforcer:1.4 Blade:1.4 AlienBrute:1.4 Stalker:1.4 Spitter:1 Crawler:1 Sniper:1 Riot:.8", Gold),
        };

        // Name pools by theme. Tiers 1 to 3 have hand-written names; the rest draw ten from their theme's pool without repeats.
        static readonly Dictionary<Theme, string[]> Pools = new()
        {
            { Theme.Street, new[] { "CORNER STORE", "PAWN ROW", "BUS DEPOT", "NEON ALLEY", "LAUNDRY LANE", "UNDERPASS", "NOODLE STALLS", "TAXI RANK", "FRUIT CARTS", "LANTERN ROW", "RAIN MARKET", "PARKING DECK", "BOOKIE'S ROW", "THE BAZAAR" } },
            { Theme.Rooftop, new[] { "FIRE ESCAPE", "THE LEDGE", "TAR ROOF", "SKYLIGHTS", "WIND CORRIDOR", "ANTENNA FARM", "WATER TANKS", "BILLBOARD ROW", "HELIPAD", "SOLAR ARRAY", "ROOF GARDEN", "STEAM VENTS", "GLASS ATRIUM", "CRANE ARM" } },
            { Theme.Warehouse, new[] { "LOADING DOCK", "COLD STORAGE", "THE FLOOR", "CONVEYORS", "CRATE MAZE", "FORKLIFT ROW", "CATWALKS", "FREIGHT LIFT", "LOCKER ROOM", "PALLET YARD", "CONTAINER STACK", "WEIGHBRIDGE", "CRANE BAY", "NIGHT SHIFT" } },
            { Theme.Alley, new[] { "DEAD END", "BACK DOORS", "BIN YARD", "LAUNDRY LINES", "STAIR CUT", "SMOKE BREAK", "BROKEN LAMPS", "OFF-LICENSE", "RAT RUN", "THE NARROWS", "KITCHEN EXIT", "GRAFFITI WALL", "COURTYARD", "SCRAPYARD GATE" } },
            { Theme.Subway, new[] { "PLATFORM", "SIGNAL ROOM", "TRACK BED", "MAINTENANCE SPUR", "TURNSTILES", "STALLED TRAIN", "SERVICE TUNNEL", "SWITCH YARD", "LAST CARRIAGE", "DEPOT BAY", "CABLE RUN", "THE LOOP", "BYPASS", "DEEP STATION" } },
            { Theme.Sewer, new[] { "OUTFALL", "PUMP ROOM", "THE CULVERT", "SLUDGE CHANNEL", "GRATE WALK", "OLD AQUEDUCT", "VALVE HALL", "COLLECTOR", "FLOOD GATE", "BRICK VAULT", "SILT BANK", "THE DRAIN", "OVERFLOW", "RUSTED RING" } },
            { Theme.Lab, new[] { "CLEAN ROOM", "SAMPLE STORE", "OBSERVATION", "SERVER HALL", "DECON CORRIDOR", "COLD CHAIN", "SPECIMEN BAY", "AIRLOCK", "INCUBATORS", "ARCHIVE", "CONTROL ROOM", "TEST CELL", "PHARMACY", "CONTAINMENT" } },
            { Theme.Hive, new[] { "WEEPING WALL", "SPORE HALL", "THE RIBS", "GLOW GALLERY", "SILK DUCT", "BROOD ROW", "HOLLOW", "THE THROAT", "PULSE CHAMBER", "TENDRIL PASS", "CHITIN STAIRS", "THE CYST", "DRIP CAVERN", "SEVEN-DOT HALL" } },
            { Theme.Penthouse, new[] { "GRAND STAIR", "GOLD LIFT", "SMOKING ROOM", "THE ATRIUM", "TROPHY HALL", "WINE CELLAR", "GLASS CORRIDOR", "THE BALCONY", "PANIC ROOM", "ORCHID TERRACE", "SALON", "OFFICE ROW", "PRIVATE POOL", "SKY LOBBY" } },
        };

        static readonly Dictionary<Theme, (Color fog, Color amb, Color moon, float dens, float mi)> Base = new()
        {
            { Theme.Street, (Palette.Night, new Color(0.22f, 0.19f, 0.3f), new Color(0.55f, 0.6f, 0.9f), 0.018f, 0.9f) },
            { Theme.Rooftop, (new Color(0.06f, 0.09f, 0.17f), new Color(0.16f, 0.2f, 0.32f), new Color(0.62f, 0.72f, 1f), 0.011f, 1.1f) },
            { Theme.Warehouse, (new Color(0.1f, 0.09f, 0.07f), new Color(0.26f, 0.22f, 0.2f), new Color(0.9f, 0.75f, 0.55f), 0.02f, 0.55f) },
            { Theme.Alley, (new Color(0.07f, 0.06f, 0.09f), new Color(0.2f, 0.16f, 0.2f), new Color(0.7f, 0.5f, 0.5f), 0.024f, 0.6f) },
            { Theme.Subway, (new Color(0.06f, 0.08f, 0.08f), new Color(0.18f, 0.24f, 0.24f), new Color(0.6f, 0.9f, 0.8f), 0.022f, 0.5f) },
            { Theme.Sewer, (new Color(0.05f, 0.09f, 0.06f), new Color(0.16f, 0.24f, 0.16f), new Color(0.5f, 0.8f, 0.4f), 0.03f, 0.4f) },
            { Theme.Lab, (new Color(0.07f, 0.09f, 0.11f), new Color(0.26f, 0.3f, 0.34f), new Color(0.8f, 0.9f, 1f), 0.012f, 0.8f) },
            { Theme.Hive, (new Color(0.08f, 0.05f, 0.1f), new Color(0.24f, 0.14f, 0.28f), new Color(0.5f, 1f, 0.7f), 0.026f, 0.6f) },
            { Theme.Penthouse, (new Color(0.09f, 0.07f, 0.05f), new Color(0.3f, 0.24f, 0.18f), new Color(1f, 0.8f, 0.5f), 0.008f, 1.0f) },
        };

        static readonly string[][] Authored =
        {
            new[] { "THE STREET", "CORNER STORE", "BACK ALLEY", "PAWN ROW", "BUS DEPOT AMBUSH", "NEON ALLEY", "LAUNDRY LANE", "THE UNDERPASS", "LANDLORD'S STAIRS", "RENT DAY" },
            new[] { "FIRE ESCAPE", "THE LEDGE", "TAR ROOF", "SKYLIGHTS", "WIND CORRIDOR", "ANTENNA FARM", "WATER TANKS", "BILLBOARD ROW", "THE HELIPAD", "CROSSFIRE" },
            new[] { "LOADING DOCK", "COLD STORAGE", "THE FLOOR", "CONVEYORS", "CRATE MAZE", "FORKLIFT ROW", "CATWALKS", "FREIGHT ELEVATOR", "THE LOCKER ROOM", "THE FOREMAN'S SHIFT" },
        };

        static Tiers()
        {
            All = new TierDef[Rows.Length];
            for (int i = 0; i < Rows.Length; i++)
            {
                var r = Rows[i];
                var b = Base[r.Theme];
                var tier = new TierDef
                {
                    Index = i, Name = "TIER " + (i + 1) + ": " + r.Name, Rank = r.Rank, Theme = r.Theme,
                    Fog = Color.Lerp(b.fog, r.Tint * 0.25f, r.TintAmt), Ambient = Color.Lerp(b.amb, r.Tint * 0.7f + b.amb * 0.3f, r.TintAmt * 0.6f),
                    Moon = Color.Lerp(b.moon, Color.Lerp(b.moon, r.Tint + Color.white * 0.4f, 0.5f), r.TintAmt),
                    FogDensity = b.dens, MoonIntensity = b.mi,
                    Mix = ParseMix(r.Mix),
                    Weapons = Weapons.Pool(i),
                    Hazard = r.Theme switch { Theme.Sewer => HazardKind.Steam, Theme.Lab => HazardKind.Electric, Theme.Subway => HazardKind.Electric, Theme.Hive => HazardKind.Acid, Theme.Warehouse => HazardKind.Fire, _ => HazardKind.Steam }
                };
                tier.LevelNames = i < Authored.Length ? Authored[i] : Draw(r.Theme, i);
                All[i] = tier;
            }
        }

        static float[] ParseMix(string s)
        {
            var mix = new float[System.Enum.GetValues(typeof(EnemyKind)).Length];
            foreach (var tok in s.Split(' '))
            {
                if (tok.Length == 0) continue;
                var kv = tok.Split(':');
                mix[(int)System.Enum.Parse(typeof(EnemyKind), kv[0])] = float.Parse(kv[1], System.Globalization.CultureInfo.InvariantCulture);
            }
            return mix;
        }

        static string[] Draw(Theme th, int tierIndex)
        {
            var pool = new List<string>(Pools[th]);
            var rng = new System.Random(tierIndex * 977 + 13);
            var names = new string[PerTier];
            for (int k = 0; k < PerTier; k++)
            {
                int j = rng.Next(pool.Count);
                names[k] = pool[j];
                pool.RemoveAt(j);
            }
            return names;
        }

        public static TierDef For(int level) => All[IndexOf(level)];
        public static int IndexOf(int level) => Mathf.Clamp((Mathf.Max(1, level) - 1) / PerTier, 0, All.Length - 1);
        public static string LevelName(int level)
        {
            var t = For(level);
            return t.LevelNames[(Mathf.Max(1, level) - 1) % PerTier];
        }
    }
}
