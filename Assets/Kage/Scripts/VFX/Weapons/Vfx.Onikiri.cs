using UnityEngine;

namespace Kage
{
    /// <summary>
    /// What Onikiri's effects are built from (docs/weapon-vfx/onikiri.md): blocks, never lines. Three flat values in hard edges, a molten core in a red
    /// body in a char outline, and everything weighs something: it is torn off, it falls, it goes from white to crimson to charcoal. Iron on iron is a
    /// fat star, iron in flesh a block chopped in two, and the deck answers every heavy blow.
    /// </summary>
    public partial class Vfx
    {
        static readonly Color OnikiriHot = KMath.Hex("#fff0da"), OnikiriCore = KMath.Hex("#ffd2a0"), OnikiriBody = KMath.Hex("#ff3a1c"), OnikiriDeep = KMath.Hex("#a3160a"),
            OnikiriChar = KMath.Hex("#2a0500"), OnikiriCoal = KMath.Hex("#160a08"), OnikiriIron = KMath.Hex("#7d6a66"), OnikiriPlank = KMath.Hex("#4a2a22"),
            OnikiriWood = KMath.Hex("#8a4a2c"), OnikiriDust = KMath.Hex("#8b7470"), OnikiriDustDeep = KMath.Hex("#5c4a49"), OnikiriDustRim = KMath.Hex("#241618");

        /// <summary>In the deck: under both fighters, over the stage.</summary>
        const int OnikiriUnder = 780;
        /// <summary>Seconds in which what a broken-off move has in the air is gone.</summary>
        const float OnikiriGone = 8f / 60f;
        static readonly Vector2[] OnikiriP = new Vector2[24];

        /// <summary>One move of his. Broken off by a foe, all it has in the air goes with it.</summary>
        internal sealed class OnikiriBout { public bool cut; }

        // =========================================================================================== the parts

        /// <summary>Molten to charcoal: 1 white, .85 the core, .6 the body, .3 crimson, 0 coal. With flashes reduced nothing gets hotter than the body's own light.</summary>
        static Color OnikiriCool(float h)
        {
            h = Mathf.Clamp(h, 0f, GameFeel.reduceFlash ? .68f : 1f);
            if (h > .85f) return Color.Lerp(OnikiriCore, OnikiriHot, (h - .85f) / .15f);
            if (h > .6f) return Color.Lerp(OnikiriBody, OnikiriCore, (h - .6f) / .25f);
            return h > .3f ? Color.Lerp(OnikiriDeep, OnikiriBody, (h - .3f) / .3f) : Color.Lerp(OnikiriCoal, OnikiriDeep, h / .3f);
        }

        static float OnikiriOut(float t) => KMath.Apply(Ease.OutExpo, t);

        /// <summary>1 while the move that threw it goes on, then down to 0 in 8 frames once it was broken off. <paramref name="at"/> keeps when that was.</summary>
        static float OnikiriLeft(OnikiriBout bout, ref float at, float t)
        {
            if (bout == null || !bout.cut) return 1f;
            if (at < 0f) at = t;
            return Mathf.Clamp01(1f - (t - at) / OnikiriGone);
        }

        /// <summary>The first <paramref name="n"/> points of the scratch list as one flat piece round <paramref name="c"/>, every corner pushed <paramref name="edge"/> metres outwards.</summary>
        static void OnikiriFill(Ribbon rib, int n, Vector2 c, Color col, float edge = 0f)
        {
            if (col.a <= .004f) return;
            Vector2 last = OnikiriP[n - 1];
            if (edge > 0f) last += (last - c).normalized * edge;
            for (int i = 0; i < n; i++)
            {
                Vector2 p = OnikiriP[i];
                if (edge > 0f) p += (p - c).normalized * edge;
                rib.AddTriangle(c, last, p, col, col, col);
                last = p;
            }
        }

        static void OnikiriTri(Ribbon rib, Vector2 a, Vector2 b, Vector2 c, Color col) => rib.AddTriangle(a, b, c, col, col, col);

