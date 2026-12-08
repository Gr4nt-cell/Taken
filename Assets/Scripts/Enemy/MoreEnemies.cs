using UnityEngine;

namespace Taken
{
    // Milestone 5 enemies: animals, an elite human and the five alien types. Same data format as the syndicate soldiers.
    // Animals are the humanoid rig bent over and dressed with a few primitives (see EnemyLooks); real models come with the polish milestone.
    public static class MoreEnemies
    {
        public static readonly EnemyDef Dog, Panther, Enforcer, Snake, Spider, Crawler, Spitter, Blade, AlienBrute, Stalker;

        static AttackData E(string name, float startup, float active, float recovery, float damage, Stagger kind,
            float reach, float lunge, float knock, Pose wind, Pose strike, bool heavy = false, bool unblockable = false)
            => Enemies.E(name, startup, active, recovery, damage, kind, reach, lunge, knock, wind, strike, heavy, unblockable);

        static readonly Color Fur = new Color(0.32f, 0.22f, 0.15f), FurDark = new Color(0.12f, 0.09f, 0.07f);
        static readonly Color Hide = new Color(0.14f, 0.2f, 0.2f), Chitin = new Color(0.1f, 0.12f, 0.14f);
        static readonly Color AlienSkin = new Color(0.32f, 0.42f, 0.4f), AlienDark = new Color(0.08f, 0.11f, 0.12f), AlienGlow = new Color(0.35f, 1f, 0.75f);

