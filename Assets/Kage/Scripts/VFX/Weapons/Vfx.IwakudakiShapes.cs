using UnityEngine;

namespace Kage
{
    /// <summary>
    /// What Iwakudaki's effects are built from (docs/weapon-vfx/iwakudaki.md): six-sided basalt with chipped tops, cracks in the deck, low domes of dust,
    /// blunt chevrons of pressed air, a hexagon of stone that cracks. Flat faces in three greys inside an ink line, like the fighters. The gold is only ever
    /// the light inside a crack: no stone, no dust and no air is gold. Lengths are metres, times seconds. A drawing function keeps nothing and allocates nothing.
    /// </summary>
    public partial class Vfx
    {
        static readonly Color IwaInk = KMath.Hex("#0D0A0C"), IwaChar = KMath.Hex("#1E1200"), IwaEmber = KMath.Hex("#8A3405"),
            IwaGold = KMath.Hex("#FFB51F"), IwaHot = KMath.Hex("#FFF1BF"),
            IwaDust = KMath.Hex("#978B86"), IwaDustLit = KMath.Hex("#CDC1B6"), IwaDustDeep = KMath.Hex("#5F5558");

        /// <summary>The paint of one kind of stone: its shaded side, its face, its lit side, its broken edge, and the ink round it.</summary>
        internal readonly struct IwaRock
        {
            public readonly Color deep, face, lit, edge, ink;
            /// <summary>Width of the contour, metres.</summary>
            public readonly float line;

            public IwaRock(Color deep, Color face, Color lit, Color edge, Color ink, float line)
            {
                this.deep = deep; this.face = face; this.lit = lit; this.edge = edge; this.ink = ink; this.line = line;
            }

            /// <summary>The same stone set back towards <paramref name="air"/> by <paramref name="by"/> (0..1), its line <paramref name="line"/> metres.</summary>
            public IwaRock Far(Color air, float by, float line) => new(Color.Lerp(deep, air, by), Color.Lerp(face, air, by), Color.Lerp(lit, air, by),
                Color.Lerp(edge, air, by), Color.Lerp(ink, air, by), line);
        }

        internal static readonly IwaRock IwaBasalt = new(KMath.Hex("#29242C"), KMath.Hex("#4A434D"), KMath.Hex("#7C737A"), KMath.Hex("#C2B7B0"), IwaInk, 0.014f);

        /// <summary>How far the deck is tipped towards the viewer: metres up the screen for a metre of depth.</summary>
        const float IwaTilt = 0.3f;

        /// <summary>What a move has put into the air. Cut short, all of it goes within eight frames: <see cref="k"/> runs from 1 to 0.</summary>
        internal sealed class IwaAir
        {
            public float k = 1f;
            public bool cut;
            public void Tick(float real) { if (cut) k = Mathf.Max(0f, k - real * 7.5f); }
        }

        // =========================================================================================== colour

        /// <summary>A colour <paramref name="k"/> times as bright in linear light, for the bloom.</summary>
        static Color IwaBright(Color c, float k)
        {
            float g = Mathf.Pow(Mathf.Max(0f, k), 1f / 2.2f);
            return new Color(c.r * g, c.g * g, c.b * g, c.a);
        }

        /// <summary>The light in a crack: 1 white-hot, .6 gold, .25 a dull ember, 0 charred.</summary>
        static Color IwaHeat(float h)
        {
            h = Mathf.Clamp01(h);
            // brighter than white only where it is nearly white: gold that is turned up goes to lemon
            if (h > 0.6f) return IwaBright(Color.Lerp(IwaGold, IwaHot, (h - 0.6f) / 0.4f), 1.05f + 2.4f * (h - 0.6f) * (h - 0.6f) * 2.5f);
            if (h > 0.25f) return IwaBright(Color.Lerp(IwaEmber, IwaGold, (h - 0.25f) / 0.35f), 1f + 0.14f * (h - 0.25f));
            return Color.Lerp(IwaChar, IwaEmber, h * 4f);
        }