        /// <summary>A crooked crack from <paramref name="a"/> along <paramref name="d"/>, widest at its root, open as far as <paramref name="grow"/>.</summary>
        static void OnikiriJag(Ribbon rib, Vector2 a, Vector2 d, float length, float half, float grow, float seed, Color col, float edge)
        {
            const int Seg = 6;
            Vector2 n = new(-d.y, d.x);
            int m = Mathf.Max(1, Mathf.CeilToInt(Seg * grow));
            rib.Break();
            for (int i = 0; i <= m; i++)
            {
                float t = Mathf.Min(grow, i / (float)Seg), off = i == 0 ? 0f : (Hash(i, seed) - .5f) * .27f * length * (i % 2 == 1 ? 1f : -.8f);
                Vector2 p = a + d * (length * t) + n * off;
                float w = half * (1f - t / Mathf.Max(.001f, grow)) * (.75f + .6f * Hash(i + 20, seed)) + edge * (i < m ? 1f : .3f);
                rib.Add(p + n * w, p - n * w, col, col);
            }
            rib.Break();
        }

        // =========================================================================================== the deck

        /// <summary>
        /// Molten cracks: the deck's edge torn open to both sides of <paramref name="at"/>, deepest under the blow, with crooked roots running down into it. Open in five frames, then
        /// white to crimson to charcoal, and the wound closes. <paramref name="planks"/> metres of deck boards stand up on edge beside it. It runs in real time, so the deck
        /// goes on splitting while a blow's hit-stop holds the fighters.
        /// </summary>
        public void OnikiriCracks(Vector2 at, float reach, float depth, float life, float facing, float planks = 0f, float delay = 0f, bool real = true)
        {
            float seed = Random.value * 40f, whole = delay + life;
            Dyn("OnikiriCracks", MeshKit.Alpha, OnikiriUnder, whole, real, (rib, u) =>
            {
                float t = u * whole - delay;
                if (t < 0f) return;
                OnikiriWound(rib, at, t, reach, depth, life, facing, seed);
                if (planks > 0f) OnikiriPlanks(rib, at, t, .6f * life, seed + .3f, planks);
            });
            // the light in it: low on the boards, gone while the crack is still red
            float shine = delay + life * .42f;
            Dyn("OnikiriCracksGlow", AddHDR(1.5f), OnikiriUnder + 2, shine, real, (rib, u) =>
            {
                float t = u * shine - delay;
                if (t < 0f) return;
                float k = t / (life * .42f), a = (GameFeel.reduceFlash ? .12f : .30f) * (1f - k) * (1f - k);
                rib.AddSoftBlob(at + new Vector2(.14f * facing * reach, .02f), reach * (.5f + .5f * OnikiriOut(t / .09f)), .10f + .16f * depth, OnikiriBody.WithA(a), .1f, 20);
            });
        }

        static void OnikiriWound(Ribbon rib, Vector2 at, float t, float reach, float depth, float life, float facing, float seed)
        {
            float k = t / life;
            if (k >= 1f) return;
            float grow = OnikiriOut(t / .09f), shut = 1f - Ramp(.55f, 1f, k), heat = 1f - Ramp(.02f, .62f, k), fade = 1f - Ramp(.85f, 1f, k);
            int roots = 2 + (int)(depth * 7f);
            for (int pass = 0; pass < 3; pass++)
            {
                for (int side = -1; side <= 1 && !(pass == 2 && heat < .35f); side += 2)
                {
                    float far = reach * (side > 0 ? 1f : .72f) * grow;
                    rib.Break();
                    for (int i = 0; i <= 9; i++)
                    {
                        float s = i / 9f, x = at.x + side * facing * far * s;
                        float down = depth * .36f * Mathf.Pow(1f - s, .8f) * (.45f + Hash(i + (side > 0 ? 50 : 90), seed)) * shut, lip = .012f + .02f * (i % 2) * (1f - s);
                        float top = pass == 0 ? lip + .016f : pass == 1 ? lip * .6f : lip * .3f;
                        float low = pass == 0 ? down + .024f - .02f * s : pass == 1 ? down : down * .5f * (1f - Ramp(.1f, .5f, k));
                        float h = Mathf.Clamp01(heat - .55f * s * (.4f + k));
                        Color c = (pass == 0 ? OnikiriChar : OnikiriCool(pass == 1 ? h * .72f : h * 1.05f)).WithA(fade);
                        rib.Add(new Vector2(x, at.y + top), new Vector2(x, at.y - low), c, c);
                    }
                    rib.Break();
                }
                if (pass == 2 && heat < .4f) continue;
                for (int i = 0; i < roots; i++)
                {
                    float f = (i + .5f) / roots * 2f - 1f, off = Mathf.Abs(f);
                    Vector2 a = new(at.x + f * facing * reach * .55f * grow, at.y - .02f), d = KMath.Dir(-90f + f * facing * 48f + (Hash(i + 3, seed) - .5f) * 26f);
                    float length = depth * (1f - .45f * off) * (.65f + .6f * Hash(i + 7, seed)) * (pass < 2 ? 1f : .6f), half = .030f * (1.25f - off) * shut * (pass < 2 ? 1f : .4f);
                    Color c = (pass == 0 ? OnikiriChar : OnikiriCool(Mathf.Clamp01(heat - .2f * off) * (pass == 1 ? .62f : 1f))).WithA(fade);
                    OnikiriJag(rib, a, d, length, half, Mathf.Max(.05f, OnikiriOut((t - .02f) / .12f)), seed + i * 3.1f, c, pass == 0 ? .017f * shut : 0f);
                }
            }
        }

