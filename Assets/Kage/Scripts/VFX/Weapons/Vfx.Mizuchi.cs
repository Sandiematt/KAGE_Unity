using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The water everything of Mizuchi's is made of (docs/weapon-vfx/mizuchi.md): flat values with hard edges and a dark rim, as his drawings are, laid along a path. A shape lays
    /// places with a half width to either side (<see cref="Put"/>) and <see cref="Flow"/> paints them. Parts that touch lay all their rims first and their water after, so they read
    /// as one body. Shapes are worked out for a blow to the right and mirrored as they are laid (<see cref="Mirror"/>). Used within one call, on the main thread.
    /// </summary>
    internal static class MizuchiWater
    {
        /// <summary>Jet: a white core between a light and a deep edge. Lip: foam along the left side of its path, LipR along the right. Drop: one drop. Dull: water with no force in it.</summary>
        internal enum Look { Jet, Lip, LipR, Drop, Dull }
        enum Part { Rim, Whole, JetDeep, JetGlass, JetCore, LipDeep, LipGlass, LipFoam, RightDeep, RightGlass, RightFoam, DropDeep, DropFoam, DropDeepBelow, DropFoamBelow, DullFoam }

        internal static readonly Color Ink = KMath.Hex("#001428"), Deep = KMath.Hex("#0d4fae"), Body = KMath.Hex("#2f9dff"), Glass = KMath.Hex("#86ccff"), Foam = KMath.Hex("#d4f1ff"),
            Core = Color.white, DullBody = KMath.Hex("#1c6fbf"), DullFoam = KMath.Hex("#8fbfe0");
        internal const float Gravity = 9.8f, Frame = 1f / 60f;

        const int Most = 132;
        const float None = 0.0025f;                 // a width that is no longer drawn
        static readonly Vector2[] P = new Vector2[Most], N = new Vector2[Most];
        static readonly float[] A = new float[Most], B = new float[Most], Lean = new float[Most], D = new float[Most];
        static int _n;

        /// <summary>1, or -1 for a blow to the left: every x laid is multiplied by it.</summary>
        internal static float Mirror = 1f;
        /// <summary>The height of the deck while a shape that may reach it is laid: nothing goes under it. <see cref="NoDeck"/> between shapes.</summary>
        internal static float Deck = NoDeck;
        internal const float NoDeck = -1000f;

        internal static float Ramp(float from, float to, float x) { x = Mathf.InverseLerp(from, to, x); return x * x * (3f - 2f * x); }
        internal static float OutExpo(float t) => KMath.Apply(Ease.OutExpo, t);
        internal static float Root(float x) => Mathf.Sqrt(Mathf.Max(0f, x));
        /// <summary>Sine of a half turn, never under nothing: Mathf.Sin(PI) is.</summary>
        internal static float Arch(float q) => Mathf.Max(0f, Mathf.Sin(Mathf.PI * Mathf.Clamp01(q)));
        internal static float Hash(int i, float seed) => Vfx.Hash(i, seed);
        internal static float Pick(int i, float seed, float from, float to) => from + (to - from) * Vfx.Hash(i, seed);
        internal static Vector2 Perp(Vector2 v) => new(-v.y, v.x);
        internal static Vector3 Out(Vector2 p) => new(p.x * Mirror, p.y, 0f);

        /// <summary>A crest that leans forward: slow up, quick over.</summary>
        internal static float Claw(float x)
        {
            x -= Mathf.Floor(x);
            return x < 0.7f ? Ramp(0f, 0.7f, x) * Mathf.Sqrt(x) : 0.84f * (1f - Ramp(0.7f, 1f, x));
        }

        internal static void Begin() => _n = 0;

        /// <summary>The next place of the path, <paramref name="a"/> wide to its left and <paramref name="b"/> to its right. <paramref name="lean"/> pushes the left edge on along the path.</summary>
        internal static void Put(Vector2 p, float a, float b, float lean = 0f)
        {
            if (_n == Most) return;
            P[_n] = new Vector2(p.x, Mathf.Max(Deck, p.y));
            A[_n] = Mathf.Max(0f, a);
            B[_n] = Mathf.Max(0f, b);
            Lean[_n++] = lean;
        }

        /// <summary>Paints the laid path: its dark rim alone, or the water alone.</summary>
        internal static void Flow(Ribbon rib, Look look, bool ink, float edge = 0.011f, float phase = 0f)
        {
            if (_n < 2) return;
            D[0] = 0f;
            for (int i = 0; i < _n; i++)
            {
                N[i] = Perp((P[Mathf.Min(_n - 1, i + 1)] - P[Mathf.Max(0, i - 1)]).normalized);
                if (i > 0) D[i] = D[i - 1] + (P[i] - P[i - 1]).magnitude;
            }
            if (ink) { Layer(rib, Ink, Part.Rim, edge, phase); return; }
            Layer(rib, look == Look.Dull ? DullBody : Body, Part.Whole, 0f, phase);
            switch (look)
            {
                case Look.Jet:
                    Layer(rib, Deep, Part.JetDeep, 0f, phase);
                    Layer(rib, Glass, Part.JetGlass, 0f, phase);
                    Layer(rib, Core, Part.JetCore, 0f, phase);
                    break;
                case Look.Lip:
                    Layer(rib, Deep, Part.LipDeep, 0f, phase);
                    Layer(rib, Glass, Part.LipGlass, 0f, phase);
                    Layer(rib, Foam, Part.LipFoam, 0f, phase);
                    break;
                case Look.LipR:
                    Layer(rib, Deep, Part.RightDeep, 0f, phase);
                    Layer(rib, Glass, Part.RightGlass, 0f, phase);
                    Layer(rib, Foam, Part.RightFoam, 0f, phase);
                    break;
                case Look.Drop:
                    bool above = N[_n / 2].y >= 0f;         // the light is always on its upper side
                    Layer(rib, Deep, above ? Part.DropDeep : Part.DropDeepBelow, 0f, phase);
                    Layer(rib, Foam, above ? Part.DropFoam : Part.DropFoamBelow, 0f, phase);
                    break;
                case Look.Dull:
                    Layer(rib, DullFoam, Part.DullFoam, 0f, phase);
                    break;
            }
        }

        static float DropLight(int i)
        {
            float q = i / (float)(_n - 1);
            return 0.1f + 0.5f * Ramp(0.35f, 0.7f, q) * (1f - Ramp(0.88f, 1f, q));
        }

        // One flat colour between two lines along the path, broken where the water has none.
        static void Layer(Ribbon rib, Color c, Part part, float edge, float phase)
        {
            rib.Break();
            bool live = false;
            for (int i = 0; i < _n; i++)
            {
                float a = A[i], b = B[i], w = a + b;
                if (w < None)
                {
                    if (live) rib.Add(Out(P[i]), Out(P[i]), c, c);
                    live = false;
                    rib.Break();
                    continue;
                }
                if (!live && i > 0) rib.Add(Out(P[i - 1]), Out(P[i - 1]), c, c);
                live = true;
                float hi = a, lo = -b;
                switch (part)
                {
                    case Part.Rim: { float e = Mathf.Min(edge, w * 0.9f); hi = a + e; lo = -b - e; break; }
                    case Part.JetDeep: hi = -b + w * (0.2f + 0.06f * Mathf.Sin(D[i] * 17f - phase)); break;
                    case Part.JetGlass: hi = a - w * 0.06f; lo = a - w * (0.22f + 0.05f * Mathf.Sin(D[i] * 13f - phase * 1.3f)); break;
                    case Part.JetCore: hi = a - w * 0.36f; lo = -b + w * 0.34f; break;
                    case Part.LipDeep: hi = -b + w * (0.3f + 0.1f * Mathf.Sin(D[i] * 15f - phase)); break;
                    case Part.LipGlass: hi = a - w * 0.2f; lo = a - w * (0.5f + 0.08f * Mathf.Sin(D[i] * 11f + phase)); break;
                    case Part.LipFoam: lo = a - w * (0.2f + 0.16f * Mathf.Abs(Mathf.Sin(D[i] * 12f + phase))); break;
                    case Part.RightDeep: lo = a - w * (0.3f + 0.1f * Mathf.Sin(D[i] * 15f - phase)); break;
                    case Part.RightGlass: hi = -b + w * (0.5f + 0.08f * Mathf.Sin(D[i] * 11f + phase)); lo = -b + w * 0.2f; break;
                    case Part.RightFoam: hi = -b + w * (0.2f + 0.16f * Mathf.Abs(Mathf.Sin(D[i] * 12f + phase))); break;
                    case Part.DropDeep: hi = -b + w * 0.26f; break;
                    case Part.DropFoam: hi = a - w * 0.1f; lo = a - w * DropLight(i); break;
                    case Part.DropDeepBelow: lo = a - w * 0.26f; break;
                    case Part.DropFoamBelow: hi = -b + w * DropLight(i); lo = -b + w * 0.1f; break;
                    case Part.DullFoam: lo = a - w * (0.2f + 0.1f * Mathf.Sin(D[i] * 22f + phase)); break;
                }
                Vector2 left = P[i] + N[i] * hi;
                if (Lean[i] != 0f && a > 1e-4f && hi > 0f) left -= Perp(N[i]) * (Lean[i] * hi / a);
                rib.Add(Out(left), Out(P[i] + N[i] * lo), c, c);
            }
            rib.Break();
        }

        // =====================================================================================
        //  PIECES EVERY SHAPE USES
        // =====================================================================================
        /// <summary>One drop at <paramref name="p"/> flying at <paramref name="v"/>: round in front, drawn out behind it by its speed, flat on the deck.</summary>
        internal static void Drop(Ribbon rib, Vector2 p, Vector2 v, float r, float floor, bool ink)
        {
            if (r < 0.004f) return;
            Begin();
            if (p.y < floor + r * 0.6f)
            {
                for (int k = 0; k <= 8; k++)
                {
                    float s = k / 4f - 1f, w = Root(1f - s * s);
                    Put(new Vector2(p.x + s * r * 2.3f, floor + 0.01f), r * 0.45f * w, r * 0.15f * w);
                }
                Flow(rib, Look.Drop, ink, 0.007f);
                return;
            }
            float speed = v.magnitude, tail = r * (1.1f + Mathf.Min(3.2f, speed * 0.5f));
            Vector2 d = speed > 1e-4f ? v / speed : Vector2.down;
            for (int k = 0; k < 4; k++)
            {
                float s = k / 4f, w = r * 0.96f * Mathf.Pow(s, 1.25f);
                Put(p - d * (tail * (1f - s)), w, w);
            }
            for (int k = 0; k <= 6; k++)
            {
                float h = Mathf.PI * 0.5f * (1f - k / 6f), w = r * Mathf.Sin(h);
                Put(p + d * (r * Mathf.Cos(h)), w, w);
            }
            Flow(rib, Look.Drop, ink, 0.009f);
        }

        /// <summary>
        /// A tongue of water thrown from <paramref name="root"/> along <paramref name="v"/>: it runs out to <paramref name="grow"/> of its length while its root lets go at
        /// <paramref name="leave"/>, bends under its weight and carries a bead on its end.
        /// </summary>
        internal static void Tongue(Ribbon rib, Vector2 root, Vector2 v, float length, float w, float leave, float grow, float sag, Look look, bool ink, float edge = 0.010f,
            float phase = 0f, int n = 16, float curl = 0f)
        {
            if (leave >= grow || w <= 0f) return;
            Begin();
            Vector2 side = Perp(v);
            for (int i = 0; i <= n; i++)
            {
                float q = i / (float)n, z = Mathf.Lerp(leave, grow, q);
                float ww = w * Arch(Mathf.Pow(q, 0.75f)) * (1f - leave * 0.6f) * (1f + 0.12f * Mathf.Sin(q * 17f - phase));
                if (q > 0.8f) { float e = (q - 0.9f) / 0.1f; ww = Mathf.Max(ww, w * 0.42f * Root(1f - e * e) * (1f - leave * 0.5f)); }
                Put(root + v * (z * length) + side * (curl * length * z * z) + Vector2.down * (sag * z * z), ww, ww);
            }
            Flow(rib, look, ink, edge, phase);
        }

        /// <summary>A broken arc of a ring of water round the axis <paramref name="d"/>, seen from the side and pointed at both ends.</summary>
        internal static void Hoop(Ribbon rib, Vector2 c, Vector2 d, float r, float depth, float w, float from, float to, bool ink)
        {
            if (w <= 0f) return;
            Begin();
            Vector2 s = Perp(d);
            const int n = 28;
            for (int i = 0; i <= n; i++)
            {
                float q = i / (float)n, a = Mathf.Lerp(from, to, q), ww = w * (0.7f + 0.3f * Mathf.Sin(a * 3f + 1f)) * Mathf.Sqrt(Arch(q));
                Put(c + s * (r * Mathf.Sin(a)) - d * (r * depth * Mathf.Cos(a)), ww, ww);
            }
            Flow(rib, Look.Lip, ink, 0.008f);
        }
    }

    /// <summary>A handful of drops, each thrown at its own time: they slow in the air, fall, shrink, and lie flat on the deck at the end.</summary>
    internal sealed class MizuchiDrops
    {
        struct One { public Vector2 p, v; public float r, born, life; }
        readonly One[] _d;
        int _n, _next;

        internal MizuchiDrops(int most) => _d = new One[most];

        internal void Throw(Vector2 p, Vector2 v, float r, float born, float life)
        {
            _d[_next] = new One { p = p, v = v, r = r, born = born, life = life };
            _next = (_next + 1) % _d.Length;
            if (_n < _d.Length) _n++;
        }

        internal void Draw(Ribbon rib, float t, float floor, bool ink)
        {
            const float drag = 2.2f;
            for (int i = 0; i < _n; i++)
            {
                ref var o = ref _d[i];
                float s = t - o.born, u = s / o.life;
                if (u < 0f || u >= 1f) continue;
                float slow = Mathf.Exp(-drag * s);
                Vector2 at = o.p + o.v * ((1f - slow) / drag), v = o.v * slow;
                at.y = Mathf.Max(floor, at.y - 0.5f * MizuchiWater.Gravity * s * s);
                v.y -= MizuchiWater.Gravity * s;
                MizuchiWater.Drop(rib, at, v, o.r * (1f - u * u * u * u), floor, ink);
            }
        }
    }

    public partial class Vfx
    {
        // =====================================================================================
        //  MIZUCHI (MizuchiFx.cs): how her water gets onto the screen
        // =====================================================================================
        /// <summary>Over both fighters, and the dragon's near coils over that.</summary>
        internal const int MizuchiFront = Order + 30, MizuchiNear = Order + 36, MizuchiSplash = Order + 40;

        /// <summary>
        /// Draws a shape of hers for <paramref name="life"/> seconds; it gets the seconds since it began. <paramref name="real"/>: it runs on through hit-stop, as contacts do. A move
        /// that is broken off runs it out within 8 frames (<see cref="LetGo"/>), so a shape counts by the time it is given.
        /// </summary>
        internal void MizuchiShow(string name, int order, float life, bool real, System.Action<Ribbon, float> draw) =>
            Dyn(name, MeshKit.Alpha, order, life, real, (rib, u) => draw(rib, u * life));

        /// <summary>
        /// The light of a contact, four frames of it: a long thin lens along the blow and a short one across. The only thing of hers that shines. <paramref name="size"/> is the long one's
        /// half length in metres.
        /// </summary>
        internal void MizuchiFlash(Vector2 p, Vector2 d, float size)
        {
            float k = 1f;
            if (GameFeel.reduceFlash) (size, k) = (size * 0.6f, 0.45f);
            Vector2 n = MizuchiWater.Perp(d), slant = KMath.Rot(d, d.x >= 0f ? 40f : -40f);
            Dyn("MizuchiFlash", AddHDR(2.2f), Order + 60, 4f / 60f, true, (rib, u) =>
            {
                float grow = 0.55f + 0.45f * KMath.Apply(Ease.OutExpo, u * 2f), thin = 1f - u * u;
                MizuchiLens(rib, p, d, size * 1.25f * grow, size * 0.121f * thin, k);
                MizuchiLens(rib, p, n, size * 0.62f * grow, size * 0.099f * thin, k);
                MizuchiLens(rib, p, slant, size * 0.34f * grow, size * 0.066f * thin, k);
            });
        }

        static void MizuchiLens(Ribbon rib, Vector2 p, Vector2 v, float half, float w, float k)
        {
            Vector2 n = MizuchiWater.Perp(v);
            var c = new Color(1f, 1f, 1f, 0.95f * k);
            rib.Break();
            for (int i = 0; i <= 12; i++)
            {
                float q = i / 6f - 1f, ww = w * Mathf.Pow(1f - Mathf.Abs(q), 1.3f);
                rib.Add(p + v * (q * half) + n * ww, p + v * (q * half) - n * ww, c, c);
            }
            rib.Break();
        }
    }
}
