using UnityEngine;

namespace Kage
{
    // The painting of Tsubame's storm (Vfx.Tsubame.cs): the bolt on a cut's way, the bolt between two places, the tooth, the swallowtails, the splinters.
    public partial class Vfx
    {
        public sealed partial class TsubameStorm
        {
            enum Part : byte { Main, Off, Limb }
            enum Layer : byte { Ink, Body, Lit }

            const int MostSegments = 16;
            const float InkEdge = 0.013f;                   // metres of ink round everything

            // Worked out and used within one call, on the main thread.
            static readonly Vector2[] P = new Vector2[Cut.Corners + 8];
            static readonly float[] W = new float[Cut.Corners + 8];
            static float _deck;                             // nothing goes through it

            // =====================================================================================
            //  THE CUT
            // =====================================================================================
            /// <summary>
            /// The way one blade, fist or boot was drawn, and the bolt struck on it. The corners lie at fixed distances from where the swing began, so what stands in the air never slides, however far
            /// the blade goes on. Every one ages from when the blade passed it: first thinner, then out, one splinter after another.
            /// </summary>
            sealed class Cut
            {
                public const int Corners = 38;
                const int Most = 30, Fine = 6;

                readonly Vector2[] _grip = new Vector2[Most], _tip = new Vector2[Most];
                readonly float[] _time = new float[Most];
                readonly bool[] _behind = new bool[Most];
                int _n;
                float _lost;                                // metres of its beginning that are forgotten

                public Part part;
                public float seed, struck, half, amp, pitch, life;
                public int forks;
                public bool heavy;
                float _ends;                                // his time by which it is gone, whatever its age

                // as it is on this frame
                public int corners;
                readonly Vector2[] _at = new Vector2[Corners], _out = new Vector2[Corners], _way = new Vector2[Corners];
                readonly float[] _wide = new float[Corners];
                readonly bool[] _alive = new bool[Corners], _under = new bool[Corners];
                int _strike;
                bool _fresh;

                static readonly Vector2[] Tip = new Vector2[Most * Fine], Hand = new Vector2[Most * Fine];
                static readonly float[] Born = new float[Most * Fine], Run = new float[Most * Fine];
                static readonly bool[] Back = new bool[Most * Fine];

                public void Clear() { _n = corners = 0; _lost = 0f; _ends = float.MaxValue; heavy = false; }
                public void Hurry(float by) => _ends = Mathf.Min(_ends, by);

                public void Add(Vector2 grip, Vector2 tip, float time, bool behind)
                {
                    if (_n > 0 && (tip - _tip[_n - 1]).sqrMagnitude < 0.03f * 0.03f) return;
                    if (_n == Most)
                    {
                        Lay(0, 0);
                        for (int i = 1; i < Fine; i++) _lost += (Tip[i] - Tip[i - 1]).magnitude;
                        _lost += (_tip[1] - Tip[Fine - 1]).magnitude;
                        _n--;
                        System.Array.Copy(_grip, 1, _grip, 0, _n);
                        System.Array.Copy(_tip, 1, _tip, 0, _n);
                        System.Array.Copy(_time, 1, _time, 0, _n);
                        System.Array.Copy(_behind, 1, _behind, 0, _n);
                    }
                    (_grip[_n], _tip[_n], _time[_n], _behind[_n]) = (grip, tip, time, behind);
                    _n++;
                }

                /// <summary>The way from drawing <paramref name="k"/> to the next, from place <paramref name="d"/> on. The blade turns round the hand between them: 45 pictures a second swing it by up to a right angle.</summary>
                int Lay(int k, int d)
                {
                    Vector2 r0 = _tip[k] - _grip[k], r1 = _tip[k + 1] - _grip[k + 1];
                    float l0 = r0.magnitude, l1 = r1.magnitude, from = KMath.Ang(r0), turn = Mathf.DeltaAngle(from, KMath.Ang(r1));
                    bool swings = Mathf.Min(l0, l1) > 0.25f && Mathf.Abs(turn) > 10f;
                    for (int i = 0; i < Fine; i++, d++)
                    {
                        float t = i / (float)Fine;
                        Hand[d] = Vector2.Lerp(_grip[k], _grip[k + 1], t);
                        Tip[d] = swings ? Hand[d] + KMath.Dir(from + turn * t) * Mathf.Lerp(l0, l1, t) : Vector2.Lerp(_tip[k], _tip[k + 1], t);
                        Born[d] = Mathf.Lerp(_time[k], _time[k + 1], t);
                        Back[d] = _behind[k];
                    }
                    return d;
                }

