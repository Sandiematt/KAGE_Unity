using UnityEngine;
using static Kage.MizuchiWater;

namespace Kage
{
    /// <summary>
    /// What Mizuchi's water does where it meets something. Each is told from the others by its outline: a blow goes on out of him in tongues, the sweet spot stands up in a crown with a
    /// ring round its foot, a blow from inside the shaft is a blunt slap, a guard turns the jet into two curls that roll back, and a parry is a sheet that shatters.
    /// </summary>
    internal struct MizuchiTongue
    {
        internal Vector2 v;
        internal float length, width, at, curl;
    }

    /// <summary>An ordinary blow: the water that leaves him the way the blow went, a few tongues with beads on their ends, and drops that fall.</summary>
    internal sealed class MizuchiBurst
    {
        // degrees off the blow, and length
        static readonly Vector2[] Light = { new(-24f, 0.8f), new(13f, 1f), new(38f, 0.62f), new(152f, 0.42f), new(-158f, 0.36f) };
        static readonly Vector2[] Heavy =
        {
            new(-47f, 0.62f), new(-27f, 1.05f), new(-9f, 0.8f), new(14f, 1.2f), new(33f, 0.86f), new(58f, 0.66f), new(146f, 0.52f), new(-150f, 0.46f),
        };
        readonly MizuchiTongue[] _t;
        readonly MizuchiDrops _drops;
        readonly Vector2 _p;
        readonly float _m;

        internal MizuchiBurst(Vector2 p, Vector2 d, float size, bool heavy, float seed)
        {
            _m = d.x < 0f ? -1f : 1f;
            (p.x, d.x) = (p.x * _m, d.x * _m);
            _p = p;
            var shape = heavy ? Heavy : Light;
            _t = new MizuchiTongue[shape.Length];
            _drops = new MizuchiDrops(shape.Length + 15);
            for (int i = 0; i < _t.Length; i++)
            {
                Vector2 v = KMath.Rot(d, shape[i].x + Pick(i, seed, -6f, 6f));
                float length = shape[i].y * size * Pick(i, seed + 1f, 0.85f, 1.15f);
                _t[i] = new MizuchiTongue
                {
                    v = v, length = length, width = size * (heavy ? 0.075f : 0.085f) * Pick(i, seed + 2f, 0.75f, 1.25f) * (Mathf.Abs(shape[i].x) < 30f ? 1.2f : 1f),
                    at = Pick(i, seed + 3f, 0f, 1.5f) * Frame, curl = (v.y > 0f ? 0.22f : -0.16f) * Pick(i, seed + 4f, 0.4f, 1.2f),
                };
                _drops.Throw(p + v * (length * 0.9f), v * (length * Pick(i, seed + 5f, 6f, 9f)) + Vector2.up * 0.8f, size * Pick(i, seed + 6f, 0.045f, 0.07f), Pick(i, seed + 7f, 4f, 6f) * Frame, 0.36f);
            }
            for (int i = 0; i < (heavy ? 15 : 6); i++)
            {
                Vector2 v = KMath.Rot(d, Pick(i, seed + 8f, -62f, 62f));
                _drops.Throw(p + v * (size * 0.2f), v * (size * Pick(i, seed + 9f, 3.5f, 10f)) + Vector2.up, size * Pick(i, seed + 10f, 0.024f, 0.045f), Pick(i, seed + 11f, 1f, 3f) * Frame,
                    Pick(i, seed + 12f, 0.26f, 0.42f));
            }
        }

        internal void Draw(Ribbon rib, float t, float floor)
        {
            (Mirror, Deck) = (_m, floor);
            for (int pass = 0; pass < 2; pass++)
            {
                for (int k = 0; k < _t.Length; k++)
                {
                    ref var o = ref _t[k];
                    float s = t - o.at;
                    if (s >= 0f)
                        Tongue(rib, _p, o.v, o.length, o.width, Ramp(3f * Frame, 10f * Frame, s), 0.25f + 0.75f * OutExpo(s / (5f * Frame)), 0.75f * Gravity * s * s, Look.Lip, pass == 0,
                            0.011f, k * 1.7f + t * 20f, 22, o.curl);
                }
                _drops.Draw(rib, t, floor, pass == 0);
            }
            (Mirror, Deck) = (1f, NoDeck);
        }
    }

