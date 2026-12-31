using UnityEngine;

namespace Kage
{
    public sealed partial class ShiranuiFx
    {
        static readonly Color Ink = KMath.Hex("#062A26"), Heart = KMath.Hex("#031917"),
            Flame = KMath.Hex("#1FAE94"), Jade = KMath.Hex("#5CE2BE"),
            Rim = KMath.Hex("#C8FFD9"), DullTeal = KMath.Hex("#236B64");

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

        void TrackLanterns(Ribbon r, bool rear, int from, int to, int tongues, bool bright, float floorY = -999f)
        {
            int f = path[0].frame;
            if (f < from || f > to) return;
            // As the blow finishes, age advances so the oldest lanterns extinguish first, one after another.
            float age = Mathf.Clamp01((f - (to - 4f)) / 4.5f) * .68f;
            int n = Swept(from - 1, rear);
            if (n < 4)
            {
                Vector2 g = rear ? path[0].leadGrip : path[0].grip;
                Vector2 t = rear ? path[0].lead : path[0].tip;
                Vector2 d = Axis(t - g);
                for (int i = 0; i < 6; i++)
                    arc[i] = Vector2.Lerp(t, g, i / 5f * .85f) + Across(d) * (Mathf.Sin(i / 5f * Mathf.PI) * .03f);
                n = 6;
            }

            // A band of ghost fire hangs where the blade went: dark outline, green body, a dark heart along its inner side and the light on its outer one. A thin line with flames
            // on it was read as a vine with leaves.
            // Its outer side is the one the curve bulges to; a stroke that is nearly straight burns upward.
            Vector2 across = Across(Axis(arc[0] - arc[n - 1])), bulge = arc[n / 2] - (arc[0] + arc[n - 1]) / 2f;
            float outer = Mathf.Abs(Vector2.Dot(across, bulge)) > .06f ? Mathf.Sign(Vector2.Dot(across, bulge)) : across.y >= 0f ? 1f : -1f;
            float wide = bright ? .098f : .08f;
            void Fire(float scale, float shift, Color c, float tail)
            {
                r.Break();
                for (int i = 0; i < n; i++)
                {
                    float t = i / (n - 1f), end = .62f * (1f - age) * tail;        // past that the stroke has come apart into flames
                    if (t > end) break;
                    float u = t / end;
                    float w = wide * scale * Mathf.Min(1f, .25f + u * 6f) * Mathf.Pow(1f - u, .8f) * (1f + .22f * Mathf.Sin(t * 23f + f * .9f));      // its edge flickers
                    Vector2 sd = Across(Axis(arc[Mathf.Max(0, i - 1)] - arc[Mathf.Min(n - 1, i + 1)])) * outer;
                    Vector2 p = arc[i] + sd * (shift * wide * (1f - u));
                    if (p.y < floorY) p.y = floorY;
                    r.Add(p - sd * w, p + sd * w, c, c);
                }
                r.Break();
            }
            // the tongues lick off its outer side toward its tail, and go out one after another from the oldest
            for (int k = 0; k < tongues + 2; k++)
            {
                float frac = (k + .3f) / (tongues + 2f);
                float lifeLeft = Mathf.Clamp01((1f - frac * .8f - age * 1.15f) / .4f);
                if (lifeLeft <= .08f) continue;
                int idx = Mathf.Clamp(Mathf.RoundToInt(frac * .96f * (n - 1)), 1, n - 2);
                Vector2 tang = Axis(arc[idx - 1] - arc[idx + 1]), sd = Across(tang) * outer;
                Vector2 p = arc[idx] + sd * (wide * .12f * (1f - frac));
                if (p.y < floorY) p.y = floorY;
                float scale = (bright ? 1.1f : .88f) * (1.05f - .25f * frac) * (.45f + .55f * lifeLeft) * (k % 2 == 0 ? 1f : .8f);
                Tongue(r, p, Axis(sd * (.42f + .4f * frac) - tang), .46f * scale, .112f * scale, -outer * .26f, 1f, bright);
            }
            Fire(1f, 0f, Ink, 1f);
            Fire(.68f, .1f, bright ? Flame : DullTeal, .93f);
            Fire(.26f, -.3f, Heart, .7f);
            Fire(.16f, .62f, bright ? Rim : Jade, .8f);
        }