        /// <summary>Boards of the deck thrown up on edge beside the wound, lit from below. They fall back.</summary>
        static void OnikiriPlanks(Ribbon rib, Vector2 at, float t, float life, float seed, float size)
        {
            float k = t / life;
            if (k >= 1f) return;
            for (int i = 0; i < 4; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f, near = 1f - .35f * (i / 2), up = OnikiriOut(t / .07f) * (1f - Ramp(.45f, .95f, k)), h = size * (1.15f - .35f * (i / 2)) * up;
                if (h < .02f) continue;
                Vector2 foot = new(at.x + side * (size * (.8f + (i / 2)) + .05f * Hash(i, seed)), at.y - .01f), d = KMath.Dir(90f - side * (18f + 44f * up * near)), n = new(-d.y, d.x);
                const float W = .035f;
                Vector2 a = foot + n * W, b = foot + n * (W * .8f) + d * h, c = foot - n * (W * .9f) + d * (h * .82f), e = foot - n * W, mid = (a + c) * .5f;
                (OnikiriP[0], OnikiriP[1], OnikiriP[2], OnikiriP[3]) = (a, b, c, e);
                OnikiriFill(rib, 4, mid, OnikiriChar, .018f);
                OnikiriFill(rib, 4, mid, OnikiriPlank);
                // the face towards the wound has its light on it
                var lit = OnikiriCool(.75f * (1f - k));
                Vector2 p = side < 0f ? e : a, q = side < 0f ? c : b, inward = n * (side < 0f ? .018f : -.018f);
                OnikiriTri(rib, p, q, q + inward, lit);
                OnikiriTri(rib, p, q + inward, p + inward, lit);
            }
        }

        /// <summary>
        /// An ember tusk: one tongue of fire torn out of the deck at <paramref name="foot"/>, curved like a horn and toothed down its outer side. It stands in six frames, tears off its root,
        /// breaks in three and comes down as ash. Two or three to a blow, never one at the time of another, and only where a heavy blow has landed.
        /// </summary>
        internal void OnikiriTusk(Vector2 foot, float height, float wide, float bend, float delay, bool front, OnikiriBout bout, bool real = false)
        {
            const float Life = .5f;
            float seed = Random.value * 40f, whole = delay + Life, cutAt = -1f;
            int order = front ? Order + 18 : OnikiriUnder + 4;
            Dyn("OnikiriTusk", MeshKit.Alpha, order, whole, real, (rib, u) =>
            {
                float t = u * whole, left = OnikiriLeft(bout, ref cutAt, t);
                if (t > delay && left > .02f) OnikiriHorn(rib, foot, t - delay, height * (.4f + .6f * left), wide * left, bend, Life, seed);
            });
            float shine = delay + .2f;
            Dyn("OnikiriTuskGlow", AddHDR(1.4f), order + 1, shine, real, (rib, u) =>
            {
                float t = u * shine - delay;
                if (t <= 0f || bout != null && bout.cut) return;
                float k = t / .2f, h = height * OnikiriOut(t / .1f);
                rib.AddSoftBlob(foot + new Vector2(bend * h * .1f, h * .25f), wide * 1.3f, h * .38f, OnikiriCore.WithA((GameFeel.reduceFlash ? .1f : .26f) * (1f - k)), .2f, 16);
            });
            int flakes = Mathf.Clamp(Mathf.RoundToInt(height * 6f), 4, 9);
            float fall = delay + 1.15f, dropAt = -1f;
            Dyn("OnikiriAsh", MeshKit.Alpha, Order + 14, fall, real, (rib, u) =>
            {
                float t = u * fall, left = OnikiriLeft(bout, ref dropAt, t);
                if (t > delay && left > .02f) OnikiriAsh(rib, foot, t - delay, height, bend, flakes, left, seed);
            });
        }

