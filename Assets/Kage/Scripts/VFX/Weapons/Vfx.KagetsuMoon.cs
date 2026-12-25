using System;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// What Kagetsu does to somebody: the wound and the ink it spills, the crescent that breaks on a guard, the moon held up in a parry, and the full
    /// moon behind the Iai Counter and the last blow of a finisher. All of it runs on real time, so it plays through the hit-stop.
    /// </summary>
    public partial class Vfx
    {
        // =====================================================================================
        //  RED INK
        // =====================================================================================
        struct KagetsuDrop
        {
            public KagetsuFlight way;
            public float born, size, lands, stays, rx;
            public Vector2 at;
            public bool dark;
        }

        /// <summary>
        /// A blow has landed at <paramref name="p"/> along <paramref name="d"/>: a thin moon opens across the wound, and red ink flies off it in a fan
        /// along the cut. The drops have weight: they fall, and the big ones stay on the deck for a moment and dry. <paramref name="wound"/> off: only the ink.
        /// <paramref name="body"/>: a fist or a boot; black ink, little red, and a bar of light for a wound.
        /// </summary>
        internal void KagetsuSplash(Vector2 p, Vector2 d, bool strong, float deck, float seed, bool wound = true, bool body = false)
        {
            d = d.sqrMagnitude > 1e-6f ? d.normalized : Vector2.right;
            float s = strong ? 1f : .62f, ang = Mathf.Atan2(d.y, d.x);
            int n = (strong ? 19 : 11) / (body ? 2 : 1);
            var drops = new KagetsuDrop[n];
            const float drag = 2.4f, fall = 15f, life = 1.5f;
            for (int i = 0; i < n; i++)
            {
                float q = (i + .5f) / n * 2f - 1f, a = ang + q * (strong ? .6f : .46f) * (body ? 1.5f : 1f) + .16f * (KagetsuRand(seed + i) - .5f), mid = 1f - Mathf.Abs(q);
                float speed = (2f + 5.4f * (.35f + .65f * mid) * KagetsuRand(seed + i * 1.9f) + 1.2f * mid) * (strong ? 1.1f : .82f), z = KagetsuRand(seed + i * 4.1f);
                float rise = Mathf.Sin(a) * speed + .9f;
                if (rise > 1.4f) rise = 1.4f + (rise - 1.4f) * (.2f + .4f * KagetsuRand(seed + i * 5.3f));      // heavy: little of it goes up far
                var v = new Vector2(Mathf.Cos(a) * speed, rise);
                ref var drop = ref drops[i];
                drop.way = new KagetsuFlight(p, v, drag, fall);
                drop.size = (.011f + .022f * z * z * z + .006f * z) * (strong ? 1.25f : 1f) * (body ? .8f : 1f);
                drop.born = KagetsuRand(seed + i * 2.9f) * .035f;
                drop.dark = body ? i % 3 != 0 : i % 5 == 3;
                drop.lands = float.MaxValue;
                for (float t = 0f; t < 1.2f; t += 1f / 120f)
                {
                    Vector2 at = drop.way.At(t);
                    if (at.y > deck + .02f || t <= 0f) continue;
                    (drop.lands, drop.at) = (t, at);
                    break;
                }
                drop.stays = drop.size > .014f ? .5f + .5f * KagetsuRand(seed + i * 7f) : 0f;
                drop.rx = drop.size * (2.4f + 1.4f * KagetsuRand(i));
            }
            KagetsuBoth("KagetsuInk", KagetsuFront, life, true, (ink, hot, u) =>
            {
                float t = u * life, f = t * 60f;
                if (ink != null)
                    for (int pass = 0; pass < 2; pass++)
                    {
                        // on the deck first, then in the air
                        for (int i = 0; i < drops.Length; i++)
                        {
                            ref var drop = ref drops[i];
                            float lain = t - drop.born - drop.lands;
                            if (lain < 0f || lain >= drop.stays + .25f || drop.stays <= 0f) continue;
                            float wet = 1f - KagetsuRamp(drop.stays, drop.stays + .25f, lain), rx = drop.rx * KMath.Apply(Ease.OutExpo, lain / .09f) * (.35f + .65f * wet), ry = drop.size * .5f * wet;
                            Vector2 at = new(drop.at.x, deck + .012f), half = new(rx + (pass == 0 ? .012f : 0f), 0f);
                            KagetsuLeaf(ink, at - half, at + half, ry + (pass == 0 ? .008f : 0f), pass == 0 ? KagetsuBlack : drop.dark ? KagetsuWine : KagetsuDeep);
                        }
                        for (int i = 0; i < drops.Length; i++)
                        {
                            ref var drop = ref drops[i];
                            float on = t - drop.born;
                            if (on < 0f || on >= drop.lands || on > .8f) continue;
                            float lag = .066f * (1f - .4f * Mathf.Clamp01(on / .3f));       // a streak as it leaves, a bead as it falls
                            KagetsuBead(ink, drop.way, on, lag, drop.size, pass == 0 ? KagetsuBlack : drop.dark ? KagetsuWine : KagetsuRed, pass == 0 ? .006f : 0f);
                        }
                    }
                if (body)
                {
                    // no cut: a short bar of light across the blow. The dark moon is its stroke
                    if (f >= 5f) return;
                    Vector2 n = new Vector2(-d.y, d.x) * (.24f * s * (f < 1f ? .7f : 1f)), q = p + d * (.02f * f);
                    float bar = .036f * s * (1f - f / 5f);
                    KagetsuLeaf(ink, q - n, q + n, bar + .011f, KagetsuBlack);
                    KagetsuLeaf(ink, q - n, q + n, bar, KagetsuHot);
                    KagetsuLeaf(hot, q - n, q + n, bar, KagetsuHot.WithA(.8f * KagetsuGlow));
                    return;
                }
                if (!wound || f >= 13f) return;
                float open = f < 1f ? .6f : f < 2f ? 1f : f < 3f ? 1.06f : 1.1f, len = .62f * s * open, w = .085f * s * Mathf.Pow(1f - f / 13f, 1.2f), bend = .1f * s * (d.x < 0f ? -1f : 1f);
                Vector2 a = p - d * len, b = p + d * (len * 1.15f);
                KagetsuBow(ink, a, b, w * 1.35f + .012f, bend, KagetsuBlack);
                KagetsuBow(ink, a, b, w * 1.05f, bend, KagetsuRed);
                if (f >= 6f) return;
                float h = w * (f < 2f ? .8f : .45f) * (f < 3f ? 1f : (6f - f) / 3f);
                KagetsuBow(ink, a, b, h, bend, KagetsuHot);
                KagetsuBow(hot, a, b, h, bend, KagetsuHot.WithA(.95f * KagetsuGlow));
            });
        }

        /// <summary>Scratches of light off steel: short and straight, each out in a tenth of a second or two.</summary>
        static void KagetsuScratches(Ribbon ink, Ribbon hot, Vector2 p, float ang, float spread, int n, float t, float speed, float seed)
        {
            for (int i = 0; i < n; i++)
            {
                float life = (6f + 7f * KagetsuRand(seed + i * 2.1f)) / 60f;
                if (t >= life) continue;
                float a = ang + (KagetsuRand(seed + i) * 2f - 1f) * spread, v = speed * (.5f + .8f * KagetsuRand(seed + i * 3.7f)), u = t / life, w = .012f * (1f - .6f * u);
                var way = new KagetsuFlight(p, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * v, 5f, 9f);
                Vector2 head = way.At(t + .012f), tail = way.At(t - .028f);
                var c = i % 3 == 0 ? KagetsuRed : KagetsuHot;
                KagetsuLeaf(ink, tail, head, w + .006f, KagetsuBlack, .7f, 6);
                KagetsuLeaf(ink, tail, head, w, c, .7f, 6);
                KagetsuLeaf(hot, tail, head, w, c.WithA((1f - u) * .8f * KagetsuGlow), .7f, 6);
            }
        }

        // =====================================================================================
        //  A GUARD AND A PARRY
        // =====================================================================================
        /// <summary>The crescent breaks on a guard: three pieces of it turn away from it, with scratches of light. No ink is spilt.</summary>
        internal void KagetsuGuarded(Vector2 p, Vector2 d, bool strong, float seed)
        {
            d = d.sqrMagnitude > 1e-6f ? d.normalized : Vector2.right;
            float s = strong ? 1f : .72f, back = Mathf.Atan2(-d.y, -d.x);
            const float life = .25f;
            KagetsuBoth("KagetsuGuarded", KagetsuFront, life, true, (ink, hot, u) =>
            {
                float t = u * life, f = t * 60f;
                if (f < 4f)
                {
                    float open = f < 1f ? .7f : f < 2f ? 1f : f < 3f ? .9f : .5f, w = .04f * s * (f < 2f ? 1f : f < 3f ? .7f : .35f);
                    Vector2 n = new Vector2(-d.y, d.x) * (.3f * s * open);
                    KagetsuLeaf(ink, p - n * 1.05f, p + n * 1.05f, w + .012f, KagetsuBlack);
                    KagetsuLeaf(ink, p - n, p + n, w, KagetsuHot);
                    KagetsuLeaf(hot, p - n, p + n, w, KagetsuHot.WithA(.9f * KagetsuGlow));
                }
                for (int i = 0; i < 3; i++)
                {
                    float a = back + (i - 1) * .72f + (KagetsuRand(seed + i) - .5f) * .2f, v = (2.6f + 1.6f * KagetsuRand(seed + i * 5f)) * s;
                    Vector2 on = new(Mathf.Cos(a), Mathf.Sin(a)), at = p + on * (.1f + v * (1f - Mathf.Exp(-7f * t)) / 7f) + Vector2.down * (2.2f * t * t);
                    float r = (.36f + .1f * KagetsuRand(seed + i * 2f)) * s, turn = a + (i - 1) * 1.6f * KMath.Apply(Ease.OutCubic, u);
                    KagetsuArc(ink, hot, at - new Vector2(Mathf.Cos(turn), Mathf.Sin(turn)) * r, r, turn, (i == 1 ? .66f : .52f) * (1f - .25f * u), .105f * s * (1f - .5f * u),
                        KagetsuRamp(.3f, 1f, u), seed + i * 11f, 1.2f - 2f * u);
                }
                KagetsuScratches(ink, hot, p, back, .95f, strong ? 12 : 8, t, strong ? 5.5f : 4.2f, seed + 3f);
            });
        }

        /// <summary>
        /// He turned a blow aside: a moon opens from the clash toward whoever struck, crossed by a line of light along his blade
        /// (<paramref name="blade"/>). A perfect one brings the dark horn on the other side too, behind him (<paramref name="under"/> is its draw order); the
        /// two turn round each other and never meet.
        /// </summary>
        internal void KagetsuParry(Vector2 p, Vector2 toward, Vector2 blade, bool perfect, int under, float seed)
        {
            toward = toward.sqrMagnitude > 1e-6f ? toward.normalized : Vector2.right;
            blade = blade.sqrMagnitude > 1e-6f ? blade.normalized : Vector2.up;
            float ang = Mathf.Atan2(toward.y, toward.x), size = perfect ? .6f : .46f, moon = perfect ? .4f : 17f / 60f, turn = toward.x < 0f ? -.5f : .5f, life = perfect ? .95f : .3f;
            if (perfect)
                KagetsuBoth("KagetsuParryHorn", under, moon, true, (ink, hot, v) =>
                {
                    float open = KMath.Apply(Ease.OutExpo, (v * moon * 60f + 1f) / 5f), belly = .1f * (.55f + .45f * open) * (1f - .55f * KagetsuRamp(.35f, 1f, v));
                    KagetsuArc(ink, hot, p - toward * .16f, size * .98f * (.72f + .28f * open + .12f * v), ang + Mathf.PI + turn * KMath.Apply(Ease.OutCubic, v), 1.15f * open,
                        belly, KagetsuRamp(.2f, .9f, v), seed + 40f, 1.1f - 1.6f * v, true);
                });
            KagetsuBoth("KagetsuParry", KagetsuFront, life, true, (ink, hot, u) =>
            {
                float t = u * life, f = t * 60f;
                if (t < moon)
                {
                    float v = t / moon, open = KMath.Apply(Ease.OutExpo, (f + 1f) / 5f), half = (perfect ? 1.25f : 1.1f) * open, e = turn * KMath.Apply(Ease.OutCubic, v);
                    float belly = (perfect ? .19f : .15f) * (.55f + .45f * open) * (1f - .55f * KagetsuRamp(.35f, 1f, v)), r = size * (.72f + .28f * open + .12f * v);
                    Vector2 c = p - toward * .16f;
                    KagetsuArc(ink, hot, c, r, ang + (perfect ? e : 0f), half, belly, KagetsuRamp(.3f, 1f, v), seed, 1.3f - 1.3f * v);
                }
                if (f < 6f)
                {
                    float l = (perfect ? .72f : .52f) * (f < 1f ? .6f : f < 5f ? 1.03f : .9f), w = .04f * Mathf.Clamp01(1.25f - .2f * f);
                    KagetsuLeaf(ink, p - blade * l, p + blade * l, w + .012f, KagetsuBlack);
                    KagetsuLeaf(ink, p - blade * l, p + blade * l, w, KagetsuHot);
                    KagetsuLeaf(hot, p - blade * l, p + blade * l, w, KagetsuHot.WithA(.9f * KagetsuGlow));
                }
                KagetsuScratches(ink, hot, p, ang + (toward.x < 0f ? -.45f : .45f), .8f, perfect ? 16 : 9, t, perfect ? 6.5f : 5f, seed + 5f);
                if (!perfect) return;
                for (int i = 0; i < 12; i++)
                {
                    float on = t - (2f + i * 1.1f) / 60f, long_ = (22f + 16f * KagetsuRand(seed + i)) / 60f, a = ang - 1.3f + 2.6f * KagetsuRand(seed + i * 1.3f);
                    if (on < 0f) continue;
                    Vector2 d = new(Mathf.Cos(a), Mathf.Sin(a));
                    KagetsuEmber(ink, hot, new KagetsuFlight(p + d * size, new Vector2(-d.y, d.x) * 1.3f, 5f, .62f, .05f, i * 6f), on, on / long_, .9f + .5f * KagetsuRand(seed + i * 2f));
                }
            });
        }

        // =====================================================================================
        //  THE FULL MOON
        // =====================================================================================
        // Where the strokes of paint in each half lie, from the cut to the rim: no two of a width.
        static readonly float[] KagetsuLanes = { 0f, .07f, .21f, .29f, .47f, .56f, .78f, 1f };

        /// <summary>
        /// The moon behind a cut that has landed, behind both fighters: whole for two frames, then the line of the blade crosses it, and it comes apart along
        /// that line. The halves slip past each other, and their paint lets go in strokes that run the way of the cut. Gone within half a second.
        /// </summary>
        /// <param name="angle">The way of the cut, degrees in the world.</param>
        /// <param name="behind">The draw order of the moon, under both fighters; <paramref name="over"/> that of the line, over the foe and under him.</param>
        /// <param name="waxing">Half a moon only, the upper one: the Kage Counter's.</param>
        /// <param name="dark">The moon's dark face with a red rim: the last blow of a finisher of his body.</param>
        internal void KagetsuMoon(Vector2 c, float r, float angle, Vector2 through, float deck, int behind, int over, float seed, bool waxing = false, bool dark = false)
        {
            const float life = 26f / 60f;
            // upright and never mirrored, whichever way he cut: the lower half is the one that falls
            float axis = Mathf.Repeat(angle + 90f, 180f) - 90f, way = Mathf.Cos(angle * Mathf.Deg2Rad) < 0f ? -1f : 1f;
            KagetsuBoth("KagetsuMoon", behind, life, true, (ink, hot, u) => KagetsuDisc(ink, hot, c, r, axis, way, u * 26f, deck, seed, waxing, dark));
            if (dark) return;                       // no blade has crossed it
            KagetsuBoth("KagetsuMoonLine", over, 9f / 60f, true, (ink, hot, u) =>
            {
                float f = u * 9f;
                if (f < 1f) return;
                Vector2 d = KMath.Dir(angle);
                float gone = KagetsuRamp(4f, 9f, f) * .9f, w = .034f * Mathf.Min(1.4f, r / 1.2f) * (1f - .6f * gone);
                Vector2 a = through - d * (r * (1.42f - 2.7f * gone)), b = through + d * (r * (-1.42f + 2.95f * (f < 2f ? .55f : 1f)));
                a.y = Mathf.Max(a.y, deck); b.y = Mathf.Max(b.y, deck);
                KagetsuLeaf(ink, a, b, w + .014f, KagetsuBlack, .6f, 20);
                KagetsuLeaf(ink, a, b, w, KagetsuHot, .6f, 20);
                KagetsuLeaf(hot, a, b, w * .8f, KagetsuHot.WithA(.85f * KagetsuGlow), .6f, 20);
            });
        }

        static float KagetsuNoise(float x, float seed)
        {
            float i = Mathf.Floor(x);
            return Mathf.Lerp(KagetsuRand(seed + i), KagetsuRand(seed + i + 1f), KMath.Smooth01(x - i));
        }

        static void KagetsuDisc(Ribbon ink, Ribbon hot, Vector2 c, float r, float axis, float way, float f, float deck, float seed, bool upperOnly, bool dark)
        {
            if (f < 1f) r *= .95f;
            float t = Mathf.Clamp01((f - 3f) / 23f), slide = KMath.Apply(Ease.OutCubic, t * 1.5f) * .3f, gap = KMath.Apply(Ease.OutCubic, t * 1.8f) * .05f;
            bool whole = f < 2f;
            Vector2 ax = KMath.Dir(axis), up = new(-ax.y, ax.x);
            Color face = dark ? KagetsuBlack : GameFeel.reduceFlash ? KagetsuDeep : KagetsuRed, limb = dark ? KagetsuRed : GameFeel.reduceFlash ? KagetsuWine : KagetsuDeep;
            const int seg = 34;
            for (int side = 1; side >= (upperOnly ? 1 : -1); side -= 2)
            {
                float lean = -.12f * side * way * KMath.Apply(Ease.OutCubic, t) * Mathf.Rad2Deg, fall = (side > 0 ? .04f : -.22f) * t * t;
                Vector2 o = c + (ax * (slide * side * way) + up * (gap * side) + Vector2.up * fall) * r;
                Vector2 ex = KMath.Rot(ax, lean), ey = new Vector2(-ex.y, ex.x) * side;
                float run = side * way;                 // each half runs out of paint from the end it leaves behind
                Vector2 At(float x, float y)
                {
                    Vector2 p = o + (ex * (x * run) + ey * y) * r;
                    return new Vector2(p.x, Mathf.Max(p.y, deck));
                }
                if (ink != null)
                    for (int pass = 0; pass < 3; pass++)
                        for (int j = 0; j < KagetsuLanes.Length - 1; j++)
                        {
                            float y0 = KagetsuLanes[j], y1 = KagetsuLanes[j + 1], h = KagetsuRand(seed + j * 2.7f + (side + 1) * 5f), go = Mathf.Clamp01((t - .12f - .16f * h) / (.66f + .1f * h));
                            if (go >= .99f) continue;
                            bool last = j == KagetsuLanes.Length - 2, apart = go > 0f;
                            float wide = Mathf.Sqrt(Mathf.Max(0f, 1f - y0 * y0)), from = (-1f + 1.8f * Mathf.Pow(go, 1.2f)) * wide, to = (1f - .1f * go) * wide;
                            ink.Break();
                            for (int i = 0; i <= seg; i++)
                            {
                                float x = Mathf.Lerp(from, to, .5f - .5f * Mathf.Cos(Mathf.PI * i / seg)), top = Mathf.Sqrt(Mathf.Max(0f, 1f - x * x));
                                float lo = y0, hi = Mathf.Max(y0, Mathf.Min(y1, top)), m = lo + (hi - lo) * (last ? .8f : .5f);
                                float q = apart ? (1f - .7f * go) * KagetsuRamp(from - .001f, from + .7f * wide, x) * (1f - .5f * go * KagetsuRamp(to - .35f * wide, to, x)) : 1f;
                                (lo, hi) = (m + (lo - m) * q, m + (hi - m) * q);
                                float wx = x * run;     // along the cut in the world's sense: the ink is thick on the side away from the light
                                if (pass == 0)
                                {
                                    bool edge = last || top <= y1 + 1e-4f;
                                    float e = .012f / r, rim = edge ? .018f + .05f * Mathf.Clamp01(.5f - wx * .45f - side * .35f) + .022f * KagetsuNoise(6f * Mathf.Atan2(top * side, wx) + 40f, seed) : 0f;
                                    hi += rim * q + (apart ? e : 0f);
                                    if (apart || (j == 0 && !whole)) lo -= e;
                                    float k = 1f + rim * .9f;
                                    ink.Add(At(x * k, hi), At(x * k, lo), KagetsuBlack, KagetsuBlack);
                                }
                                else if (pass == 1) ink.Add(At(x, hi + (!apart && !last ? .004f : 0f)), At(x, lo), face, face);
                                else
                                {
                                    float lx = wx - .15f, shade = Mathf.Max(lo, Mathf.Sqrt(Mathf.Max(0f, .95f - lx * lx)) + (side > 0 ? .07f : -.11f));
                                    ink.Add(At(x, hi), At(x, Mathf.Min(shade, hi)), limb, limb);
                                }
                            }
                            ink.Break();
                        }
                // the lip of the cut is hot while it is fresh
                float lip = f < 2f || dark ? 0f : Mathf.Clamp01(1f - (f - 3f) / 10f);
                if (lip <= 0f) continue;
                KagetsuLeaf(ink, At(-.98f, 0f), At(.98f, 0f), .026f * lip, KagetsuHot, .5f, 20);
                KagetsuLeaf(hot, At(-.98f, 0f), At(.98f, 0f), .026f * lip, KagetsuHot.WithA(.6f * lip * KagetsuGlow), .5f, 20);
            }
        }
    }
}
