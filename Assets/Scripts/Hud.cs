using UnityEngine;
using UnityEngine.UI;

namespace Taken
{
    // Screen-space UI built in code: health bar, dawn timer, kills, toast, joystick, title and end screens.
    public class Hud : MonoBehaviour
    {
        RectTransform root;
        Text title, sub, prompt, timeText, killText, toast, stats;
        Image dim, hpBg, hpFill, flash, joyRing, joyThumb;
        float hpWidth, toastTimer, flashAlpha, promptClock;
        Font font;

        public static Hud Create()
        {
            var go = new GameObject("HUD");
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var hud = go.AddComponent<Hud>();
            hud.Build();
            return hud;
        }

        void Build()
        {
            root = GetComponent<RectTransform>();
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            float h = Screen.height;
            var safe = Screen.safeArea;
            float margin = Mathf.Max(safe.xMin, Screen.width - safe.xMax, h * 0.03f);
            float top = Mathf.Max(Screen.height - safe.yMax, 0f) + h * 0.03f;

            // Hurt flash (behind everything else).
            flash = MakeImage("Flash", Art.Square, new Color(Palette.Blood.r, Palette.Blood.g, Palette.Blood.b, 0f));
            Stretch(flash.rectTransform);

            // Health bar, top left.
            hpWidth = h * 0.42f;
            float hpHeight = h * 0.035f;
            hpBg = MakeImage("HpBg", Art.Square, new Color(0f, 0f, 0f, 0.5f));
            Place(hpBg.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(margin, -top), new Vector2(hpWidth, hpHeight));
            hpFill = MakeImage("HpFill", Art.Square, Palette.Ember);
            hpFill.transform.SetParent(hpBg.transform, false);
            Place(hpFill.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(hpWidth, hpHeight));

            // Dawn timer, top center. Kills, top right.
            timeText = MakeText("Time", (int)(h * 0.05f), TextAnchor.UpperCenter, Palette.Ash);
            Place(timeText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -top), new Vector2(h * 1.2f, h * 0.08f));
            killText = MakeText("Kills", (int)(h * 0.04f), TextAnchor.UpperRight, Palette.Gold);
            Place(killText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-margin, -top), new Vector2(h * 0.6f, h * 0.07f));