        static void OnikiriHorn(Ribbon rib, Vector2 foot, float t, float height, float wide, float bend, float life, float seed)
        {
            float k = t / life;
            if (k >= 1f) return;
            const int N = 16;
            float top = OnikiriOut(t / .10f) * (1f + .10f * k), root = Ramp(.30f, .95f, k) * .80f, side = bend < 0f ? 1f : -1f, tooth = Hash(3, seed);
            for (int pass = 0; pass < 3; pass++)
            {
                float e = pass == 0 ? .022f : 0f;
                rib.Break();
                for (int i = 0; i <= N; i++)
                {
                    float s1 = Mathf.Lerp(root, 1f, i / (float)N), s = s1 * top;
                    Vector2 c = foot + new Vector2(bend * height * Mathf.Pow(s, 1.9f) + .03f * Mathf.Sin(s * 7f + seed * 5f + k * 6f) * s, height * s);
                    Vector2 d = new Vector2(bend * 1.9f * Mathf.Pow(Mathf.Max(s, .02f), .9f), 1f).normalized, n = new(-d.y, d.x);
                    float w = wide * Mathf.Pow(Mathf.Max(0f, 1f - s1), .72f) * (1.12f - .35f * s1), foothold = root > .01f ? Mathf.Clamp01((s1 - root) / .10f) : 1f;
                    float pinch = Ramp(.38f, .66f, k), a = .03f * Mathf.Sin(seed * 9f);
                    float whole = (1f - pinch * Mathf.Max(0f, 1f - Mathf.Abs(s1 - .42f - a) / .075f)) * (1f - pinch * Mathf.Max(0f, 1f - Mathf.Abs(s1 - .70f - a) / .075f));
                    w *= (.35f + .65f * foothold) * whole * (1f - .62f * Ramp(.40f, .95f, k));
                    float outer = w - .51f * Mathf.Max(0f, Mathf.Repeat(s1 * 5.3f + tooth, 1f) - .45f) * w, inner = w * .92f;
                    if (pass == 2)
                    {
                        float heart = (1f - Ramp(.12f, .5f, k)) * Mathf.Max(0f, 1f - s1 / .62f);
                        outer *= .52f * heart;
                        inner = w * .55f * heart;
                    }
                    if (w < .006f || pass == 2 && outer < .004f) { rib.Break(); continue; }
                    Color col = pass == 0 ? OnikiriChar : OnikiriCool((pass == 1 ? .57f - .52f * Ramp(.22f, .68f, k) : 1f - .5f * k) - .16f * s1);
                    rib.Add(c + n * (side * (outer + e)), c - n * (side * (inner + e)), col, col);
                }
                rib.Break();
            }
        }

        static void OnikiriAsh(Ribbon rib, Vector2 foot, float t, float height, float bend, int n, float left, float seed)
        {
            for (int i = 0; i < n; i++)
            {
                float a = t - .10f - .16f * Hash(i, seed), life = .9f * (.65f + .35f * Hash(i + 40, seed));
                if (a <= 0f || a >= life) continue;
                float k = a / life, up = .45f + .65f * Hash(i + 20, seed);
                Vector2 p = foot + new Vector2(bend * height * up * up * .8f + (Hash(i + 10, seed) - .5f) * .5f + .07f * Mathf.Sin(a * 5f + i * 2.1f) + (Hash(i + 3, seed) - .5f) * .5f * a,
                    height * up + .10f * OnikiriOut(a / .2f) - .93f * a * a / (.35f + a));
                p.y = Mathf.Max(foot.y + .01f, p.y);
                float s = (.026f + .030f * Hash(i + 30, seed)) * (1f - Ramp(.75f, 1f, k)) * left, w = Mathf.Abs(Mathf.Cos(a * 6f + i)) * .7f + .3f;
                Vector2 d = KMath.Dir(360f * Hash(i, seed + 1f) + a * (i % 2 == 0 ? -190f : 160f)) * s, m = new Vector2(-d.y, d.x) * w;
                (OnikiriP[0], OnikiriP[1], OnikiriP[2], OnikiriP[3]) = (p + d, p + m, p - d * .8f, p - m);
                OnikiriFill(rib, 4, p, Color.Lerp(OnikiriBody, OnikiriCoal, Ramp(.05f, .4f, k)));
            }
        }