        /// <summary>How bright a contact may be: less for a player who asked for calmer flashes.</summary>
        static float IwaFlash => GameFeel.reduceFlash ? 0.45f : 1f;

        // =========================================================================================== flat faces

        static readonly Vector2[] _iwaGrown = new Vector2[24], _iwaLo = new Vector2[8], _iwaHi = new Vector2[8], _iwaRim = new Vector2[24];

        /// <summary>A flat face from its first <paramref name="n"/> corners, pushed out by <paramref name="grow"/> metres (its contour is itself, grown, in ink).</summary>
        static void IwaFace(Ribbon rib, Vector2[] p, int n, Color c, float grow = 0f)
        {
            if (n < 3 || c.a <= 0.003f) return;
            Vector2 m = Vector2.zero;
            float area = 0f;
            for (int i = 0, j = n - 1; i < n; j = i++) { m += p[i]; area += p[j].x * p[i].y - p[i].x * p[j].y; }
            m /= n;
            var q = p;
            if (grow > 0f)
            {
                q = _iwaGrown;
                float sign = area > 0f ? 1f : -1f;
                for (int i = 0; i < n; i++)
                {
                    Vector2 e0 = (p[i] - p[(i + n - 1) % n]).normalized, e1 = (p[(i + 1) % n] - p[i]).normalized;
                    Vector2 n0 = new Vector2(e0.y, -e0.x) * sign, n1 = new Vector2(e1.y, -e1.x) * sign, b = (n0 + n1).normalized;
                    q[i] = p[i] + b * (grow / Mathf.Max(0.55f, Vector2.Dot(b, n0)));
                }
            }
            for (int i = 0, j = n - 1; i < n; j = i++) rib.AddTriangle(m, q[j], q[i], c, c, c);
        }

        static void IwaQuad(Ribbon rib, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color col)
        {
            if (col.a <= 0.003f) return;
            rib.AddTriangle(a, b, c, col, col, col);
            rib.AddTriangle(a, c, d, col, col, col);
        }

        /// <summary>A place on the deck: <paramref name="x"/> metres along it and <paramref name="z"/> metres towards the viewer from <paramref name="c"/>.</summary>
        static Vector2 IwaDeck(Vector2 c, float x, float z) => new(c.x + x, c.y - z * IwaTilt);

        // =========================================================================================== stone

