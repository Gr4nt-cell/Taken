using UnityEngine;

namespace Taken
{
    // Builds the scenery for a level from primitives. One builder per tier theme; the level number seeds the layout
    // so neighbouring levels in a tier look related but not identical.
    public static partial class Themes
    {
        public static void Build(Transform root, LevelDef def)
        {
            var tier = def.TierInfo ?? Tiers.All[0];
            var world = new GameObject(tier.Theme + "World").transform;
            world.SetParent(root, false);
            WorldKit.Atmosphere(tier);
            Sfx.SetMusic(tier.Index);

            float x0 = def.StartX - 6f;
            float x1 = def.BossLockX + 12f;
            var rng = new System.Random(11 + def.Index * 31);

            switch (tier.Theme)
            {
                case Theme.Rooftop: Rooftop(world, def, x0, x1, rng); break;
                case Theme.Warehouse: Warehouse(world, def, x0, x1, rng); break;
                case Theme.Alley: Alley(world, def, x0, x1, rng); break;
                case Theme.Subway: Subway(world, def, x0, x1, rng); break;
                case Theme.Sewer: Sewer(world, def, x0, x1, rng); break;
                case Theme.Lab: Lab(world, def, x0, x1, rng); break;
                case Theme.Hive: Hive(world, def, x0, x1, rng); break;
                case Theme.Penthouse: Penthouse(world, def, x0, x1, rng); break;
                default: Street(world, def, x0, x1, rng); break;
            }
        }

        static float R(System.Random rng, float lo, float hi) => lo + (float)rng.NextDouble() * (hi - lo);

        // ---- tier 1: the street ----

        static void Street(Transform world, LevelDef def, float x0, float x1, System.Random rng)
        {
            float len = x1 - x0, cx = (x0 + x1) * 0.5f;

            WorldKit.Box(world, "Road", new Vector3(cx, -0.1f, 0f), new Vector3(len, 0.2f, 7.5f), Palette.Dust);
            WorldKit.Box(world, "Sidewalk", new Vector3(cx, 0.05f, 2.9f), new Vector3(len, 0.12f, 0.5f), new Color(0.2f, 0.17f, 0.25f));
            WorldKit.Box(world, "WallL", new Vector3(x0, 3f, 0f), new Vector3(0.4f, 6f, 8f), new Color(0.1f, 0.08f, 0.14f));
            WorldKit.Box(world, "WallR", new Vector3(x1, 3f, 0f), new Vector3(0.4f, 6f, 8f), new Color(0.1f, 0.08f, 0.14f));

            // Building facades along the back, each a different height with a few lit windows.
            float bx = x0;
            while (bx < x1)
            {
                float w = R(rng, 5f, 9f);
                float h = R(rng, 5.5f, 9.5f);
                float shade = R(rng, 0.08f, 0.14f);
                WorldKit.Box(world, "Building", new Vector3(bx + w * 0.5f, h * 0.5f, 3.9f), new Vector3(w, h, 0.5f), new Color(shade, shade * 0.85f, shade * 1.5f));
                int cols = Mathf.Max(1, (int)(w / 1.8f));
                for (int c = 0; c < cols; c++)
                    for (int r = 0; r < 2; r++)
                        if (rng.NextDouble() < 0.45)
                            WorldKit.Box(world, "Window", new Vector3(bx + 0.9f + c * 1.8f, 2.6f + r * 1.9f, 3.6f), new Vector3(0.9f, 1.2f, 0.05f), Palette.Ember * R(rng, 0.5f, 0.9f), true);
                bx += w + 0.2f;
            }

            // Lane marks, lamps, crates and barrels.
            for (float x = x0 + 1f; x < x1; x += 2.4f)
                WorldKit.Box(world, "Mark", new Vector3(x, 0.005f, -1.9f), new Vector3(1.1f, 0.01f, 0.08f), new Color(0.35f, 0.3f, 0.4f));
            for (float x = x0 + 4f; x < x1; x += 11f) WorldKit.Lamp(world, x);
            for (float x = x0 + 3f; x < x1; x += R(rng, 7f, 12f))
            {
                if (rng.NextDouble() < 0.5) WorldKit.Barrel(world, new Vector3(x, 0.5f, R(rng, 3f, 3.2f)));
                else WorldKit.Box(world, "Crate", new Vector3(x, 0.45f, 3.0f), new Vector3(0.9f, 0.9f, 0.9f), new Color(0.3f, 0.22f, 0.18f));
            }

            // The stairwell door the boss guards.
            WorldKit.Box(world, "DoorFrame", new Vector3(def.BossLockX + 6f, 1.7f, 3.55f), new Vector3(2.6f, 3.4f, 0.2f), new Color(0.05f, 0.04f, 0.07f));
            WorldKit.Box(world, "DoorGlow", new Vector3(def.BossLockX + 6f, 1.6f, 3.4f), new Vector3(2.0f, 3.0f, 0.05f), Palette.Wraith, true);
        }

