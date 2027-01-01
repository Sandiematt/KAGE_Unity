using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The shapes of Storm Sovereign, in the trident's own colours and out of the pen of the legendary weapons (docs/weapon-vfx/ryujin.md): the hard-cornered bolt, the three lanes of a swing, the fork
    /// of the storm, a thunder pillar, and the dragon's head seen from the front. Abstract, so that it counts as the look of no weapon.
    /// </summary>
    internal abstract class RyujinStorm : LegendaryWeaponFx
    {
        internal static readonly Color Ink = KMath.Hex("#0f0719"), Night = KMath.Hex("#1d0b38"), Deep = KMath.Hex("#4a1590"), Violet = KMath.Hex("#8f35ea"), Lilac = KMath.Hex("#d3a4ff"),
            Ivory = KMath.Hex("#fff3d4"), Brass = KMath.Hex("#c98a1e"), White = KMath.Hex("#fdf8ff");

        /// <summary>Glow and flashes, softer for who has asked for it.</summary>
        internal static float Light => GameFeel.reduceFlash ? .38f : 1f;
        /// <summary>The lightning jumps to a new way so often; with flashes reduced it does no more than wander.</summary>
        internal static int Jump(float clock, int salt) => (int)(clock * (GameFeel.reduceFlash ? 4f : 20f)) * 13 + salt;
        internal static float Ease01(float from, float to, float x) => Smooth(from, to, x);
        internal static Color Of(Color c, float a) => Faded(c, a);

        // =====================================================================================
        //  LIGHTNING
        // =====================================================================================
        /// <summary>Thin and hard-cornered: ink, violet, and a white heart. <paramref name="wild"/> below 0 bends it the other way, for the mirrored half of a picture.</summary>
        internal static void Bolt(Ribbon r, Vector2 a, Vector2 b, int seed, int corners, float wild, float width, float fade = 1f)
        {
            Jag(r, a, b, seed, corners, wild, width + .019f, Faded(Ink, fade));
            Jag(r, a, b, seed, corners, wild, width, Faded(Violet, fade));
            Jag(r, a, b, seed, corners, wild, width * .45f, Faded(White, fade));
        }

        /// <summary>A splinter with a dark rim, and a strip of light down one side of it when <paramref name="lit"/> is given.</summary>
        internal static void Horn(Ribbon r, Vector2 a, Vector2 b, float bow, float width, float belly, Color body, Color lit, float side, float fade)
        {
            Rimmed(r, a, b, bow, width, belly, Faded(Ink, fade), Faded(body, fade), .018f);
            Shard(r, Vector2.Lerp(a, b, .05f), Vector2.Lerp(a, b, .93f), bow * .9f, width * .82f, belly, Faded(lit, fade), side > 0f ? .1f : -1f, side > 0f ? 1f : -.1f);
        }

        internal static void Cross(Ribbon r, Vector2 at, Vector2 d, float size, Color c, float fade) => Glitter(r, at, d, size, Faded(Ink, fade), Faded(c, fade));

        // =====================================================================================
        //  THE SWING: three lanes with a gap between them, dry
        // =====================================================================================
        internal const int Laid = 26;
        internal static readonly Vector2[] Way = new Vector2[Laid + 1], Hand = new Vector2[Laid + 1];

        /// <summary>The point outermost, and the horns inside it, one shorter than the other. Along <see cref="Way"/>, newest end first.</summary>
        internal static void Swing(Ribbon r, float size, float fade)
        {
            Sweeps(r, .07f, .7f, .34f * size, .15f * size, .045f * size, Deep, Violet, fade);
            Sweeps(r, .025f, .86f, .17f * size, .07f * size, .058f * size, Deep, Violet, fade);
            Sweeps(r, 0f, 1f, 0f, 0f, .05f * size, Brass, Ivory, fade);
        }

        static void Sweeps(Ribbon r, float a, float b, float head, float tail, float width, Color body, Color lit, float fade)
        {
            Stroke(a - .01f, b, width + .018f, Ink, -1f, 1f);
            Stroke(a + .012f, b - .05f, width, body, -1f, 1f);
            Stroke(a + .016f, b - .12f, width, lit, -.95f, .05f);

            void Stroke(float from, float to, float w, Color c, float inner, float outer)
            {
                const int n = 24;
                from = Mathf.Max(0f, from);
                c = Faded(c, fade);
                r.Break();
                for (int i = 0; i <= n; i++)
                {
                    float t = i / (float)n, s = Mathf.Lerp(from, to, t) * Laid, full = w * Mathf.Min(1f, t * 7f) * Mathf.Pow(1f - t, .85f);
                    int k = Mathf.Min(Laid - 1, (int)s);
                    Vector2 p = Vector2.Lerp(Way[k], Way[k + 1], s - k), inwards = Vector2.Lerp(Hand[k], Hand[k + 1], s - k);
                    float off = Mathf.Lerp(head, tail, t);
                    r.Add(p + inwards * (off + full * inner), p + inwards * (off + full * outer), c, c);
                }
            }
        }

        // =====================================================================================
        //  THE FORK OF THE STORM
        // =====================================================================================
        /// <summary>A place on the great fork that stands out of the drawn one: -1 and 1 its horns, 0 the point; <paramref name="along"/> from its neck to its ends.</summary>
        static Vector2 Tine(Vector2 neck, Vector2 d, int which, float along, float size)
        {
            Vector2 n = Across(d);
            float wide = .1f + .36f * Mathf.Pow(Mathf.Clamp01(along * 1.35f), .6f) - .07f * along * along;
            return neck + d * (size * along * (which == 0 ? 1.2f : 1.02f)) + n * (which * wide * size);
        }

        /// <summary>
        /// Two violet horns round the foe and the ivory point through it, and the rungs across both gaps. <paramref name="grown"/>: how far it has come out of the drawn one; <paramref name="heat"/>: 1 as
        /// a shock lands; <paramref name="since"/>: real seconds since that one, in which the rungs run from the neck to the ends.
        /// </summary>
        internal static void Fork(Ribbon r, Vector2 neck, Vector2 point, float grown, float size, float heat, float since, float clock, float fade)
        {
            if (grown <= .03f || fade <= .03f) return;
            Vector2 d = Axis(point - neck);
            for (int s = -1; s <= 1; s += 2)
            {
                float flip = d.x < 0f ? -s : s;
                Vector2 was = Tine(neck, d, s, 0f, size);
                // in three straight pieces, each thinner than the one before: a horn, and not a hoop
                for (int k = 1; k <= 3; k++)
                {
                    Vector2 to = Tine(neck, d, s, grown * k / 3f, size);
                    Strip(r, was, to, (.078f - .018f * (k - 1)) * size * fade, k == 3 ? .004f : (.078f - .018f * k) * size * fade, Faded(Ink, fade));
                    was = to;
                }
                was = Tine(neck, d, s, .03f, size);
                for (int k = 1; k <= 3; k++)
                {
                    Vector2 to = Tine(neck, d, s, grown * (k == 3 ? .95f : k / 3f), size);
                    float a = (.058f - .014f * (k - 1)) * size * fade, b = k == 3 ? .002f : (.058f - .014f * k) * size * fade;
                    Strip(r, was, to, a, b, Faded(Color.Lerp(Deep, Violet, .35f + .65f * heat), fade));
                    Vector2 n = Across(Axis(to - was)) * s;
                    Strip(r, was + n * (a * .45f), to + n * (b * .45f), a * .4f, b * .4f, Faded(heat > .35f ? White : Lilac, fade));
                    was = to;
                }
                // the rungs: all of them with a shock, one after the other from the neck; between shocks a single thin one that wanders
                int rungs = heat > .12f ? 5 : 1;
                for (int k = 0; k < rungs; k++)
                {
                    if (rungs > 1 && since < k * .022f) break;
                    float at = rungs > 1 ? .2f + .17f * k : .3f + .55f * Mathf.Repeat(Dice(Jump(clock, s * 3)) * .5f + .5f, 1f);
                    if (at > grown) continue;
                    Vector2 a = Tine(neck, d, s, at + .05f, size), b = Tine(neck, d, 0, at * .8f - .02f, size);
                    Bolt(r, a, b, Jump(clock, k * 7 + 5), 4, .06f * flip * (1f + heat), (.011f + .027f * heat) * size, fade);
                }
            }
        }

        // =====================================================================================
        //  A THUNDER PILLAR
        // =====================================================================================
        static readonly Color[] Spectrum = { KMath.Hex("#ff8ad0"), KMath.Hex("#ffd98a"), KMath.Hex("#8affd8"), KMath.Hex("#8ac8ff") };

        /// <summary>
        /// Ruler-straight from the sky to <paramref name="low"/>, and no softer at its edges than a blade. The ivory one ends in the point of a lance; a violet one in a horn, straight on the side away
        /// from the middle and ground off on the other. <paramref name="which"/>: -1, 0 or 1. <paramref name="half"/> is half its width.
        /// </summary>
        internal static void Pillar(Ribbon r, float x, float low, float high, float half, int which, float fade)
        {
            if (half < .004f || high - low < .1f || fade <= .03f) return;
            Color body = which == 0 ? Brass : Deep, face = which == 0 ? Ivory : Violet, heart = which == 0 ? White : Lilac;
            float point = Mathf.Min((which == 0 ? 2.3f : 3.4f) * half, (high - low) * .5f);
            Pane(-1f, 1f, .03f, Ink);
            Pane(-1f, 1f, 0f, body);
            if (which == 0) { Pane(-.74f, .74f, 0f, face); Pane(-.4f, .4f, 0f, heart); }
            else
            {
                // lit on the side of the lance
                Pane(which > 0 ? -1f : -.5f, which > 0 ? .5f : 1f, 0f, face);
                Pane(which > 0 ? -.86f : .3f, which > 0 ? -.3f : .86f, 0f, heart);
            }
            // the light broken up along its edges, a hair wide and as straight as the rest
            for (int i = 0; i < 4; i++)
            {
                float at = which == 0 ? (i < 2 ? -.87f + .09f * i : .78f + .09f * (i - 2)) : which * (-.22f + .2f * i);
                Pane(at - .032f, at + .032f, 0f, Faded(Spectrum[i], .85f));
            }

            void Pane(float a, float b, float rim, Color c)
            {
                c = Faded(c, fade);
                float l = x + a * half - rim, rr = x + b * half + rim;
                r.Break();
                r.Add(new Vector2(l, high), new Vector2(rr, high), c, c);
                // a pane that lies over the middle of the lance needs its corner there
                if (which == 0 && a < 0f && b > 0f)
                {
                    r.Add(new Vector2(l, Foot(a) - rim), new Vector2(rr, Foot(b) - rim), c, c);
                    r.Add(new Vector2(x, low - rim * 2f), new Vector2(x, low - rim * 2f), c, c);
                }
                else r.Add(new Vector2(l, Foot(a) - rim * 2f), new Vector2(rr, Foot(b) - rim * 2f), c, c);
            }

            float Foot(float side) => low + point * (which == 0 ? Mathf.Abs(side) : (1f - side * which) * .5f);
        }

        // =====================================================================================
        //  THE SOVEREIGN, FROM THE FRONT
        // =====================================================================================
        // Right halves, in metres from the middle of its mouth, looking straight at the viewer; the left is the mirror of them. Skull and antlers go up with the upper jaw, the beard down with the lower.
        static Vector2[] P(params float[] xy)
        {
            var p = new Vector2[xy.Length / 2];
            for (int i = 0; i < p.Length; i++) p[i] = new Vector2(xy[2 * i], xy[2 * i + 1]);
            return p;
        }

        internal static readonly Vector2 Eye = new(.57f, 1.25f);
        internal const float Lip = .36f;

        internal static readonly List<(Vector2[] pts, Color col)> Mane = new(), Mouth = new(), Skull = new(), Jaw = new(), UpperFangs = new(), LowerFangs = new();

        static RyujinStorm()
        {
            Color bone = KMath.Hex("#e9d9b4"), dusk = KMath.Hex("#32106a");
            var mane = P(0f, 2.3f, .3f, 2.72f, .46f, 2.16f, 1.02f, 2.62f, 1.02f, 2.02f, 1.86f, 2.16f, 1.46f, 1.6f, 2.42f, 1.42f, 1.66f, 1.04f, 2.5f, .58f, 1.62f, .5f, 2.24f, -.2f, 1.44f, -.08f, 1.74f, -.86f, 1f, -.5f, 0f, -.5f);
            Whole(Mane, mane, Night, .045f);
            Whole(Mane, Shrunk(mane, .87f, .2f), dusk, 0f);
            Both(Mane, P(1.02f, 2.02f, 1.3f, 1.72f, 1.7f, 2.04f, 1.18f, 1.9f), Deep);
            Both(Mane, P(1.3f, 1.42f, 1.5f, 1.16f, 2.26f, 1.38f, 1.56f, 1.42f), Deep);
            Both(Mane, P(1.38f, .86f, 1.5f, .58f, 2.32f, .6f, 1.62f, .88f), Deep);
            Both(Mane, P(1.3f, .26f, 1.34f, 0f, 2.08f, -.1f, 1.54f, .3f), Deep);

            Whole(Mouth, P(0f, .62f, .8f, .56f, 1.12f, .34f, 1.2f, 0f, 1.12f, -.34f, .8f, -.56f, 0f, -.62f), Ink, .02f);
            Whole(Mouth, P(0f, .3f, .46f, .26f, .7f, 0f, .46f, -.26f, 0f, -.3f), Night, 0f);
            Whole(Mouth, P(0f, .17f, .26f, .13f, .4f, 0f, .26f, -.13f, 0f, -.17f), dusk, 0f);

            // the antlers first: the skull sits over their roots
            Both(Skull, P(.46f, 1.7f, .58f, 2.1f, .84f, 2.46f, .8f, 3.06f, 1.06f, 2.66f, 1.38f, 2.9f, 1.9f, 3.42f, 1.66f, 2.78f, 1.96f, 2.5f, 1.44f, 2.46f, 1.02f, 2.1f, .8f, 1.64f), Ivory, .035f);
            Both(Skull, P(.62f, 1.7f, .82f, 2.08f, 1.2f, 2.44f, 1.6f, 2.84f, 1.9f, 3.42f, 1.66f, 2.78f, 1.96f, 2.5f, 1.44f, 2.46f, 1.02f, 2.1f, .8f, 1.64f), Brass);
            Whole(Skull, P(0f, 1.98f, .2f, 2.14f, .4f, 1.84f, .76f, 1.98f, .86f, 1.64f, 1.24f, 1.7f, 1.12f, 1.32f, 1.5f, 1.2f, 1.24f, .94f, 1.52f, .6f, 1.2f, .54f, 1.2f, .24f, .96f, .38f, .74f, .32f, .52f, .42f, .3f, .34f, 0f, .42f), Night, .04f);
            Whole(Skull, P(0f, 1.84f, .34f, 1.72f, .64f, 1.56f, .98f, 1.3f, 1.06f, .9f, 1.06f, .56f, .9f, .47f, .72f, .42f, .5f, .53f, .28f, .46f, 0f, .54f), Deep);
            Both(Skull, P(1.0f, 1.16f, 1.34f, 1.14f, 1.12f, .92f, 1.34f, .64f, 1.08f, .6f, .94f, .84f), Violet);
            Both(Skull, P(.86f, .9f, .98f, .62f, .78f, .5f, .6f, .6f, .62f, .84f), dusk);
            Whole(Skull, P(0f, 1.66f, .17f, 1.5f, .2f, 1.2f, .34f, 1.02f, .5f, .84f, .44f, .62f, .26f, .54f, 0f, .6f), Violet);
            // the wings of the nose, and a slit in each that runs up and out
            Both(Skull, P(.1f, 1.02f, .3f, 1.04f, .54f, .86f, .5f, .7f, .28f, .66f, .1f, .72f), Deep, .018f);
            Both(Skull, P(.14f, 1f, .3f, 1.02f, .52f, .86f, .3f, .92f), Lilac);
            Both(Skull, P(.17f, .78f, .34f, .86f, .46f, .8f, .3f, .74f), Ink);
            // plates of ivory down the bridge of the nose
            Whole(Skull, P(0f, 1.98f, .15f, 1.78f, 0f, 1.5f), Ivory);
            Whole(Skull, P(0f, 1.5f, .1f, 1.38f, 0f, 1.2f), Ivory);
            Whole(Skull, P(0f, 1.22f, .09f, 1.08f, .12f, .84f, 0f, .66f), Ivory, .016f);
            Both(Skull, P(0f, 1.0f, .1f, .96f, .12f, .84f, 0f, .66f), bone);
            Both(Skull, P(.2f, 1.2f, .46f, 1.38f, .9f, 1.5f, .88f, 1.2f, .56f, 1.04f), Ink);
            Both(Skull, P(.33f, 1.2f, .56f, 1.31f, .82f, 1.4f, .76f, 1.22f, .54f, 1.12f), White);
            Both(Skull, P(.54f, 1.3f, .62f, 1.24f, .58f, 1.14f, .52f, 1.2f), Ink);
            Both(Skull, P(.14f, 1.27f, .24f, 1.5f, .7f, 1.68f, 1.2f, 1.86f, .96f, 1.52f, .5f, 1.38f), Ivory, .022f);
            Both(Skull, P(.14f, 1.27f, .5f, 1.38f, .96f, 1.52f, 1.2f, 1.86f, .9f, 1.58f, .46f, 1.45f), Brass);
            Whole(Skull, P(0f, .5f, .3f, .43f, .52f, .5f, .74f, .4f, .96f, .46f, 1.2f, .32f, 1.2f, .24f, .96f, .38f, .74f, .32f, .52f, .42f, .3f, .34f, 0f, .42f), Lilac);

            Whole(Jaw, P(0f, -.42f, .3f, -.34f, .52f, -.44f, .78f, -.33f, 1f, -.32f, 1.26f, -.12f, 1.3f, -.48f, 1.58f, -.74f, 1.16f, -.86f, 1.18f, -1.28f, .78f, -1.14f, .62f, -1.62f, .34f, -1.34f, 0f, -1.94f), Night, .04f);
            Whole(Jaw, P(0f, -.54f, .3f, -.47f, .54f, -.56f, .8f, -.45f, 1.08f, -.44f, 1.06f, -.76f, .76f, -1f, .42f, -1.14f, 0f, -1.34f), Deep);
            Both(Jaw, P(1.06f, -.46f, 1.2f, -.3f, 1.2f, -.52f, 1.44f, -.72f, 1.08f, -.76f), Violet);
            Whole(Jaw, P(0f, -.74f, .34f, -.7f, .5f, -.84f, .3f, -1.06f, 0f, -1.16f), Violet);
            Both(Jaw, P(.5f, -1.08f, .74f, -1.02f, .62f, -1.46f), Deep);
            Whole(Jaw, P(0f, -1.3f, .2f, -1.26f, 0f, -1.8f), Lilac);
            Whole(Jaw, P(0f, -.5f, .3f, -.42f, .52f, -.52f, .78f, -.41f, 1f, -.4f, 1.24f, -.24f, 1.26f, -.12f, 1f, -.32f, .78f, -.33f, .52f, -.44f, .3f, -.34f, 0f, -.42f), Lilac);

            Fang(UpperFangs, P(.4f, .47f, .7f, .43f, .6f, .02f, .48f, -.36f), P(.56f, .45f, .7f, .43f, .6f, .02f, .48f, -.36f));
            Fang(UpperFangs, P(.15f, .42f, .31f, .4f, .22f, .1f), P(.23f, .41f, .31f, .4f, .22f, .1f));
            Fang(UpperFangs, P(.8f, .39f, 1f, .38f, .93f, -.02f), P(.9f, .385f, 1f, .38f, .93f, -.02f));
            Fang(LowerFangs, P(.26f, -.4f, .5f, -.46f, .42f, -.06f, .34f, .2f), P(.38f, -.43f, .5f, -.46f, .42f, -.06f, .34f, .2f));
            Fang(LowerFangs, P(.64f, -.42f, .84f, -.37f, .77f, .06f), P(.74f, -.395f, .84f, -.37f, .77f, .06f));
        }

        static void Fang(List<(Vector2[], Color)> to, Vector2[] whole, Vector2[] shade)
        {
            Both(to, whole, Ivory, .024f);
            Both(to, shade, Brass);
        }

        static Vector2[] Mirror(Vector2[] half)
        {
            var p = new Vector2[half.Length];
            for (int i = 0; i < p.Length; i++) p[i] = new Vector2(-half[half.Length - 1 - i].x, half[half.Length - 1 - i].y);
            return p;
        }

        static Vector2[] Shrunk(Vector2[] half, float by, float up)
        {
            var p = new Vector2[half.Length];
            for (int i = 0; i < p.Length; i++) p[i] = new Vector2(half[i].x * by, (half[i].y - up) * by + up);
            return p;
        }

        /// <summary>A shape across the middle, from its right half: the half begins and ends on the middle line. With a rim of ink under it.</summary>
        static void Whole(List<(Vector2[], Color)> to, Vector2[] half, Color c, float rim = 0f)
        {
            var other = Mirror(half);
            var all = new List<Vector2>(half);
            for (int i = 1; i < other.Length - 1; i++) all.Add(other[i]);
            Painted(to, all.ToArray(), c, rim);
        }

        static void Both(List<(Vector2[], Color)> to, Vector2[] half, Color c, float rim = 0f)
        {
            Painted(to, half, c, rim);
            Painted(to, Mirror(half), c, rim);
        }

        static void Painted(List<(Vector2[], Color)> to, Vector2[] p, Color c, float rim)
        {
            if (rim > 0f) to.Add((MeshKit.Grow(p, rim), Ink));
            to.Add((p, c));
        }
    }
}
