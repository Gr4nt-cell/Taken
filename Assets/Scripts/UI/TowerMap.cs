using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Taken
{
    // The tower map: all 30 tiers as rows, top floor first, each with ten level cells, a bonus gauntlet cell, locks, stars,
    // boss and set-piece tags, and the tier's story state. Drag to scroll, tap a cell to select it, tap it again (or START) to play.
    // Gamepad / keyboard: up and down change the level, confirm plays, pause goes back.
    public class TowerMap : MonoBehaviour
    {
        public static TowerMap I;
        public static bool IsOpen => I != null;

        Action<LevelDef> onPlay;
        Action onBack;
        Font font;
        RectTransform root;
        float w, h, viewTop, viewBottom, rowH, pitch, cell, x0;
        float scroll, maxScroll;
        int selected;           // level index, or Levels.BonusBase + tier
        Text info, headline;

        class Row
        {
            public RectTransform Rt;
            public int Tier;
            public Text Label, Sub;
            public RectTransform[] Cells = new RectTransform[Tiers.PerTier + 1];   // last is the bonus cell
            public Image[] Fills = new Image[Tiers.PerTier + 1];
            public Image[] Frames = new Image[Tiers.PerTier + 1];
            public Text[] Txt = new Text[Tiers.PerTier + 1];
            public Text[] StarsTxt = new Text[Tiers.PerTier + 1];
        }

        readonly List<Row> rows = new();
        struct Btn { public RectTransform Rt; public Text Label; public Action Do; public Func<bool> Enabled; public Func<string> Text; }
        readonly List<Btn> buttons = new();

        // pointer tracking
        int dragId = -1;
        Vector2 dragStart, dragLast;
        bool moved;

        public static void Show(int focus, Action<LevelDef> play, Action back)
        {
            if (I != null) Destroy(I.gameObject);
            var go = new GameObject("TowerMap");
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 120;
            var m = go.AddComponent<TowerMap>();
            I = m;
            m.onPlay = play;
            m.onBack = back;
            m.Build(focus);
        }

        public static void Close()
        {
            if (I != null) Destroy(I.gameObject);
            I = null;
        }

        void OnDestroy() { if (I == this) I = null; }

        // ---- build ----

        static Color Dark = new Color(0.1f, 0.1f, 0.13f);

        void Build(int focus)
        {
            root = GetComponent<RectTransform>();
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            w = Screen.width;
            h = Screen.height;
            var safe = Screen.safeArea;
            float margin = Mathf.Max(safe.xMin, Screen.width - safe.xMax, h * 0.03f);

            viewTop = h * 0.86f;
            viewBottom = h * 0.27f;
            rowH = h * 0.17f;
            float aw = w * 0.62f - margin;
            pitch = aw / (Tiers.PerTier + 1);
            cell = Mathf.Min(pitch * 0.86f, rowH * 0.62f);
            x0 = w - margin - aw;

            var bg = Img("Bg", new Color(Palette.Night.r, Palette.Night.g, Palette.Night.b, 0.97f), root);
            Stretch(bg.rectTransform);

            var title = Txt("Title", (int)(h * 0.07f), TextAnchor.MiddleLeft, Palette.Ember, root);
            title.text = "THE TOWER";
            Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(margin, -h * 0.02f), new Vector2(w * 0.4f, h * 0.1f));
            headline = Txt("Headline", (int)(h * 0.034f), TextAnchor.MiddleRight, Palette.Ash, root);
            Place(headline.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-margin, -h * 0.03f), new Vector2(w * 0.55f, h * 0.08f));

            for (int t = Tiers.Count; t >= 1; t--) rows.Add(MakeRow(t, margin));
            maxScroll = Mathf.Max(0f, rows.Count * rowH - (viewTop - viewBottom));

            // Bottom panel: selected level info and buttons.
            var panel = Img("Panel", new Color(0f, 0f, 0f, 0.7f), root);
            Place(panel.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), Vector2.zero, new Vector2(w, viewBottom));
            info = Txt("Info", (int)(h * 0.03f), TextAnchor.UpperLeft, Palette.Ash, root);
            Place(info.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(margin, viewBottom - h * 0.02f - h * 0.17f), new Vector2(w * 0.6f, h * 0.17f));
            info.rectTransform.anchoredPosition = new Vector2(margin, h * 0.02f + h * 0.1f);
            info.rectTransform.sizeDelta = new Vector2(w - 2f * margin, viewBottom - h * 0.14f);
            info.rectTransform.pivot = new Vector2(0f, 0f);

            float bw = Mathf.Min(h * 0.5f, (w - 2f * margin - 3f * h * 0.02f) / 4f), bh = h * 0.08f, by = h * 0.02f;
            AddButton(0, margin, by, bw, bh, () => "BACK", () => true, () => Back());
            AddButton(1, margin + (bw + h * 0.02f), by, bw, bh, () => SaveData.EndlessBest > 0 ? "ENDLESS  (BEST " + SaveData.EndlessBest + ")" : "ENDLESS ARENA", () => SaveData.Unlocked > 10, () => PlayId(Levels.EndlessId));
            AddButton(2, margin + 2f * (bw + h * 0.02f), by, bw, bh, () => SaveData.DailyDone ? "DAILY: DONE" : "DAILY CHALLENGE", () => true, () => PlayId(Levels.DailyId));
            AddButton(3, margin + 3f * (bw + h * 0.02f), by, bw, bh, () => "START", () => IsPlayable(selected), () => PlayId(selected));

            selected = IsPlayable(focus) ? focus : SaveData.Unlocked;
            ScrollTo(selected);
            Refresh();
        }

        Row MakeRow(int tierNo, float margin)
        {
            var tier = Tiers.All[tierNo - 1];
            var row = new Row { Tier = tierNo };
            var go = new GameObject("Tier" + tierNo, typeof(RectTransform));
            go.transform.SetParent(root, false);
            row.Rt = go.GetComponent<RectTransform>();
            Place(row.Rt, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(w, rowH));

            var line = Img("Line", new Color(1f, 1f, 1f, 0.06f), row.Rt);
            Place(line.rectTransform, Vector2.zero, Vector2.zero, new Vector2(margin, 0f), new Vector2(w - 2f * margin, 2f));

            string name = tier.Name.Substring(tier.Name.IndexOf(':') + 2);
            row.Label = Txt("Label", (int)(h * 0.036f), TextAnchor.UpperLeft, Palette.Ash, row.Rt);
            row.Label.text = "TIER " + tierNo + "\n" + name;
            Place(row.Label.rectTransform, Vector2.zero, new Vector2(0f, 1f), new Vector2(margin, rowH * 0.9f), new Vector2(x0 - margin - 10f, rowH * 0.5f));
            row.Sub = Txt("Sub", (int)(h * 0.026f), TextAnchor.UpperLeft, Palette.Ash, row.Rt);
            Place(row.Sub.rectTransform, Vector2.zero, new Vector2(0f, 1f), new Vector2(margin, rowH * 0.42f), new Vector2(x0 - margin - 10f, rowH * 0.4f));

            for (int i = 0; i <= Tiers.PerTier; i++)
            {
                var c = new GameObject("Cell" + i, typeof(RectTransform));
                c.transform.SetParent(row.Rt, false);
                row.Cells[i] = c.GetComponent<RectTransform>();
                Place(row.Cells[i], Vector2.zero, new Vector2(0.5f, 0.5f), new Vector2(x0 + pitch * (i + 0.5f), rowH * 0.58f), new Vector2(cell, cell));

                row.Frames[i] = Img("Frame", Palette.Gold, row.Cells[i]);
                Place(row.Frames[i].rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(cell * 1.14f, cell * 1.14f));
                row.Fills[i] = Img("Fill", Dark, row.Cells[i]);
                Stretch(row.Fills[i].rectTransform);
                row.Txt[i] = Txt("N", (int)(cell * 0.38f), TextAnchor.MiddleCenter, Color.white, row.Cells[i]);
                Stretch(row.Txt[i].rectTransform);
                row.StarsTxt[i] = Txt("S", (int)(cell * 0.28f), TextAnchor.MiddleCenter, Palette.Gold, row.Rt);
                Place(row.StarsTxt[i].rectTransform, Vector2.zero, new Vector2(0.5f, 0.5f), new Vector2(x0 + pitch * (i + 0.5f), rowH * 0.58f - cell * 0.78f), new Vector2(pitch, cell * 0.4f));
            }
            return row;
        }

        void AddButton(int idx, float x, float y, float bw, float bh, Func<string> text, Func<bool> enabled, Action act)
        {
            var img = Img("Btn" + idx, new Color(1f, 1f, 1f, 0.1f), root);
            Place(img.rectTransform, Vector2.zero, Vector2.zero, new Vector2(x, y), new Vector2(bw, bh));
            var t = Txt("BtnText", (int)(h * 0.034f), TextAnchor.MiddleCenter, Palette.Ash, img.rectTransform);
            Stretch(t.rectTransform);
            buttons.Add(new Btn { Rt = img.rectTransform, Label = t, Do = act, Enabled = enabled, Text = text });
        }

        // ---- state ----

        static bool IsPlayable(int id)
        {
            if (id == Levels.DailyId) return true;
            if (id == Levels.EndlessId) return SaveData.Unlocked > 10;
            if (Levels.IsBonus(id)) return SaveData.BonusOpen(id - Levels.BonusBase);
            return id >= 1 && id <= SaveData.Unlocked;
        }

        void PlayId(int id)
        {
            if (!IsPlayable(id)) { Flash("LOCKED"); return; }
            var def = Levels.Get(id);
            Close();
            onPlay?.Invoke(def);
        }

        void Back() { Close(); onBack?.Invoke(); }

        float flashUntil;
        string flashText;
        void Flash(string s) { flashText = s; flashUntil = Time.unscaledTime + 1.6f; }

        void ScrollTo(int id)
        {
            int tier = Levels.IsBonus(id) ? id - Levels.BonusBase : Mathf.Clamp((id - 1) / Tiers.PerTier + 1, 1, Tiers.Count);
            int r = Tiers.Count - tier;   // row index from the top
            float want = r * rowH - ((viewTop - viewBottom) - rowH) * 0.5f;
            scroll = Mathf.Clamp(want, 0f, maxScroll);
        }

        void Refresh()
        {
            headline.text = "STARS " + SaveData.TotalStars() + "/" + (Tiers.Count * Tiers.PerTier * 3) + "     LEVEL " + SaveData.Unlocked + "/" + Levels.Max
                + "     COINS " + Progress.Coins + "     PLAYER LV " + Progress.PlayerLevel;

            foreach (var row in rows)
            {
                int tier = row.Tier;
                int first = (tier - 1) * Tiers.PerTier + 1;
                int stars = SaveData.TierStars(tier);
                bool bonusOpen = SaveData.BonusOpen(tier);
                var beat = StoryBeats.ForTier(tier);
                string story = beat == null ? "" : SaveData.BeatSeen(beat.Id) ? "   STORY: SEEN" : SaveData.Unlocked > tier * Tiers.PerTier ? "   STORY: NEW" : "";
                row.Sub.text = "STARS " + stars + "/30" + (bonusOpen ? "   BONUS OPEN" : "   BONUS AT " + SaveData.BonusStars) + story;

                for (int i = 0; i <= Tiers.PerTier; i++)
                {
                    bool bonus = i == Tiers.PerTier;
                    int id = bonus ? Levels.BonusBase + tier : first + i;
                    bool open = IsPlayable(id);
                    int st = SaveData.Stars(id);
                    bool major = !bonus && LevelFactory.IsMajor(id);
                    bool setp = !bonus && LevelFactory.IsSetPiece(id);

                    Color fill = !open ? Dark
                        : st >= 3 ? Palette.Gold
                        : st == 2 ? new Color(0.78f, 0.62f, 0.2f)
                        : st == 1 ? new Color(0.55f, 0.44f, 0.2f)
                        : major ? new Color(0.55f, 0.16f, 0.14f)
                        : bonus ? new Color(0.2f, 0.5f, 0.55f)
                        : new Color(0.42f, 0.42f, 0.5f);
                    row.Fills[i].color = fill;
                    row.Frames[i].enabled = id == selected;

                    string tag = major ? "\n<size=" + (int)(cell * 0.2f) + ">BOSS</size>" : setp ? "\n<size=" + (int)(cell * 0.2f) + ">HOLD</size>" : "";
                    row.Txt[i].text = !open ? "-" : bonus ? "+" + "\n<size=" + (int)(cell * 0.2f) + ">BONUS</size>" : (id % Tiers.PerTier == 0 ? Tiers.PerTier : id % Tiers.PerTier) + tag;
                    row.Txt[i].color = !open ? new Color(1f, 1f, 1f, 0.25f) : (st >= 3 ? Color.black : Color.white);
                    row.StarsTxt[i].text = open && st > 0 ? new string('*', st) : "";
                }
            }

            var def = Levels.Get(selected);
            var sb = new System.Text.StringBuilder();
            if (def.Bonus) sb.Append("BONUS GAUNTLET  ").Append(def.Name).Append("\n").Append(def.Note);
            else sb.Append("LEVEL ").Append(def.Index).Append("  ").Append(def.Name).Append("   (").Append(def.Tier.Substring(def.Tier.IndexOf(':') + 2)).Append(")");
            if (def.Boss != null)
                sb.Append("\nBOSS: ").Append(def.Boss.Name).Append(", ").Append(def.Boss.Title).Append(def.Boss.Major ? "   MAJOR: 3 PHASES" : "");
            if (!def.Bonus)
            {
                int st2 = SaveData.Stars(def.Index);
                sb.Append("\nBEST ").Append(st2 > 0 ? new string('*', st2) + new string('-', 3 - st2) : "NOT CLEARED")
                  .Append("     ENEMIES ").Append(Mathf.RoundToInt(Balance.HpCurve(def.Level) * 100f)).Append("% HP   MODE ").Append(Balance.Mode.ToString().ToUpper());
                var nt = LevelFactory.NewTypeOn(def.Index);
                if (nt.HasValue) sb.Append("\nNEW ENEMY: ").Append(Enemies.ByKind(nt.Value).Name.ToUpper());
            }
            info.text = sb.ToString();
            PlaceRows();
        }

        void PlaceRows()
        {
            for (int r = 0; r < rows.Count; r++)
            {
                float y = viewTop - (r + 1) * rowH + scroll;
                bool visible = y + rowH > viewBottom && y < viewTop;
                rows[r].Rt.gameObject.SetActive(visible);
                if (visible) rows[r].Rt.anchoredPosition = new Vector2(0f, y);
            }
        }

        // ---- input ----

        void Update()
        {
            if (flashUntil > Time.unscaledTime) headline.text = flashText;

            var f = GameInput.F;
            if (f.Pause) { Back(); return; }
            if (f.MenuDown) Step(-1);
            if (f.MenuUp) Step(1);
            if (f.MenuConfirm) { PlayId(selected); return; }

            HandlePointers();

            foreach (var b in buttons)
            {
                bool on = b.Enabled();
                b.Label.text = b.Text();
                b.Label.color = on ? Palette.Gold : new Color(Palette.Ash.r, Palette.Ash.g, Palette.Ash.b, 0.35f);
            }
        }

        void Step(int dir)
        {
            int id = Levels.IsBonus(selected) ? (selected - Levels.BonusBase) * Tiers.PerTier : selected;
            id = Mathf.Clamp(id + dir, 1, SaveData.Unlocked);
            selected = id;
            ScrollTo(selected);
            Refresh();
        }

        void HandlePointers()
        {
            Ptr? cur = null;
            if (dragId >= 0) foreach (var p in GameInput.Pointers) if (p.Id == dragId) cur = p;

            if (dragId < 0)
            {
                foreach (var p in GameInput.Pointers)
                    if (p.Began)
                    {
                        dragId = p.Id;
                        dragStart = dragLast = p.Pos;
                        moved = false;
                        break;
                    }
                return;
            }

            if (cur.HasValue)
            {
                var pos = cur.Value.Pos;
                if ((pos - dragStart).magnitude > h * 0.02f) moved = true;
                if (moved && dragStart.y > viewBottom)
                {
                    scroll = Mathf.Clamp(scroll + (pos.y - dragLast.y), 0f, maxScroll);
                    PlaceRows();
                }
                dragLast = pos;
                return;
            }

            // Finger lifted: a tap if it barely moved.
            dragId = -1;
            if (!moved) Tap(dragStart);
        }

        void Tap(Vector2 pos)
        {
            foreach (var b in buttons)
                if (RectTransformUtility.RectangleContainsScreenPoint(b.Rt, pos, null))
                {
                    if (b.Enabled()) b.Do(); else Flash(b.Text() == "START" ? "LOCKED" : "CLEAR LEVEL 10 TO OPEN THE ARENA");
                    return;
                }
            if (pos.y < viewBottom || pos.y > viewTop) return;

            foreach (var row in rows)
            {
                if (!row.Rt.gameObject.activeSelf) continue;
                for (int i = 0; i <= Tiers.PerTier; i++)
                {
                    if (!RectTransformUtility.RectangleContainsScreenPoint(row.Cells[i], pos, null)) continue;
                    bool bonus = i == Tiers.PerTier;
                    int id = bonus ? Levels.BonusBase + row.Tier : (row.Tier - 1) * Tiers.PerTier + 1 + i;
                    if (!IsPlayable(id))
                    {
                        Flash(bonus ? "EARN " + SaveData.BonusStars + " STARS IN THIS TIER" : "CLEAR LEVEL " + (id - 1) + " FIRST");
                        return;
                    }
                    if (id == selected) { PlayId(id); return; }
                    selected = id;
                    Refresh();
                    return;
                }
            }
        }

        // ---- ui helpers ----

        Image Img(string name, Color c, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.sprite = Art.Square;
            img.color = c;
            img.raycastTarget = false;
            return img;
        }

        Text Txt(string name, int size, TextAnchor anchor, Color c, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Text>();
            t.font = font;
            t.fontSize = Mathf.Max(8, size);
            t.alignment = anchor;
            t.color = c;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.supportRichText = true;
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
    }
}
