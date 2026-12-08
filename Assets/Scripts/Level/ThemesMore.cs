using UnityEngine;

namespace Taken
{
    // The six scenery builders for tiers 4 and up (the first three live in Themes.cs). Same recipe: a floor with lane marks, walls,
    // a back wall with the theme's set dressing, light, and the exit the boss guards. The level number seeds the layout.
    public static partial class Themes
    {
        static void Frame(Transform world, float x0, float x1, Color floor, Color wall, float wallH, Color mark)
        {
            float len = x1 - x0, cx = (x0 + x1) * 0.5f;
            WorldKit.Box(world, "Floor", new Vector3(cx, -0.1f, 0f), new Vector3(len, 0.2f, 7.5f), floor);
            for (float x = x0 + 1f; x < x1; x += 2.4f)
                WorldKit.Box(world, "Mark", new Vector3(x, 0.005f, -1.9f), new Vector3(1.1f, 0.01f, 0.08f), mark);
            WorldKit.Box(world, "WallL", new Vector3(x0, wallH * 0.5f, 0f), new Vector3(0.4f, wallH, 8f), wall);
            WorldKit.Box(world, "WallR", new Vector3(x1, wallH * 0.5f, 0f), new Vector3(0.4f, wallH, 8f), wall);
        }

        static void Exit(Transform world, LevelDef def, Color frame, Color glow, float w = 2.6f, float h = 3.4f)
        {
            WorldKit.Box(world, "ExitFrame", new Vector3(def.BossLockX + 6f, h * 0.5f, 3.75f), new Vector3(w, h, 0.2f), frame);
            WorldKit.Box(world, "ExitGlow", new Vector3(def.BossLockX + 6f, h * 0.47f, 3.6f), new Vector3(w * 0.75f, h * 0.88f, 0.05f), glow, true);
        }

        // ---- tier 4: the back alleys ----

        static void Alley(Transform world, LevelDef def, float x0, float x1, System.Random rng)
        {
            float len = x1 - x0, cx = (x0 + x1) * 0.5f;
            var brick = new Color(0.16f, 0.09f, 0.08f);
            Frame(world, x0, x1, new Color(0.1f, 0.09f, 0.1f), brick, 7f, new Color(0.3f, 0.25f, 0.28f));
            WorldKit.Box(world, "BackWall", new Vector3(cx, 4f, 4f), new Vector3(len, 8f, 0.5f), brick * 0.8f);
            for (float x = x0 + 2f; x < x1; x += R(rng, 4f, 7f))
            {
                // Fire escape landing, a window with a warm light, laundry on a line.
                WorldKit.Box(world, "Landing", new Vector3(x, 3.4f, 3.3f), new Vector3(2.4f, 0.1f, 0.9f), new Color(0.07f, 0.07f, 0.08f));
                WorldKit.Box(world, "Rail", new Vector3(x, 3.9f, 2.85f), new Vector3(2.4f, 0.05f, 0.05f), new Color(0.07f, 0.07f, 0.08f));
                if (rng.NextDouble() < 0.6) WorldKit.Box(world, "Window", new Vector3(x + R(rng, -3f, 3f), R(rng, 2f, 5f), 3.7f), new Vector3(0.9f, 1.2f, 0.05f), new Color(1f, 0.7f, 0.4f) * R(rng, 0.5f, 0.9f), true);
                if (rng.NextDouble() < 0.4)
                    for (int c = 0; c < 4; c++)
                        WorldKit.Box(world, "Laundry", new Vector3(x + 2.4f + c * 0.35f, 4.6f, 3.2f), new Vector3(0.28f, 0.5f, 0.02f), Color.HSVToRGB(R(rng, 0f, 1f), 0.25f, 0.45f));
            }
            for (float x = x0 + 3f; x < x1; x += R(rng, 5f, 9f))
            {
                if (rng.NextDouble() < 0.5) WorldKit.Box(world, "Bin", new Vector3(x, 0.55f, 3.1f), new Vector3(0.9f, 1.1f, 0.7f), new Color(0.12f, 0.2f, 0.16f));
                else WorldKit.Barrel(world, new Vector3(x, 0.5f, 3.0f));
                WorldKit.Box(world, "Puddle", new Vector3(x + 2f, 0.01f, R(rng, -1f, 1.5f)), new Vector3(R(rng, 1f, 2.2f), 0.01f, R(rng, 0.6f, 1.2f)), new Color(0.05f, 0.07f, 0.12f), true);
            }
            for (float x = x0 + 6f; x < x1; x += 14f)
            {
                WorldKit.Box(world, "NeonSign", new Vector3(x, 4.5f, 3.6f), new Vector3(1.6f, 0.5f, 0.05f), Color.HSVToRGB(R(rng, 0.85f, 1f), 0.8f, 0.9f), true);
                WorldKit.PointLight(world, new Vector3(x, 4f, 2.4f), new Color(1f, 0.35f, 0.6f), 8f, 1.6f);
            }
            Exit(world, def, new Color(0.04f, 0.04f, 0.05f), Palette.Wraith, 1.8f, 3f);
        }

