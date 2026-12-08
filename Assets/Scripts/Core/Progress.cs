using System.Collections.Generic;
using UnityEngine;

namespace Taken
{
    public class SkillDef
    {
        public string Id, Name, Branch, Desc;   // Desc says what one rank does
        public int Max = 5;
    }

    // What a cleared level paid out. Shown on the results screen.
    public struct Reward
    {
        public int Coins, Parts, Xp, SkillPoints, LevelUps;
        public bool FirstClear;
        public override string ToString()
        {
            var s = "+" + Coins + " coins   +" + Parts + " parts   +" + Xp + " XP";
            if (SkillPoints > 0) s += "   +" + SkillPoints + " skill point" + (SkillPoints > 1 ? "s" : "");
            if (LevelUps > 0) s += "\nLEVEL UP x" + LevelUps;
            if (FirstClear) s += "\nFirst clear bonus";
            return s;
        }
    }

    // The long-term save: wallet, XP, skills, weapon upgrades, armor, outfits and the bestiary. Everything is local (PlayerPrefs).
    // Rewards are generous and only ever come from playing: there is nothing to buy with real money.
    public static class Progress
    {
        const string K = "taken.p.";

        static int Get(string k, int d = 0) => PlayerPrefs.GetInt(K + k, d);
        static void Set(string k, int v) { PlayerPrefs.SetInt(K + k, v); PlayerPrefs.Save(); }

        // ---- wallet ----
        public static int Coins { get => Get("coins"); private set => Set("coins", Mathf.Max(0, value)); }
        public static int Parts { get => Get("parts"); private set => Set("parts", Mathf.Max(0, value)); }
        public static int SkillPoints { get => Get("sp"); private set => Set("sp", Mathf.Max(0, value)); }
        public static int Xp { get => Get("xp"); private set => Set("xp", value); }

        public const int MaxPlayerLevel = 60;
        public static int XpForLevel(int level) => level <= 1 ? 0 : Mathf.RoundToInt(70f * Mathf.Pow(level - 1, 1.55f));
        public static int PlayerLevel
        {
            get
            {
                int xp = Xp, l = 1;
                while (l < MaxPlayerLevel && xp >= XpForLevel(l + 1)) l++;
                return l;
            }
        }

        // ---- skills ----
        public static readonly SkillDef[] Skills =
        {
            new SkillDef { Id = "fists", Name = "Iron Fists", Branch = "MELEE", Desc = "+6% melee damage" },
            new SkillDef { Id = "will", Name = "Iron Will", Branch = "MELEE", Desc = "+6% maximum health" },
            new SkillDef { Id = "breaker", Name = "Breaker", Branch = "MELEE", Desc = "+8% heavy attack damage" },
            new SkillDef { Id = "aim", Name = "Steady Hands", Branch = "FIREARMS", Desc = "+6% gun damage" },
            new SkillDef { Id = "pockets", Name = "Deep Pockets", Branch = "FIREARMS", Desc = "+10% ammo per gun" },
            new SkillDef { Id = "draw", Name = "Quick Draw", Branch = "FIREARMS", Desc = "-6% time between shots" },
            new SkillDef { Id = "fury", Name = "Fury Engine", Branch = "SURVIVAL", Desc = "+10% fury from hits" },
            new SkillDef { Id = "breath", Name = "Second Breath", Branch = "SURVIVAL", Desc = "Regain health when left alone" },
            new SkillDef { Id = "mastery", Name = "Weapon Mastery", Branch = "SURVIVAL", Desc = "+10% weapon durability" },
        };

        public static int Rank(string id) => Get("sk." + id);
        public static bool CanRaise(SkillDef s) => SkillPoints > 0 && Rank(s.Id) < s.Max;
        public static bool Raise(SkillDef s)
        {
            if (!CanRaise(s)) return false;
            SkillPoints -= 1;
            Set("sk." + s.Id, Rank(s.Id) + 1);
            return true;
        }