        static MoreEnemies()
        {
            // ---- Attack dog (level 7): fast, low, comes in twos and threes. A bite, and a short pounce from range. ----
            Dog = new EnemyDef
            {
                Name = "Attack Dog", Kind = EnemyKind.Dog, Look = EnemyLook.Dog, Beast = true, Hp = 34f, Speed = 3.8f, Size = 0.62f, Radius = 0.3f, Standoff = 1.2f,
                Gap = new Vector2(0.5f, 1.1f), Skin = Fur, Cloth = Fur, Pants = FurDark, Accent = FurDark,
                Note = "Fast and low. Bites up close, pounces from a few steps."
            };
            Dog.Attacks.Add(new EnemyAttack
            {
                Data = E("Bite", 0.05f, 0.08f, 0.3f, 6, Stagger.Flinch, 1.1f, 1.0f, 1.5f, Poses.BeastCrouch, Poses.BeastLeap),
                Telegraph = 0.28f, MaxRange = 1.4f, Weight = 1f
            });
            Dog.Attacks.Add(new EnemyAttack
            {
                Data = E("Pounce", 0.08f, 0.14f, 0.5f, 9, Stagger.Stagger, 1.3f, 3.2f, 3f, Poses.BeastCrouch, Poses.BeastLeap),
                Telegraph = 0.5f, MinRange = 1.8f, MaxRange = 4.2f, Weight = 0.8f
            });

            // ---- Panther (level 33): waits wide in depth, then a long leaping strike from the side. ----
            Panther = new EnemyDef
            {
                Name = "Panther", Kind = EnemyKind.Panther, Look = EnemyLook.Panther, Beast = true, Flank = true, Hp = 85f, Speed = 3.2f, Size = 0.85f, Radius = 0.4f,
                Standoff = 3.2f, Gap = new Vector2(1f, 2f), Skin = new Color(0.1f, 0.1f, 0.12f), Cloth = new Color(0.1f, 0.1f, 0.12f), Pants = new Color(0.06f, 0.06f, 0.07f), Accent = new Color(0.9f, 0.8f, 0.2f),
                Note = "Circles wide, then leaps along a lane. Watch the crouch."
            };
            Panther.Attacks.Add(new EnemyAttack
            {
                Data = E("Leap", 0.1f, 0.16f, 0.55f, 13, Stagger.Knockdown, 1.4f, 5.2f, 4f, Poses.BeastCrouch, Poses.BeastLeap, true),
                Telegraph = 0.65f, MinRange = 2.8f, MaxRange = 7.5f, Weight = 1f, AnyLane = false
            });
            Panther.Attacks.Add(new EnemyAttack
            {
                Data = E("Claw Swipe", 0.06f, 0.1f, 0.35f, 8, Stagger.Stagger, 1.4f, 0.6f, 2.5f, Poses.BeastRear, Poses.BeastLeap),
                Telegraph = 0.35f, MaxRange = 1.6f, Weight = 0.8f
            });

            // ---- Enforcer (level 43): an elite human with a three-hit combo you have to block or step out of. ----
            var hook = new EnemyAttack
            {
                Data = E("Hook", 0.1f, 0.12f, 0.5f, 13, Stagger.Knockdown, 1.5f, 0.5f, 4.5f, Enemies.Backhand, Enemies.BackhandEnd, true),
                Telegraph = 0.35f, MaxRange = 1.6f
            };
            var cross = new EnemyAttack
            {
                Data = E("Cross", 0.07f, 0.1f, 0.3f, 8, Stagger.Flinch, 1.4f, 0.4f, 2f, Poses.Telegraph, Enemies.Punch),
                Telegraph = 0.22f, MaxRange = 1.6f, Chain = hook, ChainChance = 0.75f
            };
            Enforcer = new EnemyDef
            {
                Name = "Enforcer", Kind = EnemyKind.Enforcer, Look = EnemyLook.Enforcer, Hp = 190f, Speed = 2.7f, Size = 1.1f, Radius = 0.45f, Standoff = 1.2f,
                Gap = new Vector2(0.8f, 1.6f), Armor = 0.85f, Poise = 35f,
                Skin = new Color(0.6f, 0.45f, 0.36f), Cloth = new Color(0.16f, 0.1f, 0.1f), Pants = new Color(0.08f, 0.08f, 0.09f), Accent = new Color(0.65f, 0.5f, 0.15f),
                Note = "Elite. A three-hit combo, and a shoulder barge you must dodge."
            };
            Enforcer.Attacks.Add(new EnemyAttack
            {
                Data = E("Jab", 0.06f, 0.1f, 0.28f, 7, Stagger.Flinch, 1.4f, 0.4f, 1.8f, Poses.Telegraph, Enemies.Punch),
                Telegraph = 0.3f, MaxRange = 1.6f, Weight = 1f, Chain = cross, ChainChance = 0.8f
            });
            Enforcer.Attacks.Add(new EnemyAttack
            {
                Data = E("Shoulder Barge", 0.12f, 0.2f, 0.6f, 14, Stagger.Knockdown, 1.5f, 3.4f, 5f, Poses.Charge, Poses.SpecialStrike, true, true),
                Telegraph = 0.7f, MinRange = 2f, MaxRange = 4.8f, Weight = 0.6f, Unblockable = true
            });

            // ---- Snake (level 53): small, hits from surprisingly far away, then slips off. ----
            Snake = new EnemyDef
            {
                Name = "Snake", Kind = EnemyKind.Snake, Look = EnemyLook.Snake, Beast = true, Hp = 22f, Speed = 3.0f, Size = 0.5f, Radius = 0.25f, Standoff = 2.4f,
                Gap = new Vector2(1.2f, 2.2f), Skin = Hide, Cloth = Hide, Pants = Hide, Accent = new Color(0.75f, 0.6f, 0.1f),
                Note = "Strikes from a long way off, then pulls back."
            };
            Snake.Attacks.Add(new EnemyAttack
            {
                Data = E("Venom Strike", 0.06f, 0.1f, 0.4f, 7, Stagger.Flinch, 1.8f, 1.6f, 1.5f, Poses.BeastRear, Poses.BeastLeap),
                Telegraph = 0.35f, MaxRange = 2.4f, Weight = 1f
            });

            // ---- Spider (level 57): spits webbing along a lane from a distance. ----
            Spider = new EnemyDef
            {
                Name = "Giant Spider", Kind = EnemyKind.Spider, Look = EnemyLook.Spider, Beast = true, Ranged = true, Hp = 44f, Speed = 2.8f, Size = 0.8f, Radius = 0.4f, Standoff = 5.5f,
                Gap = new Vector2(1.4f, 2.6f), Skin = Chitin, Cloth = Chitin, Pants = Chitin, Accent = new Color(0.5f, 0.8f, 0.2f), BulletTint = new Color(0.55f, 0.9f, 0.25f),
                Note = "Spits a slow green bolt down your lane. Bites if cornered."
            };
            Spider.Attacks.Add(new EnemyAttack
            {
                Data = E("Venom Spit", 0.05f, 0.05f, 0.5f, 8, Stagger.Flinch, 0f, 0f, 2f, Poses.BeastRear, Poses.BeastLeap),
                Telegraph = 0.9f, MinRange = 2.5f, MaxRange = 9f, Weight = 1f, Shoot = true, ProjSpeed = 13f, LockTime = 0.4f
            });
            Spider.Attacks.Add(new EnemyAttack
            {
                Data = E("Fang Bite", 0.08f, 0.1f, 0.4f, 9, Stagger.Stagger, 1.3f, 0.5f, 2.5f, Poses.BeastRear, Poses.BeastLeap),
                Telegraph = 0.4f, MaxRange = 1.5f, Weight = 1f
            });

            // ---- Alien crawler (level 151): small, quick and always in a swarm. ----
            Crawler = new EnemyDef
            {
                Name = "Crawler", Kind = EnemyKind.Crawler, Look = EnemyLook.Crawler, Beast = true, Alien = true, Hp = 20f, Speed = 4.2f, Size = 0.55f, Radius = 0.28f, Standoff = 0.8f,
                Gap = new Vector2(0.4f, 0.9f), Skin = AlienSkin, Cloth = AlienSkin, Pants = AlienDark, Accent = AlienGlow,
                Note = "Weak, quick, and never alone."
            };
            Crawler.Attacks.Add(new EnemyAttack
            {
                Data = E("Rake", 0.04f, 0.08f, 0.26f, 4, Stagger.Flinch, 1.1f, 0.8f, 1.2f, Poses.BeastCrouch, Poses.BeastLeap),
                Telegraph = 0.2f, MaxRange = 1.3f, Weight = 1f
            });

            // ---- Acid spitter (level 161): lobs acid onto the floor where you stand. The pool lingers. ----
            Spitter = new EnemyDef
            {
                Name = "Acid Spitter", Kind = EnemyKind.Spitter, Look = EnemyLook.Spitter, Ranged = true, Alien = true, Hp = 38f, Speed = 2.4f, Size = 0.95f, Radius = 0.4f, Standoff = 6.5f,
                Gap = new Vector2(1.6f, 2.8f), Skin = AlienSkin, Cloth = AlienDark, Pants = AlienDark, Accent = new Color(0.6f, 1f, 0.2f),
                Note = "Marks the floor, then drops acid on it. Keep moving."
            };
            Spitter.Attacks.Add(new EnemyAttack
            {
                Data = E("Acid Lob", 0.05f, 0.05f, 0.5f, 0, Stagger.Flinch, 0f, 0f, 0f, Poses.BothUp, Poses.GunRecoil),
                Telegraph = 1.0f, MinRange = 2.5f, MaxRange = 11f, Weight = 1f, AnyLane = true, Special = EnemySpecial.Acid, AoeRadius = 1.5f
            });
            Spitter.Attacks.Add(new EnemyAttack
            {
                Data = E("Claw", 0.08f, 0.1f, 0.4f, 8, Stagger.Stagger, 1.3f, 0.4f, 2.5f, Poses.Telegraph, Enemies.Punch),
                Telegraph = 0.4f, MaxRange = 1.5f, Weight = 1f
            });

            // ---- Blade warrior (level 171): a fast three-cut combo and a spinning rush you cannot block. ----
            var cut3 = new EnemyAttack
            {
                Data = E("Rising Cut", 0.08f, 0.1f, 0.45f, 14, Stagger.Stagger, 1.7f, 0.5f, 3.5f, Enemies.Backhand, Enemies.BackhandEnd, true),
                Telegraph = 0.3f, MaxRange = 1.9f
            };
            var cut2 = new EnemyAttack
            {
                Data = E("Blade Return", 0.06f, 0.08f, 0.25f, 9, Stagger.Flinch, 1.6f, 0.4f, 2f, Poses.Telegraph, Enemies.Punch),
                Telegraph = 0.2f, MaxRange = 1.9f, Chain = cut3, ChainChance = 0.7f
            };
            Blade = new EnemyDef
            {
                Name = "Blade Warrior", Kind = EnemyKind.Blade, Look = EnemyLook.Blade, Alien = true, Hp = 130f, Speed = 3.1f, Size = 1.15f, Radius = 0.42f, Standoff = 1.6f,
                Gap = new Vector2(0.7f, 1.5f), Skin = AlienSkin, Cloth = AlienDark, Pants = AlienDark, Accent = AlienGlow,
                Note = "Fast three-cut combo. The spinning rush is unblockable."
            };
            Blade.Attacks.Add(new EnemyAttack
            {
                Data = E("Blade Slash", 0.06f, 0.08f, 0.25f, 9, Stagger.Flinch, 1.6f, 0.5f, 2f, Poses.Telegraph, Enemies.Punch),
                Telegraph = 0.35f, MaxRange = 1.9f, Weight = 1f, Chain = cut2, ChainChance = 0.8f
            });
            Blade.Attacks.Add(new EnemyAttack
            {
                Data = E("Whirl Rush", 0.12f, 0.22f, 0.6f, 13, Stagger.Knockdown, 1.6f, 4.0f, 5f, Poses.Charge, Poses.SpecialStrike, true, true),
                Telegraph = 0.75f, MinRange = 2.5f, MaxRange = 6f, Weight = 0.6f, Unblockable = true
            });

            // ---- Shielded brute (level 181): a heavy front shield. Break it or go around. ----
            AlienBrute = new EnemyDef
            {
                Name = "Shield Brute", Kind = EnemyKind.AlienBrute, Look = EnemyLook.Brute, Alien = true, Hp = 320f, Speed = 1.7f, Size = 1.3f, Radius = 0.55f, Standoff = 1.6f,
                Gap = new Vector2(1.0f, 2.0f), Armor = 0.6f, Poise = 70f, GuardHp = 110f, Skin = AlienSkin, Cloth = AlienDark, Pants = AlienDark, Accent = new Color(0.4f, 0.7f, 0.9f),
                Note = "Energy shield on the front. Heavies break it, circling beats it."
            };
            AlienBrute.Attacks.Add(new EnemyAttack
            {
                Data = E("Crush", 0.12f, 0.14f, 0.75f, 20, Stagger.Knockdown, 1.8f, 0.45f, 5.5f, Poses.BothUp, Pose.Make(35, 5, 70, 5, 70, 5, 10, -12, -35, -10, 0.38f, -0.18f), true, true),
                Telegraph = 1.0f, MaxRange = 1.9f, Weight = 1f, Unblockable = true
            });
            AlienBrute.Attacks.Add(new EnemyAttack
            {
                Data = E("Shield Ram", 0.1f, 0.14f, 0.5f, 12, Stagger.Stagger, 1.6f, 2.5f, 4.5f, Poses.Charge, Poses.SpecialStrike, true),
                Telegraph = 0.7f, MinRange = 1f, MaxRange = 3.5f, Weight = 0.9f
            });

            // ---- Stalker (level 191): nearly invisible until it strikes. The shimmer gives it away. ----
            Stalker = new EnemyDef
            {
                Name = "Stalker", Kind = EnemyKind.Stalker, Look = EnemyLook.Stalker, Cloaks = true, Alien = true, Hp = 75f, Speed = 3.6f, Size = 1.0f, Radius = 0.38f, Standoff = 2.0f,
                Gap = new Vector2(1.0f, 2.0f), Skin = AlienSkin, Cloth = AlienDark, Pants = AlienDark, Accent = AlienGlow,
                Note = "Cloaked. Watch for the shimmer and the glowing eyes."
            };
            Stalker.Attacks.Add(new EnemyAttack
            {
                Data = E("Ambush Slash", 0.1f, 0.12f, 0.5f, 13, Stagger.Stagger, 1.6f, 2.6f, 3.5f, Poses.Charge, Poses.SpecialStrike, true, true),
                Telegraph = 0.5f, MaxRange = 2.8f, Weight = 1f, Unblockable = true
            });
            Stalker.Attacks.Add(new EnemyAttack
            {
                Data = E("Cut", 0.06f, 0.08f, 0.3f, 8, Stagger.Flinch, 1.5f, 0.5f, 2f, Poses.Telegraph, Enemies.Punch),
                Telegraph = 0.3f, MaxRange = 1.7f, Weight = 0.8f
            });
        }
    }