    /// <summary>
    /// The reward of the sweet spot: a crisp crown of water round the place the point went in, open toward him, and a ring running out from its foot. The points of it let go of a bead each.
    /// Upright on the deck (<c>d</c> down) it is the crown of a great fall.
    /// </summary>
    internal sealed class MizuchiCrown
    {
        enum Band { Rim, Shade, ShadeEdge, Water, Foot, Light, Lip }
        const float Loose = 7f * Frame;
        readonly Vector2 _p, _d, _n;
        readonly float _size, _seed, _m, _depth;
        readonly int _points;
        readonly MizuchiDrops _drops;

        internal MizuchiCrown(Vector2 p, Vector2 d, float size, int points, float depth, float seed, float facing)
        {
            _m = Mathf.Abs(d.x) > 0.2f ? Mathf.Sign(d.x) : facing < 0f ? -1f : 1f;
            (p.x, d.x) = (p.x * _m, d.x * _m);
            (_p, _d, _n, _size, _points, _depth, _seed) = (p, d, Perp(d), size, points, depth, seed);
            _drops = new MizuchiDrops(points + 8);
            for (int i = 0; i < points; i++)
            {
                float a = 2f * Mathf.PI * (i + 0.5f) / points;
                _drops.Throw(At(a, 1f, Loose), Way(a) * (size * Pick(i, seed, 2.2f, 4.2f)) + Vector2.up * 0.9f, Mathf.Min(0.07f, size * Pick(i, seed + 1f, 0.045f, 0.075f)), Loose, 0.34f);
            }
            for (int i = 0; i < 8; i++)
                _drops.Throw(p, Way(Pick(i, seed + 2f, 0f, 2f * Mathf.PI)) * (size * Pick(i, seed + 3f, 4f, 8.5f)) + Vector2.up * 0.8f, size * Pick(i, seed + 4f, 0.026f, 0.045f), Frame, 0.3f);
        }

        /// <summary>The way the wall leans at <paramref name="a"/> round the ring.</summary>
        Vector2 Way(float a) => (_n * (Mathf.Sin(a) * 0.95f) - _d * (0.72f + 0.30f * Mathf.Cos(a))).normalized;

        /// <summary>A place on the wall: <paramref name="a"/> round the ring, <paramref name="z"/> up it.</summary>
        Vector2 At(float a, float z, float t)
        {
            float r = _size * (0.16f + 0.26f * OutExpo(t / (7f * Frame)));
            float high = _size * 0.66f * OutExpo((t + 0.7f * Frame) / (6f * Frame)) * (1f - 0.25f * Ramp(6f * Frame, 12f * Frame, t));
            int i = (int)(Mathf.Repeat(a / (2f * Mathf.PI), 1f) * _points);
            float late = Mathf.Max(0f, t - 3f * Frame) * z;
            Vector2 p = _p + _n * (r * Mathf.Sin(a)) - _d * (r * _depth * Mathf.Cos(a)) + Way(a) * (high * z * (0.60f + 0.58f * Hash(i, _seed + 5f))) + Vector2.down * (0.4f * Gravity * late * late);
            p.y = Mathf.Max(Deck, p.y);
            return p;
        }

        /// <summary>How far up the wall stands there: a spire at each point, low between them.</summary>
        float Top(float a)
        {
            float f = Mathf.Repeat(a / (2f * Mathf.PI) * _points, 1f);
            return 0.30f + 0.05f * Mathf.Sin(a * 5f + _seed) + 0.68f * Mathf.Pow(Mathf.Max(0f, 1f - Mathf.Abs(2f * f - 1f)), 2.3f);
        }

