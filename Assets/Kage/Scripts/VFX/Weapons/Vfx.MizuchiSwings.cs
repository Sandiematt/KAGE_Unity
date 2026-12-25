using UnityEngine;
using static Kage.MizuchiWater;

namespace Kage
{
    /// <summary>
    /// The hydro-jet of a thrust: two hair streams run up the shaft into the point, a lance of water leaves it, white inside, its far end broken into tongues. Then the pressure is gone:
    /// it necks into beads from that end, and they fall. It stays on the point while the blow is live (<see cref="Hold"/>) and in the air after it.
    /// </summary>
    internal sealed class MizuchiJet
    {
        // each tongue of the broken end: its lean in degrees, its length and where it leaves, both of the jet's
        static readonly Vector3[] Forks = { new(9f, 0.52f, 0.50f), new(-8f, 0.60f, 0.44f), new(21f, 0.34f, 0.38f), new(-19f, 0.40f, 0.34f), new(33f, 0.22f, 0.26f) };
        const float Back = 0.55f;                   // metres of shaft the hair streams run along

        internal const float Life = 0.75f;
        readonly float _w, _seed, _m, _tearFrom, _tearTo;
        readonly bool _heavy;
        readonly int _beads;
        readonly MizuchiDrops _drops;
        float _reach, _skip;
        bool _spray, _torn;
        Vector2 _tip, _d;

        internal MizuchiJet(float width, float reach, bool heavy, float seed, float facing)
        {
            (_w, _reach, _heavy, _seed, _m) = (width, reach, heavy, seed, facing < 0f ? -1f : 1f);
            _beads = heavy ? 9 : 7;
            _tearFrom = (heavy ? 6f : 4f) * Frame;
            _tearTo = (heavy ? 14f : 10f) * Frame;
            _drops = new MizuchiDrops(heavy ? 26 : 16);
        }

        /// <summary>The drawn point and the way the shaft lies, while the blow is live.</summary>
        internal void Hold(Vector2 grip, Vector2 tip)
        {
            _tip = new Vector2(tip.x * _m, tip.y);
            var d = new Vector2((tip.x - grip.x) * _m, tip.y - grip.y);
            if (d.sqrMagnitude > 1e-4f) _d = d.normalized;
        }

        /// <summary>It has met somebody, and the blow is held: the lance stands at its full length through the hold.</summary>
        internal void Rush() => _skip = Mathf.Max(_skip, 3.2f * Frame);

        /// <summary>It goes no further than <paramref name="share"/> of its reach: against a guard, or a body inside the shaft.</summary>
        internal void Choke(float share) => _reach *= share;

        float X(float q, float t)
        {
            float far = _reach * (0.3f + 0.7f * OutExpo((t + 0.5f * Frame) / (4.5f * Frame)));
            float near = -0.03f + _reach * 0.5f * Ramp(4f * Frame, 13f * Frame, t);
            return Mathf.Lerp(near, far, q);
        }

        float Torn(float q) => _tearTo - q * 0.4f * (_tearTo - _tearFrom);

        void Spray()
        {
            _spray = true;
            for (int i = 0; i < (_heavy ? 14 : 7); i++)
            {
                Vector2 v = KMath.Rot(_d, Pick(i, _seed + 5f, -30f, 30f));
                float speed = Pick(i, _seed + 6f, 2.2f, 6.5f);
                _drops.Throw(_tip + _d * (_reach * Pick(i, _seed + 7f, 0.35f, 0.95f)), v * speed + Vector2.up * 0.9f, _w * Pick(i, _seed + 8f, 0.13f, 0.30f),
                    Pick(i, _seed + 9f, 1.5f, 5f) * Frame, 0.3f + 0.12f * Hash(i, _seed + 4f));
            }
        }

        // What the body has necked into, thrown where each bead hangs as it comes loose.
        void Tear()
        {
            _torn = true;
            Vector2 side = Perp(_d);
            for (int i = 0; i < _beads; i++)
            {
                float q = (i + 0.5f) / _beads, at = Torn(q);
                _drops.Throw(_tip + _d * X(q, at) + side * ((Hash(i, _seed + 1f) - 0.5f) * _w * 0.9f), _d * (0.8f + 2.2f * q) + side * Pick(i, _seed + 2f, -0.7f, 1.2f),
                    _w * (0.30f + 0.34f * Hash(i, _seed)) * (1f - 0.35f * q), at, 0.26f + 0.16f * Hash(i, _seed + 3f));
            }
        }