    // Dresses a puppet to look like the enemy it stands for. All primitives, all placeholder.
    public static class EnemyLooks
    {
        public static void Decorate(EnemyFighter e)
        {
            var d = e.Def;
            var chest = e.Puppet.Chest;
            var head = e.Puppet.Head;
            var dark = new Color(d.Pants.r * 0.8f, d.Pants.g * 0.8f, d.Pants.b * 0.8f);
            var glow = d.Accent;

            switch (d.Look)
            {
                case EnemyLook.Dog:
                    Decor.Add(head, PrimitiveType.Cube, new Vector3(0.18f, 0.06f, 0f), new Vector3(0.22f, 0.1f, 0.12f), d.Skin);              // snout
                    Decor.Add(head, PrimitiveType.Cube, new Vector3(0f, 0.26f, 0.08f), new Vector3(0.05f, 0.14f, 0.05f), dark);              // ears
                    Decor.Add(head, PrimitiveType.Cube, new Vector3(0f, 0.26f, -0.08f), new Vector3(0.05f, 0.14f, 0.05f), dark);
                    Decor.Add(chest, PrimitiveType.Capsule, new Vector3(-0.35f, 0.05f, 0f), new Vector3(0.05f, 0.25f, 0.05f), d.Skin, false, new Vector3(0f, 0f, 70f)); // tail
                    break;
                case EnemyLook.Panther:
                    Decor.Add(head, PrimitiveType.Cube, new Vector3(0.14f, 0.06f, 0f), new Vector3(0.14f, 0.1f, 0.14f), d.Skin);
                    Decor.Add(head, PrimitiveType.Sphere, new Vector3(0.12f, 0.14f, 0.07f), Vector3.one * 0.045f, glow, true);
                    Decor.Add(head, PrimitiveType.Sphere, new Vector3(0.12f, 0.14f, -0.07f), Vector3.one * 0.045f, glow, true);
                    Decor.Add(chest, PrimitiveType.Capsule, new Vector3(-0.45f, 0.0f, 0f), new Vector3(0.06f, 0.4f, 0.06f), d.Skin, false, new Vector3(0f, 0f, 80f));
                    break;
                case EnemyLook.Snake:
                    for (int i = 0; i < 4; i++)
                        Decor.Add(chest, PrimitiveType.Sphere, new Vector3(-0.15f - i * 0.2f, 0.1f - i * 0.1f, 0f), Vector3.one * (0.16f - i * 0.025f), i % 2 == 0 ? d.Skin : d.Accent);
                    Decor.Add(head, PrimitiveType.Sphere, new Vector3(0.1f, 0.12f, 0.05f), Vector3.one * 0.04f, new Color(0.9f, 0.2f, 0.1f), true);
                    break;
                case EnemyLook.Spider:
                    for (int i = 0; i < 4; i++)
                    {
                        float z = i % 2 == 0 ? 0.22f : -0.22f;
                        Decor.Add(chest, PrimitiveType.Capsule, new Vector3(-0.1f + i * 0.08f, 0.05f, z), new Vector3(0.04f, 0.3f, 0.04f), d.Skin, false, new Vector3(z > 0 ? 40f : -40f, 0f, i < 2 ? 30f : -30f));
                    }
                    Decor.Add(chest, PrimitiveType.Sphere, new Vector3(-0.3f, 0.1f, 0f), Vector3.one * 0.38f, dark);
                    for (int i = 0; i < 3; i++) Decor.Add(head, PrimitiveType.Sphere, new Vector3(0.12f, 0.12f + i * 0.03f, -0.05f + i * 0.05f), Vector3.one * 0.03f, glow, true);
                    break;
                case EnemyLook.Crawler:
                    Decor.Add(chest, PrimitiveType.Sphere, new Vector3(-0.2f, 0.12f, 0f), new Vector3(0.3f, 0.2f, 0.3f), d.Skin);
                    Decor.Add(head, PrimitiveType.Sphere, new Vector3(0.12f, 0.1f, 0.06f), Vector3.one * 0.04f, glow, true);
                    Decor.Add(head, PrimitiveType.Sphere, new Vector3(0.12f, 0.1f, -0.06f), Vector3.one * 0.04f, glow, true);
                    break;
                case EnemyLook.Spitter:
                    Decor.Add(chest, PrimitiveType.Sphere, new Vector3(-0.05f, 0.3f, 0f), new Vector3(0.5f, 0.42f, 0.5f), d.Skin);          // swollen sac
                    Decor.Add(chest, PrimitiveType.Sphere, new Vector3(0.0f, 0.3f, 0f), new Vector3(0.3f, 0.25f, 0.3f), glow, true);
                    Decor.Add(head, PrimitiveType.Capsule, new Vector3(-0.02f, 0.2f, 0f), new Vector3(0.14f, 0.26f, 0.14f), d.Skin);
                    break;
                case EnemyLook.Blade:
                    Decor.Add(head, PrimitiveType.Capsule, new Vector3(-0.04f, 0.2f, 0f), new Vector3(0.14f, 0.26f, 0.14f), d.Skin);
                    Decor.Add(e.Puppet.Hand, PrimitiveType.Cube, new Vector3(0.0f, -0.5f, 0f), new Vector3(0.03f, 0.7f, 0.08f), glow, true);
                    Decor.Add(chest, PrimitiveType.Cube, new Vector3(0f, 0.5f, 0f), new Vector3(0.3f, 0.12f, 0.58f), dark);
                    break;
                case EnemyLook.Brute:
                    Decor.Add(chest, PrimitiveType.Cube, new Vector3(0f, 0.55f, 0f), new Vector3(0.34f, 0.16f, 0.7f), dark);
                    Decor.Add(head, PrimitiveType.Capsule, new Vector3(-0.05f, 0.18f, 0f), new Vector3(0.18f, 0.28f, 0.18f), d.Skin);
                    break;
                case EnemyLook.Stalker:
                    Decor.Add(head, PrimitiveType.Capsule, new Vector3(-0.04f, 0.22f, 0f), new Vector3(0.12f, 0.3f, 0.12f), d.Skin);
                    Decor.Add(head, PrimitiveType.Sphere, new Vector3(0.12f, 0.12f, 0.05f), Vector3.one * 0.05f, glow, true);
                    Decor.Add(head, PrimitiveType.Sphere, new Vector3(0.12f, 0.12f, -0.05f), Vector3.one * 0.05f, glow, true);
                    break;
                case EnemyLook.Enforcer:
                    Decor.Add(chest, PrimitiveType.Cube, new Vector3(0f, 0.5f, 0f), new Vector3(0.28f, 0.1f, 0.56f), glow);
                    Decor.Add(chest, PrimitiveType.Cube, new Vector3(0.14f, 0.3f, 0f), new Vector3(0.04f, 0.5f, 0.08f), glow);          // sash
                    break;
            }
        }

        // The little marker over an elite's head, one colour per modifier.
        public static Color ModColor(EliteMod m)
        {
            if ((m & EliteMod.Brutal) != 0) return new Color(1f, 0.2f, 0.15f);
            if ((m & EliteMod.Armored) != 0) return new Color(1f, 0.6f, 0.1f);
            if ((m & EliteMod.Swift) != 0) return new Color(0.2f, 0.9f, 1f);
            return new Color(0.4f, 1f, 0.4f);
        }

        public static string ModName(EliteMod m)
        {
            string s = "";
            if ((m & EliteMod.Armored) != 0) s += "ARMORED ";
            if ((m & EliteMod.Swift) != 0) s += "SWIFT ";
            if ((m & EliteMod.Brutal) != 0) s += "BRUTAL ";
            if ((m & EliteMod.Vital) != 0) s += "VITAL ";
            return s.Trim();
        }
    }
}