                /// <summary>
                /// Works out its corners for this frame: <paramref name="now"/> in his time, <paramref name="real"/> for the flicker. What he has overtaken, with his feet at <paramref name="feet"/>,
                /// lies behind him for as long as he stands in it: never over his mask.
                /// </summary>
                public void Shape(float now, float real, float feet, float facing)
                {
                    corners = 0;
                    if (_n < 2) return;
                    if (now - _time[_n - 1] > life || now >= _ends) { _n = 0; return; }
                    int d = 0;
                    for (int k = 0; k + 1 < _n; k++) d = Lay(k, d);
                    (Hand[d], Tip[d], Born[d], Back[d]) = (_grip[_n - 1], _tip[_n - 1], _time[_n - 1], _behind[_n - 1]);
                    d++;
                    Run[0] = _lost;
                    for (int i = 1; i < d; i++) Run[i] = Run[i - 1] + (Tip[i] - Tip[i - 1]).magnitude;
                    float whole = Run[d - 1];
                    if (whole - _lost < 0.12f) return;

                    _strike = Mathf.FloorToInt((real - struck) / Restrike);
                    _fresh = real - struck < 2f * Frame && !GameFeel.reduceFlash;
                    int last = Mathf.CeilToInt(whole / pitch - 1e-3f), first = Mathf.Max(Mathf.CeilToInt(_lost / pitch - 1e-3f), last - Corners + 1), j = 0;
                    float start = Mathf.Max(_lost, first * pitch);
                    for (int k = first; k <= last; k++, corners++)
                    {
                        bool inner = k > first && k < last;
                        float s = k == last ? whole : Mathf.Clamp((k + (inner ? (Hash(k * 3 + _strike * 17, seed) - 0.5f) * 0.85f : 0f)) * pitch, _lost, whole);
                        while (j < d - 2 && Run[j + 1] < s) j++;
                        while (j > 0 && Run[j] > s) j--;
                        float t = Mathf.InverseLerp(Run[j], Run[j + 1], s);
                        Vector2 at = Vector2.Lerp(Tip[j], Tip[j + 1], t), way = Tip[j + 1] - Tip[j];
                        way = way.sqrMagnitude > 1e-8f ? way.normalized : Vector2.right;
                        Vector2 away = Vector2.Perpendicular(way);
                        if (Vector2.Dot(away, Vector2.Lerp(Hand[j], Hand[j + 1], t) - at) > 0f) away = -away;
                        int c = corners;
                        _at[c] = inner ? at + away * (amp * Jump(k, _strike, seed)) : at;
                        _out[c] = away;
                        _way[c] = way;
                        float ahead = (at.x - feet) * facing;
                        _under[c] = Back[j] || ahead is > -0.5f and < 0.38f;

                        float u = Mathf.Clamp01((s - start) / Mathf.Max(0.01f, whole - start)), age = Mathf.Clamp01((now - Mathf.Lerp(Born[j], Born[j + 1], t)) / life);
                        if (_ends < float.MaxValue) age = Mathf.Max(age, 1f - Mathf.Clamp01((_ends - now) / (8f * Frame)));
                        float shape = (0.22f + 0.78f * Smooth(0f, 0.6f, u)) * (1f - 0.55f * Smooth(0.8f, 1f, u));
                        _wide[c] = half * shape * Thick(k, _strike) * (_fresh ? 1.3f : 1f) * (1f - 0.55f * age * age);
                        _alive[c] = age < 0.55f + 0.45f * Hash(k * 11, seed + 0.7f);
                    }
                }

                /// <summary>A place along it, 0 where the swing began to 1 at the point.</summary>
                public Vector2 Along(float share) => _at[Mathf.Clamp(Mathf.RoundToInt(share * (corners - 1)), 0, corners - 1)];

