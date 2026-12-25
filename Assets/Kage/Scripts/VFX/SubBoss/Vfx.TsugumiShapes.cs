using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The flat pieces of Tsugumi's effects: <b>cut glass</b>, drawn the way she is drawn. Every piece has hard edges and few values: a wine-black outline, a dark, a
    /// middle and a lit pink facet, and a hair of porcelain that alone is hot. A piece gets narrower as it goes, breaks, or falls. It never fades to grey.
    /// </summary>
    public partial class Vfx
    {
        /// <summary>The outline of all her glass: her lacquer, with the wine showing through.</summary>
        public static readonly Color TsugumiInk = KMath.Hex("#1C0612");
        /// <summary>The facet that lies in shadow.</summary>
        public static readonly Color TsugumiDeep = KMath.Hex("#8E1748");

        const float GlassEdge = 0.016f;

        /// <summary>
        /// A long splinter from <paramref name="root"/> to <paramref name="tip"/>, <paramref name="half"/> metres to each side at its waist: two facets that meet on a ridge.
        /// <paramref name="turn"/>, -1 to 1, is how far it has turned: the ridge wanders across and the lit side changes. A <paramref name="hot"/> ribbon gets the porcelain edge.
        /// </summary>
        static void Splinter(Ribbon rib, Ribbon hot, Vector2 root, Vector2 tip, float half, float turn, float edge = GlassEdge, float waist = 0.3f, float shine = 1f)
        {
            Vector2 d = tip - root;
            float len = d.magnitude;
            if (len < 0.012f || half < 0.0015f) return;
            d /= len;
            Vector2 n = new(-d.y, d.x);
            if (rib != null)
            {
                edge = Mathf.Min(edge, half * 1.2f);
                Vector2 m = root + d * (len * waist), l = m + n * half, r = m - n * half;
                Vector2 a = root - d * (edge * 1.5f), b = tip + d * (edge * 2.6f);
                rib.AddTriangle(a, m + n * (half + edge), b, TsugumiInk, TsugumiInk, TsugumiInk);
                rib.AddTriangle(a, b, m - n * (half + edge), TsugumiInk, TsugumiInk, TsugumiInk);
                Vector2 ridge = m + d * (len * 0.1f) + n * (half * 0.6f * turn);
                bool left = turn < 0f;
                Color lit = Color.Lerp(TsugumiGlintDeep, TsugumiGlint, 0.35f + 0.65f * Mathf.Abs(turn));
                rib.AddTriangle(root, l, ridge, left ? TsugumiGlintDeep : TsugumiDeep, left ? TsugumiGlintDeep : TsugumiDeep, left ? TsugumiGlintDeep : TsugumiDeep);
                rib.AddTriangle(root, ridge, r, left ? TsugumiDeep : TsugumiGlintDeep, left ? TsugumiDeep : TsugumiGlintDeep, left ? TsugumiDeep : TsugumiGlintDeep);
                rib.AddTriangle(l, tip, ridge, left ? lit : TsugumiGlintDeep, left ? lit : TsugumiGlintDeep, left ? lit : TsugumiGlintDeep);
                rib.AddTriangle(ridge, tip, r, left ? TsugumiGlintDeep : lit, left ? TsugumiGlintDeep : lit, left ? TsugumiGlintDeep : lit);
            }
            if (hot != null && shine > 0.02f)
            {
                // the lit edge, a hair that runs to the point
                float side = turn < 0f ? 1f : -1f;
                Vector2 from = root + d * (len * waist) + n * (side * half * 0.92f), way = tip - from;
                Vector2 off = new Vector2(-way.y, way.x).normalized * (side * Mathf.Min(0.011f, half * 0.4f) * shine);
                Color c = TsugumiGlintCore.WithA(shine);
                hot.AddTriangle(from - off * 0.4f, Vector2.Lerp(from, tip, 0.35f) - off, tip, c, c, c);
            }
        }

        /// <summary>A flat broken triangle of glass that tumbles: the pieces of a pane, a vial, a wing. Returns how squarely it faces the viewer, 0 to 1.</summary>
        static float Fragment(Ribbon rib, Ribbon hot, Vector2 c, float rot, float tumble, float size, in Facet f, float edge = GlassEdge)
        {
            float sx = Mathf.Cos(tumble), face = Mathf.Abs(sx);
            if (size < 0.006f) return 0f;
            // edge on it is a sliver, never nothing
            float wide = Mathf.Sign(sx) * Mathf.Max(0.16f, face);
            Vector2 a = KMath.Rot(new Vector2(f.a.x * wide, f.a.y) * size, rot), b = KMath.Rot(new Vector2(f.b.x * wide, f.b.y) * size, rot), e = KMath.Rot(new Vector2(f.c.x * wide, f.c.y) * size, rot);
            Vector2 mid = (a + b + e) / 3f;
            if (rib != null)
            {
                edge = Mathf.Min(edge, size * 0.5f);
                rib.AddTriangle(c + Grown(a, mid, edge), c + Grown(b, mid, edge), c + Grown(e, mid, edge), TsugumiInk, TsugumiInk, TsugumiInk);
                Color flat = face > 0.8f ? TsugumiGlint : face > 0.4f ? TsugumiGlintDeep : TsugumiDeep, under = face > 0.8f ? TsugumiGlintDeep : TsugumiDeep;
                Vector2 split = Vector2.Lerp(b, e, 0.42f);
                rib.AddTriangle(c + a, c + b, c + split, flat, flat, flat);
                rib.AddTriangle(c + a, c + split, c + e, under, under, under);
            }
            if (hot != null && face > 0.9f)
            {
                // it catches the light as it comes square to the viewer
                float k = (face - 0.9f) / 0.1f;
                Color w = TsugumiGlintCore.WithA(k);
                Vector2 along = Vector2.Lerp(a, b, 0.5f), n = (b - a).normalized * (size * 0.1f);
                hot.AddTriangle(c + a, c + along + new Vector2(-n.y, n.x), c + b, w, w, w);
            }
            return face;
        }

        /// <summary>
        /// The same piece while it is still clear: a breath of pink, a black edge and a lit one. A pane that breaks is seen through until its pieces have parted.
        /// </summary>
        static void ClearFragment(Ribbon rib, Vector2 c, float rot, float tumble, float size, in Facet f)
        {
            float sx = Mathf.Cos(tumble), wide = Mathf.Sign(sx) * Mathf.Max(0.16f, Mathf.Abs(sx));
            Vector2 a = c + KMath.Rot(new Vector2(f.a.x * wide, f.a.y) * size, rot), b = c + KMath.Rot(new Vector2(f.b.x * wide, f.b.y) * size, rot), e = c + KMath.Rot(new Vector2(f.c.x * wide, f.c.y) * size, rot);
            Color fill = TsugumiGlintDeep.WithA(0.2f);
            rib.AddTriangle(a, b, e, fill, fill, fill);
            for (int pass = 0; pass < 2; pass++)
            {
                float w = pass == 0 ? 0.013f : 0.005f;
                Color k = pass == 0 ? TsugumiInk : TsugumiGlint;
                AkariInk.Segment(rib, a, b, w, k, k);
                AkariInk.Segment(rib, b, e, w, k, k);
                AkariInk.Segment(rib, e, a, w, k, k);
            }
        }

        /// <summary>A corner of a piece moved away from its middle, so that the outline has about one width all round.</summary>
        static Vector2 Grown(Vector2 p, Vector2 mid, float edge)
        {
            Vector2 d = p - mid;
            float m = d.magnitude;
            return m < 1e-4f ? p : p + d * (edge * 1.9f / m);
        }

        /// <summary>A line with hard edges, thickest at <paramref name="at"/> of its way and pointed at both ends, in one colour.</summary>
        static void HairLine(Ribbon rib, Vector2 a, Vector2 b, float half, Color c, float at = 0.7f)
        {
            Vector2 d = b - a;
            if (d.sqrMagnitude < 1e-6f || half <= 0f) return;
            Vector2 n = new Vector2(-d.y, d.x).normalized * half, m = Vector2.Lerp(a, b, at);
            rib.AddTriangle(a, m + n, b, c, c, c);
            rib.AddTriangle(a, b, m - n, c, c, c);
        }

        /// <summary>The same line three times: outline, pink and, in <paramref name="hot"/>, the porcelain hair in the middle of it.</summary>
        static void RazorLine(Ribbon rib, Ribbon hot, Vector2 a, Vector2 b, float half, float at = 0.7f, float core = 0.45f)
        {
            Vector2 d = (b - a).normalized;
            if (rib != null)
            {
                float edge = Mathf.Min(GlassEdge, half * 1.3f);
                HairLine(rib, a - d * edge, b + d * (edge * 2f), half + edge, TsugumiInk, at);
                HairLine(rib, a, b, half, TsugumiGlintDeep, at);
            }
            if (hot != null && core > 0f) HairLine(hot, Vector2.Lerp(a, b, 0.12f), b, half * core, TsugumiGlintCore, at);
        }

        /// <summary>
        /// A band of glass round <paramref name="c"/> with <paramref name="sides"/> straight sides, broken open: each side is a splinter of its own that stops short of the
        /// corners by <paramref name="gap"/> (0 to 1) and has slipped out by up to <paramref name="slip"/> metres.
        /// </summary>
        static void BrokenHex(Ribbon rib, Ribbon hot, Vector2 c, float r, int sides, float rot, float half, float gap, float slip, float seed, float squash = 1f)
        {
            for (int i = 0; i < sides; i++)
            {
                Vector2 a = KMath.Dir(rot + i * 360f / sides) * r, b = KMath.Dir(rot + (i + 1) * 360f / sides) * r;
                Vector2 m = (a + b) * 0.5f, off = m.normalized * (slip * (0.3f + 0.7f * Hash(i, seed)));
                float turn = Hash(i * 5, seed) * 2f - 1f, short_ = gap * (0.4f + 0.6f * Hash(i * 3, seed));
                a = Vector2.Lerp(a, m, short_) + off;
                b = Vector2.Lerp(b, m, short_) + off;
                a.y *= squash;
                b.y *= squash;
                if (i % 2 == 0) (a, b) = (b, a);
                Splinter(rib, hot, c + a, c + b, half * (0.75f + 0.5f * Hash(i * 7, seed)), turn, GlassEdge, 0.45f);
            }
        }

        /// <summary>
        /// Her cut diamond: four long points and four short ones round a facetted middle, each a splinter. The glint on a knife that is about to strike, never a round star.
        /// </summary>
        static void DiamondGlint(Ribbon rib, Ribbon hot, Vector2 c, float size, float rot, float hotShare)
        {
            if (size < 0.02f) return;
            for (int pass = 0; rib != null && pass < 2; pass++)
            {
                bool ink = pass == 0;
                for (int i = 0; i < 4; i++)
                {
                    Vector2 d = KMath.Dir(rot + i * 90f), n = new(-d.y, d.x);
                    float reach = size * (i % 2 == 0 ? 1f : 0.62f), w = size * 0.13f, e = ink ? 0.015f : 0f;
                    Color a = ink ? TsugumiInk : i % 2 == 0 ? TsugumiGlint : TsugumiGlintDeep, b = ink ? TsugumiInk : TsugumiGlintDeep;
                    rib.AddTriangle(c, c + d * (w + e) + n * (w + e), c + d * (reach + e * 3f), a, a, a);
                    rib.AddTriangle(c, c + d * (reach + e * 3f), c + d * (w + e) - n * (w + e), b, b, b);
                }
            }
            if (hot == null || hotShare <= 0f) return;
            for (int i = 0; i < 4; i++)
            {
                Vector2 d = KMath.Dir(rot + i * 90f), n = new(-d.y, d.x);
                float reach = size * (i % 2 == 0 ? 0.62f : 0.36f) * hotShare, w = size * 0.07f * hotShare;
                hot.AddTriangle(c + d * w + n * w, c + d * reach, c + d * w - n * w, TsugumiGlintCore, TsugumiGlintCore, TsugumiGlintCore);
                hot.AddTriangle(c, c + d * w + n * w, c + d * w - n * w, TsugumiGlintCore, TsugumiGlintCore, TsugumiGlintCore);
            }
        }

        /// <summary>
        /// One of her soul vials: a facetted bottle with a rose-gold cap, upright along <paramref name="up"/>, <paramref name="size"/> metres from foot to cap. <paramref name="light"/> is
        /// how full of light it is, 0 to 1. Either layer may be missing, as in every piece here.
        /// </summary>
        static void SoulVial(Ribbon rib, Ribbon hot, Vector2 c, Vector2 up, float size, float light, float squeeze = 1f)
        {
            if (size < 0.02f) return;
            Vector2 n = new(-up.y, up.x);
            n *= size * 0.27f * squeeze;
            up *= size * 0.5f;
            // the outline of the bottle: foot, belly, shoulder, neck
            Vector2 f0 = c - up, b0 = c - up * 0.55f, s0 = c + up * 0.35f, k0 = c + up * 0.62f, cap = c + up;
            if (rib != null)
            {
                float g = 1f + 0.03f / size;
                Vector2 o = up * (0.03f / size);
                rib.AddTriangle(f0 - o, b0 + n * g, b0 - n * g, TsugumiInk, TsugumiInk, TsugumiInk);
                Quad(rib, b0 + n * g, b0 - n * g, s0 - n * g, s0 + n * g, TsugumiInk);
                Quad(rib, s0 + n * g, s0 - n * g, cap + o - n * 0.6f, cap + o + n * 0.6f, TsugumiInk);
                Color mid = Color.Lerp(TsugumiDeep, TsugumiGlintDeep, light), lit = Color.Lerp(TsugumiGlintDeep, TsugumiGlint, light);
                rib.AddTriangle(f0, b0 + n, b0 - n * 0.2f, mid, mid, mid);
                rib.AddTriangle(f0, b0 - n * 0.2f, b0 - n, TsugumiDeep, TsugumiDeep, TsugumiDeep);
                Quad(rib, b0 + n, b0 - n * 0.2f, s0 - n * 0.2f, s0 + n, lit);
                Quad(rib, b0 - n * 0.2f, b0 - n, s0 - n, s0 - n * 0.2f, mid);
                Quad(rib, s0 + n, s0 - n, k0 - n * 0.42f, k0 + n * 0.42f, TsugumiGlintDeep);
                Quad(rib, k0 + n * 0.5f, k0 - n * 0.5f, cap - n * 0.5f, cap + n * 0.5f, TsugumiRoseGlow);
            }
            if (hot != null && light > 0.05f)
            {
                Color w = TsugumiGlintCore.WithA(light);
                hot.AddTriangle(b0 + n * 0.62f, s0 + n * 0.62f, b0 + n * 0.3f, w, w, w);
                hot.AddTriangle(c - up * 0.2f, c + up * 0.1f - n * 0.25f, c + up * 0.1f + n * 0.15f, w, w, w);
            }
        }

        static void Quad(Ribbon rib, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color k)
        {
            rib.AddTriangle(a, b, c, k, k, k);
            rib.AddTriangle(a, c, d, k, k, k);
        }

        /// <summary>
        /// The seal of her letters: a rose-gold diamond with a pink heart, <paramref name="open"/> metres pulled apart across its middle. It marks what is delivered and what is sent back.
        /// </summary>
        static void LetterSeal(Ribbon rib, Ribbon hot, Vector2 c, float size, float rot, float open, float heart = 1f)
        {
            if (size < 0.01f) return;
            Vector2 up = KMath.Dir(rot + 90f), side = KMath.Dir(rot);
            for (int half = -1; rib != null && half <= 1; half += 2)
            {
                Vector2 m = c + up * (open * half), apex = m + up * (size * half), l = m + side * (size * 0.72f), r = m - side * (size * 0.72f);
                Vector2 e = up * (0.02f * half), s = side * 0.026f;
                rib.AddTriangle(apex + e * 1.8f, l + s - e * 0.6f, r - s - e * 0.6f, TsugumiInk, TsugumiInk, TsugumiInk);
                rib.AddTriangle(apex, l, m, half > 0 ? TsugumiPalette.RoseGoldHi : TsugumiRoseGlow, half > 0 ? TsugumiPalette.RoseGoldHi : TsugumiRoseGlow, half > 0 ? TsugumiPalette.RoseGoldHi : TsugumiRoseGlow);
                rib.AddTriangle(apex, m, r, TsugumiRoseGlow, TsugumiRoseGlow, TsugumiRoseGlow);
                if (heart <= 0f) continue;
                Vector2 a2 = m + up * (size * 0.5f * half * heart), l2 = m + side * (size * 0.36f * heart), r2 = m - side * (size * 0.36f * heart);
                rib.AddTriangle(a2, l2, r2, TsugumiGlintDeep, TsugumiGlintDeep, TsugumiGlintDeep);
            }
            if (hot != null && open < size * 0.15f)
                HairLine(hot, c - side * (size * 0.95f), c + side * (size * 0.95f), 0.006f, TsugumiGlintCore, 0.5f);
        }

        /// <summary>
        /// Wine smoke that rolls over the deck from <paramref name="p"/> to <paramref name="dirX"/>'s side (0: to both), <paramref name="size"/> metres far. One low bank with a flat foot and a scalloped
        /// back: it runs out fast, stops, sinks and breaks up from her feet outwards. It never stands higher than an ankle, so nobody's step is hidden.
        /// </summary>
        public void WineSmoke(Vector2 p, float dirX, float size, int n = 5, float rise = 0.18f)
        {
            bool both = dirX == 0f;
            // x: how far it rolls, y: how high it is, z: how wide, w: when it is gone
            var lumps = new Vector4[n];
            for (int i = 0; i < n; i++)
            {
                float side = both ? (i % 2 == 0 ? 1f : -1f) : Mathf.Sign(dirX), k = both ? (i / 2 + 0.5f) / ((n + 1) / 2) : (i + 0.5f) / n;
                lumps[i] = new Vector4(side * size * (0.95f * k + Random.Range(-0.05f, 0.05f)), (0.065f + 0.27f * rise * k) * Random.Range(0.8f, 1.2f), Random.Range(0.22f, 0.29f) * size, 0.62f + 0.38f * k);
            }
            Color edge = TsugumiPalette.Wine, body = Color.Lerp(TsugumiPalette.Wine, TsugumiSmoke.WithA(1f), 0.7f), lit = Color.Lerp(TsugumiSmoke.WithA(1f), TsugumiGlint, 0.38f);
            Fleeting("TsugumiWineSmoke", MeshKit.Alpha, Order - 20, 0.46f, false, (rib, u) =>
            {
                float go = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(u * 1.15f));
                for (int layer = 0; layer < 3; layer++)
                    foreach (var l in lumps)
                    {
                        float left = Mathf.Clamp01(1f - u / l.w), here = Mathf.Clamp01(u * 9f) * Mathf.Sqrt(left);
                        float rx = l.z * (0.7f + 0.3f * left) * here, ry = l.y * here;
                        if (ry < 0.006f) continue;
                        Vector2 c = p + new Vector2(l.x * go, 0f);
                        if (layer == 0) Puff(rib, c, rx + 0.014f, ry + 0.014f, edge);
                        else if (layer == 1) Puff(rib, c, rx, ry, body);
                        else Puff(rib, c + new Vector2(-0.12f * rx * Mathf.Sign(l.x), ry * 0.42f), rx * 0.62f, ry * 0.44f, lit);
                    }
            });
        }

        /// <summary>The upper half of an ellipse: a puff of smoke that lies on the deck.</summary>
        static void Puff(Ribbon rib, Vector2 c, float rx, float ry, Color color)
        {
            const int Steps = 9;
            Vector2 last = c + new Vector2(rx, 0f);
            for (int i = 1; i <= Steps; i++)
            {
                Vector2 d = KMath.Dir(180f * i / Steps), next = c + new Vector2(d.x * rx, d.y * ry);
                rib.AddTriangle(c, last, next, color, color, color);
                last = next;
            }
        }

        // ---------------------------------------------------------------------------------------- pieces in the air

        struct GlassPiece
        {
            public Vector2 p0, v;
            public float rot0, spin, tumble0, tumbleRate, size, life, delay;
            public Facet shape;
        }

        static GlassPiece Piece(Vector2 p0, Vector2 v, float size, float life, float delay = 0f) => new()
        {
            p0 = p0, v = v, size = size, life = life, delay = delay, shape = RandomFacet(),
            rot0 = Random.Range(0f, 360f), spin = Random.Range(-520f, 520f),
            tumble0 = Random.Range(0f, 6.28f), tumbleRate = Random.Range(8f, 15f),
        };

        /// <summary>
        /// Pieces <paramref name="t"/> seconds after they were thrown. They fly, fall, land on <paramref name="floorY"/>, lie there flat and get smaller at the very end.
        /// For the first <paramref name="clear"/> seconds they can be seen through.
        /// </summary>
        static void DrawPieces(Ribbon rib, Ribbon hot, GlassPiece[] pieces, float t, float floorY, float drag = 3f, float gravity = 7f, float clear = 0f, float thin = 1f)
        {
            foreach (var s in pieces)
            {
                float at = t - s.delay;
                if (at >= s.life) continue;
                at = Mathf.Max(0f, at);
                Vector2 p = Thrown(s.p0, s.v, at, drag, gravity, floorY + s.size * 0.25f);
                bool lies = p.y <= floorY + s.size * 0.25f + 1e-4f && at > 0.05f;
                float left = thin * (1f - KMath.Apply(Ease.InCubic, at / s.life));
                // on the deck it slides to rest on its flat side
                float spin = lies ? 0.35f : 1f;
                if (at < clear) { ClearFragment(rib, p, s.rot0 + s.spin * at, s.tumble0 + s.tumbleRate * at, s.size, s.shape); continue; }
                Fragment(rib, hot, p, s.rot0 + s.spin * at * spin, lies ? 1.25f : s.tumble0 + s.tumbleRate * at, s.size * left, s.shape);
            }
        }

        /// <summary>A shower of <paramref name="n"/> pieces from <paramref name="p"/> along <paramref name="dir"/>, in one effect of <paramref name="life"/> seconds.</summary>
        void GlassSpray(string name, Vector2 p, Vector2 dir, int n, float spread, float slow, float fast, float size, float life, float floorY, bool unscaled = false, float lift = 0.8f, int order = Order + 55)
        {
            float a = dir.sqrMagnitude > 1e-6f ? KMath.Ang(dir) : 90f;
            var pieces = new GlassPiece[n];
            for (int i = 0; i < n; i++)
            {
                float k = n > 1 ? i / (n - 1f) * 2f - 1f : 0f;
                Vector2 v = KMath.Dir(a + k * spread + Random.Range(-9f, 9f)) * Random.Range(slow, fast) + Vector2.up * Random.Range(0.2f, 1f) * lift;
                pieces[i] = Piece(p + Random.insideUnitCircle * (size * 3f), v, size * Random.Range(0.65f, 1.25f), life * Random.Range(0.68f, 1f));
            }
            // the light of small pieces is flat porcelain in the same layer: it needs no effect of its own
            Fleeting(name, MeshKit.Alpha, order, life, unscaled, (rib, u) => DrawPieces(rib, rib, pieces, u * life, floorY));
        }

        // ------------------------------------------------------------------------------- a move that is broken off

        int _breaks;                // how often a move of hers has been broken off
        float _brokenFor;           // real seconds since the last time
        const float Clears = 7f / 60f;

        /// <summary>She has just been struck out of a move (<see cref="TsugumiKnifeTrail"/> sees it): all that it has put into the air goes within seven frames, the hit-stop included.</summary>
        internal void TsugumiBrokenOff() { _breaks = _breaks + 1; _brokenFor = 0f; }

        internal void TsugumiBrokenFor(float seconds) => _brokenFor = _brokenFor + seconds;

        /// <summary>How far something made when <paramref name="born"/> moves had been broken off has been cleared away since: 0 while no other was, 1 when it has to be gone.</summary>
        float Cleared(int born) => born == _breaks ? 0f : Mathf.Clamp01(_brokenFor / Clears);

        /// <summary>
        /// An effect of hers that lives for <paramref name="life"/> seconds, whatever she does. Only when the move that made it is broken off does it run through what is left of its life in seven
        /// frames: glass falls fast and thins, light shrinks.
        /// </summary>
        void Fleeting(string name, Material mat, int order, float life, bool unscaled, System.Action<Ribbon, float> draw)
        {
            int born = _breaks;
            DynFx fx = null;
            fx = Dyn(name, mat, order, life, unscaled, (rib, u) =>
            {
                float cleared = Cleared(born);
                if (cleared < 1f) draw(rib, Mathf.Lerp(u, 1f, cleared));
                else if (fx != null) fx.life = Mathf.Min(fx.life, fx.t);
            });
        }

        /// <summary>An effect in two layers that share one drawing: the flat glass, and the porcelain light over it.</summary>
        void Glass(string name, int order, float life, bool unscaled, System.Action<Ribbon, Ribbon, float> draw, float heat = 2.2f)
        {
            Fleeting(name, MeshKit.Alpha, order, life, unscaled, (rib, u) => draw(rib, null, u));
            Fleeting(name + "Light", AddHDR(heat), order + 1, life, unscaled, (rib, u) => draw(null, rib, u));
        }

        /// <summary>The same for an effect that runs while <paramref name="draw"/> answers true. The glass decides, and the light goes out with it.</summary>
        void GlassTrack(string name, int order, float life, System.Func<Ribbon, Ribbon, float, bool> draw, float heat = 2.2f)
        {
            bool on = true;
            Track(name, MeshKit.Alpha, order, life, (rib, u) => on = on && draw(rib, null, u));
            Track(name + "Light", AddHDR(heat), order + 1, life, (rib, u) => on && draw(null, rib, u));
        }
    }
}
