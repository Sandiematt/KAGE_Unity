using UnityEngine;

namespace Kage
{
    /// <summary>
    /// What Kasane's effects are built from, drawn to match his sprites: hard edges and three flat values, a hot core in a rose-gold or pink body in an ink
    /// outline. Everything is weight or metal or paper: engraved mon with a square hole, chain links, the iron weight, a carved seal, ledger pages, broken
    /// slabs of the deck. A shape opens in two or three frames, turns, breaks or is eaten, and gets narrower as it dies. None of it turns to grey glass.
    /// </summary>
    public partial class Vfx
    {
        /// <summary>The outline of all his effects: the black of his coat with his sash's wine in it.</summary>
        public static readonly Color KasaneInk = KMath.Hex("#1B0911");
        /// <summary>The shaded side of his gold: the engraving, the edge of a coin, the far link.</summary>
        public static readonly Color KasaneGoldShade = KMath.Hex("#7E4B3E");
        /// <summary>The shaded half of the sickle's cut.</summary>
        public static readonly Color KasaneSickleDeep = KMath.Hex("#B23A6C");
        /// <summary>The shaded side of a ledger page.</summary>
        public static readonly Color KasanePaperShade = KMath.Hex("#D3B48C");
        /// <summary>What a great piece behind the fighters is dimmed towards: the violet of the street at dusk.</summary>
        static readonly Color KasaneDusk = KMath.Hex("#4B3A55");
        /// <summary>His own chain as the drawing paints it: dark iron, and its lit side.</summary>
        static readonly Color KasaneLink = KMath.Hex("#4A3C50"), KasaneLinkLit = KMath.Hex("#867088");
        /// <summary>The deck, broken: a slab's face and its lit edge.</summary>
        static readonly Color KasaneDust = KMath.Hex("#A98891").WithA(0.8f);           // dust off the deck where he pushes off or lands: low wisps of it
        static readonly Color KasaneStone = KMath.Hex("#4A3D47"), KasaneStoneLit = KMath.Hex("#8E7D85");

        // =========================================================================================== flat pieces

        /// <summary>A filled ellipse with a hard edge, turned <paramref name="rot"/> degrees.</summary>
        static void KasaneDisc(Ribbon rib, Vector2 c, float rx, float ry, Color col, float rot = 0f, int seg = 24)
        {
            if (rx <= 0.001f || ry <= 0.001f || col.a <= 0.003f) return;
            Vector2 last = c + KMath.Rot(new Vector2(rx, 0f), rot);
            for (int i = 1; i <= seg; i++)
            {
                Vector2 d = KMath.Dir(i * 360f / seg);
                Vector2 p = c + KMath.Rot(new Vector2(d.x * rx, d.y * ry), rot);
                rib.AddTriangle(c, last, p, col, col, col);
                last = p;
            }
        }

        /// <summary>A flat four-cornered face.</summary>
        static void KasaneQuad(Ribbon rib, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color col)
        {
            if (col.a <= 0.003f) return;
            rib.AddTriangle(a, b, c, col, col, col);
            rib.AddTriangle(a, c, d, col, col, col);
        }

        /// <summary>One loose leaf of the ledger, <paramref name="a"/> and <paramref name="b"/> from its middle to its sides: cream, ruled with one line and two entries. Its back is bare.</summary>
        static void KasaneSlip(Ribbon rib, Vector2 p, Vector2 a, Vector2 b, bool back)
        {
            KasanePlate(rib, p - a - b, p + a - b, p + a + b * 0.86f, p - a + b, back ? KasanePaperShade : KasanePaper, 0.005f);
            if (back || b.magnitude < 0.06f) return;
            KasaneBar(rib, p - a * 0.7f + b * 0.55f, p + a * 0.7f + b * 0.5f, 0.0055f, KasaneInk);
            for (int i = 0; i < 2; i++) KasaneBar(rib, p - a * 0.7f + b * (0.05f - 0.45f * i), p + a * (0.35f - 0.4f * i) + b * (0.03f - 0.45f * i), 0.0045f, KasaneGoldShade);
        }

