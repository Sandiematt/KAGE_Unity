using Kage.CombatLab;
using UnityEngine;

namespace Kage
{
    public sealed partial class ShiranuiFx
    {
        static readonly Color Ink = KMath.Hex("#062A26"), Heart = KMath.Hex("#031917"),
            Flame = KMath.Hex("#1FAE94"), Jade = KMath.Hex("#5CE2BE"),
            Rim = KMath.Hex("#C8FFD9"), DullTeal = KMath.Hex("#236B64");

        /// <summary>The hot line in the edge; half as bright for who has asked for fewer flashes.</summary>
        static Color Glow => GameFeel.reduceFlash ? Color.Lerp(Jade, Rim, .4f) : Rim;

        static Color Alpha(Color c, float a) => new(c.r, c.g, c.b, c.a * Mathf.Clamp01(a));
        static float Smooth(float e0, float e1, float x)
        {
            float t = Mathf.Clamp01((x - e0) / Mathf.Max(1e-5f, e1 - e0));
            return t * t * (3f - 2f * t);
        }

        static void CurvedTaper(Ribbon r, Vector2 a, Vector2 b, float bow, float maxW, Color c, int segs = 8)
        {
            Vector2 span = b - a;
            float len = span.magnitude;
            if (len < 1e-4f || maxW < 1e-4f || c.a <= .01f) return;
            Vector2 d = span / len, n = Across(d);
            r.Break();
            for (int i = 0; i <= segs; i++)
            {
                float t = i / (float)segs;
                Vector2 p = Vector2.Lerp(a, b, t) + n * (Mathf.Sin(t * Mathf.PI) * bow);
                Vector2 tang = d * len + n * (Mathf.Cos(t * Mathf.PI) * Mathf.PI * bow);
                Vector2 sd = Across(Axis(tang));
                float w = maxW * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * Mathf.PI)), 1.05f);
                r.Add(p - sd * w, p + sd * w, c, c);
            }
            r.Break();
        }

        /// <summary>One curled ghost-lantern flame tongue: ink outline, green flame body, lit edge on one side, dark heart. No blobs.</summary>
        static void Tongue(Ribbon r, Vector2 root, Vector2 dir, float length, float width, float curl, float fade, bool bright)
        {
            if (length < .015f || width < .004f || fade <= .02f) return;
            Vector2 d = Axis(dir), n = Across(d);
            const int segs = 10;
            float curlSign = curl >= 0f ? 1f : -1f;

            Vector2 Spine(float s)
            {
                float lat = curl * length * (1.25f * s * s - .42f * Mathf.Sin(s * Mathf.PI));      // it leans one way and its tip hooks back the other
                return root + d * (s * length) + n * lat;
            }

            void Shell(float wScale, float s0, float s1, float latBias, Color col)
            {
                Color c = Alpha(col, fade);
                r.Break();
                for (int i = 0; i <= segs; i++)
                {
                    float u = i / (float)segs;
                    float s = s0 + (s1 - s0) * u;
                    float prof = u < .2f
                        ? Mathf.Pow(Mathf.Sin((u / .2f) * Mathf.PI * .5f), .75f)
                        : Mathf.Pow(Mathf.Max(0f, 1f - (u - .2f) / .8f), 1.5f);
                    float w = width * wScale * prof;
                    Vector2 p = Spine(s);
                    Vector2 sd = Across(Axis(Spine(Mathf.Min(1f, s + .04f)) - Spine(Mathf.Max(0f, s - .04f))));
                    Vector2 pc = p + sd * (latBias * width);
                    r.Add(pc - sd * w, pc + sd * w, c, c);
                }
                r.Break();
            }

            Shell(1f, 0f, 1f, 0f, Ink);
            Shell(.72f, .04f, .94f, 0f, bright ? Flame : DullTeal);
            if (bright) Shell(.24f, .08f, .88f, .34f * curlSign, Rim);
            else Shell(.18f, .12f, .78f, .30f * curlSign, Flame);
            Shell(.36f, .12f, .56f, -.06f * curlSign, Heart);
        }

        readonly float[] run = new float[57];
        readonly Vector2[] was = new Vector2[57];

        /// <summary>
        /// Fills <see cref="arc"/> with the way one end of the staff came since frame <paramref name="from"/>, newest first. The staff turns about its middle, so between two drawings its ends go
        /// round that. It stops where it would cross his face, and a level round, which is seen edge on, where it would be a line through his own body.
        /// </summary>
        int Wheel(int from, bool rear)
        {
            const int steps = 8;
            int n = 0;
            for (int i = 0; i < count && path[i].frame >= from; i++)
            {
                Vector2 end = rear ? path[i].lead : path[i].tip, hub = (path[i].lead + path[i].tip) * .5f;
                if (i == 0) { arc[n++] = end; continue; }
                Vector2 wasEnd = rear ? path[i - 1].lead : path[i - 1].tip, wasHub = (path[i - 1].lead + path[i - 1].tip) * .5f;
                Vector2 a = wasEnd - wasHub, b = end - hub;
                float turn = Vector2.SignedAngle(a, b);
                if (Mathf.Abs(turn) > 165f) break;                  // it flipped over: no way at all
                if ((end - wasEnd).sqrMagnitude < .0002f) continue;
                for (int k = 1; k <= steps && n < arc.Length; k++)
                {
                    float u = k / (float)steps;
                    arc[n++] = Vector2.Lerp(wasHub, hub, u) + KMath.Rot(Axis(a), turn * u) * Mathf.Lerp(a.magnitude, b.magnitude, u);
                }
            }
            n = Evenly(n);
            for (int pass = 0; pass < 24; pass++)         // the hub jumps from drawing to drawing, and that would be a corner
                for (int i = 1; i < n - 1; i++) arc[i] = (arc[i - 1] + 2f * arc[i] + arc[i + 1]) / 4f;
            Vector2 eyes = At(SpritePoint.Eyes, Kage.SeenHips + Vector2.up * .8f), hips = Kage.SeenHips;
            float low = float.MaxValue, high = float.MinValue;
            for (int i = 0; i < n; i++) { low = Mathf.Min(low, arc[i].y); high = Mathf.Max(high, arc[i].y); }
            bool level = high - low < .5f;
            for (int i = 0; i < n; i++)
                if ((arc[i] - eyes).sqrMagnitude < .24f * .24f || level && (arc[i].x - hips.x) * Facing < .3f) return i;
            return n;
        }

        /// <summary>Sets the points of <see cref="arc"/> at even distances along the way, so that smoothing rounds a slow part no more than a quick one. Returns their number.</summary>
        int Evenly(int n)
        {
            if (n < 4) return n;
            run[0] = 0f;
            for (int i = 0; i < n; i++)
            {
                was[i] = arc[i];
                if (i > 0) run[i] = run[i - 1] + (arc[i] - arc[i - 1]).magnitude;
            }
            float whole = run[n - 1];
            if (whole < .05f) return n;
            const int points = 48;
            for (int i = 0, k = 1; i < points; i++)
            {
                float at = whole * i / (points - 1f);
                while (k < n - 1 && run[k] < at) k++;
                arc[i] = Vector2.Lerp(was[k - 1], was[k], Mathf.InverseLerp(run[k - 1], run[k], at));
            }
            return points;
        }

        /// <summary>
        /// One crescent of ghost fire where an end of the staff went. The hot edge is the way of the point, with a dark rim outside it; from there the fire fades inwards. Full behind the point,
        /// drawn out to nothing, and licks of flame stream back off the edge. The faster the staff turns the deeper it is and the more of them there are.
        /// </summary>
        void Crescent(Ribbon r, bool rear, int since, float strength, float life, float flow)
        {
            int n = Wheel(since, rear);
            if (n < 4) return;
            // by the length of the way and not by its drawings: a wheel that hangs for a moment and then falls is thin where it hung
            run[0] = 0f;
            for (int i = 1; i < n; i++) run[i] = run[i - 1] + (arc[i] - arc[i - 1]).magnitude;
            float way = run[n - 1];
            if (way < .05f) return;
            float depth = (.26f + .2f * flow) * strength * Mathf.Clamp01(way / .9f), end = .45f + .55f * life;
            if (depth < .01f) return;
            Vector2 hub = (path[0].tip + path[0].lead) * .5f;
            Vector2 Inward(int i, out Vector2 on)
            {
                on = Axis(arc[Mathf.Max(0, i - 1)] - arc[Mathf.Min(n - 1, i + 1)]);
                Vector2 side = Across(on);
                return Vector2.Dot(side, hub - arc[i]) < 0f ? -side : side;
            }
            // licks first: the band lies over their roots
            int licks = flow > .85f ? 5 : flow > .4f ? 4 : 3;
            for (int k = 0; k < licks; k++)
            {
                float u = (k + .7f) / (licks + .8f) * end;
                int i = 1;
                while (i < n - 2 && run[i] < u * way) i++;
                Vector2 side = Inward(i, out var on);
                float s = (.8f + .5f * flow) * strength * (1.1f - .6f * u) * life;
                Lick(r, arc[i] + side * (depth * .1f), Axis(-on - side * (.2f + .08f * (k % 2))), .5f * s, .024f * s, (k % 2 == 0 ? .05f : -.03f) * s);
            }
            // from and to in depths, inwards of the point's way; the colour of either side
            void Lane(float from, float to, float rim, float reach, Color outer, Color inner)
            {
                r.Break();
                for (int i = 0; i < n; i++)
                {
                    float u = run[i] / (way * end * reach);
                    if (u > 1f) break;
                    float horn = Mathf.Min(1f, .2f + u * 6f) * Mathf.Pow(1f - u, .9f) * life;
                    Vector2 side = Inward(i, out _), at = arc[i];
                    r.Add(at + side * (depth * from * horn - rim * horn), at + side * (depth * to * horn), outer, inner);
                }
                r.Break();
            }
            Lane(0f, .55f, .022f, 1f, Ink, Alpha(Ink, .25f));
            Lane(0f, 1f, 0f, .98f, Flame, Alpha(Flame, .04f));
            Lane(0f, .42f, 0f, .9f, Jade, Alpha(Flame, .2f));
            Lane(0f, .15f, 0f, .82f, Glow, Glow);
        }

        /// <summary>One lick of flame: a dark rim, a green body, a pale heart, thin at both ends.</summary>
        static void Lick(Ribbon r, Vector2 root, Vector2 dir, float length, float width, float bow)
        {
            if (length < .03f) return;
            Vector2 d = Axis(dir), tip = root + d * length;
            CurvedTaper(r, root, tip, bow, width + .008f, Ink, 9);
            CurvedTaper(r, root, tip, bow, width, Flame, 9);
            CurvedTaper(r, Vector2.Lerp(root, tip, .08f), Vector2.Lerp(root, tip, .74f), bow * .7f, width * .4f, Jade, 9);
        }

        /// <summary>A thrust: one long flame along the shaft, pointed in front of the blade, and blown back from it.</summary>
        void FireLance(Ribbon r, Vector2 lily, Vector2 tip, float strength, float life, float flow)
        {
            Vector2 d = Axis(tip - lily), up = Across(d) * (d.x < 0f ? -1f : 1f);
            float w = (.075f + .035f * flow) * strength * life, s = strength * life;
            Vector2 back = lily - d * (.5f * life), head = tip + d * (.34f * s);
            for (int k = -1; k <= 1; k += 2) Lick(r, tip - d * .04f, Axis(-d + up * (k * .24f)), (.62f + .2f * flow) * s, .026f * s, .06f * k * s);
            void Needle(float a, float b, float wide, Color c)
            {
                Vector2 from = Vector2.Lerp(back, head, a), to = Vector2.Lerp(back, head, b), neck = Vector2.Lerp(from, to, .72f);
                Strip(r, from, neck, .002f, wide, c);
                Strip(r, neck, to, wide, .002f, c);
            }
            Needle(0f, 1f, w, Ink);
            Needle(.05f, .97f, w * .74f, Flame);
            Needle(.25f, .95f, w * .42f, Jade);
            Needle(.38f, .94f, w * .2f, Glow);
        }

        /// <summary>The way the drawn boot came over its last frames, a thin dull stroke: the staff is what burns.</summary>
        void BootStroke(Ribbon r, int since, float strength, float life)
        {
            int n = 0;
            for (int i = 0; i < count && path[i].frame >= since && i < 4; i++)
            {
                Vector2 p = path[i].contact;
                if (n == 0) { arc[n++] = p; continue; }
                Vector2 was = arc[n - 1];
                for (int k = 1; k <= 6; k++) arc[n++] = Vector2.Lerp(was, p, k / 6f);
            }
            if (n < 4) return;
            for (int pass = 0; pass < 8; pass++)
                for (int i = 1; i < n - 1; i++) arc[i] = (arc[i - 1] + 2f * arc[i] + arc[i + 1]) / 4f;
            float w = .06f * strength * life;
            Band(r, n, w, Ink, true);
            Band(r, n, w * .62f, DullTeal, true);
            Band(r, n, w * .2f, Jade, true, 1.2f);
        }

        /// <summary>The flame on a point: a lick while he is slow, a crown of three once the staff has got going. It leans back from the way he goes.</summary>
        void TipFire(Ribbon r, Vector2 tip, Vector2 axis, float amount)
        {
            if (amount < .06f) return;
            Vector2 d = Axis(axis), rise = Axis(d * .3f + Vector2.up * .95f);
            float beat = 1f + .12f * Mathf.Sin(Time.time * 17f + tip.x * 3f);
            Tongue(r, tip - d * .03f, rise, (.12f + .24f * amount) * beat, .032f + .04f * amount, .3f * Facing, 1f, amount > .4f);
            if (amount < .72f) return;
            float more = (amount - .72f) / .28f;
            Tongue(r, tip - d * .1f, Axis(rise + d * .7f), (.1f + .14f * more) * beat, .02f + .026f * more, .32f, 1f, true);
            Tongue(r, tip - d * .1f, Axis(rise - d * .7f), (.1f + .14f * more) * beat, .02f + .026f * more, -.32f, 1f, true);
        }

        /// <summary>It turns as fast as it goes: a flame shoots off either end once.</summary>
        void Flare(Vector2 tip, Vector2 axis)
        {
            Vector2 d = Axis(axis);
            Beat("Shiranui flow", 8, (r, u) =>
            {
                float l = 1f - u * u;
                Tongue(r, tip + d * (.1f * Out(u)), d, .5f * l, .1f * l, .24f, 1f, true);
            });
        }

        void ShaftJump(Vector2 frontTip, Vector2 rearTip)
        {
            Vector2 d = Axis(rearTip - frontTip);
            Beat("Shiranui answer jump", 7, (r, u) =>
            {
                Vector2 pHead = Vector2.Lerp(frontTip, rearTip, Out(Mathf.Clamp01(u / .55f)));
                Vector2 pTail = Vector2.Lerp(frontTip, rearTip, Smooth(.12f, .85f, u));
                float left = 1f - Smooth(.65f, 1f, u);
                CurvedTaper(r, pTail, pHead, .028f, .024f * left, Alpha(Ink, left), 8);
                CurvedTaper(r, pTail, pHead, .028f, .011f * left, Alpha(Rim, left), 8);
                for (int k = 0; k < 3; k++)
                {
                    float frac = .25f + .30f * k;
                    Vector2 pt = Vector2.Lerp(pTail, pHead, frac);
                    Vector2 lick = Axis(-d * .5f + Vector2.up * .85f);
                    Tongue(r, pt, lick, .27f * left * (.7f + .3f * frac), .06f * left, k % 2 == 0 ? .32f : -.30f, left, true);
                }
            });
        }

        void GuardWrap(Ribbon r, Vector2 frontLily, Vector2 rearLily, float boost = 1f)
        {
            Vector2 a = Vector2.Lerp(frontLily, rearLily, .18f), b = Vector2.Lerp(frontLily, rearLily, .82f);
            CurvedTaper(r, a, b, .008f, .024f * boost, Alpha(Ink, .85f), 6);
            CurvedTaper(r, Vector2.Lerp(a, b, .08f), Vector2.Lerp(a, b, .92f), .008f, .013f * boost, Alpha(DullTeal, .92f), 6);
            CurvedTaper(r, Vector2.Lerp(a, b, .16f), Vector2.Lerp(a, b, .84f), .010f, .005f * boost, Alpha(Flame, .85f), 6);
        }

        void HangingLantern(Vector2 at, Vector2 lick, int seed)
        {
            Vector2 d = Axis(lick);
            float curl = seed % 2 == 0 ? .34f : -.32f;
            Beat("Shiranui hanging", 7, (r, u) =>
            {
                float lu = 1f - Mathf.Pow(u, 1.3f);
                Vector2 p = at + Vector2.up * (.07f * Out(u));
                float sc = .4f + .6f * lu;
                Tongue(r, p, Axis(d * .5f + Vector2.up * .75f), .3f * sc, .066f * sc, curl, Mathf.Min(1f, lu * 1.2f), true);
            });
        }

        /// <summary>One cut through whoever is there, in the way of the blow: dark, green, and white hot in the middle. Streaks of fire are torn off it, forward, and are gone before it is.</summary>
        void HitFlames(Vector2 at, Vector2 dir, float size, int streaks)
        {
            Vector2 d = Axis(dir);
            // a foe who stands against him is struck before his own chest: the cut is drawn on the foe, and does not reach back over his face
            float ahead = (at.x - Kage.SeenHips.x) * Facing;
            if (ahead < .8f) at.x += (.8f - ahead) * Facing;
            float back = d.x * Facing > .5f ? Mathf.Min(.62f * size, Mathf.Max(.8f, ahead) - .62f) : .62f * size;
            Beat("Shiranui hit", 8, (r, u) =>
            {
                float open = Out(Mathf.Clamp01(u / .25f)), left = 1f - Smooth(.35f, 1f, u);
                for (int i = 0; i < streaks && u is > .08f and < .8f; i++)
                {
                    float v = u / .8f, turn = (i - (streaks - 1) * .5f) * (104f / streaks) + (i % 2 == 0 ? 7f : -6f), far = i % 2 == 0 ? 1f : .7f;
                    Vector2 way = KMath.Rot(d, turn);
                    Vector2 a = at + way * (size * (.12f + .5f * Out(v)) * far), b = at + way * (size * (.5f + .52f * Out(v)) * far);
                    float w = .017f * size * (1f - v * v);
                    CurvedTaper(r, a, b, 0f, w + .008f * (1f - v), Ink, 6);
                    CurvedTaper(r, a, b, 0f, w, Jade, 6);
                    CurvedTaper(r, Vector2.Lerp(a, b, .2f), b, 0f, w * .6f, Glow, 6);
                }
                if (left <= .02f) return;
                Vector2 from = at - d * (back * open), to = at + d * (.8f * size * open);
                CurvedTaper(r, from, to, .06f * size, (.07f * size + .012f) * left, Ink, 14);
                CurvedTaper(r, Vector2.Lerp(from, to, .03f), Vector2.Lerp(from, to, .97f), .06f * size, .062f * size * left, Flame, 14);
                CurvedTaper(r, Vector2.Lerp(from, to, .05f), Vector2.Lerp(from, to, .96f), .06f * size, .05f * size * left, Jade, 14);
                CurvedTaper(r, Vector2.Lerp(from, to, .07f), Vector2.Lerp(from, to, .95f), .06f * size, .036f * size * left, Glow, 14);
            });
        }

        void GuardSnuff(Vector2 at, Vector2 dir, float size)
        {
            Vector2 d = Axis(dir), n = Across(d);
            Beat("Shiranui guard", 7, (r, u) =>
            {
                float t = Out(u), left = 1f - u * u;
                Vector2 a = at - n * (.24f * size * left), b = at + n * (.24f * size * left);
                CurvedTaper(r, a, b, -.042f * size, .020f * size * left, Alpha(Ink, left), 8);
                CurvedTaper(r, Vector2.Lerp(a, b, .15f), Vector2.Lerp(a, b, .85f), -.042f * size, .008f * size * left, Alpha(DullTeal, left), 8);
                for (int i = 0; i < 3; i++)
                {
                    float die = .58f + .42f * (i / 2f);
                    if (u >= die) continue;
                    float lu = 1f - u / die;
                    float rank = i - 1f;
                    Vector2 p = at - d * (.08f + .22f * t) * size + n * (rank * (.08f + .10f * t) * size);
                    Tongue(r, p, Axis(-d * .75f + n * (rank * .65f)), .16f * size * (.4f + .6f * lu), .034f * size * (.4f + .6f * lu), rank >= 0f ? .34f : -.34f, lu, false);
                }
            });
        }

        void ParryRing(Vector2 at, float size, bool perfect)
        {
            // Both ends of the staff at once: two crescents of flame chase each other round the place where the blow was stopped.
            Beat("Shiranui parry", 8, (r, u) =>
            {
                float left = 1f - u * u, spin = 150f * Out(u);
                for (int half = 0; half < 2; half++)
                {
                    float from = half * 180f + 40f + spin;
                    void Crescent(float scale, float shift, Color c, float t0, float t1)
                    {
                        r.Break();
                        for (int i = 0; i <= 18; i++)
                        {
                            float t = Mathf.Lerp(t0, t1, i / 18f), w = .085f * size * left * scale * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow(t, .62f)), .9f);
                            Vector2 way = KMath.Dir(from - t * 165f);          // the head goes first, the tail runs out and away behind it
                            Vector2 p = at + way * (size * (.2f + .1f * Out(u)) * (1f + .75f * t) + shift * w);
                            r.Add(p - way * w, p + way * w, c, c);
                        }
                        r.Break();
                    }
                    Crescent(1f, 0f, Ink, 0f, 1f);
                    Crescent(.68f, .12f, Flame, .03f, .93f);
                    Crescent(.26f, -.9f, Heart, .08f, .6f);
                    Crescent(.15f, 4.2f, Rim, .06f, perfect ? .85f : .55f);
                }
            });
        }

        void WrapRing(Vector2 at, Vector2 dir, float size)
        {
            float baseAng = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            Beat("Shiranui wrap", 7, (r, u) =>
            {
                float rad = size * (.14f + .16f * Out(u)), left = 1f - u * u;
                for (int half = -1; half <= 1; half += 2)
                {
                    DrawArcPass(r, at, baseAng, half, rad, 0f, .028f * size * left, Alpha(Ink, left));
                    DrawArcPass(r, at, baseAng, half, rad, .002f * size, .014f * size * left, Alpha(DullTeal, left));
                    DrawArcPass(r, at, baseAng, half, rad, .008f * size, .005f * size * left, Alpha(Flame, left));
                }
            });
        }

        static void DrawArcPass(Ribbon r, Vector2 at, float baseAng, int half, float rad, float offR, float maxW, Color c)
        {
            r.Break();
            for (int i = 0; i <= 14; i++)
            {
                float t = i / 14f;
                float ang = (baseAng + half * (-10f + t * 155f)) * Mathf.Deg2Rad;
                Vector2 radial = new(Mathf.Cos(ang), Mathf.Sin(ang));
                Vector2 p = at + radial * (rad + offR);
                float w = maxW * Mathf.Sin(t * Mathf.PI) * (1.15f - .55f * t);
                r.Add(p - radial * w, p + radial * w, c, c);
            }
            r.Break();
        }

        void KickWisp(Vector2 at, Vector2 dir, float size)
        {
            Vector2 d = Axis(dir);
            Beat("Shiranui kick", 6, (r, u) =>
            {
                float l = 1f - u * u;
                Vector2 a = at - d * (.18f * size * (1f - u * .4f)), b = at + d * (.22f * size * (.5f + .5f * Out(u)));
                CurvedTaper(r, a, b, .036f * size, .018f * size * l, Alpha(Ink, l), 6);
                CurvedTaper(r, Vector2.Lerp(a, b, .12f), Vector2.Lerp(a, b, .9f), .036f * size, .008f * size * l, Alpha(DullTeal, l), 6);
            });
        }
    }
}