                /// <summary>Whether the two bolts cross in front of him, and where, nearest the points.</summary>
                public bool Crosses(Cut other, out Vector2 where)
                {
                    where = default;
                    for (int i = corners - 2; i >= 0; i--)
                    {
                        if (_under[i]) continue;
                        Vector2 a = _at[i], ab = _at[i + 1] - a;
                        for (int k = other.corners - 2; k >= 0; k--)
                        {
                            Vector2 c = other._at[k], cd = other._at[k + 1] - c;
                            float across = ab.x * cd.y - ab.y * cd.x;
                            if (Mathf.Abs(across) < 1e-6f) continue;
                            Vector2 ac = c - a;
                            float t = (ac.x * cd.y - ac.y * cd.x) / across, v = (ac.x * ab.y - ac.y * ab.x) / across;
                            if (t < 0f || t > 1f || v < 0f || v > 1f) continue;
                            where = a + ab * t;
                            return true;
                        }
                    }
                    return false;
                }

                /// <summary>Its splinters behind him or in front of him, and in front the forks it throws away from his hand.</summary>
                public void Paint(Ribbon rib, bool behind, Layer layer)
                {
                    if (corners < 2) return;
                    float lit = _fresh ? 0.5f : 0.34f;
                    int from = -1;
                    for (int k = 0; k <= corners - 1; k++)
                    {
                        bool goes = k < corners - 1 && _alive[k] && _under[k] == behind;
                        if (goes && from < 0) from = k;
                        if (goes || from < 0) continue;
                        int n = 0;
                        for (int i = from; i <= k; i++, n++) (P[n], W[n]) = (_at[i], _wide[i]);
                        if (from > 0 && !_alive[from - 1]) W[0] *= 0.15f;               // a splinter: pointed where it broke off
                        if (k < corners - 1 && !_alive[k]) W[n - 1] *= 0.15f;
                        Line(rib, 0, n - 1, layer, lit);
                        from = -1;
                    }
                    if (behind) return;
                    int left = forks;
                    for (int k = corners - 2; k > 0 && left > 0; k--)
                    {
                        if (!_alive[k] || _under[k] || Hash(k * 13 + _strike * 29, seed + 0.5f) > 0.55f) continue;
                        left--;
                        float along = KMath.Ang(_way[k]), side = Mathf.Sign(Mathf.DeltaAngle(along, KMath.Ang(_out[k])));
                        Fork(rib, _at[k], along + side * (24f + 34f * Hash(k * 5 + _strike, seed)), 0.18f + 0.22f * Hash(k * 17 + _strike, seed), _wide[k] * 0.62f, layer);
                    }
                }
            }

            // =====================================================================================
            //  EVERYTHING ON THIS FRAME
            // =====================================================================================
            void Paint(Ribbon rib, bool behind, bool lit)
            {
                _deck = Floor;
                if (lit) { Paint(rib, behind, Layer.Lit); return; }
                Paint(rib, behind, Layer.Ink);          // all the ink first: no bolt is cut in two by the edge of another
                Paint(rib, behind, Layer.Body);
            }

            void Paint(Ribbon rib, bool behind, Layer layer)
            {
                foreach (var cut in _cuts) cut.Paint(rib, behind, layer);
                for (int i = 0; i < _bolts.Length; i++) if (_bolts[i].life > 0f && _bolts[i].behind == behind) PaintBolt(rib, _bolts[i], layer);
                if (behind) return;
                for (int i = 0; i < _signs.Length; i++) if (_signs[i].life > 0f) PaintSign(rib, _signs[i], layer);
                if (layer != Layer.Lit) PaintSparks(rib, layer);
            }

