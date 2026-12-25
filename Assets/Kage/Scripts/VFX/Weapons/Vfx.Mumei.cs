using System;
using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Mumei's marks (docs/weapon-vfx/mumei.md): the blade writes a line, the body presses a dot. Flat ink, steel and white with hard edges, all in alpha
    /// blend, so nothing glows. A mark changes its shape as it goes: a stroke comes apart into its hairs from the dry end back, a cut opens and shuts.
    /// </summary>
    public partial class Vfx
    {
        static readonly Color MumeiWhite = KMath.Hex("#f7fbff"), MumeiSteel = KMath.Hex("#b9bdc7"), MumeiInk = KMath.Hex("#171520"), MumeiWash = KMath.Hex("#424050");
        /// <summary>The white of a cut or a glint. With flashes reduced it is steel.</summary>
        static Color MumeiLit => GameFeel.reduceFlash ? MumeiSteel : MumeiWhite;

        const int MumeiFront = Order + 50;
        /// <summary>The last stroke of the finisher stands behind both fighters, in front of the stage.</summary>
        const int MumeiBehind = 860;
        /// <summary>Seconds in which all of a broken-off move is gone.</summary>
        const float MumeiGone = 8f / 60f;

        readonly List<DynFx> _mumei = new();

        /// <summary>Draws a mark for <paramref name="frames"/> sixtieths of a second. <paramref name="real"/>: on through hit-stop, as contacts do.</summary>
        DynFx MumeiDraw(string name, int order, float frames, bool real, Action<Ribbon, float> draw)
        {
            for (int i = _mumei.Count - 1; i >= 0; i--) if (_mumei[i].t >= _mumei[i].life) _mumei.RemoveAt(i);
            var fx = Dyn(name, MeshKit.Alpha, order, frames / 60f, real, (rib, u) => draw(rib, u * frames));
            _mumei.Add(fx);
            return fx;
        }

        /// <summary>
        /// His move was broken off: all of it still in the air plays what it has left within eight frames. <see cref="LetGo"/> does it for what a move's
        /// own hooks made; this takes the contacts and his footwork too.
        /// </summary>
        internal void MumeiHurry()
        {
            foreach (var fx in _mumei)
            {
                if (fx.life - fx.t <= MumeiGone) continue;
                float u = fx.t / fx.life;
                fx.life = MumeiGone / (1f - u);
                fx.t = u * fx.life;
            }
        }

        // =====================================================================================
        //  THE BRUSH
        // =====================================================================================
        const int MumeiPieces = 34, MumeiHairs = 8;
        // The line being drawn: its points, and which way the hairs lie from it. Every draw fills them anew.
        static readonly Vector2[] _mumeiP = new Vector2[MumeiPieces + 1], _mumeiN = new Vector2[MumeiPieces + 1], _mumeiO = new Vector2[MumeiPieces + 1];
        static readonly float[] _mumeiHair = new float[MumeiHairs + 1];

        static float MumeiHash(int n)
        {
            unchecked
            {
                n = (n * 1103515245 + 12345) & 0x7fffffff;
                n ^= n >> 13;
                n = (n * 60493 + 19990303) & 0x7fffffff;
            }
            return (n & 0xffff) / 65535f;
        }

        static float MumeiEase(float from, float to, float x)
        {
            x = Mathf.Clamp01((x - from) / Mathf.Max(1e-4f, to - from));
            return x * x * (3f - 2f * x);
        }

        /// <summary>Up over 0..1 and round: sin of a quarter turn, never below nothing.</summary>
        static float MumeiRound(float x) => Mathf.Max(0f, Mathf.Sin(Mathf.Clamp01(x) * Mathf.PI * .5f));

        /// <summary>Opens by <paramref name="up"/> and is shut by <paramref name="down"/>.</summary>
        static float MumeiOpen(float t, float up, float down) =>
            t <= 0f || t >= down ? 0f : t < up ? MumeiRound(t / up) : Mathf.Max(0f, Mathf.Cos((t - up) / (down - up) * Mathf.PI * .5f));

        /// <summary>The hairs lie to this side of the line: 1 to the left of the way it goes, -1 to the right.</summary>
        static void MumeiSides(float side)
        {
            for (int i = 0; i <= MumeiPieces; i++)
            {
                Vector2 way = _mumeiP[Mathf.Min(MumeiPieces, i + 1)] - _mumeiP[Mathf.Max(0, i - 1)];
                _mumeiN[i] = way.sqrMagnitude > 1e-10f ? Vector2.Perpendicular(way.normalized) * side : i > 0 ? _mumeiN[i - 1] : Vector2.up;
            }
            MumeiSmooth(_mumeiN, 3);
        }

        static void MumeiSmooth(Vector2[] line, int times)
        {
            for (; times > 0; times--)
            {
                Array.Copy(line, _mumeiO, MumeiPieces + 1);
                for (int i = 1; i < MumeiPieces; i++) line[i] = (_mumeiO[i - 1] + 2f * _mumeiO[i] + _mumeiO[i + 1]) * .25f;
            }
        }

        /// <summary>A stroke with no drawing under it: from <paramref name="a"/> to <paramref name="b"/>, bowed by a part of its length.</summary>
        static void MumeiStraight(Vector2 a, Vector2 b, float bow, float side)
        {
            Vector2 up = Vector2.Perpendicular(b - a);
            for (int i = 0; i <= MumeiPieces; i++)
            {
                float u = i / (float)MumeiPieces;
                _mumeiP[i] = Vector2.Lerp(a, b, u) + up * (bow * Mathf.Sin(u * Mathf.PI));
            }
            MumeiSides(side);
        }

        /// <summary>A place on the line, <paramref name="u"/> along it and <paramref name="off"/> metres to the side its hairs lie.</summary>
        static Vector2 MumeiAt(float u, float off)
        {
            float x = Mathf.Clamp01(u) * MumeiPieces;
            int i = Mathf.Min(MumeiPieces - 1, (int)x);
            return Vector2.Lerp(_mumeiP[i], _mumeiP[i + 1], x - i) + Vector2.Lerp(_mumeiN[i], _mumeiN[i + 1], x - i) * off;
        }

        /// <summary>The pressure of the hand: down at once, eased along the way, the hairs spread as it lifts.</summary>
        static float MumeiPress(float u) => Mathf.Pow(MumeiRound(u / .16f), .6f) * (1f - .4f * MumeiEase(.16f, .62f, u)) + .1f * MumeiEase(.6f, 1f, u);

        /// <summary>
        /// One stroke of the brush along the line that was laid, its hairs beside it. <paramref name="dry"/> 0 to 1: how far the split has run back from
        /// the end toward the start. <paramref name="gone"/> 0 to 1: the hairs draw in and are lifted off. <paramref name="edge"/>: half the width of
        /// the white line the blade's own edge leaves, 0 for a stroke no blade made.
        /// </summary>
        static void MumeiBrush(Ribbon rib, float width, int seed, float dry, float gone, int hairs, float edge, bool wash = true)
        {
            if (gone >= 1f) return;
            hairs = Mathf.Min(hairs, MumeiHairs);
            float split = Mathf.Lerp(.5f, -.22f, dry), all = 0f;
            for (int j = 0; j < hairs; j++) all += _mumeiHair[j + 1] = .55f + .9f * MumeiHash(seed + j * 7);
            _mumeiHair[0] = 0f;
            for (int j = 0; j < hairs; j++) _mumeiHair[j + 1] = _mumeiHair[j] + _mumeiHair[j + 1] / all;

            // steel shows in every other gap where the brush runs dry, then the hairs over it
            for (int j = 2; j < hairs; j += 2) MumeiHairStroke(rib, width, seed, j, hairs, split, gone, true);
            for (int j = 0; j < hairs; j++) MumeiHairStroke(rib, width, seed, j, hairs, split, gone, false);

            const int seg = 22;
            // the lit lower lip of the wet ink: what holds the shape on a dark stage
            float near = .06f + .3f * gone, far = Mathf.Lerp(.8f, .3f, dry), lip = edge > 0f ? edge * .55f : .005f;
            if (dry < 1f && far > near + .05f)
            {
                rib.Break();
                for (int i = 0; i <= seg; i++)
                {
                    float s = i / (float)seg, u = Mathf.Lerp(near, far, s), w = width * MumeiPress(u) * 1.03f, k = lip * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(s * Mathf.PI)), .6f);
                    rib.Add(MumeiAt(u, w - k), MumeiAt(u, w + k), MumeiSteel, MumeiSteel);
                }
            }
            if (wash && dry < 1f)
            {
                rib.Break();
                for (int i = 0; i <= seg; i++)
                {
                    float s = i / (float)seg, u = Mathf.Lerp(.05f, .62f, s), w = width * MumeiPress(u), k = Mathf.Max(0f, Mathf.Sin(s * Mathf.PI)) * .06f * (1f - dry), c = .66f - .12f * u;
                    rib.Add(MumeiAt(u, w * (c - k)), MumeiAt(u, w * (c + k)), MumeiWash, MumeiWash);
                }
            }
            if (edge > 0f)
            {
                rib.Break();
                float tail = Mathf.Lerp(.02f, .9f, Mathf.Pow(gone, 1.4f));
                for (int i = 0; i <= MumeiPieces; i++)
                {
                    float s = i / (float)MumeiPieces, u = Mathf.Lerp(tail, 1f, s), k = edge * Mathf.Sqrt(Mathf.Max(0f, Mathf.Sin(s * Mathf.PI))) * (1f - .4f * gone);
                    rib.Add(MumeiAt(u, -k), MumeiAt(u, k), MumeiWhite, MumeiWhite);
                }
            }
            rib.Break();
        }

        static void MumeiHairStroke(Ribbon rib, float width, int seed, int j, int hairs, float split, float gone, bool steel)
        {
            const int seg = 22;
            float from = _mumeiHair[j], to = _mumeiHair[j + 1], mid = (from + to) * .5f, half = (to - from) * .5f;
            float r = MumeiHash(seed + 31 + j * 13), r2 = MumeiHash(seed + 77 + j * 5);
            float beg = .05f * mid, end = j == 0 ? 1f : 1f - .06f * j / hairs - .26f * r;
            float stay = Mathf.Lerp(beg, end, Mathf.Lerp(.45f, .8f, r2));                     // where along itself it is lifted off last
            float a = Mathf.Lerp(beg, stay, Mathf.Pow(gone, 1.3f)), b = Mathf.Lerp(end, stay, Mathf.Pow(gone, 2.2f));
            float lean = .1f * half * (1f - gone);                                             // the brush comes down at a slant
            var ink = steel ? MumeiSteel : MumeiInk;
            rib.Break();
            for (int i = 0; i <= seg; i++)
            {
                float s = i / (float)seg, u = Mathf.Lerp(a, b, s), q = MumeiEase(split, split + .55f, u), solid = (1f - q) * (1f - gone);
                float lift = MumeiRound((1f - s) / .3f), taper = lift * Mathf.Lerp(MumeiRound(s / .5f), 1f, Mathf.Sqrt(solid));
                float w = width * MumeiPress(u), fan = 1f + .26f * q * MumeiEase(.45f, 1f, u);
                if (steel)
                {
                    float g = half * .3f * q * lift * MumeiRound(s / .5f) * (1f - gone);
                    rib.Add(MumeiAt(u - .03f, w * (from * fan - g)), MumeiAt(u - .03f, w * (from * fan + g)), ink, ink);
                    continue;
                }
                float f = half * taper * Mathf.Lerp(1.1f, .48f + .34f * r, q) * (1f - .45f * gone), slant = lean * Mathf.Max(0f, 1f - s * 4f);
                rib.Add(MumeiAt(u - slant, w * (mid * fan - f)), MumeiAt(u + slant, w * (mid * fan + f)), ink, ink);
            }
        }

        // =====================================================================================
        //  THE SMALL SHAPES
        // =====================================================================================
        /// <summary>A sliver from <paramref name="a"/> to <paramref name="b"/>, pointed at both ends, <paramref name="half"/> to each side at its waist.</summary>
        static void MumeiSliver(Ribbon rib, Vector2 a, Vector2 b, float half, Color c, float waist = .5f, int seg = 14)
        {
            Vector2 d = b - a;
            if (half < .0008f || d.sqrMagnitude < 1e-6f) return;
            Vector2 n = Vector2.Perpendicular(d.normalized);
            rib.Break();
            for (int i = 0; i <= seg; i++)
            {
                float t = i / (float)seg, w = half * MumeiRound(t < waist ? t / waist : (1f - t) / (1f - waist));
                Vector2 p = a + d * t;
                rib.Add(p + n * w, p - n * w, c, c);
            }
            rib.Break();
        }

        /// <summary>One of the two sides of a paper cut: it follows the opening on the inside and swells on the outside.</summary>
        static void MumeiLip(Ribbon rib, Vector2 c, Vector2 d, float half, float open, float deep, float side, float waist, float slip)
        {
            if (deep < .001f) return;
            Vector2 n = Vector2.Perpendicular(d) * side;
            rib.Break();
            const int seg = 18;
            for (int i = 0; i <= seg; i++)
            {
                float t = i / (float)seg, w = MumeiRound(t < waist ? t / waist : (1f - t) / (1f - waist));
                Vector2 p = c + d * ((t * 2f - 1f) * half + slip) + n * (open * w);
                rib.Add(p, p + n * (deep * Mathf.Pow(w, 1.6f)), MumeiInk, MumeiInk);
            }
            rib.Break();
        }

        /// <summary>The four-point glint: small, white, with an ink edge. Its long arm stands across <paramref name="tilt"/> degrees.</summary>
        static void MumeiStar(Ribbon rib, Vector2 p, float size, float tilt, float edge = .007f)
        {
            if (size < .01f) return;
            Vector2 along = KMath.Dir(tilt), up = Vector2.Perpendicular(along);
            edge = Mathf.Min(edge, size * .1f);
            for (int layer = 0; layer < 2; layer++)
            {
                float e = layer == 0 ? edge : 0f;
                var c = layer == 0 ? MumeiInk : MumeiLit;
                MumeiSliver(rib, p - up * (size + e * 2.5f), p + up * (size + e * 2.5f), size * .07f + e, c, seg: 10);
                MumeiSliver(rib, p - along * (size * .62f + e * 2.5f), p + along * (size * .62f + e * 2.5f), size * .06f + e, c, seg: 10);
            }
        }

        /// <summary>Flecks of ink thrown the way of the blow: fast, then slow, then down. Every third one is steel.</summary>
        static void MumeiFlecks(Ribbon rib, Vector2 c, float angle, int n, float t, float speed, float size, int seed, float spread)
        {
            const float drag = 8f, falls = 9f;
            float T = t / 60f, left = Mathf.Exp(-drag * T), gone = (1f - left) / drag;
            for (int i = 0; i < n; i++)
            {
                float r = MumeiHash(seed + i * 11), r2 = MumeiHash(seed + 5 + i * 17), r3 = MumeiHash(seed + 9 + i * 23), life = 12f + 9f * r3;
                if (t >= life) continue;
                Vector2 d = KMath.Dir(angle + (r * 2f - 1f) * spread);
                float s = speed * (.45f + .8f * r2);
                Vector2 p = c + d * (s * gone + (r3 - .5f) * .2f) + Vector2.down * (falls * .5f * T * T), v = d * (s * left) + Vector2.down * (falls * T);
                p.y = Mathf.Max(p.y, .02f);
                float z = size * (.5f + .7f * r3) * (1f - MumeiEase(.55f, 1f, t / life)), way = v.magnitude;
                if (way < .01f) continue;
                v /= way;
                MumeiSliver(rib, p - v * (z * 1.8f + way * .014f), p + v * (z * 1.1f), z * .8f, i % 3 == 2 ? MumeiSteel : MumeiInk, .7f, 8);
            }
        }

        /// <summary>Cold sparks: white slivers with an ink edge that leave fast and stop.</summary>
        static void MumeiSparks(Ribbon rib, Vector2 c, float angle, int n, float t, float speed, int seed, float spread)
        {
            const float drag = 9f;
            float T = (t + .7f) / 60f, left = Mathf.Exp(-drag * T), gone = (1f - left) / drag;
            for (int i = 0; i < n; i++)
            {
                float r = MumeiHash(seed + i * 11), r2 = MumeiHash(seed + 5 + i * 17), r3 = MumeiHash(seed + 9 + i * 23), life = 9f + 8f * r3;
                if (t >= life) continue;
                Vector2 d = KMath.Dir(angle + ((i + .5f) / n * 2f - 1f) * spread + (r - .5f) * 16f);
                float s = speed * (.5f + .7f * r2), len = (.05f + .1f * r2) * (1f - t / life) + s * left * .012f, w = .0085f * (1f - .7f * MumeiEase(.5f, 1f, t / life));
                Vector2 p = c + d * (s * gone + .04f) + Vector2.down * (3f * T * T);
                MumeiSliver(rib, p - d * (len + .012f), p + d * (len * .4f + .012f), w + .007f, MumeiInk, .7f, 8);
                MumeiSliver(rib, p - d * len, p + d * (len * .4f), w, i % 3 == 0 ? MumeiSteel : MumeiLit, .7f, 8);
            }
        }

        /// <summary>
        /// A hairline that runs out from its middle in two frames, holds, and leaves outward from the middle again. <paramref name="wide"/>: ink opens beside it.
        /// </summary>
        static void MumeiHairline(Ribbon rib, Vector2 c, float angle, float half, float t, float hold, float end, float thick, float wide)
        {
            if (t >= end) return;
            Vector2 d = KMath.Dir(angle);
            float run = KMath.Apply(Ease.OutExpo, (t + 1f) / 3.2f), e = Mathf.Clamp01((t - hold) / (end - hold));
            e *= e;
            if (run <= e) return;
            float w = thick * (1f - .4f * e), ink = w + .010f + wide * MumeiOpen(t + .5f, 1.5f, hold + 2f);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector2 a = c + d * (s * half * e), b = c + d * (s * half * run * (1f + .12f * e));
                MumeiSliver(rib, a - d * (s * .02f), b + d * (s * .03f), ink, MumeiInk, .12f);
            }
            for (int s = -1; s <= 1; s += 2)
                MumeiSliver(rib, c + d * (s * half * e), c + d * (s * half * run * (1f + .12f * e)), w, MumeiLit, .12f);
        }

        // =====================================================================================
        //  THE BEATS
        // =====================================================================================
        /// <summary>
        /// The blade goes through: a white cut on the blade's own slant that opens and is shut in five frames, ink on both sides that slips as cut paper
        /// does, and a few flecks.
        /// </summary>
        public void MumeiCut(Vector2 at, Vector2 slant, bool strong, float scale, int seed)
        {
            Vector2 d = slant.sqrMagnitude > 1e-6f ? slant.normalized : Vector2.right;
            float half = (strong ? .66f : .42f) * scale, thick = Mathf.Sqrt(scale), lasts = strong ? 16f : 11f, angle = KMath.Ang(d);
            MumeiDraw("MumeiCut", MumeiFront, 21f, true, (rib, t) =>
            {
                float open = MumeiOpen(t + .5f, 1.6f, 5.4f), wide = (strong ? .056f : .034f) * thick * open;
                if (t < lasts)
                {
                    float fade = MumeiEase(4.5f, lasts, t), lip = (strong ? .062f : .042f) * thick * (1f - fade), h = half * (1f - .45f * fade);
                    float slip = (strong ? .05f : .03f) * KMath.Apply(Ease.OutExpo, t / 5f);
                    MumeiLip(rib, at, d, h, wide, lip, 1f, .36f, slip);
                    MumeiLip(rib, at, d, h, wide, lip * .8f, -1f, .66f, -slip);
                }
                if (open > 0f)
                {
                    MumeiSliver(rib, at - d * (half * 1.02f), at + d * (half * 1.02f), wide, MumeiLit, seg: 18);
                    MumeiSliver(rib, at - d * (half * 1.45f), at + d * (half * 1.45f), .0075f * Mathf.Sqrt(open), MumeiLit);
                }
                MumeiFlecks(rib, at, angle, strong ? 8 : 4, t, (strong ? 5.5f : 4f) * thick, (strong ? .026f : .019f) * thick, seed, 34f);
            });
        }

        /// <summary>
        /// A blow of the body: one press of the brush where it lands, fat in front and drawn out to a point behind, which comes apart into three tongues;
        /// and a thin white sliver across the front of it.
        /// </summary>
        public void MumeiDot(Vector2 at, Vector2 dir, bool strong, float scale, int seed)
        {
            Vector2 d = dir.sqrMagnitude > 1e-6f ? dir.normalized : Vector2.right, up = Vector2.Perpendicular(d);
            float len = (strong ? .48f : .33f) * scale, half = (strong ? .095f : .064f) * scale, lasts = strong ? 15f : 11f, angle = KMath.Ang(d);
            MumeiDraw("MumeiDot", MumeiFront, 21f, true, (rib, t) =>
            {
                if (t < lasts)
                {
                    float press = .7f + .3f * KMath.Apply(Ease.OutExpo, (t + 1f) / 2.5f), part = MumeiEase(1.5f, lasts * .7f, t), gone = MumeiEase(lasts * .4f, lasts, t);
                    // a steel rim under all three, so that they are one shape until they part
                    for (int tongue = 0; tongue < 6; tongue++)
                    {
                        int i = tongue % 3;
                        float rim = tongue < 3 ? .008f : 0f, side = i == 0 ? 0f : i == 1 ? 1f : -1f, reach = i == 0 ? 1f : i == 1 ? .86f : .74f, thick = i == 0 ? 1f : i == 1 ? .72f : .6f;
                        float w = half * thick * press * (1f - .55f * part) * (1f - .8f * gone);
                        if (w < .002f) continue;
                        Vector2 way = KMath.Dir(angle + side * (5f + 17f * part));
                        Vector2 front = at + way * (len * (.42f * reach + .22f * part)) + Vector2.Perpendicular(way) * (side * half * (.42f + .3f * part));
                        Vector2 back = at - d * (len * Mathf.Lerp(.62f * reach, .05f + .1f * i, gone));
                        MumeiSliver(rib, back - way * rim, front + way * rim, w + rim, tongue < 3 ? MumeiSteel : MumeiInk, .76f, 16);
                    }
                }
                float open = MumeiOpen(t + .5f, 1.5f, 5.4f);
                if (open > 0f)
                {
                    Vector2 front = at + d * (len * .56f + .012f * t);
                    float reach = (strong ? .25f : .17f) * scale;
                    MumeiSliver(rib, front - up * reach, front + up * reach, .026f * scale * open, MumeiLit);
                }
                MumeiFlecks(rib, at, angle, strong ? 5 : 3, t, 4f, strong ? .021f : .016f, seed + 3, 40f);
            });
        }

        /// <summary>The line meets a guard: it stops dead with a tick across its end and does not open, and four cold sparks come back.</summary>
        public void MumeiStopped(Vector2 at, Vector2 slant, Vector2 back, int seed)
        {
            Vector2 d = slant.sqrMagnitude > 1e-6f ? slant.normalized : Vector2.right, across = Vector2.Perpendicular(d);
            float ang = KMath.Ang(back);
            MumeiDraw("MumeiStopped", MumeiFront, 17f, true, (rib, t) =>
            {
                float o = 1f - MumeiEase(3f, 9f, t);
                if (o > 0f)
                {
                    MumeiSliver(rib, at - d * .45f, at + d * .11f, .026f * o + .004f, MumeiInk, .8f);
                    MumeiSliver(rib, at - across * .15f, at + across * .15f, .02f * o + .002f, MumeiInk);
                    MumeiSliver(rib, at - d * .42f, at + d * .085f, .009f * o, MumeiLit, .8f);
                    MumeiSliver(rib, at - across * .13f, at + across * .13f, .007f * o, MumeiLit);
                }
                MumeiSparks(rib, at, ang, 4, t, 4.2f, seed, 38f);
            });
        }

        /// <summary>The parry rings: two crossed hairlines and a handful of cold sparks at the attacker. A perfect one is longer, and ink opens beside it.</summary>
        public void MumeiParry(Vector2 at, Vector2 toward, bool perfect, int seed)
        {
            float a = KMath.Ang(toward.sqrMagnitude > 1e-6f ? toward : Vector2.right), k = perfect ? 1.75f : 1f, hold = perfect ? 7f : 4f, end = perfect ? 15f : 10f;
            MumeiDraw("MumeiParry", MumeiFront + 4, 18f, true, (rib, t) =>
            {
                MumeiHairline(rib, at, a - 38f, .43f * k, t, hold, end, .0095f, perfect ? .022f : 0f);
                MumeiHairline(rib, at, a + 52f, .56f * k, t, hold, end, .0095f, perfect ? .022f : 0f);
                MumeiSparks(rib, at, a, perfect ? 11 : 6, t, perfect ? 7.5f : 5f, seed, 55f);
                if (perfect) MumeiSparks(rib, at, a + 180f, 4, t, 4f, seed + 41, 40f);
                MumeiStar(rib, at, (perfect ? .32f : .19f) * MumeiOpen(t + 1f, 2.4f, perfect ? 9f : 6f), a + 7f, .009f);
            });
        }

        /// <summary>
        /// The windup's sign: a four-point glint runs along the drawn edge from guard to point between two frames of the move. Before a heavy blow a line
        /// of ink loads along the back of the blade.
        /// </summary>
        internal void MumeiGlint(Fighter f, MoveDef move, float from, float to, bool heavy)
        {
            MumeiDraw("MumeiGlint", MumeiFront + 6, (to + 6f) / Mathf.Clamp(f.PlaybackRate, .3f, 2f), false, (rib, _) =>
            {
                if (f == null || !f.IsAttacking || f.move != move) return;
                float k = Mathf.InverseLerp(from, to, f.MoveTime);
                if (k <= 0f || k >= 1f) return;
                Vector2 grip = f.SeenWeapon(0f), tip = f.SeenWeapon(1f), d = (tip - grip).normalized;
                float along = Mathf.Lerp(.1f, 1f, KMath.Smooth01(k));
                if (heavy)
                {
                    Vector2 back = Vector2.Perpendicular(d) * (.022f * f.facing);
                    MumeiSliver(rib, grip + d * .06f + back, Vector2.Lerp(grip, tip, along) + back, .014f, MumeiInk, .3f);
                }
                MumeiStar(rib, Vector2.Lerp(grip, tip, along), (heavy ? .15f : .1f) * Mathf.Sqrt(Mathf.Max(0f, Mathf.Sin(k * Mathf.PI))), KMath.Ang(d));
            });
        }

        /// <summary>One glint on the blade, at <paramref name="along"/> of it.</summary>
        internal void MumeiGlint(Fighter f, float along) => MumeiDraw("MumeiGlint", MumeiFront + 6, 9f, true, (rib, t) =>
        {
            if (f == null || f.rig == null) return;
            Vector2 d = f.SeenWeapon(1f) - f.SeenWeapon(0f);
            MumeiStar(rib, f.SeenWeapon(along), .17f * MumeiOpen(t + 1f, 3f, 10f), KMath.Ang(d));
        });

        /// <summary>The Mirror Guard: a still hairline beside the blade for as long as the stance catches a blow.</summary>
        internal void MumeiMirror(Fighter f, MoveDef stance)
        {
            MumeiDraw("MumeiMirror", MumeiFront + 5, (stance.counterTo + 8f) / Mathf.Clamp(f.PlaybackRate, .3f, 2f), false, (rib, _) =>
            {
                if (f == null || !f.IsAttacking || f.move != stance) return;
                float t = f.MoveTime - stance.counterFrom, last = stance.counterTo - stance.counterFrom;
                if (t < 0f || t > last + 4f) return;
                Vector2 grip = f.SeenWeapon(-.12f), tip = f.SeenWeapon(1.16f), n = Vector2.Perpendicular((tip - grip).normalized);
                if (n.x * f.facing < 0f) n = -n;                       // on the side the blow comes from
                float run = KMath.Apply(Ease.OutExpo, (t + 1f) / 5f) * .5f, thin = 1f - MumeiEase(last, last + 4f, t);
                Vector2 mid = (grip + tip) * .5f + n * .075f, half = (tip - grip) * run;
                MumeiSliver(rib, mid - half * 1.03f, mid + half * 1.03f, .018f * thin, MumeiInk);
                MumeiSliver(rib, mid - half, mid + half, .0085f * thin, MumeiLit);
            });
        }

        /// <summary>One torn wisp of ink at his heels, <paramref name="which"/> of three, left where he was.</summary>
        internal void MumeiWisp(Vector2 feet, float dir, int which, int order, int seed)
        {
            dir = dir < 0f ? -1f : 1f;
            float up = which == 0 ? .1f : which == 1 ? .27f : .045f, len = which == 0 ? .95f : which == 1 ? .72f : .55f, width = which == 0 ? .105f : which == 1 ? .08f : .06f;
            Vector2 heel = feet + new Vector2(-dir * (.12f + .1f * which), Mathf.Max(up, .035f));
            MumeiDraw("MumeiWisp", order, 15f, false, (rib, t) =>
            {
                float run = KMath.Apply(Ease.OutExpo, (t + 1f) / 5f);
                MumeiStraight(heel, heel + new Vector2(-dir * len * run, .05f + .06f * which), -.05f * dir, -dir);
                MumeiBrush(rib, width, seed, MumeiEase(0f, 7f, t), MumeiEase(5f, 15f, t), 3, 0f, false);
            });
        }

        /// <summary>A foot comes down: one flat tick of the brush. A landing, or a blow that meets the deck, is two, outward, and a few flecks.</summary>
        internal void MumeiStep(Vector2 at, float weight, float dir, int order, int seed, float scale = 1f)
        {
            weight = Mathf.Clamp01(weight);
            bool landing = weight >= .49f;
            at.y = Mathf.Max(at.y, 0f);
            MumeiDraw("MumeiStep", order, landing ? 18f : 9f, false, (rib, t) =>
            {
                float lasts = landing ? 13f : 9f;
                for (int s = -1; s <= 1 && t < lasts; s += 2)
                {
                    if (!landing && s != (dir < 0f ? 1 : -1)) continue;            // a step leaves it behind him
                    float len = (landing ? .26f + .34f * weight : .2f) * scale * KMath.Apply(Ease.OutExpo, (t + 1f) / 4f), from = landing ? .16f : .04f;
                    MumeiStraight(at + new Vector2(s * from, .035f), at + new Vector2(s * (from + len), .05f + .03f * weight), .05f * s, s);
                    MumeiBrush(rib, (.03f + .055f * weight) * scale, seed + s, MumeiEase(0f, lasts * .5f, t), MumeiEase(lasts * .3f, lasts, t), 3, 0f, false);
                }
                if (landing) MumeiFlecks(rib, at + Vector2.up * .05f, 90f, 2 + Mathf.RoundToInt(4f * weight * scale), t, 3f * scale, .015f * scale, seed + 9, 70f);
            });
        }

        /// <summary>What is left of the finisher's draw: a white thread across the foe, still there until it is let go of.</summary>
        internal void MumeiThread(Fighter f, Vector2 at, float facing)
        {
            Vector2 d = new Vector2(facing < 0f ? -1f : 1f, .07f).normalized;
            MumeiDraw("MumeiThread", MumeiFront, 150f, false, (rib, t) =>
            {
                if (f == null || f.Finisher == null) return;
                float thin = MumeiEase(3f, 7f, t) * (1f - MumeiEase(130f, 150f, t));
                MumeiSliver(rib, at - d * 1.02f, at + d * 1.02f, .0105f * thin, MumeiInk);
                MumeiSliver(rib, at - d, at + d, .0045f * thin, MumeiLit);
            });
        }

        /// <summary>
        /// The finisher's last cut: one long cut through the foe, and behind both of them the brush writes one stroke along it, the character for one.
        /// It is written in seven frames, stands still, comes apart and is lifted off.
        /// </summary>
        public void MumeiOne(Vector2 at, float facing, int seed)
        {
            float f = facing < 0f ? -1f : 1f;
            Vector2 way = new(f, .07f);
            MumeiCut(at, way, true, 2.1f, seed);
            Vector2 a = at + new Vector2(-f * 1.45f, .27f), b = at + new Vector2(f * 1.62f, .37f);
            MumeiDraw("MumeiOne", MumeiBehind, 52f, true, (rib, t) =>
            {
                float g = KMath.Apply(Ease.OutExpo, (t - 1f) / 7f);
                if (g <= .03f) return;
                MumeiStraight(a, Vector2.Lerp(a, b, g), .02f * f * g, -f);
                MumeiBrush(rib, .36f, seed, MumeiEase(20f, 36f, t), MumeiEase(32f, 52f, t), 8, .012f);
            });
        }
    }
}