            // Toast under the timer.
            toast = MakeText("Toast", (int)(h * 0.045f), TextAnchor.MiddleCenter, Palette.Gold);
            Place(toast.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -top - h * 0.11f), new Vector2(h * 1.6f, h * 0.08f));
            toast.color = Clear(Palette.Gold);

            // Joystick.
            float r = Inp.JoyRadius;
            joyRing = MakeImage("JoyRing", Art.Ring, new Color(1f, 1f, 1f, 0.3f));
            Place(joyRing.rectTransform, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(r * 2f, r * 2f));
            joyThumb = MakeImage("JoyThumb", Art.Circle, new Color(Palette.Gold.r, Palette.Gold.g, Palette.Gold.b, 0.5f));
            Place(joyThumb.rectTransform, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(r * 0.8f, r * 0.8f));
            joyRing.enabled = joyThumb.enabled = false;

            // Title / end overlay.
            dim = MakeImage("Dim", Art.Square, new Color(Palette.Night.r, Palette.Night.g, Palette.Night.b, 0.78f));
            Stretch(dim.rectTransform);
            title = MakeText("Title", (int)(h * 0.16f), TextAnchor.MiddleCenter, Palette.Ember);
            Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, h * 0.16f), new Vector2(h * 2f, h * 0.22f));
            sub = MakeText("Sub", (int)(h * 0.05f), TextAnchor.MiddleCenter, Palette.Ash);
            Place(sub.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -h * 0.02f), new Vector2(h * 2f, h * 0.2f));
            stats = MakeText("Stats", (int)(h * 0.045f), TextAnchor.MiddleCenter, Palette.Gold);
            Place(stats.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -h * 0.17f), new Vector2(h * 2f, h * 0.08f));
            prompt = MakeText("Prompt", (int)(h * 0.05f), TextAnchor.MiddleCenter, Palette.Ash);
            Place(prompt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -h * 0.3f), new Vector2(h * 2f, h * 0.1f));
        }

        // ---- states ----

        public void ShowTitle()
        {
            SetOverlay(true);
            title.text = "TAKEN";
            title.color = Palette.Ember;
            sub.text = "The dark took everyone else.\nKeep the ember alive until dawn.";
            stats.text = "Drag to move. The ember fires on its own.";
            prompt.text = "TAP TO BEGIN";
            SetHudVisible(false);
        }

        public void ShowPlaying()
        {
            SetOverlay(false);
            SetHudVisible(true);
        }

        public void ShowEnd(bool won, int kills, float seconds)
        {
            SetOverlay(true);
            title.text = won ? "DAWN" : "TAKEN";
            title.color = won ? Palette.Gold : Palette.Blood;
            sub.text = won ? "You held on. The light is back." : "The ember went out.";
            stats.text = $"Survived {Mathf.FloorToInt(seconds / 60f)}:{Mathf.FloorToInt(seconds % 60f):00}    Taken stopped: {kills}";
            prompt.text = "TAP TO TRY AGAIN";
            SetHudVisible(false);
        }

        void SetOverlay(bool on)
        {
            dim.enabled = on;
            title.enabled = sub.enabled = stats.enabled = prompt.enabled = on;
        }

        void SetHudVisible(bool on)
        {
            hpBg.enabled = on;
            hpFill.enabled = on;
            timeText.enabled = killText.enabled = on;
            if (!on)
            {
                toast.color = Clear(toast.color);
                joyRing.enabled = joyThumb.enabled = false;
            }
        }

        // ---- per-frame ----

        public void Refresh(float hpFrac, float elapsed, float dawn, int kills)
        {
            hpFill.rectTransform.sizeDelta = new Vector2(hpWidth * Mathf.Clamp01(hpFrac), hpFill.rectTransform.sizeDelta.y);
            hpFill.color = hpFrac < 0.3f ? Palette.Blood : Palette.Ember;
            int left = Mathf.Max(0, Mathf.CeilToInt(dawn - elapsed));
            timeText.text = $"DAWN IN {left / 60}:{left % 60:00}";
            killText.text = $"Taken stopped: {kills}";
        }

        public void Toast(string message)
        {
            toast.text = message;
            toastTimer = 2.2f;
        }

        public void Flash() => flashAlpha = 0.45f;

        public void Tick(float dt)
        {
            if (toastTimer > 0f)
            {
                toastTimer -= dt;
                var c = Palette.Gold;
                c.a = Mathf.Clamp01(toastTimer / 0.5f);
                toast.color = c;
            }

            flashAlpha = Mathf.MoveTowards(flashAlpha, 0f, dt * 1.6f);
            var f = flash.color;
            f.a = flashAlpha;
            flash.color = f;

            promptClock += dt;
            if (prompt.enabled)
            {
                var c = Palette.Ash;
                c.a = 0.55f + 0.45f * Mathf.Sin(promptClock * 4f);
                prompt.color = c;
            }

            bool joy = Inp.JoyActive && !dim.enabled;
            joyRing.enabled = joyThumb.enabled = joy;
            if (joy)
            {
                float r = Inp.JoyRadius;
                joyRing.rectTransform.anchoredPosition = Inp.JoyOrigin;
                joyThumb.rectTransform.anchoredPosition = Inp.JoyOrigin + Vector2.ClampMagnitude(Inp.JoyPos - Inp.JoyOrigin, r);
            }
        }

        // ---- helpers ----

        Image MakeImage(string name, Sprite sprite, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(root, false);
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        Text MakeText(string name, int size, TextAnchor anchor, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(root, false);
            var t = go.AddComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.alignment = anchor;
            t.color = color;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        static void Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        static Color Clear(Color c)
        {
            c.a = 0f;
            return c;
        }
    }
}