        // ---- tier 5 and 11: the tunnels and the freight line ----

        static void Subway(Transform world, LevelDef def, float x0, float x1, System.Random rng)
        {
            float len = x1 - x0, cx = (x0 + x1) * 0.5f;
            var tile = new Color(0.2f, 0.24f, 0.24f);
            Frame(world, x0, x1, new Color(0.12f, 0.13f, 0.13f), tile, 7f, new Color(0.7f, 0.6f, 0.1f) * 0.7f);
            WorldKit.Box(world, "Edge", new Vector3(cx, 0.01f, -3.3f), new Vector3(len, 0.02f, 0.3f), new Color(0.75f, 0.65f, 0.1f));
            WorldKit.Box(world, "TrackPit", new Vector3(cx, -0.6f, -4.6f), new Vector3(len, 0.2f, 2f), new Color(0.04f, 0.04f, 0.04f));
            WorldKit.Box(world, "BackWall", new Vector3(cx, 3.5f, 4f), new Vector3(len, 7f, 0.5f), tile * 0.8f);
            WorldKit.Box(world, "Ceiling", new Vector3(cx, 6.5f, 0f), new Vector3(len, 0.3f, 9f), tile * 0.5f);
            for (float x = x0 + 4f; x < x1; x += 10f)
            {
                WorldKit.Box(world, "Pillar", new Vector3(x, 3.2f, 3.3f), new Vector3(0.7f, 6.4f, 0.7f), tile * 1.1f);
                WorldKit.Box(world, "Strip", new Vector3(x + 5f, 6.2f, 0f), new Vector3(2.4f, 0.1f, 0.3f), new Color(0.8f, 1f, 0.9f), true);
                WorldKit.PointLight(world, new Vector3(x + 5f, 5.6f, 0.5f), new Color(0.6f, 1f, 0.85f), 9f, 1.4f);
            }
            for (float x = x0 + 3f; x < x1; x += R(rng, 7f, 12f))
            {
                if (rng.NextDouble() < 0.5) WorldKit.Box(world, "Bench", new Vector3(x, 0.4f, 3.0f), new Vector3(1.8f, 0.8f, 0.5f), new Color(0.3f, 0.2f, 0.1f));
                else WorldKit.Box(world, "Sign", new Vector3(x, 3.5f, 3.65f), new Vector3(1.4f, 0.5f, 0.05f), new Color(0.2f, 0.6f, 0.9f), true);
            }
            Exit(world, def, new Color(0.04f, 0.05f, 0.05f), new Color(0.3f, 1f, 0.7f), 2.2f, 3.2f);
        }

        // ---- tier 6, 13, 23: sewers ----

        static void Sewer(Transform world, LevelDef def, float x0, float x1, System.Random rng)
        {
            float len = x1 - x0, cx = (x0 + x1) * 0.5f;
            var brick = new Color(0.12f, 0.15f, 0.1f);
            Frame(world, x0, x1, new Color(0.08f, 0.1f, 0.08f), brick, 6f, new Color(0.25f, 0.4f, 0.2f));
            WorldKit.Box(world, "Channel", new Vector3(cx, -0.15f, -3.3f), new Vector3(len, 0.1f, 1.8f), new Color(0.15f, 0.4f, 0.2f) * 0.7f, true);
            WorldKit.Box(world, "BackWall", new Vector3(cx, 3.2f, 4f), new Vector3(len, 6.4f, 0.5f), brick * 0.85f);
            WorldKit.Box(world, "Vault", new Vector3(cx, 6.3f, 0f), new Vector3(len, 0.3f, 9f), brick * 0.6f);
            for (float x = x0 + 3f; x < x1; x += R(rng, 4f, 8f))
            {
                // Pipes and valves along the back wall, slime drips and a dim lamp.
                WorldKit.Box(world, "Pipe", new Vector3(x, R(rng, 2f, 4f), 3.6f), new Vector3(R(rng, 3f, 6f), 0.35f, 0.35f), new Color(0.2f, 0.17f, 0.12f));
                WorldKit.Box(world, "Valve", new Vector3(x + 1f, 1.2f, 3.55f), new Vector3(0.35f, 0.35f, 0.15f), new Color(0.5f, 0.1f, 0.1f));
                if (rng.NextDouble() < 0.5) WorldKit.Box(world, "Drip", new Vector3(x - 1f, 2.4f, 3.7f), new Vector3(0.08f, 3.2f, 0.04f), new Color(0.3f, 0.7f, 0.3f), true);
            }
            for (float x = x0 + 5f; x < x1; x += 12f)
            {
                WorldKit.Box(world, "Lamp", new Vector3(x, 4.8f, 2.8f), new Vector3(0.3f, 0.3f, 0.3f), new Color(0.8f, 1f, 0.5f), true);
                WorldKit.PointLight(world, new Vector3(x, 4.6f, 2f), new Color(0.6f, 1f, 0.4f), 8f, 1.3f);
            }
            for (float x = x0 + 2f; x < x1; x += R(rng, 8f, 14f)) WorldKit.Barrel(world, new Vector3(x, 0.5f, 3.1f));
            Exit(world, def, new Color(0.05f, 0.06f, 0.04f), new Color(0.5f, 1f, 0.3f), 2f, 2.6f);
        }

