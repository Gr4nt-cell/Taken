using UnityEngine;
using UnityEngine.UI;

namespace Taken
{
    // Health / fury / guard bars, combo counter, status call-outs, control hints and the pause menu.
    // Pause menu: gamepad d-pad + A, keyboard W/S + Enter, or tap.
    public class BrawlerHud : MonoBehaviour
    {
        public static BrawlerHud I;

        RectTransform root;
        Font font;
        Image hpFill, furyFill, guardFill, hurtFlash, pauseDim;
        Text comboText, statusText, hintText, modeText, pauseTitle;
        Text[] pauseItems;
        RectTransform[] pauseRects;
        float hpW, furyW, guardW, barH;
        float comboPunch, statusTimer, flashAlpha, comboTimer;
        int selected;
        bool paused;
        Color statusColor = Color.white;

        public static BrawlerHud Create()
        {
            var go = new GameObject("HUD");
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var hud = go.AddComponent<BrawlerHud>();
            I = hud;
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

            hurtFlash = Img("HurtFlash", Art.Square, new Color(Palette.Blood.r, Palette.Blood.g, Palette.Blood.b, 0f));
            Stretch(hurtFlash.rectTransform);

            barH = h * 0.032f;
            hpW = h * 0.5f;
            furyW = h * 0.36f;
            guardW = h * 0.22f;
            hpFill = Bar("Health", margin, top, hpW, barH, Palette.Blood);
            furyFill = Bar("Fury", margin, top + barH * 1.5f, furyW, barH * 0.7f, Palette.Ember);
            guardFill = Bar("Guard", margin, top + barH * 2.6f, guardW, barH * 0.5f, new Color(0.6f, 0.7f, 0.85f));

            comboText = Txt("Combo", (int)(h * 0.07f), TextAnchor.MiddleRight, Palette.Gold);
            Place(comboText.rectTransform, new Vector2(1f, 0.62f), new Vector2(1f, 0.5f), new Vector2(-margin, 0f), new Vector2(h, h * 0.12f));

            statusText = Txt("Status", (int)(h * 0.06f), TextAnchor.MiddleCenter, Palette.Gold);
            Place(statusText.rectTransform, new Vector2(0.5f, 0.78f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(h * 2f, h * 0.1f));

            modeText = Txt("Mode", (int)(h * 0.035f), TextAnchor.UpperRight, Palette.Ash);
            Place(modeText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-margin - h * 0.12f, -top), new Vector2(h, h * 0.06f));

            hintText = Txt("Hint", (int)(h * 0.028f), TextAnchor.LowerLeft, new Color(Palette.Ash.r, Palette.Ash.g, Palette.Ash.b, 0.75f));
            Place(hintText.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(margin, h * 0.03f), new Vector2(h * 2.4f, h * 0.2f));

            // Pause overlay.
            pauseDim = Img("PauseDim", Art.Square, new Color(Palette.Night.r, Palette.Night.g, Palette.Night.b, 0.85f));
            Stretch(pauseDim.rectTransform);
            pauseTitle = Txt("PauseTitle", (int)(h * 0.1f), TextAnchor.MiddleCenter, Palette.Ember);
            Place(pauseTitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, h * 0.25f), new Vector2(h * 2f, h * 0.15f));
            pauseTitle.text = "PAUSED";

            pauseItems = new Text[3];
            pauseRects = new RectTransform[3];
            for (int i = 0; i < 3; i++)
            {
                pauseItems[i] = Txt("Item" + i, (int)(h * 0.055f), TextAnchor.MiddleCenter, Palette.Ash);
                pauseRects[i] = pauseItems[i].rectTransform;
                Place(pauseRects[i], new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, h * 0.06f - i * h * 0.12f), new Vector2(h * 1.4f, h * 0.1f));
            }