        /// <summary>
        /// A length of basalt: a six-sided prism on <paramref name="foot"/>, <paramref name="len"/> metres along <paramref name="up"/>, <paramref name="half"/> to each side,
        /// turned <paramref name="turn"/> degrees about its own axis. The near faces in three flat tones, a chipped top seen a little from above, nicks along its
        /// edges. <paramref name="light"/> is the side the light comes from: 1 right, -1 left.
        /// </summary>
        internal static void IwaPrism(Ribbon rib, Vector2 foot, Vector2 up, float half, float len, float turn, float seed, in IwaRock k, float light, float chip = 0.5f, float squash = 0.3f)
        {
            if (half < 0.006f || len < 0.006f) return;
            Vector2 right = new(up.y, -up.x);
            int left = 0, last = 0;
            float min = float.MaxValue, max = float.MinValue;
            for (int i = 0; i < 6; i++)
            {
                float a = (turn + 60f * i) * Mathf.Deg2Rad, wide = half * (1f - 0.16f * Hash(i, seed)), x = Mathf.Cos(a) * wide, z = Mathf.Sin(a) * wide * squash;
                Vector2 at = foot + right * x + up * z;
                _iwaLo[i] = at;
                _iwaHi[i] = at + up * Mathf.Max(len * 0.25f, len - chip * half * Hash(i + 11, seed));
                if (x < min) { min = x; left = i; }
                if (x > max) { max = x; last = i; }
            }
            // the outline: along the near foot from the left side to the right, and back over the far rim of the top
            int n = 0;
            for (int i = left; ; i = (i + 1) % 6) { _iwaRim[n++] = _iwaLo[i]; if (i == last) break; }
            for (int i = last; ; i = (i + 1) % 6) { _iwaRim[n++] = _iwaHi[i]; if (i == left) break; }
            IwaFace(rib, _iwaRim, n, k.ink, k.line);
            IwaFace(rib, _iwaHi, 6, k.ink, k.line);
            for (int i = left; i != last; i = (i + 1) % 6)
            {
                int j = (i + 1) % 6;
                float side = Mathf.Cos((turn + 60f * i + 30f) * Mathf.Deg2Rad) * light;
                Color c = side > 0.4f ? k.lit : side < -0.35f ? k.deep : k.face;
                IwaQuad(rib, _iwaLo[i], _iwaLo[j], _iwaHi[j], _iwaHi[i], c);
                if (i == left) continue;
                // the edge between two faces catches the light, and is nicked in two places
                Vector2 lo = _iwaLo[i], hi = _iwaHi[i], w = right * (light * half * 0.05f);
                IwaQuad(rib, lo, hi, hi + w, lo + w, k.lit);
                for (int m = 0; m < 2; m++)
                {
                    float at = 0.2f + 0.65f * Hash(i * 5 + m, seed), tall = half * (0.16f + 0.2f * Hash(i * 7 + m, seed));
                    Vector2 p = Vector2.Lerp(lo, hi, at);
                    rib.AddTriangle(p + up * tall, p - up * tall, p + right * (half * (m == 0 ? 0.2f : -0.17f)), k.deep, k.deep, k.deep);
                }
            }
            IwaFace(rib, _iwaHi, 6, k.edge);
            // a second plane broken into the top, away from the light
            Vector2 mid = Vector2.zero;
            for (int i = 0; i < 6; i++) mid += _iwaHi[i] / 6f;
            int far = light > 0f ? left : last;
            rib.AddTriangle(mid, _iwaHi[(far + 5) % 6], _iwaHi[far], k.lit, k.lit, k.lit);
            rib.AddTriangle(mid, _iwaHi[far], _iwaHi[(far + 1) % 6], k.lit, k.lit, k.lit);
            rib.Break();
        }

        /// <summary>One column that bursts out of the deck, stands and falls to pieces.</summary>
        internal struct IwaColumn
        {
            public Vector2 foot;
            /// <summary>Degrees it leans from upright, positive to the right.</summary>
            public float lean, half, len, turn, seed, delay;
            public int drums;
        }

        /// <summary>
        /// A column of basalt drums. <paramref name="rise"/> 0..1 of it is out of the deck; <paramref name="fall"/> is the time since it began to go, negative
        /// while it stands: the drums slide off from the top one down, turn, land and are gone. <paramref name="heat"/> lights the crack that runs up it from the foot.
        /// </summary>
        static void IwaPillar(Ribbon rib, in IwaColumn c, float rise, float fall, float heat, in IwaRock k, float light)
        {
            if (rise <= 0.01f) return;
            Vector2 up = KMath.Dir(90f - c.lean), right = new(up.y, -up.x);
            float drum = c.len / c.drums, sunk = (1f - rise) * c.len, side = c.lean >= 0f ? 1f : -1f, standing = 0f;
            for (int i = 0; i < c.drums; i++)
            {
                float lo = i * drum - sunk, hi = lo + drum;
                if (hi <= 0.01f) continue;
                float gone = fall - (c.drums - 1 - i) * 0.05f, offset = c.half * 0.11f * (Hash(i, c.seed + 3f) - 0.5f) * 2f, half = c.half * (1f - 0.05f * i);
                Vector2 foot = c.foot + up * Mathf.Max(0f, lo) + right * offset;
                if (gone <= 0f)
                {
                    IwaPrism(rib, foot, up, half, hi - Mathf.Max(0f, lo), c.turn + 9f * i, c.seed + i, k, light, i == c.drums - 1 ? 0.9f : 0.3f);
                    standing = Mathf.Max(standing, hi);
                    continue;
                }
                // it slides off the one below, turns over, and is broken small where it lands
                float vx = side * (0.5f + 1.3f * Hash(i, c.seed + 5f)) * (0.4f + 0.6f * (i + 1f) / c.drums), y = foot.y + drum * 0.5f + 0.7f * gone - 6.5f * gone * gone;
                float floor = c.foot.y + half * 0.4f, land = (0.7f + Mathf.Sqrt(0.49f + 26f * Mathf.Max(0f, foot.y + drum * 0.5f - floor))) / 13f;
                float left = 1f - Mathf.Clamp01((gone - land) / 0.12f);
                if (left <= 0.02f) continue;
                Vector2 turned = KMath.Rot(up, -side * (40f + 150f * Hash(i, c.seed + 7f)) * Mathf.Min(gone, land));
                Vector2 middle = new(foot.x + vx * Mathf.Min(gone, land) * 1.2f, Mathf.Max(floor, y));
                float size = left * (0.94f - 0.3f * Mathf.Clamp01(gone / land));
                IwaPrism(rib, middle - turned * (drum * 0.5f * size), turned, half * size, drum * size * 0.85f, c.turn + 9f * i, c.seed + i, k, light, 0.7f);
            }
            if (heat > 0.02f && standing > c.half * 0.6f) IwaVein(rib, c.foot, up, c.half, Mathf.Min(standing, c.len * 0.72f), heat, c.seed);
        }

