using System;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Kagetsu, the shadow moon (docs/weapon-vfx/kagetsu.md): the shapes all of its effects are made of. Everything it does is a phase of one crimson
    /// moon laid down with a brush: flat values with hard edges, black ink outside, crimson inside, a thin hot line on the inner edge. The paint runs
    /// out in lanes from the end where the brush set down, so a shape frays into hairs and is gone; nothing fades to grey.
    /// <para>The art methods draw into the ribbons they are given, the flat colours into <c>ink</c> (alpha) and the glow of the hot edge into
    /// <c>hot</c> (additive); either may be null. They allocate nothing.</para>
    /// </summary>
    public partial class Vfx
    {
        static readonly Color KagetsuRed = KMath.Hex("#ed263d"), KagetsuHot = KMath.Hex("#ffe0ad"), KagetsuWine = KMath.Hex("#340411"),
            KagetsuDeep = KMath.Hex("#a01129"), KagetsuBlack = KMath.Hex("#12020a");

        /// <summary>Over the fighters and every trail: contacts and parries.</summary>
        const int KagetsuFront = Order + 44;

        /// <summary>How bright the hot edges glow; the Reduced Flashing setting leaves the flat colour and takes most of the glow.</summary>
        static float KagetsuGlow => GameFeel.reduceFlash ? .3f : 1f;

        /// <summary>A number from 0 to 1 that is always the same for the same <paramref name="n"/>.</summary>
        internal static float KagetsuRand(float n)
        {
            float v = Mathf.Sin(n * 127.1f + 11.7f) * 43758.5453f;
            return v - Mathf.Floor(v);
        }

        /// <summary>0 at <paramref name="a"/>, 1 at <paramref name="b"/>, eased at both ends. a may lie above b.</summary>
        static float KagetsuRamp(float a, float b, float x)
        {
            x = Mathf.Approximately(a, b) ? (x >= b ? 1f : 0f) : Mathf.Clamp01((x - a) / (b - a));
            return x * x * (3f - 2f * x);
        }

        static float KagetsuSin(float x, float k) => Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.PI * Mathf.Clamp01(x))), k);

        /// <summary>One effect of its two materials: <paramref name="art"/> gets one ribbon or the other, and how much of its life is over.</summary>
        void KagetsuBoth(string name, int order, float life, bool real, Action<Ribbon, Ribbon, float> art)
        {
            Dyn(name, MeshKit.Alpha, order, life, real, (rib, u) => art(rib, null, u));
            Dyn(name + "Hot", AddHDR(1.6f), order + 1, life, real, (rib, u) => art(null, rib, u));
        }

        // =====================================================================================
        //  SMALL SHAPES
        // =====================================================================================
        /// <summary>A sliver pointed at both ends, widest <paramref name="waist"/> of the way along.</summary>
        static void KagetsuLeaf(Ribbon rib, Vector2 a, Vector2 b, float half, Color c, float waist = .5f, int seg = 12)
        {
            Vector2 d = b - a;
            float len = d.magnitude;
            if (rib == null || len < 1e-4f || half <= .0004f) return;
            Vector2 n = new Vector2(-d.y, d.x) / len;
            rib.Break();
            for (int i = 0; i <= seg; i++)
            {
                float t = i / (float)seg, w = t < waist ? t / waist : (1f - t) / (1f - waist);
                w = half * Mathf.Sin(Mathf.Clamp01(w) * Mathf.PI * .5f);
                Vector2 p = a + d * t;
                rib.Add(p + n * w, p - n * w, c, c);
            }
            rib.Break();
        }

        /// <summary>A thin moon through <paramref name="a"/> and <paramref name="b"/>, its belly <paramref name="bend"/> metres to the left of the way between them.</summary>
        static void KagetsuBow(Ribbon rib, Vector2 a, Vector2 b, float half, float bend, Color c)
        {
            Vector2 d = b - a;
            float len = d.magnitude;
            if (rib == null || len < 1e-4f || half <= .0004f) return;
            Vector2 n = new Vector2(-d.y, d.x) / len;
            const int seg = 18;
            rib.Break();
            for (int i = 0; i <= seg; i++)
            {
                float t = i / (float)seg, q = 4f * t * (1f - t), w = half * Mathf.Pow(Mathf.Max(0f, q), 1.1f);
                Vector2 p = a + d * t + n * (bend * q);
                rib.Add(p + n * w, p - n * (w * .55f), c, c);
            }
            rib.Break();
        }

        /// <summary>
        /// A drop of ink or a spark: a hair that swells into a round bead <paramref name="w"/> in radius at its head. It lies on the way it has come, which
        /// <paramref name="way"/> gives for a time, from <paramref name="t"/> - <paramref name="lag"/> to t, so it bends as it falls. <paramref name="from"/>
        /// leaves out the tail up to there.
        /// </summary>
        static void KagetsuBead(Ribbon rib, in KagetsuFlight way, float t, float lag, float w, Color c, float edge = 0f, float from = 0f)
        {
            if (rib == null || w <= .0006f) return;
            Vector2 head = way.At(t), last = way.At(t - .004f), on = head - last;
            on = on.sqrMagnitude > 1e-10f ? on.normalized : Vector2.down;
            float r = w + edge;
            rib.Break();
            // slow, at the top of its way: a round bead, no tail
            if ((head - way.At(Mathf.Max(0f, t - lag))).magnitude < w * 2.2f)
                for (int i = 0; i < 4; i++)
                {
                    float a = (i / 4f - 1f) * Mathf.PI * .5f;
                    Vector2 p = head + on * (r * Mathf.Sin(a)), n = new Vector2(-on.y, on.x) * (r * Mathf.Cos(a));
                    rib.Add(p + n, p - n, c, c);
                }
            else
                for (int i = 0; i < 6; i++)
                {
                    float s = Mathf.Lerp(from, 1f, i / 6f), at = Mathf.Max(0f, t - lag * (1f - s));
                    Vector2 p = way.At(at), q = p - way.At(at - .004f);
                    q = q.sqrMagnitude > 1e-10f ? q.normalized : on;
                    float h = from > 0f ? r * KMath.Smooth01(i / 6f) : r * (.10f * s + .90f * s * s * s * s);
                    Vector2 n = new Vector2(-q.y, q.x) * h;
                    rib.Add(p + n, p - n, c, c);
                }
            { Vector2 n = new Vector2(-on.y, on.x) * r; rib.Add(head + n, head - n, c, c); }
            for (int i = 1; i <= 4; i++)
            {
                float a = i / 4f * Mathf.PI * .5f;
                Vector2 p = head + on * (r * Mathf.Sin(a)), n = new Vector2(-on.y, on.x) * (r * Mathf.Cos(a));
                rib.Add(p + n, p - n, c, c);
            }
            rib.Break();
        }

        /// <summary>The way something thrown goes: out fast, held back by the air, then down (or up, for an ember), with a sway.</summary>
        internal readonly struct KagetsuFlight
        {
            readonly Vector2 _from, _speed;
            readonly float _drag, _fall, _lift, _sway, _phase;

            /// <summary>A drop: <paramref name="fall"/> metres a second squared, and the air slows its fall too.</summary>
            public KagetsuFlight(Vector2 from, Vector2 speed, float drag, float fall)
            {
                (_from, _speed, _drag, _fall) = (from, speed, drag, fall);
                _lift = _sway = _phase = 0f;
            }

            /// <summary>An ember: it leaves the stroke along <paramref name="speed"/>, then rises.</summary>
            public KagetsuFlight(Vector2 from, Vector2 speed, float drag, float lift, float sway, float phase)
            {
                (_from, _speed, _drag, _lift, _sway, _phase) = (from, speed, drag, lift, sway, phase);
                _fall = 0f;
            }

            public Vector2 At(float t)
            {
                t = Mathf.Max(0f, t);
                float e = (1f - Mathf.Exp(-_drag * t)) / _drag;
                Vector2 p = _from + _speed * e;
                p.y += _lift * t + .8f * _lift * t * t - _fall * (t - e) / _drag;
                if (_sway > 0f) p.x += _sway * Mathf.Sin(9f * t + _phase) * Mathf.Min(1f, t * 6f);
                return p;
            }
        }

        /// <summary>One ember, <paramref name="u"/> of its life gone: a hot bead on a crimson hair that turns to a speck of ink, and is out.</summary>
        static void KagetsuEmber(Ribbon ink, Ribbon hot, in KagetsuFlight way, float t, float u, float size)
        {
            if (t < 0f || u < 0f || u >= 1f) return;
            float w = .0165f * size * (u < .8f ? 1f : 1f - (u - .8f) * 3f);
            const float lag = .1f;
            KagetsuBead(ink, way, t, lag, w, KagetsuBlack, .006f);
            if (u > .88f) return;
            KagetsuBead(ink, way, t, lag, w, KagetsuRed);
            KagetsuBead(ink, way, t, lag, w * .72f, KagetsuHot, 0f, .8f);
            KagetsuBead(hot, way, t, lag, w * .72f, KagetsuHot.WithA(.75f * KagetsuGlow), 0f, .8f);
        }

        // =====================================================================================
        //  A MOON THAT OPENS BOTH WAYS FROM ITS MIDDLE
        // =====================================================================================
        const int KagetsuArcSteps = 26;
        static readonly Vector2[] KagetsuArcDir = new Vector2[KagetsuArcSteps + 1];
        static readonly float[] KagetsuArcWide = new float[KagetsuArcSteps + 1], KagetsuArcInk = new float[KagetsuArcSteps + 1];

        /// <summary>
        /// A crescent on the circle of radius <paramref name="r"/> round <paramref name="c"/>, <paramref name="half"/> radians to either side of
        /// <paramref name="mid"/> and <paramref name="belly"/> deep. <paramref name="dry"/> 0 to 1: the paint runs out from both horns.
        /// <paramref name="dark"/>: the moon's unlit face, ink with a red rim, for the blows of his body.
        /// </summary>
        static void KagetsuArc(Ribbon ink, Ribbon hot, Vector2 c, float r, float mid, float half, float belly, float dry, float seed, float glow, bool dark = false)
        {
            if (half < .02f || r < .02f || belly < .002f) return;
            const int n = KagetsuArcSteps, lanes = 4;
            for (int i = 0; i <= n; i++)
            {
                float x = i / (float)n, a = mid - half + 2f * half * x;
                KagetsuArcDir[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                KagetsuArcWide[i] = belly * KagetsuSin(x, 1.2f);
                KagetsuArcInk[i] = belly * .42f * (1f - .5f * dry) * KagetsuSin(x, 1.1f);
            }
            if (ink != null)
            {
                float cut = .02f + .4f * Mathf.Clamp01(dry - .12f);
                ink.Break();
                for (int i = 0; i <= n; i++)
                {
                    float x = i / (float)n;
                    if (x < cut || x > 1f - cut) { ink.Break(); continue; }
                    ink.Add(c + KagetsuArcDir[i] * (r + .009f + KagetsuArcInk[i]), c + KagetsuArcDir[i] * (r - .003f), KagetsuBlack, KagetsuBlack);
                }
                for (int pass = 0; pass < 2; pass++)
                    for (int k = 0; k < lanes; k++)
                    {
                        float from = .1f * KagetsuRand(seed + k) * (k > 0 ? 1f : .3f) + dry * (.3f + .24f * KagetsuRand(seed + 9f + k));
                        if (from > .47f) continue;
                        float v0 = k / (float)lanes, v1 = (k + 1) / (float)lanes, m = (v0 + v1) * .5f;
                        var col = pass == 0 ? KagetsuBlack : dark ? (k < lanes - 2 ? KagetsuWine : k == lanes - 2 ? KagetsuDeep : KagetsuRed) : k == 0 ? KagetsuDeep : KagetsuRed;
                        ink.Break();
                        for (int i = 0; i <= n; i++)
                        {
                            float x = i / (float)n, w = KagetsuArcWide[i];
                            if (x < from - 1f / n || x > 1f - from + 1f / n) { ink.Break(); continue; }
                            float g = Mathf.Min(KagetsuRamp(from, from + .22f, x), KagetsuRamp(1f - from, 1f - from - .22f, x)) * (1f - .45f * dry) * 1.04f;
                            float pad = pass == 0 ? .009f * Mathf.Min(1f, w * g / .012f) : 0f;
                            ink.Add(c + KagetsuArcDir[i] * (r - w * (m - (m - v0) * g) + pad), c + KagetsuArcDir[i] * (r - w * (m + (v1 - m) * g) - pad), col, col);
                        }
                    }
                ink.Break();
            }
            if (glow <= .02f) return;
            glow = Mathf.Min(1f, glow);
            float h = .017f * glow, off = .06f + .3f * (1f - glow);
            for (int layer = 0; layer < 2; layer++)
            {
                var rib = layer == 0 ? ink : hot;
                if (rib == null) continue;
                var col = layer == 0 ? KagetsuHot : KagetsuHot.WithA(.6f * KagetsuGlow);
                rib.Break();
                for (int i = 0; i <= n; i++)
                {
                    float x = i / (float)n;
                    if (x < off || x > 1f - off) { rib.Break(); continue; }
                    float q = h * KagetsuSin((x - off) / (1f - 2f * off), .6f);
                    rib.Add(c + KagetsuArcDir[i] * (r - KagetsuArcWide[i] + q), c + KagetsuArcDir[i] * (r - KagetsuArcWide[i] - q * .4f), col, col);
                }
                rib.Break();
            }
        }

        // =====================================================================================
        //  ON THE STEEL
        // =====================================================================================
        /// <summary>
        /// The windup's sign: a small moon at the point of the drawn blade that fills from a hair to a half while he winds up, and is gone as the blade
        /// comes round. <paramref name="from"/> and <paramref name="to"/> are frames of <paramref name="move"/>; his playing it faster fills it faster.
        /// </summary>
        internal void KagetsuPhase(Fighter f, MoveDef move, int from, int to, bool heavy)
        {
            float r = heavy ? .115f : .075f;
            KagetsuBoth("KagetsuPhase", KagetsuFront, (to - from + 6) / 30f, false, (ink, hot, _) =>
            {
                if (f == null || f.Sprites == null || !f.IsAttacking || f.move != move) return;
                float u = Mathf.InverseLerp(from, to, f.MoveTime);
                if (u <= 0f || u >= 1f || f.Sprites.Clip.Unarmed) return;
                Vector2 tip = f.Sprites.Weapon(1f), on = (tip - f.Sprites.Weapon(0f)).normalized;
                float full = u < .85f ? Mathf.Clamp01(u / .85f) : 1f - (u - .85f) / .15f;
                float a = Mathf.Atan2(on.y, on.x);
                Vector2 c = tip + on * (r * .1f);
                KagetsuArc(ink, hot, c, r * (.8f + .2f * full), a, 1.75f, r * (.12f + .8f * full), .1f, 3f, .7f);
            });
        }

        /// <summary>
        /// A light that runs along the edge from the guard to the point, <paramref name="u"/> 0 to 1, with a small cross of light at its head.
        /// </summary>
        static void KagetsuGleam(Ribbon ink, Ribbon hot, Vector2 a, Vector2 b, float u, float size)
        {
            Vector2 d = b - a;
            float len = d.magnitude;
            if (len < .1f) return;
            float head = .12f + .88f * u, tail = Mathf.Max(.1f, head - .42f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(u * .9f + .1f))), w = .021f * size;
            KagetsuLeaf(ink, a + d * tail, a + d * head, w + .007f, KagetsuBlack, .8f);
            KagetsuLeaf(ink, a + d * tail, a + d * head, w, KagetsuRed, .8f);
            KagetsuLeaf(hot, a + d * tail, a + d * head, w, KagetsuRed.WithA(.6f * KagetsuGlow), .8f);
            Vector2 at = a + d * (head - .03f), e = d / len, n = new Vector2(-e.y, e.x);
            float arm = .085f * size * Mathf.Sin(Mathf.PI * Mathf.Clamp01(u * .92f + .06f)), thin = .0085f * size;
            KagetsuLeaf(ink, at - e * arm, at + e * arm, thin, KagetsuHot);
            KagetsuLeaf(ink, at - n * (arm * .62f), at + n * (arm * .62f), thin, KagetsuHot);
            KagetsuLeaf(hot, at - e * arm, at + e * arm, thin, KagetsuHot.WithA(KagetsuGlow));
            KagetsuLeaf(hot, at - n * (arm * .62f), at + n * (arm * .62f), thin, KagetsuHot.WithA(KagetsuGlow));
        }

        /// <summary>
        /// The Iai Counter is open (<see cref="Fighter.RiposteReady"/>): his edge stays lit, and a slow crimson gleam goes along it, twice while the window
        /// lasts. It runs for <paramref name="seconds"/>, and stops with the window.
        /// </summary>
        internal void KagetsuReady(Fighter f, float seconds)
        {
            KagetsuBoth("KagetsuReady", KagetsuFront, seconds, false, (ink, hot, u) =>
            {
                if (f == null || f.Sprites == null || !f.RiposteReady || f.Sprites.Clip.Unarmed) return;
                Vector2 a = f.Sprites.Weapon(0f), b = f.Sprites.Weapon(1f);
                float shut = 1f - KagetsuRamp(.85f, 1f, u);
                KagetsuLeaf(ink, Vector2.Lerp(a, b, .1f), b, .010f * shut, KagetsuRed, .4f);
                KagetsuLeaf(hot, Vector2.Lerp(a, b, .1f), b, .010f * shut, KagetsuRed.WithA(.7f * KagetsuGlow), .4f);
                KagetsuGleam(ink, hot, a, b, Mathf.Repeat(u * 2f, 1f), 1.25f);
            });
        }

        /// <summary>The Iai Counter starts: the whole edge lights up for a moment. Or as much of it as shows, <paramref name="to"/> from the guard.</summary>
        internal void KagetsuDraw(Fighter f, float to = 1.08f, float seconds = .1f)
        {
            KagetsuBoth("KagetsuDraw", KagetsuFront, seconds, true, (ink, hot, u) =>
            {
                if (f == null || f.Sprites == null) return;
                Vector2 a = f.Sprites.Weapon(.05f), b = f.Sprites.Weapon(to);
                float w = .034f * (1f - KMath.Apply(Ease.InQuad, u));
                KagetsuLeaf(ink, a, b, w + .009f, KagetsuBlack, .65f);
                KagetsuLeaf(ink, a, b, w, KagetsuHot, .65f);
                KagetsuLeaf(hot, a, b, w, KagetsuHot.WithA(KagetsuGlow), .65f);
            });
        }

        /// <summary>
        /// Mirror Guard, the counter stance: a thin moon held up before him, with nothing in it yet. It breathes while the stance can catch a blow and
        /// closes when it no longer can.
        /// </summary>
        internal void KagetsuStance(Fighter f, MoveDef move, float seed)
        {
            KagetsuBoth("KagetsuStance", KagetsuFront, move.total / 40f, false, (ink, hot, _) =>
            {
                if (f == null || f.Sprites == null || !f.IsAttacking || f.move != move) return;
                float at = f.MoveTime, open = KMath.Apply(Ease.OutCubic, (at - move.counterFrom + 2f) / 7f), shut = KagetsuRamp(move.counterTo, move.counterTo + 6f, at);
                if (at < move.counterFrom - 2 || shut >= 1f) return;
                float way = f.Sprites.Facing, r = .74f + .012f * Mathf.Sin(at * .5f);
                Vector2 c = KagetsuBefore(f) - new Vector2(way * .59f, 0f);
                KagetsuArc(ink, hot, c, r, way > 0f ? 0f : Mathf.PI, .82f * open, .052f * (1f - shut), .15f + .8f * shut, seed, .55f * (1f - shut));
            });
        }

        /// <summary>Where the counter stance holds its moon: an arm's length before his chest.</summary>
        internal static Vector2 KagetsuBefore(Fighter f) =>
            (f.Sprites != null ? f.Sprites.Stands : f.Pos) + new Vector2((f.Sprites != null ? f.Sprites.Facing : f.facing) * .78f, 1.06f);

        // =====================================================================================
        //  FEET
        // =====================================================================================
        /// <summary>
        /// A dash: a low brush stroke along the deck from where he set off to his heel, with embers skipping up out of it. <see cref="KagetsuFx"/> moves its
        /// head on every frame of the dash; then its tail runs after it.
        /// </summary>
        internal sealed class KagetsuStreak
        {
            const int Embers = 16;
            public bool Going;
            Vector2 _from, _to;
            float _clock, _ended = -1f, _seed;
            int _lit;
            readonly KagetsuFlight[] _ways = new KagetsuFlight[Embers];
            readonly float[] _born = new float[Embers];

            public void Begin(Vfx vfx, Vector2 at, float seed, int order)
            {
                (_from, _to, _clock, _ended, _seed, _lit, Going) = (at, at, 0f, -1f, seed, 0, true);
                const float life = 1.1f;
                vfx.KagetsuBoth("KagetsuDash", order, life, false, (ink, hot, u) => { _clock = u * life; Draw(ink, hot); });
            }

            /// <summary>His heel is here now, on the next frame of the dash.</summary>
            public void Go(Vector2 at)
            {
                _to = at;
                if (_lit >= Embers) return;
                float r = KagetsuRand(_seed + _lit * 3.7f), way = Mathf.Sign(_to.x - _from.x);
                _born[_lit] = _clock + r * .03f;
                _ways[_lit++] = new KagetsuFlight(new Vector2(at.x - way * r * .4f, at.y + .02f + .12f * KagetsuRand(_seed + _lit)),
                    new Vector2(way * (1.2f - 2.6f * r), .5f + 1.5f * KagetsuRand(_seed + _lit * 2.3f)), 5f, .25f + .3f * r, .04f, _lit);
            }

            public void End()
            {
                Going = false;
                if (_ended < 0f) _ended = _clock;
            }

            void Draw(Ribbon ink, Ribbon hot)
            {
                float over = _ended < 0f ? 0f : KagetsuRamp(0f, .16f, _clock - _ended), way = _to.x >= _from.x ? 1f : -1f, len = Mathf.Abs(_to.x - _from.x);
                float tail = Mathf.Max(len * over, len - 2.3f);
                if (len - tail > .08f)
                    for (int pass = 0; pass < 2; pass++)
                        for (int k = 0; k < 3; k++)
                        {
                            float start = tail + (len - tail) * .34f * KagetsuRand(_seed + k), up = .024f + .046f * k, wide = (k == 0 ? .03f : k == 1 ? .025f : .012f) * (1f - .5f * over);
                            var col = pass == 0 ? KagetsuBlack : k == 0 ? KagetsuDeep : k == 1 ? KagetsuRed : KagetsuHot;
                            for (int layer = 0; layer < 2; layer++)
                            {
                                var rib = layer == 0 ? ink : pass == 1 && k == 2 ? hot : null;
                                if (rib == null) continue;
                                var c = layer == 0 ? col : col.WithA(.6f * KagetsuGlow);
                                rib.Break();
                                for (int i = 0; i <= 20; i++)
                                {
                                    float t = i / 20f, x = Mathf.Lerp(start, len, t), q = wide * Mathf.Pow(t, .8f) * Mathf.Pow(Mathf.Min(1f, (1f - t) * 9f), .6f);
                                    if (pass == 0) q += .008f * Mathf.Min(1f, q / .004f);
                                    float y = Mathf.Lerp(_from.y, _to.y, x / Mathf.Max(.01f, len)) + up + .012f * Mathf.Sin(x * 5f + k * 2f + _clock * 21f) * (1f - t);
                                    float wx = _from.x + way * x;
                                    rib.Add(new Vector2(wx, y + q), new Vector2(wx, y - q), c, c);
                                }
                                rib.Break();
                            }
                        }
                for (int i = 0; i < _lit; i++)
                    KagetsuEmber(ink, hot, _ways[i], _clock - _born[i], (_clock - _born[i]) / (.24f + .26f * KagetsuRand(_seed + i * 3.1f)), .65f + .6f * KagetsuRand(_seed + i));
            }
        }

        /// <summary>
        /// A foot comes down, or he does, or his blade meets the deck: a moon laid flat on it, and a few embers. <paramref name="weight"/> 0 to 1; a step in
        /// a run strikes only a spark or two.
        /// </summary>
        internal void KagetsuFoot(Vector2 at, float weight, float seed)
        {
            int n = weight < .5f ? 2 : Mathf.RoundToInt(3f + 6f * weight);
            float life = .42f, flat = (8f + 10f * weight) / 60f;
            KagetsuBoth("KagetsuFoot", KagetsuFront - 4, life, false, (ink, hot, u) =>
            {
                float t = u * life;
                if (weight >= .5f && t < flat && ink != null)
                {
                    float v = t / flat, r = (.22f + .42f * weight) * KMath.Apply(Ease.OutExpo, (t * 60f + 1f) / 8f);
                    for (int pass = 0; pass < 2; pass++)
                    {
                        ink.Break();
                        for (int i = 0; i <= 28; i++)
                        {
                            // two horns that lie away from him, thickest half way out
                            float x = i / 14f - 1f, q = .06f * weight * (1f - v) * KagetsuSin(.25f + .75f * Mathf.Abs(x), 1.2f) * (.4f + Mathf.Abs(x));
                            var c = pass == 0 ? KagetsuBlack : KagetsuRed;
                            ink.Add(at + new Vector2(x * r, .012f + q + (pass == 0 ? .008f : 0f)), at + new Vector2(x * r, pass == 0 ? .003f : .008f), c, c);
                        }
                        ink.Break();
                    }
                }
                for (int i = 0; i < n; i++)
                {
                    float side = (i % 2 == 0 ? -1f : 1f) * (.35f + .5f * KagetsuRand(seed + i * 3f));
                    var way = new KagetsuFlight(at + new Vector2(side * .3f * weight, .03f), new Vector2(side * 1.8f, .7f + 1.1f * KagetsuRand(seed + i * 2f)), 5f, .3f, .03f, i);
                    KagetsuEmber(ink, hot, way, t, t / (.16f + .24f * KagetsuRand(seed + i)), .5f + .5f * weight * KagetsuRand(seed + i * 5f));
                }
            });
        }
    }
}
