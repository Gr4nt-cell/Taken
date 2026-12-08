using UnityEngine;

namespace Taken
{
    // Art bible: a cold night lit only by one ember. Dark violet world, warm orange/gold for
    // anything the player owns, cold purple for anything that has been taken.
    public static class Palette
    {
        public static readonly Color Night = Hex("14101a");
        public static readonly Color Dust = Hex("2a2233");
        public static readonly Color Ash = Hex("d9d0e0");
        public static readonly Color Ember = Hex("ff7a3c");
        public static readonly Color Gold = Hex("ffd27a");
        public static readonly Color Wraith = Hex("8a4bd6");
        public static readonly Color Brute = Hex("4a2a8a");
        public static readonly Color Blood = Hex("e23d4f");

        static Color Hex(string h)
        {
            ColorUtility.TryParseHtmlString("#" + h, out var c);
            return c;
        }
    }

    // All art is generated at runtime so the project needs no imported assets.
    public static class Art
    {
        static Sprite circle, ring, square;

        public static Sprite Circle => circle != null ? circle : circle = Build(64, d => Mathf.Clamp01((1f - d) * 10f));
        public static Sprite Ring => ring != null ? ring : ring = Build(128, d => Mathf.Clamp01(1f - Mathf.Abs(d - 0.9f) * 24f));
        public static Sprite Square => square != null ? square : square = Build(4, d => 1f);

        static Sprite Build(int size, System.Func<float, float> alpha)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) / size * 2f - 1f;
                    float dy = (y + 0.5f) / size * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    px[y * size + x] = new Color(1f, 1f, 1f, alpha(d));
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        public static SpriteRenderer Make(string name, Sprite sprite, Color color, float scale, int order, Transform parent = null)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localScale = new Vector3(scale, scale, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = order;
            return sr;
        }
    }
}
