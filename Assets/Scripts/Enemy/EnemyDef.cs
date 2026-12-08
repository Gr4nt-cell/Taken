using System.Collections.Generic;
using UnityEngine;

namespace Taken
{
    public enum EnemyKind { Thug, Knife, Gunman, Bruiser, Sniper, Riot, Dog, Panther, Enforcer, Snake, Spider, Crawler, Spitter, Blade, AlienBrute, Stalker }

    // Placeholder silhouettes: how the humanoid puppet is dressed up to read as something else.
    public enum EnemyLook { Human, Dog, Panther, Snake, Spider, Crawler, Spitter, Blade, Brute, Stalker, Enforcer }

    // Elite modifiers (from level 31): a few extra rules on an ordinary enemy, shown by a coloured marker over its head.
    [System.Flags] public enum EliteMod { None = 0, Armored = 1, Swift = 2, Brutal = 4, Vital = 8 }

    public enum EnemySpecial { None, Slam, Charge, Summon, Barrage, Crossfire, Cloak, Acid }

    // One move an enemy can plan: how long it warns, from what range it is used, and what it does.
    public class EnemyAttack
    {
        public AttackData Data;
        public float Telegraph = 0.5f;         // seconds of warning before the strike
        public float MinRange, MaxRange = 1.3f; // horizontal distance to the target at which it is used
        public float Weight = 1f;
        public bool Unblockable;               // flashes yellow: dodge it
        public bool Grab;                      // grabs and throws (never blocked)
        public bool Shoot;                     // fires a bullet along its lane, with a laser warning
        public EnemySpecial Special;           // boss moves handled by BossFighter
        public float AoeRadius = 3f;           // slam radius
        public bool AnyLane;                   // usable from any depth lane (summons)
        public EnemyAttack Chain;              // quick follow-up
        public float ChainChance;
        public int MinPhase;                   // bosses: first phase (0-based) in which this move may be used
        public float ProjSpeed = 18f;          // bullet speed for Shoot moves
        public float LockTime = 0.3f;          // Shoot moves stop tracking the target this long before firing
    }

    // Data for one enemy type. Adding a type is adding a block here; the AI in EnemyFighter reads this data.
    public class EnemyDef
    {
        public string Name;
        public EnemyKind Kind;
        public float Hp = 70f;
        public float Speed = 2.2f;
        public float Size = 1f;
        public float Radius = 0.35f;
        public float Standoff = 1.0f;          // how far away it hovers while waiting for its turn
        public Vector2 Gap = new(0.8f, 1.8f);  // seconds between attacks
        public float Armor = 1f;               // damage multiplier against non-heavy hits
        public float Poise;                    // 0 = flinches normally; otherwise this much damage staggers it
        public Color Skin, Cloth, Pants, Accent;
        public WeaponDef Held;                 // visual only
        public float DropChance;
        public WeaponDef[] Drops;
        public int DropAmmo = -1;
        public List<EnemyAttack> Attacks = new();

        // Added in milestone 5.
        public EnemyLook Look = EnemyLook.Human;
        public bool Ranged;                    // keeps its distance and shoots (the gunman AI)
        public bool Flank;                     // waits wide in depth and strikes from the side
        public bool Cloaks;                    // nearly invisible until it strikes
        public bool Beast;                     // low, forward-leaning stance
        public float GuardHp;                  // > 0: a front shield like the riot guard's
        public bool Alien;
        public Color BulletTint = new Color(0.8f, 0.1f, 0.1f);
        public string Note = "";               // one line for the bestiary
    }

    public static class Enemies
    {
        public static readonly EnemyDef Thug, Knife, Gunman, Bruiser, Sniper, Riot;