            void PaintBolt(Ribbon rib, in Bolt b, Layer layer)
            {
                float t = (b.real ? _real : _own) - b.born, u = t / b.life;
                if (t < 0f || u >= 1f) return;
                Vector2 from = b.a, to = b.b;
                if (b.ride == Ride.Across) (from, to) = (Blade(true, 1f), Blade(false, 1f));
                else if (b.ride != Ride.None) (from, to) = (Blade(b.ride == Ride.Off, 0.05f), Blade(b.ride == Ride.Off, 1f));
                Vector2 way = to - from;
                float length = way.magnitude;
                if (length < 0.03f) return;
                way /= length;
                Vector2 side = Vector2.Perpendicular(way);
                int n = b.segments, strike = Mathf.Max(0, Mathf.FloorToInt((_real - b.struck) / Restrike));
                bool fresh = _real - b.struck < 2f * Frame && !GameFeel.reduceFlash;
                float thin = b.half * (1f - 0.6f * u * u) * (fresh ? 1.2f : 1f);
                for (int k = 0; k <= n; k++)
                {
                    bool inner = k > 0 && k < n;
                    float s = (k + (inner ? (Hash(k * 3 + strike * 17, b.seed) - 0.5f) * 0.8f : 0f)) / n;
                    P[k] = from + way * (length * s) + side * (inner ? b.amp * Jump(k, strike, b.seed) : 0f);
                    if (b.bow != 0f) P[k].y += b.bow * Mathf.Sin(s * Mathf.PI);
                    P[k].y = Mathf.Max(P[k].y, _deck);
                    W[k] = thin * Mathf.Lerp(b.tail, b.head, s) * Thick(k, strike);
                }
                if (b.tail < 0.95f) W[0] *= 0.3f;           // both ends are points, but where one bolt takes over from another
                W[n] *= 0.2f;
                float share = fresh ? 0.5f : 0.38f;
                // from the middle of its life it goes out piece by piece
                int first = 0;
                for (int k = 0; k <= n; k++)
                {
                    bool goes = k < n && u < 0.55f + 0.45f * Hash(k * 11, b.seed + 0.7f);
                    if (goes) continue;
                    if (k > first)
                    {
                        (float w0, float w1) = (W[first], W[k]);
                        if (first > 0) W[first] *= 0.2f;
                        if (k < n) W[k] *= 0.2f;
                        Line(rib, first, k, layer, share);
                        (W[first], W[k]) = (w0, w1);
                    }
                    first = k + 1;
                }
                if (b.forks == 0 || u > 0.75f) return;
                float angle = KMath.Ang(way);
                for (int f = 0; f < b.forks; f++)
                {
                    int k = 1 + Mathf.Min(n - 2, Mathf.FloorToInt(Hash(f * 5 + strike, b.seed) * (n - 1)));
                    float turn = ((f + strike) % 2 == 0 ? 1f : -1f) * (28f + 22f * Hash(f + strike * 3, b.seed));
                    // Fork writes past the bolt's own corners, so they are still there for the next one
                    Fork(rib, P[k], angle + turn, Mathf.Min(0.6f, length * (0.18f + 0.16f * Hash(f * 9 + strike, b.seed))), W[k] * 0.6f, layer);
                }
            }

            /// <summary>Which way and how far a corner jumps, in shares of the bolt's reach: from side to side, now and then hardly at all, seldom far.</summary>
            static float Jump(int k, int strike, float seed)
            {
                float side = (k + strike) % 2 == 0 ? -1f : 1f, far = Hash(k * 7 + strike * 5, seed + 0.3f);
                if (Hash(k * 19 + strike * 3, seed + 0.9f) < 0.22f) side *= -0.35f;
                return side * (0.25f + 1.05f * Mathf.Pow(far, 1.6f));
            }

            static float Thick(int k, int strike) => (k + strike) % 2 == 0 ? 0.78f : 1.25f;

            static float Smooth(float from, float to, float x) { x = Mathf.InverseLerp(from, to, x); return x * x * (3f - 2f * x); }

            static Color Tint(Layer layer) => layer == Layer.Ink ? TsubameInk : layer == Layer.Body ? TsubameBody : GameFeel.reduceFlash ? TsubameCore.WithA(0.45f) : TsubameCore;

            /// <summary>
            /// The bolt through <see cref="P"/> from one corner to another, <see cref="W"/> to each side, with sharp mitred corners. <paramref name="lit"/> is the white core's share of the width.
            /// </summary>
            static void Line(Ribbon rib, int first, int last, Layer layer, float lit)
            {
                if (last <= first) return;
                Color c = Tint(layer);
                float share = layer == Layer.Lit ? lit : 1f, edge = layer == Layer.Ink ? InkEdge : 0f;
                rib.Break();
                Vector2 before = Vector2.right;
                for (int i = first; i <= last; i++)
                {
                    Vector2 next = i < last ? P[i + 1] - P[i] : before;
                    next = next.sqrMagnitude > 1e-8f ? next.normalized : before;
                    if (i == first) before = next;
                    Vector2 n = Vector2.Perpendicular(before) + Vector2.Perpendicular(next);
                    float l = n.magnitude, k = 1f;
                    if (l < 0.2f) n = Vector2.Perpendicular(next);              // it turns right back
                    else { n /= l; k = Mathf.Min(1.7f, 2f / l); }
                    n *= (W[i] * share + edge * (i > first && i < last ? 1f : 0.5f)) * k;
                    rib.Add(P[i] + n, P[i] - n, c, c);
                    before = next;
                }
                rib.Break();
            }