        void LanternThrust(Ribbon r, Vector2 lily, Vector2 tip, int frame, int from, int to, bool bright)
        {
            if (frame < from || frame > to) return;
            float u = (frame - from) / Mathf.Max(1f, (float)(to - from));
            float left = 1f - Smooth(.55f, 1f, u);
            Vector2 d = Axis(tip - lily), up = Across(d) * (d.x < 0f ? -1f : 1f);
            float s = bright ? 1f : .78f;
            // the flame is blown back along the shaft from the point
            Tongue(r, tip - d * .05f, -d + up * .32f, .4f * s * left, .078f * s * left, .24f * Facing, 1f, bright);
            Tongue(r, tip - d * .12f, -d - up * .3f, .3f * s * left, .062f * s * left, -.24f * Facing, 1f, bright);
            Vector2 a = Vector2.Lerp(lily, tip, .1f), b = tip + d * (.3f * s * (.5f + .5f * Out(u)));
            CurvedTaper(r, a, b, 0f, .05f * s * left, Ink, 8);
            CurvedTaper(r, Vector2.Lerp(a, b, .08f), Vector2.Lerp(a, b, .95f), 0f, .031f * s * left, bright ? Flame : DullTeal, 8);
            CurvedTaper(r, Vector2.Lerp(a, b, .3f), Vector2.Lerp(a, b, .97f), 0f, .011f * s * left, Rim, 8);
        }

        void ReadyCrown(Ribbon r, Vector2 tip, Vector2 bladeAxis, bool bright)
        {
            Vector2 d = Axis(bladeAxis), n = Across(d);
            if (!bright)
            {
                Tongue(r, tip, Axis(d * .35f + Vector2.up * .92f), .2f, .05f, .30f, .92f, false);
                return;
            }
            Tongue(r, tip - d * .02f, Axis(d * .55f + n * .55f), .28f, .064f, .36f, 1f, true);
            Tongue(r, tip - d * .02f, Axis(d * .55f - n * .55f), .25f, .058f, -.36f, 1f, true);
            Tongue(r, tip, d, .34f, .07f, .20f, 1f, true);
        }

        void ReadyPulse(Vector2 tip, Vector2 bladeAxis)
        {
            Vector2 d = Axis(bladeAxis), n = Across(d);
            Beat("Shiranui ready", 6, (r, u) =>
            {
                float l = 1f - u * u, spread = .08f + .16f * Out(u);
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector2 p = tip + n * (s * spread) + d * (.06f * Out(u));
                    Tongue(r, p, Axis(d * .4f + n * (s * .85f)), .16f * l, .034f * l, .35f * s, l, true);
                }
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

        void HitFlames(Vector2 at, Vector2 dir, float size, bool strong)
        {
            Vector2 d = Axis(dir);
            int count = strong ? 5 : 3;
            Beat("Shiranui hit", 8, (r, u) =>
            {
                if (u < .36f)
                {
                    float lu = 1f - u / .36f;
                    Vector2 a = at - d * (.28f * size * lu), b = at + d * (.38f * size * lu);
                    CurvedTaper(r, a, b, .045f * size, .028f * size * lu, Ink, 8);
                    CurvedTaper(r, Vector2.Lerp(a, b, .10f), Vector2.Lerp(a, b, .90f), .045f * size, .014f * size * lu, Flame, 8);
                    CurvedTaper(r, Vector2.Lerp(a, b, .18f), Vector2.Lerp(a, b, .85f), .050f * size, .006f * size * lu, Rim, 8);
                }
                for (int i = 0; i < count; i++)
                {
                    float dieAt = .52f + .48f * (i / (float)Mathf.Max(1, count - 1));
                    if (u >= dieAt) continue;
                    float lu = 1f - Mathf.Pow(u / dieAt, 1.25f);
                    float ang = (i - (count - 1) * .5f) * (strong ? 28f : 34f);
                    Vector2 way = KMath.Rot(d, ang);
                    float dist = size * (.06f + (.28f + .08f * (i % 2)) * Out(u / dieAt));
                    Vector2 p = at + way * dist;
                    Vector2 lick = Axis(way * .65f + Vector2.up * .65f);
                    float sc = .35f + .65f * lu;
                    Tongue(r, p, lick, .4f * size * sc, .086f * size * sc, i % 2 == 0 ? .34f : -.32f, Mathf.Min(1f, lu * 1.25f), true);
                }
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
