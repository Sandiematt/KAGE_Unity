using System.Collections.Generic;
using UnityEngine;
using static Kage.Silhouettes;

namespace Kage
{
    /// <summary>
    /// Takashi's training yard in Hoshimura as the brothers remember it (SAN-158, the Interlude spar; JS 50-world.js env <c>yard</c>): a low
    /// dusk sun in a brown-amber sky, two ranges of hills, the dojo's long roof over a veranda with warm-lit shoji behind a wooden fence, a pine
    /// at the left, a striking post (makiwara) and a rack of practice swords nearer the fighters, packed warm earth, a few leaves drifting.
    /// It is a memory, so the whole place is painted in a drained, warm sepia (the JS memory filter's palette) and a warm haze lies over the
    /// ground; <see cref="StageWorld"/> drains the colour of the fighters too while the spar plays (its memory tint).
    /// </summary>
    public sealed class TrainingYardBackdrop : ILocationPainter
    {
        public static readonly TrainingYardBackdrop Instance = new();

        public string Name => "Training Yard";

        static readonly Color SkyTop = KMath.Hex("#2E231D"), SkyHigh = KMath.Hex("#5A4232"), SkyMid = KMath.Hex("#8A6646"),
            SkyLow = KMath.Hex("#B08660"), Horizon = KMath.Hex("#C9A47E"), Sun = KMath.Hex("#F2DDB8"), SunHaze = KMath.Hex("#E8C79A"),
            Cloud = KMath.Hex("#C8A882"), RangeFar = KMath.Hex("#7A604C"), RangeNear = KMath.Hex("#5C4636"),
            Roof = KMath.Hex("#2C2119"), Wall = KMath.Hex("#3A2C21"), Shoji = KMath.Hex("#E2C493"), Frame = KMath.Hex("#2A2018"),
            Veranda = KMath.Hex("#241B14"), FenceWood = KMath.Hex("#3B2D21"), Pine = KMath.Hex("#2B2219"),
            Post = KMath.Hex("#2A2019"), Straw = KMath.Hex("#8C6E4A"), Rack = KMath.Hex("#2E2319"), Bokken = KMath.Hex("#A9875F"),
            Earth = KMath.Hex("#2A2017"), EarthTop = KMath.Hex("#5C4430"), Lit = KMath.Hex("#D8BC94"), Rake = KMath.Hex("#4A3828"),
            Haze = KMath.Hex("#B88A5C"), Front = KMath.Hex("#33251A"), LeafA = KMath.Hex("#B07A48"), LeafB = KMath.Hex("#7A5232");

