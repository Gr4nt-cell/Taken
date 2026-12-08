using UnityEngine;

namespace Taken
{
    public enum Theme { Street, Rooftop, Warehouse }

    // One tier of the tower: ten levels sharing an environment, an enemy mix, a music bed and a story thread.
    public class TierDef
    {
        public int Index;                 // 0-based
        public string Name;               // "TIER 1: THE STREET CREW"
        public Theme Theme;
        public string[] LevelNames;       // ten level names
        public Color Fog, Ambient, Moon;
        public float FogDensity, MoonIntensity;
        // Spawn weights per enemy kind (index = (int)EnemyKind). Zero means the tier never uses it.
        public float[] Mix;
        public WeaponDef[] Weapons;       // what lies on the floor
    }

    public static class Tiers
    {
        public const int PerTier = 10;
        public static readonly TierDef[] All;
        public static int Count => All.Length;

        static Tiers()
        {
            //                                Thug Knife Gun Bruiser Sniper Riot
            All = new[]
            {
                new TierDef
                {
                    Index = 0, Name = "TIER 1: THE STREET CREW", Theme = Theme.Street,
                    LevelNames = new[] { "THE STREET", "CORNER STORE", "BACK ALLEY", "PAWN ROW", "BUS DEPOT AMBUSH", "NEON ALLEY", "LAUNDRY LANE", "THE UNDERPASS", "LANDLORD'S STAIRS", "RENT DAY" },
                    Fog = Palette.Night, FogDensity = 0.018f, Ambient = new Color(0.22f, 0.19f, 0.3f),
                    Moon = new Color(0.55f, 0.6f, 0.9f), MoonIntensity = 0.9f,
                    Mix = new[] { 1.6f, 1f, 0.8f, 0.5f, 0f, 0f },
                    Weapons = new[] { Taken.Weapons.Pipe, Taken.Weapons.Bat, Taken.Weapons.Knife }
                },
                new TierDef
                {
                    Index = 1, Name = "TIER 2: THE ROOFTOPS", Theme = Theme.Rooftop,
                    LevelNames = new[] { "FIRE ESCAPE", "THE LEDGE", "TAR ROOF", "SKYLIGHTS", "WIND CORRIDOR", "ANTENNA FARM", "WATER TANKS", "BILLBOARD ROW", "THE HELIPAD", "CROSSFIRE" },
                    Fog = new Color(0.06f, 0.09f, 0.17f), FogDensity = 0.011f, Ambient = new Color(0.16f, 0.2f, 0.32f),
                    Moon = new Color(0.62f, 0.72f, 1f), MoonIntensity = 1.1f,
                    Mix = new[] { 0.8f, 1.4f, 1f, 0.5f, 0.9f, 0f },
                    Weapons = new[] { Taken.Weapons.Pipe, Taken.Weapons.Bat, Taken.Weapons.Knife, Taken.Weapons.Pistol }
                },
                new TierDef
                {
                    Index = 2, Name = "TIER 3: THE WAREHOUSES", Theme = Theme.Warehouse,
                    LevelNames = new[] { "LOADING DOCK", "COLD STORAGE", "THE FLOOR", "CONVEYORS", "CRATE MAZE", "FORKLIFT ROW", "CATWALKS", "FREIGHT ELEVATOR", "THE LOCKER ROOM", "THE FOREMAN'S SHIFT" },
                    Fog = new Color(0.1f, 0.09f, 0.07f), FogDensity = 0.02f, Ambient = new Color(0.26f, 0.22f, 0.2f),
                    Moon = new Color(0.9f, 0.75f, 0.55f), MoonIntensity = 0.55f,
                    Mix = new[] { 0.6f, 0.7f, 1f, 1f, 0.7f, 1.2f },
                    Weapons = new[] { Taken.Weapons.Bat, Taken.Weapons.Knife, Taken.Weapons.Pistol, Taken.Weapons.Pipe }
                }
            };
        }

        // Tiers beyond the ones authored so far (milestone 5) reuse the last until their own exist.
        public static TierDef For(int level) => All[Mathf.Min(All.Length - 1, (Mathf.Max(1, level) - 1) / PerTier)];
        public static int IndexOf(int level) => Mathf.Min(All.Length - 1, (Mathf.Max(1, level) - 1) / PerTier);
        public static string LevelName(int level)
        {
            var t = For(level);
            return t.LevelNames[(Mathf.Max(1, level) - 1) % PerTier];
        }
    }
}