        public static float MeleeMul => 1f + 0.06f * Rank("fists");
        public static float HeavyMul => 1f + 0.08f * Rank("breaker");
        public static float HpMul => 1f + 0.06f * Rank("will");
        public static float GunMul => 1f + 0.06f * Rank("aim");
        public static float AmmoMul => 1f + 0.1f * Rank("pockets");
        public static float CooldownMul => 1f - 0.06f * Rank("draw");
        public static float FuryMul => 1f + 0.1f * Rank("fury");
        public static float RegenPerSecond => 0.6f * Rank("breath");      // after a few quiet seconds
        public static float DurabilityMul => 1f + 0.1f * Rank("mastery");

        // ---- weapon upgrades (spend weapon parts) ----
        public const int MaxWeaponLevel = 5;
        public static int WeaponLevel(string name) => Get("wl." + name);
        public static int UpgradeParts(int level) => new[] { 2, 3, 5, 8, 12 }[Mathf.Clamp(level, 0, 4)];
        public static int UpgradeCoins(int level) => 100 * (level + 1) * (level + 1);
        public static bool CanUpgrade(WeaponDef d) => WeaponLevel(d.Name) < MaxWeaponLevel && Parts >= UpgradeParts(WeaponLevel(d.Name)) && Coins >= UpgradeCoins(WeaponLevel(d.Name));
        public static bool Upgrade(WeaponDef d)
        {
            if (!CanUpgrade(d)) return false;
            int l = WeaponLevel(d.Name);
            Parts -= UpgradeParts(l);
            Coins -= UpgradeCoins(l);
            Set("wl." + d.Name, l + 1);
            return true;
        }
        public static float WeaponDamageMul(WeaponDef d) => 1f + 0.08f * WeaponLevel(d.Name);
        public static int UsesFor(WeaponDef d)
        {
            float m = (1f + 0.1f * WeaponLevel(d.Name)) * (d.Kind == WeaponKind.Gun ? AmmoMul : DurabilityMul);
            return Mathf.Max(1, Mathf.RoundToInt(d.Uses * m));
        }

        // ---- armor (coins): each level takes 5 percent off damage taken ----
        public const int MaxArmor = 5;
        public static int ArmorLevel => Get("armor");
        public static int ArmorCost(int level) => 300 * (1 << Mathf.Clamp(level, 0, 5));
        public static bool BuyArmor()
        {
            int l = ArmorLevel;
            if (l >= MaxArmor || Coins < ArmorCost(l)) return false;
            Coins -= ArmorCost(l);
            Set("armor", l + 1);
            return true;
        }
        public static float ArmorMul => 1f - 0.05f * ArmorLevel;

        // ---- supplies: one-use items, bought with coins, used automatically at the start of the next level ----
        public const int MaxSupply = 3;
        public static readonly string[] SupplyIds = { "medkit", "adrenaline" };
        public static string SupplyName(string id) => id == "medkit" ? "Medkit" : "Adrenaline";
        public static string SupplyDesc(string id) => id == "medkit" ? "Heals half your health once, the first time you drop below a quarter." : "Start with full fury and gain fury 50% faster for this level.";
        public static int SupplyCost(string id) => id == "medkit" ? 150 : 200;
        public static int Supply(string id) => Get("sup." + id);
        public static bool BuySupply(string id)
        {
            if (Supply(id) >= MaxSupply || Coins < SupplyCost(id)) return false;
            Coins -= SupplyCost(id);
            Set("sup." + id, Supply(id) + 1);
            return true;
        }
        public static bool TakeSupply(string id)
        {
            if (Supply(id) <= 0) return false;
            Set("sup." + id, Supply(id) - 1);
            return true;
        }

        // ---- outfits: one colourway per cleared tier ----
        public static string[] OutfitNames;
        static Color[] outfitColors;

