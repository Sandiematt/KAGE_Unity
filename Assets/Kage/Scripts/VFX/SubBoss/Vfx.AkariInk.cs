using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Hard-edged ink pieces the effects of Act II share: a segment, a strap, a shard, a flat disc and the marks on the deck. They were Akari's first; what is hers alone is in
    /// <see cref="AkariShapes"/> now.
    /// </summary>
    public static class AkariInk
    {
        /// <summary>
        /// Where her floor marks lie: over the street's floor (-1250), its near props (-1150) and the backdrop particles (-1100), under both
        /// fighters (1000, 1500), so their feet always stand on top of a warning.
        /// </summary>
        public const int FloorOrder = -1040;

        /// <summary>The ink of a body: near-black wine (reads as a dark silhouette on the violet street).</summary>
        public static readonly Color Ink = KMath.Hex("#14040C");
        /// <summary>Phase I's veil: a muted plum.</summary>
        public static readonly Color Plum = KMath.Hex("#3E1236");

        /// <summary>
        /// A hard strap along <paramref name="p"/>: its half-width runs from <paramref name="w0"/> to <paramref name="w1"/> with a
        /// <paramref name="bulge"/> (× sin) in the middle; colour <paramref name="c0"/> at the root to <paramref name="c1"/> at the tip.
        /// </summary>
        public static void Strap(Ribbon rib, List<Vector2> p, float w0, float w1, float bulge, Color c0, Color c1)
        {
            int n = p.Count;
            if (n < 2 || (c0.a <= 0.003f && c1.a <= 0.003f)) return;
            rib.Break();
            for (int i = 0; i < n; i++)
            {
                float q = i / (n - 1f);
                Vector2 t = p[Mathf.Min(i + 1, n - 1)] - p[Mathf.Max(i - 1, 0)];
                t = t.sqrMagnitude > 1e-10f ? t.normalized : Vector2.right;
                Vector2 nrm = new(-t.y, t.x);
                float w = Mathf.Lerp(w0, w1, q) * (1f + bulge * Mathf.Sin(q * Mathf.PI));
                Color c = Color.Lerp(c0, c1, q);
                rib.Add(p[i] + nrm * w, p[i] - nrm * w, c, c);
            }
        }

        /// <summary>The two side contours of a <see cref="Strap"/> as thin lines (the narrow edge of an ink shape).</summary>
        public static void Outline(Ribbon rib, List<Vector2> p, float w0, float w1, float bulge, float lw, Color c0, Color c1)
        {
            int n = p.Count;
            if (n < 2 || (c0.a <= 0.003f && c1.a <= 0.003f)) return;
            for (int side = -1; side <= 1; side += 2)
            {
                rib.Break();
                for (int i = 0; i < n; i++)
                {
                    float q = i / (n - 1f);
                    Vector2 t = p[Mathf.Min(i + 1, n - 1)] - p[Mathf.Max(i - 1, 0)];
                    t = t.sqrMagnitude > 1e-10f ? t.normalized : Vector2.right;
                    Vector2 nrm = new(-t.y, t.x);
                    float w = Mathf.Lerp(w0, w1, q) * (1f + bulge * Mathf.Sin(q * Mathf.PI));
                    Vector2 e = p[i] + nrm * (w * side);
                    Color c = Color.Lerp(c0, c1, q);
                    rib.Add(e + nrm * lw, e - nrm * lw, c, c);
                }
            }
        }

        /// <summary>A hard line of constant half-width <paramref name="w"/> along <paramref name="p"/>, colour <paramref name="c0"/> to <paramref name="c1"/>.</summary>
        public static void Line(Ribbon rib, List<Vector2> p, float w, Color c0, Color c1) => Strap(rib, p, w, w, 0f, c0, c1);

        /// <summary>A straight hard segment.</summary>
        public static void Segment(Ribbon rib, Vector2 a, Vector2 b, float w, Color ca, Color cb)
        {
            Vector2 d = b - a;
            if (d.sqrMagnitude < 1e-10f || (ca.a <= 0.003f && cb.a <= 0.003f)) return;
            Vector2 n = new Vector2(-d.y, d.x).normalized * w;
            rib.Break();
            rib.Add(a + n, a - n, ca, ca);
            rib.Add(b + n, b - n, cb, cb);
            rib.Break();
        }

        /// <summary>A sharp petal shard: a lens <paramref name="len"/> long and <paramref name="wid"/> wide pointing along <paramref name="dir"/>, its tip hot.</summary>
        public static void Shard(Ribbon rib, Vector2 c, Vector2 dir, float len, float wid, Color tip, Color body, Color back)
        {
            if (len <= 0f || (tip.a <= 0.003f && body.a <= 0.003f)) return;
            Vector2 d = dir.sqrMagnitude > 1e-10f ? dir.normalized : Vector2.right;
            Vector2 n = new(-d.y, d.x);
            Vector2 a = c + d * (len * 0.6f), b = c - d * (len * 0.4f);
            Vector2 l = c + n * (wid * 0.5f) + d * (len * 0.05f), r = c - n * (wid * 0.5f) + d * (len * 0.05f);
            rib.AddTriangle(a, l, r, tip, body, body);
            rib.AddTriangle(b, r, l, back, body, body);
        }

        /// <summary>A filled flat ellipse (a shadow, a floor disc).</summary>
        public static void Disc(Ribbon rib, Vector2 c, float rx, float ry, Color centre, Color rim, int seg = 28)
        {
            if (rx <= 0f || ry <= 0f || (centre.a <= 0.003f && rim.a <= 0.003f)) return;
            for (int i = 0; i < seg; i++)
            {
                float a0 = i * Mathf.PI * 2f / seg, a1 = (i + 1) * Mathf.PI * 2f / seg;
                rib.AddTriangle(c, c + new Vector2(Mathf.Cos(a0) * rx, Mathf.Sin(a0) * ry), c + new Vector2(Mathf.Cos(a1) * rx, Mathf.Sin(a1) * ry), centre, rim, rim);
            }
        }

        /// <summary>A solid floor ring: an ellipse band <paramref name="w"/> wide (an active hazard's bound).</summary>
        public static void Ring(Ribbon rib, Vector2 c, float rx, float ry, float w, Color outer, Color inner)
        {
            if (rx <= 0f || ry <= 0f || (outer.a <= 0.003f && inner.a <= 0.003f)) return;
            const int seg = 40;
            rib.Break();
            for (int i = 0; i <= seg; i++)
            {
                float a = i * Mathf.PI * 2f / seg;
                Vector2 d = new(Mathf.Cos(a), Mathf.Sin(a));
                rib.Add(c + new Vector2(d.x * (rx + w * 0.5f), d.y * (ry + w * 0.25f)), c + new Vector2(d.x * Mathf.Max(0f, rx - w * 0.5f), d.y * Mathf.Max(0f, ry - w * 0.25f)), outer, inner);
            }
            rib.Break();
        }

        /// <summary>
        /// A dashed floor ring (a pending hazard's bound): <paramref name="dashes"/> dashes, each <paramref name="duty"/> of its slot, the pattern turned
        /// by <paramref name="phaseDeg"/>.
        /// </summary>
        public static void DashedRing(Ribbon rib, Vector2 c, float rx, float ry, float w, Color col, int dashes, float duty, float phaseDeg)
        {
            if (rx <= 0f || ry <= 0f || col.a <= 0.003f || dashes <= 0) return;
            const int per = 4;
            for (int k = 0; k < dashes; k++)
            {
                float a0 = phaseDeg + k * 360f / dashes, a1 = a0 + Mathf.Clamp01(duty) * 360f / dashes;
                rib.Break();
                for (int i = 0; i <= per; i++)
                {
                    float a = Mathf.Lerp(a0, a1, i / (float)per) * Mathf.Deg2Rad;
                    Vector2 d = new(Mathf.Cos(a), Mathf.Sin(a));
                    rib.Add(c + new Vector2(d.x * (rx + w * 0.5f), d.y * (ry + w * 0.25f)), c + new Vector2(d.x * Mathf.Max(0f, rx - w * 0.5f), d.y * Mathf.Max(0f, ry - w * 0.25f)), col, col);
                }
            }
            rib.Break();
        }

        /// <summary>A dashed straight line from <paramref name="a"/> to <paramref name="b"/> (a pending route).</summary>
        public static void DashedLine(Ribbon rib, Vector2 a, Vector2 b, float w, Color col, float dash, float gap, float offset = 0f)
        {
            Vector2 d = b - a;
            float len = d.magnitude;
            if (len < 1e-4f || col.a <= 0.003f) return;
            d /= len;
            float step = Mathf.Max(0.01f, dash + gap);
            for (float s = -Mathf.Repeat(offset, step); s < len; s += step)
            {
                float s0 = Mathf.Max(0f, s), s1 = Mathf.Min(len, s + dash);
                if (s1 > s0) Segment(rib, a + d * s0, a + d * s1, w, col, col);
            }
        }

        /// <summary>A flat strip lying on the floor (the Requiem's safe span): <paramref name="hw"/> each side of <paramref name="c"/>, <paramref name="h"/> deep.</summary>
        public static void FloorStrip(Ribbon rib, Vector2 c, float hw, float h, Color col)
        {
            if (hw <= 0f || col.a <= 0.003f) return;
            rib.Break();
            rib.Add(c + new Vector2(-hw, h * 0.5f), c + new Vector2(-hw, -h * 0.5f), col, col);
            rib.Add(c + new Vector2(hw, h * 0.5f), c + new Vector2(hw, -h * 0.5f), col, col);
            rib.Break();
        }

        /// <summary>Short brackets, [ and ], at both edges of a floor span: a post <paramref name="h"/> high and hooks <paramref name="tick"/> long.</summary>
        public static void Brackets(Ribbon rib, Vector2 c, float hw, float h, float tick, float w, Color col)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                float x = c.x + side * hw;
                Vector2 lo = new(x, c.y - h * 0.5f), hi = new(x, c.y + h * 0.5f);
                Segment(rib, lo, hi, w, col, col);
                Segment(rib, hi, hi + new Vector2(-side * tick, 0f), w, col, col);
                Segment(rib, lo, lo + new Vector2(-side * tick, 0f), w, col, col);
            }
        }

        /// <summary>
        /// The dread: darkness over the whole world round <paramref name="c"/>, clear inside <paramref name="hole"/>, deepening to
        /// <paramref name="col"/> by three times that, and flat out to 60 m (past any view), so the fighters stand in a pool of their own light.
        /// </summary>
        public static void Veil(Ribbon rib, Vector2 c, float hole, Color col)
        {
            if (col.a <= 0.003f || hole <= 0f) return;
            const int seg = 40;
            float r1 = hole * 3f, r2 = 60f;
            for (int band = 0; band < 2; band++)
            {
                float ri = band == 0 ? hole : r1, ro = band == 0 ? r1 : r2;
                Color ci = band == 0 ? col.WithA(0f) : col;
                rib.Break();
                for (int i = 0; i <= seg; i++)
                {
                    float a = i * Mathf.PI * 2f / seg;
                    Vector2 d = new(Mathf.Cos(a), Mathf.Sin(a) * 0.85f);
                    rib.Add(c + d * ro, c + d * ri, col, ci);
                }
            }
            rib.Break();
        }

        /// <summary>
        /// A higanbana (spider lily) seen face-on: six recurved strap petals and twelve long stamens curling past them, each ending in a small
        /// anther. <paramref name="open"/> 0..1 unfolds it from its heart (the petals curl as they open); the ink body goes on
        /// <paramref name="ink"/>, the narrow outline, stamens and anthers on <paramref name="edge"/>.
        /// </summary>
        public static void SpiderLily(Ribbon ink, Ribbon edge, Vector2 c, float R, float open, float spinDeg, Color body, Color rim, Color anther,
            List<Vector2> tmp)
        {
            if (open <= 0.01f || R <= 0f) return;
            float o = Mathf.Clamp01(open);
            const int petals = 6, stamens = 12, seg = 12;
            for (int k = 0; k < petals; k++)
            {
                // a narrow wavy petal out from the heart whose last third curls back on itself, the curl turning one way and the next the other
                float a0 = 90f + spinDeg + k * 360f / petals, side = k % 2 == 0 ? 1f : -1f;
                tmp.Clear();
                for (int i = 0; i <= seg; i++)
                {
                    float q = i / (float)seg;
                    float curl = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.5f, 1f, q)) * o;
                    float r = R * o * (0.1f + 0.62f * q) * (1f - 0.18f * curl);
                    float a = a0 + 7f * Mathf.Sin(q * Mathf.PI * 2f) * o + side * 95f * curl;
                    tmp.Add(c + KMath.Dir(a) * r);
                }
                float w = R * 0.085f * o;
                Strap(ink, tmp, w * 0.45f, w * 0.12f, 1.1f, body, body.WithA(body.a * 0.9f));
                Outline(edge, tmp, w * 0.45f, w * 0.12f, 1.1f, R * 0.0055f, rim.WithA(rim.a * 0.6f), rim);
            }
            float so = o * o;
            for (int k = 0; k < stamens; k++)
            {
                // the long stamens arc out past the petals and lift toward the sky
                float a0 = 90f + spinDeg + 15f + k * 360f / stamens;
                float lift = Mathf.DeltaAngle(a0, 90f) * 0.32f;
                float len = R * (0.95f + 0.14f * Mathf.Sin(k * 2.3f)) * so;
                tmp.Clear();
                for (int i = 0; i <= seg; i++)
                {
                    float q = i / (float)seg;
                    tmp.Add(c + KMath.Dir(a0 + lift * q * q) * (R * 0.08f + len * q));
                }
                Line(edge, tmp, R * 0.0045f, rim.WithA(rim.a * 0.3f), rim);
                Vector2 tip = tmp[tmp.Count - 1], dir = tip - tmp[tmp.Count - 2];
                Shard(edge, tip, dir, R * 0.06f * so, R * 0.03f * so, anther, anther, rim);
            }
            Disc(ink, c, R * 0.09f * o, R * 0.09f * o, body, body, 16);
        }

        static readonly Color SakuraRose = KMath.Hex("#F1419E"), SakuraShell = KMath.Hex("#FFBADF"), SakuraWine = KMath.Hex("#AD1C68");

        /// <summary>
        /// A five-petal sakura blossom of radius <paramref name="R"/>, each petal notched at its tip, filled rose at the heart to shell at the rim,
        /// with a ring of short stamens. <paramref name="squash"/> scales its height (1 face-on, small for one lying on the floor);
        /// <paramref name="light"/> sets its strength. <paramref name="tmp"/> is a scratch buffer.
        /// </summary>
        public static void SakuraBlossom(List<Vector2> tmp, Ribbon rib, Vector2 c, float R, float squash, float spinDeg, float light)
        {
            if (R <= 0f || light <= 0.003f) return;
            float a = Mathf.Min(1f, light);
            const int petals = 5, perPetal = 14;
            float sp = spinDeg * Mathf.Deg2Rad, cs = Mathf.Cos(sp), sn = Mathf.Sin(sp);
            Vector2 Place(Vector2 v) => c + new Vector2(v.x * cs - v.y * sn, (v.x * sn + v.y * cs) * squash);

            // the rim: one lobe per petal, rounded, pinched where petals meet and notched at the tip
            tmp.Clear();
            int n = petals * perPetal;
            for (int i = 0; i < n; i++)
            {
                float phi = i * Mathf.PI * 2f / n + Mathf.PI * 0.5f;
                float u = Mathf.Repeat(i / (float)perPetal, 1f) * 2f - 1f;
                float body = Mathf.Pow(Mathf.Max(0f, 1f - u * u), 0.45f);
                float notch = 0.2f * Mathf.Exp(-(u * u) / 0.012f);
                float r = R * (0.3f + 0.7f * body - notch);
                tmp.Add(Place(new Vector2(Mathf.Cos(phi), Mathf.Sin(phi)) * r));
            }
            Color heart = SakuraRose.WithA(0.85f * a), rim = SakuraShell.WithA(0.65f * a);
            for (int i = 0; i < n; i++)
                rib.AddTriangle(c, tmp[i], tmp[(i + 1) % n], heart, rim, rim);

            // stamens: short pale strokes between the petals, each tipped with a dot
            Color stamen = SakuraShell.WithA(0.9f * a);
            float sw = R * 0.03f;
            for (int k = 0; k < petals * 2; k++)
            {
                float phi = (k + 0.5f) * Mathf.PI * 2f / (petals * 2) + Mathf.PI * 0.5f;
                Vector2 d = new(Mathf.Cos(phi), Mathf.Sin(phi));
                Vector2 tip = Place(d * R * (k % 2 == 0 ? 0.38f : 0.3f));
                Segment(rib, Place(d * R * 0.08f), tip, sw * 0.5f, SakuraWine.WithA(0.6f * a), stamen);
                Disc(rib, tip, sw * 1.4f, sw * 1.4f * Mathf.Max(0.2f, squash), stamen, stamen, 8);
            }
            Disc(rib, c, R * 0.1f, R * 0.1f * squash, SakuraWine.WithA(0.8f * a), SakuraRose.WithA(0.6f * a), 14);
        }
    }
}