        /// <summary>The crack that runs up a stone from its foot, one branch off it: scorched lips, gold, a white-hot thread that dies first.</summary>
        static void IwaVein(Ribbon rib, Vector2 foot, Vector2 up, float half, float len, float heat, float seed)
        {
            const int seg = 6;
            Vector2 right = new(up.y, -up.x), low = foot - up * (half * 0.24f);
            for (int layer = 0; layer < 3; layer++)
            {
                float wide = half * (layer == 0 ? 0.26f : layer == 1 ? 0.13f : 0.055f);
                rib.Break();
                for (int i = 0; i <= seg; i++)
                {
                    float s = i / (float)seg, w = wide * (1f - s) * (0.7f + 0.6f * Hash(i + 20, seed));
                    Color t = layer == 0 ? IwaChar : IwaHeat(heat * (1f - 0.45f * s) + (layer == 2 ? 0.25f * heat : -0.12f));
                    Vector2 p = IwaVeinAt(low, up, right, half, len, s, i, seed);
                    rib.Add(p + right * w, p - right * w, t, t);
                }
                rib.Break();
                Vector2 a = IwaVeinAt(low, up, right, half, len, 2f / seg, 2, seed), b = a + right * (half * 0.62f * (Hash(41, seed) > 0.5f ? 1f : -1f)) + up * (len * 0.2f);
                Color branch = layer == 0 ? IwaChar : IwaHeat(heat * 0.8f + (layer == 2 ? 0.25f * heat : -0.12f));
                rib.AddTriangle(a + up * (wide * 0.8f), a - up * (wide * 0.8f), b, branch, branch, branch);
            }
            rib.Break();
        }

        static Vector2 IwaVeinAt(Vector2 low, Vector2 up, Vector2 right, float half, float len, float s, int i, float seed) =>
            low + up * (len * s) + right * (half * 0.95f * (Hash(i, seed + 1f) - 0.5f));

        static readonly Vector2[] _iwaPlate = new Vector2[6], _iwaSide = new Vector2[6];

        /// <summary>
        /// A broken plate of the deck round <paramref name="c"/>, <paramref name="a"/> and <paramref name="b"/> from its middle to its sides, <paramref name="thick"/>
        /// the way its broken edge shows. Five corners, none of them square.
        /// </summary>
        static void IwaPlate(Ribbon rib, Vector2 c, Vector2 a, Vector2 b, Vector2 thick, float seed, in IwaRock k, Color top)
        {
            if (a.sqrMagnitude < 1e-5f || b.sqrMagnitude < 1e-6f) return;
            const int n = 5;
            for (int i = 0; i < n; i++)
            {
                float t = (i * 72f + 18f + 34f * (Hash(i, seed) - 0.5f)) * Mathf.Deg2Rad, r = 0.84f + 0.3f * Hash(i + 9, seed);
                _iwaPlate[i] = c + a * (Mathf.Cos(t) * r) + b * (Mathf.Sin(t) * r);
                _iwaSide[i] = _iwaPlate[i] + thick;
            }
            IwaFace(rib, _iwaSide, n, k.ink, k.line);
            IwaFace(rib, _iwaPlate, n, k.ink, k.line);
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                IwaQuad(rib, _iwaPlate[i], _iwaPlate[j], _iwaSide[j], _iwaSide[i], k.deep);
            }
            IwaFace(rib, _iwaPlate, n, top);
            rib.Break();
        }