        static void BuildOutfits()
        {
            if (OutfitNames != null) return;
            OutfitNames = new string[Tiers.Count + 1];
            outfitColors = new Color[Tiers.Count + 1];
            OutfitNames[0] = "Marcus (default)";
            outfitColors[0] = new Color(0.16f, 0.18f, 0.22f);
            for (int i = 0; i < Tiers.Count; i++)
            {
                OutfitNames[i + 1] = "Tier " + (i + 1) + ": " + Tiers.All[i].Rank;
                var m = Tiers.All[i].Moon;
                outfitColors[i + 1] = new Color(m.r * 0.3f + 0.05f, m.g * 0.3f + 0.05f, m.b * 0.3f + 0.05f);
            }
        }

        public static int OutfitCount { get { BuildOutfits(); return OutfitNames.Length; } }
        public static int Outfit { get => Mathf.Clamp(Get("outfit"), 0, OutfitCount - 1); set => Set("outfit", value); }
        public static bool OutfitUnlocked(int i) => i == 0 || SaveData.Unlocked > i * Tiers.PerTier;   // tier i cleared
        public static string OutfitName(int i) { BuildOutfits(); return OutfitNames[i]; }
        public static Color OutfitColor(int i) { BuildOutfits(); return outfitColors[i]; }
        public static void CycleOutfit()
        {
            int n = OutfitCount;
            for (int step = 1; step <= n; step++)
            {
                int i = (Outfit + step) % n;
                if (OutfitUnlocked(i)) { Outfit = i; return; }
            }
        }

        // ---- bestiary and weapon codex ----
        public static int Kills(EnemyKind k) => Get("kills." + k);
        public static void RecordKill(EnemyKind k) { Set("kills." + k, Kills(k) + 1); }
        public static bool Seen(EnemyKind k) => Kills(k) > 0;
        public static bool WeaponSeen(string name) => Get("seen." + name) > 0;
        public static void RecordWeapon(string name) { if (!WeaponSeen(name)) Set("seen." + name, 1); }

        // ---- rewards ----
        static float ModeMul => Balance.Mode == Difficulty.Easy ? 0.8f : Balance.Mode == Difficulty.Hard ? 1.3f : Balance.Mode == Difficulty.Nightmare ? 1.7f : 1f;

        // Pays out a cleared level. `stars` is this run's rating. The first clear pays double; replays pay half but still count.
        public static Reward Award(LevelDef def, int stars)
        {
            int L = def.Level;
            int oldStars = SaveData.Stars(def.Index);
            bool first = def.Daily ? !SaveData.DailyDone : (oldStars == 0 && !SaveData.Cleared(def.Index));
            float mul = first ? 2f : 0.5f;
            bool x2 = def.Bonus || def.Daily;
            var r = new Reward
            {
                FirstClear = first,
                Coins = Mathf.RoundToInt((40 + 3 * L + 15 * stars + (first ? 120 : 0)) * mul * ModeMul * (x2 ? 2f : 1f)),
                Parts = Mathf.Max(1, Mathf.RoundToInt((1 + L / 30f + (def.Boss != null && def.Boss.Major ? 2f : 0f)) * (first ? 1.5f : 1f) * (x2 ? 2f : 1f))),
                Xp = Mathf.RoundToInt((30 + 2 * L + (def.Boss != null && def.Boss.Major ? 100 : 0)) * (first ? 1.5f : 0.75f) * ModeMul)
            };

            int levelBefore = PlayerLevel;
            Coins += r.Coins;
            Parts += r.Parts;
            Xp += r.Xp;
            r.LevelUps = PlayerLevel - levelBefore;
            r.SkillPoints = r.LevelUps;
            if (stars == 3 && oldStars < 3) r.SkillPoints += 1;   // a perfect first-time rating pays a point
            SkillPoints += r.SkillPoints;
            return r;
        }

        public static void Grant(int coins, int parts, int xp)
        {
            int before = PlayerLevel;
            Coins += coins; Parts += parts; Xp += xp;
            SkillPoints += PlayerLevel - before;
        }
    }
}