        internal void Draw(Ribbon rib, float t, float floor)
        {
            t += _skip;
            (Mirror, Deck) = (_m, floor);
            if (!_spray) Spray();
            if (!_torn && t >= _tearFrom) Tear();
            for (int pass = 0; pass < 2; pass++)
            {
                bool ink = pass == 0;
                Sheath(rib, t, ink);
                if (_heavy) Skirt(rib, t, ink, true);
                for (int k = 0; k < (_heavy ? 5 : 3); k++)
                {
                    float s = t - (0.4f + k * 0.5f) * Frame;
                    if (s <= 0f) continue;
                    var f = Forks[k];
                    Tongue(rib, _tip + _d * X(f.z, t), KMath.Rot(_d, f.x + Pick(k, _seed + 11f, -3f, 3f)), f.y * _reach, _w * (0.34f - 0.03f * k), Ramp(3f * Frame, 11f * Frame, s),
                        OutExpo(s / (6f * Frame)), 1.6f * Gravity * s * s, Look.Lip, ink, 0.010f, t * 60f + k, 16, f.x > 0f ? 0.12f : -0.12f);
                }
                Lance(rib, t, ink);
                if (_heavy) Skirt(rib, t, ink, false);
                _drops.Draw(rib, t, floor, ink);
            }
            (Mirror, Deck) = (1f, NoDeck);
        }

        void Lance(Ribbon rib, float t, bool ink)
        {
            const int n = 96;
            if (t > _tearTo) return;
            Begin();
            float late = Mathf.Max(0f, t - 0.05f), fall = 0.5f * Gravity * late * late;
            Vector2 side = Perp(_d);
            for (int i = 0; i <= n; i++)
            {
                float q = i / (float)n, x = X(q, t), end = Mathf.Max(0f, (q - 0.24f) / 0.76f);
                float w = _w * (0.16f + 0.84f * Ramp(-0.02f, 0.24f, q)) * (1f - Mathf.Pow(end, 1.7f)), tear = Mathf.InverseLerp(_tearFrom, Torn(q), t);
                w *= tear >= 1f ? 0f : Root(1f - 2.05f * tear * tear * (0.5f + 0.5f * Mathf.Cos(2f * Mathf.PI * q * _beads))) * (1f - 0.45f * tear);
                float ripple = 0.16f * q + 0.1f;
                Put(_tip + _d * x + side * (_w * 0.16f * Mathf.Sin(q * 10f - t * 46f + _seed) * q) + Vector2.down * (fall * q),
                    w * (1f + ripple * Mathf.Sin(q * 34f - t * 120f + _seed)), w * (1f + ripple * Mathf.Sin(q * 27f - t * 105f + _seed * 2f + 1.7f)));
            }
            Flow(rib, Look.Jet, ink, _heavy ? 0.015f : 0.012f, t * 60f);
        }

        // The collar a heavy thrust tears off the point: broken arcs of a ring, the far ones behind the lance.
        void Skirt(Ribbon rib, float t, bool ink, bool far)
        {
            for (int k = 0; k < 2; k++)
            {
                float u = (t - k * 1.5f * Frame) / (8f * Frame);
                if (u < 0f || u >= 1f) continue;
                Vector2 c = _tip + _d * (0.05f + k * 0.2f * _reach + 0.16f * OutExpo(u));
                float r = _w * (1.1f + (1.4f - 0.3f * k) * OutExpo(u)), w = 0.024f * (1f - u * u);
                if (far) Hoop(rib, c, _d, r, 0.34f, w, Mathf.PI * 0.62f + k * 0.2f, Mathf.PI * 1.5f, ink);
                else Hoop(rib, c, _d, r, 0.34f, w, -Mathf.PI * 0.42f, Mathf.PI * 0.36f - k * 0.25f, ink);
            }
        }

