using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The cracks in the Hollow Mimic's mirror: slanted, parallel, unevenly spaced lines that cut everything it leaves in the air. What lies between two of
    /// them is a slat, and a slat slides along its cracks and nowhere else. Together they show a whole picture and mean a blow is coming. Apart, it is over.
    /// </summary>
    internal sealed class Faults
    {
        const int Slats = 64;                               // a power of two: a slat's number wraps round, and a dozen are in sight at once

        readonly Vector2 _across;
        readonly float _pitch, _seed;
        float _origin;
        readonly float[] _open = new float[Slats];
        bool _each;

        internal readonly Vector2 along;
        /// <summary>Metres the slats have slid, and metres of open crack between them.</summary>
        internal float slip, gap;
        /// <summary>Metres the whole piece has moved on from where it was cut.</summary>
        internal Vector2 push;

        /// <param name="at">A place on the first crack.</param>
        /// <param name="face">The way he faces: the cracks lean forward.</param>
        /// <param name="pitch">Metres from one crack to the next, more or less.</param>
        internal Faults(Vector2 at, float face, float pitch, float lean = 62f)
        {
            along = KMath.Dir(face >= 0f ? lean : 180f - lean);
            _across = new Vector2(along.y, -along.x);
            _pitch = pitch;
            _seed = Random.Range(0f, 40f);
            MoveTo(at);
        }

        /// <summary>Takes the cracks along with something that moves, so that they stay where they are on it.</summary>
        internal void MoveTo(Vector2 at) => _origin = Across(at);

        float Edge(int k) => _origin + (k + 0.5f * (Vfx.Hash(k, _seed) - 0.5f)) * _pitch;
        float Open(int k) => _each ? _open[k & (Slats - 1)] : 1f;
        internal float Across(Vector2 p) => Vector2.Dot(p, _across);

        internal int Slat(float across)
        {
            int k = Mathf.FloorToInt((across - _origin) / _pitch);
            if (across < Edge(k)) k--;
            else if (across >= Edge(k + 1)) k++;
            return k;
        }

        /// <summary>How far a slat has slid along its cracks. Neighbours go opposite ways.</summary>
        internal Vector2 Shift(int k) => along * (((k & 1) == 0 ? 1f : -1f) * (0.45f + 0.55f * Vfx.Hash(k * 3 + 1, _seed)) * slip * Open(k));

        /// <summary>From here on every slat comes loose by itself (<see cref="Loosen"/>), and one nobody loosened is still in place.</summary>
        internal void Each()
        {
            _each = true;
            System.Array.Clear(_open, 0, Slats);
        }

        internal void Loosen(int k, float open)
        {
            ref float now = ref _open[k & (Slats - 1)];
            now = Mathf.Max(now, open);
        }

        /// <summary>How far the middle of a slat lies from <paramref name="across"/>, square to the cracks.</summary>
        internal float Behind(int k, float across) => Mathf.Abs(0.5f * (Edge(k) + Edge(k + 1)) - across);

        /// <summary>
        /// The part of a slat that is left, from one crack to the other. <paramref name="crack"/> widens the cracks for this layer (a body) or narrows them (the
        /// outline under it), so that every piece keeps a dark edge where it broke.
        /// </summary>
        internal bool Span(int k, float crack, out float from, out float to)
        {
            float here = Open(k);
            float Half(float other)
            {
                float open = Mathf.Max(here, other);
                return 0.5f * Mathf.Max(0f, gap * open + crack * Mathf.Min(1f, open * 4f));
            }
            from = Edge(k) + Half(Open(k - 1));
            to = Edge(k + 1) - Half(Open(k + 1));
            return to > from;
        }

        // Used within one call, on the main thread.
        static readonly Vector2[] P = new Vector2[8], Q = new Vector2[8], R = new Vector2[8];

        /// <summary>Cuts a four-cornered piece by the cracks and paints what is left of it, each part where its slat has slid to.</summary>
        internal void Cut(Ribbon rib, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color colour, float crack)
        {
            float qa = Across(a), qb = Across(b), qc = Across(c), qd = Across(d);
            float low = Mathf.Min(Mathf.Min(qa, qb), Mathf.Min(qc, qd)), high = Mathf.Max(Mathf.Max(qa, qb), Mathf.Max(qc, qd));
            int first = Slat(low), last = Mathf.Min(Slat(high), first + Slats);
            for (int k = first; k <= last; k++)
            {
                if (!Span(k, crack, out float from, out float to)) continue;
                P[0] = a; P[1] = b; P[2] = c; P[3] = d;
                int n = 4;
                var shape = P;
                if (low < from) { n = Clip(shape, n, Q, from, 1f); shape = Q; }
                if (high > to && n >= 3) { n = Clip(shape, n, R, -to, -1f); shape = R; }
                if (n < 3) continue;
                Vector2 shift = Shift(k) + push;
                for (int i = 2; i < n; i++) rib.AddTriangle(shape[0] + shift, shape[i - 1] + shift, shape[i] + shift, colour, colour, colour);
            }
        }

        // Keeps the side of a crack where across * sign is at least edge.
        int Clip(Vector2[] from, int n, Vector2[] into, float edge, float sign)
        {
            int m = 0;
            for (int i = 0; i < n && m < into.Length - 1; i++)
            {
                Vector2 a = from[i], b = from[(i + 1) % n];
                float qa = Across(a) * sign - edge, qb = Across(b) * sign - edge;
                if (qa >= 0f) into[m++] = a;
                if (qa >= 0f != qb >= 0f) into[m++] = Vector2.Lerp(a, b, qa / (qa - qb));
            }
            return m;
        }

        // ---------------------------------------------------------------------------------------------- shapes

        const int Steps = 9;
        static readonly Vector2[] Up = new Vector2[32], Down = new Vector2[32];

        void Strip(Ribbon rib, int n, Color colour, float crack)
        {
            for (int i = 0; i + 1 < n; i++) Cut(rib, Up[i], Up[i + 1], Down[i + 1], Down[i], colour, crack);
        }

        /// <summary>A sliver along <paramref name="d"/>, pointed at both ends and widest at <paramref name="waist"/> of its length; <paramref name="edge"/> grows it all round.</summary>
        internal void Sliver(Ribbon rib, Vector2 c, Vector2 d, float back, float ahead, float half, Color colour, float crack, float edge = 0f, float waist = 0.4f, float bow = 0f)
        {
            if (half <= 0.002f || back + ahead <= 0.01f) return;
            Vector2 n = new(-d.y, d.x);
            back += edge * 2.4f;
            ahead += edge * 2.4f;
            half += edge;
            for (int i = 0; i <= Steps; i++)
            {
                float s = i / (float)Steps, k = s < waist ? 0.5f * s / waist : 0.5f + 0.5f * (s - waist) / (1f - waist);
                float w = half * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(k * Mathf.PI)), 1.15f);
                Vector2 m = c + d * Mathf.Lerp(-back, ahead, s) + n * (bow * Mathf.Sin(s * Mathf.PI));
                Up[i] = m + n * w;
                Down[i] = m - n * w;
            }
            Strip(rib, Steps + 1, colour, crack);
        }

        /// <summary>
        /// The outline of one of his crescents from its grip and its point (hollow_mimic.py): it reaches back past the hand and bows to its cutting edge, which looks
        /// forward and down in his stance. From <paramref name="from"/> to <paramref name="to"/> across it, 0 at the back and 1 at the edge.
        /// </summary>
        internal void Crescent(Ribbon rib, Vector2 grip, Vector2 tip, float face, Color colour, float crack, float edge = 0f, float from = 0f, float to = 1f)
        {
            Vector2 way = tip - grip;
            float length = way.magnitude;
            if (length < 0.05f) return;
            way /= length;
            Vector2 outward = new Vector2(way.y, -way.x) * (face >= 0f ? 1f : -1f);
            const int n = 11;
            for (int i = 0; i < n; i++)
            {
                float s = i / (n - 1f), along = Mathf.Lerp(-0.3f, 1f, s), x = s * 2f - 1f;
                float half = length * 0.075f * Mathf.Pow(Mathf.Max(0f, 1f - x * x), 0.8f);
                Vector2 m = grip + way * (length * along) + outward * (length * 0.24f * (1f - x * x));
                Up[i] = m + outward * (Mathf.Lerp(-half, half, from) - edge);
                Down[i] = m + outward * (Mathf.Lerp(-half, half, to) + edge);
            }
            Strip(rib, n, colour, crack);
        }

        /// <summary>A filled ellipse turned by <paramref name="tilt"/> degrees.</summary>
        internal void Oval(Ribbon rib, Vector2 c, float rx, float ry, float tilt, Color colour, float crack)
        {
            const int n = 16;
            for (int i = 0; i < n; i++)
            {
                float a = Mathf.PI * i / (n - 1f);
                Vector2 right = new(Mathf.Sin(a) * rx, Mathf.Cos(a) * ry);
                Up[i] = c + KMath.Rot(right, tilt);
                Down[i] = c + KMath.Rot(new Vector2(-right.x, right.y), tilt);
            }
            Strip(rib, n, colour, crack);
        }

        /// <summary>A slanted bar of light on that ellipse, <paramref name="at"/> to the side of its middle.</summary>
        internal void Sheen(Ribbon rib, Vector2 c, float rx, float ry, float tilt, float at, float half, float slant, Color colour, float crack)
        {
            const int n = 12;
            for (int i = 0; i < n; i++)
            {
                float y = Mathf.Lerp(-0.82f, 0.82f, i / (n - 1f)), most = rx * Mathf.Sqrt(1f - y * y);
                float x = at + slant * y;
                Up[i] = c + KMath.Rot(new Vector2(Mathf.Clamp(x - half, -most, most), y * ry), tilt);
                Down[i] = c + KMath.Rot(new Vector2(Mathf.Clamp(x + half, -most, most), y * ry), tilt);
            }
            Strip(rib, n, colour, crack);
        }

        /// <summary>A bow round <paramref name="c"/> that starts at <paramref name="at"/> degrees, runs <paramref name="sweep"/> and thins to nothing.</summary>
        internal void Bow(Ribbon rib, Vector2 c, float r, float at, float sweep, float width, Color colour, float crack, float edge = 0f)
        {
            const int n = 13;
            for (int i = 0; i < n; i++)
            {
                float s = i / (n - 1f), w = width * Mathf.Pow(1f - s, 0.8f) * Mathf.Min(1f, s * 7f);
                float e = Mathf.Min(edge, w);
                Vector2 d = KMath.Dir(at + sweep * s);
                Up[i] = c + d * (r + e);
                Down[i] = c + d * (r - w - e);
            }
            Strip(rib, n, colour, crack);
        }

        /// <summary>A free crescent round <paramref name="c"/>, its edge on radius <paramref name="r"/> and its belly at <paramref name="turn"/> degrees. Across it 0 is the edge and 1 the back.</summary>
        internal void Horns(Ribbon rib, Vector2 c, float r, float turn, Color colour, float crack, float edge = 0f, float from = 0f, float to = 1f)
        {
            const int n = 17;
            for (int i = 0; i < n; i++)
            {
                float s = i * 2f / (n - 1f) - 1f, w = r * 0.46f * Mathf.Pow(Mathf.Max(0f, 1f - s * s), 0.75f);
                Vector2 d = KMath.Dir(turn + s * (112f + edge * 260f));
                Up[i] = c + d * (r - w * from + edge);
                Down[i] = c + d * (r - w * to - edge);
            }
            Strip(rib, n, colour, crack);
        }

        // ---------------------------------------------------------------------------------------------- the cut

        /// <summary>
        /// The path of a crescent's point (<see cref="Way"/>) painted as a cut: flat, thin at its tail and at its point, pale along the outside. Whole where the blade
        /// has just been. A moment later the cracks run after it, from where it began, and its slats slide apart and thin out.
        /// </summary>
        internal void Stroke(Ribbon rib, Way way, float now, float width, float life, float longest, Color ink, Color body, Color lit, Color pale)
        {
            if (!way.Shape(now, width, life, longest)) return;
            Each();
            for (int i = 0; i < Way.N; i++) Loosen(Slat(Across(way.Tip(i))), Smooth(0.02f, 0.09f, now - way.When(i)));
            Band(rib, way, 0f, 1f, ink, -0.012f, 0.018f);
            Band(rib, way, 0f, 1f, body, 0.010f);
            Band(rib, way, 0f, 0.42f, lit, 0.010f);
            Band(rib, way, 0f, 0.2f, pale, 0.010f);
        }

        void Band(Ribbon rib, Way way, float from, float to, Color colour, float crack, float edge = 0f)
        {
            for (int i = 0; i + 1 < Way.N; i++)
            {
                float w = way.Width(i), v = way.Width(i + 1);
                if (w <= 0.004f && v <= 0.004f) continue;
                Vector2 p = way.Tip(i), q = way.Tip(i + 1), n = way.Inward(i), m = way.Inward(i + 1);
                float e = Mathf.Min(edge, w * 0.6f), g = Mathf.Min(edge, v * 0.6f);
                Cut(rib, p + n * (from * w - e), q + m * (from * v - g), q + m * (to * v + g), p + n * (to * w + e), colour, crack);
            }
        }

        internal static float Smooth(float from, float to, float x) => KMath.Smooth01(Mathf.InverseLerp(from, to, x));
    }

    /// <summary>
    /// Where a crescent went, by its grip and its point and the second it was there. Two drawings can lie 160° apart, so the point swings round the grip between
    /// them, and the whole is rounded. The width comes from the speed: a blade that is only carried leaves nothing.
    /// </summary>
    internal sealed class Way
    {
        internal const int N = 30;
        const int Most = 24, Fine = 6;
        const float Slow = 3f, Fast = 9f;                   // m/s of the point

        struct Node { public Vector2 tip, grip; public float time, speed; }

        readonly Node[] _s = new Node[Most];
        int _n;
        bool _shut;

        static readonly Node[] Dense = new Node[(Most - 1) * Fine + 1];
        static readonly float[] Far = new float[Dense.Length], W = new float[N];
        static readonly Node[] A = new Node[N], B = new Node[N];
        static readonly Vector2[] In = new Vector2[N];

        internal Vector2 Tip(int i) => A[i].tip;
        internal float When(int i) => A[i].time;
        internal float Width(int i) => W[i];
        internal Vector2 Inward(int i) => In[i];

        internal int Count => _n;
        internal Vector2 Point => _n > 0 ? _s[_n - 1].tip : default;
        internal float Last => _n > 0 ? _s[_n - 1].time : 0f;

        /// <summary>
        /// The next place of the weapon. One that turns back begins its cut there: what came before was drawing back. So does one that only came along with him,
        /// <paramref name="carried"/> metres. Once it has <paramref name="struck"/>, a sharp turn ends the cut, for the arm is on its way home.
        /// </summary>
        internal void Add(Vector2 grip, Vector2 tip, float time, bool struck, Vector2 carried)
        {
            if (_shut) return;
            if (_n > 0)
            {
                Vector2 step = tip - _s[_n - 1].tip;
                float far = step.magnitude;
                if (far < 0.02f) return;
                if (!struck && (step - carried).magnitude < 0.35f * far) _n = 0;
                if (_n > 1 && far > 0.05f)
                {
                    Vector2 before = _s[_n - 1].tip - _s[_n - 2].tip;
                    if (Vector2.Dot(step, before) < (struck ? 0.3f : -0.2f) * far * before.magnitude)
                    {
                        if (struck) { _shut = true; return; }
                        _s[0] = _s[_n - 1];
                        _n = 1;
                    }
                }
            }
            if (_n == Most)
            {
                _n--;
                System.Array.Copy(_s, 1, _s, 0, _n);
            }
            _s[_n++] = new Node { grip = grip, tip = tip, time = time };
        }

        /// <summary>
        /// Works the way out for <see cref="Faults.Stroke"/>, which reads it at once: its last <paramref name="longest"/> metres. False when it is no cut, or all of it has faded.
        /// </summary>
        internal bool Shape(float now, float width, float life, float longest)
        {
            if (_n < 2 || now - Last > life) return false;
            int n = 0;
            for (int k = 0; k + 1 < _n; k++)
            {
                var a = _s[k];
                var b = _s[k + 1];
                Vector2 ra = a.tip - a.grip, rb = b.tip - b.grip;
                float la = ra.magnitude, lb = rb.magnitude, dt = Mathf.Max(1f / 120f, b.time - a.time), angle = KMath.Ang(ra), turn = Mathf.DeltaAngle(angle, KMath.Ang(rb));
                // a blade that points at the camera has no angle worth following
                bool swing = Mathf.Min(la, lb) > 0.25f && Mathf.Abs(turn) > 8f;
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
            var end = _s[_n - 1];
            end.speed = Dense[n - 1].speed;
            Dense[n++] = end;
            Far[0] = 0f;
            for (int i = 1; i < n; i++) Far[i] = Far[i - 1] + (Dense[i].tip - Dense[i - 1].tip).magnitude;
            float whole = Far[n - 1];
            if (whole < 0.2f) return false;

            width *= Faults.Smooth(0.15f, 0.8f, whole);                          // it grows with its length: no flag on the point as it sets off
            float start = Mathf.Max(0f, whole - longest);
            for (int i = 0, j = 0; i < N; i++)
            {
                float at = Mathf.Lerp(start, whole, i / (N - 1f));
                while (j < n - 2 && Far[j + 1] < at) j++;
                A[i] = Between(Dense[j], Dense[j + 1], Mathf.InverseLerp(Far[j], Far[j + 1], at));
            }
            var from = A;
            var to = B;
            for (int pass = 0; pass < 14; pass++)                                 // an even number ends in A
            {
                (to[0], to[N - 1]) = (from[0], from[N - 1]);
                for (int i = 1; i < N - 1; i++)
                {
                    to[i] = from[i];
                    to[i].tip = 0.25f * from[i - 1].tip + 0.5f * from[i].tip + 0.25f * from[i + 1].tip;
                    to[i].grip = 0.25f * from[i - 1].grip + 0.5f * from[i].grip + 0.25f * from[i + 1].grip;
                    to[i].speed = 0.25f * from[i - 1].speed + 0.5f * from[i].speed + 0.25f * from[i + 1].speed;
                }
                (from, to) = (to, from);
            }

            // the hand's side, one for the whole cut: where the hand goes by, a side for every place would twist the band
            float hands = 0f;
            for (int i = 0; i < N; i++)
            {
                Vector2 track = A[Mathf.Min(N - 1, i + 1)].tip - A[Mathf.Max(0, i - 1)].tip;
                track = track.sqrMagnitude > 1e-10f ? track.normalized : Vector2.right;
                In[i] = new Vector2(-track.y, track.x);
                hands += Vector2.Dot(In[i], A[i].grip - A[i].tip);
            }
            bool any = false;
            for (int i = 0; i < N; i++)
            {
                if (hands < 0f) In[i] = -In[i];
                float u = i / (N - 1f), side = Mathf.Max(0f, Vector2.Dot(In[i], A[i].grip - A[i].tip)) / Mathf.Max(0.01f, (A[i].grip - A[i].tip).magnitude);
                float age = Mathf.Max(0f, now - A[i].time) / (life * (0.55f + 0.45f * u));
                W[i] = age >= 1f ? 0f : width * Mathf.Lerp(0.5f, 1f, Faults.Smooth(0.15f, 0.7f, side)) * Faults.Smooth(0f, 0.6f, u) *
                    (1f - 0.92f * Faults.Smooth(0.8f, 1f, u)) * Faults.Smooth(Slow, Fast, A[i].speed) * (1f - age * age);
                any |= W[i] > 0.004f;
            }
            return any;
        }

        static Node Between(in Node a, in Node b, float t) => new()
        {
            tip = Vector2.Lerp(a.tip, b.tip, t), grip = Vector2.Lerp(a.grip, b.grip, t), time = Mathf.Lerp(a.time, b.time, t), speed = Mathf.Lerp(a.speed, b.speed, t),
        };
    }
}