        /// <summary>A flat face with its outline: every corner pushed <paramref name="edge"/> metres out from the middle first.</summary>
        static void KasanePlate(Ribbon rib, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color col, float edge)
        {
            Vector2 m = (a + b + c + d) * 0.25f;
            Vector2 Out(Vector2 p) => p + (p - m).normalized * (edge * 1.45f);
            KasaneQuad(rib, Out(a), Out(b), Out(c), Out(d), KasaneInk.WithA(col.a));
            KasaneQuad(rib, a, b, c, d, col);
        }

        /// <summary>A bar from <paramref name="a"/> to <paramref name="b"/>, <paramref name="half"/> to each side, square at both ends.</summary>
        static void KasaneBar(Ribbon rib, Vector2 a, Vector2 b, float half, Color col) => AkariInk.Segment(rib, a, b, half, col, col);

        // =========================================================================================== the mon

        /// <summary>
        /// One engraved mon, <paramref name="r"/> metres in radius. <paramref name="turn"/> is its spin about its upright axis in radians: it narrows to its thick
        /// edge and opens again. <paramref name="roll"/> turns the engraving in its own plane, degrees. Outline, edge, rim, sunk field with four marks, square hole;
        /// face-on a lit band crosses it. <paramref name="dim"/> (0..1) sets a great one behind the fighters back into the dusk.
        /// </summary>
        static void KasaneMon(Ribbon rib, Vector2 c, float r, float turn, float roll, float a = 1f, bool fine = true, float dim = 0f)
        {
            if (r < 0.008f || a <= 0.01f) return;
            float wide = Mathf.Cos(turn), face = Mathf.Abs(wide), rx = r * Mathf.Max(0.07f, face), thick = r * 0.2f * Mathf.Sin(turn), line = Mathf.Min(0.014f, r * 0.16f);
            Color gold = Color.Lerp(KasaneWeightGlow, KasaneDusk, dim), lit = Color.Lerp(KasaneCoinRim, KasaneDusk, dim), shade = Color.Lerp(KasaneGoldShade, KasaneDusk, dim);
            int seg = r > 0.25f ? 36 : r > 0.09f ? 24 : 14;
            Vector2 back = c + new Vector2(thick, 0f);
            // the outline goes round the face and the edge behind it together
            KasaneDisc(rib, back, rx + line, r + line, KasaneInk.WithA(a), 0f, seg);
            KasaneDisc(rib, c, rx + line, r + line, KasaneInk.WithA(a), 0f, seg);
            KasaneQuad(rib, new Vector2(c.x, c.y + r + line), new Vector2(back.x, c.y + r + line), new Vector2(back.x, c.y - r - line), new Vector2(c.x, c.y - r - line), KasaneInk.WithA(a));
            KasaneDisc(rib, back, rx, r, shade.WithA(a), 0f, seg);
            KasaneQuad(rib, new Vector2(c.x, c.y + r), new Vector2(back.x, c.y + r), new Vector2(back.x, c.y - r), new Vector2(c.x, c.y - r), shade.WithA(a));
            KasaneDisc(rib, c, rx, r, lit.WithA(a), 0f, seg);
            if (face < 0.12f) return;
            Vector2 In(Vector2 p) => c + new Vector2(p.x * face, p.y) * r;
            if (fine) KasaneDisc(rib, c, rx * 0.84f, r * 0.84f, shade.WithA(a), 0f, seg);
            KasaneDisc(rib, c, rx * 0.78f, r * 0.78f, gold.WithA(a), 0f, seg);
            if (fine)
                for (int i = 0; i < 4; i++)
                {
                    // one mark on each side of the hole: a bar and the two strokes that settle it
                    float at = roll + i * 90f;
                    Vector2 d = KMath.Dir(at), n = new Vector2(-d.y, d.x);
                    KasaneQuad(rib, In(d * 0.50f - n * 0.17f), In(d * 0.50f + n * 0.17f), In(d * 0.57f + n * 0.17f), In(d * 0.57f - n * 0.17f), shade.WithA(a));
                    KasaneQuad(rib, In(d * 0.57f - n * 0.035f), In(d * 0.57f + n * 0.035f), In(d * 0.72f + n * 0.035f), In(d * 0.72f - n * 0.035f), shade.WithA(a));
                }
            // the light runs over the face as it turns
            float glide = Mathf.Repeat(turn / Mathf.PI, 1f) * 2f - 1f;
            float x = glide * 1.1f, half = 0.16f;
            float lo = Mathf.Clamp(x - half, -0.76f, 0.76f), hi = Mathf.Clamp(x + half, -0.76f, 0.76f);
            if (hi - lo > 0.02f)
            {
                float y0 = Mathf.Sqrt(0.6f - lo * lo), y1 = Mathf.Sqrt(0.6f - hi * hi);
                KasaneQuad(rib, In(new Vector2(lo, -y0)), In(new Vector2(lo, y0)), In(new Vector2(hi, y1)), In(new Vector2(hi, -y1)), lit.WithA(a));
            }
            Vector2 u = KMath.Dir(roll + 45f), v = new Vector2(-u.y, u.x);
            KasaneQuad(rib, In(u * 0.44f), In(v * 0.44f), In(u * -0.44f), In(v * -0.44f), lit.WithA(a));
            KasaneQuad(rib, In(u * 0.34f), In(v * 0.34f), In(u * -0.34f), In(v * -0.34f), KasaneInk.WithA(a));
        }

