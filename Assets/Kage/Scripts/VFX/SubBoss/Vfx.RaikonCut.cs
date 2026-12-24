using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The path a blade or a boot was drawn along, and the flat cut painted on it (SAN-210): a blood-black outline, a crimson body and a white-hot
    /// outer edge, hard-edged like his drawings. The sheet turns the sword by up to 160° between two pictures, so the path swings round the
    /// grip between them and is then rounded over its whole length: it has no corners. Every place on it ages from the moment the blade passed. The cut is eaten
    /// from its tail, breaks into teeth and ends in a point. It gets narrower instead of more transparent, so it never turns into grey glass.
    /// Nothing is allocated once it is made.
    /// </summary>
    internal sealed class CutPath
    {
        /// <summary>How a path is painted. Widths and lengths in metres, times in seconds.</summary>
        internal struct Style
        {
            /// <summary>The body's full width, its share when the point runs along itself (a thrust), and the longest path shown.</summary>
            public float width, thrust, length;
            /// <summary>How long the head lives after the blade passed. The tail lives 60 % of it.</summary>
            public float life;
            /// <summary>The white edge's share of the width.</summary>
            public float core;
            public Color body, echo;
            /// <summary>The lightning beside the edge: how far it jumps. 0 for none.</summary>
            public float jag;
        }

        struct Sample { public Vector2 grip, tip; public float time; }
        struct Node { public Vector2 tip, grip; public float time, speed; }

        const int MaxSamples = 40, Fine = 10, N = 48;
        const float Slow = 4f, Fast = 13f;                    // m/s of the point: a drifting blade leaves nothing, a cut the whole width

        readonly Sample[] _s = new Sample[MaxSamples];
        int _n;
        float _end = -1f;

        // Worked out and used within one call, on the main thread.
        static readonly Node[] Dense = new Node[(MaxSamples - 1) * Fine + 1];
        static readonly float[] Along = new float[Dense.Length];
        static readonly Node[] A = new Node[N], B = new Node[N];
        static readonly Vector2[] Across = new Vector2[N];
        static readonly float[] Width = new float[N], Age = new float[N];

        internal int Count => _n;
        internal bool Open => _n > 0 && _end < 0f;
        internal Vector2 Tip => _s[_n - 1].tip;
        /// <summary>The point's last step.</summary>
        internal Vector2 Way => _n > 1 ? _s[_n - 1].tip - _s[_n - 2].tip : Vector2.zero;
        internal float LastTime => _s[_n - 1].time;
        /// <summary>Metres the point has travelled.</summary>
        internal float Travel { get; private set; }

        internal void Clear() { _n = 0; _end = -1f; Travel = 0f; }
        internal void End(float now) { if (Open) _end = now; }

        /// <summary>
        /// Whether a weapon that goes on from (<paramref name="g1"/>, <paramref name="t1"/>) to (<paramref name="g2"/>, <paramref name="t2"/>) is in the same swing as before. The blade's own
        /// turn says so: a point that comes over the top and drops changes its way sharply and is still one cut. Only a blade that hardly turns goes by the way of its point.
        /// </summary>
        internal static bool SameSwing(Vector2 g0, Vector2 t0, Vector2 g1, Vector2 t1, Vector2 g2, Vector2 t2)
        {
            Vector2 r0 = t0 - g0, r1 = t1 - g1, r2 = t2 - g2;
            if (Mathf.Min(r0.magnitude, Mathf.Min(r1.magnitude, r2.magnitude)) > 0.6f)
            {
                float before = Vector2.SignedAngle(r0, r1), now = Vector2.SignedAngle(r1, r2);
                if (Mathf.Abs(before) > 8f && Mathf.Abs(now) > 8f) return before * now > 0f;
            }
            Vector2 a = t1 - t0, b = t2 - t1;
            return Vector2.Dot(a, b) > 0.5f * a.magnitude * b.magnitude;
        }

        /// <summary>The next place of the weapon. False, and nothing kept, when it turned back: that is the next cut.</summary>
        internal bool Add(Vector2 grip, Vector2 tip, float time)
        {
            if (_n > 0)
            {
                Vector2 step = tip - _s[_n - 1].tip;
                float far = step.magnitude;
                if (far < 0.03f) return true;
                if (_n > 1 && !SameSwing(_s[_n - 2].grip, _s[_n - 2].tip, _s[_n - 1].grip, _s[_n - 1].tip, grip, tip)) return false;
                Travel += far;
            }
            if (_n == MaxSamples)
            {
                _n--;
                System.Array.Copy(_s, 1, _s, 0, _n);
            }
            _s[_n++] = new Sample { grip = grip, tip = tip, time = time };
            return true;
        }

        /// <summary>Whether every part of it has faded.</summary>
        internal bool Gone(float now, float life) => _n == 0 || now - _s[_n - 1].time > life;

        /// <summary>Works the path out into <see cref="A"/>. False when it is too short to be a cut.</summary>
        bool Shape(float floor, float length)
        {
            if (_n < 2) return false;
            int n = 0;
            for (int k = 0; k + 1 < _n; k++)
            {
                var a = _s[k];
                var b = _s[k + 1];
                Vector2 ra = a.tip - a.grip, rb = b.tip - b.grip;
                float la = ra.magnitude, lb = rb.magnitude, dt = Mathf.Max(1f / 120f, b.time - a.time);
                float angle = KMath.Ang(ra), turn = Mathf.DeltaAngle(angle, KMath.Ang(rb));
                // A blade that points at the camera has no angle worth following.
                bool swing = Mathf.Min(la, lb) > 0.6f && Mathf.Abs(turn) > 10f;
                float speed = Mathf.Max((b.tip - a.tip).magnitude, swing ? Mathf.Abs(turn) * Mathf.Deg2Rad * lb : 0f) / dt;
                for (int i = 0; i < Fine; i++)
                {
                    float t = i / (float)Fine;
                    Vector2 grip = Vector2.Lerp(a.grip, b.grip, t);
                    Dense[n++] = new Node
                    {
                        grip = grip, time = Mathf.Lerp(a.time, b.time, t), speed = speed,
                        tip = swing ? grip + KMath.Dir(angle + turn * t) * Mathf.Lerp(la, lb, t) : Vector2.Lerp(a.tip, b.tip, t),
                    };
                }
            }
            var last = _s[_n - 1];
            Dense[n] = new Node { grip = last.grip, tip = last.tip, time = last.time, speed = Dense[n - 1].speed };
            n++;
            Along[0] = 0f;
            for (int i = 1; i < n; i++) Along[i] = Along[i - 1] + (Dense[i].tip - Dense[i - 1].tip).magnitude;
            float total = Along[n - 1];
            if (total < 0.3f) return false;

            float start = Mathf.Max(0f, total - length);
            int j = 0;
            for (int i = 0; i < N; i++)
            {
                float at = Mathf.Lerp(start, total, i / (N - 1f));
                while (j < n - 2 && Along[j + 1] < at) j++;
                float t = Mathf.InverseLerp(Along[j], Along[j + 1], at);
                var a = Dense[j];
                var b = Dense[j + 1];
                A[i] = new Node { tip = Vector2.Lerp(a.tip, b.tip, t), grip = Vector2.Lerp(a.grip, b.grip, t), time = Mathf.Lerp(a.time, b.time, t), speed = Mathf.Lerp(a.speed, b.speed, t) };
            }

            // A level cut comes round between him and the camera: bow the straight line between two level pictures towards the viewer.
            Vector2 chord = A[N - 1].tip - A[0].tip, hand = A[N - 1].grip - A[0].grip;
            float wide = Mathf.Abs(chord.x);
            float level = Mathf.InverseLerp(0.8f, 1.5f, wide) * Mathf.InverseLerp(0.5f, 0.3f, Mathf.Abs(chord.y) / Mathf.Max(0.01f, wide)) *
                Mathf.InverseLerp(1.4f, 1.15f, (total - start) / Mathf.Max(0.01f, chord.magnitude)) * Mathf.InverseLerp(0.85f, 0.65f, Mathf.Abs(hand.x) / Mathf.Max(0.01f, wide));
            for (int i = 1; i < N - 1; i++)
            {
                A[i].tip.y -= level * 0.17f * wide * Mathf.Sin(i / (N - 1f) * Mathf.PI);
            }
            for (int i = 0; i < N; i++) A[i].tip.y = Mathf.Max(floor, A[i].tip.y);

            // Round it, between the ends.
            var from = A;
            var to = B;
            for (int pass = 0; pass < 12; pass++)
            {
                (to[0], to[N - 1]) = (from[0], from[N - 1]);
                for (int i = 1; i < N - 1; i++)
                {
                    var a = from[i - 1];
                    var b = from[i];
                    var c = from[i + 1];
                    to[i] = new Node
                    {
                        tip = 0.25f * a.tip + 0.5f * b.tip + 0.25f * c.tip, grip = 0.25f * a.grip + 0.5f * b.grip + 0.25f * c.grip,
                        time = b.time, speed = 0.25f * a.speed + 0.5f * b.speed + 0.25f * c.speed,
                    };
                }
                (from, to) = (to, from);
            }
            return true;       // an even number of passes ends in A
        }

        /// <summary>
        /// Paints it as it is at <paramref name="now"/>: outline, body and lightning into <paramref name="ink"/> (alpha), the hot edge into <paramref name="hot"/> (additive). It grows in with its
        /// length, from nothing at <paramref name="grown"/> metres to its full width at twice that, so the first drawings of a swing leave no flag on the point.
        /// </summary>
        internal void Draw(Ribbon ink, Ribbon hot, float now, in Style style, float floor, float flare = 0f, float seed = 0f, float grown = 0.25f)
        {
            float whole = Smooth(grown, grown * 2f, Travel);
            if (whole <= 0f || Gone(now, style.life) || !Shape(floor, style.length)) return;
            float closed = Open ? 0f : Mathf.Clamp01((now - _end) / 0.06f);
            int first = -1;
            for (int i = 0; i < N; i++)
            {
                float u = i / (N - 1f);
                Vector2 track = A[Mathf.Min(N - 1, i + 1)].tip - A[Mathf.Max(0, i - 1)].tip, inward = A[i].grip - A[i].tip;
                track = track.sqrMagnitude > 1e-10f ? track.normalized : Vector2.right;
                Vector2 across = new(-track.y, track.x);
                float side = Vector2.Dot(across, inward);
                if (side < 0f) (across, side) = (-across, -side);
                side /= Mathf.Max(0.01f, inward.magnitude);
                Across[i] = across;
                Age[i] = (now - A[i].time) / (style.life * (0.6f + 0.4f * u));
                if (Age[i] >= 1f) { first = -1; continue; }
                if (first < 0) first = i;
                float a = Mathf.Max(0f, Age[i]);
                float tail = Smooth(0f, 0.5f, u - first / (N - 1f) + 0.02f), point = 1f - Smooth(0.8f, 1f, u) * Mathf.Lerp(0.8f, 1f, closed);
                float tooth = Mathf.Abs(Mathf.Repeat(u * 6.5f + seed, 1f) * 2f - 1f);
                Width[i] = whole * style.width * Mathf.Lerp(style.thrust, 1f, Smooth(0.15f, 0.7f, side)) * tail * point * Smooth(Slow, Fast, A[i].speed) *
                    (1f - a * a) * (1f - 0.75f * Smooth(0.25f, 0.9f, a) * tooth);
            }
            if (first < 0 || N - first < 3) return;

            const float Outline = 0.022f;
            ink.Break();
            for (int i = first; i < N; i++)
            {
                float edge = Mathf.Min(Outline, Width[i] * 0.6f);
                Band(ink, i, -edge, Width[i] + edge * 1.4f, Vfx.BloodBlack);
            }
            ink.Break();
            for (int i = first; i < N; i++) Band(ink, i, 0f, Width[i], style.body);
            // a hair-thin second line inside the cut, the way he and Kage are drawn moving fast
            float from = Mathf.Lerp(first / (N - 1f), 1f, 0.3f);
            ink.Break();
            for (int i = first; i < N; i++)
            {
                float u = i / (N - 1f);
                if (u < from || u > 0.9f || style.echo.a <= 0f) continue;
                float thin = 0.014f * Mathf.Sin(Mathf.InverseLerp(from, 0.9f, u) * Mathf.PI) * (1f - Mathf.Clamp01(Age[i])) * Smooth(0.03f, 0.09f, Width[i]);
                float at = Width[i] * 1.45f + 0.03f;
                Band(ink, i, at - thin, at + thin, style.echo);
            }
            hot.Break();
            for (int i = first; i < N; i++)
            {
                float u = i / (N - 1f);
                float w = Width[i] * Mathf.Min(0.95f, style.core * (1f + 0.6f * flare)) * Smooth(0.15f, 0.8f, u) * (1f - Mathf.Clamp01(Age[i]));
                Band(hot, i, 0f, w, Color.white);
            }
            if (style.jag <= 0f) return;

            // the storm beside the edge, on a new path every 3 frames
            int strike = Mathf.FloorToInt(now / Vfx.RestrikeSeconds);
            float left = 1f - Mathf.Clamp01(Age[N - 1] * 1.15f);
            if (left <= 0f) return;
            for (int layer = 0; layer < 3; layer++)
            {
                var rib = layer == 2 ? hot : ink;
                rib.Break();
                Color c = layer == 0 ? Vfx.BloodBlack : layer == 1 ? Vfx.Crimson : Color.white;
                float half = (layer == 0 ? 0.024f : layer == 1 ? 0.013f : 0.005f) * left;
                for (int i = Mathf.Max(first, N / 3); i < N; i += 3)
                {
                    if (Width[i] < 0.02f) { rib.Break(); continue; }
                    float jump = Vfx.Hash(i + strike * 41, seed);
                    float off = (0.02f + jump * style.jag) * (Vfx.Hash(i * 7 + strike, seed) < 0.75f ? -1f : 1.3f);
                    Band(rib, i, off - half, off + half, c, centred: false);
                }
            }
        }

        // From o0 to o1 metres across the path, towards the hand. A thrust has no hand side: it lies on its path.
        static void Band(Ribbon rib, int i, float o0, float o1, Color c, bool centred = true)
        {
            Vector2 p = A[i].tip, n = Across[i];
            if (centred)
            {
                Vector2 inward = A[i].grip - A[i].tip;
                p -= n * (0.5f * Width[i] * (1f - Smooth(0.15f, 0.7f, Vector2.Dot(n, inward) / Mathf.Max(0.01f, inward.magnitude))));
            }
            rib.Add(p + n * o0, p + n * o1, c, c);
        }

        static float Smooth(float from, float to, float x) { x = Mathf.InverseLerp(from, to, x); return x * x * (3f - 2f * x); }
    }

    /// <summary>
    /// The flat pieces of Raikon's effects (SAN-210; docs/raikon-ascendant-vfx.md, "Drawn to match him"): kites, broken arcs and dust with hard edges and three
    /// flat values, a white-hot core in a crimson body in a blood-black outline. They open in two frames, split or are eaten from the tail and are gone.
    /// They get narrower as they go, never more transparent.
    /// </summary>
    public partial class Vfx
    {
        /// <summary>Warm metal: his sparks in the first form, steel on steel.</summary>
        public static readonly Color Metal = new(1f, 0.86f, 0.7f, 1f);

        /// <summary>Where an effect that rides him is now. False once that place is gone: the blade sheathed or thrown, the move over.</summary>
        public delegate bool Rider(out Vector2 at);

        /// <summary>A long four-cornered shard from <paramref name="from"/> to <paramref name="to"/> metres along <paramref name="d"/>, widest near its root. <paramref name="edge"/> grows it all round.</summary>
        static void Kite(Ribbon rib, Vector2 p, Vector2 d, float from, float to, float half, Color c, float edge = 0f, float waist = 0.3f)
        {
            if (to - from < 0.004f || half <= 0f) return;
            Vector2 n = new(-d.y, d.x), a = p + d * (from - edge * 1.6f), b = p + d * (to + edge * 2.2f), m = p + d * Mathf.Lerp(from, to, waist);
            n *= half + edge;
            rib.AddTriangle(a, m + n, b, c, c, c);
            rib.AddTriangle(a, b, m - n, c, c, c);
        }

        /// <summary>A polyline with hard edges, <paramref name="w0"/> to each side at its first point and <paramref name="w1"/> at its last.</summary>
        public static void HardLine(Ribbon rib, List<Vector2> p, float w0, float w1, Color c) => PolyStrip(rib, p, w0, w1, c, false);

        struct Shard { public float angle, reach, half; }

        /// <summary>
        /// A burst of shards from <paramref name="p"/>: the outline and body in one layer, the hot cores over it. Each shard shoots out in two frames, then its root runs
        /// after its point, so the burst opens in the middle and flies apart.
        /// </summary>
        void Burst(string name, Vector2 p, Shard[] shards, Color body, float life, bool unscaled, float core = 0.55f, int order = Order + 58, float squash = 1f)
        {
            void Draw(Ribbon rib, float u, float edge, float half, Color c, float reach)
            {
                float head = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(0.35f + u / 0.35f)), root = 0.04f + 0.96f * Mathf.Pow(Mathf.Clamp01((u - 0.15f) / 0.85f), 1.6f);
                float thin = 1f - Mathf.Pow(u, 1.5f);
                foreach (var s in shards)
                {
                    Vector2 d = KMath.Dir(s.angle);
                    d.y *= squash;
                    Kite(rib, p, d, s.reach * root, s.reach * Mathf.Lerp(root, Mathf.Max(root, head), reach), s.half * thin * half, c, edge * (1f - 0.5f * u));
                }
            }
            Dyn(name, MeshKit.Alpha, order, life, unscaled, (rib, u) => { Draw(rib, u, 0.018f, 1f, BloodBlack, 1f); Draw(rib, u, 0f, 1f, body, 1f); });
            if (core > 0f)
                Dyn(name + "Core", AddHDR(2.6f), order + 2, life * 0.6f, unscaled, (rib, u) => Draw(rib, u * 0.6f, 0f, (u < 0.3f ? 0.85f : core) * (1f - u), Color.white, 0.75f));
        }

        /// <summary>
        /// The contact of one of his blows: one long shard on along the blow, a short one back and a few broken ones across, none of them alike, so it is never a glint's
        /// four even points. A blunt blow opens wider and shorter. 8 frames, on real time, so it blooms through the hit-stop.
        /// </summary>
        public void CutFlare(Vector2 p, Vector2 dir, float size, bool blunt = false, float life = 8 / 60f, bool unscaled = true, Color? body = null, int order = Order + 58)
        {
            float a = dir.sqrMagnitude > 1e-8f ? KMath.Ang(dir) : 0f;
            var shards = new Shard[size > 1f ? 8 : 6];
            shards[0] = new Shard { angle = a, reach = (blunt ? 0.6f : 1f) * size, half = 0.075f * size };
            shards[1] = new Shard { angle = a + 180f, reach = 0.4f * size, half = 0.045f * size };
            for (int i = 2; i < shards.Length; i++)
                shards[i] = new Shard
                {
                    angle = a + (i % 2 == 0 ? 1f : -1f) * (blunt ? Random.Range(18f, 62f) : Random.Range(24f, 78f)) + (i % 4 == 3 ? 180f : 0f),
                    reach = Random.Range(0.3f, 0.6f) * size, half = Random.Range(0.03f, 0.05f) * size,
                };
            Burst("CutFlare", p, shards, body ?? Crimson, life, unscaled, order: order);
        }

        /// <summary>Stone and steel thrown up where a blow meets the deck: shards in a low fan, leaning the way he faces.</summary>
        public void FloorBurst(Vector2 p, float face, float size, Color body, float core = 0.5f, float life = 10 / 60f)
        {
            var shards = new Shard[7];
            for (int i = 0; i < shards.Length; i++)
            {
                float a = 18f + i * 24f + Random.Range(-7f, 7f);
                float side = Mathf.Abs(a - 90f) / 90f;                   // the flat ones run furthest
                shards[i] = new Shard { angle = face >= 0f ? a : 180f - a, reach = size * Mathf.Lerp(0.32f, 0.8f, side) * Random.Range(0.75f, 1.1f) * (a < 90f ? 1.15f : 0.85f), half = size * Random.Range(0.03f, 0.05f) };
            }
            Burst("FloorBurst", p, shards, body, life, false, core);
        }

        /// <summary>Dust in flat round lumps that roll away along the deck and shrink to nothing.</summary>
        public void CelDust(Vector2 p, float dirX, float size, int n = 5)
        {
            var lumps = new Vector4[n];              // reach, rise, radius, delay
            for (int i = 0; i < n; i++)
                lumps[i] = new Vector4(dirX * size * Random.Range(0.25f, 1.05f), Random.Range(0.02f, 0.16f) * size, Random.Range(0.045f, 0.095f) * size, Random.Range(0f, 0.25f));
            Color dark = Color.Lerp(Ash, BloodBlack, 0.55f);
            Dyn("CelDust", MeshKit.Alpha, Order - 20, 0.42f, false, (rib, u) =>
            {
                for (int layer = 0; layer < 2; layer++)
                    foreach (var l in lumps)
                    {
                        float t = Mathf.Clamp01((u - l.w) / (1f - l.w));
                        float go = KMath.Apply(Ease.OutExpo, t), r = l.z * Mathf.Sin(Mathf.Pow(t, 0.45f) * Mathf.PI);
                        if (r < 0.004f) continue;
                        Vector2 c = p + new Vector2(l.x * go, l.y * go + r * 0.7f);
                        SoftBlob(rib, layer == 0 ? c : c + new Vector2(-0.1f, 0.2f) * r, r * (layer == 0 ? 1.15f : 0.8f), r * (layer == 0 ? 0.95f : 0.62f), layer == 0 ? dark : Ash, 0.97f, 12);
                    }
            });
        }

        /// <summary>
        /// The deck splits where a blow comes down: one crooked fissure running mostly the way he faces with two short branches, black with a dull ember in it that dies first,
        /// and chips of stone thrown up out of it.
        /// </summary>
        public void DeckSplit(Vector2 p, float face, float size, float life = 0.55f)
        {
            var cracks = new[]
            {
                new Jag(p - new Vector2(face * 0.35f, -0.01f) * size, p + new Vector2(face * 0.95f, 0.03f) * size, 11, 0.022f, 0, Random.Range(1, 1 << 20)),
                new Jag(p + new Vector2(face * 0.12f, 0f) * size, p + new Vector2(face * 0.5f, -0.1f) * size, 5, 0.014f, 0, Random.Range(1, 1 << 20)),
                new Jag(p - new Vector2(face * 0.05f, 0f) * size, p + new Vector2(-face * 0.3f, 0.09f) * size, 4, 0.012f, 0, Random.Range(1, 1 << 20)),
            };
            foreach (var crack in cracks) crack.Strike(0);
            var run = new List<Vector2>(12);
            Dyn("DeckSplit", MeshKit.Alpha, Order - 24, life, false, (rib, u) =>
            {
                float open = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(0.3f + u / 0.12f)), shut = 1f - KMath.Apply(Ease.InQuad, u);
                for (int layer = 0; layer < 2; layer++)
                    for (int k = 0; k < cracks.Length; k++)
                    {
                        float half = (k == 0 ? 0.03f : 0.018f) * size * (layer == 0 ? shut : 0.4f * (1f - u / 0.45f));
                        if (half <= 0f) continue;
                        run.Clear();
                        int last = Mathf.Max(1, Mathf.CeilToInt(open * (cracks[k].main.Count - 1)));
                        for (int i = 0; i <= last; i++) run.Add(cracks[k].main[i]);
                        HardLine(rib, run, half, 0f, layer == 0 ? BloodBlack : Crimson);
                    }
            });
            for (int i = 0; i < 7; i++)
                Chip(p + new Vector2(face * Random.Range(-0.15f, 0.5f) * size, 0.03f), new Vector2(face * Random.Range(-0.6f, 2.2f), Random.Range(1.8f, 4.2f)) * Mathf.Sqrt(size),
                    Color.Lerp(Ash, BloodBlack, Random.Range(0.15f, 0.6f)), Random.Range(0.035f, 0.08f) * size, Random.Range(0.4f, 0.65f));
        }

        /// <summary>A blow's push along the deck: pieces of a ring of unlike length and speed, pointed at both ends, that run out and are eaten. Never a whole circle.</summary>
        public void BrokenRing(Vector2 p, float radius, Color body, float life = 0.26f)
        {
            const int n = 6;
            var parts = new Vector4[n];              // middle, half span, reach, weight
            for (int i = 0; i < n; i++) parts[i] = new Vector4(i * 60f + Random.Range(-16f, 16f), Random.Range(9f, 22f), Random.Range(0.72f, 1.08f), Random.Range(0.6f, 1.2f));
            Dyn("BrokenRing", MeshKit.Alpha, Order - 14, life, false, (rib, u) =>
            {
                float go = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(0.12f + u)), thin = 1f - u * u;
                for (int layer = 0; layer < 2; layer++)
                    foreach (var part in parts)
                    {
                        rib.Break();
                        for (int i = 0; i <= 8; i++)
                        {
                            float s = i / 4f - 1f;
                            Vector2 d = KMath.Dir(part.x + s * part.y * (1f - 0.4f * u));
                            float r = radius * part.z * go, w = 0.05f * part.w * thin * (1f - s * s);
                            w += layer == 0 ? Mathf.Min(0.014f, w) : 0f;
                            rib.Add(p + new Vector2(d.x * (r + w), d.y * (r + w) * 0.2f + 0.02f), p + new Vector2(d.x * (r - w), d.y * (r - w) * 0.2f + 0.02f), layer == 0 ? BloodBlack : body, layer == 0 ? BloodBlack : body);
                        }
                    }
            });
        }

        /// <summary>
        /// One cut left in the air from <paramref name="a"/> to <paramref name="b"/>: it opens the way the blade went in two frames, holds a moment and is eaten from where it began. <paramref name="bow"/>
        /// bends it to the left of its way, metres.
        /// </summary>
        public void AirCut(Vector2 a, Vector2 b, float bow, float half, float life, float core = 0.5f, int order = Order + 40, Color? body = null)
        {
            Vector2 d = b - a, n = d.sqrMagnitude > 1e-8f ? new Vector2(-d.y, d.x).normalized : Vector2.up;
            Color c = body ?? Crimson;
            void Draw(Ribbon rib, float u, float edge, float width, Color col)
            {
                float head = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(0.3f + u / 0.14f)), tail = KMath.Apply(Ease.InCubic, Mathf.Clamp01((u - 0.3f) / 0.7f));
                if (head - tail < 0.01f) return;
                rib.Break();
                const int seg = 26;
                for (int i = 0; i <= seg; i++)
                {
                    float k = i / (float)seg, s = Mathf.Lerp(tail, head, k);
                    float w = half * width * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.Pow(k, 1.35f) * Mathf.PI)), 0.8f) * (1f - 0.7f * u * u);
                    if (w > 0f) w += Mathf.Min(edge, w * 1.4f);
                    Vector2 p = a + d * s + n * (bow * Mathf.Sin(s * Mathf.PI));
                    rib.Add(p + n * w, p - n * (w * 0.8f), col, col);
                }
            }
            Dyn("AirCut", MeshKit.Alpha, order, life, false, (rib, u) => { Draw(rib, u, 0.018f, 1f, BloodBlack); Draw(rib, u, 0f, 1f, c); });
            if (core > 0f) Dyn("AirCutCore", AddHDR(2.6f), order + 1, life * 0.75f, false, (rib, u) => Draw(rib, u * 0.75f, 0f, core * (1f - u), Color.white));
        }

        /// <summary>A piece of air sheared off by something fast: a pale needle from <paramref name="a"/> to <paramref name="b"/>, thin at both ends, whose tail catches its point.</summary>
        public void ShearLine(Vector2 a, Vector2 b, float half, float life, int order = Order + 21)
        {
            Vector2 d = b - a;
            float len = d.magnitude;
            if (len < 0.05f) return;
            d /= len;
            Dyn("ShearLine", MeshKit.Alpha, order, life, false, (rib, u) =>
            {
                float head = len * KMath.Apply(Ease.OutExpo, Mathf.Clamp01(0.4f + u / 0.3f)), tail = len * KMath.Apply(Ease.InQuad, u);
                Kite(rib, a, d, tail, head, half * (1f - u), BloodBlack, half * 0.7f, 0.6f);
                Kite(rib, a, d, tail, head, half * (1f - u), Shear, 0f, 0.6f);
            });
        }

        /// <summary>A bow of air or force pushed off a blunt blow: open at the back, pointed at both ends, running ahead of it as it thins.</summary>
        public void ForceBow(Vector2 c, Vector2 dir, float reach, float size, Color body, float life = 7 / 60f)
        {
            Vector2 d = dir.sqrMagnitude > 1e-8f ? dir.normalized : Vector2.right, n = new(-d.y, d.x);
            void Draw(Ribbon rib, float u, float edge, float w, Color col)
            {
                float go = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(0.2f + u)), r = size * Mathf.Lerp(0.35f, 1f, go), span = Mathf.Lerp(72f, 40f, u);
                Vector2 at = c + d * (reach * go);
                rib.Break();
                for (int i = 0; i <= 18; i++)
                {
                    float s = i / 9f - 1f, th = s * span * Mathf.Deg2Rad;
                    Vector2 o = d * (Mathf.Cos(th) * 0.55f - 0.55f) + n * Mathf.Sin(th);
                    float half = size * 0.1f * w * (1f - s * s) * (1f - u);
                    half += Mathf.Min(edge, half * 1.5f);
                    rib.Add(at + o * r + d * half, at + o * r - d * half, col, col);
                }
            }
            Dyn("ForceBow", MeshKit.Alpha, Order + 20, life, false, (rib, u) => { Draw(rib, u, 0.016f, 1f, BloodBlack); Draw(rib, u, 0f, 1f, body); });
            Dyn("ForceBowCore", AddHDR(2.4f), Order + 22, life * 0.6f, false, (rib, u) => Draw(rib, u * 0.6f, 0f, 0.45f * (1f - u), Color.white));
        }

        /// <summary>His blow stopped on a guard: two shards run out along the guard and sparks with them. From the second form an arc jumps along it.</summary>
        public void GuardClash(Vector2 p, Vector2 along, Vector2 back, int phase)
        {
            float a = KMath.Ang(along);
            Color body = phase == 0 ? Metal : Crimson;
            Burst("GuardClash", p, new[]
            {
                new Shard { angle = a + Random.Range(4f, 12f), reach = 0.52f, half = 0.045f }, new Shard { angle = a + 180f - Random.Range(4f, 12f), reach = 0.42f, half = 0.04f },
                new Shard { angle = KMath.Ang(back) + Random.Range(-25f, 25f), reach = 0.26f, half = 0.035f },
            }, body, 7 / 60f, true, 0.7f);
            for (int i = 0; i < 9; i++)
                Emit(_sparks, p, along * ((i % 2 == 0 ? 1f : -1f) * Random.Range(2.5f, 6f)) + back * Random.Range(0.5f, 1.9f), 0.022f, Random.Range(0.14f, 0.28f), i % 3 == 0 ? Color.white : body);
            if (phase >= 1) Arc(p - along * 0.28f, p + along * 0.28f, 0.12f, 0.018f);
        }

        /// <summary>
        /// The gouge of a dragged point (Fulmination Drag): cut from the point itself on every frame it is down, white-hot in the last hand's breadth, crimson behind it, black edges, eaten
        /// from where it began. Sparks leave the same point.
        /// </summary>
        public void DragGouge(Rider point, float floorY, float face)
        {
            const float Life = 1.4f, Glow = 0.5f, Cool = 0.8f;
            var xs = new List<Vector2>(48);          // x, and the second it was cut
            bool down = true;
            float seed = Random.Range(0f, 100f);
            void Draw(Ribbon rib, float now, float half, float edge, float lasts, float reach, Color c)
            {
                rib.Break();
                for (int i = 0; i < xs.Count; i++)
                {
                    float age = (now - xs[i].y) / lasts, near = Mathf.Abs(xs[^1].x - xs[i].x);
                    if (age >= 1f || near > reach) continue;
                    float w = half * (1f - age * age) * Mathf.Min(1f, (i + 1) * 0.35f) * (reach > 9f ? 1f : 1f - near / reach) * Mathf.Lerp(0.55f, 1.25f, Hash(i, seed));
                    Vector2 p = new(xs[i].x, floorY + 0.022f + 0.014f * (Hash(i * 3, seed) - 0.5f));
                    rib.Add(p + Vector2.up * (w + edge), p - Vector2.up * (w * 0.6f + edge), c, c);
                }
            }
            Dyn("Gouge", MeshKit.Alpha, Order - 12, Life, false, (rib, u) =>
            {
                float now = u * Life;
                if (down && point(out var at))
                {
                    if (xs.Count == 0 || Mathf.Abs(at.x - xs[^1].x) > 0.05f) xs.Add(new Vector2(at.x, now));
                    var from = new Vector2(at.x, floorY + 0.03f);
                    for (int i = 0; i < 3; i++)
                        Emit(_sparks, from, new Vector2(-face * Random.Range(2.5f, 7f), Random.Range(1.2f, 4.5f)), Random.Range(0.026f, 0.042f), Random.Range(0.2f, 0.42f), i == 0 ? Color.white : Crimson);
                }
                else down = false;
                if (xs.Count < 2) return;
                Draw(rib, now, 0.03f, 0.014f, Cool, 99f, BloodBlack);
                Draw(rib, now, 0.026f, 0f, Glow, 99f, Crimson);
            });
            Dyn("GougeHot", AddHDR(2.6f), Order - 11, Life, false, (rib, u) => { if (down && xs.Count >= 2) Draw(rib, u * Life, 0.022f, 0f, Glow, 0.6f, Color.white); });
        }

        /// <summary>
        /// His outline left behind in flat crimson, darkening a little (<see cref="FighterRig.Snapshot"/>), moved by <paramref name="offset"/> metres. It narrows to a sliver as it goes and is
        /// gone in <paramref name="life"/> seconds. <paramref name="strength"/> is how solid it starts.
        /// </summary>
        public void FlatGhost(FighterRig rig, float life, Vector2 offset = default, float strength = 0.6f)
        {
            var root = rig.Snapshot(Crimson, rig.baseOrder - 40, silhouette: true);
            root.transform.SetParent(transform, true);
            if (offset != Vector2.zero) root.transform.position += (Vector3)offset;
            var rs = root.GetComponentsInChildren<MeshRenderer>();
            var fx = new FlatGhostFx { go = root, rs = rs, life = life, strength = strength, rig = rig, at = rs.Length > 0 ? rs[0].transform.position : root.transform.position };
            fx.size = new Vector3[rs.Length];
            for (int i = 0; i < rs.Length; i++) fx.size[i] = rs[i].transform.localScale;
            _live.Add(fx);
            fx.Tick(0f);
        }

        /// <summary>
        /// One more of the ghosts a dash or a blink leaves every other frame. Only three stand at a time, more than a body's width apart, and each is weaker than the one before it, so every outline
        /// reads and none covers the foe. The ones that would crowd are not left at all.
        /// </summary>
        public void DashGhost(FighterRig rig, float life = 0.15f)
        {
            const float Apart = 1.9f;
            int standing = 0;
            Vector2 at = rig.transform.position;
            foreach (var fx in _live)
                if (fx is FlatGhostFx g && g.rig == rig && g.t < g.life)
                {
                    standing++;
                    if (Mathf.Abs(g.at.x - at.x) < Apart && Mathf.Abs(g.at.y - at.y) < Apart) return;
                }
            if (standing < 3) FlatGhost(rig, life, default, 0.62f - 0.14f * standing);
        }

        sealed class FlatGhostFx : Fx
        {
            public MeshRenderer[] rs;
            public Vector3[] size;
            public FighterRig rig;
            public Vector2 at;
            public float strength;
            readonly MaterialPropertyBlock _mpb = new();
            public override void Tick(float u)
            {
                var alpha = new Vector4(1f, 1f, 1f, strength * (1f - u * u));
                var tint = Color.Lerp(Crimson, BloodBlack, 0.1f + 0.3f * u);        // darker than this reads as grey on a bright stage
                float narrow = 1f - 0.55f * u * u;
                for (int i = 0; i < rs.Length; i++)
                {
                    var r = rs[i];
                    if (r == null) continue;
                    r.transform.localScale = new Vector3(size[i].x * narrow, size[i].y, size[i].z);
                    r.GetPropertyBlock(_mpb);
                    _mpb.SetVector(MeshKit.PropColor, alpha);
                    _mpb.SetColor(MeshKit.PropFlashColor, tint);
                    _mpb.SetFloat(MeshKit.PropFlash, 1f);
                    r.SetPropertyBlock(_mpb);
                }
            }
        }
    }
}