        // =========================================================================================== what flies

        /// <summary>
        /// Magma shards: chunks in a dark crust with one hot face. They fall like stones, knock once on the deck and go cold. <paramref name="scatter"/> is how far apart they start,
        /// <paramref name="velocity"/> the way they are thrown, <paramref name="spread"/> and <paramref name="up"/> what each has of its own.
        /// </summary>
        internal void OnikiriShards(Vector2 at, int n, float size, Vector2 velocity, float spread, float up, float deck, float life, Vector2 scatter, OnikiriBout bout, bool real, float delay = 0f)
        {
            float seed = Random.value * 40f, whole = delay + life * 1.15f, cutAt = -1f;
            Dyn("OnikiriShards", MeshKit.Alpha, Order + 30, whole, real, (rib, u) =>
            {
                float t0 = u * whole - delay, left = OnikiriLeft(bout, ref cutAt, t0);
                if (t0 < 0f || left <= .02f) return;
                for (int i = 0; i < n; i++)
                {
                    float t = Mathf.Max(0f, t0 - (scatter.x > 0f ? .07f * Hash(i + 41, seed) : 0f)), mine = life * (.7f + .45f * Hash(i + 5, seed));
                    if (t >= mine) continue;
                    const float Fall = 13f;
                    float k = t / mine, vx = velocity.x * (.45f + .85f * Hash(i, seed)) + spread * (Hash(i + 11, seed) - .5f) * 2f, vy = velocity.y * (.4f + .8f * Hash(i + 1, seed)) + up * Hash(i + 17, seed);
                    Vector2 from = at + new Vector2(scatter.x * (Hash(i + 51, seed) - .5f) * 2f, scatter.y * (Hash(i + 61, seed) - .5f) * 2f);
                    Vector2 p = from + new Vector2(vx * t * (1f - .25f * k), vy * t - .5f * Fall * t * t);
                    if (p.y < deck + .02f)
                    {
                        float hit = Mathf.Sqrt(Mathf.Max(0f, vy * vy + 2f * Fall * (from.y - deck))), landed = (vy + hit) / Fall, after = Mathf.Max(0f, t - landed);
                        p = new Vector2(from.x + vx * (landed + after * .45f), Mathf.Max(deck + .02f, deck + .02f + .22f * hit * after - .5f * Fall * after * after));
                    }
                    float s = size * (.55f + .8f * Hash(i + 23, seed)) * (1f - Ramp(.72f, 1f, k)) * left, r = Hash(i + 2, seed) * 360f + (Hash(i + 8, seed) - .5f) * 900f * t;
                    if (s < .004f) continue;
                    for (int j = 0; j < 5; j++) OnikiriP[j] = p + KMath.Dir(r + j * 72f) * (s * (.72f + .5f * Hash(i * 7 + j, seed)));
                    OnikiriFill(rib, 5, p, OnikiriCoal, .014f);
                    OnikiriFill(rib, 5, p, OnikiriCool(.62f - .5f * k));
                    OnikiriTri(rib, OnikiriP[0], OnikiriP[1], p, OnikiriCool(1f - .9f * k));
                    OnikiriTri(rib, OnikiriP[2], OnikiriP[3], p, OnikiriChar);
                }
            });
        }

