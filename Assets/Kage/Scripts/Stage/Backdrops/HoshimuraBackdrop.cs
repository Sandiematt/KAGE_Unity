using System.Collections.Generic;
using UnityEngine;
using static Kage.Silhouettes;

namespace Kage
{
    /// <summary>
    /// Hoshimura, the ruined village of the Prologue (SAN-138; screenplay: "Gray and purple ash falls like snow over broken wooden houses").
    /// A pale grey dawn with a weak sun low in the haze; two ranges of mountains going blue-grey with distance; a burned treeline; collapsed
    /// wooden houses along a dirt road, the first of them the house where the clues lie (a doorway with a faint violet light, the broken
    /// recording's); a trail of violet ash on the road leading right, toward the outer gates; charred tufts passing in front; and violet-grey
    /// ash falling over everything. Palette: grey dawn and violet (the Echo's colour), with the light coming from the left.
    /// </summary>
    public sealed class HoshimuraBackdrop : ILocationPainter
    {
        public static readonly HoshimuraBackdrop Instance = new();

        public string Name => "Hoshimura";

        /// <summary>Where the house of the clues stands on the Prologue road (metres): its left wall and its width. The clues sit in its span (SAN-137).</summary>
        public const float ClueHouseX = 4.2f, ClueHouseW = 4.4f;

        static readonly Color SkyTop = KMath.Hex("#3C3949"), SkyHigh = KMath.Hex("#565264"), SkyMid = KMath.Hex("#7E7887"),
            SkyLow = KMath.Hex("#ABA3A9"), Horizon = KMath.Hex("#CFC5BD"), Haze = KMath.Hex("#D8CFC6"),
            Sun = KMath.Hex("#EFE6D9"), Cloud = KMath.Hex("#9A93A0"),
            RangeFar = KMath.Hex("#B7ADBE"), RangeNear = KMath.Hex("#9D93AC"),
            Trees = KMath.Hex("#746A82"), TreeHill = KMath.Hex("#93879D"),
            Wall = KMath.Hex("#A29AA9"), Roof = KMath.Hex("#524C67"), Beam = KMath.Hex("#766479"), Lit = KMath.Hex("#CBC0AB"),
            Earth = KMath.Hex("#3A353D"), EarthTop = KMath.Hex("#927F86"), Rut = KMath.Hex("#2E2A31"), AshPatch = KMath.Hex("#A59EAA"),
            Trail = KMath.Hex("#8E74B8"), Echo = KMath.Hex("#9A7AD0"),
            Front = KMath.Hex("#1E1B22"), AshA = KMath.Hex("#BDB6C2"), AshB = KMath.Hex("#A088C8");