        // =========================================================================================== the deck

        /// <summary>
        /// A fissure on the deck from <paramref name="c"/>, <paramref name="len"/> metres along <paramref name="ang"/> degrees of the deck's own plane (0 right, 90
        /// towards the viewer), <paramref name="half"/> wide at its root. <paramref name="open"/> of its length has run (0..1), and it stands
        /// <paramref name="wide"/> open (0..1). A lit lip on its far side, a black gap, and in it the light by its heat.
        /// </summary>
        static void IwaFissure(Ribbon rib, Vector2 c, float ang, float len, float half, float open, float wide, float heat, float seed, float from = 0f)
        {
            if (open <= from + 0.02f || wide <= 0.02f) return;
            const int seg = 8;
            float ax = Mathf.Cos(ang * Mathf.Deg2Rad), az = Mathf.Sin(ang * Mathf.Deg2Rad);
            for (int layer = 0; layer < 4; layer++)
            {
                rib.Break();
                for (int i = 0; i <= seg; i++)
                {
                    float s = Mathf.Lerp(from, open, i / (float)seg);
                    float key = s * seg, jag = Mathf.Lerp(Hash(Mathf.FloorToInt(key), seed), Hash(Mathf.FloorToInt(key) + 1, seed), key - Mathf.Floor(key)) - 0.5f;
                    float off = (s <= 0.001f ? 0f : jag) * 0.3f * Mathf.Min(len, 1.1f), taper = (1f - s * s) * (i == seg ? 0f : 1f) * (0.65f + 0.7f * Hash(i + 31, seed));
                    float w = half * wide * taper * (layer == 0 ? 1.25f : layer == 1 ? 1f : layer == 2 ? 0.66f : 0.27f);
                    Vector2 p = IwaDeck(c, ax * s * len - az * off, az * s * len + ax * off);
                    // across it: on the tipped deck, but never thinner than the eye can hold
                    Vector2 across = new Vector2(-az, -ax * 0.5f) * w;
                    if (layer == 0) p += new Vector2(0f, 0.011f * wide);
                    Color t = layer == 0 ? IwaBasalt.lit : layer == 1 ? IwaChar : IwaHeat(heat * (1f - 0.4f * s) + (layer == 3 ? 0.3f * heat : -0.1f));
                    if (layer == 3 && heat < 0.3f) t = IwaHeat(heat * 0.8f);
                    rib.Add(p + across, p - across, t, t);
                }
            }
            rib.Break();
        }

        /// <summary>A web of fissures out of <paramref name="c"/>: <paramref name="arms"/> of them round it, longest along the deck, some of them joined.</summary>
        static void IwaWeb(Ribbon rib, Vector2 c, float radius, int arms, float open, float wide, float heat, float seed, float half = 0.085f)
        {
            // two arms in three are joined to the next by a short crack, once, somewhere between a third and two thirds out
            for (int i = 0; i < arms; i++)
            {
                if (Hash(i + 50, seed) < 0.36f) continue;
                float at = 0.34f + 0.26f * Hash(i + 60, seed), shown = Mathf.Clamp01((open - at) * 5f) * wide;
                if (shown <= 0.02f) continue;
                Vector2 p = IwaWebAt(c, radius, arms, i, at, seed), q = IwaWebAt(c, radius, arms, i + 1, at * (0.72f + 0.4f * Hash(i + 70, seed)), seed);
                Vector2 n = new Vector2(p.y - q.y, q.x - p.x).normalized * (half * 0.42f * shown), m = (p + q) * 0.5f + n * (4f * (Hash(i + 90, seed) - 0.5f));
                for (int layer = 0; layer < 2; layer++)
                {
                    float w = layer == 0 ? 1f : 0.5f;
                    Color t = layer == 0 ? IwaChar : IwaHeat(heat * 0.75f);
                    rib.Break();
                    rib.Add(p + n * (w * 0.7f), p - n * (w * 0.7f), t, t);
                    rib.Add(m + n * (w * 1.2f), m - n * (w * 1.2f), t, t);
                    rib.Add(q, q, t, t);
                }
            }
            for (int i = 0; i < arms; i++)
            {
                float ang = IwaArm(arms, i, seed);
                float len = radius * (0.62f + 0.38f * Hash(i + 3, seed)) * (0.62f + 0.38f * Mathf.Abs(Mathf.Cos(ang * Mathf.Deg2Rad)));
                IwaFissure(rib, c, ang, len, half * (0.8f + 0.5f * Hash(i + 5, seed)), open, wide, heat, seed + i);
            }
        }