        void Sheath(Ribbon rib, float t, bool ink)
        {
            float leave = Ramp(1f * Frame, 6f * Frame, t);
            if (leave >= 1f) return;
            float grow = Ramp(-3f * Frame, 1f * Frame, t);
            Vector2 side = Perp(_d);
            for (int k = -1; k <= 1; k += 2)
            {
                Begin();
                for (int i = 0; i <= 16; i++)
                {
                    float q = i / 16f, z = Mathf.Lerp(leave, grow, q), w = _w * 0.17f * Arch(q * 0.9f + 0.05f);
                    float off = k * (0.075f * Mathf.Pow(1f - z, 0.6f) + 0.014f) * (1f + 0.25f * Mathf.Sin(z * 14f - t * 60f));
                    Put(_tip - _d * (Back * (1f - z)) + side * off, w, w);
                }
                Flow(rib, Look.Lip, ink, 0.008f, t * 50f);
            }
        }
    }

    /// <summary>
    /// The water a sweep drags after the point, or after his boot: it hangs where the point went, with two threads inside it. Its crest breaks into claws, then it tears from its oldest end
    /// and falls as drops. Fed with every drawing of the cut (<see cref="Push"/>), so the arc is the one he drew.
    /// </summary>
    internal sealed class MizuchiRibbon
    {
        const int N = 72, Most = 56;
        const float Hang = 0.07f, TearFrom = 0.10f, TearTo = 0.21f, Longest = 2.6f;
        const float Still = 2.5f;                   // metres a second: the point hardly moves any more

        readonly Vector2[] _hold = new Vector2[Most], _end = new Vector2[Most];
        readonly float[] _born = new float[Most], _at = new float[Most];
        readonly float _w, _seed, _m;
        readonly MizuchiDrops _drops = new(44);
        int _n, _k;
        float _length, _turn, _next = 0.22f;
        Vector2 _way;

        // Laid out for one call at a time.
        static readonly Vector2[] P = new Vector2[N], Q = new Vector2[N], Ray = new Vector2[N], T = new Vector2[N], O = new Vector2[N];
        static readonly float[] Born = new float[N];

        internal MizuchiRibbon(float width, float seed, float facing) => (_w, _seed, _m) = (width, seed, facing < 0f ? -1f : 1f);

        /// <summary>The seconds it has been drawn, by the clock it is drawn on.</summary>
        internal float Clock { get; private set; }
        /// <summary>The cut is over: nothing more is added.</summary>
        internal bool Shut { get; private set; }
        internal void Close() => Shut = true;

        internal void Push(Vector2 hold, Vector2 tip, float now)
        {
            if (Shut) return;
            hold.x *= _m;
            tip.x *= _m;
            if (_n > 0)
            {
                Vector2 go = tip - _end[_n - 1];
                float step = go.magnitude;
                if (step < 0.03f) return;
                if (_length > 0.8f && step < Still * (now - _born[_n - 1])) { Shut = true; return; }          // the swing is over: what follows is only the hold
                if (_n > 1 && Vector2.Dot(go, _way) < -0.5f * step)
                {
                    // it turned back. After a whole cut that is its end; before, it was only drawn back for this one
                    if (_length > 1f) { Shut = true; return; }
                    (_hold[0], _end[0], _born[0], _at[0]) = (_hold[_n - 1], _end[_n - 1], _born[_n - 1], 0f);
                    (_n, _length, _turn, _next) = (1, 0f, 0f, 0.22f);
                }
                _way = go / step;
                Vector2 a = _end[_n - 1] - _hold[_n - 1], b = tip - hold;
                _turn += a.x * b.y - a.y * b.x;
                _length += step;
                if (_n == Most)
                {
                    _n--;
                    System.Array.Copy(_hold, 1, _hold, 0, _n);
                    System.Array.Copy(_end, 1, _end, 0, _n);
                    System.Array.Copy(_born, 1, _born, 0, _n);
                    System.Array.Copy(_at, 1, _at, 0, _n);
                }
            }
            (_hold[_n], _end[_n], _born[_n], _at[_n]) = (hold, tip, now, _length);
            _n++;
        }