        public void Paint(BackdropCanvas c)
        {
            // ---- sky: a grey dawn, palest at the horizon ----
            c.Sky(new[] { -6f, -0.4f, 0.8f, 2.0f, 3.4f, 5.2f, 14f }, new[] { Haze, Horizon, SkyLow, SkyMid, SkyHigh, SkyTop, SkyTop });

            // ---- far weather: a weak sun in the haze, long thin cloud bands ----
            const BackdropLayer FW = BackdropLayer.FarWeather;
            c.Glow(FW, "SunHaze", new Vector2(-2.4f, 2.6f), 2.6f, Sun.WithA(0.32f), 1.4f, 1f);
            c.Poly(FW, "Sun", Ellipse(new Vector2(-2.4f, 2.6f), 0.5f, 0.5f, 40), Sun.WithA(0.75f), 1);
            var clouds = new List<(Vector2[], Color)>();
            for (int i = 0; i < 9; i++)
            {
                float cx = Mathf.Lerp(-16f, 16f, c.H(10 + i)), cy = 2.0f + c.H(20 + i) * 2.4f, w = 2.2f + c.H(30 + i) * 3.2f;
                clouds.Add((CloudBank(new Vector2(cx, cy), w, 0.21f + 0.12f * c.H(40 + i), i + 8), Cloud.WithA(0.55f)));
            }
            c.Multi(FW, "Clouds", clouds, 2);

            // ---- far: two mountain ranges, paler with distance ----
            const BackdropLayer F = BackdropLayer.Far;
            c.Poly(F, "RangeFar", Range(c.From(F), c.To(F), 0.65f, 1.45f, 0.7f, 11 + c.Seed % 17), RangeFar);
            c.Poly(F, "RangeNear", Range(c.From(F), c.To(F), 0.15f, 0.62f, 0.9f, 29 + c.Seed % 13, -3f, 1.3f), RangeNear, 1);
            c.Band(F, "Mist", c.From(F), c.To(F), -0.2f, 0.9f, Haze.WithA(0.7f), Haze.WithA(0f), 2);

            // ---- mid: a low hill and a burned treeline, with the stumps of houses further off ----
            const BackdropLayer M = BackdropLayer.Mid;
            c.Poly(M, "Hill", Range(c.From(M), c.To(M), -0.1f, 0.22f, 0.7f, 41, -3f, 1.1f), TreeHill);
            var trees = new List<(Vector2[], Color)>();
            int n = 0;
            for (float x = c.From(M); x < c.To(M); x += 0.9f + c.H(100 + n) * 1.3f, n++)
            {
                if (c.H(150 + n) < 0.22f) continue;            // gaps where the fire took everything
                float h = 1.3f + c.H(200 + n) * 1.9f;
                DeadTree(trees, new Vector2(x, 0.1f + c.H(250 + n) * 0.15f), h, Trees, c.H(300 + n), c.H(350 + n), c.H(400 + n));
            }
            for (float x = c.From(M) + 3f; x < c.To(M); x += 7f + c.H(500 + n) * 4f, n++)
            {
                // distant roofless houses: a wall and a slanted beam
                float w = 1.2f + c.H(520 + n) * 0.8f;
                trees.Add((new[] { new Vector2(x, 0f), new Vector2(x + w, 0f), new Vector2(x + w, 0.5f), new Vector2(x + w * 0.6f, 0.75f), new Vector2(x + 0.2f, 0.62f), new Vector2(x, 0.68f) }, Trees));
                trees.Add((Line(new Vector2(x + 0.1f, 0.6f), new Vector2(x + w + 0.4f, 0.05f), 0.06f), Trees));
            }
            // The mill stands on the far bank beside the Hollow encounters.
            float millX = (c.SpanEnd - 8f) * (1f - BackdropCanvas.FactorOf(M));
            BurnedMill(c, trees, millX);
            c.Ink(M, "Treeline", trees, 1);
            c.Band(M, "GroundMist", c.From(M), c.To(M), -0.1f, 0.55f, Haze.WithA(0.45f), Haze.WithA(0f), 2);

            // ---- floor: the dirt road, its ruts, pale patches of ash ----
            const BackdropLayer FL = BackdropLayer.Floor;
            float x0 = c.SpanStart - 25f, x1 = c.SpanEnd + 25f;
            c.Band(FL, "Earth", x0, x1, -9f, 0f, Earth, EarthTop);
            var marks = new List<(Vector2[], Color)> { (Rect(x0, -0.02f, x1, 0.02f), Lit) };
            for (int i = 0; i < 3; i++)
            {
                float y = -0.22f - i * 0.3f;
                for (float x = x0 + i; x < x1; x += 3.1f)
                {
                    float length = 0.8f + 2f * c.H(1450 + (int)(x - x0) + i * 100);
                    marks.Add((new Vector2[] { new(x, y), new(x + length * 0.4f, y + 0.025f),
                        new(x + length, y + 0.014f), new(x + length * 0.55f, y - 0.018f) }, Rut.WithA(0.5f)));
                }
            }
            n = 0;
            for (float x = x0; x < x1; x += 1.1f + c.H(600 + n) * 2.2f, n++)
                marks.Add((Ellipse(new Vector2(x, -0.12f - c.H(650 + n) * 0.6f), 0.25f + c.H(700 + n) * 0.6f, 0.04f + c.H(750 + n) * 0.03f, 14), AshPatch.WithA(0.35f)));
            c.Multi(FL, "Road", marks, 1);

            // ---- near: the collapsed houses along the road, the house of the clues first ----
            const BackdropLayer N = BackdropLayer.Near;
            var houses = new List<(Vector2[], Color)>();
            CollapsedHouse(houses, ClueHouseX, ClueHouseW, 2.4f, Wall, Roof, Beam, Lit, 0.2f, 0.35f);
            n = 0;
            for (float x = ClueHouseX + ClueHouseW + 4.5f; x < c.SpanEnd + 8f; x += 7.5f + c.H(800 + n) * 5f, n++)
            {
                float w = 2.6f + c.H(820 + n) * 2.2f, h = 1.6f + c.H(840 + n) * 1.1f;
                CollapsedHouse(houses, x, w, h, Wall, Roof, Beam, Lit, c.H(860 + n), c.H(880 + n));
            }
            for (float x = c.SpanStart - 9f; x < ClueHouseX - 2.5f; x += 4f)
                CollapsedHouse(houses, x, 2.4f, 1.5f, Wall, Roof, Beam, Lit, c.H(900 + (int)x * 3 + 40), 0.7f);
            // broken fence posts between them
            for (float x = c.SpanStart - 8f; x < c.SpanEnd + 8f; x += 2.6f + c.H(950 + n++) * 2f)
            {
                float h = 0.35f + c.H(970 + n) * 0.45f;
                houses.Add((new[] { new Vector2(x, 0f), new Vector2(x + 0.08f, 0f), new Vector2(x + 0.08f, h), new Vector2(x + 0.03f, h + 0.08f), new Vector2(x, h - 0.02f) }, Beam));
            }
            c.Ink(N, "Houses", houses);
            // the broken recording's faint violet light in the clue house's doorway
            float door = ClueHouseX + ClueHouseW * (0.25f + 0.3f * 0.2f) + 0.27f;
            c.Glow(N, "ClueLight", new Vector2(door, 0.5f), 0.7f, Echo.WithA(0.42f), 0.8f, 1.2f, 2);
            c.Poly(N, "ClueBlink", Ellipse(new Vector2(door, 0.42f), 0.035f, 0.035f, 10), Echo, 3);

            // the trail of violet ash on the road, thickening toward the right: the way to the outer gates
            var trail = new List<(Vector2[], Color)>();
            n = 0;
            for (float x = ClueHouseX; x < c.SpanEnd + 6f; x += 0.35f + c.H(1000 + n) * 0.5f, n++)
            {
                float k = Mathf.InverseLerp(ClueHouseX, c.SpanEnd, x);
                trail.Add((Ellipse(new Vector2(x, -0.06f - c.H(1050 + n) * 0.12f), 0.05f + 0.07f * c.H(1100 + n), 0.015f + 0.01f * c.H(1150 + n), 8), Trail.WithA(0.25f + 0.4f * k)));
            }
            c.Multi(N, "AshTrail", trail, 4);

            // ---- foreground: charred tufts and splinters passing in front, low at the bottom of the screen ----
            const BackdropLayer FG = BackdropLayer.Foreground;
            var front = new List<(Vector2[], Color)>();
            n = 0;
            for (float x = c.From(FG) - 4f; x < c.To(FG) + 8f; x += 10.5f + c.H(1200 + n) * 4f, n++)
            {
                // low clumps along the bottom edge: their tops stay under the fighters' feet (y = 0), so they frame the road, never hide it
                front.Add((Tufts(x, x + 2.6f + c.H(1250 + n) * 1.6f, -0.62f, 0.34f, 7 + n, 0.12f), Front));
                front.Add((Line(new Vector2(x + 0.8f, -0.66f), new Vector2(x + 1.9f, -0.34f), 0.06f), Front));
            }
            c.Multi(FG, "Debris", front);

            // ---- particles: ash falling like snow, violet among the grey ----
            WeatherFx.Ash(c.Layer(BackdropLayer.Particles), 140, AshA.WithA(0.85f), AshB.WithA(0.8f), BackdropCanvas.OrderOf(BackdropLayer.Particles), c.Seed);
        }