        /// <summary>Hot sparks off the deck: short flat needles, thrown low and falling.</summary>
        internal void OnikiriStreaks(Vector2 at, int n, float vx, float low, float high, float life, float deck, bool real = false)
        {
            float seed = Random.value * 40f, whole = life * 1.1f;
            Dyn("OnikiriStreaks", MeshKit.Alpha, Order + 28, whole, real, (rib, u) =>
            {
                float t = u * whole;
                for (int i = 0; i < n; i++)
                {
                    float mine = life * (.5f + .6f * Hash(i, seed));
                    if (t >= mine) continue;
                    float k = t / mine, drag = 1f - .45f * k;
                    Vector2 v = new(vx * (.35f + .9f * Hash(i + 1, seed)), Mathf.Lerp(low, high, Hash(i + 2, seed)));
                    Vector2 p = at + new Vector2(v.x * t * drag, v.y * t * drag - 4.5f * t * t);
                    p.y = Mathf.Max(deck + .02f, p.y);
                    Vector2 d = (v + Vector2.down * (9f * t)).normalized, m = new Vector2(-d.y, d.x) * (.011f * (1f - .5f * k));
                    float l = (.05f + .10f * Hash(i + 3, seed)) * (1f - .6f * k);
                    var c = OnikiriCool(1f - .75f * k);
                    OnikiriTri(rib, p + d * l, p + m, p - m, c);
                    OnikiriTri(rib, p - d * (l * .4f), p - m, p + m, c);
                }
            });
        }

        // =========================================================================================== contacts

        /// <summary>
        /// Iron on iron: a fat star, blunt points of unlike length at uneven angles. It is there at once and whole for three frames; then its points are pulled in one after another and
        /// its heart goes dark. Real time, as a contact is. Its points are cut short towards <paramref name="spare"/>, where somebody stands who has to be seen.
        /// </summary>
        public void OnikiriStar(Vector2 at, float size, float life, Vector2 spare = default)
        {
            const int Points = 7;
            float seed = Random.value * 40f, a0 = Random.value * 360f;
            Dyn("OnikiriStar", MeshKit.Alpha, Order + 60, life, true, (rib, k) =>
            {
                for (int pass = 0; pass < 3; pass++)
                {
                    if (pass == 2 && k > .8f) break;
                    OnikiriRays(at, size, k, seed, a0, spare, pass == 2 ? .60f * (1f - .7f * Ramp(.45f, 1f, k)) : 1f, pass == 0 ? .030f : 0f);
                    OnikiriFill(rib, Points * 3, at, pass == 0 ? OnikiriChar : OnikiriCool(pass == 1 ? .66f - .3f * k : 1f - .3f * k));
                }
            });
            Dyn("OnikiriStarGlow", AddHDR(1.6f), Order + 61, life * .5f, true, (rib, k) =>
            {
                if (GameFeel.reduceFlash) return;
                OnikiriRays(at, size, k * .5f, seed, a0, spare, .5f, 0f);
                OnikiriFill(rib, Points * 3, at, OnikiriCore.WithA(.55f * (1f - k)));
            });

            static void OnikiriRays(Vector2 at, float size, float k, float seed, float a0, Vector2 spare, float part, float edge)
            {
                const float Step = 360f / Points;
                float pop = 1.14f - .14f * Ramp(0f, .3f, k);
                for (int i = 0; i < Points; i++)
                {
                    float a = a0 + i * Step + (Hash(i + 30, seed) - .5f) * Step * .5f, reach = (i % 3 == 0 ? 1.18f : .78f) * (.88f + .28f * Hash(i, seed));
                    if (Vector2.Dot(KMath.Dir(a), spare) > .2f) reach = Mathf.Min(reach, .56f);
                    float r = size * reach * (1f - .78f * Ramp(.25f + .12f * Hash(i + 5, seed), 1f, k)) * pop * part + edge, w = 5f + 4f * Hash(i + 9, seed);
                    OnikiriP[i * 3] = at + KMath.Dir(a - w) * r;
                    OnikiriP[i * 3 + 1] = at + KMath.Dir(a + w) * (r * .93f);
                    OnikiriP[i * 3 + 2] = at + KMath.Dir(a + Step * .5f + (Hash(i + 60, seed) - .5f) * Step * .2f) * (size * (.40f + .10f * Hash(i + 13, seed)) * (1f - .5f * Ramp(.4f, 1f, k)) * pop * part + edge);
                }
            }
        }

