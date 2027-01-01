using UnityEngine;

namespace Kage
{
    public sealed partial class YamanekoFx
    {
        static readonly Color Ink = KMath.Hex("#160A22"), Mid = KMath.Hex("#5A1F96"),
            Silver = KMath.Hex("#E6ECF8"), EyeGold = KMath.Hex("#F2B830"), EyeHi = KMath.Hex("#FFF2AD");

        static readonly Color Violet = KMath.Hex("#9A3CF0"), Core = KMath.Hex("#F4E8FF");
        static float Hot => GameFeel.reduceFlash ? .5f : 1f;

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

        /// <summary>Where his shoulders were for each sample of <see cref="Vfx.RareWeaponFx.path"/>, newest first.</summary>
        readonly Vector2[] _pivot = new Vector2[8];
        int _pivots, _seen;
        /// <summary>Metres round his eyes a stroke keeps out of.</summary>
        const float FaceRoom = .3f;
        MoveDef _of;

        void NotePivot(MoveDef move, int frame)
        {
            if (move != _of || frame < _seen) (_of, _pivots) = (move, 0);
            if (_pivots == 0 || frame != _seen)
            {
                _pivots = Mathf.Min(_pivot.Length, _pivots + 1);
                for (int i = _pivots - 1; i > 0; i--) _pivot[i] = _pivot[i - 1];
                _seen = frame;
            }
            _pivot[0] = Kage.SeenHips + Vector2.up * .44f;
        }

        Vector2 End(int i, int limb) => limb == 0 ? path[i].tip : limb == 1 ? path[i].lead : path[i].contact;

        /// <summary>
        /// The way a glove's points (0 the right, 1 the left) or a boot (2) have come since frame <paramref name="from"/>, into <see cref="Vfx.RareWeaponFx.arc"/>, newest first. Between two
        /// pictures it swings round his shoulders and not straight across: a rake from behind him goes over his head and never through his face. No longer than
        /// <paramref name="longest"/> metres: a somersault is no stroke.
        /// </summary>
        int Round(int from, int limb, float longest)
        {
            float far = 0f;
            Vector2 face = At(global::Kage.CombatLab.SpritePoint.Eyes, Kage.SeenHips + Vector2.up * .75f);
            bool clear = true;
            int n = 0, have = Mathf.Min(count, _pivots);
            for (int i = 0; i < have && path[i].frame >= from && far < longest && clear; i++)
            {
                Vector2 p = End(i, limb);
                if (i == 0) { arc[n++] = p; continue; }
                Vector2 q = End(i - 1, limb);
                if ((p - q).sqrMagnitude < .0003f) continue;
                Vector2 a = q - _pivot[i - 1], b = p - _pivot[i];
                float start = KMath.Ang(a), turn = Mathf.DeltaAngle(start, KMath.Ang(b));
                int steps = Mathf.Clamp(Mathf.CeilToInt(Mathf.Abs(turn) / 12f), 3, 14);
                for (int k = 1; k <= steps && n < arc.Length && far < longest && clear; k++)
                {
                    float u = k / (float)steps;
                    arc[n] = Vector2.Lerp(_pivot[i - 1], _pivot[i], u) + KMath.Dir(start + turn * u) * Mathf.Lerp(a.magnitude, b.magnitude, u);
                    far += (arc[n] - arc[n - 1]).magnitude;
                    n++;
                    clear = n < 4 || (arc[n - 1] - face).sqrMagnitude > FaceRoom * FaceRoom;       // the rest of it would be over his face
                }
            }
            for (int pass = 0; pass < 3; pass++)
            {
                Vector2 before = arc[0];
                for (int i = 1; i < n - 1; i++)
                {
                    Vector2 here = arc[i];
                    arc[i] = (before + 2f * here + arc[i + 1]) / 4f;
                    before = here;
                }
            }
            return n;
        }

        /// <summary>
        /// The three claws of a glove along the way their points have come since frame <paramref name="from"/>: each a dark stroke with a violet face and one hot line on its leading side,
        /// full at the points and thin where it began.
        /// </summary>
        void Claws(Ribbon r, bool lead, int from, float strength, float life, float flip)
        {
            int n = Round(from, lead ? 1 : 0, 1.55f * strength);
            if (n < 4)
            {
                // nothing swept yet: a short pull behind the points, so that the first live frame is never bare
                Vector2 g = lead ? path[0].leadGrip : path[0].grip, t = lead ? path[0].lead : path[0].tip;
                Vector2 d = Axis(t - g), side = Across(d);
                n = 6;
                for (int i = 0; i < n; i++)
                {
                    float u = i / (n - 1f);
                    arc[i] = t - d * (u * .3f * strength) + side * (Mathf.Sin(u * Mathf.PI) * .035f * flip);
                }
            }
            float spread = .078f * strength, width = .054f * strength * (.35f + .65f * life);
            // it closes from the end where it began
            float tail = Mathf.Lerp(.3f, 1f, life);
            for (int k = -1; k <= 1; k++)
            {
                for (int i = 0; i < n; i++)
                {
                    float t = i / (n - 1f);
                    Vector2 along = Axis(arc[Mathf.Max(0, i - 1)] - arc[Mathf.Min(n - 1, i + 1)]);
                    _claw[i] = arc[i] + Across(along) * (k * spread * (1.15f - .5f * t)) + along * ((k == 0 ? .05f : 0f) * strength * (1f - t));
                }
                float w = width * (k == 0 ? 1.1f : .86f), end = tail * (k == 0 ? 1f : .88f);
                ClawBand(r, n, w, Ink, 0f, 0f, end, life);
                ClawBand(r, n, w * .62f, Violet, .16f * flip, .01f, end * .86f, life);
                ClawBand(r, n, w * .22f, Core, .7f * flip, 0f, end * .66f, life * Hot);
            }
        }