        void Paint(Ribbon rib, float t, float from, float to, Band band, Color c)
        {
            float rise = Ramp(5f * Frame, 11f * Frame, t) * 1.12f, e = band == Band.Rim ? 0.012f : 0f;
            int n = (int)(_points * (to - from) / (2f * Mathf.PI) * 13f);
            rib.Break();
            for (int i = 0; i <= n; i++)
            {
                float a = Mathf.Lerp(from, to, i / (float)n), top = Top(a), foot = Mathf.Min(top, rise), lo = foot, hi = top;
                switch (band)
                {
                    case Band.ShadeEdge: lo = Mathf.Max(foot, top - 0.12f); break;
                    case Band.Foot: hi = Mathf.Max(foot, Mathf.Min(top, 0.2f + 0.05f * Mathf.Sin(a * 7f))); break;
                    case Band.Light: lo = Mathf.Max(foot, top * 0.62f + 0.06f * Mathf.Sin(a * 11f)); break;
                    case Band.Lip: lo = Mathf.Max(foot, top - 0.13f); break;
                }
                if (hi - lo < 0.01f) { rib.Break(); continue; }
                Vector2 p = At(a, lo, t), q = At(a, hi, t), v = (q - p).normalized;
                rib.Add(Out(q + v * e), Out(p - v * e), c, c);
            }
            rib.Break();
        }

        // Each point again as a stem of its own: seen from the side the wall there is an edge.
        void Stems(Ribbon rib, float t, float from, float to, float e, Color c)
        {
            float rise = Ramp(5f * Frame, 11f * Frame, t);
            for (int i = 0; i < _points * 3; i++)
            {
                float a = 2f * Mathf.PI * (i + 0.5f) / _points;
                if (a < from || a > to) continue;
                Vector2 p = At(a, Mathf.Max(rise * 1.1f, 0.5f), t), q = At(a, 1f, t), v = q - p;
                if (v.sqrMagnitude < 1e-5f || rise >= 0.9f) continue;
                v.Normalize();
                Vector2 side = Perp(v);
                float rim = e * (1f - rise), w = _size * 0.05f * (1f - rise) * (0.22f + 0.78f * Mathf.Abs(Mathf.Cos(a))) + rim;
                rib.Break();
                rib.Add(Out(p + side * (w * 1.2f)), Out(p - side * (w * 1.2f)), c, c);
                rib.Add(Out(q + side * (w * 0.62f)), Out(q - side * (w * 0.62f)), c, c);
                rib.Add(Out(q + v * (rim + 0.008f)), Out(q + v * (rim + 0.008f)), c, c);
                rib.Break();
            }
        }

        void Beads(Ribbon rib, float t, float from, float to, bool ink)
        {
            if (t >= Loose) return;
            for (int i = 0; i < _points * 3; i++)
            {
                float a = 2f * Mathf.PI * (i + 0.5f) / _points;
                if (a >= from && a <= to) MizuchiWater.Drop(rib, At(a, 1f, t), Way(a) * 0.01f, Mathf.Min(0.05f, _size * 0.042f), -99f, ink);
            }
        }

        internal void Draw(Ribbon rib, float t, float floor)
        {
            // an upright crown stands on the deck, its near side toward the camera
            (Mirror, Deck) = (_m, _d.y < -0.7f ? NoDeck : floor);
            const float half = Mathf.PI * 0.5f;
            float u = t / (11f * Frame);
            bool stands = Ramp(5f * Frame, 11f * Frame, t) < 1f;
            // The far half of the ring, the far wall, the near half and the near wall. Upright on the deck the near side is the lower one in the picture.
            float turn = _d.y < -0.7f ? Mathf.PI : 0f;
            for (int side = 0; side < 2; side++)
            {
                bool far = side == 0;
                if (u < 1f)
                {
                    float r = _size * (0.3f + 0.72f * OutExpo(u)), w = _size * 0.036f * Mathf.Pow(1f - u, 0.8f);
                    for (int pass = 0; pass < 2; pass++)
                        if (far) Hoop(rib, _p + _d * 0.02f, _d, r, _depth, w, -Mathf.PI * 0.46f, Mathf.PI * 0.46f, pass == 0);
                        else Hoop(rib, _p + _d * 0.02f, _d, r, _depth, w, Mathf.PI * 0.54f, Mathf.PI * 1.46f, pass == 0);
                }
                if (!stands) continue;
                float from = (far ? half : half * 3f) + turn, to = from + Mathf.PI;
                Paint(rib, t, from, to, Band.Rim, Ink);
                Stems(rib, t, from, to, 0.012f, Ink);
                Beads(rib, t, from, to, true);
                if (far)
                {
                    Paint(rib, t, from, to, Band.Shade, Deep);
                    Paint(rib, t, from, to, Band.ShadeEdge, Glass);
                    Stems(rib, t, from, to, 0f, Glass);
                }
                else
                {
                    Stems(rib, t, from, to, 0f, Body);
                    Paint(rib, t, from, to, Band.Water, Body);
                    Paint(rib, t, from, to, Band.Foot, Deep);
                    Paint(rib, t, from, to, Band.Light, Glass);
                    Paint(rib, t, from, to, Band.Lip, Foam);
                }
                Beads(rib, t, from, to, false);
            }
            for (int pass = 0; pass < 2; pass++) _drops.Draw(rib, t, floor, pass == 0);
            (Mirror, Deck) = (1f, NoDeck);
        }
    }