            /// <summary>A short crooked branch from <paramref name="from"/>, ending in a point.</summary>
            static void Fork(Ribbon rib, Vector2 from, float angle, float length, float half, Layer layer)
            {
                const int At = Cut.Corners + 2;
                P[At] = from;
                for (int i = 1; i <= 3; i++)
                {
                    P[At + i] = P[At + i - 1] + KMath.Dir(angle + (i % 2 == 0 ? -23f : 19f)) * (length / 3f);
                    P[At + i].y = Mathf.Max(P[At + i].y, _deck);
                }
                (W[At], W[At + 1], W[At + 2], W[At + 3]) = (half, half * 0.8f, half * 0.5f, 0.001f);
                Line(rib, At, At + 3, layer, 0.4f);
            }

            // =====================================================================================
            //  THE TOOTH, THE SWALLOWTAIL, THE SPLINTERS
            // =====================================================================================
            /// <summary>
            /// The bolt of a crest, lying through the foe: two shards that overlap in its middle, each a corner off the line. <paramref name="flip"/> turns its Z over, which each strike does.
            /// </summary>
            static void Tooth(Ribbon rib, Vector2 p, float angle, float length, float half, float flip, Color c, float edge)
            {
                Vector2 d = KMath.Dir(angle), n = Vector2.Perpendicular(d) * flip;
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector2 At(float x, float y) => p + (d * x + n * y) * s;
                    Vector2 point = At(-0.5f * length - edge * 3f, -0.25f * half), corner = At(0.15f * length + edge * 1.2f, half + edge * 1.3f),
                        notch = At(0.02f * length + edge * 0.8f, -0.02f * half - edge), heel = At(-0.1f * length, -0.3f * half - edge);
                    rib.AddTriangle(point, corner, notch, c, c, c);
                    rib.AddTriangle(point, notch, heel, c, c, c);
                }
            }

            /// <summary>Two needles from one root, the lower one shorter. They shoot out in two frames, then the root runs after the points.</summary>
            static void Swallowtail(Ribbon rib, Vector2 p, float angle, float reach, float half, float u, float open, Layer layer)
            {
                float head = Mathf.Clamp01(0.45f + u / 0.3f), root = Mathf.Pow(Mathf.Clamp01((u - 0.2f) / 0.8f), 1.5f), thin = half * (1f - Mathf.Pow(u, 1.6f));
                if (layer == Layer.Lit) { if (u > 0.55f) return; head *= 0.7f; thin *= 0.5f; }
                Color c = Tint(layer);
                float edge = layer == Layer.Ink ? InkEdge * (1f - 0.5f * u) : 0f;
                Kite(rib, p, KMath.Dir(angle + open), reach * root, reach * Mathf.Max(root, head), thin, c, edge);
                Kite(rib, p, KMath.Dir(angle - open), 0.74f * reach * root, 0.74f * reach * Mathf.Max(root, head), thin * 0.85f, c, edge);
            }

