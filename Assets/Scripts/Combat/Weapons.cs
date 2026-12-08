using System.Collections.Generic;
using UnityEngine;

namespace Taken
{
    public enum WeaponKind { Melee, Gun }

    // Static description of a weapon. Melee weapons carry their own combo tree; guns fire a projectile.
    public class WeaponDef
    {
        public string Name;
        public WeaponKind Kind;
        public int Uses;                 // melee: hits before it breaks. gun: rounds in a full magazine
        public Color Color = Color.gray;
        public float Length = 0.8f, Thick = 0.07f;
        public PrimitiveType Shape = PrimitiveType.Cylinder;
        public AttackData Root;          // melee: first press of Light/Heavy/Kick while armed
        public AttackData Whip;          // gun: Heavy (pistol whip)

        // Gun only.
        public float Damage = 14f, Cooldown = 0.32f, BulletSpeed = 26f;
        public int Pellets = 1;          // shotgun: bullets per shot, fanned across neighbouring lanes
        public Color Tracer = new Color(0.95f, 0.78f, 0.35f);
        public Stagger Impact = Stagger.Flinch;
    }

    // One weapon in somebody's hands or on the floor, with its remaining durability or ammo.
    public class WeaponInstance
    {
        public readonly WeaponDef Def;
        public int Left;

        public WeaponInstance(WeaponDef def, int left = -1)
        {
            Def = def;
            Left = left < 0 ? Progress.UsesFor(def) : left;
        }
    }

    public static class Weapons
    {
        public static readonly WeaponDef Pipe, Bat, Knife, Pistol, Katana, Axe, Hammer, SMG, Shotgun, Plasma;

        public static WeaponDef[] All => new[] { Pipe, Bat, Knife, Pistol, Katana, Axe, Hammer, SMG, Shotgun, Plasma };

        // Weapon pools by tier band (what lies on the floor).
        public static WeaponDef[] Pool(int tier)
        {
            if (tier < 3) return new[] { Pipe, Bat, Knife, Pistol };
            if (tier < 8) return new[] { Bat, Knife, Pistol, Katana, Axe };
            if (tier < 14) return new[] { Katana, Axe, Hammer, Pistol, SMG, Shotgun };
            if (tier < 20) return new[] { Katana, Hammer, SMG, Shotgun, Pistol };
            return new[] { Katana, Hammer, Axe, SMG, Shotgun, Plasma };
        }

        public static readonly Pose Chop = Pose.Make(-8, 0, 170, 35, 65, 105, 15, -10, -20, -15, -0.05f, -0.08f);
        public static readonly Pose ChopEnd = Pose.Make(30, 5, 55, 5, 65, 105, 10, -12, -35, -10, 0.32f, -0.12f);
        public static readonly Pose Back = Pose.Make(-10, 0, 15, 110, 65, 105, 15, -10, -20, -15, -0.08f, -0.06f);
        public static readonly Pose Sweep = Pose.Make(22, 2, 100, 8, 65, 105, 12, -12, -30, -10, 0.28f, -0.06f);
        public static readonly Pose Cock = Pose.Make(8, 0, 60, 125, 65, 105, 15, -10, -20, -15, -0.04f, -0.04f);
        public static readonly Pose Stab = Pose.Make(18, 2, 92, 0, 65, 105, 18, -10, -28, -12, 0.3f, -0.05f);

        static AttackData Hit(string name, float startup, float active, float recovery, float damage, Stagger kind,
            float reach, float lunge, float knock, float hitstop, float shake, Pose wind, Pose strike,
            bool heavy = false, bool finisher = false)
        {
            return new AttackData
            {
                Name = name, Startup = startup, Active = active, Recovery = recovery, Damage = damage, Kind = kind,
                Reach = reach, Depth = 0.85f, Y0 = 0.7f, Y1 = 1.9f, Lunge = lunge, KnockX = knock,
                Hitstop = hitstop, Shake = shake, Heavy = heavy, Finisher = finisher,
                Wind = wind, Strike = strike, Weapon = true
            };
        }

