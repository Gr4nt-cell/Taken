using System.Collections.Generic;
using UnityEngine;

namespace Taken
{
    // A weapon lying on the floor. Walk over it empty-handed to pick it up, or press Grab near it to swap.
    public class WeaponPickup : MonoBehaviour
    {
        public static readonly List<WeaponPickup> All = new();

        public WeaponInstance Item;
        float readyAt, born, expires;
        Transform model;
        SpriteRenderer ring;

        public bool Ready => Time.time >= readyAt;

        public static WeaponPickup Spawn(WeaponInstance item, Vector3 pos, float lockSeconds = 0.6f, float lifetime = 25f)
        {
            var go = new GameObject("Pickup_" + item.Def.Name);
            go.transform.position = new Vector3(pos.x, 0f, Mathf.Clamp(pos.z, Arena.ZMin, Arena.ZMax));
            var p = go.AddComponent<WeaponPickup>();
            p.Item = item;
            p.readyAt = Time.time + lockSeconds;
            p.born = Time.time;
            p.expires = lifetime > 0f ? Time.time + lifetime : float.MaxValue;

            p.model = Weapons.MakeModel(item.Def, go.transform);
            p.model.localPosition = new Vector3(0f, 0.35f, 0f);
            p.model.localRotation = Quaternion.Euler(0f, 0f, 90f);

            p.ring = Art.Make("Ring", Art.Ring, new Color(Palette.Gold.r, Palette.Gold.g, Palette.Gold.b, 0.7f), 0.9f, 3, go.transform);
            p.ring.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            p.ring.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            return p;
        }

        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        void Update()
        {
            float t = Time.time - born;
            model.localPosition = new Vector3(0f, 0.38f + Mathf.Sin(t * 3f) * 0.05f, 0f);
            model.localRotation = Quaternion.Euler(0f, t * 60f, 90f);

            float blink = 1f;
            if (Time.time > expires - 4f) blink = Mathf.Sin(Time.time * 14f) > 0f ? 1f : 0.25f; // about to vanish
            var c = ring.color;
            c.a = (0.45f + 0.25f * Mathf.Sin(t * 4f)) * blink;
            ring.color = c;

            if (Time.time >= expires) Destroy(gameObject);
        }

        // Closest pickup the fighter can reach, or null.
        public static WeaponPickup Near(Vector3 p, float reachX = 0.9f, float reachZ = 0.8f)
        {
            WeaponPickup best = null;
            float bestD = float.MaxValue;
            foreach (var w in All)
            {
                if (!w.Ready) continue;
                float dx = Mathf.Abs(w.transform.position.x - p.x), dz = Mathf.Abs(w.transform.position.z - p.z);
                if (dx > reachX || dz > reachZ) continue;
                if (dx + dz < bestD) { bestD = dx + dz; best = w; }
            }
            return best;
        }

        public static void ClearAll()
        {
            for (int i = All.Count - 1; i >= 0; i--) if (All[i] != null) Destroy(All[i].gameObject);
        }
    }
}