        // N even places along the newest metres of it, swung round the hand between two drawings and rounded, so 45 drawings a second leave no corners.
        void Lay(float length)
        {
            float from = _length - length;
            int j = 1;
            for (int i = 0; i < N; i++)
            {
                float at = Mathf.Lerp(from, _length, i / (N - 1f));
                while (j < _n - 1 && _at[j] < at) j++;
                float k = Mathf.InverseLerp(_at[j - 1], _at[j], at);
                Vector2 a = _end[j - 1] - _hold[j - 1], b = _end[j] - _hold[j];
                Vector2 ray = KMath.Dir(Mathf.LerpAngle(KMath.Ang(a), KMath.Ang(b), k));
                P[i] = Vector2.Lerp(_hold[j - 1], _hold[j], k) + ray * Mathf.Lerp(a.magnitude, b.magnitude, k);
                Ray[i] = ray;
                Born[i] = Mathf.Lerp(_born[j - 1], _born[j], k);
            }
            for (int pass = 0; pass < 5; pass++)
            {
                for (int i = 1; i < N - 1; i++) Q[i] = (P[i - 1] + 2f * P[i] + P[i + 1]) * 0.25f;
                for (int i = 1; i < N - 1; i++) P[i] = Q[i];
            }
            float sign = _turn <= 0f ? 1f : -1f;
            for (int i = 0; i < N; i++)
            {
                T[i] = (P[Mathf.Min(N - 1, i + 1)] - P[Mathf.Max(0, i - 1)]).normalized;
                O[i] = Perp(T[i]) * sign;
            }
        }

        /// <summary>Where the water of place <paramref name="i"/> is, <paramref name="age"/> seconds after the point left it there: it coasts on, hangs, and falls.</summary>
        static Vector2 Fallen(int i, float age, float floor)
        {
            float coast = (1f - Mathf.Exp(-7f * Mathf.Max(0f, age))) / 7f, f = Mathf.Max(0f, age - Hang);
            Vector2 p = P[i] + (T[i] * 1.6f + O[i] * 0.8f) * coast;
            p.y = Mathf.Max(floor + 0.02f, p.y - 0.6f * Gravity * f * f);
            return p;
        }

        internal void Draw(Ribbon rib, float now, float floor)
        {
            Clock = now;
            if (_n < 2 || _length < 0.12f) return;
            Mirror = _m;
            float w = _w * Ramp(0.1f, 1.2f, _length), length = Mathf.Min(Longest, _length);
            Lay(length);
            Shed(w, length, floor);
            for (int pass = 0; pass < 2; pass++)
            {
                bool ink = pass == 0;
                Strand(rib, now, length, floor, w * 1.5f, w * 0.11f, 0.16f, 0.9f, 0f, ink);
                Strand(rib, now, length, floor, w * 2.1f, w * 0.06f, 0.34f, 0.8f, 0f, ink);
                Strand(rib, now, length, floor, 0f, w, 0f, 1f, w * 0.62f, ink);
                _drops.Draw(rib, now, floor, ink);
            }
            Mirror = 1f;
        }

        // What each new stretch of it will fall as, and the spray its crest throws at once.
        void Shed(float w, float length, float floor)
        {
            _next = Mathf.Max(_next, _length - length + 0.1f);
            while (_next < _length - 0.02f)
            {
                int i = Mathf.Clamp((int)((_next - (_length - length)) / length * (N - 1)), 0, N - 1), k = _k++;
                float H(int j) => Hash(k, _seed + j);
                _next += 0.05f + 0.17f * H(0);
                float late = TearTo * (0.78f + 0.36f * H(1)), f = Mathf.Max(0f, late - Hang), big = 0.10f + 0.24f * H(4) * H(4), swing = (H(8) - 0.2f) * 1.3f;
                Vector2 v = T[i] * (0.5f + 1.8f * H(2)) + O[i] * swing + Vector2.down * (1.2f * Gravity * f);
                _drops.Throw(Fallen(i, late, floor) - O[i] * (w * (0.05f + 0.8f * H(3))), v, w * big + 0.008f, Born[i] + late, 0.26f + 0.16f * H(9));
                if (H(5) < 0.6f)
                    _drops.Throw(P[i] + O[i] * 0.03f, T[i] * (1.4f + 2.4f * H(6)) + O[i] * (0.8f + 2.2f * H(7)) + Vector2.up * 0.4f, w * (0.05f + 0.08f * H(10)) + 0.006f,
                        Born[i] + (2f + 3f * H(11)) * Frame, 0.3f);
            }
        }