            void PaintSign(Ribbon rib, in Sign s, Layer layer)
            {
                float t = _real - s.born, u = t / s.life;
                if (t < 0f || u >= 1f) return;
                Color c = Tint(layer);
                switch (s.mark)
                {
                    case Mark.Hit or Mark.Heavy:
                    {
                        bool heavy = s.mark == Mark.Heavy, fresh = t < 2f * Frame;
                        float star = (heavy ? 6f : 5f) * Frame;
                        if (t < star)
                        {
                            float q = t / star, reach = s.size * (heavy ? 0.33f : 0.39f), a = s.angle + (heavy ? 90f : 14f);
                            Swallowtail(rib, s.at, a, reach, reach * 0.09f, q, 10f, layer);
                            Swallowtail(rib, s.at, a + 118f, reach * 0.6f, reach * 0.08f, q, 13f, layer);
                            Swallowtail(rib, s.at, a - 128f, reach * 0.66f, reach * 0.08f, q, 13f, layer);
                        }
                        // it stands for two frames, then it wears down. It turns over with each strike, in its place
                        float left = fresh ? 1f : 1f - 0.72f * Mathf.Pow(Mathf.InverseLerp(2f * Frame, s.life, t), 1.5f), flip = Mathf.FloorToInt(t / (3f * Frame)) % 2 == 0 ? 1f : -1f;
                        float half = s.size * (heavy ? 0.083f : 0.1f) * left, edge = layer == Layer.Ink ? InkEdge * 1.15f : 0f, length = s.size;
                        if (layer == Layer.Lit) { half *= fresh && !GameFeel.reduceFlash ? 0.8f : 0.42f; length *= 0.84f; }
                        for (int i = 0; i < (heavy ? 2 : 1); i++) Tooth(rib, s.at, s.angle + (heavy ? (i == 0 ? 30f : -30f) : 0f) + 5f * flip, length, half, flip, c, edge);
                        break;
                    }
                    case Mark.Guard:
                        // back off the guard, never through it
                        Swallowtail(rib, s.at, s.angle + 180f, s.size, s.size * 0.09f, u, 24f, layer);
                        Swallowtail(rib, s.at, s.angle + 100f, s.size * 0.7f, s.size * 0.075f, u, 9f, layer);
                        Swallowtail(rib, s.at, s.angle - 100f, s.size * 0.7f, s.size * 0.075f, u, 9f, layer);
                        break;
                    case Mark.Deck:
                        Swallowtail(rib, s.at, s.angle, s.size, s.size * 0.1f, u, 26f, layer);
                        if (s.size > 0.2f)
                        {
                            Swallowtail(rib, s.at, 24f, s.size * 0.9f, s.size * 0.07f, u, 8f, layer);
                            Swallowtail(rib, s.at, 156f, s.size * 0.9f, s.size * 0.07f, u, -8f, layer);
                        }
                        break;
                    default:
                    {
                        // the crossing: four needles. A parry's two that point back at him are half as long
                        float head = Mathf.Clamp01(0.55f + u / 0.4f), root = Mathf.Clamp01((u - 0.15f) / 0.75f), thin = s.size * 0.095f * (1f - 0.85f * u);
                        if (layer == Layer.Lit) { if (u > 0.6f) return; head *= 0.75f; thin *= 0.6f; }
                        float edge = layer == Layer.Ink ? InkEdge * (1f - 0.4f * u) : 0f, lean = s.mark == Mark.Parry ? 62f : 45f;
                        for (int i = 0; i < 4; i++)
                        {
                            float a = s.angle + (i < 2 ? lean : -lean) + (i % 2 == 0 ? 0f : 180f), reach = s.size * (i % 2 == 0 ? 1f : s.mark == Mark.Parry ? 0.5f : 0.84f) * (0.92f + 0.16f * Hash(i, s.seed));
                            Kite(rib, s.at, KMath.Dir(a), reach * root, reach * Mathf.Max(root, head), thin, c, edge);
                        }
                        break;
                    }
                }
            }

            void PaintSparks(Ribbon rib, Layer layer)
            {
                float edge = layer == Layer.Ink ? 0.009f : 0f;
                for (int i = 0; i < _sparks.Length; i++)
                {
                    var s = _sparks[i];
                    float t = _real - s.born;
                    if (s.life <= 0f || t < 0f || t >= s.life) continue;
                    float left = 1f - t / s.life, slowed = Mathf.Exp(-9f * t);
                    Vector2 at = s.at + s.way * ((1f - slowed) / 9f) + Vector2.down * (3.2f * t * t), way = s.way * slowed + Vector2.down * (6.4f * t);
                    way = way.sqrMagnitude > 1e-6f ? way.normalized : Vector2.down;
                    Kite(rib, at, way, -(0.05f * left + 0.02f) * s.size, (0.07f * left + 0.02f) * s.size, 0.0125f * left * s.size, layer == Layer.Ink ? TsubameInk : s.white ? TsubameCore : TsubameBody, edge);
                }
            }
        }
    }
}
