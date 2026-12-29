using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Heavenly Wheel driven into the deck (docs/legendary-arts.md): the pillar of the sun that comes up through the hub, the deck split both ways, the flames that run out
    /// along it, spoke after spoke, and the burst at the zenith when the foe is knocked out. The half sun they stand before is the wheel itself (Vfx.NichirinArt.cs).
    /// </summary>
    public partial class Vfx
    {
        /// <summary>A pass of the glaive meets the foe, or the launch does: the weapon's own heavy contact, with the spokes it lights thrown off <paramref name="way"/>.</summary>
        internal void HeavenlyBlow(HeavenlyCast c, Vector2 at, Vector2 way, float power)
        {
            if (c == null) return;
            Making(c);              // the weapon's own contact, which goes with the art when that is cut
            NichirinHit(at, way, true, c.deck, .85f * power);
            Making(null);
        }

        /// <summary>He pushes off or plants himself: the deck answers with a low fan of flames.</summary>
        internal void HeavenlyFoot(HeavenlyCast c, Vector2 at, float power)
        {
            if (c == null) return;
            Vector2 p = NichirinPen.In(at, c.face);
            p.y = c.deck + .02f;
            float seed = Random.value * 10f;
            HeavenlyShot(c, "Heavenly foot", NichirinFront - 1, false, 30f, (pen, frame, left) =>
            {
                NichirinFissure(pen, p.x, c.deck, 1.1f * power, .9f * power, frame, 12f, seed);
                for (int i = 0; i <= 6; i++)
                {
                    float u = (frame - .6f * Mathf.Abs(i - 3)) / 15f;
                    if (u < 0f || u >= 1f) continue;
                    Vector2 d = KMath.Dir(30f * i);
                    d.y *= .6f;
                    NichirinRay(pen, p + d * ((.16f + .5f * NichirinOpen(u)) * power), d.normalized, .42f * power * NichirinOpen(u * 2.5f) * (1f - u * u) * left, .055f * power * (1f - u * u) * left, u < .35f, c.deck);
                }
                NichirinEmbers(pen, seed, p, 90f, 8, 3.6f * power, frame, .45f, 70f);
            });
        }

        /// <summary>The wheel meets the deck at <paramref name="at"/>. <paramref name="killed"/> adds the burst at the zenith.</summary>
        internal void HeavenlySlam(HeavenlyCast c, Vector2 at, bool killed)
        {
            if (c == null) return;
            float x = NichirinPen.In(at, c.face).x, deck = c.deck, seed = Random.value * 10f;
            int behind = NichirinBehind(c.kage);
            const float Whole = 72f;
            float stands = killed ? 26f : 46f;          // a knock-out needs the sky for itself
            HeavenlyShot(c, "Heavenly pillar", behind + 2, false, Whole, (pen, frame, left) => HeavenlyPillar(pen, x, deck, frame, stands, left, seed, false));
            HeavenlyShot(c, "Heavenly pillar, light", behind + 3, true, Whole, (pen, frame, left) => HeavenlyPillar(pen, x, deck, frame, stands, left, seed, true));
            HeavenlyShot(c, "Heavenly flames, far", behind + 1, false, 60f, (pen, frame, left) => HeavenlyRunners(pen, x, deck, frame, left, seed, false));
            HeavenlyShot(c, "Heavenly flames, near", NichirinFront - 2, false, 60f, (pen, frame, left) =>
            {
                HeavenlyFissure(pen, x, deck, frame, 40f, left, seed);
                HeavenlyRunners(pen, x, deck, frame, left, seed + 3f, true);
            });
            // two waves of the cord along the deck, each half before them and half behind
            for (int half = 0; half < 2; half++)
            {
                bool near = half == 0;
                HeavenlyShot(c, "Heavenly wave", near ? NichirinFront - 3 : behind, false, 46f, (pen, frame, left) =>
                {
                    for (int w = 0; w < 2; w++) HeavenlyWave(pen, new Vector2(x, deck + .05f), frame - 11f * w, w == 0 ? 5.6f : 3.9f, near, left);
                });
            }
            HeavenlyShot(c, "Heavenly slam", NichirinFront + 1, false, 66f, (pen, frame, left) =>
            {
                Vector2 p = new(x, deck + .05f);
                NichirinFlash(pen, false, p, 1.25f * left, 12, 0f, frame, 7f);
                NichirinEmbers(pen, seed, p, 90f, 34, 10.5f, frame, 1.05f * left, 74f, .3f, .046f);
            });
            HeavenlyShot(c, "Heavenly slam, light", NichirinGlow, true, 7f, (pen, frame, left) => NichirinFlash(pen, true, new Vector2(x, deck + .05f), 1.25f * left, 12, 0f, frame, 7f));
            // the Legendary tier's prism, one ring that opens round the hub and sparks that hang in it
            float hue = Random.value;
            Making(c);
            IwaPrismRing(new Vector2(at.x, deck + .9f), 1.9f, .085f, 24, hue, .55f, 1f);
            Making(null);
            HeavenlyPrism(c, new Vector2(x, deck + .4f), 0f, 18, 6.5f, hue, seed);
            if (killed) HeavenlyZenith(c, new Vector2(x, deck + HeavenlyWheelArt.EclipseHeight), seed);
        }

        // =====================================================================================
        //  THE PILLAR
        // =====================================================================================
        // How wide it is at a share of its height: flames up both edges, hooked like the glaive's own.
        static float HeavenlyEdge(float t, float frame, float seed, float side)
        {
            float s = t * 8.5f - frame * .16f + (side > 0f ? .5f : 0f) + seed, tooth = 1f - Mathf.Repeat(s, 1f);
            return Mathf.Pow(1f - t, .38f) * (.78f + .44f * tooth * tooth) * (1f + .7f * Mathf.Pow(1f - Mathf.Clamp01(t * 7f), 2f));
        }

        /// <summary>The pillar of the sun: hard flames of ink, amber, gold and white, seven metres up, with two braids wound round it. It is drawn up out of the deck at its end.</summary>
        static void HeavenlyPillar(in NichirinPen pen, float x, float deck, float frame, float stands, float left, float seed, bool light)
        {
            const float High = 8f, Steps = 72f;
            float gone = KMath.Smooth01((frame - stands) / 18f), up = High * NichirinOpen((frame + 1f) / 7f), lo = up * gone;
            if (gone >= 1f || up - lo < .1f) return;
            float wide = .5f * (1f + .75f * Mathf.Max(0f, 1f - frame / 6f)) * (1f - .8f * gone) * left;
            if (light)
            {
                float a = (.16f + .55f * Mathf.Max(0f, 1f - frame / 7f)) * (1f - gone) * left * NichirinLight;
                Body(pen, .52f, 0f, .97f, NichirinHot.WithA(a), NichirinHot.WithA(a));
                return;
            }
            HeavenlyTwine(pen, x, deck, lo, up * .9f, wide * 1.5f, frame, false, left);
            Body(pen, 1f, NichirinLine * 1.8f, 1f, NichirinInk, NichirinInk);
            Body(pen, 1f, 0f, 1f, NichirinShade, NichirinShade);
            Body(pen, .8f, 0f, .99f, NichirinGold, NichirinGold);
            Body(pen, .55f, 0f, .96f, NichirinPale, NichirinPale);
            Body(pen, .34f, 0f, .9f, NichirinHot, NichirinHot);
            HeavenlyTwine(pen, x, deck, lo, up * .9f, wide * 1.5f, frame, true, left);

            void Body(in NichirinPen p, float share, float line, float top, Color l, Color r)
            {
                p.Break();
                for (int i = 0; i <= Steps; i++)
                {
                    float t = i / Steps, y = deck + Mathf.Lerp(lo, lo + (up - lo) * top, t), foot = gone > 0f ? KMath.Smooth01(t * 5f) : 1f;
                    float a = wide * share * HeavenlyEdge(t, frame, seed, -1f) * foot + line, b = wide * share * HeavenlyEdge(t, frame, seed, 1f) * foot + line;
                    p.Add(new Vector2(x - a, y), new Vector2(x + b, y), l, r);
                }
                p.Break();
            }
        }

        // Two strands that wind up round the pillar the same way, half a turn apart.
        static void HeavenlyTwine(in NichirinPen pen, float x, float deck, float lo, float top, float radius, float frame, bool front, float left)
        {
            const int Steps = 96;
            const float Turns = 2.7f;
            if (top - lo < .1f) return;
            for (int strand = 0; strand < 2; strand++)
                for (int layer = 0; layer < (front ? 3 : 2); layer++)
                {
                    pen.Break();
                    for (int i = 0; i <= Steps; i++)
                    {
                        float y = Mathf.Lerp(lo, top, i / (float)Steps), a = y * Turns - frame * .3f + Mathf.PI * strand, r = radius * (1f - .3f * y / 8f), near = Mathf.Cos(a);
                        float half = .05f * KMath.Smooth01((top - y) / .9f) * KMath.Smooth01((y - lo) / .3f + .3f) * left;
                        if (half < .004f || (front ? near < (layer == 2 ? .3f : -.05f) : near > .1f)) { pen.Break(); continue; }
                        Vector2 p = new(x + Mathf.Sin(a) * r, deck + y), way = new Vector2(near * r * Turns, 1f).normalized, n = new(-way.y, way.x);
                        if (layer == 0) pen.Add(p + n * (half + NichirinLine * 1.3f), p - n * (half + NichirinLine * 1.3f), NichirinInk);
                        else if (layer == 1) pen.Add(p + n * half, p - n * half, front ? NichirinGold : NichirinShade);
                        else pen.Add(p + n * (half * .7f), p + n * (half * .1f), NichirinHot);
                    }
                    pen.Break();
                }
        }

        // =====================================================================================
        //  THE DECK
        // =====================================================================================
        /// <summary>The spokes that run out along the deck: a flame stands up where the front passes and leans the way it goes, each lower than the last.</summary>
        static void HeavenlyRunners(in NichirinPen pen, float x, float deck, float frame, float left, float seed, bool near)
        {
            const int Each = 8;
            for (int i = Each - 1; i >= 0; i--)
                for (int side = -1; side <= 1; side += 2)
                {
                    float u = (frame - 2f - 3f * i - (near ? 2f : 0f)) / (34f - i);
                    if (u < 0f || u >= 1f) continue;
                    float reach = .85f + .74f * i + (near ? .35f : 0f), tall = (near ? .55f : 1.9f - .15f * i) * (.65f + .55f * Hash(i + (side > 0 ? 20 : 0), seed)), open = NichirinOpen(u * 2.6f) * (1f - u * u);
                    Vector2 foot = new(x + side * (reach + .3f * u), deck + (near ? -.05f : .02f)), d = KMath.Dir(90f - side * (9f + 3.5f * i));
                    float wide = (near ? .085f : .16f) * (1f - .6f * u * u) * left;
                    if (!near)
                        for (int k = -1; k <= 1; k += 2)
                            NichirinRay(pen, foot + new Vector2(.12f * k, 0f), KMath.Dir(90f - side * (9f + 3.5f * i) - 24f * k), tall * .5f * open * left, wide * .7f, false);
                    NichirinRay(pen, foot, d, tall * open * left, wide, u < .3f);
                }
        }

        /// <summary>The deck split both ways: a crooked black gap with a lit throat, five metres to a side, and short branches off it.</summary>
        static void HeavenlyFissure(in NichirinPen pen, float x, float deck, float frame, float stands, float left, float seed)
        {
            const int Steps = 16;
            const float Reach = 5.4f;
            float run = NichirinOpen((frame + 1f) / 14f), open = (1f - KMath.Smooth01((frame - stands) / 18f)) * left;
            if (open <= .02f) return;
            for (int side = -1; side <= 1; side += 2)
                for (int layer = 0; layer < 3; layer++)
                {
                    float wide = (layer == 0 ? .17f : layer == 1 ? .062f : .02f) * open;
                    Color col = layer == 0 ? NichirinInk : layer == 1 ? NichirinGold : NichirinHot;
                    pen.Break();
                    for (int i = 0; i <= Steps; i++)
                    {
                        float t = i / (float)Steps;
                        Vector2 p = Way(side, t);
                        float h = wide * Mathf.Pow(1f - t, .55f) * (i % 2 == 0 ? 1f : .7f);
                        pen.Add(p + Vector2.up * h, p - Vector2.up * h, col);
                    }
                    pen.Break();
                    for (int b = 0; b < 4 && layer < 2; b++)
                    {
                        float t = .16f + .2f * b;
                        if (run < t) continue;
                        Vector2 root = Way(side, t), end = root + new Vector2(side * (.62f - .06f * b), b % 2 == 0 ? -.34f : -.24f) * run;
                        Vector2 n = Vector2.up * (wide * .5f);
                        pen.Tri(root + n, end, root - n, col);
                    }
                }

            Vector2 Way(int side, float t) => new(x + side * Reach * t * run, deck - .1f + (t < .01f ? 0f : (Hash(Mathf.RoundToInt(t * Steps) + (side > 0 ? 40 : 0), seed) - .5f) * .17f));
        }

        /// <summary>A wave along the deck: the cord in a flat ring that opens to <paramref name="reach"/> metres and comes undone as it goes.</summary>
        static void HeavenlyWave(in NichirinPen pen, Vector2 at, float frame, float reach, bool near, float left)
        {
            float u = frame / 32f;
            if (u < 0f || u >= 1f) return;
            float rx = Mathf.Lerp(.5f, reach, KMath.Apply(Ease.OutCubic, u)), ry = Mathf.Min(.42f, rx * .13f), loose = KMath.Smooth01((u - .35f) / .6f), k = (1f - .55f * u) * left;
            NichirinPath.Rim(at, rx, ry, near ? 180f : 0f, near ? 360f : 180f);
            float length = NichirinPath.Length, off = .5f * length * KMath.Smooth01((u - .55f) / .45f);
            NichirinCord(pen, .055f * k, .034f * k, Vector3.one * (length - off), Vector3.one * off, loose * .8f, -.25f * frame, .7f, Mathf.Lerp(.1f, .9f, loose), Mathf.Lerp(.1f, .9f, loose));
        }

        // =====================================================================================
        //  THE KNOCK-OUT
        // =====================================================================================
        /// <summary>Beads of every hue, the mark of the tier, thrown from <paramref name="at"/> after <paramref name="wait"/> frames. They hang, turn and go out one after another.</summary>
        void HeavenlyPrism(HeavenlyCast c, Vector2 at, float wait, int count, float speed, float hue, float seed) =>
            HeavenlyShot(c, "Heavenly prism", NichirinFront + 2, false, wait + 48f, (pen, frame, left) =>
            {
                float t = (frame - wait) / 60f;
                if (t < 0f) return;
                for (int i = 0; i < count; i++)
                {
                    float u = t / (.45f + .35f * Hash(i, seed));
                    if (u >= 1f) continue;
                    Vector2 p = at + KMath.Dir(360f * (i + .6f * Hash(i + 30, seed)) / count) * (speed * (.6f + .6f * Hash(i + 60, seed)) * (1f - Mathf.Exp(-5f * t)) / 5f) - new Vector2(0f, .5f * t * t);
                    if (p.y < c.deck) continue;
                    float size = .05f * (1f - u * u) * left;
                    NichirinBead(pen, p, Vector2.up, size * 1.5f, size * (.2f + .6f * Mathf.Abs(Mathf.Cos(t * 9f + i))), Color.HSVToRGB(Mathf.Repeat(hue + i / (float)count, 1f), .5f, 1f));
                }
            });

        /// <summary>Real seconds since the slam of an art that killed, by the clock of these effects: the black sun of the scene goes by it.</summary>
        internal static float HeavenlyBurst { get; private set; }

        /// <summary>The burst over a fallen foe: twelve long rays leave the black sun at the zenith at once, then embers rain out of it.</summary>
        void HeavenlyZenith(HeavenlyCast c, Vector2 at, float seed)
        {
            const float Begins = HeavenlyWheelArt.EclipseOpens;
            int behind = NichirinBehind(c.kage);
            HeavenlyBurst = 0f;
            HeavenlyShot(c, "Heavenly zenith", behind - 10, false, 150f, (pen, frame, left) =>
            {
                float f = frame - Begins;
                HeavenlyBurst = frame / 60f;
                if (f < 0f) return;
                for (int k = 0; k < 12; k++)
                {
                    float u = (f - (k % 3)) / 40f;
                    if (u < 0f || u >= 1f) continue;
                    Vector2 d = KMath.Dir(90f - 30f * k);
                    float g = NichirinOpen(u * 2.2f), length = (k % 3 == 0 ? 3.4f : 2f) * g * (1f - .6f * u * u) * left;
                    NichirinRay(pen, at + d * (HeavenlyWheelArt.EclipseSize * 1.1f + 1.5f * u * u), d, length, (k % 3 == 0 ? .19f : .13f) * (1f - u * u) * left, u < .3f, c.deck);
                }
                NichirinEmbers(pen, seed + 5f, at, 90f, 40, 9f, f, 1.5f * left, 180f, -1.6f, .05f);
            });
            HeavenlyPrism(c, at, Begins, 24, 15f, Random.value, seed + 9f);
            HeavenlyShot(c, "Heavenly zenith, light", behind - 9, true, Begins + 9f, (pen, frame, left) =>
            {
                float f = frame - Begins;
                if (f < 0f) return;
                // from its edge outward, so that the sun stays black
                float white = 1f - f / 9f;
                for (int k = 0; k < 12; k++)
                {
                    Vector2 d = KMath.Dir(90f - 30f * k), n = new(-d.y, d.x), root = at + d * (HeavenlyWheelArt.EclipseSize * 1.02f);
                    float reach = (k % 3 == 0 ? 3.4f : 2.2f) * NichirinOpen((f + 1f) / 4f) * left;
                    if (d.y < -.05f) reach = Mathf.Min(reach, (root.y - c.deck) / -d.y);
                    pen.Tri(root + n * (.42f * white), root + d * reach, root - n * (.42f * white), NichirinHot.WithA(white * left * NichirinLight));
                }
            });
        }
    }
}
