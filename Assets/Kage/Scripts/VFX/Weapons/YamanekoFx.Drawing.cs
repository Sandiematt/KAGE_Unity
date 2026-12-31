using UnityEngine;

namespace Kage
{
    public sealed partial class YamanekoFx
    {
        static readonly Color Ink = KMath.Hex("#160A22"), Mid = KMath.Hex("#5A1F96"),
            Silver = KMath.Hex("#E6ECF8"), EyeGold = KMath.Hex("#F2B830"), EyeHi = KMath.Hex("#FFF2AD");

        readonly Vector2[] _claw = new Vector2[57];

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

        void ClawBand(Ribbon r, int n, float width, Color c, float sideOff, float headCut, float tailCut, float fade)
        {
            if (n < 3 || fade <= .02f) return;
            Color col = Alpha(c, fade);
            r.Break();
            for (int i = 0; i < n; i++)
            {
                float t = i / (n - 1f);
                if (t < headCut || t > tailCut) continue;
                float u = (t - headCut) / Mathf.Max(1e-5f, tailCut - headCut);
                float prof = u < .16f
                    ? Mathf.Sin(Mathf.Min(1f, u / .16f) * Mathf.PI * .5f)
                    : Mathf.Pow(Mathf.Max(0f, 1f - (u - .16f) / .84f), 1.2f);
                float w = width * prof;
                Vector2 sd = Across(Axis(_claw[Mathf.Max(0, i - 1)] - _claw[Mathf.Min(n - 1, i + 1)]));
                Vector2 p = _claw[i] + sd * (sideOff * width);
                r.Add(p - sd * w, p + sd * w, col, col);
            }
            r.Break();
        }

        void TrackClaws(Ribbon r, bool lead, int from, int to, int claws, float width, float flipEdge = 1f, bool extraReach = false)
        {
            int f = path[0].frame;
            if (f < from || f > to) return;
            float tailFade = Mathf.Clamp01((to - f + 1) / 3.5f);
            float closeTail = Mathf.Clamp01((f - (to - 3)) / 4f) * .45f;
            int n = Swept(from - 1, lead);
            if (n < 4)
            {
                // First live frame before two distinct samples exist: short curved claw swipe along the drawn 0.20 m claw.
                Vector2 g = lead ? path[0].leadGrip : path[0].grip;
                Vector2 t = lead ? path[0].lead : path[0].tip;
                Vector2 d = Axis(t - g), side = Across(d);
                float len = extraReach ? .42f : .26f;
                for (int i = 0; i < 6; i++)
                {
                    float u = i / 5f;
                    arc[i] = t - d * (u * len) + side * (Mathf.Sin(u * Mathf.PI) * .035f * flipEdge);
                }
                n = 6;
            }
            float spread = extraReach ? .045f : .042f;
            for (int k = 0; k < claws; k++)
            {
                float rank = k - (claws - 1) * .5f;
                bool outer = Mathf.Abs(rank) > (claws == 3 ? .6f : 1f);
                float reachShift = (extraReach ? .075f : .032f) * (outer ? -.45f : 1f);
                float tailTrim = 1f - .09f * Mathf.Abs(rank);
                float latBase = rank * spread;
                for (int i = 0; i < n; i++)
                {
                    float t = i / (n - 1f);
                    Vector2 tang = Axis(arc[Mathf.Max(0, i - 1)] - arc[Mathf.Min(n - 1, i + 1)]);
                    Vector2 sd = Across(tang);
                    float splay = latBase * (.80f + .48f * t);
                    float along = reachShift * (1f - t);
                    _claw[i] = arc[i] + sd * splay + tang * along;
                }
                float w = width * (outer ? .86f : 1.08f) * tailFade;
                float cutEnd = Mathf.Max(.2f, tailTrim * (1f - closeTail));
                ClawBand(r, n, w, Ink, 0f, 0f, cutEnd, tailFade);
                ClawBand(r, n, w * .48f, Mid, .22f * flipEdge, .02f, cutEnd * .88f, tailFade);
                ClawBand(r, n, w * .19f, Silver, .58f * flipEdge, .01f, cutEnd * .72f, tailFade);
            }
        }