        static float IwaArm(int arms, int i, float seed) => 360f * i / arms + (Hash(i % arms + 13, seed) - 0.5f) * 200f / arms;

        static Vector2 IwaWebAt(Vector2 c, float radius, int arms, int i, float s, float seed)
        {
            float a = IwaArm(arms, i, seed) * Mathf.Deg2Rad;
            return IwaDeck(c, Mathf.Cos(a) * radius * s, Mathf.Sin(a) * radius * s);
        }

        // =========================================================================================== dust

        /// <summary>
        /// Dust that rolls out low in a dome from <paramref name="c"/> on the deck and is gone from the middle outwards: <paramref name="u"/> 0..1 of its life,
        /// <paramref name="reach"/> metres to each side at the end. <paramref name="lean"/> (-1..1) throws more of it to one side.
        /// </summary>
        static void IwaDome(Ribbon rib, Vector2 c, float reach, float height, float u, float seed, float lean = 0f, float a = 1f)
        {
            if (u >= 1f || u < 0f || reach <= 0.01f) return;
            const int lobes = 11;
            float outward = KMath.Apply(Ease.OutCubic, u), wide = reach * Mathf.Lerp(0.22f, 1f, outward);
            float high = height * Mathf.Lerp(0.5f, 1f, KMath.Apply(Ease.OutExpo, Mathf.Clamp01(u * 3f))) * (1f - 0.62f * u * u);
            for (int pass = 0; pass < 3; pass++)
            {
                Color col = (pass == 0 ? IwaDustDeep : pass == 1 ? IwaDustLit : IwaDust).WithA(a);
                for (int i = 0; i < lobes; i++)
                {
                    float s = (i + 0.5f * (Hash(i + 21, seed) - 0.5f)) / (lobes - 1f) * 2f - 1f, crown = Mathf.Sqrt(Mathf.Max(0f, 1f - s * s)), way = s < 0f ? -1f : 1f;
                    // the middle thins first: what is left are two rolls running out along the deck
                    float go = Mathf.Clamp01((u - 0.2f - 0.45f * Mathf.Abs(s) - 0.12f * Hash(i, seed)) / 0.32f);
                    float r = high * (0.3f + 0.42f * Hash(i + 4, seed)) * (0.8f + 0.3f * Mathf.Abs(s)) * (0.75f + 0.5f * Mathf.Min(1f, u * 4f)), sunk = KMath.Apply(Ease.InQuad, go);
                    if (r < 0.012f || sunk > 0.97f) continue;
                    // it settles: a lump that goes lies down into the deck, wider and flatter, and is never a ball
                    Vector2 at = c + new Vector2(wide * s * (1f + 0.45f * lean * way), high * 0.6f * crown * (1f - 0.55f * u) * (1f - sunk) + r * (0.3f - 1.32f * sunk));
                    // three passes over all the lumps: the shade round them, the light along their upper edge, the body over both
                    if (pass == 0) IwaLobe(rib, at, r, c.y, col);
                    else if (pass == 1) IwaLobe(rib, at + new Vector2(way * r * 0.03f, r * 0.02f), r * 0.9f, c.y, col);
                    else IwaLobe(rib, at + new Vector2(-way * r * 0.09f, -r * 0.13f), r * 0.84f, c.y, col);
                }
            }
            rib.Break();
        }