        static void BurnedMill(BackdropCanvas c, List<(Vector2[], Color)> shapes, float x)
        {
            var timber = Color.Lerp(Beam, Trees, 0.5f);
            shapes.Add((Rect(x - 3.3f, 0f, x - 1.5f, 1.7f), TreeHill));
            shapes.Add((new Vector2[] { new(x - 3.7f, 1.62f), new(x - 2.5f, 2.48f), new(x - 1.85f, 2.12f),
                new(x - 2.03f, 2.04f), new(x - 2.5f, 2.26f), new(x - 3.34f, 1.65f) }, timber));
            shapes.Add((Line(new(x - 2.5f, 2.37f), new(x - 1.05f, 1.54f), 0.08f), timber));
            var axle = new Vector2(x - 0.35f, 1.37f);
            var wheel = new List<(Vector2[], Color)>();
            const int spokes = 14;
            for (int i = 0; i < spokes; i++)
            {
                float angle = i * (2f * Mathf.PI / spokes);
                float next = (i + 1) * (2f * Mathf.PI / spokes);
                var rim = axle + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 1.36f;
                var end = axle + new Vector2(Mathf.Cos(next), Mathf.Sin(next)) * 1.36f;
                if (i != 3 && i != 4)
                {
                    var offset = new Vector2(-0.19f, 0.065f);
                    wheel.Add((Line(rim + offset, end + offset, 0.09f), TreeHill));
                    wheel.Add((Line(rim, end, 0.105f), timber));
                    // Broad scoop boards between the two rims catch the ash.
                    var paddle = (rim - axle).normalized * 0.19f;
                    wheel.Add((new[] { rim - paddle, rim + offset - paddle, rim + offset + paddle * 0.5f,
                        rim + paddle * 0.5f }, Color.Lerp(Beam, Lit, 0.32f)));
                }
                if (i % 2 == 0) wheel.Add((Line(axle, rim, 0.075f), timber));
            }
            var movingRim = c.Ink(BackdropLayer.Mid, "Broken mill wheel", wheel, 2);
            SceneryMotion.Hinge(movingRim.transform, axle, 6.5f, 6.3f, 0.9f);
            shapes.Add((Line(axle, axle + new Vector2(-0.55f, -1.37f), 0.14f), timber));
            shapes.Add((Ellipse(axle, 0.17f, 0.17f), Beam));
        }
    }