        // ---- tiers 12, 15, 21, 29: laboratories ----

        static void Lab(Transform world, LevelDef def, float x0, float x1, System.Random rng)
        {
            float len = x1 - x0, cx = (x0 + x1) * 0.5f;
            var white = new Color(0.55f, 0.6f, 0.62f);
            Frame(world, x0, x1, new Color(0.3f, 0.33f, 0.35f), white * 0.6f, 6.5f, new Color(0.2f, 0.5f, 0.9f));
            WorldKit.Box(world, "BackWall", new Vector3(cx, 3.2f, 4f), new Vector3(len, 6.4f, 0.5f), white * 0.7f);
            WorldKit.Box(world, "Ceiling", new Vector3(cx, 6.4f, 0f), new Vector3(len, 0.3f, 9f), white * 0.4f);
            for (float x = x0 + 3f; x < x1; x += 7f)
            {
                WorldKit.Box(world, "Panel", new Vector3(x, 6.2f, 0.5f), new Vector3(2.6f, 0.08f, 1.2f), new Color(0.85f, 0.95f, 1f), true);
                WorldKit.PointLight(world, new Vector3(x, 5.6f, 0.8f), new Color(0.75f, 0.9f, 1f), 9f, 1.5f);
            }
            for (float x = x0 + 3f; x < x1; x += R(rng, 5f, 9f))
            {
                int kind = rng.Next(3);
                if (kind == 0) // containment tube
                {
                    WorldKit.Cyl(world, "Tube", new Vector3(x, 1.5f, 3.2f), new Vector3(1.1f, 1.5f, 1.1f), new Color(0.2f, 0.7f, 0.9f) * 0.8f, true);
                    WorldKit.Box(world, "Base", new Vector3(x, 0.15f, 3.2f), new Vector3(1.4f, 0.3f, 1.4f), new Color(0.12f, 0.12f, 0.14f));
                }
                else if (kind == 1) // server rack
                {
                    WorldKit.Box(world, "Rack", new Vector3(x, 1.2f, 3.3f), new Vector3(1f, 2.4f, 0.8f), new Color(0.08f, 0.08f, 0.1f));
                    for (int l = 0; l < 4; l++) WorldKit.Box(world, "Led", new Vector3(x - 0.3f + (l % 2) * 0.6f, 0.8f + (l / 2) * 0.9f, 2.89f), new Vector3(0.08f, 0.08f, 0.02f), rng.NextDouble() < 0.5 ? Color.green : Palette.Blood, true);
                }
                else // bench with a sample case
                {
                    WorldKit.Box(world, "Bench", new Vector3(x, 0.5f, 3.2f), new Vector3(2.4f, 1f, 0.8f), new Color(0.35f, 0.37f, 0.4f));
                    WorldKit.Box(world, "Case", new Vector3(x, 1.2f, 3.2f), new Vector3(0.6f, 0.4f, 0.4f), new Color(0.3f, 0.9f, 1f) * 0.6f, true);
                }
            }
            Exit(world, def, new Color(0.15f, 0.17f, 0.2f), new Color(0.4f, 0.9f, 1f), 2.4f, 3.2f);
        }

        // ---- the hive: tiers 16 to 20, 22, 24 to 26 ----