        /// <summary>A mon lying on the deck: its face from low down, its thick edge towards the viewer.</summary>
        static void KasaneMonFlat(Ribbon rib, Vector2 c, float r, float a = 1f)
        {
            if (r < 0.008f || a <= 0.01f) return;
            float ry = r * 0.23f, line = Mathf.Min(0.01f, r * 0.16f), thick = r * 0.2f;
            Vector2 low = c + new Vector2(0f, -thick * 0.5f), top = c + new Vector2(0f, thick * 0.5f);
            KasaneDisc(rib, low, r + line, ry + line, KasaneInk.WithA(a), 0f, 16);
            KasaneDisc(rib, top, r + line, ry + line, KasaneInk.WithA(a), 0f, 16);
            KasaneDisc(rib, low, r, ry, KasaneGoldShade.WithA(a), 0f, 16);
            KasaneDisc(rib, top, r, ry, KasaneCoinRim.WithA(a), 0f, 16);
            KasaneDisc(rib, top, r * 0.78f, ry * 0.72f, KasaneWeightGlow.WithA(a), 0f, 14);
            KasaneQuad(rib, top + new Vector2(-r * 0.3f, 0f), top + new Vector2(0f, ry * 0.32f), top + new Vector2(r * 0.3f, 0f), top + new Vector2(0f, -ry * 0.32f), KasaneInk.WithA(a));
        }

        // =========================================================================================== chain and weight

        /// <summary>
        /// A length of chain for a set piece (never along his own, which is in his drawing): links face-on and edge-on by turns, from <paramref name="a"/> to
        /// <paramref name="b"/>, sagging <paramref name="sag"/> metres to the side of its way. <paramref name="pitch"/> is one link. Rose-gold, or with <paramref name="iron"/> the dark
        /// iron of the chain he fights with.
        /// </summary>
        static void KasaneLinks(Ribbon rib, Vector2 a, Vector2 b, float pitch, float sag = 0f, float alpha = 1f, bool iron = false)
        {
            Color far = iron ? KasaneLink : KasaneGoldShade, body = iron ? KasaneLink : KasaneWeightGlow, lit = iron ? KasaneLinkLit : KasaneCoinRim;
            float stout = iron ? 1.45f : 1f;
            Vector2 span = b - a;
            float length = span.magnitude;
            if (length < pitch * 0.6f || alpha <= 0.01f) return;
            Vector2 side = new Vector2(-span.y, span.x) / length;
            int count = Mathf.Min(42, Mathf.Max(1, Mathf.RoundToInt(length / pitch)));
            Vector2 On(float t) => a + span * t + side * (sag * 4f * t * (1f - t));
            for (int layer = 0; layer < 3; layer++)
                for (int i = 0; i < count; i++)
                {
                    bool open = i % 2 == 0;
                    if (layer == 1 == open) continue;                     // edge-on links between the outline and the open ones
                    Vector2 p = On(i / (float)count), q = On((i + 1f) / count), m = (p + q) * 0.5f, d = (q - p).normalized, n = new Vector2(-d.y, d.x);
                    float l = (q - p).magnitude * 0.5f, w = l * 0.8f * Mathf.Sqrt(stout), line = l * 0.24f;
                    if (layer == 0)
                    {
                        if (open) KasaneDisc(rib, m, l * 1.3f + line, w + line, KasaneInk.WithA(alpha), KMath.Ang(d), 12);
                        continue;
                    }
                    if (!open)
                    {
                        KasaneBar(rib, m - d * (l * 1.35f), m + d * (l * 1.35f), l * 0.32f * stout + line * 0.8f, KasaneInk.WithA(alpha));
                        KasaneBar(rib, m - d * (l * 1.2f), m + d * (l * 1.2f), l * 0.32f * stout, far.WithA(alpha));
                        KasaneBar(rib, m - d * (l * 1.1f) + n * (l * 0.13f), m + d * (l * 1.1f) + n * (l * 0.13f), l * 0.17f * stout, lit.WithA(alpha));
                        continue;
                    }
                    KasaneDisc(rib, m, l * 1.3f, w, body.WithA(alpha), KMath.Ang(d), 12);
                    KasaneDisc(rib, m + n * (w * 0.14f), l * 1.16f, w * 0.78f, lit.WithA(alpha), KMath.Ang(d), 12);
                    KasaneDisc(rib, m, l * 0.82f, w * 0.42f, KasaneInk.WithA(alpha), KMath.Ang(d), 10);
                }
        }

