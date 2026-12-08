using UnityEngine;

namespace Taken
{
    // Small helpers for building scenery from primitives, shared by the training yard and the levels.
    public static class WorldKit
    {
        public static void Atmosphere() { Atmosphere(new Color(0.22f, 0.19f, 0.3f), Palette.Night, 0.018f, new Color(0.55f, 0.6f, 0.9f), 0.9f); }

        public static void Atmosphere(TierDef t) { Atmosphere(t.Ambient, t.Fog, t.FogDensity, t.Moon, t.MoonIntensity); }

        public static void Atmosphere(Color ambient, Color fog, float density, Color moon, float moonIntensity)
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = ambient;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = fog;
            RenderSettings.fogDensity = density;

            // Reuse the scene's directional light if there is one, otherwise make a cold moon light.
            Light sun = null;
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional) { sun = l; break; }
            if (sun == null) sun = new GameObject("Moon").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = moon;
            sun.intensity = moonIntensity;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(38f, -25f, 0f);
        }

        public static GameObject Box(Transform parent, string name, Vector3 pos, Vector3 scale, Color color, bool emissive = false)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name = name;
            g.transform.SetParent(parent, false);
            g.transform.position = pos;
            g.transform.localScale = scale;
            Strip(g, color, emissive);
            return g;
        }

        public static GameObject Cyl(Transform parent, string name, Vector3 pos, Vector3 scale, Color color, bool emissive = false)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            g.name = name;
            g.transform.SetParent(parent, false);
            g.transform.position = pos;
            g.transform.localScale = scale;
            Strip(g, color, emissive);
            return g;
        }

        public static void PointLight(Transform parent, Vector3 pos, Color color, float range, float intensity)
        {
            var lg = new GameObject("Light");
            lg.transform.SetParent(parent, false);
            lg.transform.position = pos;
            var l = lg.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.range = range;
            l.intensity = intensity;
            l.shadows = LightShadows.None;
        }

        public static void Barrel(Transform parent, Vector3 pos)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            g.name = "Barrel";
            g.transform.SetParent(parent, false);
            g.transform.position = pos;
            g.transform.localScale = new Vector3(0.7f, 0.5f, 0.7f);
            Strip(g, new Color(0.25f, 0.15f, 0.13f), false);
        }

        public static void Lamp(Transform parent, float x)
        {
            Box(parent, "LampPost", new Vector3(x, 2.2f, 3.2f), new Vector3(0.12f, 4.4f, 0.12f), new Color(0.1f, 0.1f, 0.12f));
            Box(parent, "LampBulb", new Vector3(x, 4.4f, 3.0f), new Vector3(0.4f, 0.25f, 0.4f), Palette.Gold, true);
            var lg = new GameObject("LampLight");
            lg.transform.SetParent(parent, false);
            lg.transform.position = new Vector3(x, 4.1f, 2.2f);
            var l = lg.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.62f, 0.32f);
            l.range = 9f;
            l.intensity = 2.2f;
            l.shadows = LightShadows.None;
        }

        static void Strip(GameObject g, Color color, bool emissive)
        {
            var col = g.GetComponent<Collider>();
            if (col != null) Object.Destroy(col); // scenery is purely visual: all hits are resolved by Combat
            g.GetComponent<Renderer>().sharedMaterial = Shared(color, emissive);
        }

        // Scenery uses a lot of boxes: share one material per distinct colour instead of making one each.
        static readonly System.Collections.Generic.Dictionary<int, Material> matCache = new();

        static Material Shared(Color c, bool emissive)
        {
            int key = ((int)(c.r * 255f) << 24) ^ ((int)(c.g * 255f) << 16) ^ ((int)(c.b * 255f) << 8) ^ (emissive ? 0x55 : 0);
            if (!matCache.TryGetValue(key, out var m) || m == null)
                matCache[key] = m = emissive ? Mats.Emissive(c) : Mats.Make(c, 0f, 0.15f);
            return m;
        }
    }
}