            SetPaused(false);
        }

        // ---- public feedback ----

        public void Combo(int n)
        {
            comboTimer = 2f;
            comboPunch = 1f;
            comboText.text = n > 1 ? n + " HITS" : "";
        }

        public void Status(string text, Color c)
        {
            statusText.text = text;
            statusColor = c;
            statusTimer = 1.2f;
        }

        public void HurtFlash() { flashAlpha = 0.4f; }

        // ---- per-frame ----

        void Update()
        {
            var f = GameInput.F;
            if (f.Pause) SetPaused(!paused);
            if (paused) UpdatePauseMenu(f);

            float dt = Time.unscaledDeltaTime;
            var p = TrainingArena.I != null ? TrainingArena.I.Player : null;
            if (p != null)
            {
                SetBar(hpFill, hpW, barH, p.Hp / p.MaxHp);
                SetBar(furyFill, furyW, barH * 0.7f, p.Fury / 100f);
                SetBar(guardFill, guardW, barH * 0.5f, p.Guard / Fighter.MaxGuard);
                furyFill.color = p.Fury >= 50f ? Palette.Ember : new Color(0.45f, 0.25f, 0.15f);
            }

            comboTimer -= dt;
            if (comboTimer <= 0f) comboText.text = "";
            comboPunch = Mathf.MoveTowards(comboPunch, 0f, dt * 5f);
            comboText.rectTransform.localScale = Vector3.one * (1f + comboPunch * 0.35f);

            statusTimer -= dt;
            var sc = statusColor;
            sc.a = Mathf.Clamp01(statusTimer / 0.3f);
            statusText.color = sc;

            flashAlpha = Mathf.MoveTowards(flashAlpha, 0f, dt * 1.6f);
            var fc = hurtFlash.color;
            fc.a = flashAlpha;
            hurtFlash.color = fc;

            modeText.text = "Dummy: " + DummyEnemy.Mode.ToString().ToUpper();
            hintText.text = GameInput.Active == Scheme.Touch ? "" : Hint();
        }

        string Hint()
        {
            if (GameInput.Active == Scheme.Gamepad)
            {
                return GameInput.Pad == PadStyle.PlayStation
                    ? "Left stick move   Square light   Triangle heavy   R1 kick   Cross dodge   Circle block (tap just before a hit to parry)   Hold R2 special   L1 grab   Options pause"
                    : "Left stick move   X light   Y heavy   RB kick   A dodge   B block (tap just before a hit to parry)   Hold RT special   LB grab   Start pause";
            }
            return "WASD move   J light   K heavy   L kick   Space dodge   Shift block (tap just before a hit to parry)   Hold Q special   E grab   Esc pause";
        }

        static void SetBar(Image fill, float w, float h, float frac)
        {
            fill.rectTransform.sizeDelta = new Vector2(w * Mathf.Clamp01(frac), h);
        }

        // ---- pause ----

        void SetPaused(bool on)
        {
            paused = on;
            TimeFx.Paused = on;
            pauseDim.enabled = on;
            pauseTitle.enabled = on;
            foreach (var t in pauseItems) t.enabled = on;
            selected = 0;
            if (on) RefreshPauseItems();
        }

        void RefreshPauseItems()
        {
            pauseItems[0].text = "Resume";
            pauseItems[1].text = "Dummy: " + DummyEnemy.Mode.ToString();
            pauseItems[2].text = "Restart";
            for (int i = 0; i < 3; i++)
            {
                bool sel = i == selected;
                pauseItems[i].color = sel ? Palette.Gold : Palette.Ash;
                if (sel && !pauseItems[i].text.StartsWith("> ")) pauseItems[i].text = "> " + pauseItems[i].text + " <";
            }
        }

        void UpdatePauseMenu(InputFrame f)
        {
            if (f.MenuDown) selected = (selected + 1) % 3;
            if (f.MenuUp) selected = (selected + 2) % 3;

            bool activate = f.MenuConfirm;
            foreach (var p in GameInput.Pointers)
            {
                if (!p.Began) continue;
                for (int i = 0; i < 3; i++)
                {
                    if (RectTransformUtility.RectangleContainsScreenPoint(pauseRects[i], p.Pos, null))
                    {
                        selected = i;
                        activate = true;
                    }
                }
            }

            if (activate)
            {
                switch (selected)
                {
                    case 0: SetPaused(false); return;
                    case 1: DummyEnemy.CycleMode(); break;
                    case 2:
                        SetPaused(false);
                        TrainingArena.I?.Restart();
                        return;
                }
            }
            RefreshPauseItems();
        }

        // ---- helpers ----

        Image Bar(string name, float margin, float top, float w, float h, Color color)
        {
            var bg = Img(name + "Bg", Art.Square, new Color(0f, 0f, 0f, 0.55f));
            Place(bg.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(margin, -top), new Vector2(w, h));
            var fill = Img(name, Art.Square, color);
            fill.transform.SetParent(bg.transform, false);
            Place(fill.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(w, h));
            return fill;
        }

        Image Img(string name, Sprite s, Color c)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(root, false);
            var img = go.AddComponent<Image>();
            img.sprite = s;
            img.color = c;
            img.raycastTarget = false;
            return img;
        }

        Text Txt(string name, int size, TextAnchor anchor, Color c)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(root, false);
            var t = go.AddComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.alignment = anchor;
            t.color = c;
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

        void OnDestroy()
        {
            if (I == this) I = null;
        }
    }
}