        /// <summary>His iron weight for a set piece: an eight-sided block <paramref name="s"/> metres long, hanging along <paramref name="ang"/> degrees from its ring.</summary>
        static void KasaneBlock(Ribbon rib, Vector2 ring, float ang, float s, float a = 1f)
        {
            if (s < 0.02f || a <= 0.01f) return;
            Vector2 d = KMath.Dir(ang), n = new Vector2(-d.y, d.x);
            float line = Mathf.Min(0.02f, s * 0.07f);
            KasaneDisc(rib, ring + d * (s * 0.02f), s * 0.17f + line, s * 0.17f + line, KasaneInk.WithA(a), 0f, 14);
            for (int layer = 0; layer < 2; layer++)
            {
                float e = layer == 0 ? line : 0f;
                Color body = layer == 0 ? KasaneInk.WithA(a) : KasaneWeightGlow.WithA(a);
                Vector2 P(float along, float across) => ring + d * (s * along) + n * (s * across);
                rib.Break();
                rib.Add(P(0.13f, 0.12f) + (n - d) * e, P(0.13f, -0.12f) - (n + d) * e, body, body);
                rib.Add(P(0.32f, 0.33f) + (n - d) * e, P(0.32f, -0.33f) - (n + d) * e, body, body);
                rib.Add(P(0.80f, 0.33f) + (n + d) * e, P(0.80f, -0.33f) - (n - d) * e, body, body);
                rib.Add(P(1.00f, 0.17f) + (n + d) * e, P(1.00f, -0.17f) - (n - d) * e, body, body);
                rib.Break();
                if (layer == 0) continue;
                // its facets: one side lit, one in shade, and the band round its middle
                KasaneQuad(rib, P(0.32f, 0.33f), P(0.80f, 0.33f), P(0.86f, 0.13f), P(0.27f, 0.13f), KasaneCoinRim.WithA(a));
                KasaneQuad(rib, P(0.32f, -0.33f), P(0.80f, -0.33f), P(0.86f, -0.16f), P(0.27f, -0.16f), KasaneGoldShade.WithA(a));
                KasaneQuad(rib, P(0.50f, 0.36f), P(0.60f, 0.36f), P(0.60f, -0.36f), P(0.50f, -0.36f), KasaneInk.WithA(a));
            }
            KasaneDisc(rib, ring, s * 0.17f, s * 0.17f, KasaneCoinRim.WithA(a), 0f, 14);
            KasaneDisc(rib, ring, s * 0.09f, s * 0.09f, KasaneInk.WithA(a), 0f, 10);
        }

        // =========================================================================================== the seal