    /// <summary>
    /// The neutral look of a location whose own look isn't built yet (SAN-138): a slate dusk, one far range, a plain ground. Never the old
    /// rooftops: it only says "somewhere in Yomi" until B3–B7 paint the real place.
    /// </summary>
    public sealed class FallbackBackdrop : ILocationPainter
    {
        public string Name => "Fallback";

        static readonly Color SkyTop = KMath.Hex("#1E2128"), SkyMid = KMath.Hex("#353A44"), SkyLow = KMath.Hex("#4E545E"),
            Range = KMath.Hex("#3A3F48"), Ground = KMath.Hex("#1F2227"), GroundTop = KMath.Hex("#3A3E45"), Edge = KMath.Hex("#5A606A");

        public void Paint(BackdropCanvas c)
        {
            c.Sky(new[] { -6f, -0.4f, 1.2f, 3.6f, 14f }, new[] { SkyLow, SkyLow, SkyMid, SkyTop, SkyTop });
            c.Poly(BackdropLayer.Far, "Range", Silhouettes.Range(c.From(BackdropLayer.Far), c.To(BackdropLayer.Far), 0.2f, 0.7f, 1.2f, 5), Range);
            float x0 = c.SpanStart - 25f, x1 = c.SpanEnd + 25f;
            c.Band(BackdropLayer.Floor, "Ground", x0, x1, -9f, 0f, Ground, GroundTop);
            c.Poly(BackdropLayer.Floor, "Edge", Silhouettes.Rect(x0, -0.02f, x1, 0.02f), Edge, 1);
        }
    }
}
