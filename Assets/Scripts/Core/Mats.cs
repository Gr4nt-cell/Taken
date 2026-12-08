using UnityEngine;
using UnityEngine.Rendering;

namespace Taken
{
    // Creates materials that work in URP (the target) and fall back to the Built-in pipeline.
    public static class Mats
    {
        static Shader lit, unlit;

        static Shader Lit
        {
            get
            {
                if (lit == null)
                {
                    bool urp = GraphicsSettings.currentRenderPipeline != null;
                    lit = Shader.Find(urp ? "Universal Render Pipeline/Lit" : "Standard");
                    if (lit == null) lit = Shader.Find("Standard");
                    if (lit == null) lit = Shader.Find("Sprites/Default");
                }
                return lit;
            }
        }

        static Shader Unlit
        {
            get
            {
                if (unlit == null)
                {
                    bool urp = GraphicsSettings.currentRenderPipeline != null;
                    unlit = Shader.Find(urp ? "Universal Render Pipeline/Unlit" : "Unlit/Color");
                    if (unlit == null) unlit = Shader.Find("Unlit/Color");
                    if (unlit == null) unlit = Shader.Find("Sprites/Default");
                }
                return unlit;
            }
        }

        public static Material Make(Color c, float metallic = 0f, float smoothness = 0.3f)
        {
            var m = new Material(Lit);
            SetColor(m, c);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
            return m;
        }

        public static Material Emissive(Color c)
        {
            var m = new Material(Unlit);
            SetColor(m, c);
            return m;
        }

        public static void SetColor(Material m, Color c)
        {
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        }
    }
}