    /// <summary>A blow from inside the shaft: a dull, blunt slap of spray. No light, no ring, no reach.</summary>
    internal sealed class MizuchiSlap
    {
        static readonly float[] Fan = { -70f, -22f, 30f, 78f };
        readonly MizuchiTongue[] _t = new MizuchiTongue[4];
        readonly MizuchiDrops _drops = new(6);
        readonly Vector2 _p;
        readonly float _m;

        internal MizuchiSlap(Vector2 p, Vector2 d, float size, float seed)
        {
            _m = d.x < 0f ? -1f : 1f;
            (p.x, d.x) = (p.x * _m, d.x * _m);
            _p = p;
            for (int i = 0; i < _t.Length; i++)
                _t[i] = new MizuchiTongue { v = KMath.Rot(d, Fan[i] + Pick(i, seed, -8f, 8f)), length = size * Pick(i, seed + 1f, 0.42f, 0.6f), width = size * Pick(i, seed + 2f, 0.15f, 0.2f) };
            for (int i = 0; i < 6; i++)
            {
                Vector2 v = KMath.Rot(d, Pick(i, seed + 3f, -80f, 80f));
                _drops.Throw(p + v * (size * 0.2f), v * (size * Pick(i, seed + 4f, 1.5f, 3.4f)) + Vector2.up * 0.5f, size * Pick(i, seed + 5f, 0.05f, 0.085f), 2f * Frame, 0.3f);
            }
        }

        internal void Draw(Ribbon rib, float t, float floor)
        {
            (Mirror, Deck) = (_m, floor);
            for (int pass = 0; pass < 2; pass++)
            {
                foreach (var o in _t)
                    Tongue(rib, _p, o.v, o.length, o.width, Ramp(2f * Frame, 9f * Frame, t), 0.4f + 0.6f * OutExpo(t / (4f * Frame)), 1.3f * Gravity * t * t, Look.Dull, pass == 0, 0.010f,
                        o.length * 9f, 14);
                _drops.Draw(rib, t, floor, pass == 0);
            }
            (Mirror, Deck) = (1f, NoDeck);
        }
    }

    /// <summary>The jet against a guard: it can't go through, so it runs up and down the blade in two curls that roll back at him, and drops fly back.</summary>
    internal sealed class MizuchiGuardCurls
    {
        readonly Vector2 _p, _d, _n;
        readonly float _size, _m;
        readonly MizuchiDrops _drops;

        internal MizuchiGuardCurls(Vector2 p, Vector2 d, float size, bool heavy, float seed)
        {
            _m = d.x < 0f ? -1f : 1f;
            (p.x, d.x) = (p.x * _m, d.x * _m);
            (_p, _d, _n, _size) = (p, d, Perp(d), heavy ? size * 1.25f : size);
            _drops = new MizuchiDrops(heavy ? 12 : 8);
            for (int i = 0; i < (heavy ? 12 : 8); i++)
            {
                Vector2 v = (_n * (i % 2 == 0 ? -1f : 1f) - d * Pick(i, seed, 0.2f, 1.3f)).normalized;
                _drops.Throw(p + v * (_size * 0.25f), v * (_size * Pick(i, seed + 1f, 3f, 7f)) + Vector2.up * 0.8f, _size * Pick(i, seed + 2f, 0.035f, 0.07f), Pick(i, seed + 3f, 1f, 4f) * Frame, 0.32f);
            }
        }