        // ---- tier 2: the rooftops ----

        static void Rooftop(Transform world, LevelDef def, float x0, float x1, System.Random rng)
        {
            float len = x1 - x0, cx = (x0 + x1) * 0.5f;
            var tar = new Color(0.13f, 0.13f, 0.16f);
            var concrete = new Color(0.2f, 0.2f, 0.24f);

            WorldKit.Box(world, "Roof", new Vector3(cx, -0.1f, 0f), new Vector3(len, 0.2f, 7.5f), tar);
            for (float x = x0 + 3f; x < x1; x += 6f)
                WorldKit.Box(world, "Seam", new Vector3(x, 0.005f, 0f), new Vector3(0.06f, 0.01f, 7.5f), new Color(0.08f, 0.08f, 0.1f));
            for (float x = x0 + 1f; x < x1; x += 2.4f)
                WorldKit.Box(world, "Mark", new Vector3(x, 0.005f, -1.9f), new Vector3(1.1f, 0.01f, 0.08f), new Color(0.3f, 0.32f, 0.4f));
            WorldKit.Box(world, "Parapet", new Vector3(cx, 0.5f, 3.7f), new Vector3(len, 1f, 0.4f), concrete);
            WorldKit.Box(world, "WallL", new Vector3(x0, 2f, 0f), new Vector3(0.4f, 4f, 8f), concrete);
            WorldKit.Box(world, "WallR", new Vector3(x1, 2f, 0f), new Vector3(0.4f, 4f, 8f), concrete);

            // A skyline in three layers, darker and taller the further away: this is a rooftop above a city.
            for (int layer = 0; layer < 3; layer++)
            {
                float z = 12f + layer * 9f;
                float shade = 0.07f - layer * 0.015f;
                float bx = x0 - 10f;
                while (bx < x1 + 10f)
                {
                    float w = R(rng, 4f, 8f);
                    float h = R(rng, 7f, 15f) + layer * 6f;
                    WorldKit.Box(world, "Tower", new Vector3(bx + w * 0.5f, h * 0.5f - 2f, z), new Vector3(w, h, 3f), new Color(shade, shade * 1.1f, shade * 1.8f));
                    int lit = rng.Next(0, 4);
                    for (int k = 0; k < lit; k++)
                        WorldKit.Box(world, "Window", new Vector3(bx + R(rng, 0.6f, w - 0.6f), R(rng, 1f, h - 3f), z - 1.6f), new Vector3(0.7f, 0.9f, 0.05f),
                            new Color(0.9f, 0.75f, 0.45f) * R(rng, 0.4f, 0.8f), true);
                    bx += w + R(rng, 0.2f, 1.2f);
                }
            }

            // Rooftop clutter along the back edge: tanks, air handlers, chimneys, antennae and skylights.
            for (float x = x0 + 3f; x < x1; x += R(rng, 5f, 9f))
            {
                int kind = rng.Next(5);
                float z = R(rng, 2.7f, 3.2f);
                switch (kind)
                {
                    case 0: // water tank on legs
                        WorldKit.Cyl(world, "Tank", new Vector3(x, 2.7f, z), new Vector3(1.6f, 1.0f, 1.6f), new Color(0.22f, 0.16f, 0.13f));
                        for (int l = 0; l < 2; l++)
                            WorldKit.Box(world, "Leg", new Vector3(x - 0.6f + l * 1.2f, 0.9f, z), new Vector3(0.1f, 1.8f, 0.1f), new Color(0.1f, 0.1f, 0.12f));
                        break;
                    case 1: // air handler
                        WorldKit.Box(world, "AC", new Vector3(x, 0.5f, z), new Vector3(1.6f, 1f, 0.9f), new Color(0.24f, 0.25f, 0.28f));
                        WorldKit.Cyl(world, "Fan", new Vector3(x, 1.02f, z), new Vector3(0.6f, 0.02f, 0.6f), new Color(0.1f, 0.1f, 0.12f));
                        break;
                    case 2: // chimney
                        WorldKit.Box(world, "Chimney", new Vector3(x, 1.2f, z), new Vector3(0.7f, 2.4f, 0.7f), new Color(0.2f, 0.12f, 0.1f));
                        break;
                    case 3: // antenna with a red light
                        WorldKit.Cyl(world, "Antenna", new Vector3(x, 3f, z), new Vector3(0.06f, 3f, 0.06f), new Color(0.12f, 0.12f, 0.14f));
                        WorldKit.Box(world, "AntennaLight", new Vector3(x, 6.1f, z), new Vector3(0.14f, 0.14f, 0.14f), Palette.Blood, true);
                        break;
                    default: // skylight, glowing from the floor below
                        WorldKit.Box(world, "Skylight", new Vector3(x, 0.06f, z - 0.6f), new Vector3(1.8f, 0.12f, 1.1f), new Color(0.35f, 0.6f, 0.9f) * 0.8f, true);
                        break;
                }
            }

            // Roof access: the door the boss guards.
            WorldKit.Box(world, "Stairhouse", new Vector3(def.BossLockX + 6f, 1.6f, 3.2f), new Vector3(3.2f, 3.2f, 1.6f), concrete);
            WorldKit.Box(world, "DoorGlow", new Vector3(def.BossLockX + 6f, 1.2f, 2.35f), new Vector3(1.2f, 2.2f, 0.05f), Palette.Wraith, true);
        }