        /// <summary>
        /// Iron in flesh: a block of heat as broad as the blade lies across the blow and is chopped in two. One half is driven on along <paramref name="blow"/>, the other thrown back;
        /// their broken faces glow, cool, and both drop. Real time.
        /// </summary>
        public void OnikiriCleft(Vector2 at, Vector2 blow, float length, float wide, float life)
        {
            Vector2 b = blow.sqrMagnitude > 1e-6f ? blow.normalized : Vector2.right, d = new(-b.y, b.x);
            float seed = Random.value * 40f;
            Dyn("OnikiriCleft", MeshKit.Alpha, Order + 40, life, true, (rib, k) =>
            {
                const int M = 10;
                float t = k * life, grow = .72f + .28f * OnikiriOut(t / .05f), part = Ramp(.16f, .8f, k), drop = -3.4f * Mathf.Pow(Mathf.Max(0f, t - .08f), 2f);
                for (int half = -1; half <= 1; half += 2)
                {
                    float off = half * wide * (half > 0 ? .85f : .5f) * part, lean = half * 9f * part, end = length * .5f * grow * (1f - .10f * Hash(half + 5, seed)) * (1f - .45f * Ramp(.5f, 1f, k));
                    Vector2 e = KMath.Rot(b, lean), along = KMath.Rot(d, lean);
                    for (int pass = 0; pass < 3; pass++)
                    {
                        Color col = pass == 0 ? OnikiriChar : OnikiriCool(pass == 1 ? .60f - .5f * k : 1.05f - k);
                        rib.Break();
                        for (int i = 0; i <= M; i++)
                        {
                            float u = i / (float)M * 2f - 1f, w = wide * grow * (1f - .30f * u * u) * (1f - .65f * Ramp(.45f, 1f, k)) * (1f - .30f * Hash(i / 2 + (half > 0 ? 3 : 13), seed));
                            float near = part * w * (.06f + .30f * Hash(i + (half > 0 ? 7 : 19), seed)), far = w;
                            if (pass == 0) { near -= part > .04f ? .022f : 0f; far += .028f; }
                            else if (pass == 2) far = near + (far - near) * (.52f - .34f * k);
                            Vector2 p = at + along * (u * end + (pass != 0 ? 0f : i == 0 ? -.026f : i == M ? .026f : 0f)) + b * off + new Vector2(0f, drop);
                            rib.Add(p + e * (half * near), p + e * (half * Mathf.Max(near, far)), col, col);
                        }
                        rib.Break();
                    }
                }
            });
            Dyn("OnikiriCleftGlow", AddHDR(1.6f), Order + 41, Mathf.Min(life, .09f), true, (rib, k) =>
            {
                if (!GameFeel.reduceFlash) rib.AddSoftBlob(at, wide * 1.6f, wide * 1.6f, OnikiriCore.WithA(.5f * (1f - k)), .25f, 16);
            });
        }

        /// <summary>
        /// A guard under this weapon: six iron plates in an arc towards him. <paramref name="broken"/>: seen whole for two frames, then shoved off along <paramref name="blow"/>, turning,
        /// and down. Whole, the plates only give a little and go cold.
        /// </summary>
        public void OnikiriGuard(Vector2 at, Vector2 blow, float r, bool broken, float deck, float life)
        {
            Vector2 b = blow.sqrMagnitude > 1e-6f ? blow.normalized : Vector2.right;
            float seed = Random.value * 40f, a0 = KMath.Ang(-b);
            Dyn("OnikiriGuard", MeshKit.Alpha, Order + 26, life, true, (rib, k) =>
            {
                float t = k * life, go = broken ? Mathf.Max(0f, t - .035f) : 0f, rr = r * (1f + .10f * OnikiriOut(t / .06f)), shrink = 1f - Ramp(.6f, 1f, k);
                for (int i = 0; i < 6; i++)
                {
                    float mid = a0 + (i - 2.5f) * 33f, w = .050f * shrink, turn = (Hash(i, seed) - .5f) * 900f * go;
                    Vector2 c = KMath.Dir(mid) * rr, v = b * (2.2f + 2.2f * Hash(i + 3, seed)) + c / rr * 1.6f + new Vector2(0f, 1.5f * Hash(i + 6, seed));
                    Vector2 to = at + v * go + Vector2.down * (6f * go * go);
                    for (int pass = 0; pass < 3; pass++)
                    {
                        float e = pass == 0 ? .022f * shrink : 0f, span = (15.2f + (pass == 0 ? e / rr * 57f : 0f)) * Mathf.Lerp(.4f, 1f, shrink), near = rr - w - e, far = pass == 2 ? rr - w * .15f : rr + w + e;
                        Color col = pass == 0 ? OnikiriChar : pass == 1 ? Color.Lerp(OnikiriIron, OnikiriCool(.55f), (1f - Ramp(0f, .4f, k)) * (broken ? 1f : .45f)) : OnikiriCool(.95f - .8f * k);
                        rib.Break();
                        for (int s = 0; s <= 4; s++)
                        {
                            Vector2 d = KMath.Dir(mid + (s * .5f - 1f) * span), p = to + c + KMath.Rot(d * far - c, turn), q = to + c + KMath.Rot(d * near - c, turn);
                            p.y = Mathf.Max(deck + .02f, p.y);
                            q.y = Mathf.Max(deck + .02f, q.y);
                            rib.Add(p, q, col, col);
                        }
                        rib.Break();
                    }
                }
            });
        }