        public void Paint(BackdropCanvas c)
        {
            // ---- sky: a warm dusk, brightest at the horizon ----
            c.Sky(new[] { -6f, -0.4f, 0.8f, 2.0f, 3.4f, 5.2f, 14f }, new[] { Horizon, Horizon, SkyLow, SkyMid, SkyHigh, SkyTop, SkyTop });

            // ---- far weather: the low sun the boys trained under, long thin clouds ----
            const BackdropLayer FW = BackdropLayer.FarWeather;
            c.Glow(FW, "SunHaze", new Vector2(3.2f, 1.7f), 2.8f, SunHaze.WithA(0.45f), 1.4f, 1f);
            c.Poly(FW, "Sun", Ellipse(new Vector2(3.2f, 1.7f), 0.42f, 0.42f, 40), Sun.WithA(0.9f), 1);
            var clouds = new List<(Vector2[], Color)>();
            for (int i = 0; i < 7; i++)
            {
                float cx = Mathf.Lerp(-16f, 16f, c.H(10 + i)), cy = 2.2f + c.H(20 + i) * 2.2f, w = 2.4f + c.H(30 + i) * 3f;
                clouds.Add((CloudBank(new Vector2(cx, cy), w, 0.12f + 0.08f * c.H(40 + i), i + 5), Cloud.WithA(0.32f)));
            }
            c.Multi(FW, "Clouds", clouds, 2);

            // ---- far: two ranges of hills, softened by the haze ----
            const BackdropLayer F = BackdropLayer.Far;
            c.Poly(F, "RangeFar", Range(c.From(F), c.To(F), 0.45f, 0.9f, 0.8f, 19 + c.Seed % 11), RangeFar);
            c.Poly(F, "RangeNear", Range(c.From(F), c.To(F), 0.1f, 0.45f, 0.9f, 37 + c.Seed % 7, -3f, 1.2f), RangeNear, 1);
            c.Band(F, "Mist", c.From(F), c.To(F), -0.2f, 0.9f, Haze.WithA(0.55f), Haze.WithA(0f), 2);

            // ---- mid: the dojo, its fence and the pine ----
            const BackdropLayer M = BackdropLayer.Mid;
            var mid = new List<(Vector2[], Color)>();
            float dx = -4.6f, dw = 9.2f;
            Dojo(mid, dx, dw);
            Fence(mid, c.From(M), c.To(M), c);
            PineTree(mid, new Vector2(dx - 3.4f, 0f));
            for (float x = dx + dw + 6f; x < c.To(M); x += 11f) PineTree(mid, new Vector2(x, 0f), 0.8f);
            for (float x = dx - 12f; x > c.From(M); x -= 11f) PineTree(mid, new Vector2(x, 0f), 0.85f);
            c.Ink(M, "Dojo", mid, 1);
            // the shoji lit warm from inside: one glow behind the paper
            c.Glow(M, "DojoLight", new Vector2(dx + dw * 0.5f, 1.25f), 3.2f, Shoji.WithA(0.22f), 1.6f, 0.45f, 2);
            c.Band(M, "GroundMist", c.From(M), c.To(M), -0.1f, 0.6f, Haze.WithA(0.4f), Haze.WithA(0f), 3);

            // ---- floor: packed warm earth, a pale edge, rake lines ----
            const BackdropLayer FL = BackdropLayer.Floor;
            float x0 = c.SpanStart - 25f, x1 = c.SpanEnd + 25f;
            c.Band(FL, "Earth", x0, x1, -9f, 0f, Earth, EarthTop);
            var marks = new List<(Vector2[], Color)> { (Rect(x0, -0.02f, x1, 0.02f), Lit.WithA(0.55f)) };
            for (int i = 0; i < 4; i++)
            {
                float y = -0.18f - i * 0.24f;
                for (float x = x0 + i * 0.7f; x < x1; x += 2.3f)
                {
                    float length = 0.9f + 1.2f * c.H(1450 + (int)(x - x0) + i * 100);
                    marks.Add((Line(new Vector2(x, y), new Vector2(x + length, y + 0.01f), 0.018f), Rake.WithA(0.55f)));
                }
            }
            c.Multi(FL, "Rake", marks, 1);

            // ---- near: the striking post and the rack of practice swords, at the yard's edges; a warm haze on the ground ----
            const BackdropLayer N = BackdropLayer.Near;
            var near = new List<(Vector2[], Color)>();
            for (float x = c.SpanStart - 1.5f; x < c.SpanEnd + 2f; x += 16f) Makiwara(near, x);
            for (float x = c.SpanStart + 13.5f; x < c.SpanEnd + 2f; x += 16f) SwordRack(near, x);
            c.Ink(N, "YardProps", near);
            c.Band(N, "GroundHaze", x0, x1, 0f, 0.9f, Haze.WithA(0.22f), Haze.WithA(0f), 4);

            // ---- foreground: low grass tufts at the yard's edge, under the fighters' feet ----
            const BackdropLayer FG = BackdropLayer.Foreground;
            var front = new List<(Vector2[], Color)>();
            int n = 0;
            for (float x = c.From(FG) - 4f; x < c.To(FG) + 8f; x += 9.5f + c.H(1200 + n) * 4f, n++)
                front.Add((Tufts(x, x + 2.2f + c.H(1250 + n) * 1.4f, -0.72f, 0.28f, 5 + n, 0.12f), Front));
            c.Multi(FG, "Grass", front);

            // ---- particles: a few leaves drifting across the yard ----
            WeatherFx.Paper(c.Layer(BackdropLayer.Particles), 22, LeafA.WithA(0.75f), LeafB.WithA(0.75f), BackdropCanvas.OrderOf(BackdropLayer.Particles), c.Seed);
        }