        void Strand(Ribbon rib, float now, float length, float floor, float inside, float width, float from, float to, float crest, bool ink)
        {
            Begin();
            bool forward = _turn <= 0f;             // the crest is on the left of the path it is laid along
            for (int j = 0; j < N; j++)
            {
                int i = forward ? j : N - 1 - j;
                float q = i / (N - 1f), z = Mathf.InverseLerp(from, to, q), age = now - Born[i], along = _length - length + q * length;
                float shape = crest > 0f ? Mathf.Pow(Ramp(0f, 0.66f, z), 0.85f) * (1f - 0.8f * Mathf.Pow(Ramp(0.78f, 1f, z), 1.4f)) : Arch(z);
                float early = crest > 0f ? 0f : 1f, tear = Mathf.InverseLerp(TearFrom + 0.03f * (1f - q) - early * 0.02f, TearTo + 0.02f * q - early * 0.03f, age);
                float neck = tear >= 1f ? 0f : Root(1f - 2.05f * tear * tear * (0.5f + 0.5f * Mathf.Cos(2f * Mathf.PI * along / 0.13f + _seed + 1.4f * Mathf.Sin(along * 6f))));
                float w = width * shape * (1f - 0.4f * Ramp(0.06f, 0.22f, age)) * (1f + 0.1f * Mathf.Sin(along * 9f + _seed)) * neck;
                float claw = 0f;
                if (crest > 0f && w > 0.003f)
                    claw = neck * crest * Claw(along / 0.36f + 0.25f * Mathf.Sin(along * 4f + _seed)) * (0.18f + 0.82f * Ramp(0f, 0.1f, age)) * shape * (1f - tear);
                Vector2 at = Fallen(i, age, floor);
                if (inside > 0f) at -= (O[i] + Ray[i] * 1.2f).normalized * (inside * (0.35f + 0.65f * Arch(z)));
                Put(at, claw, w, forward ? claw * 0.9f : -claw * 0.9f);
            }
            Flow(rib, Look.Lip, ink, crest > 0f ? 0.012f : 0.008f, now * 30f);
        }
    }

    /// <summary>The bow wave of a dash: a low crest that rolls ahead of his feet, ripples left behind it. It lies down when he slows.</summary>
    internal sealed class MizuchiBow
    {
        internal const float Life = 1.6f;
        readonly float _m, _height, _seed;
        readonly MizuchiDrops _drops = new(20);
        float _x, _since, _spray, _clock;
        bool _driven;
        int _k;

        internal MizuchiBow(float dir, float height, float seed) => (_m, _height, _seed) = (dir < 0f ? -1f : 1f, height, seed);
        internal float Dir => _m;

        /// <summary>He is dashing behind it, and its foot is at world <paramref name="x"/>. Not called for a picture, it rolls on by itself and lies down.</summary>
        internal void Drive(float x) => (_x, _driven) = (x * _m, true);

        internal void Draw(Ribbon rib, float t, float floor)
        {
            float dt = Mathf.Max(0f, t - _clock);
            _clock = t;
            if (_driven) (_since, _driven) = (0f, false);
            else { _x += 1.9f * Mathf.Exp(-12f * _since) * dt; _since += dt; }
            float fall = Ramp(1f * Frame, 9f * Frame, _since), h = _height * Ramp(-1f * Frame, 4f * Frame, t);
            Mirror = _m;
            while (_spray < t && fall < 0.5f)
            {
                _spray += 0.035f;
                int k = _k++;
                _drops.Throw(new Vector2(_x + Pick(k, _seed, -0.05f, 0.12f), floor + h * Pick(k, _seed + 1f, 0.6f, 1f)), new Vector2(Pick(k, _seed + 2f, -1.4f, 1.6f), Pick(k, _seed + 3f, 0.6f, 2f)),
                    Pick(k, _seed + 4f, 0.010f, 0.024f), t, 0.32f);
            }
            for (int pass = 0; pass < 2; pass++)
            {
                bool ink = pass == 0;
                if (fall < 1f)
                {
                    Crest(rib, _x, floor, h, t, fall, ink);
                    Wake(rib, _x, floor, t, fall, ink);
                }
                _drops.Draw(rib, t, floor, ink);
            }
            Mirror = 1f;
        }

