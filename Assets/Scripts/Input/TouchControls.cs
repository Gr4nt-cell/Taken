using UnityEngine;
using UnityEngine.UI;

namespace Taken
{
    // On-screen controls: floating joystick on the left, action buttons on the right, pause at top right.
    // Shown only while touch is the active scheme; hidden when a pad or keyboard is used.
    public class TouchControls : MonoBehaviour
    {
        enum B { Light, Heavy, Kick, Dodge, Block, Special, Grab, Drop, Count }

        const int None = int.MinValue;

        public float Opacity = 0.55f;
        public float Scale = 1f;

        readonly Image[] buttons = new Image[(int)B.Count];
        readonly Text[] labels = new Text[(int)B.Count];
        readonly Vector2[] centers = new Vector2[(int)B.Count];
        readonly float[] radii = new float[(int)B.Count];
        readonly int[] owner = new int[(int)B.Count];
        readonly bool[] held = new bool[(int)B.Count];
        readonly bool[] was = new bool[(int)B.Count];

        Image joyRing, joyThumb, pauseBtn;
        Text pauseLbl;
        int joyId = None;
        int pauseId = None;
        Vector2 joyOrigin, joyPos;
        Canvas canvas;
        Font font;
        PadStyle shownStyle = (PadStyle)(-1);

        public static TouchControls Create()
        {
            var go = new GameObject("TouchControls");
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 90;
            var tc = go.AddComponent<TouchControls>();
            tc.canvas = canvas;
            tc.Build();
            return tc;
        }

        void Build()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            float h = Screen.height;
            float u = h * 0.115f * Scale;                       // button radius
            var safe = Screen.safeArea;
            float right = Screen.width - Mathf.Max(0f, Screen.width - safe.xMax) - h * 0.04f;
            Vector2 c = new Vector2(right - u * 2.6f, u * 2.3f); // face-button cluster centre

            Place(B.Light, c + new Vector2(-1.25f * u, -0.2f * u), u);
            Place(B.Heavy, c + new Vector2(0f, 1.25f * u), u);
            Place(B.Kick, c + new Vector2(1.25f * u, -0.2f * u), u);
            Place(B.Dodge, c + new Vector2(0f, -1.45f * u), u * 0.85f);
            Place(B.Grab, c + new Vector2(1.6f * u, 1.45f * u), u * 0.7f);
            Place(B.Drop, c + new Vector2(-1.4f * u, 2.0f * u), u * 0.6f);
            Place(B.Block, c + new Vector2(-2.7f * u, 1.0f * u), u * 0.85f);
            Place(B.Special, c + new Vector2(-2.7f * u, -1.0f * u), u * 0.85f);

            for (int i = 0; i < owner.Length; i++) owner[i] = None;

            joyRing = MakeImage("JoyRing", Art.Ring, new Color(1f, 1f, 1f, 0.35f));
            joyThumb = MakeImage("JoyThumb", Art.Circle, new Color(Palette.Gold.r, Palette.Gold.g, Palette.Gold.b, 0.5f));
            joyRing.rectTransform.sizeDelta = Vector2.one * Inp.JoyR * 2f;
            joyThumb.rectTransform.sizeDelta = Vector2.one * Inp.JoyR * 0.8f;
            joyRing.enabled = joyThumb.enabled = false;

            float pr = h * 0.045f;
            pauseBtn = MakeImage("Pause", Art.Circle, new Color(0f, 0f, 0f, 0.45f));
            Anchor(pauseBtn.rectTransform, new Vector2(Screen.width - pr * 1.8f - (Screen.width - right - h * 0.04f), Screen.height - pr * 1.8f), pr * 2f);
            pauseLbl = MakeLabel(pauseBtn.rectTransform, "II", (int)(pr * 0.9f));

            ApplyLabels();
        }

        void Place(B b, Vector2 pos, float r)
        {
            int i = (int)b;
            centers[i] = pos;
            radii[i] = r;
            buttons[i] = MakeImage(b.ToString(), Art.Circle, new Color(1f, 1f, 1f, Opacity * 0.5f));
            Anchor(buttons[i].rectTransform, pos, r * 2f);
            labels[i] = MakeLabel(buttons[i].rectTransform, b.ToString(), (int)(r * 0.38f));
        }

        void ApplyLabels()
        {
            string[] names = { "LIGHT", "HEAVY", "KICK", "DODGE", "BLOCK", "SPECIAL", "GRAB", "DROP" };
            for (int i = 0; i < labels.Length; i++) labels[i].text = names[i];
        }

        // ---- per-frame, called from GameInput ----

