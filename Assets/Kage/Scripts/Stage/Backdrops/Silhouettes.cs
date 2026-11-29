using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>Flat silhouette shapes the location painters build from (SAN-138), in the bible's flat style: clean edges, no gradients inside a shape.</summary>
    public static class Silhouettes
    {
        public static Vector2[] Rect(float x0, float y0, float x1, float y1) => new[] { new Vector2(x0, y0), new Vector2(x1, y0), new Vector2(x1, y1), new Vector2(x0, y1) };

        public static Vector2[] Ellipse(Vector2 c, float rx, float ry, int seg = 16)
        {
            var p = new Vector2[seg];
            for (int i = 0; i < seg; i++) { float a = i * Mathf.PI * 2f / seg; p[i] = c + new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry); }
            return p;
        }

        /// <summary>A wind-stretched cloud with a level base and an uneven bank of vapour above it.</summary>
        public static Vector2[] CloudBank(Vector2 center, float halfWidth, float height, int seed)
        {
            const int steps = 24;
            var points = new List<Vector2>(steps * 2);
            for (int i = 0; i <= steps; i++)
            {
                float u = i / (float)steps;
                float envelope = Mathf.Sin(u * Mathf.PI);
                float billow = Mathf.PerlinNoise(seed + u * 5f, 0.7f) + 0.45f * Mathf.PerlinNoise(u * 13f, seed);
                points.Add(center + new Vector2((2f * u - 1f) * halfWidth, height * envelope * (0.15f + billow)));
            }
            for (int i = steps - 1; i > 0; i--)
            {
                float u = i / (float)steps;
                float baseDepth = 0.15f + 0.3f * Mathf.PerlinNoise(seed, u * 6f);
                points.Add(center + new Vector2((2f * u - 1f) * halfWidth, -height * Mathf.Sin(u * Mathf.PI) * baseDepth));
            }
            return points.ToArray();
        }

        /// <summary>A bar from a to b, <paramref name="w"/> thick.</summary>
        public static Vector2[] Line(Vector2 a, Vector2 b, float w)
        {
            Vector2 n = Vector2.Perpendicular((b - a).normalized) * (w * 0.5f);
            return new[] { a + n, b + n, b - n, a - n };
        }

        /// <summary>A mountain or hill range from x0 to x1: Perlin peaks over <paramref name="baseY"/>, down to <paramref name="floorY"/>.</summary>
        public static Vector2[] Range(float x0, float x1, float baseY, float amp, float step, int seed, float floorY = -3f, float sharp = 1.6f)
        {
            var pts = new List<Vector2> { new(x0, floorY) };
            for (float x = x0; x <= x1 + step; x += step)
            {
                float n = Mathf.PerlinNoise(x * 0.16f + seed, seed * 0.37f);
                float peak = Mathf.Pow(n, sharp) * amp * 2.2f + Mathf.PerlinNoise(x * 0.9f, seed) * amp * 0.22f;
                pts.Add(new Vector2(x, baseY + peak));
            }
            pts.Add(new Vector2(x1 + step, floorY));
            return pts.ToArray();
        }

        /// <summary>A ragged clump of grass or debris from x0 to x1 standing <paramref name="h"/> high at <paramref name="y"/>, its base <paramref name="depth"/> below.</summary>
        public static Vector2[] Tufts(float x0, float x1, float y, float h, int seed, float depth = 9f)
        {
            var pts = new List<Vector2> { new(x0, y - depth) };
            int n = Mathf.Max(2, Mathf.CeilToInt((x1 - x0) / 0.2f));
            for (int i = 0; i <= n; i++)
            {
                float x = Mathf.Lerp(x0, x1, i / (float)n);
                float taper = Mathf.Sin(Mathf.PI * i / n);
                pts.Add(new Vector2(x, y + (i % 2 == 0 ? 0.25f : 1f) * h * taper * (0.4f + 0.9f * Mathf.PerlinNoise(x * 1.7f, seed))));
            }
            if (depth >= 9f) { pts.Add(new Vector2(x1, y - depth)); return pts.ToArray(); }
            // a shallow clump: its underside rounds back as a mound, so no hard straight edge shows at the bottom of a wide view
            pts.RemoveAt(0);
            for (int i = n; i >= 0; i--)
            {
                float x = Mathf.Lerp(x0, x1, i / (float)n);
                pts.Add(new Vector2(x, y - depth * Mathf.Sin(Mathf.PI * i / n) - 0.02f));
            }
            return pts.ToArray();
        }

        /// <summary>
        /// A dead, burned tree at <paramref name="at"/>: a leaning trunk and a few bare, broken branches, all one colour, as polygons added to
        /// <paramref name="into"/>.
        /// </summary>
        public static void DeadTree(List<(Vector2[], Color)> into, Vector2 at, float height, Color c, float h0, float h1, float h2)
        {
            float lean = (h0 - 0.5f) * 0.35f;
            Vector2 top = at + new Vector2(lean, height);
            into.Add((new[] { at + new Vector2(-0.09f, 0f), at + new Vector2(0.09f, 0f), top + new Vector2(0.025f, 0f), top + new Vector2(-0.025f, -0.04f) }, c));
            for (int i = 0; i < 4; i++)
            {
                float u = 0.4f + i * 0.15f;
                Vector2 from = Vector2.Lerp(at, top, u);
                float side = (i % 2 == 0 ? 1f : -1f) * (h1 > 0.5f ? 1f : -1f);
                float len = height * (0.28f - i * 0.04f) * (0.7f + 0.6f * h2);
                Vector2 to = from + new Vector2(side * len, len * (0.55f + 0.2f * i));
                into.Add((Line(from, to, 0.05f - i * 0.008f), c));
                if (i < 2) into.Add((Line(Vector2.Lerp(from, to, 0.6f), Vector2.Lerp(from, to, 0.6f) + new Vector2(side * len * 0.3f, len * 0.35f), 0.025f), c));
            }
        }

        /// <summary>
        /// A collapsed wooden house at <paramref name="x"/>: a back wall with a broken top, the stumps of two posts, half a roof fallen at a slant
        /// with its eave on the ground, and a loose beam. <paramref name="wall"/>, <paramref name="roof"/>, <paramref name="beam"/> and the lit
        /// edge <paramref name="lit"/> are its four flat tones. Polygons go into <paramref name="into"/>, back to front.
        /// </summary>
        public static void CollapsedHouse(List<(Vector2[], Color)> into, float x, float w, float h, Color wall, Color roof, Color beam, Color lit, float r0, float r1)
        {
            // back wall, its top broken into a jagged line
            var wallPts = new List<Vector2> { new(x, 0f), new(x + w, 0f) };
            int n = 7;
            for (int i = n; i >= 0; i--)
            {
                float u = i / (float)n;
                float jag = (i % 2 == 0 ? 0f : 0.18f) + Mathf.PerlinNoise(u * 3f + r0 * 10f, r1 * 5f) * 0.45f;
                float collapse = Mathf.Lerp(1f, 0.45f, Mathf.SmoothStep(0f, 1f, u * (0.6f + r1)));
                wallPts.Add(new Vector2(x + u * w, h * collapse - jag));
            }
            // The return wall and the exposed rafters give the ruin depth on the flat stage.
            var depth = new Vector2(-0.48f, 0.21f);
            var jamb = new Vector2(x, 0f);
            into.Add((new[] { jamb, jamb + depth, jamb + depth + Vector2.up * (h * 0.91f),
                jamb + Vector2.up * h }, Color.Lerp(wall, roof, 0.6f)));
            into.Add((wallPts.ToArray(), wall));
            for (int course = 0; course < 4; course++)
            {
                float py = 0.12f + course * h * 0.085f;
                into.Add((Line(new(x, py), new(x + w * 0.90f, py - 0.035f), 0.018f), beam));
            }
            // wall planks: thin vertical seams
            for (float px = x + 0.25f; px < x + w - 0.1f; px += 0.32f) into.Add((Rect(px, 0.05f, px + 0.025f, h * 0.42f), Color.Lerp(wall, beam, 0.5f)));
            // a dark window or doorway hole
            float dx = x + w * (0.25f + 0.3f * r0);
            into.Add((Rect(dx, 0f, dx + 0.55f, h * 0.55f), Color.Lerp(wall, Color.black, 0.45f)));
            float window = x + w * 0.70f;
            into.Add((Rect(window, h * 0.16f, window + 0.42f, h * 0.42f), roof));
            for (int k = 0; k < 3; k++)
                into.Add((Line(new(window + k * 0.15f, h * 0.17f), new(window + k * 0.15f + 0.025f, h * 0.39f), 0.025f), beam));
            // posts: one standing, one snapped
            into.Add((Rect(x - 0.06f, 0f, x + 0.1f, h * 1.05f), beam));
            into.Add((new[] { new Vector2(x + w - 0.1f, 0f), new Vector2(x + w + 0.06f, 0f), new Vector2(x + w + 0.06f, h * 0.55f), new Vector2(x + w - 0.04f, h * 0.68f), new Vector2(x + w - 0.1f, h * 0.6f) }, beam));
            // half the roof, fallen at a slant: ridge high on one post, eave on the ground beyond the house
            Vector2 ridge = new(x + 0.05f, h * 1.05f), eave = new(x + w * (0.75f + 0.25f * r1), 0.02f);
            Vector2 d = (eave - ridge).normalized, nrm = Vector2.Perpendicular(d) * 0.16f;
            var back = new Vector2(-0.52f, 0.23f);
            for (int k = 0; k < 9; k++)
            {
                Vector2 a = Vector2.Lerp(ridge, eave, k / 9f), b = Vector2.Lerp(ridge, eave, (k + 0.92f) / 9f);
                if (k == 3 || k == 6) into.Add((Line(a, a + back * 1.22f, 0.065f), beam));
                else into.Add((new[] { a, a + back, b + back, b }, Color.Lerp(roof, lit, 0.22f + 0.08f * (k % 3))));
            }
            into.Add((new[] { ridge + nrm * 1.4f, eave + nrm + d * 0.35f, eave - nrm * 0.3f, ridge - nrm * 0.4f }, roof));
            for (int i = 1; i < 6; i++)
            {
                Vector2 a = Vector2.Lerp(ridge, eave, i / 6f);
                into.Add((Line(a + nrm * 1.2f, a - nrm * 0.3f, 0.02f), Color.Lerp(roof, beam, 0.6f)));
            }
            into.Add((Line(ridge + nrm * 1.4f, eave + nrm + d * 0.35f, 0.035f), lit));
            // a loose beam leaning on the wall
            into.Add((Line(new Vector2(x + w * 0.6f, 0f), new Vector2(x + w * (0.35f + 0.2f * r0), h * 0.8f), 0.09f), beam));
            into.Add((Line(new Vector2(x + w * 0.6f, 0f) + new Vector2(-0.03f, 0.03f), new Vector2(x + w * (0.35f + 0.2f * r0), h * 0.8f) + new Vector2(-0.03f, 0.03f), 0.02f), lit));
        }
    }
}
