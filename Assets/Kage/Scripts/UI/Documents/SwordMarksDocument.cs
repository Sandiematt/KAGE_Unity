using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The crossed sword marks (SAN-150): a close-up of the stone pillar in the archive, lit from the left, its courses of stone worn and
    /// cracked, and the two deep cuts that cross on it tracing in one after the other, each from the blade's start to its end with a flash
    /// at the tip and flakes of stone springing from the groove (a duel's two blades, not an ambush's one). Nothing is written on it. The
    /// cuts' timing is <see cref="CutProgress"/>, what has been traced so far <see cref="Traced"/>. Drawn flat, in the bible's silhouette
    /// style, from UI shapes.
    /// </summary>
    public sealed class SwordMarksDocument : DocumentArt
    {
        const float W = 700f, H = 640f;
        /// <summary>When the first cut begins tracing, seconds after the document opens.</summary>
        public const float FirstCutAt = 0.35f;
        /// <summary>How long one cut takes to trace.</summary>
        public const float CutSeconds = 0.75f;
        /// <summary>The pause between the first cut's end and the second cut's start.</summary>
        public const float GapSeconds = 0.35f;

        static readonly Color Dark = KMath.Hex("#0b0a0f"), Groove = KMath.Hex("#09080c"), Scar = KMath.Hex("#25242b"), Lit = KMath.Hex("#bdbab0"),
            Flake = KMath.Hex("#a3a099"), Spark = KMath.Hex("#fff0cf"), Mortar = KMath.Hex("#1d1c22");

        /// <summary>How far cut <paramref name="cut"/> (0 or 1) is traced at <paramref name="t"/> seconds after the document opens: 0 not begun, 1 all the way in. The second cut begins only once the first has finished.</summary>
        public static float CutProgress(int cut, float t)
        {
            float start = FirstCutAt + cut * (CutSeconds + GapSeconds);
            float k = Mathf.Clamp01((t - start) / CutSeconds);
            return 1f - (1f - k) * (1f - k);
        }

        sealed class Cut
        {
            public Vector2[] Path;
            public float[] Along;               // arc length at each path point, 0..1
            public float Length;
            public ShapeGraphic Scar, Groove;
            public PolyLine LipLit, LipDark;
            public ShapeGraphic[] Flakes;
            public float[] FlakeAt;
            public float Drawn = -1f;
        }

        readonly Cut[] _cuts = new Cut[2];
        RadialGlow _glint;
        PolyLine[] _sparks;

        public override Vector2 Size => new Vector2(W, H);

        /// <summary>How far cut <paramref name="cut"/> is traced now (0..1).</summary>
        public float Traced(int cut) => cut >= 0 && cut < 2 && _cuts[cut] != null ? Mathf.Max(0f, _cuts[cut].Drawn) : 0f;

        protected override void Build(RectTransform root)
        {
            const float L = 86f, R = 612f;
            // the pillar: a column that runs off the top and the bottom of the picture, its corners chipped; the light falls from the left
            var body = new[] { new Vector2(L + 6, 0), new Vector2(R - 4, 0), new Vector2(R + 3, 90), new Vector2(R - 2, 300), new Vector2(R + 4, 470), new Vector2(R, H), new Vector2(L + 2, H), new Vector2(L - 4, 520), new Vector2(L + 2, 330), new Vector2(L - 3, 150) };
            Ui.Box(root, L + 10f, 12f, R - L + 12f, H - 10f, new Color(0f, 0f, 0f, 0.35f), "Shadow");
            Ui.Shape(root, 0, 0, W, H, body, KMath.Hex("#5e5d64"), KMath.Hex("#8a898f"), KMath.Hex("#2b2a31"), true, "Pillar");
            // a second, darker wash down the right-hand third so the column reads round
            Ui.Shape(root, 0, 0, W, H, new[] { new Vector2(430, 0), new Vector2(R - 4, 0), new Vector2(R + 3, 90), new Vector2(R - 2, 300), new Vector2(R + 4, 470), new Vector2(R, H), new Vector2(450, H) }, Ui.A(Dark, 0f), Ui.A(Dark, 0.28f), Ui.A(Dark, 0.42f), true, "RoundShade");
            Ui.Box(root, L - 1f, 30f, 7f, H - 60f, Ui.A(Lit, 0.3f), "RimLight");

            // courses of stone: a mortar line, its lit lip under it, and a few vertical joints that never line up
            float[] courses = { 150f, 305f, 462f };
            for (int c = 0; c < courses.Length; c++)
            {
                float y = courses[c];
                var line = TornEdge(new Vector2(L, y), new Vector2(R, y + 4f), 2.4f, 34f, 20 + c);
                Ui.Line(root, line, 6f, Mortar);
                var lip = new Vector2[line.Length];
                for (int i = 0; i < line.Length; i++) lip[i] = line[i] + new Vector2(0f, 5f);
                Ui.Line(root, lip, 1.8f, Ui.A(Lit, 0.32f));
                float yTop = c == 0 ? 0f : courses[c - 1], yBot = y;
                for (int j = 0; j < 2; j++)
                {
                    float x = L + 90f + Hash(c * 7 + j) * (R - L - 180f);
                    Ui.Box(root, x, yTop + 4f, 4f, yBot - yTop - 6f, Mortar, "Joint");
                    Ui.Box(root, x + 4f, yTop + 4f, 1.6f, yBot - yTop - 6f, Ui.A(Lit, 0.22f), "JointLip");
                }
            }
            Ui.Box(root, L + 120f + Hash(41) * 200f, courses[2] + 6f, 4f, H - courses[2] - 6f, Mortar, "Joint");

            // weathering: soot, damp, speckle, old hairline cracks and chips
            Ui.Glow(root, 230f, 40f, 150f, Ui.A(Dark, 0.5f), 1.6f);
            Ui.Glow(root, 520f, 560f, 150f, Ui.A(Dark, 0.4f), 1.5f);
            Ui.Glow(root, 160f, 410f, 90f, Ui.A(KMath.Hex("#3b4a47"), 0.28f), 1.4f);
            for (int i = 0; i < 70; i++)
            {
                float x = L + 8f + Hash(100 + i) * (R - L - 16f), y = 10f + Hash(200 + i) * (H - 20f);
                float r = 1.2f + 2.6f * Hash(300 + i);
                Ui.Disc(root, x, y, r, i % 3 == 0 ? Ui.A(Lit, 0.22f) : Ui.A(Dark, 0.3f));
            }
            Ui.Line(root, new[] { new Vector2(236, 168), new Vector2(228, 198), new Vector2(244, 232), new Vector2(236, 288) }, 1.8f, Ui.A(Dark, 0.7f));
            Ui.Line(root, new[] { new Vector2(500, 340), new Vector2(486, 372), new Vector2(504, 404), new Vector2(492, 450) }, 1.8f, Ui.A(Dark, 0.7f));
            Ui.Line(root, new[] { new Vector2(170, 500), new Vector2(196, 520), new Vector2(188, 548), new Vector2(214, 590) }, 1.8f, Ui.A(Dark, 0.7f));
            Ui.Shape(root, 0, 0, W, H, new[] { new Vector2(R - 6, 120), new Vector2(R - 38, 128), new Vector2(R - 22, 160), new Vector2(R - 4, 150) }, Ui.A(Dark, 0.75f), null, null, false, "ChipR");
            Ui.Shape(root, 0, 0, W, H, new[] { new Vector2(L + 2, 380), new Vector2(L + 34, 372), new Vector2(L + 22, 410), new Vector2(L + 2, 416) }, Ui.A(Dark, 0.75f), null, null, false, "ChipL");

            // the cuts: each from a high corner down and across; they cross a little above the middle. Built flat, drawn as they are traced
            _cuts[0] = NewCut(root, new Vector2(142f, 70f), new Vector2(548f, 560f), 3, 6);
            _cuts[1] = NewCut(root, new Vector2(566f, 96f), new Vector2(162f, 520f), 5, 7);

            // the picture fades into the dark above and below, so the pillar seems to go on
            Ui.Grad(root, 0f, 0f, W, 110f, Ui.A(Dark, 0.95f), Ui.A(Dark, 0f));
            Ui.Grad(root, 0f, H - 120f, W, 120f, Ui.A(Dark, 0f), Ui.A(Dark, 0.95f));

            // the flash at the blade's tip and the sparks it throws
            _glint = Ui.Glow(root, 0f, 0f, 56f, Ui.A(Spark, 0f), 2f);
            _sparks = new PolyLine[4];
            for (int i = 0; i < _sparks.Length; i++) _sparks[i] = Ui.Line(root, new[] { Vector2.zero, Vector2.one }, 2.4f, Ui.A(Spark, 0f));
            Apply(default, 0f);
        }

        Cut NewCut(RectTransform root, Vector2 from, Vector2 to, int seed, int flakeSeed)
        {
            var cut = new Cut();
            const int n = 16;
            cut.Path = new Vector2[n + 1];
            var d = (to - from).normalized;
            var normal = new Vector2(-d.y, d.x);
            for (int i = 0; i <= n; i++)
            {
                float k = i / (float)n;
                // a blade's line: nearly straight, a small wander, a slight bow
                float wander = (Hash(seed * 61 + i) - 0.5f) * 7f + Mathf.Sin(k * Mathf.PI) * 9f * (seed % 2 == 0 ? 1f : -1f);
                cut.Path[i] = Vector2.Lerp(from, to, k) + normal * wander;
            }
            cut.Along = new float[n + 1];
            float len = 0f;
            for (int i = 1; i <= n; i++) { len += Vector2.Distance(cut.Path[i - 1], cut.Path[i]); cut.Along[i] = len; }
            for (int i = 1; i <= n; i++) cut.Along[i] /= len;
            cut.Length = len;

            cut.Scar = Ui.Shape(root, 0, 0, W, H, Quad(), Scar, null, null, false, "CutScar");
            cut.Groove = Ui.Shape(root, 0, 0, W, H, Quad(), Groove, null, null, false, "CutGroove");
            cut.LipLit = Ui.Line(root, new[] { Vector2.zero, Vector2.one }, 2.6f, Ui.A(Lit, 0.8f));
            cut.LipDark = Ui.Line(root, new[] { Vector2.zero, Vector2.one }, 2f, Ui.A(Dark, 0.7f));
            // flakes of stone chipped out beside the groove, each coming up as the blade passes
            cut.Flakes = new ShapeGraphic[9];
            cut.FlakeAt = new float[cut.Flakes.Length];
            for (int i = 0; i < cut.Flakes.Length; i++)
            {
                float k = 0.08f + 0.84f * (i + Hash(flakeSeed * 13 + i) * 0.7f) / cut.Flakes.Length;
                Vector2 c = Sample(cut, k, out _, out var nrm) + nrm * ((Hash(flakeSeed * 29 + i) > 0.5f ? 1f : -1f) * (16f + 14f * Hash(flakeSeed * 37 + i)));
                float s = 3.5f + 4.5f * Hash(flakeSeed * 41 + i);
                float a = Hash(flakeSeed * 53 + i) * Mathf.PI * 2f;
                var tri = new Vector2[3];
                for (int v = 0; v < 3; v++) { float aa = a + v * 2.1f + Hash(flakeSeed * 59 + i * 3 + v) * 0.6f; tri[v] = c + new Vector2(Mathf.Cos(aa), Mathf.Sin(aa)) * s * (v == 0 ? 1.4f : 1f); }
                cut.Flakes[i] = Ui.Shape(root, 0, 0, W, H, tri, i % 2 == 0 ? Flake : Ui.A(Lit, 0.8f), null, null, false, "Flake");
                cut.FlakeAt[i] = k;
                cut.Flakes[i].gameObject.SetActive(false);
            }
            return cut;
        }

        static Vector2[] Quad() => new[] { Vector2.zero, new Vector2(1f, 0f), new Vector2(1f, 1f) };

        /// <summary>The path point (and its direction and normal) at fraction <paramref name="k"/> of the cut's length.</summary>
        static Vector2 Sample(Cut c, float k, out Vector2 dir, out Vector2 normal)
        {
            k = Mathf.Clamp01(k);
            int i = 1;
            while (i < c.Along.Length - 1 && c.Along[i] < k) i++;
            float k0 = c.Along[i - 1], k1 = c.Along[i];
            float f = k1 > k0 ? (k - k0) / (k1 - k0) : 0f;
            var p = Vector2.Lerp(c.Path[i - 1], c.Path[i], f);
            dir = (c.Path[i] - c.Path[i - 1]).normalized;
            normal = new Vector2(-dir.y, dir.x);
            return p;
        }

        /// <summary>How wide the groove is at fraction <paramref name="k"/>: a blade bites in, is deepest through the middle, and lifts out thin.</summary>
        static float WidthAt(float k) => 4f + 15f * Mathf.Pow(Mathf.Sin(Mathf.Clamp01(k) * Mathf.PI), 0.7f);

        void DrawCut(Cut c, float p)
        {
            if (Mathf.Approximately(p, c.Drawn)) return;
            c.Drawn = p;
            bool on = p > 0.001f;
            c.Scar.gameObject.SetActive(on);
            c.Groove.gameObject.SetActive(on);
            c.LipLit.gameObject.SetActive(on);
            c.LipDark.gameObject.SetActive(on);
            for (int i = 0; i < c.Flakes.Length; i++) c.Flakes[i].gameObject.SetActive(on && p >= c.FlakeAt[i]);
            if (!on) return;
            // the traced part of the path: whole segments plus the bit of the last one the blade has reached
            var pts = new List<Vector2>();
            var widths = new List<float>();
            for (int i = 0; i < c.Path.Length; i++)
            {
                if (c.Along[i] >= p) break;
                pts.Add(c.Path[i]);
                widths.Add(WidthAt(c.Along[i]));
            }
            pts.Add(Sample(c, p, out _, out _));
            widths.Add(WidthAt(p));
            if (pts.Count < 2) return;
            c.Scar.Set(Wedge(pts, widths, 2.1f), Scar, Scar, Scar, false);
            c.Groove.Set(Wedge(pts, widths, 1f), Groove, Groove, Groove, false);
            var lit = new Vector2[pts.Count];
            var dark = new Vector2[pts.Count];
            for (int i = 0; i < pts.Count; i++)
            {
                var dir = (pts[Mathf.Min(i + 1, pts.Count - 1)] - pts[Mathf.Max(i - 1, 0)]).normalized;
                var nrm = new Vector2(-dir.y, dir.x);
                lit[i] = pts[i] - nrm * (widths[i] * 0.5f + 1.5f);       // the upper lip, which the light catches
                dark[i] = pts[i] + nrm * (widths[i] * 0.5f + 1f);
            }
            c.LipLit.Set(lit, 2.6f, Ui.A(Lit, 0.8f), 0f, 0f);
            c.LipDark.Set(dark, 2f, Ui.A(Dark, 0.7f), 0f, 0f);
        }

        /// <summary>A strip along <paramref name="pts"/>: each point's width times <paramref name="scale"/>, left side forward and right side back.</summary>
        static Vector2[] Wedge(List<Vector2> pts, List<float> widths, float scale)
        {
            int n = pts.Count;
            var poly = new Vector2[n * 2];
            for (int i = 0; i < n; i++)
            {
                var dir = (pts[Mathf.Min(i + 1, n - 1)] - pts[Mathf.Max(i - 1, 0)]).normalized;
                var nrm = new Vector2(-dir.y, dir.x);
                float half = widths[i] * scale * 0.5f;
                poly[i] = pts[i] + nrm * half;
                poly[n * 2 - 1 - i] = pts[i] - nrm * half;
            }
            return poly;
        }

        public override void Apply(in DialogueBoxView view, float t)
        {
            for (int i = 0; i < 2; i++) DrawCut(_cuts[i], CutProgress(i, t));
            // the flash rides the tip of whichever cut is being traced, and lingers a moment after it ends
            int live = -1;
            float since = 0f;
            for (int i = 0; i < 2; i++)
            {
                float p = CutProgress(i, t);
                if (p > 0f && p < 1f) live = i;
                if (p >= 1f) since = t - (FirstCutAt + i * (CutSeconds + GapSeconds) + CutSeconds);
            }
            if (live >= 0)
            {
                var c = _cuts[live];
                float p = CutProgress(live, t);
                var tip = Sample(c, p, out var dir, out var nrm);
                SetGlint(tip, 1f);
                for (int i = 0; i < _sparks.Length; i++)
                {
                    float a = (i - 1.5f) * 0.55f + Mathf.Sin(t * 40f + i * 2f) * 0.18f;
                    var away = (nrm * Mathf.Cos(a) + dir * Mathf.Sin(a) * -1f) * (i % 2 == 0 ? 1f : -1f);
                    float len = 16f + 18f * Hash(Mathf.FloorToInt(t * 30f) * 7 + i);
                    _sparks[i].Set(new[] { tip + away * 8f, tip + away * (8f + len) }, 2.4f, Ui.A(Spark, 0.9f), 0f, 0f);
                }
            }
            else
            {
                // a dying flash at the end of the cut just made
                int last = since > 0f && since < 0.4f ? (CutProgress(1, t) >= 1f ? 1 : 0) : -1;
                if (last >= 0) SetGlint(_cuts[last].Path[_cuts[last].Path.Length - 1], 1f - since / 0.4f);
                else SetGlint(Vector2.zero, 0f);
                for (int i = 0; i < _sparks.Length; i++) _sparks[i].Set(new[] { Vector2.zero, Vector2.one }, 2.4f, Ui.A(Spark, 0f), 0f, 0f);
            }
        }

        void SetGlint(Vector2 at, float strength)
        {
            _glint.color = Ui.A(Spark, 0.55f * strength);
            Ui.Place(_glint.rectTransform, at.x - 56f, at.y - 56f, 112f, 112f);
        }
    }
}