        /// <summary>One broad stroke behind a boot: as dark and as short as the claws', and no claws in it.</summary>
        void BootStroke(Ribbon r, int from, float strength, float life)
        {
            int n = Round(from, 2, 1.5f * strength);
            if (n < 4) return;
            for (int i = 0; i < n; i++) _claw[i] = arc[i];
            float w = .085f * strength * (.35f + .65f * life), tail = Mathf.Lerp(.3f, 1f, life);
            ClawBand(r, n, w, Ink, 0f, 0f, tail, life * .92f);
            ClawBand(r, n, w * .5f, Violet, .3f, .01f, tail * .84f, life);
            ClawBand(r, n, w * .14f, Core, 1.6f, 0f, tail * .6f, life * Hot);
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
                CurvedTaper(r, Vector2.Lerp(a, b, .12f), Vector2.Lerp(a, b, .9f), .024f * s, .007f * life, Alpha(Core, life * Hot), 6);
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
            float spread = .08f * size;
            float length = (claws == 3 ? .86f : 1.02f) * size;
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
                float w = .05f * size * (1.08f - .08f * Mathf.Abs(rank)) * (1f - .32f * u);
                ClawBand(r, segs + 1, w, Ink, 0f, headCut, tailCut, fade);
                ClawBand(r, segs + 1, w * .6f, Violet, .16f, headCut + .01f, tailCut, fade);
                ClawBand(r, segs + 1, w * .24f, Core, .5f, headCut, Mathf.Min(tailCut, headCut + (tailCut - headCut) * .76f), fade * Hot);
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
                CurvedTaper(r, at - n * (.18f * size * lu), at + n * (.18f * size * lu), .018f * size, .009f * size * lu, Alpha(EyeHi, Hot), 6);
            });
        }

        /// <summary>A boot meets him: one wedge the way it went and a short bar across it, where claws leave cuts.</summary>
        void KickBurst(Vector2 at, Vector2 dir, float size)
        {
            Vector2 d = Axis(dir), n = Across(d);
            Beat("Yamaneko kick", 7, (r, u) =>
            {
                float l = 1f - u * u, t = Out(u);
                Vector2 a = at - d * (.16f * size * (1f - t)), b = at + d * (.52f * size * (.4f + .6f * t));
                CurvedTaper(r, a, b, .02f * size, .07f * size * l, Alpha(Ink, l), 8);
                CurvedTaper(r, a, Vector2.Lerp(a, b, .9f), .02f * size, .036f * size * l, Alpha(Violet, l), 8);
                CurvedTaper(r, a, Vector2.Lerp(a, b, .7f), .02f * size, .012f * size * l, Alpha(Core, l * Hot), 8);
                float wide = .27f * size * (.5f + .5f * t);
                CurvedTaper(r, at - n * wide, at + n * wide, -.07f * size, .026f * size * l, Alpha(Ink, l), 8);
                CurvedTaper(r, at - n * (wide * .86f), at + n * (wide * .86f), -.07f * size, .008f * size * l, Alpha(Core, l * Hot), 8);
            });
        }

        /// <summary>The hooks have him by the legs: three lines that close on the hand that pulls.</summary>
        void DragLines(Vector2 at, Vector2 dir)
        {
            Vector2 d = Axis(dir), n = Across(d);
            Beat("Yamaneko drag", 8, (r, u) =>
            {
                float l = 1f - u * u, t = Out(u);
                for (int k = -1; k <= 1; k++)
                {
                    Vector2 far = at - d * (.3f * (1f - t)) + n * (k * .1f), near = at + d * (.2f + .36f * t) + n * (k * .03f);
                    CurvedTaper(r, far, near, k * .03f, .024f * l, Alpha(Ink, l), 6);
                    CurvedTaper(r, far, Vector2.Lerp(far, near, .9f), k * .03f, .013f * l, Alpha(Violet, l), 6);
                    CurvedTaper(r, far, Vector2.Lerp(far, near, .8f), k * .03f, .004f * l, Alpha(Core, l * Hot), 6);
                }
            });
        }

        /// <summary>He met the wall: a flat ring against it and five cracks out of the middle.</summary>
        void WallBurst(Vector2 at, Vector2 off)
        {
            Vector2 d = Axis(off), n = Across(d);
            Beat("Yamaneko wall", 8, (r, u) =>
            {
                float l = 1f - u * u, t = Out(u), wide = .2f + .5f * t;
                CurvedTaper(r, at - n * wide, at + n * wide, .1f, .05f * l, Alpha(Ink, l), 10);
                CurvedTaper(r, at - n * (wide * .9f), at + n * (wide * .9f), .1f, .016f * l, Alpha(Core, l * Hot), 10);
                for (int k = -2; k <= 2; k++)
                {
                    Vector2 way = KMath.Rot(d, k * 34f);
                    Vector2 a = at + way * (.1f + .2f * t), b = a + way * (.3f * l * (k % 2 == 0 ? 1f : .7f));
                    CurvedTaper(r, a, b, .015f * k, .02f * l, Alpha(Ink, l), 5);
                    CurvedTaper(r, a, Vector2.Lerp(a, b, .85f), .015f * k, .008f * l, Alpha(Violet, l), 5);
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