        // =========================================================================================== his feet

        /// <summary>Weight on the deck: two low blunt shoves of dust, flat to the boards, gone before they could rise. <paramref name="lean"/> sends more of it that way.</summary>
        public void OnikiriThud(Vector2 at, float scale, float lean = 0f, float delay = 0f, bool real = false)
        {
            const float Life = .34f;
            float seed = Random.value * 40f, whole = delay + Life;
            Dyn("OnikiriThud", MeshKit.Alpha, Order - 14, whole, real, (rib, u) =>
            {
                const int M = 8;
                float t = u * whole - delay, k = t / Life;
                if (t < 0f || k >= 1f) return;
                for (int side = -1; side <= 1; side += 2)
                {
                    float go = scale * (.10f + .34f * OnikiriOut(k * 1.2f)) * (1f + lean * side * .6f), h = scale * .15f * Mathf.Pow(1f - k, 1.2f) * (.4f + .6f * OnikiriOut(t / .05f)), l = scale * (.20f + .16f * k);
                    for (int pass = 0; pass < 3; pass++)
                    {
                        Color col = (pass == 0 ? OnikiriDustRim : pass == 1 ? OnikiriDust : OnikiriDustDeep).WithA(1f - Ramp(.7f, 1f, k));
                        rib.Break();
                        for (int i = 0; i <= M; i++)
                        {
                            float s = i / (float)M, hump = s < .52f ? Mathf.Pow(s * 1.9f, .7f) : Mathf.Pow(Mathf.Max(0f, 1f - (s - .52f) / .48f), .8f);
                            float y = h * hump * (.72f + .5f * Hash(i + (side > 0 ? 3 : 23), seed)) * (pass == 2 ? .45f : 1f) + (pass == 0 ? .014f * (1f - k) : 0f), x = at.x + side * (go + l * (s - .35f));
                            rib.Add(new Vector2(x, at.y + y), new Vector2(x, at.y), col, col);
                        }
                        rib.Break();
                    }
                }
            });
        }

        /// <summary>Oni Wall: four short fangs of slag stand out of the deck before his lead foot for as long as <paramref name="stands"/> says the blade is a wall, and sink again.</summary>
        internal void OnikiriFangs(Vector2 at, float facing, System.Func<bool> stands)
        {
            const float Most = 1.2f;
            float down = -1f;
            Track("OnikiriFangs", MeshKit.Alpha, Order + 10, Most, (rib, u) =>
            {
                float t = u * Most;
                if (down < 0f && !stands()) down = t;
                float left = down < 0f ? 1f : 1f - (t - down) / .10f;
                if (left <= 0f) return false;
                for (int pass = 0; pass < 3; pass++)
                    for (int i = 0; i < 4; i++)
                    {
                        float h = (.24f - .045f * Mathf.Abs(i - 1.3f)) * OnikiriOut((t - .012f * i) / .08f) * left, x = at.x + facing * (.10f + i * .125f), e = pass == 0 ? .018f : 0f, w = pass == 2 ? .021f : .052f + e;
                        if (h < .01f) continue;
                        OnikiriTri(rib, new Vector2(x - w, at.y - .01f), new Vector2(x + facing * (pass == 2 ? .03f : .05f), at.y + (pass == 2 ? h * .55f : h + e * 1.8f)), new Vector2(x + w, at.y - .01f),
                            pass == 0 ? OnikiriChar : pass == 1 ? OnikiriCool(.55f) : OnikiriCore);
                    }
                return true;
            });
        }
    }
}