        // A round lump cut off flat at the deck.
        static void IwaLobe(Ribbon rib, Vector2 c, float r, float floor, Color col)
        {
            const int seg = 14;
            Vector2 last = Vector2.zero, mid = new(c.x, Mathf.Max(c.y, floor));
            for (int i = 0; i <= seg; i++)
            {
                float a = i * Mathf.PI * 2f / seg;
                Vector2 p = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                if (p.y < floor) p.y = floor;
                if (i > 0) rib.AddTriangle(mid, last, p, col, col, col);
                last = p;
            }
        }

        // =========================================================================================== pressed air

        /// <summary>
        /// One compression front: a chevron with a flat nose, as the hammer's face is flat, <paramref name="span"/> to each side and <paramref name="sweep"/> metres swept
        /// back, <paramref name="thick"/> through at the nose and nothing at the tips.
        /// </summary>
        static void IwaChevron(Ribbon rib, Vector2 nose, Vector2 dir, float span, float sweep, float thick, Color col, float grow = 0f)
        {
            if (thick + grow <= 0.002f || span <= 0.01f) return;
            Vector2 n = new(-dir.y, dir.x), front = nose + dir * grow, back = nose - dir * (thick + grow);
            Vector2 wing = n * (span + grow * 2f), heel = nose - dir * (sweep + grow);
            float flat = span * 0.34f;
            rib.Break();
            rib.Add(heel + wing, heel + wing, col, col);
            rib.Add(front + n * (flat + grow), back + n * (flat * 0.82f), col, col);
            rib.Add(front - n * (flat + grow), back - n * (flat * 0.82f), col, col);
            rib.Add(heel - wing, heel - wing, col, col);
            rib.Break();
        }

        /// <summary>
        /// A hexagon of stone face-on, his own sign, cracked into six from where it was struck: <paramref name="r"/> its size, <paramref name="gap"/> how far the pieces stand apart
        /// (0..1), <paramref name="fall"/> how far they have dropped, metres, <paramref name="left"/> what is left of each. <paramref name="hot"/> 0..1 turns the stone to light,
        /// <paramref name="seam"/> is the heat in the cracks while the pieces still hang together.
        /// </summary>
        static void IwaTablet(Ribbon rib, Vector2 c, float r, float spin, float gap, float fall, float left, float hot, float seam, float seed)
        {
            if (r * left <= 0.012f) return;
            // it breaks from where it was struck, not from its middle, so no two pieces are alike
            Vector2 struck = c + KMath.Dir(360f * Hash(31, seed)) * (r * 0.34f);
            if (seam > 0.5f)                                // light, or nothing: a cooled seam has no colour of its own
            {
                for (int i = 0; i < 6; i++) _iwaRim[i] = IwaTabletAt(c, r * 0.95f, spin, i, seed);
                IwaFace(rib, _iwaRim, 6, IwaInk, 0.014f);
                IwaFace(rib, _iwaRim, 6, IwaHeat(seam));
            }
            for (int i = 0; i < 6; i++)
            {
                Vector2 d = KMath.Dir(spin + 60f * i + 30f), a = IwaTabletAt(c, r, spin, i, seed), b = IwaTabletAt(c, r, spin, i + 1, seed), heart = struck + d * (r * 0.05f), m = (a + b + heart) / 3f;
                float own = Hash(i + 20, seed), turn = 260f * fall * (own - 0.5f);
                Vector2 to = m + d * (gap * r) - new Vector2(0f, fall * (0.55f + 0.9f * own));
                _iwaRim[0] = to + KMath.Rot(heart - m, turn) * left; _iwaRim[1] = to + KMath.Rot(a - m, turn) * left; _iwaRim[2] = to + KMath.Rot(b - m, turn) * left;
                IwaFace(rib, _iwaRim, 3, IwaInk, 0.012f);
                Color stone = d.y > 0.35f ? IwaBasalt.lit : d.y > -0.35f ? IwaBasalt.face : IwaBasalt.deep, light = IwaBright(IwaHot, 1f + 1.2f * hot * IwaFlash);
                IwaFace(rib, _iwaRim, 3, Color.Lerp(stone, light, hot));
                // its broken outer edge
                IwaQuad(rib, _iwaRim[1], _iwaRim[2], Vector2.Lerp(_iwaRim[2], _iwaRim[0], 0.17f), Vector2.Lerp(_iwaRim[1], _iwaRim[0], 0.17f), Color.Lerp(d.y > -0.35f ? IwaBasalt.edge : IwaBasalt.face, light, hot));
            }
            rib.Break();
        }

