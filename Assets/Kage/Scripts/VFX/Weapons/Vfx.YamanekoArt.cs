using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The claw marks of <see cref="NightProwlArt"/>: three at a time, and each stays open in the air where it was torn, until all shut on one frame (<see cref="Vfx.YamanekoShut"/>).
    /// </summary>
    internal sealed class YamanekoCage
    {
        internal struct Mark { public Vector2 a, b; public float bow, half, born; public bool behind; }
        internal readonly Mark[] all = new Mark[9];
        internal int n;
        internal float now, left = -1f;
        internal bool shut;

        internal void Leave() { if (left < 0f) left = now; }
    }

    /// <summary>The eyes in the dark. The art says on each of its frames where they are and how far open; nothing here has a clock but their going.</summary>
    internal sealed class YamanekoGaze
    {
        /// <summary>Between the two of them, where a dart began, and the way they look.</summary>
        internal Vector2 at, from, look;
        /// <summary>How large, how far the lids are open, how round the pupil is, and how much of the dart's trace is left, the last three 0 to 1.</summary>
        internal float size = 1f, open, wide, streak;
        internal float now, left = -1f;

        internal void Leave() { if (left < 0f) left = now; }
    }

    /// <summary>
    /// Night Prowl in pictures (docs/weapon-vfx/yamaneko.md): the claws' own curved strokes, violet-black with a silver rim, only longer, and the eyes of his gauntlets by themselves. Every line is
    /// one smooth curve that tapers to both ends: no corners, no branches and no torn shades, which are Tsubame's.
    /// </summary>
    public partial class Vfx
    {
        static readonly Color YamanekoInk = KMath.Hex("#160A22"), YamanekoMid = KMath.Hex("#5A1F96"), YamanekoViolet = KMath.Hex("#9A3CF0"), YamanekoSilver = KMath.Hex("#E6ECF8"),
            YamanekoGold = KMath.Hex("#F2B830"), YamanekoGoldHi = KMath.Hex("#FFF2AD"), YamanekoGoldLow = KMath.Hex("#A8651A");

        const float YamanekoFrame = 1f / 60f, YamanekoGoes = 6f * YamanekoFrame;
        /// <summary>What is left of a light where flashes are reduced.</summary>
        static float YamanekoHot => GameFeel.reduceFlash ? .4f : 1f;

        // =====================================================================================
        //  ONE CLAW MARK
        // =====================================================================================
        /// <summary>
        /// The stretch <paramref name="from"/> to <paramref name="to"/> (0 to 1) of a claw's way from a to b: one curve, widest a third along, a point at both ends wherever it is cut off.
        /// <paramref name="grow"/>: metres wider all along, for a rim.
        /// </summary>
        static void YamanekoClaw(Ribbon rib, Vector2 a, Vector2 b, float bow, float from, float to, float half, float grow, Color c)
        {
            if (to - from < .01f || c.a <= .01f || half + grow <= 0f) return;
            const int Segments = 18;
            Vector2 d = b - a, n = new Vector2(-d.y, d.x).normalized;
            rib.Break();
            for (int i = 0; i <= Segments; i++)
            {
                float s = Mathf.Lerp(from, to, i / (float)Segments), ends = Mathf.Clamp01(Mathf.Min(s - from, to - s) / .1f);
                float w = (half * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.PI * Mathf.Pow(s, .72f))), .8f) + grow) * Mathf.Sqrt(ends);
                Vector2 along = d + n * (Mathf.Cos(s * Mathf.PI) * Mathf.PI * bow), side = new Vector2(-along.y, along.x).normalized;
                Vector2 p = a + d * s + n * (Mathf.Sin(s * Mathf.PI) * bow);
                rib.Add(p - side * w, p + side * w, c, c);
            }
            rib.Break();
        }

        /// <summary>A mark that is open: a silver rim round violet-black, and one violet line in the depth of it.</summary>
        static void YamanekoOpen(Ribbon rib, Vector2 a, Vector2 b, float bow, float from, float to, float half, float alpha)
        {
            YamanekoClaw(rib, a, b, bow, from, to, half, .024f, YamanekoMid.WithA(.85f * alpha));
            YamanekoClaw(rib, a, b, bow, from, to, half, .011f, YamanekoSilver.WithA(alpha));
            YamanekoClaw(rib, a, b, bow, from, to, half, 0f, YamanekoInk.WithA(alpha));
            YamanekoClaw(rib, a, b, bow, from, to, half * .22f, 0f, YamanekoViolet.WithA(.9f * alpha));
        }

        // =====================================================================================
        //  THE CAGE
        // =====================================================================================
        /// <summary>The cage, with nothing in it yet (<see cref="YamanekoTear"/>). Its marks hang behind both fighters or before them.</summary>
        internal YamanekoCage YamanekoOpenCage(Fighter f)
        {
            const float Most = 9f;
            var cage = new YamanekoCage();
            int back = BehindBoth(f, 46);
            // its own six frames to go in: the art's let-go would run its clock to the end
            OwnedByNobody(() =>
            {
                for (int i = 0; i < 2; i++)
                {
                    bool behind = i == 0;
                    int order = behind ? back : Order + 44;
                    Track("YamanekoCageLight", AddHDR(1.5f), order, Most, (rib, u) => YamanekoMarks(rib, cage, behind, true, u * Most));
                    Track("YamanekoCage", MeshKit.Alpha, order + 1, Most, (rib, u) => YamanekoMarks(rib, cage, behind, false, u * Most));
                }
            });
            return cage;
        }

        static bool YamanekoMarks(Ribbon rib, YamanekoCage cage, bool behind, bool light, float now)
        {
            cage.now = now;
            float keep = cage.left < 0f ? 1f : 1f - (now - cage.left) / YamanekoGoes;
            if (cage.shut || keep <= 0f) return false;
            for (int i = 0; i < cage.n; i++)
            {
                ref readonly var m = ref cage.all[i];
                if (m.behind != behind) continue;
                float t = (now - m.born) * 60f, to = Mathf.Lerp(.66f, 1f, t / 2f);                  // most of it is there on the frame of the blow
                float fresh = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 2f) / 9f)), breath = .5f + .5f * Mathf.Sin(now * 4.2f + i * 1.9f);
                float half = m.half * (1f + .8f * fresh + .1f * breath) * keep;
                if (light) Strip(rib, m.a, m.b, 0f, to, half * 3f + .05f, YamanekoViolet.WithA(0f), YamanekoViolet.WithA((.3f + .08f * breath + .4f * fresh) * keep * YamanekoHot), 14, m.bow);
                else YamanekoOpen(rib, m.a, m.b, m.bow, 0f, to, half, keep);
            }
            return true;
        }

        /// <summary>
        /// Three more, side by side round <paramref name="at"/>: torn the way of <paramref name="way"/> degrees, <paramref name="apart"/> metres from one to the next, <paramref name="reach"/> to
        /// either side for the middle one.
        /// </summary>
        internal void YamanekoTear(YamanekoCage cage, Vector2 at, float way, float apart, float reach, float half, float bow, bool behind)
        {
            if (cage == null) return;
            Vector2 d = KMath.Dir(way), n = new(-d.y, d.x);
            for (int k = -1; k <= 1 && cage.n < cage.all.Length; k++)
            {
                Vector2 c = at + n * (k * apart) + d * (k == 0 ? .08f : -.04f);
                float r = reach * (k == 0 ? 1f : .84f);
                cage.all[cage.n++] = new YamanekoCage.Mark { a = c - d * r, b = c + d * r, bow = bow, half = half * (k == 0 ? 1.12f : .92f), born = cage.now, behind = behind };
            }
        }

        /// <summary>
        /// All of them shut on one frame, like zips: a silver point runs along each from where the claw went in, and leaves a hair that is gone at once. In real time, through the finisher's
        /// hit-stop.
        /// </summary>
        internal void YamanekoShut(YamanekoCage cage)
        {
            if (cage == null || cage.shut || cage.n == 0) return;
            cage.shut = true;
            const float Frames = 16f;
            static float Zip(float f) => KMath.Apply(Ease.InQuad, Mathf.Clamp01((f - 2f) / 8f));
            Dyn("YamanekoShut", MeshKit.Alpha, Order + 45, Frames * YamanekoFrame, true, (rib, u) =>
            {
                float f = u * Frames, z = Zip(f), seam = 1f - Mathf.Clamp01((f - 9f) / 6f);
                for (int i = 0; i < cage.n; i++)
                {
                    ref readonly var m = ref cage.all[i];
                    YamanekoClaw(rib, m.a, m.b, m.bow, 0f, z, .004f, .004f * seam, YamanekoSilver.WithA(.9f * seam));
                    YamanekoOpen(rib, m.a, m.b, m.bow, z, 1f, m.half * (1.3f - .5f * z), 1f);
                }
            });
            Dyn("YamanekoShutLight", AddHDR(1.9f), Order + 46, Frames * YamanekoFrame, true, (rib, u) =>
            {
                float f = u * Frames, z = Zip(f);
                if (f < 2f || z >= 1f) return;
                for (int i = 0; i < cage.n; i++)
                {
                    ref readonly var m = ref cage.all[i];
                    Vector2 d = m.b - m.a, n = new Vector2(-d.y, d.x).normalized;
                    GlintShape(rib, m.a + d * z + n * (Mathf.Sin(z * Mathf.PI) * m.bow), .2f, KMath.Ang(d), YamanekoSilver.WithA(.9f * YamanekoHot), YamanekoViolet.WithA(0f));
                }
            });
        }

        // =====================================================================================
        //  THE EYES
        // =====================================================================================
        /// <summary>A pair of cat's eyes behind both fighters, shut until the art opens them.</summary>
        internal YamanekoGaze YamanekoEyes(Fighter f)
        {
            const float Most = 9f;
            var gaze = new YamanekoGaze();
            int order = BehindBoth(f, 50);
            OwnedByNobody(() =>
            {
                Track("YamanekoEyesLight", AddHDR(1.3f), order, Most, (rib, u) => YamanekoPair(rib, gaze, true, u * Most));
                Track("YamanekoEyes", MeshKit.Alpha, order + 1, Most, (rib, u) => YamanekoPair(rib, gaze, false, u * Most));
            });
            return gaze;
        }

        /// <summary>From the middle of the pair to each, for eyes of this size.</summary>
        static float YamanekoApart(float size) => .66f * size;

        static bool YamanekoPair(Ribbon rib, YamanekoGaze g, bool light, float now)
        {
            g.now = now;
            float keep = g.left < 0f ? 1f : 1f - (now - g.left) / YamanekoGoes;
            if (keep <= 0f) return false;
            float open = g.open * keep;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector2 off = new(side * YamanekoApart(g.size), 0f), at = g.at + off;
                if (!light && g.streak > .02f)
                {
                    // the trace of a dart: one bowed hair behind each eye
                    float bow = .12f * side;
                    YamanekoClaw(rib, g.from + off, at, bow, 1f - g.streak, 1f, .03f * g.streak * keep, .008f, YamanekoInk.WithA(.8f * keep));
                    YamanekoClaw(rib, g.from + off, at, bow, 1f - g.streak, 1f, .02f * g.streak * keep, 0f, YamanekoGold.WithA(.85f * g.streak * keep));
                }
                if (open <= .02f) continue;
                if (light) rib.AddSoftBlob(at, .85f * g.size, .62f * g.size * open, YamanekoGold.WithA(.2f * open * YamanekoHot), .05f);
                else YamanekoEye(rib, at, side, g.size, open, g.wide, g.look);
            }
            return true;
        }

        /// <summary>
        /// One inked eye: an almond with its outer corner high, a dark lid, a pale ring round the pupil and the pupil an upright slit. <paramref name="side"/>: 1 is the right one.
        /// </summary>
        static void YamanekoEye(Ribbon rib, Vector2 at, int side, float size, float open, float wide, Vector2 look)
        {
            const float Long = .5f, High = .27f, Low = .17f;
            Vector2 d = KMath.Dir(15f);
            Vector2 n = new(-d.y * side, d.x);                          // up, and d outward
            d.x *= side;
            float up = High * size * open, low = Low * size * open, line = size * Mathf.Min(1f, open * 3f);
            YamanekoAlmond(rib, at, d, n, Long * size, up, low, .05f * line, YamanekoMid, YamanekoMid);
            YamanekoAlmond(rib, at, d, n, Long * size, up, low, .034f * line, YamanekoInk, YamanekoInk);
            YamanekoAlmond(rib, at, d, n, Long * size, up, low, 0f, YamanekoGoldLow, YamanekoGold);         // the lid shades the upper half

            Vector2 iris = at + n * ((up - low) * .5f) + new Vector2(look.x * .12f * size, look.y * .04f * size * open);
            float tall = (up + low) * .5f, round = Mathf.Min(.2f * size, tall * .96f);
            rib.AddSoftBlob(iris, round, tall * .92f, YamanekoGoldHi.WithA(.9f), .55f);

            // the slit, pointed above and below, upright however the eye leans
            const int Steps = 8;
            float half = Mathf.Lerp(.028f, .115f, wide) * size;
            rib.Break();
            for (int i = 0; i <= Steps; i++)
            {
                float s = i / (float)Steps, w = half * Mathf.Sin(s * Mathf.PI);
                Vector2 p = iris + Vector2.up * (Mathf.Lerp(-.9f, .9f, s) * tall), across = Vector2.right * w;
                rib.Add(p - across, p + across, YamanekoInk, YamanekoInk);
            }
            rib.Break();
            rib.AddSoftBlob(iris + new Vector2(.07f * size, .42f * tall), .035f * size, .035f * size * open, YamanekoSilver, .6f);

            // the corner drawn out, as with a brush
            Vector2 corner = at + d * (Long * size * .92f);
            YamanekoClaw(rib, corner, corner + d * (.34f * size) + n * (.13f * size), .03f * size * side, 0f, 1f, .03f * line, 0f, YamanekoMid);
            YamanekoClaw(rib, corner, corner + d * (.28f * size) + n * (.1f * size), .03f * size * side, 0f, 1f, .01f * line, 0f, YamanekoSilver);
        }

        static void YamanekoAlmond(Ribbon rib, Vector2 at, Vector2 d, Vector2 n, float half, float up, float low, float grow, Color above, Color below)
        {
            const int Steps = 14;
            rib.Break();
            for (int i = 0; i <= Steps; i++)
            {
                float s = i / (float)Steps, arch = Mathf.Sin(s * Mathf.PI);
                Vector2 p = at + d * ((2f * s - 1f) * (half + grow * 1.6f));
                rib.Add(p + n * (up * Mathf.Pow(Mathf.Max(0f, arch), .8f) + grow * Mathf.Sqrt(Mathf.Max(0f, arch))), p - n * (low * arch + grow * Mathf.Sqrt(Mathf.Max(0f, arch))), above, below);
            }
            rib.Break();
        }

        /// <summary>They catch the light as they open: one long glint over each.</summary>
        internal void YamanekoFlare(Vector2 at, float size)
        {
            const float Frames = 12f;
            Dyn("YamanekoFlare", AddHDR(1.8f), Order + 50, Frames * YamanekoFrame, false, (rib, u) =>
            {
                float pop = u < .2f ? .5f + 2.5f * u : 1f - KMath.Apply(Ease.InQuad, (u - .2f) / .8f);
                for (int side = -1; side <= 1; side += 2)
                    GlintShape(rib, at + new Vector2(side * YamanekoApart(size), .05f * size), size * (.75f + .5f * u) * pop, side * 15f, YamanekoGoldHi.WithA(.9f * pop * YamanekoHot), YamanekoGold.WithA(0f));
            });
        }

        // =====================================================================================
        //  THE RAKES
        // =====================================================================================
        /// <summary>
        /// Three claws go from a to b, side by side: whole by the second frame, and eaten up from where they began. <paramref name="frames"/> of real time, through the hit-stop of their blow.
        /// </summary>
        internal void YamanekoRake(Vector2 a, Vector2 b, float bow, float apart, float half, float frames)
        {
            Vector2 d = (b - a).normalized, n = new(-d.y, d.x);
            Dyn("YamanekoRake", MeshKit.Alpha, Order + 48, frames * YamanekoFrame, true, (rib, u) =>
            {
                float f = u * frames, to = Mathf.Lerp(.6f, 1f, f / 2f), from = KMath.Apply(Ease.InQuad, Mathf.InverseLerp(4f, frames, f)), w = half * (1f - .4f * u);
                for (int k = -1; k <= 1; k++)
                {
                    Vector2 off = n * (k * apart) + d * (k == 0 ? .1f : 0f);
                    float mine = k == 0 ? w * 1.1f : w * .86f;
                    YamanekoClaw(rib, a + off, b + off, bow, from, to, mine, 0f, YamanekoInk);
                    YamanekoClaw(rib, a + off, b + off, bow, from, to, mine * .6f, 0f, YamanekoViolet);
                    YamanekoClaw(rib, a + off, b + off, bow, from, to, mine * .22f, 0f, YamanekoSilver);
                }
            });
        }

        /// <summary>What the claws leave in the deck: three long scores side by side, foreshortened, alight for a moment and then dark.</summary>
        internal void YamanekoGouges(Fighter f, Vector2 at, float way)
        {
            const float Frames = 46f;
            Dyn("YamanekoGouges", MeshKit.Alpha, BehindBoth(f, 40), Frames * YamanekoFrame, false, (rib, u) =>
            {
                float t = u * Frames, to = Mathf.Lerp(.5f, 1f, t / 4f), left = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(26f, Frames, t)), glow = 1f - Mathf.Clamp01(t / 18f);
                for (int k = -1; k <= 1; k++)
                {
                    Vector2 a = at + new Vector2(way * (-.7f - .08f * k), .015f - .05f * k), b = at + new Vector2(way * (1.35f + (k == 0 ? .2f : 0f)), .005f - .07f * k);
                    YamanekoClaw(rib, a, b, 0f, 0f, to, .03f, .006f, YamanekoInk.WithA(.95f * left));
                    YamanekoClaw(rib, a, b, 0f, 0f, to, .013f, 0f, Color.Lerp(YamanekoMid, YamanekoSilver, glow).WithA(left));
                }
            });
        }
    }
}