        /// <summary>
        /// His ledger seal, <paramref name="half"/> metres from its middle to its side: a carved square with chipped edges, and in it the pattern of his mon. The one seal red of
        /// his fight. <paramref name="squash"/> flattens it for a floor.
        /// </summary>
        static void KasaneSeal(Ribbon rib, Vector2 c, float half, float rot, Color col, float edge = 0f, float squash = 1f)
        {
            if (half < 0.01f || col.a <= 0.003f) return;
            Vector2 P(float x, float y)
            {
                Vector2 q = KMath.Rot(new Vector2(x, y) * half, rot);
                return c + new Vector2(q.x, q.y * squash);
            }
            void Bar(float x0, float y0, float x1, float y1, float w)
            {
                Vector2 a = new Vector2(x0, y0), b = new Vector2(x1, y1), d = (b - a).normalized, n = new Vector2(-d.y, d.x) * w;
                Vector2 e = d * (edge / half), m = n + n.normalized * (edge / half);
                Vector2 q0 = a - e + m, q1 = b + e + m, q2 = b + e - m, q3 = a - e - m;
                KasaneQuad(rib, P(q0.x, q0.y), P(q1.x, q1.y), P(q2.x, q2.y), P(q3.x, q3.y), col);
            }
            // the frame, in pieces of unlike weight: a stamp never prints even
            Bar(-1f, 0.90f, 0.30f, 0.94f, 0.12f); Bar(0.42f, 0.93f, 1f, 0.90f, 0.10f);
            Bar(-1f, -0.91f, 1f, -0.90f, 0.13f);
            Bar(-0.91f, -1f, -0.90f, 1f, 0.12f);
            Bar(0.90f, -1f, 0.92f, 0.16f, 0.12f); Bar(0.91f, 0.28f, 0.90f, 1f, 0.10f);
            // what is carved in it is what is struck on his coins: the square hole, and a mark settled on each side of it
            Bar(-0.30f, 0.24f, 0.30f, 0.25f, 0.075f); Bar(-0.30f, -0.25f, 0.30f, -0.24f, 0.075f);
            Bar(-0.25f, -0.30f, -0.24f, 0.30f, 0.075f); Bar(0.24f, -0.30f, 0.25f, 0.30f, 0.075f);
            Bar(-0.36f, 0.58f, 0.40f, 0.56f, 0.09f); Bar(0.01f, 0.30f, 0f, 0.56f, 0.07f);
            Bar(-0.40f, -0.56f, 0.36f, -0.58f, 0.09f); Bar(0f, -0.30f, -0.01f, -0.56f, 0.07f);
            Bar(-0.58f, -0.38f, -0.56f, 0.38f, 0.09f); Bar(-0.56f, 0f, -0.30f, 0.01f, 0.07f);
            Bar(0.56f, -0.38f, 0.58f, 0.38f, 0.09f); Bar(0.30f, -0.01f, 0.56f, 0f, 0.07f);
        }

        // =========================================================================================== the page