        internal void Draw(Ribbon rib, float t, float floor)
        {
            (Mirror, Deck) = (_m, floor);
            float grow = OutExpo((t + 0.6f * Frame) / (5f * Frame));
            const int n = 30;
            for (int pass = 0; pass < 2; pass++)
            {
                for (int side = 1; side >= -1; side -= 2)
                {
                    bool upper = side > 0;
                    float late = upper ? 0f : 0.6f * Frame, leave = Ramp(4f * Frame + late, 12f * Frame + late, t), size = _size * (upper ? 1.12f : 0.8f), r = size * 0.3f;
                    if (leave >= grow) continue;
                    Vector2 up = _n * side;
                    Begin();
                    for (int i = 0; i <= n; i++)
                    {
                        // straight along the guard, then over in a curl that leans back at him
                        float q = i / (float)n, z = Mathf.Lerp(leave, grow, q);
                        Vector2 c;
                        if (z < 0.45f) c = _p + up * (size * 0.55f * z / 0.45f) - _d * (size * 0.10f * (z / 0.45f) * (z / 0.45f));
                        else
                        {
                            float b = (z - 0.45f) / 0.55f * Mathf.PI * (upper ? 1.25f : 1.05f);
                            c = _p + up * (size * 0.55f + r * 0.85f * Mathf.Sin(b)) - _d * (r * 0.72f * (1f - Mathf.Cos(b)) + size * 0.10f);
                        }
                        float w = size * 0.115f * (1f - 0.5f * leave) * Mathf.Pow(Arch(0.10f + q * 0.9f), 0.8f) * (1f + 0.12f * Mathf.Sin(z * 19f - t * 50f));
                        float crest = q > 0.1f && q < 0.95f ? size * 0.10f * Claw(z * 3.2f + 0.2f) * Ramp(Frame, 5f * Frame, t) * (1f - leave) : 0f, sag = t * z;
                        c.y -= 0.35f * Gravity * sag * sag;
                        // the foam is on the outside of the roll
                        if (upper) Put(c, w * 0.7f, w * 0.8f + crest);
                        else Put(c, w * 0.8f + crest, w * 0.7f);
                    }
                    Flow(rib, upper ? Look.LipR : Look.Lip, pass == 0, 0.011f, t * 40f);
                }
                _drops.Draw(rib, t, floor, pass == 0);
            }
            (Mirror, Deck) = (1f, NoDeck);
        }
    }

    /// <summary>
    /// The parry: a sheet of water thrown up between them, whole for three frames, cracked, then shattered at the one who struck. The shards are water: they draw together and fall as drops.
    /// </summary>
    internal sealed class MizuchiSheet
    {
        readonly Vector2 _p, _d, _n;
        readonly float _size, _seed, _m, _breaks;
        readonly bool _perfect;
        readonly int _rows;
        readonly MizuchiDrops _drops;

        internal MizuchiSheet(Vector2 p, Vector2 d, float size, bool perfect, float seed)
        {
            _m = d.x < 0f ? -1f : 1f;
            (p.x, d.x) = (p.x * _m, d.x * _m);
            (_p, _d, _n, _size, _perfect, _seed) = (p, d, Perp(d), size, perfect, seed);
            _rows = perfect ? 10 : 8;
            _breaks = (perfect ? 7f : 6f) * Frame;
            int spray = perfect ? 20 : 12;
            _drops = new MizuchiDrops(spray);
            for (int i = 0; i < spray; i++)
                _drops.Throw(At(Pick(i, seed + 22f, -0.8f, 0.8f), 0.8f, 1f), KMath.Rot(d, Pick(i, seed + 20f, -75f, 75f)) * Pick(i, seed + 21f, 2.5f, perfect ? 8f : 6f) + Vector2.up * 0.6f,
                    size * Pick(i, seed + 23f, 0.02f, 0.04f), _breaks + Pick(i, seed + 24f, 0f, 2f) * Frame, 0.36f);
        }