        public static EnemyDef ByKind(EnemyKind k) => k switch
        {
            EnemyKind.Thug => Thug, EnemyKind.Knife => Knife, EnemyKind.Gunman => Gunman, EnemyKind.Bruiser => Bruiser,
            EnemyKind.Sniper => Sniper, EnemyKind.Riot => Riot, EnemyKind.Dog => MoreEnemies.Dog, EnemyKind.Panther => MoreEnemies.Panther,
            EnemyKind.Enforcer => MoreEnemies.Enforcer, EnemyKind.Snake => MoreEnemies.Snake, EnemyKind.Spider => MoreEnemies.Spider,
            EnemyKind.Crawler => MoreEnemies.Crawler, EnemyKind.Spitter => MoreEnemies.Spitter, EnemyKind.Blade => MoreEnemies.Blade,
            EnemyKind.AlienBrute => MoreEnemies.AlienBrute, _ => MoreEnemies.Stalker
        };

        internal static AttackData E(string name, float startup, float active, float recovery, float damage, Stagger kind,
            float reach, float lunge, float knock, Pose wind, Pose strike, bool heavy = false, bool unblockable = false)
        {
            return new AttackData
            {
                Name = name, Startup = startup, Active = active, Recovery = recovery, Damage = damage, Kind = kind,
                Reach = reach, Depth = 0.8f, Y0 = 0.6f, Y1 = 1.9f, Lunge = lunge, KnockX = knock,
                Hitstop = heavy ? 0.1f : 0.06f, Shake = heavy ? 0.25f : 0.12f, Heavy = heavy, Unblockable = unblockable,
                Wind = wind, Strike = strike
            };
        }

        internal static readonly Pose Punch = Pose.Make(25, 0, 25, 100, 95, 15, 10, -12, -30, -10, 0.3f, -0.08f);
        internal static readonly Pose Backhand = Pose.Make(-6, 0, 20, 100, 150, 20, 12, -10, -20, -15, -0.06f, -0.05f);
        internal static readonly Pose BackhandEnd = Pose.Make(30, 0, 25, 100, 95, 10, 10, -12, -32, -10, 0.34f, -0.08f);