        /// <summary>The dojo: a long hipped roof over a raised veranda, sliding doors lit warm from inside (JS yard mid layer).</summary>
        static void Dojo(List<(Vector2[], Color)> into, float x, float w)
        {
            const float floorY = 0.55f, wallTop = 1.75f, eave = 1.95f, ridge = 2.55f;
            // the wall under the eaves
            into.Add((Rect(x, floorY, x + w, wallTop + 0.1f), Wall));
            // the shoji: eight panels of lit paper with their frames
            int panels = 8;
            float pw = (w - 0.4f) / panels;
            for (int i = 0; i < panels; i++)
            {
                float px = x + 0.2f + i * pw;
                into.Add((Rect(px + 0.04f, floorY + 0.12f, px + pw - 0.04f, wallTop - 0.08f), Shoji.WithA(0.7f)));
                into.Add((Rect(px + pw * 0.5f - 0.012f, floorY + 0.12f, px + pw * 0.5f + 0.012f, wallTop - 0.08f), Frame));
                into.Add((Rect(px + 0.04f, (floorY + wallTop) * 0.5f, px + pw - 0.04f, (floorY + wallTop) * 0.5f + 0.02f), Frame));
            }
            // the roof: a long curve swept up at the ends
            var roof = new List<Vector2>();
            for (int i = 0; i <= 16; i++)
            {
                float u = i / 16f, sx = Mathf.Lerp(x - 1f, x + w + 1f, u);
                roof.Add(new Vector2(sx, eave + 0.18f * (2f * Mathf.Abs(u - 0.5f)) * (2f * Mathf.Abs(u - 0.5f))));
            }
            roof.Add(new Vector2(x + w - 0.6f, ridge));
            roof.Add(new Vector2(x + 0.6f, ridge));
            into.Add((roof.ToArray(), Roof));
            into.Add((Rect(x - 0.7f, eave - 0.08f, x + w + 0.7f, eave + 0.02f), Veranda));
            // the veranda (engawa) and its posts
            into.Add((Rect(x - 0.35f, floorY - 0.08f, x + w + 0.35f, floorY + 0.04f), Veranda));
            for (int i = 0; i <= 4; i++)
            {
                float px = Mathf.Lerp(x - 0.25f, x + w + 0.15f, i / 4f);
                into.Add((Rect(px, 0f, px + 0.1f, eave), Veranda));
            }
            into.Add((Rect(x - 0.35f, 0f, x + w + 0.35f, floorY - 0.08f), Wall));
        }

        /// <summary>The wooden fence along the back of the yard: two rails and a row of boards.</summary>
        static void Fence(List<(Vector2[], Color)> into, float from, float to, BackdropCanvas c)
        {
            into.Add((Rect(from, 0.62f, to, 0.7f), FenceWood));
            into.Add((Rect(from, 0.28f, to, 0.34f), FenceWood));
            int n = 0;
            for (float x = from; x < to; x += 0.34f, n++)
                into.Add((Rect(x, 0f, x + 0.12f, 0.82f + 0.06f * c.H(2000 + n)), FenceWood));
        }

        /// <summary>A pine: a dark trunk and five flat tiers of needles, alternating sides.</summary>
        static void PineTree(List<(Vector2[], Color)> into, Vector2 at, float s = 1f)
        {
            into.Add((Rect(at.x - 0.09f * s, at.y, at.x + 0.09f * s, at.y + 3.1f * s), Pine));
            for (int k = 0; k < 5; k++)
            {
                float y = at.y + (3.3f - k * 0.55f) * s, w = (0.7f + k * 0.26f) * s;
                into.Add((Ellipse(new Vector2(at.x + (k % 2 == 1 ? 0.3f : -0.2f) * s, y), w, 0.26f * s, 18), Pine));
            }
        }

        /// <summary>A striking post (makiwara): a post with a straw-wrapped pad near the top.</summary>
        static void Makiwara(List<(Vector2[], Color)> into, float x)
        {
            into.Add((Rect(x - 0.07f, 0f, x + 0.07f, 1.45f), Post));
            into.Add((Rect(x - 0.09f, 1.0f, x + 0.09f, 1.3f), Straw));
            for (int i = 0; i < 4; i++) into.Add((Rect(x - 0.09f, 1.03f + i * 0.075f, x + 0.09f, 1.045f + i * 0.075f), Post));
        }

        /// <summary>A rack of four practice swords leaning in a frame.</summary>
        static void SwordRack(List<(Vector2[], Color)> into, float x)
        {
            into.Add((Rect(x, 0f, x + 0.07f, 1.0f), Rack));
            into.Add((Rect(x + 1.2f, 0f, x + 1.27f, 1.0f), Rack));
            into.Add((Rect(x - 0.06f, 0.78f, x + 1.33f, 0.84f), Rack));
            into.Add((Rect(x - 0.06f, 0.2f, x + 1.33f, 0.26f), Rack));
            for (int i = 0; i < 4; i++)
                into.Add((Line(new Vector2(x + 0.18f + i * 0.28f, 0.08f), new Vector2(x + 0.26f + i * 0.28f, 1.15f), 0.045f), Bokken));
        }
    }
}