        /// <summary>The wave itself, rolling to the right: up from its wake, over, and down in a hook of foam.</summary>
        internal static void Crest(Ribbon rib, float x, float floor, float h, float age, float fall, bool ink)
        {
            const int n = 30;
            const float wake = 0.95f;
            Begin();
            for (int i = 0; i <= n; i++)
            {
                float q = i / (float)n, w;
                Vector2 o;
                if (q < 0.62f)
                {
                    float z = q / 0.62f;
                    o = new Vector2(-wake + z * (wake + 0.02f), h * (0.03f + 0.97f * Mathf.Pow(z, 2.1f)));
                    w = h * (0.03f + 0.46f * Mathf.Pow(z, 1.4f));
                }
                else
                {
                    float b = (q - 0.62f) / 0.38f, a = b * Mathf.PI * 0.98f;
                    o = new Vector2(0.02f + h * 0.44f * Mathf.Sin(a), h * (1f - 0.36f * (1f - Mathf.Cos(a))));
                    w = h * (0.49f * Mathf.Pow(1f - b, 0.9f) + 0.01f);
                }
                float claw = q > 0.1f && q < 0.72f ? h * 0.16f * Claw(q * 4.5f - age * 5f) * (1f - fall) : 0f;
                Put(new Vector2(x + o.x, floor + Mathf.Max(0f, o.y * (1f - fall))), claw, w * (1f - fall));
            }
            Flow(rib, Look.Lip, ink, 0.011f, age * 40f);
        }

        static void Wake(Ribbon rib, float x, float floor, float age, float fall, bool ink)
        {
            for (int k = 0; k < 3; k++)
            {
                float a = Mathf.Repeat(age * 2.2f + k * 0.33f, 1f), c = x - (0.25f + 0.95f * a + 0.1f * k), r = 0.12f + 0.12f * a, w = 0.016f * (1f - a) * (1f - fall);
                Begin();
                for (int i = 0; i <= 8; i++)
                {
                    float s = i / 4f - 1f, ww = w * Root(1f - s * s);
                    Put(new Vector2(c + s * r, floor + 0.012f), ww, ww * 0.4f);
                }
                Flow(rib, Look.Lip, ink, 0.006f);
            }
        }
    }

    public partial class Vfx
    {
        /// <summary>The jet of a thrust. Keep it on the point (<see cref="MizuchiJet.Hold"/>) while the blow is live.</summary>
        internal MizuchiJet MizuchiThrust(Vector2 grip, Vector2 tip, float width, float reach, bool heavy, float facing, float floor)
        {
            var jet = new MizuchiJet(width, reach, heavy, Random.Range(0f, 20f), facing);
            jet.Hold(grip, tip);
            MizuchiShow("MizuchiJet", MizuchiFront, MizuchiJet.Life, false, (rib, t) => jet.Draw(rib, t, floor));
            return jet;
        }

        /// <summary>The ribbon of a sweep, <paramref name="width"/> metres at its widest. Feed it the drawings of the cut (<see cref="MizuchiRibbon.Push"/>).</summary>
        internal MizuchiRibbon MizuchiSweep(float width, float facing, float floor, float life)
        {
            var ribbon = new MizuchiRibbon(width, Random.Range(0f, 20f), facing);
            MizuchiShow("MizuchiRibbon", MizuchiFront + 1, life, false, (rib, t) => ribbon.Draw(rib, t, floor));
            return ribbon;
        }

        internal MizuchiBow MizuchiBowWave(float dir, float height, float floor)
        {
            var bow = new MizuchiBow(dir, height, Random.Range(0f, 20f));
            MizuchiShow("MizuchiBow", MizuchiFront + 2, MizuchiBow.Life, false, (rib, t) => bow.Draw(rib, t, floor));
            return bow;
        }

        /// <summary>
        /// The sign of a blow as he draws the spear back: drops run to its point, and before a heavy one a thread of water winds up the shaft. It counts the frames of the move itself, to
        /// <paramref name="until"/>, and is gone if he does anything else.
        /// </summary>
        internal void MizuchiGather(Fighter f, MoveDef move, float until, bool heavy)
        {
            float seed = Random.Range(0f, 20f), life = (until + 3f) / 60f / Mathf.Clamp(f.PlaybackRate, 0.4f, 2f);
            if (heavy) MizuchiShow("MizuchiGatherBehind", BehindBoth(f, 6), life, false, (rib, t) => MizuchiGathering(rib, f, move, t, until, true, heavy, seed));
            MizuchiShow("MizuchiGather", MizuchiFront, life, false, (rib, t) => MizuchiGathering(rib, f, move, t, until, false, heavy, seed));
        }

