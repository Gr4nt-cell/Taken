using UnityEngine;

namespace Taken
{
    // Small helpers for building scenery from primitives, shared by the training yard and the levels.
    public static class WorldKit
    {
        public static void Atmosphere()
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.22f, 0.19f, 0.3f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = Palette.Night;
            RenderSettings.fogDensity = 0.018f;

            // Reuse the scene's directional light if there is one, otherwise make a cold moon light.
            Light sun = null;
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional) { sun = l; break; }
            if (sun == null) sun = new GameObject("Moon").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(0.55f, 0.6f, 0.9f);
            sun.intensity = 0.9f;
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
            g.GetComponent<Renderer>().sharedMaterial = emissive ? Mats.Emissive(color) : Mats.Make(color, 0f, 0.15f);
        }
    }
}