        /// <summary>A place on it: <paramref name="y"/> -1 to 1 along it, <paramref name="x"/> 0 on its hollow side to 1 on its face, as far as it has opened.</summary>
        Vector2 At(float y, float x, float open) =>
            _p + _n * (_size * y * open * (1.02f + 0.04f * Mathf.Sin(y * 9f + _seed))) +
            _d * (-0.34f * y * y * _size + _size * (0.04f + 0.36f * x) * Mathf.Pow(Mathf.Max(0f, 1f - y * y), 0.62f) * open);

        /// <summary>The corners its shards share, each moved a little so no row is straight.</summary>
        Vector2 Corner(int i, int j)
        {
            float y = -1f + 2f * i / _rows, x = j * 0.5f;
            if (i > 0 && i < _rows)
            {
                y += (Hash(i * 7 + j, _seed) - 0.5f) * 1.1f / _rows;
                if (j == 1) x += (Hash(i * 5 + j, _seed + 1f) - 0.5f) * 0.36f;
            }
            return At(y, x, 1f);
        }

        enum Band { Rim, Water, Shade, Light, Foam }

        void Paint(Ribbon rib, Band band, Color c, float open, float run)
        {
            const int n = 64;
            float e = band == Band.Rim ? 0.014f : 0f, end = band == Band.Rim ? 1.02f : 1f;
            rib.Break();
            for (int i = 0; i <= n; i++)
            {
                float y = Mathf.Lerp(-end, end, i / (float)n), k = 1f - y * y;
                float hollow = 0.10f * Mathf.Sin(y * 11f + run * 3f) * k, face = 1f + 0.34f * Claw(y * 2.6f - run + 0.3f) * k * open, lo = hollow, hi = face;
                switch (band)
                {
                    case Band.Shade: hi = 0.24f + 0.07f * Mathf.Sin(y * 8f + run); break;
                    case Band.Light: lo = 0.52f + 0.06f * Mathf.Sin(y * 7f + run * 10f); hi = 0.8f; break;
                    case Band.Foam: lo = 0.88f - 0.09f * Mathf.Abs(Mathf.Sin(y * 8f + _seed)); break;
                }
                rib.Add(Out(At(y, hi, open) + _d * e), Out(At(y, lo, open) - _d * e), c, c);
            }
            rib.Break();
        }

        // Light lying on it, as on glass.
        void Gleam(Ribbon rib, float from, float to, float x, float w, float open)
        {
            rib.Break();
            for (int i = 0; i <= 8; i++)
            {
                float q = i / 8f, y = Mathf.Lerp(from, to, q);
                rib.Add(Out(At(y, x + w * Arch(q), open)), Out(At(y, x, open)), Foam, Foam);
            }
            rib.Break();
        }

        static void Line(Ribbon rib, Vector2 a, Vector2 b, float w)
        {
            Vector2 n = Perp((b - a).normalized) * w;
            rib.Break();
            rib.Add(Out(a + n), Out(a - n), Core, Core);
            rib.Add(Out(b + n), Out(b - n), Core, Core);
            rib.Break();
        }

        internal void Draw(Ribbon rib, float t, float floor)
        {
            Mirror = _m;
            if (t < _breaks)
            {
                float open = OutExpo((t + 0.8f * Frame) / (4f * Frame)), run = t * 3f, cracked = Ramp(3f * Frame, _breaks, t);
                Paint(rib, Band.Rim, Ink, open, run);
                Paint(rib, Band.Water, Body, open, run);
                Paint(rib, Band.Shade, Deep, open, run);
                Paint(rib, Band.Light, Glass, open, run);
                Paint(rib, Band.Foam, Foam, open, run);
                Gleam(rib, 0.16f, 0.56f, 0.30f, 0.16f, open);
                Gleam(rib, -0.42f, -0.12f, 0.32f, 0.08f, open);
                for (int i = 1; cracked > 0f && i < _rows; i++)
                {
                    Line(rib, Corner(i, 0), Corner(i, 1), 0.007f * cracked);
                    Line(rib, Corner(i, 1), Corner(i, 2), 0.007f * cracked);
                }
            }
            else
                for (int pass = 0; pass < 2; pass++)
                {
                    for (int k = 0; k < _rows * 4; k++) Shard(rib, k, t - _breaks, floor, pass == 0);
                    _drops.Draw(rib, t, floor, pass == 0);
                }
            Mirror = 1f;
        }

