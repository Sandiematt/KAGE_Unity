using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Kage
{
    /// <summary>
    /// The Act II campaign map's painted pieces (the owner's reference sheet, 2026-12-06): a dusk-wine sky with a pale rose moon,
    /// three ranges of hills, a torii on the right hill, a cherry tree leaning in from the right edge, a red brush stroke under the
    /// campaign's title and the village skyline inside the map panel. Screen px, 1600 x 900, y down.
    /// </summary>
    public static class SakuraArt
    {
        public static readonly Color SkyTop = Ui.Hex("#4a1a2e"), SkyMid = Ui.Hex("#8a3858"), SkyLow = Ui.Hex("#a64e70");
        public static readonly Color Moon = Ui.Hex("#eba0b7"), MoonCore = Ui.Hex("#f8c6d4"), MoonGlow = Ui.Hex("#e47a9c");
        public static readonly Color FarHill = Ui.Hex("#7e3256"), MidHill = Ui.Hex("#5a2040"), NearHill = Ui.Hex("#3a1226"), NearHillLow = Ui.Hex("#2a0c1a");
        public static readonly Color Bark = Ui.Hex("#2a0d18");
        public static readonly Color BlossomDeep = Ui.Hex("#c8406a"), BlossomMid = Ui.Hex("#ec6f95"), BlossomLight = Ui.Hex("#f89ab6"), BlossomPale = Ui.Hex("#ffc9d8");

        /// <summary>The red of the map's sub-boss and boss diamonds and of the road into the boss.</summary>
        public static readonly Color Lacquer = Ui.Hex("#d42c3c"), LacquerEdge = Ui.Hex("#f27a86");

        // the moon, over the right of the screen, behind the tree's lower bough
        public const float MoonX = 1323f, MoonY = 371f, MoonR = 100f;

        /// <summary>Sky, moon, hills, torii and the cherry tree: everything of the Act II backdrop behind the panels.</summary>
        public static void Backdrop(Transform p)
        {
            Ui.Grad(p, 0, 0, 1600, 900, SkyTop, SkyLow, false, SkyMid);
            UiFx.Loop(Ui.Glow(p, MoonX, MoonY, 640, Ui.A(MoonGlow, 0.42f), 1.15f).transform, UiAnims.WGlow(5f));
            Ui.Glow(p, MoonX, MoonY, MoonR + 34f, Ui.A(Moon, 0.5f), 2.2f);
            Ui.Disc(p, MoonX, MoonY, MoonR, Moon);
            Ui.Glow(p, MoonX - 14f, MoonY - 16f, MoonR * 0.86f, Ui.A(MoonCore, 0.55f), 1.3f);

            Ui.Ground2(p, FarRange, 900, FarHill, Ui.Mix(FarHill, MidHill, 0.6f));
            Ui.Ground2(p, MidRange, 900, MidHill, Ui.Mix(MidHill, NearHill, 0.5f));
            Torii(p, 1380f, 629f, Ui.Hex("#3c1428"));

            var tree = Ui.Node(p, "SakuraTree", 0, 0, 1600, 900).gameObject.AddComponent<BlossomTreeGraphic>();
            tree.raycastTarget = false;
            tree.Set(11, Bark, BlossomDeep, BlossomMid, BlossomLight, BlossomPale);

            Ui.Ground2(p, NearRange, 900, NearHill, NearHillLow);
            Grass(p, Ui.Mix(NearHill, NearHillLow, 0.4f));
        }

        static readonly float[] FarRange =
        {
            0, 600, 90, 578, 170, 560, 242, 548, 300, 566, 392, 612, 520, 640, 1000, 640, 1053, 622, 1130, 598, 1202, 574,
            1262, 596, 1323, 620, 1410, 606, 1491, 590, 1560, 608, 1600, 618,
        };

        static readonly float[] MidRange =
        {
            0, 676, 90, 650, 160, 630, 250, 660, 330, 688, 400, 702, 1000, 702, 1053, 690, 1150, 672, 1240, 660, 1310, 642,
            1380, 629, 1440, 640, 1520, 660, 1600, 672,
        };

        static readonly float[] NearRange =
        {
            0, 744, 80, 770, 186, 812, 300, 832, 394, 852, 1053, 816, 1150, 800, 1258, 786, 1350, 770, 1445, 757, 1520, 764, 1600, 774,
        };

        /// <summary>A small torii standing on the hill top at (<paramref name="cx"/>, <paramref name="baseY"/>).</summary>
        static void Torii(Transform p, float cx, float baseY, Color c)
        {
            float top = baseY - 66f;
            // the kasagi: the top beam, its ends turned up
            Ui.Shape(p, 0, 0, 1600, 900, new[]
            {
                new Vector2(cx - 46, top - 4), new Vector2(cx - 24, top + 1), new Vector2(cx, top + 2), new Vector2(cx + 24, top + 1),
                new Vector2(cx + 46, top - 4), new Vector2(cx + 42, top + 7), new Vector2(cx - 42, top + 7),
            }, c, null, null, false, "Kasagi");
            Ui.Box(p, cx - 36, top + 18, 72, 5, c, "Nuki");
            Ui.Box(p, cx - 2.5f, top + 7, 5, 11, c, "Gakuzuka");
            // the pillars, a touch wider at the foot
            Ui.Shape(p, 0, 0, 1600, 900, new[] { new Vector2(cx - 27, top + 7), new Vector2(cx - 21, top + 7), new Vector2(cx - 20, baseY), new Vector2(cx - 28, baseY) }, c, null, null, false, "Hashira");
            Ui.Shape(p, 0, 0, 1600, 900, new[] { new Vector2(cx + 21, top + 7), new Vector2(cx + 27, top + 7), new Vector2(cx + 28, baseY), new Vector2(cx + 20, baseY) }, c, null, null, false, "Hashira");
        }

        /// <summary>Tufts of grass along the near hill on the right, under the tree.</summary>
        static void Grass(Transform p, Color c)
        {
            var rnd = new System.Random(5);
            var blades = new List<Vector2>();
            for (int i = 0; i < 46; i++)
            {
                float x = 1180f + i * 9.4f + (float)rnd.NextDouble() * 5f;
                float y = GroundAt(NearRange, x) + 2f;
                float hgt = 12f + (float)rnd.NextDouble() * 22f, lean = ((float)rnd.NextDouble() - 0.4f) * 12f;
                blades.Clear();
                blades.Add(new Vector2(x - 2.2f, y));
                blades.Add(new Vector2(x + lean, y - hgt));
                blades.Add(new Vector2(x + 2.2f, y));
                Ui.Shape(p, 0, 0, 1600, 900, blades.ToArray(), c, null, null, false, "Grass");
            }
        }

        static float GroundAt(float[] xy, float x)
        {
            for (int i = 0; i + 3 < xy.Length; i += 2)
                if (x >= xy[i] && x <= xy[i + 2]) return Mathf.Lerp(xy[i + 1], xy[i + 3], (x - xy[i]) / Mathf.Max(1f, xy[i + 2] - xy[i]));
            return xy[xy.Length - 1];
        }

        /// <summary>
        /// A dry red brush stroke, <paramref name="len"/> px long from (<paramref name="x"/>, <paramref name="y"/>) (its centre line):
        /// it starts firm, swells, then frays out to the right.
        /// </summary>
        public static void BrushStroke(Transform p, float x, float y, float len)
        {
            var rt = Ui.Node(p, "Brush", x, y - 12f, len + 8f, 24f);
            const int n = 36;
            var top = new List<Vector2>();
            var bot = new List<Vector2>();
            var rnd = new System.Random(3);
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n;
                float th = t < 0.08f ? Mathf.Lerp(5f, 11f, t / 0.08f) : t < 0.66f ? Mathf.Lerp(11f, 9f, (t - 0.08f) / 0.58f) : Mathf.Lerp(9f, 0.8f, (t - 0.66f) / 0.34f);
                float cy = 12f + Mathf.Lerp(1.5f, -2.5f, t);
                float jt = ((float)rnd.NextDouble() - 0.5f) * 1.2f, jb = ((float)rnd.NextDouble() - 0.5f) * 1.4f;
                top.Add(new Vector2(len * t, cy - th * 0.5f + jt));
                bot.Add(new Vector2(len * t, cy + th * 0.5f + jb));
            }
            bot.Reverse();
            top.AddRange(bot);
            Ui.Shape(rt, 0, 0, len + 8f, 24f, top.ToArray(), Ui.A(Ui.Hex("#d3303e"), 0.95f), Ui.A(Ui.Hex("#c22a38"), 0.85f), Ui.A(Ui.Hex("#a82232"), 0.15f), true, "Stroke");
            // the dry streaks: thin lines that run past the stroke's tail
            Ui.Line(rt, new[] { new Vector2(len * 0.35f, 15.5f), new Vector2(len * 0.8f, 13.2f), new Vector2(len * 1.02f, 12.4f) }, 1.1f, Ui.A(Ui.Hex("#d3303e"), 0.55f)).rectTransform.sizeDelta = new Vector2(len + 8f, 24f);
            Ui.Line(rt, new[] { new Vector2(len * 0.55f, 9.2f), new Vector2(len * 0.92f, 8.6f) }, 0.9f, Ui.A(Ui.Hex("#e0505c"), 0.45f)).rectTransform.sizeDelta = new Vector2(len + 8f, 24f);
        }

        // ---------------- the map panel's village ----------------

        public static readonly Color MapTop = Ui.Hex("#40192a"), MapMid = Ui.Hex("#3a1624"), MapLow = Ui.Hex("#2c101b");
        static readonly Color House = Ui.Hex("#2f121d"), Street = Ui.Hex("#250d16");

        /// <summary>The map's back: the dusk-wine panel, five roofs along the street with two red lanterns, and the street below.</summary>
        public static void MapBack(Transform map, float w, float h)
        {
            Ui.Grad(map, 0, 0, w, h, MapTop, MapLow, false, MapMid);
            const float street = 480f;
            Roof(map, 35, 115, 445, 76, 416, 45, 106, street);
            Roof(map, 143, 227, 426, 185, 396, 157, 213, street);
            Roof(map, 250, 324, 455, 287, 428, 262, 311, street);
            Roof(map, 357, 450, 411, 404, 381, 370, 437, street);
            Roof(map, 506, 585, 445, 546, 414, 516, 576, street);
            Ui.Box(map, 0, street, w, h - street, Street, "Street");
            var lamps = Ui.Node(map, "Lamps", 0, 0, w, h);
            foreach (var l in new[] { new Vector2(76, 463), new Vector2(546, 463) })
            {
                Ui.Glow(lamps, l.x, l.y, 20, Ui.A(Ui.Acc, 0.22f), 1.4f);
                Ui.Disc(lamps, l.x, l.y, 7.5f, Ui.Hex("#7c1a26"));
                Ui.Disc(lamps, l.x, l.y, 5f, Ui.Hex("#d63a48"));
            }
            UiFx.Loop(lamps, UiAnims.WGlow(3f));
        }

        /// <summary>One house: a roof from <paramref name="l"/> to <paramref name="r"/> at <paramref name="eave"/>, peaking at
        /// (<paramref name="px"/>, <paramref name="py"/>), over a body from <paramref name="bl"/> to <paramref name="br"/> down to the street.</summary>
        static void Roof(Transform map, float l, float r, float eave, float px, float py, float bl, float br, float street)
        {
            Ui.Shape(map, 0, 0, 660, 721, new[]
            {
                new Vector2(l, eave + 2), new Vector2(l + 9, eave - 4), new Vector2(px, py), new Vector2(r - 9, eave - 4), new Vector2(r, eave + 2),
            }, House, null, null, false, "Roof");
            Ui.Box(map, bl, eave, br - bl, street - eave, House, "House");
        }
    }

    /// <summary>
    /// The Act II campaign backdrop's cherry tree, as one mesh: a trunk rising from the bottom right, boughs reaching left over the
    /// moon and up past the top, blossom masses on them (a deep under-layer, the wood, then flowers in lighter shades, some
    /// five-petalled). With the drawn blossoms at hand (<see cref="SakuraSprites"/>) the flowers are those, fewer and larger, in the same places and shades; the mesh stays one, its plain parts painted from
    /// a white corner of their picture. Seeded, so every build and every copy (the wipe's ghost) draws the same tree. Screen px, y down.
    /// </summary>
    public sealed class BlossomTreeGraphic : MaskableGraphic
    {
        [SerializeField] int seed = 11;
        [SerializeField] Color bark, deep, mid, light, pale;

        public override Texture mainTexture { get { var t = SakuraSprites.Tex(SakuraSprites.BlossomArt); return t != null ? t : base.mainTexture; } }

        public void Set(int s, Color barkC, Color deepC, Color midC, Color lightC, Color paleC)
        {
            seed = s; bark = barkC; deep = deepC; mid = midC; light = lightC; pale = paleC;
            SetVerticesDirty();
        }

        // boughs: x, y, width per control point, from the root out
        static readonly float[][] Boughs =
        {
            new float[] { 1592, 910, 96, 1576, 790, 60, 1563, 688, 52, 1545, 590, 48, 1528, 492, 46, 1515, 410, 40, 1510, 344, 36, 1505, 280, 30 },
            new float[] { 1508, 292, 26, 1440, 262, 20, 1351, 240, 16, 1280, 238, 13, 1212, 248, 10, 1150, 258, 7, 1090, 268, 5, 1052, 280, 2.5f },
            new float[] { 1212, 248, 6, 1180, 272, 4.5f, 1150, 298, 3, 1118, 318, 1.8f },
            new float[] { 1506, 286, 24, 1472, 212, 18, 1422, 150, 14, 1379, 108, 11, 1330, 70, 7, 1290, 46, 5, 1240, 28, 2.5f },
            new float[] { 1330, 70, 5, 1250, 54, 3.5f, 1150, 40, 2.6f, 1060, 31, 2f, 966, 22, 1.4f },
            new float[] { 1507, 284, 22, 1530, 220, 18, 1552, 160, 15, 1576, 100, 12, 1600, 46, 10, 1612, -10, 9 },
            new float[] { 1530, 440, 14, 1566, 404, 11, 1608, 372, 9 },
            new float[] { 1351, 240, 6, 1332, 202, 4, 1312, 170, 2.2f },
            new float[] { 1150, 258, 4, 1132, 228, 3, 1112, 202, 1.8f },
            new float[] { 1440, 262, 7, 1452, 226, 5, 1466, 196, 3 },
        };

        // blossom masses: centre x, centre y, radius x, radius y, flowers
        static readonly float[] Masses =
        {
            1108, 236, 72, 44, 78,
            1176, 292, 56, 34, 46,
            1270, 212, 76, 44, 86,
            1360, 168, 72, 50, 86,
            1402, 96, 68, 50, 80,
            1310, 40, 72, 34, 60,
            1500, 64, 96, 62, 112,
            1566, 150, 60, 52, 64,
            1520, 218, 56, 40, 52,
            1006, 42, 78, 32, 62,
            1222, 262, 46, 24, 30,
            1572, 12, 64, 30, 50,
            1448, 252, 42, 26, 32,
            1586, 384, 34, 30, 30,
            1166, 40, 52, 22, 34,
        };

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var rnd = new System.Random(seed);

            // the deep under-layer: soft masses the flowers sit on
            for (int m = 0; m < Masses.Length; m += 5)
            {
                int n = Mathf.Max(4, (int)Masses[m + 4] / 5);
                for (int k = 0; k < n; k++)
                {
                    var c = InMass(rnd, m, 0.85f);
                    Disc(vh, c, 13f + (float)rnd.NextDouble() * 10f, Ui.A(Ui.Mix(deep, mid, 0.25f), 0.95f), 14);
                }
            }

            foreach (var b in Boughs) Bough(vh, b);

            if (SakuraSprites.Tex(SakuraSprites.BlossomArt) != null) { DrawnFlowers(vh, rnd); return; }

            // the flowers: deeper shades first so the lighter ones sit on top
            var flowers = new List<(Vector2 p, float r, int shade, bool petals, float rot)>();
            for (int m = 0; m < Masses.Length; m += 5)
            {
                int n = (int)(Masses[m + 4] * 0.72f);
                for (int k = 0; k < n; k++)
                {
                    // lower in the mass is in the bough's shade: deeper pinks sink, the light ones ride on top
                    var at = InMass(rnd, m, 1f);
                    float low = (at.y - Masses[m + 1]) / Masses[m + 3];
                    float roll = (float)rnd.NextDouble() - low * 0.22f;
                    int shade = roll < 0.24f ? 0 : roll < 0.66f ? 1 : roll < 0.93f ? 2 : 3;
                    bool petals = shade >= 1 && rnd.NextDouble() < (shade == 1 ? 0.35 : 0.7);
                    flowers.Add((at, 5.5f + (float)rnd.NextDouble() * 5f + (petals ? 2f : 0f), shade, petals, (float)rnd.NextDouble() * 72f));
                }
            }
            flowers.Sort((a, b) => a.shade.CompareTo(b.shade));
            foreach (var f in flowers)
            {
                Color c = f.shade == 0 ? deep : f.shade == 1 ? mid : f.shade == 2 ? light : pale;
                if (!f.petals) { Disc(vh, f.p, f.r, c, 9); continue; }
                for (int i = 0; i < 5; i++)
                {
                    float a = (f.rot + i * 72f) * Mathf.Deg2Rad;
                    Disc(vh, f.p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * f.r * 0.5f, f.r * 0.52f, c, 8);
                }
                Disc(vh, f.p, f.r * 0.26f, Ui.Mix(deep, mid, 0.3f), 6);
            }
        }

        /// <summary>The flowers of the masses as pictures: the ones in the bough's shade first, small and deep, the light ones over them.</summary>
        void DrawnFlowers(VertexHelper vh, System.Random rnd)
        {
            var flowers = new List<(Vector2 p, float r, int shade, int side, float turn)>();
            for (int m = 0; m < Masses.Length; m += 5)
            {
                int n = Mathf.Max(3, (int)(Masses[m + 4] * 0.34f));
                for (int k = 0; k < n; k++)
                {
                    var at = InMass(rnd, m, 0.98f);
                    float low = (at.y - Masses[m + 1]) / Masses[m + 3], roll = (float)rnd.NextDouble() - low * 0.25f;
                    int shade = roll < 0.3f ? 0 : roll < 0.62f ? 1 : 2;
                    flowers.Add((at, 11f + 3f * shade + (float)rnd.NextDouble() * 5f, shade, rnd.Next(SakuraSprites.BlossomSides), (float)rnd.NextDouble() * Mathf.PI * 2f));
                }
            }
            flowers.Sort((a, b) => a.shade.CompareTo(b.shade));
            foreach (var f in flowers)
            {
                Color c = (f.shade == 0 ? Ui.Mix(deep, Color.white, 0.25f) : f.shade == 1 ? Ui.Mix(light, Color.white, 0.45f) : Color.white) * color;
                var uv = SakuraSprites.SideUv(f.side);
                Vector2 x = new Vector2(Mathf.Cos(f.turn), Mathf.Sin(f.turn)) * f.r, y = new Vector2(-x.y, x.x);
                int i0 = vh.currentVertCount;
                vh.AddVert(V(f.p - x - y), c, new Vector2(uv.xMin, uv.yMin));
                vh.AddVert(V(f.p - x + y), c, new Vector2(uv.xMin, uv.yMax));
                vh.AddVert(V(f.p + x + y), c, new Vector2(uv.xMax, uv.yMax));
                vh.AddVert(V(f.p + x - y), c, new Vector2(uv.xMax, uv.yMin));
                vh.AddTriangle(i0, i0 + 1, i0 + 2);
                vh.AddTriangle(i0, i0 + 2, i0 + 3);
            }
        }

        Vector2 InMass(System.Random rnd, int m, float spread)
        {
            float a = (float)rnd.NextDouble() * Mathf.PI * 2f, d = Mathf.Sqrt((float)rnd.NextDouble()) * spread;
            return new Vector2(Masses[m] + Mathf.Cos(a) * Masses[m + 2] * d, Masses[m + 1] + Mathf.Sin(a) * Masses[m + 3] * d);
        }

        /// <summary>A bough through its control points (a Catmull-Rom curve), its width easing from point to point, the joints rounded.</summary>
        void Bough(VertexHelper vh, float[] b)
        {
            int n = b.Length / 3;
            Vector2 P(int i) { i = Mathf.Clamp(i, 0, n - 1); return new Vector2(b[i * 3], b[i * 3 + 1]); }
            float W(int i) { return b[Mathf.Clamp(i, 0, n - 1) * 3 + 2]; }
            const int steps = 6;
            Vector2 prev = P(0);
            float prevW = W(0);
            Disc(vh, prev, prevW * 0.5f, bark, 12);
            for (int i = 0; i + 1 < n; i++)
                for (int s = 1; s <= steps; s++)
                {
                    float t = s / (float)steps;
                    Vector2 p0 = P(i - 1), p1 = P(i), p2 = P(i + 1), p3 = P(i + 2);
                    Vector2 q = 0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t * t + (-p0 + 3f * p1 - 3f * p2 + p3) * t * t * t);
                    float w = Mathf.Lerp(W(i), W(i + 1), t);
                    Quad(vh, prev, q, prevW, w, bark);
                    Disc(vh, q, w * 0.5f, bark, 10);
                    prev = q; prevW = w;
                }
        }

        void Quad(VertexHelper vh, Vector2 a, Vector2 b, float wa, float wb, Color c)
        {
            Vector2 d = b - a;
            if (d.sqrMagnitude < 0.0001f) return;
            Vector2 nrm = new Vector2(-d.y, d.x).normalized;
            int i0 = vh.currentVertCount;
            c *= color;
            vh.AddVert(V(a + nrm * wa * 0.5f), c, SakuraSprites.White);
            vh.AddVert(V(a - nrm * wa * 0.5f), c, SakuraSprites.White);
            vh.AddVert(V(b - nrm * wb * 0.5f), c, SakuraSprites.White);
            vh.AddVert(V(b + nrm * wb * 0.5f), c, SakuraSprites.White);
            vh.AddTriangle(i0, i0 + 1, i0 + 2);
            vh.AddTriangle(i0, i0 + 2, i0 + 3);
        }

        void Disc(VertexHelper vh, Vector2 p, float r, Color c, int seg)
        {
            int i0 = vh.currentVertCount;
            c *= color;
            vh.AddVert(V(p), c, SakuraSprites.White);
            for (int i = 0; i < seg; i++)
            {
                float a = i / (float)seg * Mathf.PI * 2f;
                vh.AddVert(V(p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r), c, SakuraSprites.White);
            }
            for (int i = 0; i < seg; i++) vh.AddTriangle(i0, i0 + 1 + i, i0 + 1 + (i + 1) % seg);
        }

        static Vector3 V(Vector2 p) { return new Vector3(p.x, -p.y, 0f); }
    }
}