        static void MizuchiGathering(Ribbon rib, Fighter f, MoveDef move, float t, float until, bool far, bool heavy, float seed)
        {
            if (f == null || f.rig == null || f.state != FState.Attack || f.move != move) return;
            float u = Mathf.Clamp01(f.MoveTime / until);
            Vector2 grip = f.SeenWeapon(0f), tip = f.SeenWeapon(1f), d = (tip - grip).normalized, n = Perp(d);
            float length = (tip - grip).magnitude;
            for (int i = 0; !far && i < (heavy ? 5 : 3); i++)
            {
                float z = Mathf.InverseLerp(i * 0.16f, i * 0.16f + 0.52f, u);
                if (z <= 0f || z >= 1f) continue;
                float a = Pick(i, seed, 0f, 2f * Mathf.PI) + z * 2.4f;
                Vector2 c = tip + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * ((heavy ? 0.32f : 0.24f) * (1f - z * z));
                float r = (heavy ? 0.027f : 0.021f) * Arch(z + 0.1f);
                MizuchiWater.Drop(rib, c, (tip - c) * 4f, r, -99f, true);
                MizuchiWater.Drop(rib, c, (tip - c) * 4f, r, -99f, false);
            }
            if (!heavy) return;
            float head = Ramp(0.1f, 0.95f, u), tail = Ramp(0.55f, 1.12f, u), amp = 0.055f * (1f - 0.4f * u);
            const int m = 44;
            for (int pass = 0; pass < 2; pass++)
            {
                Begin();
                for (int i = 0; i <= m; i++)
                {
                    float q = i / (float)m, z = Mathf.Lerp(tail, head, q), a = z * 15f - t * 26f, c = Mathf.Cos(a);
                    float w = c < 0f == far ? 0.017f * Mathf.Pow(Arch(q), 0.6f) * Mathf.Min(1f, Mathf.Abs(c) * 3.5f) : 0f;
                    Put(grip + d * ((0.12f + 0.80f * z) * length) + n * (amp * Mathf.Sin(a)), w, w);
                }
                Flow(rib, Look.Lip, pass == 0, 0.007f);
            }
        }

        /// <summary>Tide Turn: two currents chase each other round the head of the spear while the stance catches blows (frames <paramref name="from"/> to <paramref name="to"/>).</summary>
        internal void MizuchiTideTurn(Fighter f, MoveDef move, float from, float to)
        {
            float life = (to + 8f) / 60f / Mathf.Clamp(f.PlaybackRate, 0.4f, 2f);
            MizuchiShow("MizuchiTurnBehind", BehindBoth(f, 6), life, false, (rib, t) => MizuchiTurning(rib, f, move, t, from, to, true));
            MizuchiShow("MizuchiTurn", MizuchiFront, life, false, (rib, t) => MizuchiTurning(rib, f, move, t, from, to, false));
        }

        static void MizuchiTurning(Ribbon rib, Fighter f, MoveDef move, float t, float from, float to, bool far)
        {
            if (f == null || f.rig == null || f.state != FState.Attack || f.move != move) return;
            float at = f.MoveTime, on = Ramp(from - 3f, from + 2f, at) * (1f - Ramp(to, to + 6f, at));
            if (on <= 0f) return;
            Vector2 grip = f.SeenWeapon(0f), tip = f.SeenWeapon(1f), d = (tip - grip).normalized, n = Perp(d), c = Vector2.Lerp(grip, tip, 0.75f);
            const float r = 0.34f;
            const int m = 40;
            for (int pass = 0; pass < 2; pass++)
                for (int k = 0; k < 2; k++)
                {
                    Begin();
                    for (int i = 0; i <= m; i++)
                    {
                        float q = i / (float)m, a = k * Mathf.PI + q * Mathf.PI * 0.86f * on - t * 11f, side = Mathf.Cos(a);
                        float w = side < 0f == far ? r * 0.10f * Arch(Mathf.Pow(q, 1.6f)) * Mathf.Min(1f, Mathf.Abs(side) * 4f) * on : 0f;
                        Put(c + n * (r * Mathf.Sin(a)) + d * (r * 0.36f * side), w * 0.9f, w);
                    }
                    Flow(rib, Look.Lip, pass == 0, 0.009f, t * 30f);
                }
        }
    }
}
