using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Kage
{
    /// <summary>
    /// The burnt mission report (SAN-150): a page of an official form, eaten away at the edges by fire, charred black at its rim and scorched
    /// brown inward, a hole burnt through it, glowing embers still on the edge. Nearly every line is blacked out with a marker; only a few
    /// pieces stay readable, and those are the document step's words, one line each (the approved fragments "Operation —", "subject: REM",
    /// "Core access: SEALED", "witnesses: none"), set among the blacked-out lines in order and coming up as they are revealed. What is
    /// readable now is <see cref="ReadableLines"/>. Drawn flat, in the bible's silhouette style, from UI shapes.
    /// </summary>
    public sealed class ReportDocument : DocumentArt
    {
        const float W = 760f, H = 680f, SheetW = 600f, SheetH = 640f, SheetX = 80f, SheetY = 20f;
        const int MaxRows = 17;
        const float FirstRowY = 104f, RowPitch = 38f, TextX = 62f, RightEdge = 500f;

        static readonly Color Ink = KMath.Hex("#1a120a"), Marker = KMath.Hex("#0a0807"), Char = KMath.Hex("#241811"), Ember = KMath.Hex("#ff8a3a"), EmberHot = KMath.Hex("#ffd27a");

        Text[] _labels;
        ShapeGraphic[] _bars;
        RadialGlow[] _embers;
        float[] _emberPhase;
        string _laidOutFor;
        string[] _fragments = new string[0];
        int[] _fragmentStart = new int[0];
        int _redacted;
        readonly List<string> _readable = new();

        public override Vector2 Size => new Vector2(W, H);

        /// <summary>The fragments the reader can read now, in order: those the reveal has reached (a fragment still being written counts when its first letter shows).</summary>
        public IReadOnlyList<string> ReadableLines => _readable;

        /// <summary>How many lines of the report are blacked out (a readable line's own blackout tail does not count).</summary>
        public int RedactedLines => _redacted;

        protected override void Build(RectTransform root)
        {
            // the sheet lies a little crooked
            var sheet = Ui.Node(root, "Sheet", SheetX, SheetY, SheetW, SheetH);
            sheet.pivot = new Vector2(0.5f, 0.5f);
            sheet.anchoredPosition = new Vector2(SheetX + SheetW / 2f, -(SheetY + SheetH / 2f));
            sheet.localRotation = Quaternion.Euler(0f, 0f, -1.6f);

            var outline = Outline();
            var shadow = new Vector2[outline.Length];
            for (int i = 0; i < outline.Length; i++) shadow[i] = outline[i] + new Vector2(10f, 14f);
            Ui.Shape(sheet, 0, 0, SheetW + 20f, SheetH + 20f, shadow, new Color(0f, 0f, 0f, 0.45f), null, null, false, "Shadow");

            // the burn: bands, from the black rim in to the scorched brown to clean paper, each a copy of the outline pulled in toward the middle
            var centre = new Vector2(SheetW / 2f, SheetH / 2f);
            Ui.Shape(sheet, 0, 0, SheetW, SheetH, outline, Char, null, null, false, "Char");
            Ui.Shape(sheet, 0, 0, SheetW, SheetH, Inset(outline, centre, 8f), KMath.Hex("#4a3321"), null, null, false, "Scorch1");
            Ui.Shape(sheet, 0, 0, SheetW, SheetH, Inset(outline, centre, 18f), KMath.Hex("#7d6039"), null, null, false, "Scorch2");
            Ui.Shape(sheet, 0, 0, SheetW, SheetH, Inset(outline, centre, 34f), KMath.Hex("#b39a66"), null, null, false, "Scorch3");
            Ui.Shape(sheet, 0, 0, SheetW, SheetH, Inset(outline, centre, 58f), KMath.Hex("#d3c395"), KMath.Hex("#cdbd8d"), KMath.Hex("#c2b184"), false, "Paper");
            // soot and age on the clean paper
            Ui.Glow(sheet, 90f, 560f, 120f, Ui.A(KMath.Hex("#3a2814"), 0.3f), 1.4f);
            Ui.Glow(sheet, 520f, 120f, 110f, Ui.A(KMath.Hex("#3a2814"), 0.25f), 1.5f);
            Ui.Glow(sheet, 300f, 330f, 140f, Ui.A(KMath.Hex("#6b4a22"), 0.12f), 1.5f);

            // folds
            Ui.Box(sheet, 20f, 214f, SheetW - 70f, 2f, new Color(1f, 0.98f, 0.88f, 0.26f), "FoldLight1");
            Ui.Box(sheet, 20f, 216f, SheetW - 70f, 3f, new Color(0.25f, 0.15f, 0.05f, 0.16f), "FoldShade1");
            Ui.Box(sheet, 20f, 430f, SheetW - 70f, 2f, new Color(1f, 0.98f, 0.88f, 0.22f), "FoldLight2");
            Ui.Box(sheet, 20f, 432f, SheetW - 70f, 3f, new Color(0.25f, 0.15f, 0.05f, 0.14f), "FoldShade2");

            // two binder holes down the left edge
            foreach (float y in new[] { 150f, 470f })
            {
                Ui.Disc(sheet, 28f, y, 13f, KMath.Hex("#8f7a4c"));
                Ui.Disc(sheet, 28f, y, 10.5f, Marker);
            }

            // a printed rule under where the form's title was, and the form's lines still ruled faintly across
            Ui.Box(sheet, TextX, 92f, RightEdge - TextX, 2.5f, Ui.A(Ink, 0.55f), "Rule");

            // a hole burnt clean through, its edge charred and glowing
            var hole = new List<Vector2>();
            for (int i = 0; i < 18; i++)
            {
                float a = i / 18f * Mathf.PI * 2f;
                float r = 22f + (Hash(700 + i) - 0.3f) * 13f;
                hole.Add(new Vector2(448f + Mathf.Cos(a) * r * 1.15f, 342f + Mathf.Sin(a) * r));
            }
            var holeA = hole.ToArray();
            Ui.Shape(sheet, 0, 0, SheetW, SheetH, Inset(holeA, new Vector2(448f, 342f), -16f), Char, null, null, false, "HoleChar");
            Ui.Shape(sheet, 0, 0, SheetW, SheetH, Inset(holeA, new Vector2(448f, 342f), -7f), KMath.Hex("#4a3321"), null, null, false, "HoleScorch");
            Ui.Shape(sheet, 0, 0, SheetW, SheetH, holeA, KMath.Hex("#0b0a0f"), null, null, false, "Hole");

            // the lines of the report: pooled labels and blackout bars, laid out for the words the document step gives
            _bars = new ShapeGraphic[MaxRows + 4];
            for (int i = 0; i < _bars.Length; i++) { _bars[i] = Ui.Shape(sheet, 0, 0, SheetW, SheetH, new[] { Vector2.zero, Vector2.right, Vector2.one }, Marker, null, null, false, "Blackout"); _bars[i].gameObject.SetActive(false); }
            _labels = new Text[MaxRows];
            for (int i = 0; i < _labels.Length; i++)
            {
                _labels[i] = Ui.Label(sheet, "", UiFont.Cond, 31, Ink, TextX, 0f, 420f, 36f, TextAnchor.MiddleLeft, 1.2f);
                _labels[i].supportRichText = true;
                _labels[i].gameObject.SetActive(false);
            }

            // embers still glowing on the burnt edge
            var spots = new[] { new Vector2(486f, 58f), new Vector2(560f, 478f), new Vector2(498f, 582f), new Vector2(52f, 574f), new Vector2(448f, 316f), new Vector2(472f, 362f) };
            _embers = new RadialGlow[spots.Length];
            _emberPhase = new float[spots.Length];
            for (int i = 0; i < spots.Length; i++)
            {
                _embers[i] = Ui.Glow(sheet, spots[i].x, spots[i].y, 17f + 8f * Hash(900 + i), Ui.A(Ember, 0.5f), 1.5f);
                _emberPhase[i] = Hash(950 + i) * 6.28f;
            }
        }

        /// <summary>The sheet's outline in sheet pixels: straight where it is whole, ragged and bitten away where the fire ate it.</summary>
        static Vector2[] Outline()
        {
            var o = new List<Vector2>();
            o.AddRange(TornEdge(new Vector2(14f, 14f), new Vector2(250f, 2f), 4f, 18f, 11));
            o.AddRange(TornEdge(new Vector2(250f, 2f), new Vector2(430f, 10f), 5f, 16f, 12));
            // the top right corner, burnt in
            o.AddRange(new[] { new Vector2(430f, 10f), new Vector2(458f, 40f), new Vector2(486f, 30f), new Vector2(500f, 62f), new Vector2(534f, 52f), new Vector2(548f, 90f), new Vector2(572f, 80f) });
            o.AddRange(TornEdge(new Vector2(572f, 80f), new Vector2(592f, 420f), 7f, 16f, 13));
            // the bottom right, a long bite
            o.AddRange(new[] { new Vector2(592f, 420f), new Vector2(556f, 452f), new Vector2(582f, 492f), new Vector2(532f, 520f), new Vector2(548f, 562f), new Vector2(496f, 588f), new Vector2(504f, 626f), new Vector2(458f, 634f) });
            o.AddRange(TornEdge(new Vector2(458f, 634f), new Vector2(64f, 628f), 6f, 16f, 14));
            o.AddRange(new[] { new Vector2(64f, 628f), new Vector2(34f, 600f), new Vector2(50f, 574f) });
            o.AddRange(TornEdge(new Vector2(50f, 574f), new Vector2(2f, 300f), 5f, 18f, 15));
            o.AddRange(TornEdge(new Vector2(2f, 300f), new Vector2(14f, 14f), 4f, 18f, 16));
            return o.ToArray();
        }

        /// <summary>The polygon pulled toward <paramref name="c"/> by <paramref name="d"/> px at every point (a negative <paramref name="d"/> pushes it out).</summary>
        static Vector2[] Inset(Vector2[] p, Vector2 c, float d)
        {
            var r = new Vector2[p.Length];
            for (int i = 0; i < p.Length; i++)
            {
                var v = p[i] - c;
                float len = Mathf.Max(1f, v.magnitude);
                r[i] = c + v * Mathf.Max(0.05f, 1f - d / len);
            }
            return r;
        }

        public override void Apply(in DialogueBoxView view, float t)
        {
            string text = view.text ?? "";
            if (_laidOutFor != text) LayOut(text);
            int shown = Mathf.Clamp(view.shown, 0, text.Length);
            _readable.Clear();
            for (int i = 0; i < _fragments.Length; i++)
            {
                int reached = Mathf.Clamp(shown - _fragmentStart[i], 0, _fragments[i].Length);
                _labels[i].text = Revealed(_fragments[i], reached);
                if (reached > 0) _readable.Add(_fragments[i]);
            }
            for (int i = 0; i < _embers.Length; i++)
            {
                float flick = 0.55f + 0.45f * Mathf.Sin(t * (2.2f + i * 0.45f) + _emberPhase[i]);
                _embers[i].color = Ui.A(i % 2 == 0 ? Ember : EmberHot, 0.18f + 0.34f * flick);
            }
        }

        void LayOut(string text)
        {
            _laidOutFor = text;
            _fragments = string.IsNullOrEmpty(text) ? new string[0] : text.Split('\n');
            if (_fragments.Length > 5) System.Array.Resize(ref _fragments, 5);
            _fragmentStart = new int[_fragments.Length];
            int at = 0;
            for (int i = 0; i < _fragments.Length; i++) { _fragmentStart[i] = at; at += _fragments[i].Length + 1; }
            int n = Mathf.Max(1, _fragments.Length);
            int rows = Mathf.Min(MaxRows, 3 * n + 1);
            // the readable lines stand every third row; every other row is blacked out
            var fragmentRow = new int[_fragments.Length];
            for (int i = 0; i < fragmentRow.Length; i++) fragmentRow[i] = 1 + 3 * i;
            int bar = 0;
            _redacted = 0;
            for (int i = 0; i < _labels.Length; i++) _labels[i].gameObject.SetActive(i < _fragments.Length);
            for (int row = 0; row < rows; row++)
            {
                float y = FirstRowY + row * RowPitch;
                float right = y > 470f ? RightEdge - 40f : RightEdge;
                int frag = System.Array.IndexOf(fragmentRow, row);
                if (frag >= 0)
                {
                    var label = _labels[frag];
                    Ui.Place(label.rectTransform, TextX, y - 4f, 420f, 36f);
                    label.text = _fragments[frag];
                    float end = TextX + label.preferredWidth + 14f;
                    // the line is cut off by a strip of marker
                    if (end < right - 30f) Redact(bar++, end, y + 3f, right - Hash(40 + frag) * 70f, 26f, 60 + frag);
                }
                else
                {
                    float w = (right - TextX) * (0.55f + 0.45f * Hash(10 + row));
                    float thick = row == 0 ? 34f : 26f;
                    Redact(bar++, TextX, y + (row == 0 ? -3f : 3f), TextX + w, thick, 80 + row);
                    // a second strip with a gap between where the line was only half struck out
                    if (row % 3 == 2 && TextX + w < right - 110f) Redact(bar++, TextX + w + 22f, y + 3f, right - Hash(55 + row) * 60f, 26f, 120 + row);
                    _redacted++;
                }
            }
            for (int i = 0; i < _bars.Length; i++) _bars[i].gameObject.SetActive(i < bar);
        }

        /// <summary>One strip of black marker from <paramref name="x0"/> to <paramref name="x1"/>, its ends and edges a little uneven.</summary>
        void Redact(int slot, float x0, float y, float x1, float thick, int seed)
        {
            if (slot >= _bars.Length || x1 <= x0 + 8f) return;
            var top = new List<Vector2>();
            var bottom = new List<Vector2>();
            int n = Mathf.Max(3, Mathf.RoundToInt((x1 - x0) / 38f));
            for (int i = 0; i <= n; i++)
            {
                float x = Mathf.Lerp(x0, x1, i / (float)n);
                top.Add(new Vector2(x + (Hash(seed * 7 + i) - 0.5f) * 5f, y + (Hash(seed * 11 + i) - 0.5f) * 3.5f));
                bottom.Add(new Vector2(x + (Hash(seed * 13 + i) - 0.5f) * 5f, y + thick + (Hash(seed * 17 + i) - 0.5f) * 3.5f));
            }
            bottom.Reverse();
            top.AddRange(bottom);
            _bars[slot].Set(top.ToArray(), Marker, Marker, Marker, false);
            _bars[slot].gameObject.SetActive(true);
        }
    }
}
