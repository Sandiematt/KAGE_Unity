using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Kage
{
    /// <summary>
    /// The Act II campaign map's painted pieces (the owner's reference sheet, 2026-12-06): a dusk-wine sky with a pale rose moon,
    /// three ranges of hills, a torii on the right hill, an old cherry tree at the right (<see cref="SakuraTree"/>), a red brush stroke under the
    /// campaign's title and the village skyline inside the map panel. Screen px, 1600 x 900, y down.
    /// </summary>
    public static class SakuraArt
    {
        public static readonly Color SkyTop = Ui.Hex("#4a1a2e"), SkyMid = Ui.Hex("#8a3858"), SkyLow = Ui.Hex("#a64e70");
        public static readonly Color Moon = Ui.Hex("#eba0b7"), MoonCore = Ui.Hex("#f8c6d4"), MoonGlow = Ui.Hex("#e47a9c");
        public static readonly Color FarHill = Ui.Hex("#7e3256"), MidHill = Ui.Hex("#5a2040"), NearHill = Ui.Hex("#3a1226"), NearHillLow = Ui.Hex("#2a0c1a");

        /// <summary>The red of the map's sub-boss and boss diamonds and of the road into the boss.</summary>
        public static readonly Color Lacquer = Ui.Hex("#d42c3c"), LacquerEdge = Ui.Hex("#f27a86");

        // the moon, just clear of the far hills, under the tree's long bough
        public const float MoonX = 1272f, MoonY = 512f, MoonR = 100f;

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
            Torii(p, 1132f, 677f, Ui.Hex("#3c1428"));          // on the open ridge, clear of the tree and of the map

            SakuraTree.Build(p);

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
}