        static void Hive(Transform world, LevelDef def, float x0, float x1, System.Random rng)
        {
            float len = x1 - x0, cx = (x0 + x1) * 0.5f;
            var flesh = new Color(0.14f, 0.08f, 0.16f);
            var glow = new Color(0.4f, 1f, 0.7f);
            Frame(world, x0, x1, new Color(0.09f, 0.05f, 0.1f), flesh, 7f, new Color(0.2f, 0.45f, 0.35f));
            WorldKit.Box(world, "BackWall", new Vector3(cx, 3.5f, 4.2f), new Vector3(len, 7f, 0.6f), flesh * 0.8f);
            WorldKit.Box(world, "Roof", new Vector3(cx, 7f, 0f), new Vector3(len, 0.4f, 9f), flesh * 0.6f);
            // Ribs: leaning, uneven, nothing quite straight.
            for (float x = x0 + 1.5f; x < x1; x += R(rng, 1.8f, 2.8f))
            {
                var rib = WorldKit.Box(world, "Rib", new Vector3(x, 3.5f, 3.8f), new Vector3(R(rng, 0.25f, 0.5f), R(rng, 6f, 7f), 0.4f), flesh * R(rng, 1f, 1.5f));
                rib.transform.rotation = Quaternion.Euler(0f, 0f, R(rng, -9f, 9f));
            }
            // Glowing nodules, hanging pods, drips.
            for (float x = x0 + 2f; x < x1; x += R(rng, 2.5f, 5f))
            {
                WorldKit.Box(world, "Nodule", new Vector3(x, R(rng, 0.6f, 4.5f), 3.5f), Vector3.one * R(rng, 0.2f, 0.5f), glow * R(rng, 0.5f, 1f), true);
                if (rng.NextDouble() < 0.35) WorldKit.Cyl(world, "Pod", new Vector3(x + 1f, 5.6f, R(rng, 1f, 3f)), new Vector3(0.7f, 0.9f, 0.7f), new Color(0.3f, 0.12f, 0.35f), true);
                if (rng.NextDouble() < 0.4) WorldKit.Box(world, "Tendril", new Vector3(x - 1f, 5.8f, 3.2f), new Vector3(0.1f, R(rng, 2f, 4f), 0.1f), glow * 0.5f, true);
            }
            for (float x = x0 + 6f; x < x1; x += 10f) WorldKit.PointLight(world, new Vector3(x, 3f, 2.5f), glow, 9f, 1.4f);
            Exit(world, def, flesh * 0.6f, glow, 2.8f, 3.6f);
        }

        // ---- tiers 7, 14, 26, 28, 30: the penthouse floors ----

        static void Penthouse(Transform world, LevelDef def, float x0, float x1, System.Random rng)
        {
            float len = x1 - x0, cx = (x0 + x1) * 0.5f;
            var gold = new Color(0.7f, 0.55f, 0.2f);
            var marble = new Color(0.22f, 0.2f, 0.2f);
            Frame(world, x0, x1, marble, new Color(0.14f, 0.1f, 0.08f), 7f, gold * 0.6f);
            WorldKit.Box(world, "BackWall", new Vector3(cx, 3.5f, 4f), new Vector3(len, 7f, 0.5f), new Color(0.12f, 0.09f, 0.07f));
            WorldKit.Box(world, "Ceiling", new Vector3(cx, 7f, 0f), new Vector3(len, 0.3f, 9f), new Color(0.08f, 0.06f, 0.05f));
            // Tall windows onto the night, columns between them, a chandelier every so often.
            for (float x = x0 + 4f; x < x1; x += 8f)
            {
                WorldKit.Box(world, "Window", new Vector3(x, 3.2f, 3.7f), new Vector3(3.2f, 4.4f, 0.05f), new Color(0.2f, 0.28f, 0.5f), true);
                WorldKit.Box(world, "Column", new Vector3(x + 4f, 3.4f, 3.4f), new Vector3(0.7f, 6.8f, 0.7f), gold * 0.55f);
                WorldKit.Box(world, "Trim", new Vector3(x + 4f, 0.2f, 3.4f), new Vector3(0.9f, 0.4f, 0.9f), gold);
            }
            for (float x = x0 + 8f; x < x1; x += 16f)
            {
                WorldKit.Box(world, "Chandelier", new Vector3(x, 5.8f, 0.5f), new Vector3(1.4f, 0.3f, 1.4f), gold, true);
                WorldKit.PointLight(world, new Vector3(x, 5.2f, 0.5f), new Color(1f, 0.82f, 0.55f), 11f, 2f);
            }
            for (float x = x0 + 3f; x < x1; x += R(rng, 6f, 10f))
            {
                if (rng.NextDouble() < 0.5) WorldKit.Box(world, "Sofa", new Vector3(x, 0.4f, 3.0f), new Vector3(2.2f, 0.8f, 0.9f), new Color(0.35f, 0.1f, 0.12f));
                else WorldKit.Box(world, "Plinth", new Vector3(x, 0.6f, 3.1f), new Vector3(0.6f, 1.2f, 0.6f), gold * 0.7f);
            }
            Exit(world, def, gold * 0.6f, new Color(1f, 0.85f, 0.5f), 2.6f, 3.6f);
        }
    }
}
