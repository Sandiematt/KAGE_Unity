using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Kage
{
    /// <summary>
    /// The home screen's own parts, for every other menu screen (pause, settings, the title's Records / Trophies / Profile / Controls,
    /// the results): the Continue card's crimson panel with its moon, hills and blowing petals; the side menu's rows (a kanji diamond, a
    /// Cinzel label and the crimson pennant that grows under the focused row); small tiles like the Armory tile; toggles that light in
    /// the menu's crimson; and the eyebrow "A › B" line and Mincho title of the Continue card. A screen built from these looks like it
    /// belongs to the home screen.
    /// </summary>
    public static class HomeKit
    {
        /// <summary>The warm edge every home card wears (the Continue card's frame: hot crimson mixed into gold).</summary>
        public static Color Edge { get { return Ui.Mix(Ui.Hot, Ui.Gold, 0.55f); } }

        // ---------------- backdrops ----------------

        /// <summary>The blossoms by the red light of the home's sky.</summary>
        static readonly Color Dusk = Ui.Hex("#ffdcd8");

        /// <summary>The screen behind an overlay: dimmed, with a faint crimson bloom in the middle so the card sits in light, not in a hole.</summary>
        public static void Dim(Transform root, float alpha = 0.74f)
        {
            Ui.Box(root, 0, 0, 1600, 900, new Color(0f, 0f, 0f, alpha), "Dim");
            Ui.Glow(root, 800, 450, 720, Ui.A(Ui.Acc, 0.10f), 1.6f);
        }

        /// <summary>The home's dark side under its menu: black-red on the left, gone by <paramref name="w"/> px.</summary>
        public static void SideShade(Transform root, float w = 660f, float alpha = 0.9f)
        {
            Ui.Grad(root, 0, 0, w, 900, Ui.A(Ui.Sky3, alpha), Color.clear, true, Ui.A(Ui.Sky3, alpha * 0.64f));
        }

        /// <summary>
        /// A full-screen home sky for a screen of its own (settings): the crimson gradient, the breathing sun, two hill lines, the dark
        /// ground and falling petals, with the dark side on the left. No hero: the screen's panels take his place.
        /// </summary>
        public static void Ambience(Transform root, bool fresh, float sunX = 1180f, float sunY = 330f)
        {
            Ui.Grad(root, 0, 0, 1600, 900, Ui.Sky1, Ui.Sky3, false, Ui.Mix(Ui.Sky1, Ui.Sky2, 0.55f));
            UiFx.Loop(Ui.Glow(root, sunX, sunY, 520, Ui.A(Ui.Acc, 0.34f), 1.2f).transform, UiAnims.WGlow(5f));
            UiFx.Loop(Ui.Disc(root, sunX, sunY, 150, Ui.A(Ui.Mix(Ui.Sun1, Ui.Sun2, 0.35f), 0.55f)).transform, UiAnims.HmCMoon());
            Ui.Ground2(root, Hills(1600, 560, 70, 3), 900, Ui.A(Ui.Mix(Ui.Acc, Ui.Sky1, 0.22f), 0.8f), Ui.A(Ui.Ground, 0.85f));
            Ui.Ground2(root, Hills(1600, 660, 50, 11), 900, Ui.Mix(Ui.Ground, Color.black, 0.55f));
            Ui.Ground2(root, Hills(1600, 760, 30, 23), 900, Ui.Mix(Ui.Ground, Color.black, 0.85f));
            // the title's cherry branch goes on into the screens behind it: in from the top right, over the free sky beside the screen's name
            SakuraSprites.Branch(SakuraSprites.Window(root), 1624, 132, 560, true, 8f, Dusk, 4);
            SakuraSprites.Petals(root, "Petals", 1600, 900, 22, PetalField.Direction.Fall, 14f, 10f, Ui.Hot, Ui.Hex("#d9302a"), Dusk);
            SideShade(root, 760f, 0.82f);
        }

        /// <summary>A hill line across <paramref name="w"/> px around <paramref name="baseY"/>, rising and falling by up to <paramref name="amp"/> (the same line for the same seed).</summary>
        public static float[] Hills(float w, float baseY, float amp, int seed)
        {
            var pts = new List<float>();
            int n = Mathf.Max(4, Mathf.RoundToInt(w / 70f));
            uint s = (uint)(seed * 2654435761u + 12345u);
            for (int i = 0; i <= n; i++)
            {
                s = s * 1664525u + 1013904223u;
                float r = (s >> 8) / 16777216f;
                pts.Add(w * i / n);
                pts.Add(baseY - amp * (0.25f + 0.75f * r) * (i % 2 == 0 ? 1f : 0.55f));
            }
            return pts.ToArray();
        }

        // ---------------- the panel ----------------

        /// <summary>
        /// A home panel (the Continue card, grown): the crimson gradient, a moon breathing in the top right, three hill lines along the
        /// foot, petals on the wind, a dark veil over the left two thirds so text reads, and the warm gold edge. With
        /// <paramref name="art"/> false the moon, hills and petals are left out (a plain dark crimson card for small parts).
        /// </summary>
        public static RectTransform Panel(Transform parent, float x, float y, float w, float h, bool enter, bool art = true, string name = "Panel", bool moon = true, bool petals = true)
        {
            var card = Ui.Node(parent, name, x, y, w, h);
            if (enter) UiFx.In(card, UiAnims.CardIn(.45f));
            Ui.Box(card, -6, 8, w + 12, h + 4, new Color(0f, 0f, 0f, 0.5f), "Shadow");
            var paint = Ui.Node(card, "Paint", 0, 0, w, h);
            paint.gameObject.AddComponent<RectMask2D>();
            Ui.Grad(paint, 0, 0, w, h, Ui.Mix(Ui.Acc, Ui.Panel, 0.14f), Ui.Mix(Ui.Acc, Ui.Sky1, 0.34f));
            if (art)
            {
                float mx = w - Mathf.Min(150f, w * 0.2f), my = Mathf.Min(74f, h * 0.24f);
                if (moon)
                {
                    Ui.Glow(paint, mx, my, Mathf.Min(260f, w * 0.45f), Ui.A(Ui.Hot, 0.42f), 1.3f);
                    UiFx.Loop(Ui.Disc(paint, mx, my, 34, Ui.A(Ui.Mix(Ui.Hot, Color.white, 0.7f), 0.8f)).transform, UiAnims.HmCMoon());
                }
                else Ui.Glow(paint, w * 0.82f, h - 40f, Mathf.Min(320f, w * 0.4f), Ui.A(Ui.Hot, 0.3f), 1.4f);
                float foot = Mathf.Min(120f, h * 0.3f);
                Ui.Ground2(paint, Hills(w, h - foot * 0.62f, foot * 0.28f, 5), h, Ui.A(Ui.Mix(Ui.Acc, Ui.Sky1, 0.42f), 0.5f));
                Ui.Ground2(paint, Hills(w, h - foot * 0.38f, foot * 0.2f, 9), h, Ui.Mix(Ui.Acc, Ui.Ground, 0.3f));
                Ui.Ground2(paint, Hills(w, h - foot * 0.14f, foot * 0.12f, 17), h, Ui.Mix(Ui.Ground, Color.black, 0.62f));
                // a branch across the moon, under the veil and the panel's text; a small panel has no room for one
                if (moon && w >= 500f && h >= 180f) SakuraSprites.Branch(paint, w + 18f, my + 10f, Mathf.Min(230f, w * 0.37f), true, -3f, Ui.A(Dusk, 0.8f), 5);
                if (petals) SakuraSprites.Petals(paint, "Petals", w, h, Mathf.Clamp(Mathf.RoundToInt(w / 80f), 5, 14), PetalField.Direction.Wind, 13f, 10f, Ui.Hot, Ui.Hex("#d9302a"), Dusk);
            }
            // the veil: the Continue card's left-to-right darkening, kept over most of the panel because a panel holds more text
            Ui.Grad(paint, 0, 0, w, h, Ui.PanelA(0.9f), Ui.PanelA(art ? 0.22f : 0.6f), true, Ui.PanelA(0.78f));
            Ui.Box(card, 0, 0, w, 2, Ui.Gold, "TopLine");
            Ui.Frame(card, 0, 0, w, h, 1.5f, Edge);
            Ui.Frame(card, 4, 4, w - 8, h - 8, 1f, Ui.A(Ui.Gold, 0.2f));
            return card;
        }

        /// <summary>The Continue card's heading: "EYEBROW › SUB" in gold Cinzel, then the title in Mincho with its drop shadow. Returns the y under the title.</summary>
        public static float Header(Transform card, float x, float y, string eyebrow, string sub, string title, int titleSize = 40, float width = 700f)
        {
            Crumb(card, x, y, width, eyebrow, sub);
            float th = titleSize * 1.3f;
            var t = Ui.Label(card, title, UiFont.Mincho, titleSize, Ui.Bone, x, y + 28, width, th, TextAnchor.MiddleLeft);
            var sh = t.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.8f);
            sh.effectDistance = new Vector2(0f, -2f);
            return y + 28 + th;
        }

        /// <summary>The eyebrow line "A › B" in gold tracked Cinzel, the chevron the same distance from both sides.</summary>
        public static void Crumb(Transform p, float x, float y, float w, string a, string b, int size = 16, float tracking = 1.92f, float h = 24f)
        {
            const float gap = 12f;
            var first = Ui.Label(p, a.ToUpperInvariant(), UiFont.Title, size, Ui.Gold, x, y, w, h, TextAnchor.MiddleLeft, tracking);
            if (string.IsNullOrEmpty(b)) return;
            float cx = x + UiParts.Width(first, tracking) + gap;
            var chevron = Ui.Label(p, "›", UiFont.Title, size, Ui.Gold, cx, y, 20, h, TextAnchor.MiddleLeft);
            cx += UiParts.Width(chevron) + gap;
            Ui.Label(p, b.ToUpperInvariant(), UiFont.Title, size, Ui.Gold, cx, y, x + w - cx, h, TextAnchor.MiddleLeft, tracking);
        }

        /// <summary>A section title inside a panel: the red diamond and gold tracked Cinzel (the home's eyebrow, smaller), with a hairline running on to <paramref name="w"/>.</summary>
        public static void Section(Transform p, float x, float y, float w, string title)
        {
            Ui.Diamond(p, x + 4.5f, y + 11, 6.4f, Ui.Acc, Ui.Acc, 0);
            var t = Ui.Label(p, title.ToUpperInvariant(), UiFont.Title, 14, Ui.Gold, x + 20, y, w - 20, 22, TextAnchor.MiddleLeft, 2.6f);
            float tw = UiParts.Width(t, 2.6f);
            if (x + 20 + tw + 16 < x + w) Ui.Grad(p, x + 20 + tw + 16, y + 11, w - tw - 36, 1, Ui.A(Ui.GoldDim, 0.6f), Color.clear, true);
        }

        // ---------------- tiles ----------------

        /// <summary>A small card like the home's Armory tile: dark crimson to panel, a soft glow, the gold top line and a dim gold frame. Lit is the Continue card's warmer face.</summary>
        public static RectTransform Tile(Transform parent, float x, float y, float w, float h, bool lit = false, string name = "Tile")
        {
            var rt = Ui.Node(parent, name, x, y, w, h);
            if (lit) Ui.Grad(rt, 0, 0, w, h, Ui.Mix(Ui.Acc, Ui.Panel, 0.22f), Ui.Mix(Ui.Acc, Ui.Sky1, 0.45f));
            else Ui.Grad(rt, 0, 0, w, h, Ui.Mix(Ui.Sky1, Ui.Panel, 0.65f), Ui.PanelA(0.95f));
            Ui.Glow(rt, w * 0.78f, h * 0.35f, Mathf.Min(w, h) * 0.8f, Ui.A(lit ? Ui.Hot : Ui.Acc, lit ? 0.22f : 0.07f), 1.8f);
            Ui.Box(rt, 0, 0, w, 2, lit ? Ui.Gold : Ui.A(Ui.Gold, 0.55f));
            Ui.Frame(rt, 0, 0, w, h, 1.2f, lit ? Edge : Ui.A(Ui.GoldDim, 0.8f));
            return rt;
        }

        /// <summary>A number and its name in a tile: the value in Cinzel, the name in small tracked gold under it.</summary>
        public static void Stat(Transform tile, float w, float h, string value, string label, Color? valueColor = null)
        {
            Ui.Label(tile, value, UiFont.Title, 30, valueColor ?? Ui.Bone, 20, h * 0.5f - 34, w - 30, 40, TextAnchor.MiddleLeft);
            Ui.Label(tile, label.ToUpperInvariant(), UiFont.Title, 12, Ui.A(Ui.Gold, 0.8f), 20, h * 0.5f + 8, w - 30, 20, TextAnchor.MiddleLeft, 1.4f);
        }

        // ---------------- menu rows ----------------

        /// <summary>
        /// A home menu row: the kanji in a dark diamond and the label in Cinzel; focused, the crimson pennant grows out from the diamond,
        /// a gold bar lights at its root, the label steps in and the diamond turns crimson. <paramref name="w"/> is the pennant's reach.
        /// </summary>
        public static NavItem Row(Transform parent, NavGroup nav, string key, float x, float y, float w, string glyph, string label, Action onSubmit,
            bool compact = false, bool enter = false, float delay = 0f)
        {
            float h = compact ? 52f : 64f, ds = compact ? 34f : 40f, cy = h * 0.5f;
            int labelSize = compact ? 18 : 22, glyphSize = compact ? 18 : 22;
            float wedgeX = compact ? 6f : 24f, wedgeH = compact ? 38f : 44f;
            float diaX = compact ? 6f + ds * 0.72f : 47f;
            float labelX = compact ? diaX + ds * 0.72f + 16f : 106f;
            var rt = Ui.Node(parent, "Row_" + key, x, y, w, h);
            if (enter) UiFx.In(rt, UiAnims.WRise(.5f, delay));
            float ww = w - wedgeX;
            var wedge = Ui.Shape(rt, wedgeX, (h - wedgeH) / 2f, ww, wedgeH, Ui.Poly(ww, wedgeH, 0, 0, 90, 0, 100, 50, 90, 100, 0, 100),
                Ui.A(Ui.Acc, 0.92f), Ui.A(Ui.Deep, 0.65f), Ui.A(Ui.Deep, 0f), true, "Wedge");
            wedge.rectTransform.localScale = new Vector3(0.001f, 1f, 1f);
            wedge.enabled = false;
            var accent = Ui.Box(rt, wedgeX, (h - wedgeH) / 2f, 3, wedgeH, Color.clear, "Accent");
            var dia = Ui.Diamond(rt, diaX, cy, ds, Ui.PanelA(0.88f), Ui.GoldDim, 1.5f, true);
            Ui.Label(rt, glyph, UiFont.Mincho, glyphSize, Ui.Bone, diaX - 29, 0, 58, h, TextAnchor.MiddleCenter);
            var lb = Ui.Label(rt, label.ToUpperInvariant(), UiFont.Title, labelSize, Ui.Bone, labelX, 0, w - labelX, h, TextAnchor.MiddleLeft, 0.88f);
            var tween = UiFocusTween.On(rt, .28f, v =>
            {
                float e = UiEase.Ease.Evaluate(v);
                wedge.enabled = e > 0.01f;                  // a pennant of no width still drew a red sliver
                wedge.rectTransform.localScale = new Vector3(Mathf.Max(0.001f, e), 1f, 1f);
                accent.color = Ui.A(Ui.Gold, 0.9f * e);
                lb.rectTransform.anchoredPosition = new Vector2(labelX + 4f * e, 0f);
                dia.SetColors(Color.Lerp(Ui.PanelA(0.88f), Ui.Acc, v), Color.Lerp(Ui.GoldDim, Ui.Gold, v));
            });
            var item = UiParts.Make(rt, nav, key, onSubmit, f => tween.Set(f));
            item.press = 0.97f;
            return item;
        }

        /// <summary>The width a compact row needs for its label (the diamond, the gap, the label and the pennant's point).</summary>
        public static float CompactWidth(Transform probeParent, string label)
        {
            var probe = Ui.Label(probeParent, label.ToUpperInvariant(), UiFont.Title, 18, Color.clear, 0, 0, 400, 52, TextAnchor.MiddleLeft, 0.88f);
            float lw = UiParts.Width(probe, 0.88f);
            Kill(probe.gameObject);
            return 6f + 34f * 1.44f + 16f + lw + 34f;
        }

        // ---------------- toggles ----------------

        /// <summary>
        /// The home's choice control: options side by side in a dark frame with the warm edge; the chosen one is filled with the menu's
        /// crimson pennant and underlined in gold, the others are muted; focus lights a cell and rings it in gold. Right-aligned to
        /// <paramref name="rightEdge"/>; 40 px tall. Returns the items in order.
        /// </summary>
        /// <remarks>With <paramref name="instant"/> left and right pick the next option at once (at either end they move the focus on); without it they only
        /// move between the options and the pick waits for Enter. Focus that comes from another row lands on the chosen option.</remarks>
        public static NavItem[] Toggle(Transform p, NavGroup nav, string keyPrefix, float rightEdge, float y, string[] labels, int active, Action<int> onPick,
            bool instant = true, Action<bool> onRow = null)
        {
            const float H = 40f, PadX = 22f;
            var widths = new float[labels.Length];
            float total = 2f;
            for (int i = 0; i < labels.Length; i++)
            {
                var probe = Ui.Label(p, labels[i].ToUpperInvariant(), UiFont.Title, 14, Color.clear, 0, 0, 300, H, TextAnchor.MiddleLeft, 1.96f);
                widths[i] = Mathf.Max(64f, UiParts.Width(probe, 1.96f) + PadX * 2);
                Kill(probe.gameObject);
                total += widths[i];
            }
            var rt = Ui.Node(p, "Toggle_" + keyPrefix, rightEdge - total, y, total, H);
            Ui.Box(rt, 0, 0, total, H, Ui.PanelA(0.8f));
            Ui.Frame(rt, 0, 0, total, H, 1, Ui.A(Edge, 0.7f));
            var items = new NavItem[labels.Length];
            float cx = 1f;
            for (int i = 0; i < labels.Length; i++)
            {
                int idx = i;
                bool on = i == active;
                var cell = Ui.Node(rt, "Opt" + i, cx, 1, widths[i], H - 2);
                if (i > 0 && !on && i - 1 != active) Ui.Box(rt, cx, 9, 1, H - 18, Ui.Hair);
                var hover = Ui.Box(cell, 0, 0, widths[i], H - 2, Color.clear);
                if (on)
                {
                    Ui.Grad(cell, 0, 0, widths[i], H - 2, Ui.A(Ui.Acc, 0.95f), Ui.A(Ui.Deep, 0.85f), true);
                    Ui.Box(cell, 0, H - 4, widths[i], 2, Ui.Gold);
                }
                var txt = Ui.Label(cell, labels[i].ToUpperInvariant(), UiFont.Title, 14, on ? Ui.Bone : Ui.Muted, 0, 0, widths[i], H - 2, TextAnchor.MiddleCenter, 1.96f);
                var ring = Ui.Frame2(cell, widths[i], H - 2);
                items[i] = UiParts.Make(cell, nav, keyPrefix + ":" + i, () => onPick(idx), f =>
                {
                    hover.color = f && !on ? Ui.A(Ui.Acc, 0.28f) : Color.clear;
                    if (!on) txt.color = f ? Ui.Bone : Ui.Muted;
                    ring.color = f ? Ui.Gold : Color.clear;
                    if (onRow != null) onRow(f);
                });
                if (instant) items[i].onSide = dir =>
                {
                    int j = idx + dir;
                    if (j < 0 || j >= items.Length) return false;
                    nav.FocusOn(items[j]);              // the screen is built again on the pick and keeps the focus by key
                    KageAudio.PlayUi("ui_nav_confirm");
                    onPick(j);
                    return true;
                };
                cx += widths[i];
            }
            foreach (var it in items) it.entry = items[Mathf.Clamp(active, 0, items.Length - 1)];
            return items;
        }

        /// <summary>The light under the row that has the focus: a crimson wash from the left and a gold bar at its root.</summary>
        static UiFocusTween RowLight(Transform p, float x, float y, float w, float h)
        {
            const float reach = 16f;
            var rt = Ui.Node(p, "RowLight", x - reach, y + 5, w + reach * 2, h - 10);
            var wash = Ui.Grad(rt, 0, 0, w + reach * 2, h - 10, Ui.A(Ui.Acc, 0.30f), Ui.A(Ui.Acc, 0.06f), true);
            var bar = Ui.Box(rt, 0, 0, 3, h - 10, Ui.Gold);
            return UiFocusTween.On(rt, .16f, v =>
            {
                wash.color = Ui.A(Color.white, v);
                bar.color = Ui.A(Ui.Gold, v);
            });
        }

        // ---------------- sliders ----------------

        /// <summary>How many steps a volume has: each is one press of left or right and one bar of the slider.</summary>
        public const int SliderSteps = 10;

        /// <summary>
        /// One volume line: the name and its hint on the left; on the right ten slanted bars, the lit ones in the menu's crimson with a gold foot,
        /// and the value in percent ("Off" at 0). Left and right step it, the mouse sets it where it is pressed or dragged, Enter switches it off and on.
        /// </summary>
        public static void SliderRow(Transform p, NavGroup nav, float x, float y, float w, float h, string label, string hint, string key,
            int percent, Action<int> onChange, Action onMute, bool compact, bool rule)
        {
            var light = RowLight(p, x, y, w, h);
            float mid = y + h * 0.5f;
            RowText(p, x, mid, w, label, hint);

            float segW = compact ? 15f : 24f, gap = compact ? 4f : 5f;
            const float segH = 22f, slant = 6f, valueW = 62f, pad = 8f;
            float track = SliderSteps * segW + (SliderSteps - 1) * gap;
            float nodeW = track + pad * 2;
            var rt = Ui.Node(p, "Slider_" + key, x + w - valueW - nodeW, mid - 20, nodeW, 40);
            var ring = Ui.Frame2(rt, nodeW, 40);
            int lit = percent <= 0 ? 0 : Mathf.Clamp(Mathf.RoundToInt(percent * SliderSteps / 100f), 1, SliderSteps);
            for (int i = 0; i < SliderSteps; i++)
            {
                float sx = pad + i * (segW + gap);
                var pts = new[] { new Vector2(slant, 0), new Vector2(segW, 0), new Vector2(segW - slant, segH), new Vector2(0, segH) };
                bool on = i < lit;
                if (on)
                {
                    float k = i / (float)(SliderSteps - 1);
                    Ui.Shape(rt, sx, 9, segW, segH, pts, Ui.Mix(Ui.Hot, Ui.Acc, 0.35f + 0.4f * k), Ui.Mix(Ui.Acc, Ui.Deep, 0.4f), null, false, "Lit");
                    Ui.Shape(rt, sx, 9 + segH - 2, segW, 2, new[] { new Vector2(0.5f, 0), new Vector2(segW - slant + 0.5f, 0), new Vector2(segW - slant, 2), new Vector2(0, 2) }, Ui.Gold, null, null, false, "Foot");
                }
                else Ui.Shape(rt, sx, 9, segW, segH, pts, Ui.A(Ui.Bone, 0.10f), null, null, false, "Dark");
            }
            Ui.Label(p, percent <= 0 ? "OFF" : percent + "%", UiFont.Title, 15, percent <= 0 ? Ui.Muted : Ui.Bone, x + w - valueW, mid - 20, valueW, 40, TextAnchor.MiddleRight);

            var item = UiParts.Make(rt, nav, key, onMute, f =>
            {
                ring.color = f ? Ui.Gold : Color.clear;
                light.Set(f);
            });
            void To(int step)
            {
                step = Mathf.Clamp(step, 0, SliderSteps);
                if (step != lit) onChange(step * 100 / SliderSteps);
            }
            item.onSide = dir =>
            {
                if (lit + dir >= 0 && lit + dir <= SliderSteps) KageAudio.PlayUi("ui_nav_confirm");
                To(lit + dir);
                return true;
            };
            item.onDrag = u =>
            {
                float at = (u * nodeW - pad) / track;
                To(at <= 0f ? 0 : Mathf.CeilToInt(at * SliderSteps));
            };
            if (rule) Ui.Grad(p, x, y + h - 1, w, 1, Ui.A(Ui.GoldDim, 0.5f), Ui.A(Ui.GoldDim, 0.05f), true);
        }

        static void RowText(Transform p, float x, float mid, float w, string label, string hint)
        {
            bool hinted = !string.IsNullOrEmpty(hint);
            Ui.Label(p, label, UiFont.Title, 18, Ui.Bone, x, hinted ? mid - 24 : mid - 13, w * 0.6f, 26, TextAnchor.MiddleLeft);
            if (hinted) Ui.Label(p, hint, UiFont.Body, 14, Ui.A(Ui.Bone, 0.62f), x, mid + 3, w * 0.6f, 20, TextAnchor.UpperLeft);
        }

        /// <summary>One setting line: the name in Cinzel and its hint under it on the left, the toggle on the right, both on one centre line.</summary>
        public static void SettingRow(Transform p, NavGroup nav, float x, float y, float w, float h, string label, string hint, string key,
            string[] opts, int active, Action<int> onPick, bool rule, bool instant = true)
        {
            var light = RowLight(p, x, y, w, h);
            float mid = y + h * 0.5f;
            RowText(p, x, mid, w, label, hint);
            Toggle(p, nav, key, x + w, mid - 20, opts, active, onPick, instant, f => light.Set(f));
            if (rule) Ui.Grad(p, x, y + h - 1, w, 1, Ui.A(Ui.GoldDim, 0.5f), Ui.A(Ui.GoldDim, 0.05f), true);
        }

        /// <summary>Removes a measuring label at once (Destroy waits for the frame's end, and in edit mode does not run at all).</summary>
        public static void Kill(GameObject go)
        {
            go.SetActive(false);
            if (Application.isPlaying) UnityEngine.Object.Destroy(go); else UnityEngine.Object.DestroyImmediate(go);
        }
    }
}
