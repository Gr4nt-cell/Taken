using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Taken
{
    // Everything the player spends and collects between fights, as nested menus on the shared menu overlay:
    // skills (melee, firearms, survival), weapon upgrades, armor, supplies, outfits, the bestiary and the weapon codex.
    public static class Armory
    {
        static string Wallet() => "COINS " + Progress.Coins + "     PARTS " + Progress.Parts + "     SKILL POINTS " + Progress.SkillPoints
            + "\nPLAYER LEVEL " + Progress.PlayerLevel + "   XP " + Progress.Xp + (Progress.PlayerLevel < Progress.MaxPlayerLevel ? "/" + Progress.XpForLevel(Progress.PlayerLevel + 1) : " (MAX)");

        static void Show(string title, string info, List<MenuEntry> items) => BrawlerHud.I?.OpenMenu(title, info, items, false, false);
        static void Refresh() => BrawlerHud.I?.SetMenuInfo(Wallet());

        // ---- armory ----

        public static void Open(Action back)
        {
            Action again = () => Open(back);
            Show("ARMORY", Wallet(), new List<MenuEntry>
            {
                new MenuEntry(() => "Skills   (" + Progress.SkillPoints + " points)", () => SkillBranches(again)),
                new MenuEntry("Melee weapons", () => WeaponList(WeaponKind.Melee, again)),
                new MenuEntry("Firearms", () => WeaponList(WeaponKind.Gun, again)),
                new MenuEntry(() => Progress.ArmorLevel >= Progress.MaxArmor ? "Armor plating: MAX (-25% damage taken)" : "Armor plating " + Progress.ArmorLevel + "/" + Progress.MaxArmor + "   " + Progress.ArmorCost(Progress.ArmorLevel) + " coins",
                    () => { if (Progress.BuyArmor()) { Sfx.Ping(); Refresh(); } else BrawlerHud.I?.Status(Progress.ArmorLevel >= Progress.MaxArmor ? "MAX" : "NOT ENOUGH COINS", Palette.Ash); }),
                new MenuEntry("Supplies", () => Supplies(again)),
                new MenuEntry(() => "Outfit: " + Progress.OutfitName(Progress.Outfit), () => Progress.CycleOutfit()),
                new MenuEntry("Back", back)
            });
        }

        // ---- skills ----

        static void SkillBranches(Action back)
        {
            Action again = () => SkillBranches(back);
            Show("SKILLS", Wallet() + "\nEarn skill points by levelling up and with a perfect first-time rating.", new List<MenuEntry>
            {
                new MenuEntry("Melee", () => SkillList("MELEE", again)),
                new MenuEntry("Firearms", () => SkillList("FIREARMS", again)),
                new MenuEntry("Survival", () => SkillList("SURVIVAL", again)),
                new MenuEntry("Back", back)
            });
        }

        static void SkillList(string branch, Action back)
        {
            var items = new List<MenuEntry>();
            foreach (var sk in Progress.Skills)
            {
                if (sk.Branch != branch) continue;
                var s = sk;
                items.Add(new MenuEntry(() => s.Name + "  " + Progress.Rank(s.Id) + "/" + s.Max + "   " + s.Desc,
                    () => { if (Progress.Raise(s)) { Sfx.Ping(); Refresh(); } else BrawlerHud.I?.Status(Progress.Rank(s.Id) >= s.Max ? "MAX" : "NO SKILL POINTS", Palette.Ash); }));
            }
            items.Add(new MenuEntry("Back", back));
            Show(branch, Wallet(), items);
        }

        // ---- weapon upgrades ----

        static void WeaponList(WeaponKind kind, Action back)
        {
            var items = new List<MenuEntry>();
            foreach (var d in Weapons.All)
            {
                if (d.Kind != kind) continue;
                var w = d;
                items.Add(new MenuEntry(() =>
                {
                    if (!Progress.WeaponSeen(w.Name)) return "???   (find it in the tower)";
                    int l = Progress.WeaponLevel(w.Name);
                    return w.Name + "  Lv " + l + "/" + Progress.MaxWeaponLevel + (l >= Progress.MaxWeaponLevel ? "  MAX" : "   " + Progress.UpgradeParts(l) + " parts + " + Progress.UpgradeCoins(l) + " coins");
                }, () =>
                {
                    if (!Progress.WeaponSeen(w.Name)) return;
                    if (Progress.Upgrade(w)) { Sfx.Ping(); Refresh(); }
                    else BrawlerHud.I?.Status(Progress.WeaponLevel(w.Name) >= Progress.MaxWeaponLevel ? "MAX" : "NEED MORE PARTS OR COINS", Palette.Ash);
                }));
            }
            items.Add(new MenuEntry("Back", back));
            Show(kind == WeaponKind.Melee ? "MELEE WEAPONS" : "FIREARMS", Wallet() + "\nEach level: +8% damage and +10% durability or ammo.", items);
        }

        // ---- supplies ----

        static void Supplies(Action back)
        {
            var items = new List<MenuEntry>();
            foreach (var id in Progress.SupplyIds)
            {
                var sid = id;
                items.Add(new MenuEntry(() => Progress.SupplyName(sid) + "  x" + Progress.Supply(sid) + "/" + Progress.MaxSupply + "   " + Progress.SupplyCost(sid) + " coins",
                    () => { if (Progress.BuySupply(sid)) { Sfx.Ping(); Refresh(); } else BrawlerHud.I?.Status("FULL OR NOT ENOUGH COINS", Palette.Ash); }));
            }
            items.Add(new MenuEntry("Back", back));
            Show("SUPPLIES", Wallet() + "\nUsed automatically at the start of the next level.\nMedkit: " + Progress.SupplyDesc("medkit") + "\nAdrenaline: " + Progress.SupplyDesc("adrenaline"), items);
        }

        // ---- codex: bestiary and weapons ----

        public static void Codex(Action back)
        {
            Action again = () => Codex(back);
            Show("CODEX", "Everything you have met in the tower.", new List<MenuEntry>
            {
                new MenuEntry("Bestiary: people", () => Bestiary("PEOPLE", new[] { EnemyKind.Thug, EnemyKind.Knife, EnemyKind.Gunman, EnemyKind.Bruiser, EnemyKind.Sniper, EnemyKind.Riot, EnemyKind.Enforcer }, again)),
                new MenuEntry("Bestiary: animals", () => Bestiary("ANIMALS", new[] { EnemyKind.Dog, EnemyKind.Panther, EnemyKind.Snake, EnemyKind.Spider }, again)),
                new MenuEntry("Bestiary: the buyers", () => Bestiary("THE BUYERS", new[] { EnemyKind.Crawler, EnemyKind.Spitter, EnemyKind.Blade, EnemyKind.AlienBrute, EnemyKind.Stalker }, again)),
                new MenuEntry("Weapon codex", () => WeaponCodex(again)),
                new MenuEntry("Back", back)
            });
        }

        static void Bestiary(string title, EnemyKind[] kinds, Action back)
        {
            var items = new List<MenuEntry>();
            foreach (var k in kinds)
            {
                var kind = k;
                items.Add(new MenuEntry(() => Progress.Seen(kind) ? Enemies.ByKind(kind).Name + "   defeated " + Progress.Kills(kind) : "???",
                    () => EnemyPage(kind, () => Bestiary(title, kinds, back))));
            }
            items.Add(new MenuEntry("Back", back));
            Show("BESTIARY: " + title, "", items);
        }

        static void EnemyPage(EnemyKind kind, Action back)
        {
            var d = Enemies.ByKind(kind);
            var sb = new StringBuilder();
            if (!Progress.Seen(kind))
                sb.Append("Not met yet. It first appears around level ").Append(LevelFactory.IntroLevel(kind)).Append(".");
            else
            {
                sb.Append("HP ").Append((int)d.Hp).Append("    Speed ").Append(d.Speed.ToString("0.0")).Append("    Defeated ").Append(Progress.Kills(kind)).Append("\n");
                if (!string.IsNullOrEmpty(d.Note)) sb.Append(d.Note).Append("\n");
                sb.Append("Moves: ");
                bool first = true;
                foreach (var a in d.Attacks)
                {
                    if (a.Data == null || string.IsNullOrEmpty(a.Data.Name)) continue;
                    if (!first) sb.Append(", ");
                    sb.Append(a.Data.Name);
                    if (a.Unblockable) sb.Append(" (unblockable)");
                    first = false;
                }
                if (d.Alien) sb.Append("\nOne of the buyers' kind.");
            }
            Show(Progress.Seen(kind) ? d.Name.ToUpper() : "???", sb.ToString(), new List<MenuEntry> { new MenuEntry("Back", back) });
        }

        static void WeaponCodex(Action back)
        {
            var items = new List<MenuEntry>();
            foreach (var d in Weapons.All)
            {
                var w = d;
                items.Add(new MenuEntry(() => Progress.WeaponSeen(w.Name) ? w.Name + "   Lv " + Progress.WeaponLevel(w.Name) : "???", () => WeaponPage(w, () => WeaponCodex(back))));
            }
            items.Add(new MenuEntry("Back", back));
            Show("WEAPON CODEX", "Weapons you have picked up.", items);
        }

        static void WeaponPage(WeaponDef w, Action back)
        {
            string info = !Progress.WeaponSeen(w.Name) ? "Not found yet."
                : w.Kind == WeaponKind.Gun
                    ? "Firearm.  Damage " + Mathf.RoundToInt(w.Damage * Progress.GunMul * Progress.WeaponDamageMul(w)) + (w.Pellets > 1 ? " x" + w.Pellets + " pellets" : "") + "    Rounds " + Progress.UsesFor(w) + "    Rate " + (1f / (w.Cooldown * Progress.CooldownMul)).ToString("0.0") + "/s"
                    : "Melee.  Hits before it breaks: " + Progress.UsesFor(w) + "    Damage bonus +" + Mathf.RoundToInt((Progress.WeaponDamageMul(w) - 1f) * 100f) + "%";
            Show(Progress.WeaponSeen(w.Name) ? w.Name.ToUpper() : "???", info, new List<MenuEntry> { new MenuEntry("Back", back) });
        }
    }
}