        static Vector2 IwaTabletAt(Vector2 c, float r, float spin, int i, float seed) => c + KMath.Dir(spin + 60f * i + 22f * (Hash(i % 6 + 12, seed) - 0.5f)) * (r * (0.86f + 0.24f * Hash(i % 6, seed)));

        /// <summary>
        /// Six broken pieces of a ring of stone thrown apart from <paramref name="c"/>, a hexagon as the columns are: <paramref name="r"/> their distance,
        /// <paramref name="thick"/> their size, <paramref name="spin"/> degrees. Those along <paramref name="dir"/> fly further. The light is on the broken inner side.
        /// </summary>
        static void IwaHexagon(Ribbon rib, Vector2 c, Vector2 dir, float r, float thick, float spin, float heat, float seed, in IwaRock k)
        {
            if (thick <= 0.008f) return;
            for (int i = 0; i < 6; i++)
            {
                Vector2 d = KMath.Dir(spin + 60f * i), n = new(-d.y, d.x);
                float far = r * (1f + 0.42f * Vector2.Dot(d, dir)), half = (r * 0.44f + thick * 0.3f) * (0.82f + 0.3f * Hash(i, seed));
                Vector2 m = c + d * far + dir * (r * 0.18f), t = n * half;
                _iwaRim[0] = m + t - d * (thick * 0.1f); _iwaRim[1] = m + t * 0.72f + d * (thick * 0.55f);
                _iwaRim[2] = m - t * 0.78f + d * (thick * 0.62f); _iwaRim[3] = m - t;
                _iwaRim[4] = m - t * 0.55f - d * (thick * 0.42f); _iwaRim[5] = m + t * 0.5f - d * (thick * 0.36f);
                IwaFace(rib, _iwaRim, 6, k.ink, k.line);
                IwaFace(rib, _iwaRim, 6, d.y > 0.3f ? k.lit : k.face);
                Vector2 bevel = d * (thick * 0.2f);
                IwaQuad(rib, _iwaRim[1], _iwaRim[2], _iwaRim[2] - bevel, _iwaRim[1] - bevel, d.y > -0.3f ? k.edge : k.deep);
                if (heat <= 0.05f) continue;
                Vector2 glow = d * (thick * 0.2f * heat);
                IwaQuad(rib, _iwaRim[4], _iwaRim[5], _iwaRim[5] + glow, _iwaRim[4] + glow, IwaHeat(heat));
            }
            rib.Break();
        }

        /// <summary>The Legendary tier's sign: a ring of small bright slips whose hue runs round the wheel. An accent alone, so they are few and small.</summary>
        static void IwaPrisms(Ribbon rib, Vector2 c, float r, float size, float turn, int n, float hue, float a, float squash = 1f)
        {
            for (int i = 0; i < n; i++)
            {
                float t = turn + 360f * i / n, s = size * (i % 2 == 0 ? 1f : 0.62f);
                Vector2 d = KMath.Dir(t), p = c + new Vector2(d.x, d.y * squash) * (r * (i % 2 == 0 ? 1f : 0.86f)), m = new(-d.y, d.x);
                Color col = IwaBright(Color.HSVToRGB(Mathf.Repeat(hue + i / (float)n, 1f), 0.55f, 1f), 1.5f).WithA(a);
                IwaQuad(rib, p + d * s, p + m * (s * 0.34f), p - d * (s * 0.8f), p - m * (s * 0.34f), col);
            }
            rib.Break();
        }
    }
}