        // Links a chain: each Light goes to the next one, Heavy always goes to the finisher, Kick uses the fist roundhouse.
        static AttackData Tree(AttackData[] lights, AttackData heavy)
        {
            var root = new AttackData { Name = "WeaponRoot" };
            root.NextLight = lights[0];
            root.NextHeavy = heavy;
            root.NextKick = Attacks.FrontKick;
            for (int i = 0; i < lights.Length; i++)
            {
                lights[i].NextLight = i + 1 < lights.Length ? lights[i + 1] : null;
                lights[i].NextHeavy = heavy;
                lights[i].NextKick = Attacks.Roundhouse;
            }
            return root;
        }

        static Weapons()
        {
            Pipe = new WeaponDef
            {
                Name = "Pipe", Kind = WeaponKind.Melee, Uses = 14, Color = new Color(0.45f, 0.47f, 0.52f), Length = 0.85f, Thick = 0.06f,
                Root = Tree(new[]
                {
                    Hit("Pipe Swing", 0.10f, 0.09f, 0.22f, 12, Stagger.Flinch, 1.6f, 0.3f, 2.2f, 0.06f, 0.12f, Back, Sweep),
                    Hit("Pipe Backswing", 0.11f, 0.09f, 0.24f, 14, Stagger.Stagger, 1.6f, 0.3f, 3f, 0.08f, 0.16f, Sweep, Back),
                    Hit("Pipe Crack", 0.18f, 0.1f, 0.34f, 22, Stagger.Knockdown, 1.65f, 0.4f, 5f, 0.13f, 0.3f, Chop, ChopEnd, true, true)
                },
                Hit("Pipe Overhead", 0.22f, 0.1f, 0.36f, 26, Stagger.Knockdown, 1.6f, 0.45f, 5f, 0.14f, 0.32f, Chop, ChopEnd, true, true))
            };

            Bat = new WeaponDef
            {
                Name = "Bat", Kind = WeaponKind.Melee, Uses = 12, Color = new Color(0.55f, 0.38f, 0.2f), Length = 0.95f, Thick = 0.075f,
                Root = Tree(new[]
                {
                    Hit("Bat Swing", 0.13f, 0.1f, 0.26f, 14, Stagger.Stagger, 1.75f, 0.3f, 3f, 0.08f, 0.16f, Back, Sweep),
                    Hit("Bat Backswing", 0.14f, 0.1f, 0.28f, 16, Stagger.Stagger, 1.75f, 0.3f, 3.5f, 0.09f, 0.18f, Sweep, Back),
                    Hit("Home Run", 0.22f, 0.12f, 0.42f, 26, Stagger.Launch, 1.8f, 0.4f, 6f, 0.16f, 0.36f, Chop, ChopEnd, true, true)
                },
                Hit("Bat Smash", 0.26f, 0.1f, 0.42f, 30, Stagger.Launch, 1.75f, 0.45f, 6f, 0.16f, 0.36f, Chop, ChopEnd, true, true))
            };

            Knife = new WeaponDef
            {
                Name = "Knife", Kind = WeaponKind.Melee, Uses = 20, Color = new Color(0.78f, 0.8f, 0.85f), Length = 0.38f, Thick = 0.025f,
                Shape = PrimitiveType.Cube,
                Root = Tree(new[]
                {
                    Hit("Stab", 0.05f, 0.07f, 0.13f, 7, Stagger.Flinch, 1.25f, 0.25f, 1.2f, 0.04f, 0.06f, Cock, Stab),
                    Hit("Slash", 0.06f, 0.07f, 0.14f, 7, Stagger.Flinch, 1.25f, 0.25f, 1.2f, 0.04f, 0.06f, Back, Sweep),
                    Hit("Stab 2", 0.06f, 0.07f, 0.14f, 8, Stagger.Flinch, 1.3f, 0.25f, 1.4f, 0.05f, 0.08f, Cock, Stab),
                    Hit("Cross Cut", 0.1f, 0.09f, 0.26f, 14, Stagger.Stagger, 1.3f, 0.3f, 2.5f, 0.08f, 0.15f, Back, Sweep, false, true)
                },
                Hit("Lunge Stab", 0.16f, 0.1f, 0.34f, 20, Stagger.Stagger, 1.5f, 0.8f, 3f, 0.1f, 0.2f, Cock, Stab, true))
            };

            Pistol = new WeaponDef
            {
                Name = "Pistol", Kind = WeaponKind.Gun, Uses = 12, Color = new Color(0.15f, 0.15f, 0.18f), Length = 0.22f, Thick = 0.06f,
                Shape = PrimitiveType.Cube, Damage = 14f, Cooldown = 0.32f,
                Whip = Hit("Pistol Whip", 0.1f, 0.08f, 0.24f, 9, Stagger.Stagger, 1.2f, 0.3f, 2.5f, 0.07f, 0.12f, Cock, Stab)
            };
            Pistol.Whip.Weapon = false; // whipping does not use up ammo

            Katana = new WeaponDef
            {
                Name = "Katana", Kind = WeaponKind.Melee, Uses = 18, Color = new Color(0.82f, 0.85f, 0.9f), Length = 1.0f, Thick = 0.03f, Shape = PrimitiveType.Cube,
                Root = Tree(new[]
                {
                    Hit("Katana Cut", 0.08f, 0.08f, 0.18f, 11, Stagger.Flinch, 1.7f, 0.35f, 1.6f, 0.05f, 0.1f, Back, Sweep),
                    Hit("Katana Return", 0.08f, 0.08f, 0.18f, 12, Stagger.Flinch, 1.7f, 0.35f, 1.8f, 0.05f, 0.1f, Sweep, Back),
                    Hit("Katana Thrust", 0.1f, 0.08f, 0.2f, 14, Stagger.Stagger, 1.9f, 0.5f, 2.8f, 0.07f, 0.14f, Cock, Stab),
                    Hit("Iaido", 0.18f, 0.1f, 0.3f, 24, Stagger.Knockdown, 1.9f, 0.6f, 4.5f, 0.12f, 0.26f, Back, Sweep, true, true)
                },
                Hit("Katana Overhead", 0.2f, 0.1f, 0.34f, 26, Stagger.Knockdown, 1.8f, 0.5f, 4.5f, 0.13f, 0.28f, Chop, ChopEnd, true, true))
            };

            Axe = new WeaponDef
            {
                Name = "Axe", Kind = WeaponKind.Melee, Uses = 12, Color = new Color(0.5f, 0.42f, 0.36f), Length = 0.9f, Thick = 0.08f,
                Root = Tree(new[]
                {
                    Hit("Axe Chop", 0.16f, 0.1f, 0.3f, 17, Stagger.Stagger, 1.6f, 0.3f, 3f, 0.09f, 0.2f, Chop, ChopEnd),
                    Hit("Axe Swing", 0.16f, 0.1f, 0.3f, 18, Stagger.Stagger, 1.7f, 0.3f, 3.5f, 0.1f, 0.2f, Back, Sweep),
                    Hit("Axe Cleave", 0.26f, 0.12f, 0.44f, 30, Stagger.Knockdown, 1.7f, 0.4f, 5.5f, 0.16f, 0.34f, Chop, ChopEnd, true, true)
                },
                Hit("Axe Overhead", 0.3f, 0.12f, 0.46f, 34, Stagger.Knockdown, 1.65f, 0.45f, 5.5f, 0.17f, 0.36f, Chop, ChopEnd, true, true))
            };

            Hammer = new WeaponDef
            {
                Name = "Sledge", Kind = WeaponKind.Melee, Uses = 9, Color = new Color(0.35f, 0.34f, 0.38f), Length = 1.0f, Thick = 0.1f,
                Root = Tree(new[]
                {
                    Hit("Sledge Swing", 0.24f, 0.12f, 0.4f, 24, Stagger.Launch, 1.8f, 0.3f, 5f, 0.14f, 0.3f, Back, Sweep),
                    Hit("Sledge Smash", 0.32f, 0.14f, 0.52f, 38, Stagger.Knockdown, 1.8f, 0.4f, 7f, 0.2f, 0.45f, Chop, ChopEnd, true, true)
                },
                Hit("Sledge Slam", 0.38f, 0.14f, 0.56f, 42, Stagger.Knockdown, 1.75f, 0.45f, 7f, 0.22f, 0.5f, Chop, ChopEnd, true, true))
            };

            SMG = new WeaponDef
            {
                Name = "SMG", Kind = WeaponKind.Gun, Uses = 30, Color = new Color(0.12f, 0.12f, 0.14f), Length = 0.3f, Thick = 0.07f, Shape = PrimitiveType.Cube,
                Damage = 7f, Cooldown = 0.12f, BulletSpeed = 28f,
                Whip = Hit("SMG Butt", 0.1f, 0.08f, 0.24f, 9, Stagger.Stagger, 1.2f, 0.3f, 2.5f, 0.07f, 0.12f, Cock, Stab)
            };
            SMG.Whip.Weapon = false;

            Shotgun = new WeaponDef
            {
                Name = "Shotgun", Kind = WeaponKind.Gun, Uses = 8, Color = new Color(0.3f, 0.22f, 0.15f), Length = 0.5f, Thick = 0.07f, Shape = PrimitiveType.Cube,
                Damage = 11f, Cooldown = 0.7f, BulletSpeed = 22f, Pellets = 3, Impact = Stagger.Stagger,
                Whip = Hit("Stock Smash", 0.12f, 0.08f, 0.28f, 11, Stagger.Stagger, 1.3f, 0.3f, 3f, 0.08f, 0.14f, Cock, Stab)
            };
            Shotgun.Whip.Weapon = false;

            Plasma = new WeaponDef
            {
                Name = "Plasma Rifle", Kind = WeaponKind.Gun, Uses = 20, Color = new Color(0.25f, 0.6f, 0.55f), Length = 0.45f, Thick = 0.08f, Shape = PrimitiveType.Cube,
                Damage = 16f, Cooldown = 0.28f, BulletSpeed = 30f, Tracer = new Color(0.4f, 1f, 0.8f), Impact = Stagger.Stagger,
                Whip = Hit("Rifle Bash", 0.1f, 0.08f, 0.24f, 10, Stagger.Stagger, 1.2f, 0.3f, 2.5f, 0.07f, 0.12f, Cock, Stab)
            };
            Plasma.Whip.Weapon = false;
        }

