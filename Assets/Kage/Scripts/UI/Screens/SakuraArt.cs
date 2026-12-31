using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Kage
{
    /// <summary>
    /// The Act II campaign map's painted pieces (the owner's reference sheet, 2026-12-06): a dusk-wine sky with a great pale rose moon, three
    /// ranges of hills, a torii against the moon on its own knoll with a stair up to it, the village in the valley under the hills and a red brush
    /// stroke under the campaign's title. The picture inside the map panel is the same scene, seen through a wine-dark pane: its ridges, roofs and
    /// moonlight run on across the frame. Screen px, 1600 x 900, y down.
    /// </summary>
    public static class SakuraArt
    {
        public static readonly Color SkyTop = Ui.Hex("#4a1a2e"), SkyMid = Ui.Hex("#8a3858"), SkyLow = Ui.Hex("#a64e70");
        public static readonly Color Moon = Ui.Hex("#eba0b7"), MoonCore = Ui.Hex("#f8c6d4"), MoonGlow = Ui.Hex("#e47a9c");
        public static readonly Color FarHill = Ui.Hex("#7e3256"), MidHill = Ui.Hex("#5a2040"), NearHill = Ui.Hex("#3a1226"), NearHillLow = Ui.Hex("#2a0c1a");

        /// <summary>The red of the map's sub-boss and boss diamonds and of the road into the boss.</summary>
        public static readonly Color Lacquer = Ui.Hex("#d42c3c"), LacquerEdge = Ui.Hex("#f27a86");

        // the moon, high over the right side, clear of the purse; the torii stands before its foot
        public const float MoonX = 1330f, MoonY = 388f, MoonR = 160f;

        /// <summary>Sky, moon, hills, torii and village: everything of the Act II backdrop behind the panels.</summary>
        public static void Backdrop(Transform p)
        {
            Scene(p, 0f);
        }

        // ---------------- the scene ----------------

        // where the map panel lies on the screen: its picture is the part of the scene that is behind it
        const float PanelX = 394f, PanelY = 125f;

        static readonly Color Pane = Ui.Hex("#2e0e1c");         // the dark of the panel's glass
        static readonly Color Gate = Ui.Hex("#2c0a1a"), Wall = Ui.Hex("#6c2c4e"), WallFoot = Ui.Hex("#52203c"), Tile = Ui.Hex("#2a0b1a");
        static readonly Color Lamplight = Ui.Hex("#ffc0ac"), Paper = Ui.Hex("#d63a48"), PaperRim = Ui.Hex("#7c1a26");

        const float GateX = 1330f, GateFoot = 668f;

        static readonly float[] FarRange =
        {
            0, 600, 90, 578, 170, 560, 242, 548, 300, 566, 392, 612, 470, 586, 545, 562, 620, 596, 700, 614, 780, 582, 860, 558,
            940, 590, 1000, 624, 1070, 598, 1144, 550, 1196, 532, 1262, 550, 1330, 546, 1396, 562, 1466, 522, 1520, 534, 1600, 512,
        };

        static readonly float[] MidRange =
        {
            0, 676, 90, 650, 160, 630, 250, 660, 330, 688, 394, 704, 470, 684, 560, 666, 640, 690, 720, 706, 800, 688, 880, 664,
            960, 682, 1053, 696, 1120, 686, 1190, 678, 1258, 667, 1292, 661, 1368, 661, 1410, 670, 1470, 662, 1540, 644, 1600, 650,
        };

        static readonly float[] NearRange =
        {
            0, 744, 80, 770, 186, 812, 300, 830, 394, 822, 500, 808, 620, 828, 760, 836, 900, 814, 1053, 812, 1150, 800, 1258, 786,
            1350, 772, 1445, 757, 1520, 764, 1600, 774,
        };

        // the ridges as they are drawn: the points above with the corners rounded off
        static readonly float[] FarRidge = Soft(FarRange), MidRidge = Soft(MidRange), NearRidge = Soft(NearRange);

        /// <summary>A smooth line through the points (x, y, x, y ...), four short pieces between each two (Catmull-Rom).</summary>
        static float[] Soft(float[] xy)
        {
            const int cut = 4;
            int n = xy.Length / 2;
            var line = new List<float>();
            for (int i = 0; i + 1 < n; i++)
            {
                float y0 = xy[2 * Mathf.Max(0, i - 1) + 1], y1 = xy[2 * i + 1], y2 = xy[2 * i + 3], y3 = xy[2 * Mathf.Min(n - 1, i + 2) + 1];
                for (int s = 0; s < cut; s++)
                {
                    float t = s / (float)cut;
                    line.Add(Mathf.Lerp(xy[2 * i], xy[2 * i + 2], t));
                    line.Add(0.5f * (2f * y1 + (y2 - y0) * t + (2f * y0 - 5f * y1 + 4f * y2 - y3) * t * t + (3f * y1 - y0 - 3f * y2 + y3) * t * t * t));
                }
            }
            line.Add(xy[2 * n - 2]);
            line.Add(xy[2 * n - 1]);
            return line.ToArray();
        }

        /// <summary>A house of the village: the middle and the foot of its walls, their width, the height of the walls and of the roof, and whether it has a second storey.</summary>
        struct House
        {
            public float x, foot, w, wall, roof;       // a wide house has a long ridge, a narrow one a steep roof
            public bool two;
            public House(float x, float foot, float w, float wall, float roof, bool two = false) { this.x = x; this.foot = foot; this.w = w; this.wall = wall; this.roof = roof; this.two = two; }
        }

        // one street along the valley, from edge to edge; open before the torii, for the stair
        static readonly House[] Village =
        {
            new House(34, 752, 62, 28, 20), new House(104, 744, 50, 26, 22, true), new House(174, 772, 74, 26, 22), new House(256, 764, 54, 34, 18), new House(330, 780, 70, 26, 24),
            new House(420, 748, 60, 28, 22), new House(498, 734, 76, 30, 26, true), new House(584, 756, 56, 24, 20), new House(660, 742, 70, 28, 24), new House(742, 760, 52, 26, 18),
            new House(822, 736, 78, 30, 28, true), new House(910, 752, 60, 26, 20), new House(986, 740, 72, 30, 24), new House(1048, 764, 50, 24, 18),
            new House(1114, 746, 76, 28, 26, true), new House(1194, 764, 60, 26, 20), new House(1252, 752, 46, 22, 18),
            new House(1408, 746, 58, 26, 20), new House(1478, 732, 78, 30, 28, true), new House(1566, 752, 70, 28, 22),
        };

        // the red paper lanterns under the eaves
        static readonly Vector2[] Lanterns = { new Vector2(470, 722), new Vector2(940, 728), new Vector2(1154, 723), new Vector2(1521, 710) };

        /// <summary>The whole scene, back to front. <paramref name="pane"/> is how much of the panel's glass lies over it: none of it over the open backdrop.</summary>
        static void Scene(Transform p, float pane)
        {
            Color V(Color c) { var v = Color.Lerp(c, Pane, pane); v.a = c.a; return v; }

            Ui.Grad(p, 0, 0, 1600, 900, V(SkyTop), V(SkyLow), false, V(SkyMid));
            MoonDisc(p, pane);

            var clouds = PaintedMesh.On(p, "Clouds");
            clouds.Streak(1222, 306, 170, 12, V(Ui.A(Ui.Hex("#a24868"), 0.78f)));
            clouds.Streak(1452, 340, 136, 9, V(Ui.A(Ui.Hex("#a24868"), 0.66f)));
            clouds.Streak(1428, 438, 180, 14, V(Ui.A(Ui.Hex("#a84d6e"), 0.82f)));
            clouds.Streak(1196, 466, 128, 8, V(Ui.A(Ui.Hex("#a84d6e"), 0.6f)));
            clouds.Streak(1110, 168, 230, 9, V(Ui.A(MoonGlow, 0.16f)));
            clouds.Streak(250, 556, 240, 9, V(Ui.A(MoonGlow, 0.12f)));

            var far = PaintedMesh.On(p, "FarHill");
            far.Hill(FarRidge, 900f, V(FarHill), V(Ui.Mix(FarHill, MidHill, 0.6f)));
            far.Rim(FarRidge, 2f, V(Ui.A(Moon, 0.55f)));
            Mist(p, 596f, 96f, V(Ui.A(SkyLow, 0.42f)));

            var mid = PaintedMesh.On(p, "MidHill");
            mid.Hill(MidRidge, 900f, V(MidHill), V(Ui.Mix(MidHill, NearHill, 0.5f)));
            mid.Rim(MidRidge, 2f, V(Ui.A(MoonGlow, 0.6f)));

            var town = PaintedMesh.On(p, "Town");
            Stair(town, V);
            Torii(town, V);
            foreach (var h in Village) Home(town, h, V);
            foreach (float side in new[] { -1f, 1f }) StoneLantern(town, GateX + side * 112f, 684f, V);

            var lamps = Ui.Node(p, "Lamps", 0, 0, 1600, 900);
            foreach (var l in Lanterns) Ui.Glow(lamps, l.x, l.y, 26, V(Ui.A(Ui.Acc, 0.34f)), 1.4f);
            foreach (float side in new[] { -1f, 1f }) Ui.Glow(lamps, GateX + side * 112f, 652f, 24, V(Ui.A(Lamplight, 0.36f)), 1.5f);
            var paper = PaintedMesh.On(lamps, "Paper");
            foreach (var l in Lanterns)
            {
                paper.Box(l.x - 0.7f, l.y - 13f, 1.4f, 6f, V(Tile));
                paper.Oval(l.x, l.y, 6.5f, 8f, V(PaperRim));
                paper.Oval(l.x, l.y, 4.5f, 6f, V(Paper));
                paper.Box(l.x - 3.5f, l.y - 9f, 7f, 2.5f, V(Tile));
                paper.Box(l.x - 3.5f, l.y + 6.5f, 7f, 2.5f, V(Tile));
            }
            foreach (float side in new[] { -1f, 1f }) paper.Box(GateX + side * 112f - 4.5f, 647f, 9f, 10f, V(Lamplight));
            UiFx.Loop(lamps, UiAnims.WGlow(3f));

            Mist(p, 770f, 62f, V(Ui.A(Ui.Hex("#6b2748"), 0.45f)));
            var front = PaintedMesh.On(p, "NearHill");
            front.Hill(NearRidge, 900f, V(NearHill), V(NearHillLow));
            front.Rim(NearRidge, 1.6f, V(Ui.A(MoonGlow, 0.3f)));
            Grass(front, V(Ui.Mix(NearHill, NearHillLow, 0.4f)));
        }

        /// <summary>The moon: its breathing light in the sky, a crisp rim, and the faint seas that make it a moon and not a disc.</summary>
        static void MoonDisc(Transform p, float pane)
        {
            Color V(Color c) { var v = Color.Lerp(c, Pane, pane); v.a = c.a; return v; }
            UiFx.Loop(Ui.Glow(p, MoonX, MoonY, 640, V(Ui.A(MoonGlow, 0.46f)), 1.15f).transform, UiAnims.WGlow(5f));
            Ui.Glow(p, MoonX, MoonY, MoonR + 46f, V(Ui.A(Moon, 0.55f)), 2.2f);
            Ui.Disc(p, MoonX, MoonY, MoonR, V(Moon));
            Ui.Glow(p, MoonX - 26f, MoonY - 30f, MoonR * 0.82f, V(Ui.A(MoonCore, 0.85f)), 1.1f);
            Color sea = V(Ui.A(Ui.Hex("#d9809f"), 0.26f));
            Ui.Glow(p, MoonX + 62f, MoonY - 58f, 46f, sea, 0.7f);
            Ui.Glow(p, MoonX + 92f, MoonY - 8f, 34f, sea, 0.7f);
            Ui.Glow(p, MoonX + 40f, MoonY - 4f, 28f, sea, 0.8f);
            Ui.Glow(p, MoonX - 78f, MoonY + 28f, 40f, sea, 0.8f);
            Ui.Glow(p, MoonX - 40f, MoonY - 84f, 24f, sea, 0.8f);
            var ring = new Vector2[73];
            for (int i = 0; i < ring.Length; i++) { float a = i / 72f * Mathf.PI * 2f; ring[i] = new Vector2(MoonX + Mathf.Cos(a) * (MoonR - 0.6f), MoonY + Mathf.Sin(a) * (MoonR - 0.6f)); }
            Ui.Line(p, ring, 2f, V(Ui.A(MoonCore, 0.75f)));
        }

        /// <summary>A soft band of haze across the valley, <paramref name="h"/> px deep round <paramref name="y"/>.</summary>
        static void Mist(Transform p, float y, float h, Color c)
        {
            Ui.Grad(p, 0, y - h * 0.5f, 1600, h, Ui.A(c, 0f), Ui.A(c, 0f), false, c);
        }

        /// <summary>The torii on its knoll, dark against the moon: the anchor of the right side.</summary>
        static void Torii(PaintedMesh m, System.Func<Color, Color> v)
        {
            const float top = GateFoot - 200f;
            Color dark = v(Gate), lit = v(Ui.A(MoonCore, 0.8f)), glint = v(Ui.A(MoonGlow, 0.55f));
            // the pillars lean in a little, on their stones
            foreach (float side in new[] { -1f, 1f })
            {
                float a = GateX + side * 66f, b = GateX + side * 73f;
                m.Quad(new Vector2(a - 7.5f, top + 16), new Vector2(a + 7.5f, top + 16), new Vector2(b + 9.5f, GateFoot + 6), new Vector2(b - 9.5f, GateFoot + 6), dark, dark);
                m.Quad(new Vector2(b - 13, GateFoot - 2), new Vector2(b + 13, GateFoot - 2), new Vector2(b + 17, GateFoot + 11), new Vector2(b - 17, GateFoot + 11), v(Tile), v(Tile));
                // the moonlight down the inner edge
                float ia = a - side * 7.5f, ib = b - side * 9.5f;
                m.Line(new Vector2(ia + side * 0.8f, top + 68), new Vector2(ib + side * 0.8f, GateFoot - 2), 1.6f, glint);
            }
            // the kasagi: the top beam, its ends swept up, and the shimaki under it
            const int n = 24;
            for (int i = 0; i < n; i++)
            {
                float u0 = i * 2f / n - 1f, u1 = (i + 1) * 2f / n - 1f;
                float x0 = GateX + u0 * 122f, x1 = GateX + u1 * 122f, l0 = 16f * u0 * u0 * u0 * u0, l1 = 16f * u1 * u1 * u1 * u1;
                m.Quad(new Vector2(x0, top - l0), new Vector2(x1, top - l1), new Vector2(x1, top + 14 - l1 * 0.75f), new Vector2(x0, top + 14 - l0 * 0.75f), dark, dark);
                m.Line(new Vector2(x0, top - l0), new Vector2(x1, top - l1), 2.2f, lit);
                float s0 = GateX + u0 * 108f, s1 = GateX + u1 * 108f, k0 = l0 * 0.55f, k1 = l1 * 0.55f;
                m.Quad(new Vector2(s0, top + 13 - k0), new Vector2(s1, top + 13 - k1), new Vector2(s1, top + 24 - k1), new Vector2(s0, top + 24 - k0), v(Tile), v(Tile));
            }
            // the nuki through the pillars, the plaque on its strut
            m.Box(GateX - 96f, top + 52f, 192f, 12f, dark);
            m.Line(new Vector2(GateX - 96f, top + 52f), new Vector2(GateX + 96f, top + 52f), 1.4f, glint);
            m.Box(GateX - 11f, top + 24f, 22f, 28f, v(Tile));
            m.Box(GateX - 7f, top + 27f, 14f, 22f, v(Ui.Mix(PaperRim, Gate, 0.7f)));
            m.Box(GateX - 1f, top + 31f, 2f, 14f, v(Ui.A(MoonCore, 0.7f)));
            // the straw rope with its paper streamers
            for (int i = 0; i < 16; i++)
            {
                float u0 = i / 16f, u1 = (i + 1) / 16f;
                Vector2 a = new Vector2(GateX - 62f + 124f * u0, top + 76f + 13f * 4f * u0 * (1f - u0)), b = new Vector2(GateX - 62f + 124f * u1, top + 76f + 13f * 4f * u1 * (1f - u1));
                m.Line(a, b, 5f, v(Ui.Hex("#6c2c42")));
            }
            foreach (float u in new[] { 0.22f, 0.5f, 0.78f })
            {
                float x = GateX - 62f + 124f * u, y = top + 78f + 13f * 4f * u * (1f - u);
                Color paper = v(Ui.Hex("#f6d3da"));
                m.Quad(new Vector2(x - 2, y), new Vector2(x + 3, y), new Vector2(x + 1, y + 9), new Vector2(x - 4, y + 9), paper, paper);
                m.Quad(new Vector2(x - 2, y + 8), new Vector2(x + 3, y + 8), new Vector2(x + 2, y + 18), new Vector2(x - 3, y + 18), paper, paper);
            }
        }

        /// <summary>The stone stair from the village up to the torii, winding and widening as it comes nearer.</summary>
        static void Stair(PaintedMesh m, System.Func<Color, Color> v)
        {
            const int n = 13;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n, t1 = (i + 1) / (float)n;
                float y = Mathf.Lerp(GateFoot + 6f, 816f, Mathf.Pow(t, 1.25f)), y1 = Mathf.Lerp(GateFoot + 6f, 816f, Mathf.Pow(t1, 1.25f));
                float x = GateX - 22f * Mathf.Sin(t * Mathf.PI * 1.2f), x1 = GateX - 22f * Mathf.Sin(t1 * Mathf.PI * 1.2f);
                float w = Mathf.Lerp(40f, 108f, t), w1 = Mathf.Lerp(40f, 108f, t1), mid = y + (y1 - y) * 0.42f;
                Color tread = v(Ui.A(Ui.Mix(Moon, MidHill, 0.34f), Mathf.Lerp(0.9f, 0.55f, t))), riser = v(Ui.A(NearHill, 0.85f));
                m.Quad(new Vector2(x - w * 0.5f, y), new Vector2(x + w * 0.5f, y), new Vector2(x + w * 0.52f, mid), new Vector2(x - w * 0.52f, mid), tread, tread);
                m.Quad(new Vector2(x - w * 0.52f, mid), new Vector2(x + w * 0.52f, mid), new Vector2(x1 + w1 * 0.5f, y1), new Vector2(x1 - w1 * 0.5f, y1), riser, riser);
            }
        }

        static void StoneLantern(PaintedMesh m, float x, float foot, System.Func<Color, Color> v)
        {
            Color stone = v(Gate), lit = v(Ui.A(MoonCore, 0.6f));
            m.Box(x - 13, foot - 6, 26, 8, stone);
            m.Quad(new Vector2(x - 4, foot - 26), new Vector2(x + 4, foot - 26), new Vector2(x + 6, foot - 6), new Vector2(x - 6, foot - 6), stone, stone);
            m.Box(x - 12, foot - 30, 24, 5, stone);
            m.Box(x - 9, foot - 45, 18, 15, stone);
            m.Quad(new Vector2(x - 5, foot - 56), new Vector2(x + 5, foot - 56), new Vector2(x + 19, foot - 44), new Vector2(x - 19, foot - 44), stone, stone);
            m.Line(new Vector2(x - 5, foot - 56), new Vector2(x - 19, foot - 45), 1.4f, lit);
            m.Line(new Vector2(x + 5, foot - 56), new Vector2(x + 19, foot - 45), 1.4f, lit);
            m.Oval(x, foot - 59, 3.5f, 4f, stone);
        }

        /// <summary>One house: its walls on a stone base, lit windows and a tiled roof with swept eaves.</summary>
        static void Home(PaintedMesh m, House h, System.Func<Color, Color> v)
        {
            float eave = h.foot - h.wall;
            Walls(m, h.x, eave, h.foot, h.w, v);
            Windows(m, h.x, eave + 9f, h.w, (int)h.x, v);
            Roof(m, h.x, eave, h.w * 0.5f + 12f, h.w * (h.w > 64f && !h.two ? 0.34f : 0.2f), h.roof, v);
            if (!h.two) return;
            float upper = eave - h.roof * 0.62f, top = upper - h.wall * 0.66f;
            m.Box(h.x - h.w * 0.27f, top, h.w * 0.54f, upper - top, v(Wall));
            Windows(m, h.x, top + 6f, h.w * 0.54f, (int)h.x + 1, v);
            Roof(m, h.x, top, h.w * 0.36f + 10f, h.w * 0.13f, h.roof * 0.85f, v);
        }

        static void Walls(PaintedMesh m, float x, float eave, float foot, float w, System.Func<Color, Color> v)
        {
            float l = x - w * 0.5f, r = x + w * 0.5f;
            m.Quad(new Vector2(l, eave), new Vector2(r, eave), new Vector2(r, foot), new Vector2(l, foot), v(Wall), v(WallFoot));
            m.Box(l - 6f, foot, w + 12f, 5f, v(Tile));                                  // the stone base, and its shadow on the slope
            m.Quad(new Vector2(l - 4f, foot + 5f), new Vector2(r + 4f, foot + 5f), new Vector2(r - 2f, foot + 22f), new Vector2(l + 2f, foot + 22f), v(Ui.A(NearHill, 0.7f)), v(Ui.A(NearHill, 0f)));
            m.Box(l, eave, w, 6f, v(Ui.A(Tile, 0.55f)));                                // the eaves' shade
            m.Box(l, eave, 2.5f, foot - eave, v(Tile));                                 // the corner posts
            m.Box(r - 2.5f, eave, 2.5f, foot - eave, v(Tile));
            m.Box(r - 4f, eave + 6f, 1.5f, foot - eave - 6f, v(Ui.A(Moon, 0.5f)));      // the side the moon is on
        }

        /// <summary>Paper windows along a wall, about half of them with a lamp behind.</summary>
        static void Windows(PaintedMesh m, float x, float y, float w, int seed, System.Func<Color, Color> v)
        {
            int n = Mathf.Max(1, Mathf.FloorToInt((w - 10f) / 24f));
            float left = x - (n * 24f - 8f) * 0.5f;
            for (int i = 0; i < n; i++)
            {
                bool lit = (seed * 7 + i * 3) % 5 < 2;
                float wx = left + i * 24f;
                m.Box(wx - 1.5f, y - 1.5f, 19f, 14f, v(Tile));
                m.Box(wx, y, 16f, 11f, v(lit ? Ui.A(Lamplight, 0.88f) : Ui.Hex("#3d142a")));
                for (float bar = 4.6f; bar < 14f; bar += 5.4f) m.Box(wx + bar, y, 1.2f, 11f, v(Ui.A(Tile, 0.75f)));
            }
        }

        /// <summary>A roof seen from the front: <paramref name="half"/> to each side of <paramref name="x"/> at the eaves, <paramref name="ridge"/> to each side at the top.</summary>
        static void Roof(PaintedMesh m, float x, float eave, float half, float ridge, float rise, System.Func<Color, Color> v)
        {
            const int n = 18;
            float peak = eave - rise;
            Color tile = v(Tile), lit = v(Ui.A(Moon, 0.72f)), dim = v(Ui.A(MoonGlow, 0.3f));
            Vector2 lastTop = default, lastFoot = default;
            for (int i = 0; i <= n; i++)
            {
                float dx = Mathf.Lerp(-half, half, i / (float)n), a = Mathf.Abs(dx);
                float s = Mathf.Clamp01((a - ridge) / Mathf.Max(1f, half - ridge));
                float sweep = Mathf.Clamp01((s - 0.6f) / 0.4f); sweep *= sweep * 6f;
                float y = a <= ridge ? peak + 1.5f * (1f - a * a / (ridge * ridge)) : Mathf.Lerp(peak, eave, 1f - Mathf.Pow(1f - s, 1.6f)) - sweep;
                Vector2 top = new Vector2(x + dx, y), foot = new Vector2(x + dx, Mathf.Max(y + 3.5f, eave + 3f - sweep));
                if (i > 0)
                {
                    m.Quad(lastTop, top, foot, lastFoot, tile, tile);
                    m.Line(lastTop, top, dx > 0f ? 1.7f : 1.1f, dx > 0f ? lit : dim);
                }
                (lastTop, lastFoot) = (top, foot);
            }
            m.Box(x - ridge - 3f, peak - 2.5f, ridge * 2f + 6f, 4.5f, tile);
            m.Line(new Vector2(x - ridge - 3f, peak - 2.5f), new Vector2(x + ridge + 3f, peak - 2.5f), 1.2f, lit);
        }

        /// <summary>Tufts of grass along the near hill.</summary>
        static void Grass(PaintedMesh m, Color c)
        {
            var rnd = new System.Random(5);
            foreach (var clump in new[] { new Vector2(22, 9), new Vector2(118, 7), new Vector2(236, 6), new Vector2(1092, 8), new Vector2(1180, 10), new Vector2(1412, 9), new Vector2(1482, 12), new Vector2(1552, 12) })
                for (int i = 0; i < (int)clump.y; i++)
                {
                    float x = clump.x + i * 6.5f + (float)rnd.NextDouble() * 4f;
                    float y = GroundAt(NearRidge, x) + 3f;
                    float hgt = 10f + (float)rnd.NextDouble() * 20f, lean = ((float)rnd.NextDouble() - 0.4f) * 12f;
                    var tip = new Vector2(x + lean, y - hgt);
                    m.Quad(new Vector2(x - 2.2f, y), tip, tip, new Vector2(x + 2.2f, y), c, c);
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
            DrawBrushStroke(p, x, y, len,
                Ui.A(Ui.Hex("#d3303e"), 0.95f), Ui.A(Ui.Hex("#c22a38"), 0.85f), Ui.A(Ui.Hex("#a82232"), 0.15f),
                Ui.A(Ui.Hex("#d3303e"), 0.55f), Ui.A(Ui.Hex("#e0505c"), 0.45f));
        }

        /// <summary>A dry brush stroke in custom ink and dry-streak colours (used for non-sakura unlock ceremonies).</summary>
        public static void BrushStroke(Transform p, float x, float y, float len, Color ink, Color streak)
        {
            DrawBrushStroke(p, x, y, len,
                Ui.A(ink, 0.95f), Ui.A(Color.Lerp(ink, Color.black, 0.12f), 0.85f), Ui.A(Color.Lerp(ink, Color.black, 0.24f), 0.15f),
                Ui.A(ink, 0.55f), Ui.A(streak, 0.45f));
        }

        static void DrawBrushStroke(Transform p, float x, float y, float len, Color c0, Color c1, Color c2, Color tail1, Color tail2)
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
            Ui.Shape(rt, 0, 0, len + 8f, 24f, top.ToArray(), c0, c1, c2, true, "Stroke");
            // the dry streaks: thin lines that run past the stroke's tail
            Ui.Line(rt, new[] { new Vector2(len * 0.35f, 15.5f), new Vector2(len * 0.8f, 13.2f), new Vector2(len * 1.02f, 12.4f) }, 1.1f, tail1).rectTransform.sizeDelta = new Vector2(len + 8f, 24f);
            Ui.Line(rt, new[] { new Vector2(len * 0.55f, 9.2f), new Vector2(len * 0.92f, 8.6f) }, 0.9f, tail2).rectTransform.sizeDelta = new Vector2(len + 8f, 24f);
        }

        // ---------------- the map panel's picture ----------------

        public static readonly Color MapTop = Ui.Hex("#40192a"), MapMid = Ui.Hex("#3a1624"), MapLow = Ui.Hex("#2c101b");

        /// <summary>The map's back: the part of the backdrop that lies behind the panel, through its dark glass, deepest at the title and at the foot so the words read.</summary>
        public static void MapBack(Transform map, float w, float h)
        {
            var pane = Ui.Node(map, "Scene", 0, 0, w, h);
            pane.gameObject.AddComponent<RectMask2D>();
            Scene(Ui.Node(pane, "Place", -PanelX, -PanelY, 1600, 900), 0.55f);
            Ui.Grad(map, 0, 0, w, 260, Ui.A(MapTop, 0.6f), Ui.A(MapMid, 0f));
            Ui.Grad(map, 0, h - 200, w, 200, Ui.A(MapLow, 0f), Ui.A(MapLow, 0.55f));
        }
    }

    /// <summary>Many small flat shapes as one mesh (the roofs, the torii, the grass), in stage px, y down: one object and one draw call for them all.</summary>
    [AddComponentMenu("")]
    public sealed class PaintedMesh : MaskableGraphic
    {
        // four corners and four colours to each shape; serialized, so a copy of a screen (the wipe's ghost) draws the same
        [SerializeField] List<Vector2> corners = new List<Vector2>();
        [SerializeField] List<Color> shades = new List<Color>();

        public static PaintedMesh On(Transform p, string name)
        {
            var m = Ui.Node(p, name, 0, 0, 1600, 900).gameObject.AddComponent<PaintedMesh>();
            m.raycastTarget = false;
            return m;
        }

        /// <summary>A four-cornered shape, its corners in turn: <paramref name="first"/> colours the first two, <paramref name="last"/> the other two.</summary>
        public void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color first, Color last) { Shaded(a, b, c, d, first, first, last, last); }

        void Shaded(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color ca, Color cb, Color cc, Color cd)
        {
            corners.Add(a); corners.Add(b); corners.Add(c); corners.Add(d);
            shades.Add(ca); shades.Add(cb); shades.Add(cc); shades.Add(cd);
            SetVerticesDirty();
        }

        public void Box(float x, float y, float w, float h, Color c)
        {
            Quad(new Vector2(x, y), new Vector2(x + w, y), new Vector2(x + w, y + h), new Vector2(x, y + h), c, c);
        }

        public void Line(Vector2 a, Vector2 b, float width, Color c)
        {
            var d = (b - a).normalized;
            var n = new Vector2(-d.y, d.x) * (width * 0.5f);
            Quad(a - n, b - n, b + n, a + n, c, c);
        }

        public void Oval(float x, float y, float rx, float ry, Color c)
        {
            const int n = 12;
            var mid = new Vector2(x, y);
            for (int i = 0; i < n; i += 2)
            {
                float a = i / (float)n * Mathf.PI * 2f, b = (i + 1) / (float)n * Mathf.PI * 2f, d = (i + 2) / (float)n * Mathf.PI * 2f;
                Quad(mid, mid + new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry), mid + new Vector2(Mathf.Cos(b) * rx, Mathf.Sin(b) * ry), mid + new Vector2(Mathf.Cos(d) * rx, Mathf.Sin(d) * ry), c, c);
            }
        }

        /// <summary>A long soft cloud, thinning to nothing at both ends, flatter underneath.</summary>
        public void Streak(float x, float y, float half, float thick, Color c)
        {
            const int n = 24;
            for (int i = 0; i < n; i++)
            {
                float u0 = i / (float)n, u1 = (i + 1) / (float)n;
                float x0 = x - half + 2f * half * u0, x1 = x - half + 2f * half * u1;
                float s0 = Mathf.Sin(u0 * Mathf.PI), s1 = Mathf.Sin(u1 * Mathf.PI), w0 = 0.75f + 0.25f * Mathf.Sin(u0 * 17f), w1 = 0.75f + 0.25f * Mathf.Sin(u1 * 17f);
                Color edge = Ui.A(c, 0f), c0 = Ui.A(c, c.a * Mathf.Sqrt(s0)), c1 = Ui.A(c, c.a * Mathf.Sqrt(s1));
                Vector2 a = new Vector2(x0, y), b = new Vector2(x1, y);
                Shaded(new Vector2(x0, y - thick * s0 * w0), new Vector2(x1, y - thick * s1 * w1), b, a, edge, edge, c1, c0);
                Shaded(a, b, new Vector2(x1, y + thick * 0.6f * s1), new Vector2(x0, y + thick * 0.6f * s0), c0, c1, edge, edge);
            }
        }

        /// <summary>The land under a ridge (x, y, x, y ..., left to right) down to <paramref name="bottom"/>, shading from the highest top to the foot.</summary>
        public void Hill(float[] xy, float bottom, Color top, Color foot)
        {
            float high = bottom;
            for (int i = 1; i < xy.Length; i += 2) high = Mathf.Min(high, xy[i]);
            for (int i = 0; i + 3 < xy.Length; i += 2)
            {
                Color a = Color.Lerp(top, foot, (xy[i + 1] - high) / (bottom - high)), b = Color.Lerp(top, foot, (xy[i + 3] - high) / (bottom - high));
                Shaded(new Vector2(xy[i], xy[i + 1]), new Vector2(xy[i + 2], xy[i + 3]), new Vector2(xy[i + 2], bottom), new Vector2(xy[i], bottom), a, b, foot, foot);
            }
        }

        /// <summary>The moonlight along a ridge of hills (x, y, x, y ...): strongest under the moon, a trace of it far from there.</summary>
        public void Rim(float[] xy, float width, Color c)
        {
            for (int i = 0; i + 3 < xy.Length; i += 2)
            {
                Vector2 a = new Vector2(xy[i], xy[i + 1]), b = new Vector2(xy[i + 2], xy[i + 3]);
                float near = Mathf.Clamp01(1f - Mathf.Abs((a.x + b.x) * 0.5f - SakuraArt.MoonX) / 700f);
                Line(a, b, width, Ui.A(c, c.a * Mathf.Lerp(0.25f, 1f, near)));
            }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            for (int i = 0; i + 3 < corners.Count; i += 4)
            {
                int k = vh.currentVertCount;
                for (int j = 0; j < 4; j++) vh.AddVert(new Vector3(corners[i + j].x, -corners[i + j].y, 0f), shades[i + j] * color, Vector2.zero);
                vh.AddTriangle(k, k + 1, k + 2);
                vh.AddTriangle(k, k + 2, k + 3);
            }
        }
    }
}