        void ClawThrust(Ribbon r, Vector2 grip, Vector2 tip, int frame, int from, int to)
        {
            if (frame < from || frame > to) return;
            float u = (frame - from) / Mathf.Max(1f, (float)(to - from));
            float fade = 1f - Smooth(.65f, 1f, u);
            Vector2 d = Axis(tip - grip), n = Across(d);
            float open = Out(Mathf.Clamp01(u / .35f));
            float close = Smooth(.25f, 1f, u);
            float reach = .28f;
            for (int k = 0; k < 3; k++)
            {
                float rank = k - 1f;
                float len = reach * (1.08f - .12f * Mathf.Abs(rank));
                Vector2 root = tip - d * (len * (.45f - .45f * close)) + n * (rank * .038f);
                Vector2 head = tip + d * (len * .55f * open) + n * (rank * .044f);
                float bow = .012f * rank;
                float w = .019f * (1f - .25f * u) * (rank == 0f ? 1.08f : .88f);
                CurvedTaper(r, root, head, bow, w, Alpha(Ink, fade), 6);
                CurvedTaper(r, Vector2.Lerp(root, head, .06f), Vector2.Lerp(root, head, .92f), bow, w * .46f, Alpha(Mid, fade), 6);
                CurvedTaper(r, Vector2.Lerp(root, head, .10f), Vector2.Lerp(root, head, .88f), bow + .005f, w * .19f, Alpha(Silver, fade), 6);
            }
        }

        void GuardEdge(Ribbon r, Vector2 grip, Vector2 tip)
        {
            Vector2 d = Axis(tip - grip), n = Across(d);
            Vector2 a = Vector2.Lerp(grip, tip, .12f), b = tip + d * .02f;
            CurvedTaper(r, a, b, .016f * Facing, .015f, Alpha(Ink, .82f), 6);
            CurvedTaper(r, Vector2.Lerp(a, b, .1f), b, .018f * Facing, .007f, Alpha(Mid, .82f), 6);
            CurvedTaper(r, Vector2.Lerp(a, b, .15f), b, .021f * Facing, .0035f, Alpha(Silver, .88f), 6);
            Vector2 off = n * .028f;
            CurvedTaper(r, a + off, b + off * .7f, .012f * Facing, .008f, Alpha(Ink, .58f), 5);
        }

        void ScissorFlash(Ribbon r, Vector2 at, float life)
        {
            if (life <= .02f) return;
            for (int s = -1; s <= 1; s += 2)
            {
                Vector2 dir = KMath.Rot(Vector2.right * Facing, s * 38f);
                Vector2 a = at - dir * (.24f * life), b = at + dir * (.28f * life);
                CurvedTaper(r, a, b, .022f * s, .018f * life, Alpha(Ink, life), 6);
                CurvedTaper(r, Vector2.Lerp(a, b, .12f), Vector2.Lerp(a, b, .9f), .024f * s, .006f * life, Alpha(Silver, life), 6);
            }
        }

        void PounceWake(Ribbon r, Vector2 ground, float u)
        {
            float fade = 1f - u * .6f;
            for (int k = 0; k < 3; k++)
            {
                float y = .12f + k * .06f;
                int segs = 10;
                for (int i = 0; i <= segs; i++)
                {
                    float t = i / (float)segs;
                    float x = -Facing * (.16f + t * (.52f + .18f * u));
                    float cy = y + Mathf.Sin(t * Mathf.PI) * (.032f - .007f * k);
                    _claw[i] = ground + new Vector2(x, cy);
                }
                float w = .018f * (1f - .12f * k);
                ClawBand(r, segs + 1, w, Ink, 0f, 0f, 1f - .08f * k, fade);
                ClawBand(r, segs + 1, w * .45f, Mid, .22f, .02f, .86f - .08f * k, fade);
                ClawBand(r, segs + 1, w * .18f, Silver, .56f, 0f, .68f - .08f * k, fade);
            }
        }