        void Shard(Ribbon rib, int k, float t, float floor, bool ink)
        {
            float life = Pick(k, _seed + 3f, 0.2f, 0.4f) * (_perfect ? 1.2f : 1f), u = t / life;
            if (u >= 1f) return;
            int i = k / 4, j = k / 2 % 2;
            Vector2 a = Corner(i, j), c = Corner(i + 1, j + 1), b = k % 2 == 0 ? Corner(i + 1, j) : c;
            if (k % 2 != 0) c = Corner(i, j + 1);
            Vector2 m = (a + b + c) / 3f, v = ((m - (_p - _d * (_size * 0.55f))).normalized + _d * 0.9f).normalized;
            float speed = Pick(k, _seed + 4f, 2.2f, 5.2f) * (_perfect ? 1.5f : 1f), slow = Mathf.Exp(-3f * t), run = (1f - slow) / 3f;
            Vector2 at = m + v * (speed * run) + Vector2.up * (0.5f * run - 0.5f * Gravity * t * t);
            at.y = Mathf.Max(floor, at.y);
            if (u > 0.42f)
            {
                float area = Mathf.Abs((b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x)) * 0.5f, gone = Mathf.InverseLerp(0.42f, 1f, u);
                MizuchiWater.Drop(rib, at, v * (speed * slow) + Vector2.up * (0.5f - Gravity * t), Mathf.Min(0.05f, Mathf.Sqrt(area) * 0.36f) * (1f - gone * gone * gone), floor, ink);
                return;
            }
            float turn = Pick(k, _seed + 5f, -420f, 420f) * t, flip = Mathf.Cos(Pick(k, _seed + 6f, 3f, 11f) * t), size = 1f - 0.45f * Mathf.InverseLerp(0f, 0.42f, u);
            Vector2 Turned(Vector2 p) { p -= m; return at + KMath.Rot(new Vector2(p.x * flip, p.y), turn) * size; }
            (a, b, c) = (Turned(a), Turned(b), Turned(c));
            if (ink)
            {
                Vector2 g = (a + b + c) / 3f;
                float e = 0.02f * size;
                rib.AddTriangle(Out(a + (a - g).normalized * e), Out(b + (b - g).normalized * e), Out(c + (c - g).normalized * e), Ink, Ink, Ink);
                return;
            }
            Color body = (k % 5) switch { 1 => Glass, 2 => Deep, 4 => Foam, _ => Body }, lit = k % 5 == 4 ? Glass : Foam;
            rib.AddTriangle(Out(a), Out(b), Out(c), body, body, body);
            rib.AddTriangle(Out(a), Out(b), Out(a + (c - a) * 0.28f), lit, lit, lit);
        }
    }

    /// <summary>A foot in the wet: a flat plate of water and two small tongues. He lands in a low crown thrown to both sides.</summary>
    internal sealed class MizuchiStep
    {
        readonly MizuchiTongue[] _t;
        readonly MizuchiDrops _drops;
        readonly Vector2 _p;
        readonly float _weight;

        internal MizuchiStep(Vector2 p, float weight, float seed)
        {
            (_p, _weight) = (p, weight);
            int n = weight < 0.5f ? 2 : 6;
            _t = new MizuchiTongue[n];
            _drops = new MizuchiDrops(n);
            for (int i = 0; i < n; i++)
            {
                Vector2 v = KMath.Dir((n > 2 ? (i + 0.5f) / n * 150f + 15f : i == 0 ? 140f : 38f) + Pick(i, seed, -8f, 8f));
                float length = (0.10f + 0.30f * weight) * Pick(i, seed + 1f, 0.8f, 1.2f) * (1.15f - 0.5f * v.y);
                _t[i] = new MizuchiTongue { v = v, length = length, width = 0.018f + 0.03f * weight, curl = v.x > 0f ? -0.25f : 0.25f };
                _drops.Throw(p + v * (length * 0.7f), v * (length * 8f) + Vector2.up * 0.4f, 0.012f + 0.012f * weight * Pick(i, seed + 2f, 0.8f, 1.4f), 3f * Frame, 0.26f);
            }
        }