        public void Tick(ref InputFrame f, bool visible)
        {
            canvas.enabled = visible;
            if (!visible)
            {
                for (int i = 0; i < owner.Length; i++) { owner[i] = None; held[i] = false; was[i] = false; }
                joyId = None;
                pauseId = None;
                return;
            }

            var ptrs = GameInput.Pointers;

            // The DROP button only exists while a weapon is in hand.
            var pl = GameDirector.I != null ? GameDirector.I.Player : null;
            buttons[(int)B.Drop].enabled = pl != null && pl.Weapon != null;
            labels[(int)B.Drop].enabled = buttons[(int)B.Drop].enabled;

            // Release anything whose finger lifted.
            for (int i = 0; i < owner.Length; i++)
                if (owner[i] != None && !Exists(owner[i])) owner[i] = None;
            if (joyId != None && !Exists(joyId)) joyId = None;
            if (pauseId != None && !Exists(pauseId)) pauseId = None;

            // Claim new touches.
            foreach (var p in ptrs)
            {
                if (!p.Began || IsClaimed(p.Id)) continue;

                if ((p.Pos - PauseCenter()).magnitude < PauseRadius() * 1.3f)
                {
                    pauseId = p.Id;
                    f.Pause = true;
                    continue;
                }

                int b = HitButton(p.Pos);
                if (b >= 0 && owner[b] == None) { owner[b] = p.Id; continue; }

                if (joyId == None && p.Pos.x < Screen.width * 0.5f)
                {
                    joyId = p.Id;
                    joyOrigin = p.Pos;
                    joyPos = p.Pos;
                }
            }

            // Joystick.
            bool joyActive = false;
            if (joyId != None)
            {
                foreach (var p in ptrs) if (p.Id == joyId) joyPos = p.Pos;
                joyActive = true;
                Vector2 v = (joyPos - joyOrigin) / Inp.JoyR;
                if (v.sqrMagnitude >= 0.04f) f.Move += Vector2.ClampMagnitude(v, 1f);
                f.Move = Vector2.ClampMagnitude(f.Move, 1f);
            }
            joyRing.enabled = joyThumb.enabled = joyActive;
            if (joyActive)
            {
                joyRing.rectTransform.anchoredPosition = joyOrigin;
                joyThumb.rectTransform.anchoredPosition = joyOrigin + Vector2.ClampMagnitude(joyPos - joyOrigin, Inp.JoyR);
            }

            // Buttons.
            for (int i = 0; i < owner.Length; i++) held[i] = owner[i] != None;

            f.Light |= Pressed(B.Light);
            f.Heavy |= Pressed(B.Heavy);
            f.Kick |= Pressed(B.Kick);
            f.Dodge |= Pressed(B.Dodge);
            f.Grab |= Pressed(B.Grab);
            f.Drop |= Pressed(B.Drop);
            f.BlockHeld |= held[(int)B.Block];
            f.SpecialHeld |= held[(int)B.Special];

            for (int i = 0; i < owner.Length; i++)
            {
                was[i] = held[i];
                var c = buttons[i].color;
                c.a = Opacity * (held[i] ? 1f : 0.5f);
                buttons[i].color = c;
                buttons[i].rectTransform.localScale = Vector3.one * (held[i] ? 1.08f : 1f);
            }
        }

        bool Pressed(B b) => held[(int)b] && !was[(int)b];

        static bool Exists(int id)
        {
            foreach (var p in GameInput.Pointers) if (p.Id == id) return true;
            return false;
        }

        bool IsClaimed(int id)
        {
            if (id == joyId || id == pauseId) return true;
            foreach (int o in owner) if (o == id) return true;
            return false;
        }

        int HitButton(Vector2 pos)
        {
            int best = -1;
            float bestD = float.MaxValue;
            for (int i = 0; i < centers.Length; i++)
            {
                if (!buttons[i].enabled) continue;
                float d = (pos - centers[i]).magnitude;
                if (d < radii[i] * 1.2f && d < bestD) { bestD = d; best = i; }
            }
            return best;
        }

        Vector2 PauseCenter() => pauseBtn.rectTransform.anchoredPosition;
        float PauseRadius() => pauseBtn.rectTransform.sizeDelta.x * 0.5f;

        // ---- helpers ----

        Image MakeImage(string name, Sprite sprite, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(transform, false);
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        Text MakeLabel(RectTransform parent, string text, int size)
        {
            var go = new GameObject("Label", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Text>();
            t.font = font;
            t.fontSize = Mathf.Max(10, size);
            t.alignment = TextAnchor.MiddleCenter;
            t.color = new Color(1f, 1f, 1f, 0.9f);
            t.text = text;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            var rt = t.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return t;
        }

        static void Anchor(RectTransform rt, Vector2 pos, float size)
        {
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = Vector2.one * size;
        }
    }

    // Shared joystick sizing.
    public static class Inp
    {
        public static float JoyR => Screen.height * 0.13f;
    }
}