        // ---- tier 3: the warehouses ----

        static void Warehouse(Transform world, LevelDef def, float x0, float x1, System.Random rng)
        {
            float len = x1 - x0, cx = (x0 + x1) * 0.5f;
            var concrete = new Color(0.17f, 0.16f, 0.15f);
            var steel = new Color(0.2f, 0.19f, 0.18f);
            var hazard = new Color(0.7f, 0.55f, 0.1f);

            WorldKit.Box(world, "Floor", new Vector3(cx, -0.1f, 0f), new Vector3(len, 0.2f, 7.5f), concrete);
            for (float x = x0 + 1f; x < x1; x += 2.4f)
                WorldKit.Box(world, "Mark", new Vector3(x, 0.005f, -1.9f), new Vector3(1.1f, 0.01f, 0.08f), hazard * 0.8f);
            WorldKit.Box(world, "WallL", new Vector3(x0, 4f, 0f), new Vector3(0.4f, 8f, 8f), steel);
            WorldKit.Box(world, "WallR", new Vector3(x1, 4f, 0f), new Vector3(0.4f, 8f, 8f), steel);

            // Corrugated back wall, ceiling beams and trusses.
            WorldKit.Box(world, "BackWall", new Vector3(cx, 4f, 4.3f), new Vector3(len, 8f, 0.4f), new Color(0.13f, 0.12f, 0.11f));
            for (float x = x0 + 1f; x < x1; x += 1.3f)
                WorldKit.Box(world, "Rib", new Vector3(x, 4f, 4.05f), new Vector3(0.08f, 8f, 0.1f), new Color(0.18f, 0.17f, 0.16f));
            WorldKit.Box(world, "Ceiling", new Vector3(cx, 8.2f, 0f), new Vector3(len, 0.3f, 9f), new Color(0.1f, 0.09f, 0.09f));
            for (float x = x0 + 3f; x < x1; x += 6f)
                WorldKit.Box(world, "Truss", new Vector3(x, 7.5f, 0f), new Vector3(0.25f, 0.3f, 9f), steel);

            // Columns with hazard bands; hanging work lights.
            for (float x = x0 + 4f; x < x1; x += 12f)
            {
                WorldKit.Box(world, "Column", new Vector3(x, 3.5f, 3.4f), new Vector3(0.6f, 7f, 0.6f), steel);
                WorldKit.Box(world, "Band", new Vector3(x, 0.4f, 3.08f), new Vector3(0.62f, 0.5f, 0.05f), hazard);
            }
            int li = 0;
            for (float x = x0 + 6f; x < x1; x += 9f, li++)
            {
                WorldKit.Box(world, "WorkLight", new Vector3(x, 6.2f, 1.2f), new Vector3(1.4f, 0.12f, 0.5f), new Color(1f, 0.85f, 0.6f), true);
                WorldKit.Box(world, "Cable", new Vector3(x, 7.2f, 1.2f), new Vector3(0.03f, 2f, 0.03f), new Color(0.05f, 0.05f, 0.05f));
                if (li % 2 == 0) WorldKit.PointLight(world, new Vector3(x, 5.6f, 1.6f), new Color(1f, 0.72f, 0.45f), 10f, 2.4f);
            }

            // Racks, crate stacks, barrels and conveyors along the back. Some crates carry a mark nobody can place.
            for (float x = x0 + 3f; x < x1; x += R(rng, 6f, 10f))
            {
                int kind = rng.Next(4);
                float z = R(rng, 2.8f, 3.1f);
                switch (kind)
                {
                    case 0: // rack
                        for (int p = 0; p < 2; p++) WorldKit.Box(world, "Upright", new Vector3(x - 1.5f + p * 3f, 1.6f, 3.5f), new Vector3(0.1f, 3.2f, 0.1f), hazard * 0.7f);
                        for (int s = 0; s < 3; s++)
                        {
                            WorldKit.Box(world, "Shelf", new Vector3(x, 0.4f + s * 1.1f, 3.5f), new Vector3(3.2f, 0.08f, 0.8f), steel);
                            for (int c = 0; c < 3; c++)
                                if (rng.NextDouble() < 0.7)
                                    WorldKit.Box(world, "Box", new Vector3(x - 1.0f + c * 1.0f, 0.75f + s * 1.1f, 3.5f), new Vector3(0.8f, 0.6f, 0.6f), new Color(0.3f, 0.22f, 0.15f));
                        }
                        break;
                    case 1: // crate stack
                    {
                        int h = rng.Next(1, 4);
                        for (int k = 0; k < h; k++)
                            WorldKit.Box(world, "Crate", new Vector3(x, 0.45f + k * 0.9f, z), new Vector3(1.1f, 0.9f, 0.9f), new Color(0.26f, 0.2f, 0.15f));
                        if (rng.NextDouble() < 0.45) Sigil(world, new Vector3(x, 0.45f + (h - 1) * 0.9f, z - 0.46f));
                        break;
                    }
                    case 2: // barrels
                        WorldKit.Barrel(world, new Vector3(x, 0.5f, z));
                        WorldKit.Barrel(world, new Vector3(x + 0.8f, 0.5f, z + 0.1f));
                        break;
                    default: // conveyor
                        WorldKit.Box(world, "Belt", new Vector3(x, 0.55f, 2.7f), new Vector3(4.5f, 0.2f, 0.9f), new Color(0.08f, 0.08f, 0.09f));
                        for (int r = 0; r < 4; r++) WorldKit.Box(world, "Support", new Vector3(x - 1.8f + r * 1.2f, 0.27f, 2.7f), new Vector3(0.1f, 0.54f, 0.8f), steel);
                        break;
                }
            }

            // The freight door the boss guards.
            WorldKit.Box(world, "FreightDoor", new Vector3(def.BossLockX + 6f, 2.2f, 3.9f), new Vector3(4.6f, 4.4f, 0.3f), new Color(0.08f, 0.08f, 0.09f));
            WorldKit.Box(world, "DoorSlit", new Vector3(def.BossLockX + 6f, 2.2f, 3.7f), new Vector3(0.12f, 4.0f, 0.05f), Palette.Wraith, true);
            WorldKit.Box(world, "DoorHazard", new Vector3(def.BossLockX + 6f, 0.15f, 3.7f), new Vector3(4.6f, 0.3f, 0.05f), hazard);
        }

        // Seven dots in a ring, stamped on a crate: the first hint that this cargo is not for anyone in the city.
        static void Sigil(Transform parent, Vector3 centre)
        {
            var c = Palette.Wraith * 0.7f;
            for (int i = 0; i < 7; i++)
            {
                float a = i / 7f * Mathf.PI * 2f;
                WorldKit.Box(parent, "Dot", centre + new Vector3(Mathf.Cos(a) * 0.24f, Mathf.Sin(a) * 0.24f, 0f), new Vector3(0.07f, 0.07f, 0.03f), c, true);
            }
        }
    }
}
