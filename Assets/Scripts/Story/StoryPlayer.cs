using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Taken
{
    public enum Motif { None, Drawing, Voicemail, Voice, Tower }

    public class StoryPanel
    {
        public string Caption;              // narration, shown in the caption box
        public string Who;                  // speaker for the quoted line (optional)
        public string Line;                 // the quoted line (optional)
        public Motif Motif;
        public Color Tint = new Color(0.18f, 0.14f, 0.22f);
        public float Seconds = 6f;          // auto-advances after this long; a tap advances sooner
        public string VoiceId;              // Resources/Voice/<id> plays if the clip exists
    }

    public class StoryBeat
    {
        public int Id;                      // bit index in the save's "seen" mask
        public string Title;
        public List<StoryPanel> Panels = new();
    }

    // Story beats between tiers. Milestone 3 ships the framework and the beat after tier 1; the other 29 are content for milestone 5.
    public static class StoryBeats
    {
        public static StoryBeat AfterLevel(int level)
        {
            if (level == 1) return Tier1;
            return null;
        }

        static readonly StoryBeat Tier1 = new StoryBeat
        {
            Id = 0,
            Title = "TIER 1 CLEARED",
            Panels =
            {
                new StoryPanel
                {
                    Caption = "The Doorman is down. In his coat, a gold coin stamped with a tower inside a broken ring.",
                    Motif = Motif.Tower, Tint = new Color(0.16f, 0.12f, 0.1f), Seconds = 6f
                },
                new StoryPanel
                {
                    Caption = "A memory, loud as the street.", Who = Cast.Mother, Line = "You say you're done fighting, Marcus. Then be done. Be here.",
                    Motif = Motif.Voice, Tint = new Color(0.28f, 0.2f, 0.14f), Seconds = 6.5f, VoiceId = "story1_claire"
                },
                new StoryPanel
                {
                    Caption = "Saved on his phone. He has played it every night since.", Who = Cast.Daughter + " (voicemail)",
                    Line = "Hi Daddy, it's me. Can you bring the blue crayon home? Okay. Bye. Love you.",
                    Motif = Motif.Voicemail, Tint = new Color(0.1f, 0.14f, 0.2f), Seconds = 7f, VoiceId = "story1_mia"
                },
                new StoryPanel
                {
                    Caption = "Far above, a radio crackles.", Who = "RADIO", Line = "He's coming up. Tell the Second Floor to be ready.",
                    Motif = Motif.Tower, Tint = new Color(0.1f, 0.1f, 0.14f), Seconds = 6f
                },
            }
        };
    }

    // Plays a StoryBeat as stylised comic panels: a framed picture, a caption box, a quoted line, optional voice.
    // Tap, Enter or the confirm button advances; panels also advance on their own after a few seconds.
    public class StoryPlayer : MonoBehaviour
    {
        StoryBeat beat;
        Action onDone;
        int index = -1;
        float panelT, revealed;
        string fullText = "";
        bool done;

        RectTransform root, motifRoot;
        Font font;
        Image frame, picture;
        Text caption, quote, hint, title;
        CineAudio audio;
        readonly List<Image> bars = new();
        Image pulse;
        Motif motif;

        public static StoryPlayer Play(StoryBeat beat, Action onDone)
        {
            var go = new GameObject("StoryPlayer");
            var p = go.AddComponent<StoryPlayer>();
            p.Begin(beat, onDone);
            return p;
        }

        void Begin(StoryBeat b, Action finished)
        {
            beat = b;
            onDone = finished;
            Cinematic.Active = true;
            GameInput.Suppress = true;
            TimeFx.Paused = false;
            audio = CineAudio.Create(transform, SaveData.TonedDown);

            var cv = new GameObject("StoryCanvas");
            cv.transform.SetParent(transform, false);
            var canvas = cv.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 190;
            root = cv.GetComponent<RectTransform>();
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            float h = Screen.height, w = Screen.width;

            var bg = Img(root, "Bg", Palette.Night);
            Stretch(bg.rectTransform);

            title = Txt(root, "Title", (int)(h * 0.045f), TextAnchor.UpperCenter, Palette.Ember);
            Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -h * 0.04f), new Vector2(w, h * 0.07f));
            title.text = b.Title;

            frame = Img(root, "Frame", new Color(0.88f, 0.84f, 0.78f));
            Place(frame.rectTransform, new Vector2(0.5f, 0.56f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(w * 0.7f, h * 0.56f));
            picture = Img(frame.rectTransform, "Picture", Palette.Dust);
            Stretch(picture.rectTransform);
            picture.rectTransform.offsetMin = new Vector2(h * 0.012f, h * 0.012f);
            picture.rectTransform.offsetMax = new Vector2(-h * 0.012f, -h * 0.012f);
            motifRoot = new GameObject("Motif", typeof(RectTransform)).GetComponent<RectTransform>();
            motifRoot.SetParent(picture.rectTransform, false);
            Stretch(motifRoot);

            var capBox = Img(root, "CaptionBox", new Color(0f, 0f, 0f, 0.7f));
            Place(capBox.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, h * 0.04f), new Vector2(w * 0.7f, h * 0.2f));
            caption = Txt(capBox.rectTransform, "Caption", (int)(h * 0.034f), TextAnchor.UpperLeft, Palette.Ash);
            Place(caption.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(h * 0.02f, -h * 0.015f), new Vector2(w * 0.7f - h * 0.04f, h * 0.18f));
            caption.horizontalOverflow = HorizontalWrapMode.Wrap;
            quote = Txt(capBox.rectTransform, "Quote", (int)(h * 0.036f), TextAnchor.LowerLeft, Palette.Gold);
            Place(quote.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(h * 0.02f, h * 0.012f), new Vector2(w * 0.7f - h * 0.04f, h * 0.1f));
            quote.horizontalOverflow = HorizontalWrapMode.Wrap;
            quote.fontStyle = FontStyle.Italic;

            hint = Txt(root, "Hint", (int)(h * 0.028f), TextAnchor.LowerRight, new Color(Palette.Ash.r, Palette.Ash.g, Palette.Ash.b, 0.6f));
            Place(hint.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-h * 0.04f, h * 0.012f), new Vector2(h, h * 0.05f));
            hint.text = "Tap to continue";

            Next();
        }

        // ---- panels ----

        void Next()
        {
            index++;
            if (index >= beat.Panels.Count) { Finish(); return; }
            var p = beat.Panels[index];
            panelT = 0f;
            revealed = 0f;
            fullText = p.Caption ?? "";
            caption.text = "";
            quote.text = "";
            picture.color = p.Tint;
            BuildMotif(p.Motif);
            if (!audio.Voice(p.VoiceId ?? "")) PlayStandIn(p.Motif);
        }

        void PlayStandIn(Motif m)
        {
            if (m == Motif.Voice) audio.Piano(57, 0.6f);
            else if (m == Motif.Voicemail) audio.Hit("clink", 0.8f);
            else if (m == Motif.Tower) audio.Piano(45, 0.7f);
        }

        void BuildMotif(Motif m)
        {
            foreach (Transform c in motifRoot) Destroy(c.gameObject);
            bars.Clear();
            pulse = null;
            motif = m;
            float h = Screen.height;
            switch (m)
            {
                case Motif.Tower:
                {
                    var ring = Img(motifRoot, "Ring", new Color(0.95f, 0.75f, 0.25f)); ring.sprite = Art.Ring;
                    Place(ring.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(h * 0.4f, h * 0.4f));
                    var tw = Img(motifRoot, "Tower", new Color(0.95f, 0.75f, 0.25f));
                    Place(tw.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(h * 0.03f, h * 0.24f));
                    var cap = Img(motifRoot, "Cap", new Color(0.95f, 0.75f, 0.25f));
                    Place(cap.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, h * 0.13f), new Vector2(h * 0.1f, h * 0.025f));
                    var gap = Img(motifRoot, "Gap", picture.color);
                    Place(gap.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, h * 0.2f), new Vector2(h * 0.06f, h * 0.05f));
                    break;
                }
                case Motif.Drawing:
                {
                    var paper = Img(motifRoot, "Paper", new Color(0.95f, 0.92f, 0.8f));
                    Place(paper.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(h * 0.32f, h * 0.4f));
                    paper.rectTransform.localEulerAngles = new Vector3(0f, 0f, 4f);
                    break;
                }
                case Motif.Voice:
                {
                    pulse = Img(motifRoot, "Pulse", new Color(1f, 0.8f, 0.5f, 0.8f)); pulse.sprite = Art.Ring;
                    Place(pulse.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(h * 0.4f, h * 0.4f));
                    break;
                }
                case Motif.Voicemail:
                {
                    var phone = Img(motifRoot, "Phone", new Color(0.05f, 0.06f, 0.09f));
                    Place(phone.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(h * 0.26f, h * 0.44f));
                    for (int i = 0; i < 9; i++)
                    {
                        var b = Img(motifRoot, "Bar", new Color(0.5f, 0.8f, 1f));
                        Place(b.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2((i - 4) * h * 0.022f, 0f), new Vector2(h * 0.012f, h * 0.05f));
                        bars.Add(b);
                    }
                    break;
                }
            }
        }

        void Update()
        {
            if (done) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            panelT += dt;
            var p = beat.Panels[Mathf.Clamp(index, 0, beat.Panels.Count - 1)];

            // Typewriter for the caption, then the quote.
            revealed += dt * 55f;
            int n = Mathf.Min(fullText.Length, (int)revealed);
            caption.text = fullText.Substring(0, n);
            string q = string.IsNullOrEmpty(p.Line) ? "" : (string.IsNullOrEmpty(p.Who) ? "" : p.Who + ": ") + "\u201C" + p.Line + "\u201D";
            if (n >= fullText.Length && q.Length > 0)
            {
                int qn = Mathf.Min(q.Length, (int)(revealed - fullText.Length));
                quote.text = qn > 0 ? q.Substring(0, qn) : "";
            }
            bool fullyShown = n >= fullText.Length && quote.text.Length >= q.Length;

            // Motif animation.
            if (pulse != null)
            {
                float s = 1f + 0.06f * Mathf.Sin(panelT * 2.4f);
                pulse.rectTransform.localScale = new Vector3(s, s, 1f);
            }
            for (int i = 0; i < bars.Count; i++)
            {
                float a = 0.25f + 0.75f * Mathf.PerlinNoise(i * 0.7f, panelT * 3f);
                bars[i].rectTransform.sizeDelta = new Vector2(bars[i].rectTransform.sizeDelta.x, Screen.height * 0.12f * a);
            }

            bool press = GameInput.F.MenuConfirm || GameInput.F.Pause;
            foreach (var ptr in GameInput.Pointers) if (ptr.Began) press = true;
            if (press)
            {
                if (!fullyShown) revealed = 10000f;
                else Next();
            }
            else if (panelT > p.Seconds && fullyShown) Next();
        }

        void Finish()
        {
            if (done) return;
            done = true;
            Cinematic.Active = false;
            GameInput.Suppress = false;
            SaveData.MarkBeat(beat.Id);
            var cb = onDone;
            Destroy(gameObject);
            cb?.Invoke();
        }

        void OnDestroy()
        {
            if (!done) { Cinematic.Active = false; GameInput.Suppress = false; }
        }

        // ---- ui helpers ----

        static Image Img(RectTransform parent, string name, Color c)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var i = go.AddComponent<Image>();
            i.sprite = Art.Square;
            i.color = c;
            i.raycastTarget = false;
            return i;
        }

        Text Txt(RectTransform parent, string name, int size, TextAnchor a, Color c)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Text>();
            t.font = font; t.fontSize = size; t.alignment = a; t.color = c;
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
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