        /// <summary>
        /// A ledger page hanging from <paramref name="top"/>: <paramref name="w"/> by <paramref name="h"/> metres, opened <paramref name="open"/> (1 face-on, 0 edge-on), leaning
        /// <paramref name="lean"/> degrees and curling at its foot by <paramref name="curl"/>. Double header rule, five columns and short entries, as a book-keeper rules them. <paramref name="shut"/> rolls it up from its foot, <paramref name="dim"/> (0..1) sets it back into the dusk.
        /// </summary>
        static void KasanePage(Ribbon rib, Vector2 top, float w, float h, float open, float lean, float curl, float seed, float a = 1f, float shut = 0f, float dim = 0f)
        {
            float half = w * 0.5f * open;
            if (half < 0.01f || h * (1f - shut) < 0.03f || a <= 0.01f) return;
            const int rows = 7;
            float len = h * (1f - shut);
            Color paper = Color.Lerp(KasanePaper, KasaneDusk, dim), shade = Color.Lerp(KasanePaperShade, KasaneDusk, dim);
            Vector2 P(float x, float t)
            {
                float y = t * len;
                float bend = curl * t * t;
                return top + KMath.Rot(new Vector2(x * half + bend * (1f + 0.25f * x), -y), lean);
            }
            for (int layer = 0; layer < 2; layer++)
            {
                rib.Break();
                float e = layer == 0 ? 0.018f : 0f;
                for (int i = 0; i <= rows; i++)
                {
                    float t = i / (float)rows, over = i == 0 ? -e / len : i == rows ? e / len : 0f;
                    Vector2 l = P(-1f - e / half, t + over), r = P(1f + e / half, t + over);
                    Color c = layer == 0 ? KasaneInk.WithA(a) : Color.Lerp(paper, shade, 0.75f * t * Mathf.Abs(curl) * 2.2f + (1f - open) * 0.6f).WithA(a);
                    rib.Add(l, r, c, c);
                }
                rib.Break();
            }
            // the fold down its middle
            KasaneQuad(rib, P(0f, 0f), P(0.13f, 0f), P(0.13f, 1f), P(0f, 1f), shade.WithA(a));
            Color rule = KasaneGoldShade.WithA(a), body = KasaneInk.WithA(0.85f * a);
            float k0 = 0.012f * open;
            KasaneBar(rib, P(-0.9f, 0.10f), P(0.9f, 0.10f), 0.008f, body);
            KasaneBar(rib, P(-0.9f, 0.135f), P(0.9f, 0.135f), 0.004f, body);
            for (int i = 1; i < 5; i++)
            {
                float x = -0.9f + i * 0.36f;
                KasaneBar(rib, P(x, 0.16f), P(x, 0.95f), Mathf.Max(0.002f, 0.35f * k0), rule);
            }
            for (int i = 0; i < 16; i++)
            {
                int column = i % 5;
                float t = 0.21f + 0.70f * Hash(i, seed), x0 = -0.86f + column * 0.36f, x1 = x0 + 0.12f + 0.14f * Hash(i + 31, seed);
                KasaneBar(rib, P(x0, t), P(x1, t), 0.0065f, body);
            }
        }

        // =========================================================================================== the deck

        /// <summary>A crooked crack from <paramref name="a"/> to <paramref name="b"/>, open as far as <paramref name="open"/> (0..1), <paramref name="half"/> wide at its root.</summary>
        static void KasaneCrack(Ribbon rib, Vector2 a, Vector2 b, float half, float open, float seed, Color col)
        {
            if (half <= 0.0005f || open <= 0.02f) return;
            Vector2 d = b - a, n = new Vector2(-d.y, d.x).normalized;
            float len = d.magnitude;
            const int seg = 9;
            rib.Break();
            for (int i = 0; i <= seg; i++)
            {
                float t = i / (float)seg * open, off = i == 0 ? 0f : (Hash(i, seed) - 0.5f) * 0.16f * len;
                Vector2 p = a + d * t + n * off;
                float w = half * (1f - i / (float)seg) * (0.65f + 0.7f * Hash(i + 17, seed));
                rib.Add(p + Vector2.up * w, p - Vector2.up * w, col, col);
            }
            rib.Break();
        }

        /// <summary>One slab of the deck thrown up on its edge beside a dent: <paramref name="lift"/> 0 lying to 1 standing, leaning away on side <paramref name="side"/>.</summary>
        static void KasaneSlab(Ribbon rib, Vector2 foot, float side, float wide, float tall, float lift, float seed)
        {
            if (lift <= 0.02f) return;
            float up = tall * lift, lean = (0.35f + 0.5f * Hash(3, seed)) * tall * side;
            Vector2 a = foot + new Vector2(-wide * 0.5f, 0f), b = foot + new Vector2(wide * 0.5f, 0f);
            Vector2 c = b + new Vector2(lean - wide * 0.12f, up * (0.7f + 0.5f * Hash(5, seed))), d = a + new Vector2(lean + wide * 0.1f, up * (0.7f + 0.5f * Hash(7, seed)));
            KasanePlate(rib, a, b, c, d, KasaneStone, 0.014f);
            // the broken top edge catches the light
            Vector2 drop = new Vector2(0f, -0.022f - 0.12f * up);
            KasaneQuad(rib, d, c, c + drop, d + drop * 0.7f, KasaneStoneLit);
        }
    }
}