        static Enemies()
        {
            // ---- Thug: the basic syndicate soldier. Slow, readable, comes in numbers. ----
            var thugFollow = new EnemyAttack
            {
                Data = E("Thug Jab", 0.06f, 0.1f, 0.34f, 6, Stagger.Flinch, 1.25f, 0.25f, 1.5f, Poses.Telegraph, Punch),
                Telegraph = 0.2f, MaxRange = 1.5f
            };
            Thug = new EnemyDef
            {
                Name = "Thug", Kind = EnemyKind.Thug, Hp = 70f, Speed = 2.2f, Standoff = 2.0f, Gap = new Vector2(0.9f, 2.0f),
                Skin = new Color(0.66f, 0.5f, 0.4f), Cloth = new Color(0.32f, 0.13f, 0.13f), Pants = new Color(0.14f, 0.14f, 0.17f), Accent = new Color(0.25f, 0.25f, 0.3f),
                DropChance = 0.3f, Drops = new[] { Weapons.Pipe, Weapons.Bat }
            };
            Thug.Attacks.Add(new EnemyAttack
            {
                Data = E("Thug Swing", 0.08f, 0.12f, 0.4f, 8, Stagger.Flinch, 1.3f, 0.3f, 2f, Poses.Telegraph, Punch),
                Telegraph = 0.5f, MaxRange = 1.4f, Weight = 1f, Chain = thugFollow, ChainChance = 0.4f
            });
            Thug.Attacks.Add(new EnemyAttack
            {
                Data = E("Thug Haymaker", 0.1f, 0.12f, 0.5f, 14, Stagger.Stagger, 1.4f, 0.4f, 3.5f, Backhand, BackhandEnd, true),
                Telegraph = 0.75f, MaxRange = 1.5f, Weight = 0.45f
            });

            // ---- Knife fighter: fast and fragile, slashes in pairs and lunges from a distance. ----
            var knifeFollow = new EnemyAttack
            {
                Data = E("Slash 2", 0.05f, 0.08f, 0.26f, 6, Stagger.Flinch, 1.15f, 0.35f, 1.2f, Backhand, Punch),
                Telegraph = 0.16f, MaxRange = 1.5f
            };
            Knife = new EnemyDef
            {
                Name = "Knife Fighter", Kind = EnemyKind.Knife, Hp = 42f, Speed = 3.5f, Standoff = 1.8f, Gap = new Vector2(0.5f, 1.3f),
                Skin = new Color(0.68f, 0.52f, 0.42f), Cloth = new Color(0.12f, 0.12f, 0.16f), Pants = new Color(0.1f, 0.1f, 0.13f), Accent = new Color(0.4f, 0.1f, 0.1f),
                Held = Weapons.Knife, DropChance = 0.35f, Drops = new[] { Weapons.Knife }
            };
            Knife.Attacks.Add(new EnemyAttack
            {
                Data = E("Slash", 0.05f, 0.08f, 0.26f, 7, Stagger.Flinch, 1.15f, 0.4f, 1.2f, Poses.Telegraph, Punch),
                Telegraph = 0.3f, MaxRange = 1.4f, Weight = 1f, Chain = knifeFollow, ChainChance = 0.55f
            });
            Knife.Attacks.Add(new EnemyAttack
            {
                Data = E("Dash Stab", 0.08f, 0.14f, 0.5f, 12, Stagger.Stagger, 1.2f, 2.6f, 2.5f, Poses.Telegraph, Punch),
                Telegraph = 0.45f, MinRange = 1.6f, MaxRange = 3.6f, Weight = 0.8f
            });

            // ---- Gunman: keeps its distance and shoots down a lane. A laser shows where; step out or roll. ----
            Gunman = new EnemyDef
            {
                Ranged = true, Note = "Keeps distance and shoots along your lane.", Name = "Gunman", Kind = EnemyKind.Gunman, Hp = 50f, Speed = 2.0f, Standoff = 5.5f, Gap = new Vector2(1.2f, 2.4f),
                Skin = new Color(0.64f, 0.48f, 0.38f), Cloth = new Color(0.18f, 0.2f, 0.26f), Pants = new Color(0.1f, 0.1f, 0.12f), Accent = new Color(0.12f, 0.12f, 0.14f),
                Held = Weapons.Pistol, DropChance = 0.6f, Drops = new[] { Weapons.Pistol }, DropAmmo = 6
            };
            Gunman.Attacks.Add(new EnemyAttack
            {
                Data = E("Shot", 0.05f, 0.05f, 0.45f, 10, Stagger.Stagger, 0f, 0f, 2.5f, Poses.GunAim, Poses.GunRecoil),
                Telegraph = 0.85f, MinRange = 2.8f, MaxRange = 9f, Weight = 1f, Shoot = true
            });
            Gunman.Attacks.Add(new EnemyAttack
            {
                Data = E("Pistol Whip", 0.08f, 0.1f, 0.4f, 8, Stagger.Stagger, 1.2f, 0.3f, 2.5f, Poses.Telegraph, Punch),
                Telegraph = 0.4f, MaxRange = 1.4f, Weight = 1f
            });

            // ---- Bruiser: armored and slow. Light hits barely move it; heavies, launchers and parries do. ----
            Bruiser = new EnemyDef
            {
                Note = "Armored. Parry or break his poise. The hug is unblockable.", Name = "Bruiser", Kind = EnemyKind.Bruiser, Hp = 230f, Speed = 1.5f, Size = 1.18f, Radius = 0.5f, Standoff = 1.2f,
                Gap = new Vector2(0.9f, 1.8f), Armor = 0.6f, Poise = 55f,
                Skin = new Color(0.6f, 0.45f, 0.36f), Cloth = new Color(0.12f, 0.14f, 0.12f), Pants = new Color(0.1f, 0.1f, 0.1f), Accent = new Color(0.3f, 0.3f, 0.32f)
            };
            Bruiser.Attacks.Add(new EnemyAttack
            {
                Data = E("Overhead Smash", 0.1f, 0.14f, 0.7f, 18, Stagger.Knockdown, 1.6f, 0.45f, 5f, Poses.BothUp, Pose.Make(35, 5, 70, 5, 70, 5, 10, -12, -35, -10, 0.38f, -0.18f), true, true),
                Telegraph = 0.95f, MaxRange = 1.7f, Weight = 1f, Unblockable = true
            });
            Bruiser.Attacks.Add(new EnemyAttack
            {
                Data = E("Backhand", 0.1f, 0.12f, 0.5f, 12, Stagger.Stagger, 1.6f, 0.4f, 4f, Backhand, BackhandEnd, true),
                Telegraph = 0.6f, MaxRange = 1.7f, Weight = 1f
            });
            Bruiser.Attacks.Add(new EnemyAttack
            {
                Data = E("Bear Hug", 0.1f, 0.1f, 0.5f, 0, Stagger.Flinch, 1.4f, 0.5f, 0f, Poses.GrabHold, Poses.GrabHold),
                Telegraph = 0.8f, MaxRange = 1.4f, Weight = 0.7f, Unblockable = true, Grab = true
            });

            // ---- Sniper (tier 2): stays at the far edge. A thin red laser locks on late, then one fast, heavy shot. ----
            Sniper = new EnemyDef
            {
                Ranged = true, Note = "Far back. A red line locks on, then one fast shot.", Name = "Sniper", Kind = EnemyKind.Sniper, Hp = 38f, Speed = 2.4f, Standoff = 8f, Gap = new Vector2(2.2f, 3.6f),
                Skin = new Color(0.62f, 0.47f, 0.38f), Cloth = new Color(0.1f, 0.14f, 0.13f), Pants = new Color(0.08f, 0.09f, 0.1f), Accent = new Color(0.3f, 0.45f, 0.4f),
                Held = Weapons.Pistol, DropChance = 0f
            };
            Sniper.Attacks.Add(new EnemyAttack
            {
                Data = E("Long Shot", 0.05f, 0.05f, 0.6f, 16, Stagger.Knockdown, 0f, 0f, 3f, Poses.GunAim, Poses.GunRecoil),
                Telegraph = 1.5f, MinRange = 4.5f, MaxRange = 16f, Weight = 1f, Shoot = true, ProjSpeed = 32f, LockTime = 0.55f
            });
            Sniper.Attacks.Add(new EnemyAttack
            {
                Data = E("Rifle Butt", 0.08f, 0.1f, 0.4f, 8, Stagger.Stagger, 1.2f, 0.3f, 2.5f, Poses.Telegraph, Punch),
                Telegraph = 0.45f, MaxRange = 1.4f, Weight = 1f
            });

            // ---- Riot guard (tier 3): a shield that stops light hits from the front. Heavies chip it, circling beats it. ----
            Riot = new EnemyDef
            {
                GuardHp = 60f, Note = "A front shield stops light hits. Heavies break it.", Name = "Riot Guard", Kind = EnemyKind.Riot, Hp = 120f, Speed = 1.7f, Size = 1.1f, Radius = 0.45f, Standoff = 1.5f,
                Gap = new Vector2(1.0f, 2.0f),
                Skin = new Color(0.6f, 0.46f, 0.37f), Cloth = new Color(0.12f, 0.15f, 0.2f), Pants = new Color(0.09f, 0.1f, 0.13f), Accent = new Color(0.5f, 0.52f, 0.58f)
            };
            Riot.Attacks.Add(new EnemyAttack
            {
                Data = E("Shield Bash", 0.08f, 0.12f, 0.5f, 9, Stagger.Stagger, 1.4f, 0.5f, 4.5f, Poses.Telegraph, Punch),
                Telegraph = 0.55f, MaxRange = 1.5f, Weight = 1f
            });
            Riot.Attacks.Add(new EnemyAttack
            {
                Data = E("Baton Overhead", 0.1f, 0.12f, 0.6f, 13, Stagger.Stagger, 1.5f, 0.4f, 3f, Poses.BothUp, Pose.Make(35, 5, 70, 5, 70, 5, 10, -12, -35, -10, 0.38f, -0.18f), true),
                Telegraph = 0.8f, MaxRange = 1.6f, Weight = 0.8f
            });
        }
    }
}
