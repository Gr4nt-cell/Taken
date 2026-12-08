using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Taken
{
    // Health / fury / guard bars, weapon, combo counter, status call-outs, boss bar, level banners, GO arrow,
    // control hints and the menu (pause, results). Menus: gamepad d-pad + A, keyboard W/S + Enter, or tap.
    public class BrawlerHud : MonoBehaviour
    {
        public static BrawlerHud I;

        const int MaxItems = 8;

        RectTransform root;
        Font font;
        Image hpFill, furyFill, guardFill, hurtFlash, menuDim, bossFill, bossBg;
        Text comboText, statusText, hintText, topText, weaponText, goText, bannerTitle, bannerSub, bossName, menuTitle, menuInfo;
        Text[] menuTexts;
        RectTransform[] menuRects;
        float hpW, furyW, guardW, barH, bossW, bossH, uiH;
        Image bossShield;
        readonly Image[] bossTicks = new Image[2];
        float comboPunch, statusTimer, flashAlpha, comboTimer, bannerTimer, bannerMax = 1f;
        int selected;
        bool menuOpen, menuClosable, menuPauses = true, goOn;
        Canvas canvas;
        List<MenuEntry> items = new();
        Color statusColor = Color.white;

        public static BrawlerHud Create()
        {
            var go = new GameObject("HUD");
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var hud = go.AddComponent<BrawlerHud>();
            I = hud;
            hud.canvas = canvas;
            hud.Build();
            return hud;
        }

        void Build()
        {
            root = GetComponent<RectTransform>();
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            float h = Screen.height;
            uiH = h;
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

            weaponText = Txt("Weapon", (int)(h * 0.04f), TextAnchor.UpperLeft, Palette.Gold);
            Place(weaponText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(margin, -(top + barH * 3.5f)), new Vector2(h, h * 0.06f));

            comboText = Txt("Combo", (int)(h * 0.07f), TextAnchor.MiddleRight, Palette.Gold);
            Place(comboText.rectTransform, new Vector2(1f, 0.62f), new Vector2(1f, 0.5f), new Vector2(-margin, 0f), new Vector2(h, h * 0.12f));

            statusText = Txt("Status", (int)(h * 0.06f), TextAnchor.MiddleCenter, Palette.Gold);
            Place(statusText.rectTransform, new Vector2(0.5f, 0.78f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(h * 2f, h * 0.1f));

            bannerTitle = Txt("BannerTitle", (int)(h * 0.09f), TextAnchor.MiddleCenter, Palette.Ember);
            Place(bannerTitle.rectTransform, new Vector2(0.5f, 0.62f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(h * 2.4f, h * 0.14f));
            bannerSub = Txt("BannerSub", (int)(h * 0.04f), TextAnchor.UpperCenter, Palette.Ash);
            Place(bannerSub.rectTransform, new Vector2(0.5f, 0.62f), new Vector2(0.5f, 1f), new Vector2(0f, -h * 0.08f), new Vector2(h * 2.4f, h * 0.2f));

            goText = Txt("Go", (int)(h * 0.08f), TextAnchor.MiddleRight, Palette.Gold);
            Place(goText.rectTransform, new Vector2(1f, 0.58f), new Vector2(1f, 0.5f), new Vector2(-margin, 0f), new Vector2(h * 0.8f, h * 0.12f));
            goText.text = "GO >>";
            goText.enabled = false;

            topText = Txt("Top", (int)(h * 0.032f), TextAnchor.UpperRight, Palette.Ash);
            Place(topText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-margin - h * 0.12f, -top), new Vector2(h * 1.2f, h * 0.06f));

            hintText = Txt("Hint", (int)(h * 0.028f), TextAnchor.LowerLeft, new Color(Palette.Ash.r, Palette.Ash.g, Palette.Ash.b, 0.75f));
            Place(hintText.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(margin, h * 0.03f), new Vector2(h * 2.4f, h * 0.2f));

            // Boss bar, top centre.
            bossW = h * 1.1f;
            bossH = h * 0.034f;
            bossBg = Img("BossBg", Art.Square, new Color(0f, 0f, 0f, 0.6f));
            Place(bossBg.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -(top + h * 0.045f)), new Vector2(bossW, bossH));
            bossFill = Img("BossFill", Art.Square, Palette.Brute);
            bossFill.transform.SetParent(bossBg.transform, false);
            Place(bossFill.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(bossW, bossH));
            bossName = Txt("BossName", (int)(h * 0.035f), TextAnchor.LowerCenter, Palette.Ash);
            bossName.transform.SetParent(bossBg.transform, false);
            Place(bossName.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0f), new Vector2(0f, h * 0.004f), new Vector2(bossW, h * 0.05f));

            // Phase markers on the bar (majors) and a thin shield bar underneath.
            for (int i = 0; i < bossTicks.Length; i++)
            {
                bossTicks[i] = Img("BossTick" + i, Art.Square, new Color(1f, 1f, 1f, 0.85f));
                bossTicks[i].transform.SetParent(bossBg.transform, false);
                Place(bossTicks[i].rectTransform, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(h * 0.004f, bossH * 1.5f));
            }
            bossShield = Img("BossShield", Art.Square, Palette.Wraith);
            bossShield.transform.SetParent(bossBg.transform, false);
            Place(bossShield.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, -h * 0.004f), new Vector2(bossW, h * 0.012f));
            SetBossVisible(false);

            // Menu overlay.
            menuDim = Img("MenuDim", Art.Square, new Color(Palette.Night.r, Palette.Night.g, Palette.Night.b, 0.88f));
            Stretch(menuDim.rectTransform);
            menuTitle = Txt("MenuTitle", (int)(h * 0.09f), TextAnchor.MiddleCenter, Palette.Ember);
            Place(menuTitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, h * 0.34f), new Vector2(h * 2.2f, h * 0.14f));
            menuInfo = Txt("MenuInfo", (int)(h * 0.036f), TextAnchor.UpperCenter, Palette.Ash);
            Place(menuInfo.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1f), new Vector2(0f, h * 0.25f), new Vector2(h * 2f, h * 0.24f));

            menuTexts = new Text[MaxItems];
            menuRects = new RectTransform[MaxItems];
            for (int i = 0; i < MaxItems; i++)
            {
                menuTexts[i] = Txt("Item" + i, (int)(h * 0.05f), TextAnchor.MiddleCenter, Palette.Ash);
                menuRects[i] = menuTexts[i].rectTransform;
                Place(menuRects[i], new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -h * 0.02f - i * h * 0.105f), new Vector2(h * 1.4f, h * 0.09f));
            }

            SetMenuVisible(false);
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

        public void Banner(string title, string sub, float seconds)
        {
            bannerTitle.text = title;
            bannerSub.text = sub;
            bannerTimer = bannerMax = seconds;
        }

        public void Go(bool on) { goOn = on; }

        public void HurtFlash() { flashAlpha = 0.4f; }

        // ---- menus ----

        public void OpenMenu(string title, string info, List<MenuEntry> list, bool closable = false, bool pauseTime = true)
        {
            items = list;
            // Long menus (title screen) pack tighter so seven items fit.
            float step = list.Count <= 5 ? 0.105f : list.Count <= 7 ? 0.07f : 0.06f;
            for (int i = 0; i < MaxItems; i++)
                menuRects[i].anchoredPosition = new Vector2(0f, -uiH * 0.02f - i * uiH * step);
            menuPauses = pauseTime;
            menuTitle.text = title;
            menuInfo.text = info ?? "";
            menuClosable = closable;
            selected = 0;
            SetMenuVisible(true);
            RefreshMenu();
        }

        public void SetMenuInfo(string text) { if (menuInfo != null) menuInfo.text = text ?? ""; }

        public void CloseMenu()
        {
            if (menuOpen) SetMenuVisible(false);
        }

        void SetMenuVisible(bool on)
        {
            menuOpen = on;
            TimeFx.Paused = on && menuPauses;
            menuDim.enabled = on;
            menuTitle.enabled = on;
            menuInfo.enabled = on;
            foreach (var t in menuTexts) t.enabled = on;
        }

        void SetBossVisible(bool on)
        {
            bossBg.enabled = on;
            bossFill.enabled = on;
            bossName.enabled = on;
            if (!on)
            {
                bossShield.enabled = false;
                foreach (var t in bossTicks) t.enabled = false;
            }
        }

        void RefreshMenu()
        {
            for (int i = 0; i < MaxItems; i++)
            {
                bool has = i < items.Count;
                menuTexts[i].enabled = menuOpen && has;
                if (!has) continue;
                bool sel = i == selected;
                menuTexts[i].color = sel ? Palette.Gold : Palette.Ash;
                string label = items[i].Label();
                menuTexts[i].text = sel ? "> " + label + " <" : label;
            }
        }

        void UpdateMenu(InputFrame f)
        {
            int n = Mathf.Max(1, items.Count);
            if (f.MenuDown) selected = (selected + 1) % n;
            if (f.MenuUp) selected = (selected + n - 1) % n;

            bool activate = f.MenuConfirm;
            foreach (var p in GameInput.Pointers)
            {
                if (!p.Began) continue;
                for (int i = 0; i < items.Count; i++)
                {
                    if (RectTransformUtility.RectangleContainsScreenPoint(menuRects[i], p.Pos, null))
                    {
                        selected = i;
                        activate = true;
                    }
                }
            }

            if (activate && selected < items.Count)
            {
                var list = items;
                list[selected].Do();
                if (!menuOpen || items != list) return; // the action closed or replaced the menu
            }
            RefreshMenu();
        }

        // ---- per-frame ----

        void Update()
        {
            var f = GameInput.F;
            var gd = GameDirector.I;

            // Cut-scenes draw their own UI; the HUD steps aside and ignores pause.
            if (canvas != null) canvas.enabled = !Cinematic.Active;
            if (Cinematic.Active) return;

            if (f.Pause && gd != null && gd.Mode != GameDirector.GameMode.Title && !TowerMap.IsOpen)
            {
                if (!menuOpen) OpenMenu("PAUSED", "", gd.PauseItems(), true);
                else if (menuClosable) CloseMenu();
            }
            if (menuOpen) UpdateMenu(f);

            float dt = Time.unscaledDeltaTime;
            var p = gd != null ? gd.Player : null;
            if (p != null)
            {
                SetBar(hpFill, hpW, barH, p.Hp / p.MaxHp);
                SetBar(furyFill, furyW, barH * 0.7f, p.Fury / 100f);
                SetBar(guardFill, guardW, barH * 0.5f, p.Guard / Fighter.MaxGuard);
                furyFill.color = p.Fury >= 50f ? Palette.Ember : new Color(0.45f, 0.25f, 0.15f);

                if (p.Weapon != null)
                {
                    var d = p.Weapon.Def;
                    weaponText.text = d.Name.ToUpper() + (d.Kind == WeaponKind.Gun ? "   " + p.Weapon.Left + " rounds" : "   " + p.Weapon.Left + " hits left");
                }
                else weaponText.text = "";
            }

            comboTimer -= dt;
            if (comboTimer <= 0f) comboText.text = "";
            comboPunch = Mathf.MoveTowards(comboPunch, 0f, dt * 5f);
            comboText.rectTransform.localScale = Vector3.one * (1f + comboPunch * 0.35f);

            statusTimer -= dt;
            var sc = statusColor;
            sc.a = Mathf.Clamp01(statusTimer / 0.3f);
            statusText.color = sc;

            bannerTimer -= dt;
            float ba = Mathf.Clamp01(bannerTimer / 0.4f) * Mathf.Clamp01((bannerMax - bannerTimer) / 0.2f);
            var bc = bannerTitle.color; bc.a = ba; bannerTitle.color = bc;
            var bs = bannerSub.color; bs.a = ba; bannerSub.color = bs;

            goText.enabled = goOn && !menuOpen;
            if (goText.enabled)
            {
                var gc = goText.color;
                gc.a = 0.4f + 0.6f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4f));
                goText.color = gc;
            }

            // Boss bar.
            var boss = gd != null ? gd.Boss : null;
            bool showBoss = boss != null && boss.Alive;
            if (bossBg.enabled != showBoss) SetBossVisible(showBoss);
            if (showBoss)
            {
                bossFill.rectTransform.sizeDelta = new Vector2(bossW * Mathf.Clamp01(boss.Hp / boss.MaxHp), bossH);
                bossFill.color = boss.Enraged ? Palette.Blood : Palette.Brute;
                string label = boss.BossDef.Name.ToUpper();
                if (boss.PhaseCount > 1) label += "   PHASE " + (boss.Phase + 1) + "/" + boss.PhaseCount;
                if (boss.Protected) label += "   PROTECTED";
                else if (boss.Overclocked) label += "   OVERCLOCKED";
                bossName.text = label;

                for (int i = 0; i < bossTicks.Length; i++)
                {
                    bool on = boss.PhaseCount > 1 && i < boss.BossDef.PhaseAt.Length && i < boss.PhaseCount - 1;
                    bossTicks[i].enabled = on;
                    if (on) bossTicks[i].rectTransform.anchoredPosition = new Vector2(bossW * boss.BossDef.PhaseAt[i], 0f);
                }
                float sf = boss.ShieldFrac;
                bossShield.enabled = sf >= 0f;
                if (sf >= 0f) bossShield.rectTransform.sizeDelta = new Vector2(bossW * sf, uiH * 0.012f);
            }

            flashAlpha = Mathf.MoveTowards(flashAlpha, 0f, dt * 1.6f);
            var fc = hurtFlash.color;
            fc.a = flashAlpha;
            hurtFlash.color = fc;

            if (gd != null && gd.Mode == GameDirector.GameMode.Level && gd.Level != null)
            {
                var lv = gd.Level;
                int wave = Mathf.Min(lv.WaveIndex + 1, lv.WaveCount);
                int m = (int)(lv.Elapsed / 60f), s = (int)(lv.Elapsed % 60f);
                topText.text = "Level " + lv.Def.Index + "   " + (lv.WaveIndex >= lv.WaveCount ? "BOSS" : "Wave " + wave + "/" + lv.WaveCount) + "   " + m + ":" + s.ToString("00");
            }
            else if (gd != null && gd.Mode == GameDirector.GameMode.Training) topText.text = "Training   dummies: " + DummyEnemy.Mode.ToString().ToLower();
            else topText.text = "";

            bool inTitle = gd != null && gd.Mode == GameDirector.GameMode.Title;
            hintText.text = GameInput.Active == Scheme.Touch || inTitle ? "" : Hint();
        }

        string Hint()
        {
            if (GameInput.Active == Scheme.Gamepad)
            {
                return GameInput.Pad == PadStyle.PlayStation
                    ? "Left stick move   Square light   Triangle heavy   R1 kick   Cross dodge   Circle block (tap before a hit to parry)   Hold R2 special   L1 grab or pick up   R3 drop weapon   Options pause"
                    : "Left stick move   X light   Y heavy   RB kick   A dodge   B block (tap before a hit to parry)   Hold RT special   LB grab or pick up   R3 drop weapon   Start pause";
            }
            return "WASD move   J light   K heavy   L kick   Space dodge   Shift block (tap before a hit to parry)   Hold Q special   E grab or pick up   R drop weapon   Esc pause";
        }

        static void SetBar(Image fill, float w, float h, float frac)
        {
            fill.rectTransform.sizeDelta = new Vector2(w * Mathf.Clamp01(frac), h);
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