        void SlipLines(Ribbon r, Vector2 rear, Vector2 lead, float u)
        {
            float fade = 1f - u * .75f;
            Vector2 mid = (rear + lead) * .5f;
            for (int k = 0; k < 3; k++)
            {
                float rank = k - 1f;
                Vector2 p0 = mid + new Vector2(Facing * (.18f + .16f * u), rank * .075f);
                Vector2 p1 = p0 + new Vector2(Facing * (.34f * (1f - .15f * Mathf.Abs(rank))), rank * .02f);
                float bow = .024f * (rank == 0f ? 1f : rank);
                CurvedTaper(r, p0, p1, bow, .016f * fade, Alpha(Ink, fade), 6);
                CurvedTaper(r, Vector2.Lerp(p0, p1, .08f), Vector2.Lerp(p0, p1, .88f), bow, .007f * fade, Alpha(Mid, fade), 6);
                CurvedTaper(r, Vector2.Lerp(p0, p1, .12f), Vector2.Lerp(p0, p1, .80f), bow + .004f, .003f * fade, Alpha(Silver, fade), 6);
            }
        }

        void CatEye(Ribbon r, Vector2 at, Vector2 along, float size, bool bright)
        {
            Vector2 d = Axis(along), n = Across(d);
            float lx = .072f * size, ly = .036f * size;
            void Almond(float sx, float sy, Color c)
            {
                r.Break();
                for (int i = 0; i <= 8; i++)
                {
                    float s = i / 8f;
                    float x = (s * 2f - 1f) * lx * sx;
                    float h = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(s * Mathf.PI)), 1.15f) * ly * sy;
                    Vector2 p = at + d * x;
                    r.Add(p - n * h, p + n * h, c, c);
                }
                r.Break();
            }
            Almond(1f, 1f, Ink);
            Almond(.78f, .72f, bright ? EyeGold : KMath.Hex("#B58626"));
            r.Break();
            for (int i = 0; i <= 8; i++)
            {
                float s = i / 8f;
                float x = (s * 2f - 1f) * lx * .55f;
                float h = Mathf.Sin(s * Mathf.PI) * ly * .28f;
                Vector2 p = at + d * x + n * (ly * .22f);
                r.Add(p - n * (h * .4f), p + n * (h * .55f), EyeHi, EyeHi);
            }
            r.Break();
            float slitH = ly * .80f, slitW = lx * .13f;
            for (int i = 0; i <= 6; i++)
            {
                float s = i / 6f;
                float y = (s * 2f - 1f) * slitH;
                float w = Mathf.Sin(s * Mathf.PI) * slitW;
                Vector2 p = at + n * y;
                r.Add(p - d * w, p + d * w, Ink, Ink);
            }
            r.Break();
            if (!bright) return;
            Vector2 p0 = at + d * (lx * .85f), p1 = at + d * (lx * 1.95f) + n * (ly * .45f);
            CurvedTaper(r, p0, p1, .012f * size, .009f * size, Ink, 5);
            CurvedTaper(r, p0, Vector2.Lerp(p0, p1, .84f), .012f * size, .004f * size, Silver, 5);
        }

        void EyeFlare(Vector2 at, Vector2 along)
        {
            Vector2 d = Axis(along), n = Across(d);
            Beat("Yamaneko chase ready", 6, (r, u) =>
            {
                float l = 1f - u * u, reach = .14f + .18f * Out(u);
                CurvedTaper(r, at - d * (reach * .4f), at + d * reach, .016f, .014f * l, Alpha(Ink, l), 6);
                CurvedTaper(r, at - d * (reach * .25f), at + d * (reach * .9f), .016f, .006f * l, Alpha(EyeHi, l), 6);
                CurvedTaper(r, at - n * (.09f * l), at + n * (.09f * l), .008f, .009f * l, Alpha(EyeGold, l), 5);
            });
        }

        void DrawRend(Ribbon r, Vector2 at, Vector2 dir, float size, float u, int claws, bool flicks)
        {
            Vector2 d = Axis(dir), n = Across(d);
            float exitT = Out(Mathf.Clamp01(u / .26f));
            float entryT = Smooth(.15f, .96f, u);
            if (exitT <= entryT + .02f) return;
            float fade = 1f - Smooth(.78f, 1f, u);
            float spread = .056f * size;
            float length = (claws == 3 ? .58f : .76f) * size;
            const int segs = 12;
            for (int k = 0; k < claws; k++)
            {
                float rank = k - (claws - 1) * .5f;
                float kLen = length * (1.08f - .10f * Mathf.Abs(rank));
                float kShift = .04f * size * (.5f - Mathf.Abs(rank));
                float bow = (.068f + .024f * rank) * size;
                for (int i = 0; i <= segs; i++)
                {
                    // Reverse index so 0 = exit (head) and segs = entry (tail)
                    float s = (segs - i) / (float)segs;
                    float along = (s - .45f) * kLen + kShift;
                    float curve = Mathf.Sin(s * Mathf.PI) * bow;
                    float lat = rank * spread * (.76f + .44f * s) + curve;
                    _claw[i] = at + d * along + n * lat;
                }
                float headCut = 1f - exitT, tailCut = 1f - entryT;
                float w = .027f * size * (1.08f - .08f * Mathf.Abs(rank)) * (1f - .32f * u);
                ClawBand(r, segs + 1, w, Ink, 0f, headCut, tailCut, fade);
                ClawBand(r, segs + 1, w * .46f, Mid, .22f, headCut + .01f, tailCut, fade);
                ClawBand(r, segs + 1, w * .20f, Silver, .56f, headCut, Mathf.Min(tailCut, headCut + (tailCut - headCut) * .76f), fade);
            }
            if (!flicks || u <= .06f) return;
            float fu = Mathf.Clamp01((u - .06f) / .94f), fl = 1f - fu * fu;
            for (int k = 0; k < claws; k++)
            {
                float rank = k - (claws - 1) * .5f;
                Vector2 way = KMath.Rot(d, rank * 18f + 4f);
                Vector2 p0 = at + way * ((.28f + .34f * Out(fu)) * size) + n * (rank * spread);
                Vector2 p1 = p0 + way * (.16f * size * fl);
                float bow = .022f * size * (rank >= 0f ? 1f : -1f);
                CurvedTaper(r, p0, p1, bow, .012f * size * fl, Alpha(Ink, fl), 5);
                CurvedTaper(r, Vector2.Lerp(p0, p1, .1f), p1, bow, .005f * size * fl, Alpha(Silver, fl), 5);
            }
        }

        void Rend(Vector2 at, Vector2 dir, float size, int claws) =>
            Beat("Yamaneko rend", 8, (r, u) => DrawRend(r, at, dir, size, u, claws, true));

        void GuardDeflect(Vector2 at, Vector2 dir, float size)
        {
            Vector2 d = Axis(dir), n = Across(d);
            Beat("Yamaneko guard", 7, (r, u) =>
            {
                float t = Out(u), left = 1f - u * u;
                Vector2 a = at - n * (.26f * size * left), b = at + n * (.26f * size * left);
                CurvedTaper(r, a, b, .055f * size, .022f * size * left, Alpha(Ink, left), 8);
                CurvedTaper(r, Vector2.Lerp(a, b, .12f), Vector2.Lerp(a, b, .88f), .050f * size, .010f * size * left, Alpha(Mid, left), 8);
                CurvedTaper(r, Vector2.Lerp(a, b, .18f), Vector2.Lerp(a, b, .82f), .058f * size, .005f * size * left, Alpha(Silver, left), 8);
                for (int k = 0; k < 3; k++)
                {
                    float rank = k - 1f;
                    for (int i = 0; i <= 8; i++)
                    {
                        float s = i / 8f;
                        float back = -.34f * size * (.28f + .72f * t) * s;
                        float outward = (rank * .062f + (rank >= 0f ? .14f : -.14f) * s * s) * size * (.5f + .6f * t);
                        _claw[i] = at + d * back + n * outward;
                    }
                    float w = .021f * size * left;
                    ClawBand(r, 9, w, Ink, 0f, 0f, 1f, left);
                    ClawBand(r, 9, w * .48f, Mid, .22f, .05f, .9f, left);
                    ClawBand(r, 9, w * .20f, Silver, .56f, 0f, .75f, left);
                }
            });
        }

        void ParryCross(Vector2 at, Vector2 toward, float size, bool perfect)
        {
            Vector2 d = Axis(toward), n = Across(d);
            Beat("Yamaneko parry", 8, (r, u) =>
            {
                DrawRend(r, at + d * (.05f * size), KMath.Rot(d, 40f), size * (perfect ? 1.06f : .88f), u, perfect ? 4 : 3, false);
                DrawRend(r, at + d * (.02f * size), KMath.Rot(d, -42f), size * (perfect ? .94f : .78f), u, 3, false);
                float fl = 1f - u * u;
                for (int s = -1; s <= 1; s += 2)
                {
                    for (int j = 0; j < 2; j++)
                    {
                        Vector2 way = KMath.Rot(d, s * (22f + j * 26f));
                        Vector2 p0 = at + way * ((.20f + .34f * Out(u)) * size);
                        Vector2 p1 = p0 + way * (.16f * size * fl);
                        CurvedTaper(r, p0, p1, .024f * size * s, .011f * size * fl, Alpha(Ink, fl), 5);
                        CurvedTaper(r, Vector2.Lerp(p0, p1, .1f), p1, .024f * size * s, .0045f * size * fl, Alpha(Silver, fl), 5);
                    }
                }
                if (u >= .40f) return;
                float lu = 1f - u / .40f;
                CurvedTaper(r, at - n * (.24f * size * lu), at + n * (.24f * size * lu), .018f * size, .024f * size * lu, Ink, 6);
                CurvedTaper(r, at - n * (.18f * size * lu), at + n * (.18f * size * lu), .018f * size, .009f * size * lu, EyeHi, 6);
            });
        }

        void KickCut(Vector2 at, Vector2 dir, float size)
        {
            Vector2 d = Axis(dir), n = Across(d);
            Beat("Yamaneko kick", 6, (r, u) =>
            {
                float l = 1f - u * u, t = Out(u);
                for (int k = 0; k < 2; k++)
                {
                    float s = k == 0 ? 1f : -1f;
                    Vector2 p0 = at - d * (.18f * size * (1f - t * .5f)) + n * (s * .034f * size);
                    Vector2 p1 = at + d * (.22f * size * (.5f + .5f * t)) + n * (s * .044f * size);
                    CurvedTaper(r, p0, p1, .032f * size * s, .016f * size * l, Alpha(Ink, l), 6);
                    CurvedTaper(r, Vector2.Lerp(p0, p1, .12f), p1, .035f * size * s, .005f * size * l, Alpha(Silver, l), 6);
                }
            });
        }

        void DashScrape(Vector2 at, float dir, float size)
        {
            Beat("Yamaneko dash", 6, (r, u) =>
            {
                float l = 1f - u * u, back = -dir;
                for (int k = 0; k < 3; k++)
                {
                    float rank = k - 1f;
                    Vector2 p0 = at + new Vector2(back * (.05f + .16f * Out(u)) * size, rank * .042f * size);
                    Vector2 p1 = p0 + new Vector2(back * (.26f * size * l), rank * .018f * size);
                    CurvedTaper(r, p0, p1, .018f * size * (rank == 0f ? 1f : rank), .014f * size * l, Alpha(Ink, l), 5);
                    CurvedTaper(r, Vector2.Lerp(p0, p1, .1f), Vector2.Lerp(p0, p1, .85f), .018f * size * (rank == 0f ? 1f : rank), .005f * size * l, Alpha(Silver, l), 5);
                }
            });
        }
    }
}
