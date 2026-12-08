using UnityEngine;

namespace Taken
{
    // Extra primitives bolted onto a puppet: boss silhouettes, riot shields, antennae. Purely visual.
    public static class Decor
    {
        public static GameObject Add(Transform parent, PrimitiveType type, Vector3 localPos, Vector3 scale, Color c,
            bool glow = false, Vector3 euler = default)
        {
            var g = GameObject.CreatePrimitive(type);
            var col = g.GetComponent<Collider>();
            if (col != null) Object.Destroy(col);
            g.name = "Decor";
            g.transform.SetParent(parent, false);
            g.transform.localPosition = localPos;
            g.transform.localRotation = Quaternion.Euler(euler);
            g.transform.localScale = scale;
            g.GetComponent<Renderer>().sharedMaterial = glow ? Mats.Emissive(c) : Mats.Make(c, 0.3f, 0.35f);
            return g;
        }
    }
}