        internal void Draw(Ribbon rib, float t, float floor)
        {
            float u = t / ((_weight < 0.5f ? 9f : 14f) * Frame);
            for (int pass = 0; pass < 2; pass++)
            {
                if (u < 1f)
                {
                    float r = (0.10f + 0.42f * _weight) * (0.4f + 0.6f * OutExpo(u)), w = (0.016f + 0.022f * _weight) * Mathf.Pow(1f - u, 0.8f);
                    Begin();
                    for (int i = 0; i <= 16; i++)
                    {
                        float q = i / 8f - 1f, k = Root(1f - q * q);
                        Put(new Vector2(_p.x + q * r, floor + 0.012f), w * k * (1f + 0.6f * Mathf.Abs(q)), w * 0.3f * k);
                    }
                    Flow(rib, Look.Lip, pass == 0, 0.007f);
                }
                foreach (var o in _t)
                    Tongue(rib, _p, o.v, o.length, o.width, Ramp(2f * Frame, (7f + 3f * _weight) * Frame, t), 0.3f + 0.7f * OutExpo(t / (4f * Frame)), 0.8f * Gravity * t * t, Look.Lip,
                        pass == 0, 0.007f, o.length * 30f, 14, o.curl);
                _drops.Draw(rib, t, floor, pass == 0);
            }
        }
    }

    public partial class Vfx
    {
        static float MizuchiSeed => Random.Range(0f, 20f);

        /// <summary>A blow of hers that landed: a light one 0.55 metres, a heavy one 0.85.</summary>
        internal void MizuchiHit(Vector2 p, Vector2 d, float size, bool heavy, float floor)
        {
            var burst = new MizuchiBurst(p, d, size, heavy, MizuchiSeed);
            MizuchiShow("MizuchiBurst", MizuchiSplash, 0.62f, true, (rib, t) => burst.Draw(rib, t, floor));
        }

        /// <summary>The sweet spot. <paramref name="under"/>: under the dragon.</summary>
        internal void MizuchiTip(Vector2 p, Vector2 d, float size, float floor, bool under = false)
        {
            var crown = new MizuchiCrown(p, d, size, 9, 0.36f, MizuchiSeed, d.x);
            MizuchiShow("MizuchiCrown", under ? MizuchiFront + 3 : MizuchiSplash + 2, 0.6f, true, (rib, t) => crown.Draw(rib, t, floor));
        }

        /// <summary>A blow from inside the shaft.</summary>
        internal void MizuchiDullHit(Vector2 p, Vector2 d, float size, float floor)
        {
            var slap = new MizuchiSlap(p, d, size, MizuchiSeed);
            MizuchiShow("MizuchiSlap", MizuchiSplash, 0.4f, true, (rib, t) => slap.Draw(rib, t, floor));
        }

        internal void MizuchiGuarded(Vector2 p, Vector2 d, float size, bool heavy, float floor)
        {
            var curls = new MizuchiGuardCurls(p, d, size, heavy, MizuchiSeed);
            MizuchiShow("MizuchiGuard", MizuchiSplash, 0.45f, true, (rib, t) => curls.Draw(rib, t, floor));
        }

        /// <summary>The sheet of a parry between them at <paramref name="p"/>, its face toward the one who struck.</summary>
        internal void MizuchiParry(Vector2 p, Vector2 toward, float size, bool perfect, float floor)
        {
            var sheet = new MizuchiSheet(p, toward, size, perfect, MizuchiSeed);
            MizuchiShow("MizuchiSheet", MizuchiSplash + 1, 0.62f, true, (rib, t) => sheet.Draw(rib, t, floor));
        }

        /// <summary>A foot on the deck, or a landing (<paramref name="weight"/> from .5).</summary>
        internal void MizuchiFoot(Vector2 p, float weight, float floor)
        {
            var step = new MizuchiStep(new Vector2(p.x, floor), weight, MizuchiSeed);
            MizuchiShow("MizuchiStep", MizuchiFront - 2, 0.36f, false, (rib, t) => step.Draw(rib, t, floor));
        }
    }
}
