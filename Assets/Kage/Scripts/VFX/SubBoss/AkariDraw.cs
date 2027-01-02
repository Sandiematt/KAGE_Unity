using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The flat pieces and the light round Akari's rings: strands of energy, the shapes that tell one kind of ring from another, petals, bolts, rings on the deck. What lies under is drawn with ink and body colour
    /// so that it stands on a bright stage, what lies over adds light. Nothing here is allocated.
    /// </summary>
    internal static class AkariDraw
    {
        internal static readonly Color Ink = KMath.Hex("#14040C"), White = Color.white;
        /// <summary>The dark step of a tone: a third of it in ink.</summary>
        static readonly Color[] Deeps = { KMath.Hex("#8A5418"), KMath.Hex("#5C0A1E"), KMath.Hex("#A02C68"), KMath.Hex("#A8906C"), KMath.Hex("#4A1D86") };
        static readonly Color[] EchoDeeps = { KMath.Hex("#6B4C9E"), EchoPalette.UnblockableDark, KMath.Hex("#4E2A8C"), KMath.Hex("#8C7AA6"), KMath.Hex("#3A1280") };
        internal static Color Deep(RingTone tone) => (Vfx.Hollow ? EchoDeeps : Deeps)[(int)tone];
        internal static Color Body(RingTone tone) => AkariRings.Body(tone);
        /// <summary>The brightest of a tone. Crimson's second colour is its dark one, so its light is mixed here.</summary>
        internal static Color Lit(RingTone tone) => tone == RingTone.Crimson ? Vfx.Hollow ? EchoCrimsonLit : CrimsonLit : AkariRings.Edge(tone);
        static readonly Color CrimsonLit = KMath.Hex("#FF8A92"), EchoCrimsonLit = KMath.Hex("#FF86E4");

        /// <summary>What is left of a white flash with flashes reduced in the settings.</summary>
        internal static float Flash => GameFeel.reduceFlash ? 0.35f : 1f;

        internal static float Hash(int i, float seed) => Mathf.Repeat(Mathf.Sin(i * 127.1f + seed * 311.7f) * 43758.547f, 1f);

        // ------------------------------------------------------------------------------------------------ lines

        const int Most = 64;
        /// <summary>A way being drawn, and how near to us each place on it is. Whoever fills it draws it before anybody else is asked.</summary>
        internal static readonly Vector2[] P = new Vector2[Most];
        internal static readonly float[] Z = new float[Most];
        static readonly Vector2[] Q = new Vector2[Most];
        static readonly float[] QZ = new float[Most];

        static Vector2 Normal(Vector2[] p, int i, int from, int to)
        {
            Vector2 d = p[Mathf.Min(to, i + 1)] - p[Mathf.Max(from, i - 1)];
            return d.sqrMagnitude > 1e-10f ? new Vector2(-d.y, d.x).normalized : Vector2.up;
        }

        /// <summary>A strand with hard edges from place <paramref name="from"/> to <paramref name="to"/> of <paramref name="p"/>, <paramref name="h0"/> metres to each side at its beginning, <paramref name="h1"/> at its end.</summary>
        internal static void Hard(Ribbon rib, Vector2[] p, int from, int to, float h0, float h1, Color c0, Color c1, float bulge = 0f)
        {
            if (to <= from || c0.a <= 0.004f && c1.a <= 0.004f) return;
            rib.Break();
            for (int i = from; i <= to; i++)
            {
                float u = (i - from) / (float)(to - from);
                Vector2 n = Normal(p, i, from, to) * (Mathf.Lerp(h0, h1, u) * (1f + bulge * Mathf.Sin(u * Mathf.PI)));
                Color c = Color.Lerp(c0, c1, u);
                rib.Add(p[i] + n, p[i] - n, c, c);
            }
            rib.Break();
        }

        /// <summary>How light thins out: shares of the way to where it ends, and what is left of it there. A straight fall would look like a disc with an edge.</summary>
        static readonly float[] Falls = { 0f, 0.4f, 1f }, Left = { 1f, 0.15f, 0f };

        /// <summary>The same, bright in its middle and gone at its sides.</summary>
        internal static void Soft(Ribbon rib, Vector2[] p, int from, int to, float h0, float h1, Color c0, Color c1)
        {
            if (to <= from || c0.a <= 0.004f && c1.a <= 0.004f) return;
            for (int side = -1; side <= 1; side += 2)
                for (int step = 0; step < 2; step++)
                {
                    rib.Break();
                    for (int i = from; i <= to; i++)
                    {
                        float u = (i - from) / (float)(to - from);
                        Vector2 n = Normal(p, i, from, to) * (side * Mathf.Lerp(h0, h1, u));
                        Color c = Color.Lerp(c0, c1, u);
                        rib.Add(p[i] + n * Falls[step + 1], p[i] + n * Falls[step], c.WithA(c.a * Left[step + 1]), c.WithA(c.a * Left[step]));
                    }
                }
            rib.Break();
        }

        /// <summary>A straight needle with its fullest place at <paramref name="at"/> of its way.</summary>
        internal static void Needle(Ribbon rib, Vector2 a, Vector2 b, float half, Color c, float at = 0.4f)
        {
            Vector2 d = b - a;
            if (d.sqrMagnitude < 1e-7f || half <= 0f || c.a <= 0.004f) return;
            Vector2 n = new Vector2(-d.y, d.x).normalized * half, m = Vector2.Lerp(a, b, at);
            rib.AddTriangle(a, m + n, b, c, c, c);
            rib.AddTriangle(a, b, m - n, c, c, c);
        }

        /// <summary>
        /// Energy that runs through a string of rings: the way in <see cref="P"/> with its <paramref name="n"/> places is rounded off, then drawn as a dark strand, a glow, two threads that wind about each other and
        /// sparks of light running along it. With <paramref name="near"/> given, what is behind (<see cref="Z"/> below 0) goes to <paramref name="far"/> and the rest before it.
        /// </summary>
        internal static void Energy(AkariLayer far, AkariLayer near, int n, RingTone tone, float half, float strength, float time, float seed = 0f, float tail = 1f)
        {
            if (n < 2 || strength <= 0.01f || half <= 0.001f) return;
            int m = Mathf.Clamp((n - 1) * 4 + 1, 13, 29);
            for (int i = 0; i < m; i++)
            {
                float s = i / (m - 1f) * (n - 1);
                int k = Mathf.Min(n - 2, (int)s);
                Q[i] = Curve(P[Mathf.Max(0, k - 1)], P[k], P[k + 1], P[Mathf.Min(n - 1, k + 2)], s - k);
                QZ[i] = Mathf.Lerp(Z[k], Z[k + 1], s - k);
            }
            int from = 0;
            bool split = near != null && near != far;
            for (int i = 1; i <= m; i++)
            {
                if (i < m && (!split || QZ[i] < 0f == QZ[from] < 0f)) continue;
                Run(split && QZ[from] >= 0f ? near : far, from, Mathf.Min(m - 1, i), m, tone, half, strength, time, seed, tail);
                from = i;
            }
        }

        static void Run(AkariLayer to, int from, int end, int m, RingTone tone, float half, float strength, float time, float seed, float tail)
        {
            if (end <= from) return;
            float a = Mathf.Clamp01(strength);
            float U(int i) => i / (m - 1f);
            float Wide(int i) { float u = U(i); return Mathf.Lerp(tail, 1f, u) * Mathf.Min(1f, Mathf.Min(u, 1f - u) * 9f + 0.12f); }
            Hard(to.under, Q, from, end, (half + 0.012f) * Wide(from), (half + 0.012f) * Wide(end), Ink.WithA(0.55f * a), Ink.WithA(0.55f * a));
            Hard(to.under, Q, from, end, half * Wide(from), half * Wide(end), Body(tone).WithA(0.9f * a), Body(tone).WithA(0.9f * a));
            Soft(to.glow, Q, from, end, half * 5f * Wide(from), half * 5f * Wide(end), Body(tone).WithA(0.42f * a), Body(tone).WithA(0.42f * a));
            for (int thread = 0; thread < 2; thread++)
            {
                to.light.Break();
                for (int i = from; i <= end; i++)
                {
                    float u = U(i), w = Wide(i), wind = Mathf.Sin(u * m * 0.8f - time * 21f + thread * Mathf.PI + seed) + 0.5f * Mathf.Sin(u * m * 1.5f + time * 13f + seed * 3f);
                    Vector2 n = Normal(Q, i, from, end), c = Q[i] + n * (wind * half * 1.5f * w);
                    float spark = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(u * m * 0.45f - time * 15f + thread * 2.1f + seed)), 6f);
                    Color k = Color.Lerp(Lit(tone), White, 0.6f * spark).WithA(a * (0.45f + 0.55f * spark));
                    float h = half * (0.28f + 0.5f * spark) * w + 0.0015f;
                    to.light.Add(c + n * h, c - n * h, k, k);
                }
            }
            to.light.Break();
        }

        internal static Vector2 Curve(Vector2 a, Vector2 b, Vector2 c, Vector2 d, float q)
        {
            float q2 = q * q, q3 = q2 * q;
            return 0.5f * (2f * b + (c - a) * q + (2f * a - 5f * b + 4f * c - d) * q2 + (3f * b - a - 3f * c + d) * q3);
        }

        /// <summary>A jagged arc from <paramref name="a"/> to <paramref name="b"/> that jumps to a new way <paramref name="rate"/> times a second.</summary>
        internal static void Bolt(AkariLayer to, Vector2 a, Vector2 b, float half, float jag, Color body, Color hot, float strength, float time, float seed, float rate = 18f, int fork = 1)
        {
            if (strength <= 0.01f) return;
            Vector2 d = b - a;
            float len = d.magnitude;
            if (len < 0.02f) return;
            float s = seed + Mathf.Floor(time * rate + seed) * 0.713f;
            int n = Mathf.Clamp(Mathf.CeilToInt(len / 0.13f), 4, 16);
            Vector2 side = new Vector2(-d.y, d.x) / len;
            for (int i = 0; i <= n; i++)
            {
                float u = i / (float)n, e = Mathf.Min(1f, Mathf.Min(u, 1f - u) * 5f);
                P[i] = a + d * u + side * ((Hash(i, s) * 2f - 1f) * jag * e + (Hash(7, s) - 0.5f) * jag * 2.4f * Mathf.Sin(u * Mathf.PI));
            }
            Hard(to.under, P, 0, n, half * 1.5f + 0.006f, half * 0.5f + 0.004f, body.WithA(0.75f * strength), body.WithA(0.5f * strength));
            Soft(to.glow, P, 0, n, half * 8f, half * 4f, body.WithA(0.5f * strength), body.WithA(0.2f * strength));
            Hard(to.light, P, 0, n, half, half * 0.35f, hot.WithA(strength), hot.WithA(0.8f * strength));
            for (int k = 0; k < fork; k++)
            {
                int at = 1 + (int)(Hash(20 + k, s) * (n - 2));
                Vector2 p = P[at], q = p + KMath.Rot(d / len, (Hash(30 + k, s) < 0.5f ? -1f : 1f) * (25f + 35f * Hash(31 + k, s))) * (len * (0.14f + 0.16f * Hash(32 + k, s))), mid = Vector2.Lerp(p, q, 0.5f) + side * ((Hash(33 + k, s) - 0.5f) * jag * 1.6f);
                Needle(to.light, p, mid, half * 0.7f, hot.WithA(0.8f * strength), 0.1f);
                Needle(to.light, mid, q, half * 0.5f, hot.WithA(0.7f * strength), 0.1f);
            }
        }

        // ------------------------------------------------------------------------------------------------ round about a ring

        static void Edge(in Hoop h, float rad, out Vector2 on, out Vector2 out_)
        {
            float c = Mathf.Cos(rad), s = Mathf.Sin(rad);
            on = new Vector2(h.a.x * c + h.b.x * s, h.a.y * c + h.b.y * s);
            Vector2 way = new(h.b.x * c - h.a.x * s, h.b.y * c - h.a.y * s);
            out_ = new Vector2(way.y, -way.x);
            if (out_.sqrMagnitude < 1e-6f) out_ = on;
            out_.Normalize();
            if (Vector2.Dot(out_, on) < 0f) out_ = -out_;
        }

        /// <summary>The light a ring gives off, <paramref name="wide"/> metres out from its band and half as far in.</summary>
        internal static void Halo(AkariLayer far, AkariLayer near, in RingPose p, float wide, float strength)
        {
            strength *= p.alpha;
            if (strength <= 0.01f || p.r < 0.02f) return;
            var h = new Hoop(p.axis);
            Color c = p.Shine.WithA(strength);
            const int Steps = 8;
            for (int half = 0; half < 2; half++)
            {
                var rib = (half == 0 ? far : near).glow;
                for (int band = 0; band < 3; band++)
                {
                    float a = band == 2 ? 0f : wide * Falls[band], b = band == 2 ? -wide * 0.4f : wide * Falls[band + 1];
                    Color ca = c.WithA(strength * (band == 2 ? 1f : Left[band])), cb = c.WithA(band == 2 ? 0f : strength * Left[band + 1]);
                    rib.Break();
                    for (int i = 0; i <= Steps; i++)
                    {
                        Edge(h, Mathf.PI * (i / (float)Steps) * (half == 0 ? -1f : 1f), out var on, out var away);
                        Vector2 rim = p.at + on * p.r;
                        rib.Add(rim + away * a, rim + away * b, ca, cb);
                    }
                }
                rib.Break();
            }
        }

        /// <summary>
        /// Crimson's shape: a rim torn into thorns about a black heart. <paramref name="tear"/> metres is the longest thorn, and it is torn anew fifteen times a second.
        /// </summary>
        internal static void Torn(AkariLayer far, AkariLayer near, in RingPose p, float tear, float time, float seed, float heart = 0.96f)
        {
            if (p.r < 0.03f || p.alpha <= 0.02f) return;
            var h = new Hoop(p.axis);
            float s = seed + Mathf.Floor(time * 15f) * 0.37f, a = p.alpha;
            const int Thorns = 18;
            Color red = Body(RingTone.Crimson).WithA(a), dark = AkariRings.Edge(RingTone.Crimson).WithA(a);
            if (heart > 0f)
            {
                Color black = Color.black.WithA(heart * a), rim = Ink.WithA(heart * a);
                for (int i = 0; i < 20; i++) far.under.AddTriangle(p.at, p.at + h.On(Mathf.PI * i / 10f) * (p.r * 0.9f), p.at + h.On(Mathf.PI * (i + 1) / 10f) * (p.r * 0.9f), black, rim, rim);
            }
            for (int i = 0; i < Thorns; i++)
            {
                float at = (i + 0.7f * Hash(i, s)) / Thorns * Mathf.PI * 2f, wide = Mathf.PI / Thorns * (0.8f + 0.5f * Hash(i + 40, s)), tall = tear * (0.35f + 0.65f * Hash(i + 80, s));
                var to = Mathf.Sin(at) >= 0f ? near : far;
                Edge(h, at, out var on, out var away);
                Edge(h, at - wide, out var l, out _);
                Edge(h, at + wide, out var r, out _);
                Vector2 lean = (r - l).normalized * (tall * 0.55f), tip = p.at + on * p.r + away * tall + lean, a0 = p.at + l * (p.r * 0.94f), b0 = p.at + r * (p.r * 0.94f), up = away * 0.014f;
                to.under.AddTriangle(a0 - (b0 - a0).normalized * 0.014f, tip + (tip - p.at).normalized * 0.03f, b0 + (b0 - a0).normalized * 0.014f, Ink.WithA(a), Ink.WithA(a), Ink.WithA(a));
                to.under.AddTriangle(a0, tip, b0, dark, red, red);
                to.light.AddTriangle(a0 + up, tip, Vector2.Lerp(a0, b0, 0.55f) + up, red.WithA(0.55f * a), Lit(RingTone.Crimson).WithA(0.9f * a), red.WithA(0.2f * a));
            }
        }

        /// <summary>Purple's shape: a thin second ring, <paramref name="open"/> times as large as the first. At 1 it has closed.</summary>
        internal static void Lock(AkariLayer far, AkariLayer near, in RingPose p, float open, float strength, float half = 0.012f)
        {
            float r = p.r * Mathf.Max(1f, open), a = strength * p.alpha;
            if (a <= 0.01f) return;
            Circle(far, near, p.at, p.axis, r, half, p.tone, a);
            // four ticks that point where it is going
            var h = new Hoop(p.axis);
            for (int i = 0; i < 4; i++)
            {
                float at = Mathf.PI * (0.25f + 0.5f * i) + p.spin * Mathf.Deg2Rad;
                var to = Mathf.Sin(at) >= 0f ? near : far;
                Edge(h, at, out var on, out _);
                Needle(to.under, p.at + on * (r + 0.05f), p.at + on * Mathf.Max(p.r, r - 0.11f), half * 1.9f, Ink.WithA(a), 0.2f);
                Needle(to.light, p.at + on * (r + 0.04f), p.at + on * Mathf.Max(p.r, r - 0.1f), half * 1.2f, Lit(p.tone).WithA(a), 0.2f);
            }
        }

        /// <summary>A thin circle of light that is turned as a ring is.</summary>
        internal static void Circle(AkariLayer far, AkariLayer near, Vector2 at, Vector3 axis, float r, float half, RingTone tone, float strength, float glow = 1f)
        {
            if (strength <= 0.01f || r <= half) return;
            var h = new Hoop(axis);
            int steps = Mathf.Clamp(Mathf.CeilToInt(Mathf.Sqrt(r) * 12f), 8, 26);          // a large one must not show its corners
            for (int side = 0; side < 2; side++)
            {
                var to = side == 0 ? far : near;
                for (int i = 0; i <= steps; i++) P[i] = at + h.On(Mathf.PI * i / steps * (side == 0 ? -1f : 1f)) * r;
                Hard(to.under, P, 0, steps, half + 0.011f, half + 0.011f, Ink.WithA(0.6f * strength), Ink.WithA(0.6f * strength));
                Hard(to.under, P, 0, steps, half, half, Body(tone).WithA(strength), Body(tone).WithA(strength));
                Hard(to.light, P, 0, steps, half * 0.7f, half * 0.7f, Lit(tone).WithA(0.85f * strength), Lit(tone).WithA(0.85f * strength));
                if (glow > 0f) Soft(to.glow, P, 0, steps, half * 6f, half * 6f, Body(tone).WithA(0.35f * glow * strength), Body(tone).WithA(0.35f * glow * strength));
            }
        }

        /// <summary>Gold's shape: a hard glint of four points on ink, the pair along <paramref name="deg"/> the longer.</summary>
        internal static void Glint(AkariLayer to, Vector2 c, float size, float deg, RingTone tone, float strength = 1f)
        {
            if (size < 0.02f || strength <= 0.01f) return;
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < 4; i++)
                {
                    Vector2 d = KMath.Dir(deg + 90f * i), n = new(-d.y, d.x);
                    float reach = size * (i % 2 == 0 ? 1f : 0.6f), w = size * 0.1f, e = pass == 0 ? 0.014f : 0f;
                    Color k = pass == 0 ? Ink.WithA(0.9f * strength) : Lit(tone).WithA(strength);
                    Vector2 tip = c + d * (reach + e * 2.6f), foot = c + d * w;
                    to.under.AddTriangle(c, foot + n * (w + e), tip, k, k, k);
                    to.under.AddTriangle(c, tip, foot - n * (w + e), k, k, k);
                    if (pass == 1)
                    {
                        Color hot = White.WithA(0.9f * strength * Flash);
                        to.light.AddTriangle(c - d * (w * 0.4f), foot * 0.35f + c * 0.65f + n * (w * 0.55f), c + d * (reach * 0.62f), hot, hot, hot);
                        to.light.AddTriangle(c - d * (w * 0.4f), c + d * (reach * 0.62f), foot * 0.35f + c * 0.65f - n * (w * 0.55f), hot, hot, hot);
                    }
                }
        }

        // A sakura petal: a narrow claw, broad shoulders and a notch in its tip. One unit long, its middle in the origin.
        static readonly Vector2[] PetalLine =
        {
            new(-0.42f, 0f), new(-0.17f, -0.15f), new(0.06f, -0.31f), new(0.3f, -0.33f), new(0.5f, -0.17f), new(0.37f, 0f), new(0.5f, 0.17f), new(0.3f, 0.33f), new(0.06f, 0.31f), new(-0.17f, 0.15f),
        };

        /// <summary>A petal <paramref name="size"/> metres long that points along <paramref name="deg"/> and turns about its own length by <paramref name="tumble"/> radians.</summary>
        internal static void Petal(AkariLayer to, Vector2 c, float deg, float size, float tumble, Color lit, Color deep, float alpha = 1f, float light = 0.35f)
        {
            if (size < 0.012f || alpha <= 0.01f) return;
            float turn = Mathf.Cos(tumble), wide = (turn < 0f ? -1f : 1f) * Mathf.Max(0.24f, Mathf.Abs(turn)), co = Mathf.Cos(deg * Mathf.Deg2Rad), si = Mathf.Sin(deg * Mathf.Deg2Rad), edge = Mathf.Min(0.011f, size * 0.14f);
            Vector2 At(Vector2 p, float grow)
            {
                p.y *= wide;
                p *= size + grow * 2.4f;
                return c + new Vector2(p.x * co - p.y * si, p.x * si + p.y * co);
            }
            Vector2 heart = At(new Vector2(0.1f, 0f), 0f);
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < PetalLine.Length; i++)
                {
                    Color k = pass == 0 ? Ink.WithA(0.8f * alpha) : ((i < 5) == (wide > 0f) ? Color.Lerp(deep, lit, 0.45f) : lit).WithA(alpha);
                    float grow = pass == 0 ? edge : 0f;
                    Vector2 a = At(PetalLine[i], grow), b = At(PetalLine[(i + 1) % PetalLine.Length], grow);
                    to.under.AddTriangle(heart, a, b, k, k, k);
                    if (pass == 1 && light > 0f && k.g > deep.g) to.light.AddTriangle(heart, a, b, lit.WithA(light * alpha), lit.WithA(0f), lit.WithA(0f));
                }
        }

        // ------------------------------------------------------------------------------------------------ flashes and the deck

        /// <summary>A white core with its light about it.</summary>
        internal static void Core(AkariLayer to, Vector2 c, float r, Color tint, float strength)
        {
            if (strength <= 0.01f || r <= 0.01f) return;
            strength *= Flash;
            Blob(to.glow, c, r * 3f, r * 3f, tint.WithA(0.6f * strength));
            to.light.AddSoftBlob(c, r, r, White.WithA(strength), 0.42f, 18);
        }

        /// <summary>A ring of light on the deck, <paramref name="rx"/> metres to each side of <paramref name="at"/>, its line <paramref name="wide"/> metres thick.</summary>
        internal static void DeckRing(AkariLayer deck, Vector2 at, float rx, float wide, Color c, float strength, float flat = 0.17f, float ink = 0.5f)
        {
            if (strength <= 0.01f || rx <= 0.02f) return;
            const int Steps = 32;
            for (int i = 0; i <= Steps; i++)
            {
                float a = Mathf.PI * 2f * i / Steps;
                P[i] = at + new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * rx * flat);
            }
            if (ink > 0f) Oval(deck.under, at, rx, flat, wide * 0.5f + 0.012f, Ink.WithA(ink * strength));
            Oval(deck.under, at, rx, flat, wide * 0.5f, c.WithA(0.8f * strength));
            Oval(deck.light, at, rx, flat, wide * 0.32f, Color.Lerp(c, White, 0.55f).WithA(strength));
            Soft(deck.glow, P, 0, Steps, wide * 3.2f, wide * 3.2f, c.WithA(0.4f * strength), c.WithA(0.4f * strength));
        }

        /// <summary>A flat oval line: thick before us, thin behind.</summary>
        internal static void Oval(Ribbon rib, Vector2 at, float rx, float flat, float half, Color c)
        {
            const int Steps = 32;
            rib.Break();
            for (int i = 0; i <= Steps; i++)
            {
                float a = Mathf.PI * 2f * i / Steps, x = Mathf.Cos(a), y = Mathf.Sin(a), t = half * (0.75f - 0.25f * y), ty = Mathf.Max(0.004f, t * Mathf.Lerp(0.42f, 1f, Mathf.Abs(x)));
                rib.Add(at + new Vector2(x * (rx + t), y * (rx * flat + ty)), at + new Vector2(x * Mathf.Max(0f, rx - t), y * Mathf.Max(0f, rx * flat - ty)), c, c);
            }
            rib.Break();
        }

        internal static void Disc(Ribbon rib, Vector2 c, float rx, float ry, Color middle, Color rim, int seg = 28) => AkariInk.Disc(rib, c, rx, ry, middle, rim, seg);

        /// <summary>Light that lies on the deck.</summary>
        internal static void DeckGlow(AkariLayer deck, Vector2 at, float rx, Color c, float strength, float flat = 0.15f)
        {
            if (strength <= 0.01f || rx <= 0.02f) return;
            Blob(deck.glow, at, rx * 1.25f, rx * 1.25f * flat, c.WithA(strength));
        }

        /// <summary>An oval of light.</summary>
        internal static void Blob(Ribbon rib, Vector2 at, float rx, float ry, Color c, int seg = 22)
        {
            for (int step = 0; step < 2; step++)
            {
                rib.Break();
                Color a = c.WithA(c.a * Left[step + 1]), b = c.WithA(c.a * Left[step]);
                for (int i = 0; i <= seg; i++)
                {
                    float q = Mathf.PI * 2f * i / seg;
                    Vector2 d = new(Mathf.Cos(q) * rx, Mathf.Sin(q) * ry);
                    rib.Add(at + d * Falls[step + 1], at + d * Falls[step], a, b);
                }
            }
            rib.Break();
        }

        /// <summary>The air behind something fast: a wedge that thins out from <paramref name="at"/> to <paramref name="tail"/>.</summary>
        internal static void Wake(AkariLayer to, Vector2 at, Vector2 tail, float half, Color c, float strength)
        {
            if ((tail - at).sqrMagnitude < 1e-5f || strength <= 0.01f) return;
            (P[0], P[1], P[2]) = (at, Vector2.Lerp(at, tail, 0.45f), tail);
            Hard(to.under, P, 0, 2, half, half * 0.15f, c.WithA(0.5f * strength), c.WithA(0f));
            Soft(to.glow, P, 0, 2, half * 1.8f, half * 0.4f, c.WithA(0.5f * strength), c.WithA(0f));
        }
    }
}