        // ---- visuals ----

        // A weapon model whose long axis runs down local -Y from the origin (the hand), used in hands and on the floor.
        public static Transform MakeModel(WeaponDef d, Transform parent)
        {
            var root = new GameObject("Prop_" + d.Name).transform;
            root.SetParent(parent, false);

            var g = GameObject.CreatePrimitive(d.Shape);
            var col = g.GetComponent<Collider>();
            if (col != null) Object.Destroy(col);
            g.transform.SetParent(root, false);

            if (d.Kind == WeaponKind.Gun)
            {
                g.transform.localPosition = new Vector3(0f, -d.Length * 0.5f, 0f);
                g.transform.localScale = new Vector3(d.Thick, d.Length, 0.05f);
            }
            else if (d.Shape == PrimitiveType.Cube)
            {
                g.transform.localPosition = new Vector3(0f, -d.Length * 0.5f, 0f);
                g.transform.localScale = new Vector3(d.Thick, d.Length, 0.07f);
            }
            else
            {
                g.transform.localPosition = new Vector3(0f, -d.Length * 0.5f, 0f);
                g.transform.localScale = new Vector3(d.Thick, d.Length * 0.5f, d.Thick);
            }
            g.GetComponent<Renderer>().sharedMaterial = Mats.Make(d.Color, d.Shape == PrimitiveType.Cube ? 0.6f : 0.2f, 0.5f);
            return root;
        }
    }
}
