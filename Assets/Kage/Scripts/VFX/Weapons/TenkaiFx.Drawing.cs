using UnityEngine;

namespace Kage
{
    public sealed partial class TenkaiFx
    {
        static readonly Color Ink = KMath.Hex("#0b0710"), Slate = KMath.Hex("#2b2534"), Gold = KMath.Hex("#ffc63f"), Amber = KMath.Hex("#c47a12"),
            White = KMath.Hex("#fdfcff"), Shade = KMath.Hex("#b9b6d6"), Dull = KMath.Hex("#6a6473"),
            Hot = KMath.Hex("#fff3c4"), Lilac = KMath.Hex("#8f86b8"), Ice = KMath.Hex("#9fe6ff"), Rose = KMath.Hex("#ffb4dc");

        // =====================================================================================
        //  THE TWO CUTS
        // =====================================================================================
        /// <summary>The cuts of a swing, each along the way its own point came: the white one lies under the black one where they cross.</summary>
        void Cuts(Ribbon r, bool black, bool white, int from, int meets, int to, float depth, float longest)
        {
            float left = to == 0 ? 1f : Left(path[0].frame, from, to, 5);
            if (left <= 0f) return;
            // it swells into the contact: a hair while the arm comes through, whole when the edge is there
            depth *= Mathf.Lerp(.3f, 1f, Mathf.Clamp01((path[0].frame - from + .5f) / Mathf.Max(1f, meets - from)));
            if (white && Trace(from - 1, true, longest)) Swung(r, true, depth * .86f, longest, left);
            if (black && Trace(from - 1, false, longest)) Swung(r, false, depth, longest, left);
        }

        /// <summary>
        /// One cut: its outer side lies on the way of the point, its body reaches in towards the hand, full behind the point and drawn out to nothing. A thin hot line runs in the edge. A blow that
        /// has landed is a third wider for the frames it holds.
        /// </summary>
        void Swung(Ribbon r, bool white, float depth, float longest, float left)
        {
            float grown = Mathf.Clamp01(length / (longest * .42f)), swell = landed && struck >= 0 ? 1.3f : 1f, w = depth * grown * swell * left * left, end = .35f + .65f * left, fade = Mathf.Min(1f, left * 2f);
            if (white)
            {
                Lane(r, 0f, end, .014f, .006f, 0f, w + .024f, Cut.Horn, Faded(Ink, fade * .92f), -1f, 0f);
                Lane(r, .012f, end * .97f, 0f, 0f, 0f, w, Cut.Horn, Faded(Shade, fade * .9f), -1f, 0f);
                Lane(r, .012f, end * .97f, 0f, 0f, 0f, w, Cut.Horn, Faded(White, fade), -.62f, 0f);
                // the prism in it: a cold hair and a warm one
                Lane(r, .05f, end * .8f, -w * .55f, -w * .3f, 0f, .008f, Cut.Rail, Faded(Ice, fade * .9f));
                Lane(r, .07f, end * .66f, -w * .78f, -w * .4f, 0f, .006f, Cut.Rail, Faded(Rose, fade * .8f));
                return;
            }
            Lane(r, 0f, end, .016f, .008f, 0f, w + .026f, Cut.Horn, Faded(Lilac, fade * .7f), -1f, 0f);      // so that the ink stands out before a night too
            Lane(r, .01f, end * .97f, 0f, 0f, 0f, w, Cut.Horn, Faded(Ink, fade), -1f, 0f);
            Lane(r, .03f, end * .8f, -w * .2f, -w * .1f, 0f, w * .5f, Cut.Horn, Faded(Slate, fade * .9f), -1f, 0f);
            Lane(r, .006f, end * .9f, -.012f, -.006f, 0f, .012f + .008f * left, Cut.Rail, Faded(Amber, fade));
            Lane(r, .006f, end * .82f, -.01f, -.005f, 0f, .006f + .006f * left, Cut.Rail, Faded(landed ? Hot : Gold, fade));
            Vein(r, .1f, end * .62f, -w * .42f, w * .13f, .006f, left, Faded(Gold, fade * .9f));
        }

        /// <summary>A thrust goes along its sword: a long needle from beside the point to far behind the hands, the black one's over the blade and the white one's under it.</summary>
        void Thrusts(Ribbon r, bool black, bool white, int from, int to, float depth, float longest)
        {
            float left = Left(path[0].frame, from, to, 5);
            if (left <= 0f) return;
            float gone = Mathf.Clamp01((path[0].frame - from + 1f) / 3f), run = longest * (.45f + .55f * gone) * (.4f + .6f * left), w = depth * (.45f + .55f * gone) * left * (landed ? 1.25f : 1f), fade = Mathf.Min(1f, left * 2f);
            if (white)
            {
                Along(path[0].leadGrip, path[0].lead + Axis(path[0].lead - path[0].leadGrip) * (.16f * left), run);
                Lane(r, 0f, 1f, 0f, 0f, 0f, w * .7f + .014f, Cut.Horn, Faded(Ink, fade));
                Lane(r, .015f, .97f, 0f, 0f, 0f, w * .7f, Cut.Horn, Faded(Shade, fade));
                Lane(r, .015f, .97f, 0f, 0f, 0f, w * .7f, Cut.Horn, Faded(White, fade), -.6f, .7f);
                Lane(r, .06f, .7f, -w * .5f, -w * .3f, 0f, .006f, Cut.Rail, Faded(Ice, fade));
            }
            if (!black) return;
            Along(path[0].grip, path[0].tip + Axis(path[0].tip - path[0].grip) * (.2f * left), run);
            Lane(r, 0f, 1f, 0f, 0f, 0f, w * .8f + .014f, Cut.Horn, Faded(Lilac, fade * .7f));
            Lane(r, .012f, .98f, 0f, 0f, 0f, w * .8f, Cut.Horn, Faded(Ink, fade));
            Lane(r, .02f, .8f, 0f, 0f, 0f, .02f * left + .004f, Cut.Rail, Faded(Amber, fade));
            Lane(r, .02f, .7f, 0f, 0f, 0f, .011f * left + .002f, Cut.Rail, Faded(landed ? Hot : Gold, fade));
        }

        static readonly Vector2[] Way = new Vector2[16];

        /// <summary>The gold in the cracks of the black one: a kinked hair, broken in two places. It shines once the blow has landed.</summary>
        void Vein(Ribbon r, float a, float b, float off, float wild, float width, float left, Color c)
        {
            if (b - a < .15f || wild < .006f) return;
            if (landed) width *= 1.4f;
            width *= left;
            // two cracks of unlike length with a few long kinks: a crack, not a scribble
            const int pieces = 2, corners = 4;
            for (int k = 0; k < pieces; k++)
            {
                float from = Mathf.Lerp(a, b, k / (float)pieces + .02f + .05f * Mathf.Abs(Dice(k + 4))), to = Mathf.Lerp(a, b, (k + .72f + .2f * Mathf.Abs(Dice(k + 9))) / pieces);
                for (int i = 0; i <= corners; i++)
                {
                    float s = Mathf.Lerp(from, to, Mathf.Clamp01((i + .42f * Dice(k * 13 + i * 3)) / corners)) * Steps;
                    int at = Mathf.Clamp((int)s, 0, Steps - 1);
                    Way[i] = Vector2.Lerp(line[at], line[at + 1], s - at) + Vector2.Lerp(side[at], side[at + 1], s - at) * (off + wild * 1.25f * Dice(k * 9 + i * 5));
                }
                Kinked(r, Way, corners, width, c, false);
            }
        }

        // =====================================================================================
        //  THE SIGN ON THE SWORDS
        // =====================================================================================
        /// <summary>A rift stands open and an answer is ready: the cracks of the black sword burn, and a light runs up the white one, faster as the time goes out.</summary>
        void Ready(Ribbon r, float much)
        {
            float beat = GameFeel.reduceFlash ? .8f : .75f + .25f * Mathf.Sin(clock * Mathf.Lerp(26f, 13f, _time));
            Vector2 a = Weapon(.1f), b = Weapon(.97f);
            Jag(r, a, b, 5, 9, .02f, .02f * much, Faded(Ink, much));
            Jag(r, a, b, 5, 9, .02f, .012f * much * beat, Faded(Gold, much));
            Jag(r, a, b, 5, 9, .02f, .005f * much, Faded(Hot, much));
            if (!OffWeapon(.08f, out var c) || !OffWeapon(1f, out var d)) return;
            float t = GameFeel.reduceFlash ? .5f : Mathf.Repeat(clock * Mathf.Lerp(4.2f, 2.4f, _time), 1f);
            Strip(r, c, d, .012f * much, .006f * much, Faded(Ice, much * .85f));
            Vector2 p = Vector2.Lerp(c, d, t), along = Axis(d - c);
            Rimmed(r, p - along * .16f, p + along * .16f, 0f, .026f * much * beat, .6f, Faded(Ink, much * .8f), Faded(White, much), .01f);
        }

        /// <summary>He holds a great blow back, or stands behind the crossed swords: light runs in along both edges from the points to the guards, the more the longer he waits. how: 0 to 1.</summary>
        void Gathered(Ribbon r, float how)
        {
            float much = .25f + .75f * Mathf.Clamp01(how), run = GameFeel.reduceFlash ? .5f : Mathf.Repeat(clock * (1.6f + 2.4f * how), 1f);
            Edge(Weapon(.06f), Weapon(1f), Gold, Hot);
            if (OffWeapon(.06f, out var c) && OffWeapon(1f, out var d)) Edge(c, d, White, White);

            void Edge(Vector2 guard, Vector2 point, Color lit, Color core)
            {
                Strip(r, Vector2.Lerp(point, guard, much), point, .004f, .03f * much, Faded(Ink, much));
                Strip(r, Vector2.Lerp(point, guard, much), point, .002f, .018f * much, Faded(lit, much));
                Vector2 p = Vector2.Lerp(point, guard, run), along = Axis(guard - point);
                Rimmed(r, p - along * .12f, p + along * .12f, 0f, .03f * much, .6f, Faded(Ink, .8f * much), Faded(core, much), .01f);
            }
        }

        /// <summary>The sever with two rifts open: the one line that runs from the first to the second, black under and white over, and is gone.</summary>
        void Horizon(Vector2 from, Vector2 way)
        {
            Beat("Tenkai horizon", 10, (r, u) =>
            {
                float cut = Out(Mathf.Clamp01(u / .25f)), gone = Smooth(.4f, 1f, u), fade = 1f - Smooth(.85f, 1f, u);
                Vector2 to = from + way * cut, start = from + way * (.8f * gone), n = Across(Axis(way)) * .04f;
                Half(r, start + n, to + n, .03f, .13f * (1f - .7f * gone), false, fade);
                Half(r, start - n, to - n, -.03f, .15f * (1f - .7f * gone), true, fade);
            });
        }

        /// <summary>What a Hanging Retreat leaves in the air: a hair where the cut will open, before it does.</summary>
        void Left(Ribbon r, float t)
        {
            Vector2 at = Kage.LeftAt, d = new Vector2(Facing * .5f, .86f), half = d * (.5f * Out(t));
            Rimmed(r, at - half, at + half, .05f * Facing, .012f + .012f * t, .5f, Faded(Ink, .5f + .5f * t), Faded(White, .4f + .6f * t), .012f);
        }

        /// <summary>One half of a cut in the air: a long splinter, black with a vein or white in a black rim.</summary>
        static void Half(Ribbon r, Vector2 a, Vector2 b, float bow, float width, bool ink, float fade)
        {
            width = Mathf.Min(width, (b - a).magnitude * .1f);         // always a cut, never a leaf
            if (ink)
            {
                Shard(r, a, b, bow, width + .008f, .4f, Faded(Ink, fade));
                Vector2 d = b - a, n = Across(d);
                if (width > .02f) Jag(r, a + d * .2f + n * .01f, a + d * .74f, 5, 6, width * .32f / Mathf.Max(.1f, d.magnitude), .008f + width * .06f, Faded(Gold, fade));
                return;
            }
            Rimmed(r, a, b, bow, width, .4f, Faded(Ink, fade), Faded(Shade, fade), .015f);
            Shard(r, a, b, bow, width, .4f, Faded(White, fade), -.5f, 1f);
        }

        /// <summary>
        /// The mark of a blow: the place itself is cut and the two sides of it slip past each other along the cut, black one way and white the other, with the open gap between them.
        /// </summary>
        void Parted(Vector2 at, Vector2 dir, float size, bool sparks)
        {
            // across the way it went for a cut; a thrust goes through
            Vector2 d = Axis(dir), n = Across(d) * Facing;
            Beat("Tenkai parted", 8, (r, u) =>
            {
                float grown = .62f + .38f * Out(Mathf.Clamp01(u / .22f)), slip = Out(u), gone = Smooth(.4f, 1f, u), fade = 1f - Smooth(.86f, 1f, u);
                float half = .46f * size * grown, gap = size * (.045f + .085f * slip), w = .07f * size * (1f - .75f * gone), go = .2f * size * slip;
                Half(r, at + n * gap - d * (half * (1f - .5f * gone) - go), at + n * gap + d * (half + go), .035f * size, w, true, fade);
                Half(r, at - n * gap - d * (half + go), at - n * gap + d * (half * (1f - .5f * gone) - go), -.035f * size, w * .8f, false, fade);
                if (size < 1.2f || !sparks || u < .12f) return;
                // flakes of the black one, gold on the break
                for (int i = 0; i < 5; i++)
                {
                    float a = (i - 2) * 34f;
                    Vector2 way = KMath.Rot(d, a + (i % 2 == 0 ? 0f : 180f)), p = at + way * (size * (.14f + .4f * Out(u))) - Vector2.up * (.16f * u * u);
                    float l = size * .055f * (1f - u * u);
                    Vector2 lie = KMath.Rot(way, 60f * u);
                    r.AddTriangle(p - Across(lie) * (l * .42f), p + Across(lie) * (l * .42f), p + lie * l * 1.35f, Faded(Ink, fade), Faded(Ink, fade), Faded(Gold, fade));
                }
            });
        }

        /// <summary>The mark of one sword: a single long cut through the place, black with its gold or white in its rim, and a short spark of the other colour across it.</summary>
        void Bitten(Vector2 at, Vector2 dir, float size, bool white)
        {
            Vector2 d = Axis(dir), n = Across(d);
            Beat("Tenkai bitten", 8, (r, u) =>
            {
                float grown = .6f + .4f * Out(Mathf.Clamp01(u / .2f)), gone = Smooth(.35f, 1f, u), fade = 1f - Smooth(.84f, 1f, u), half = .56f * size * grown, go = .22f * size * Out(u);
                Half(r, at - d * (half * (1f - .7f * gone) - go), at + d * (half + go), .05f * size * Facing, .085f * size * (1f - .8f * gone), !white, fade);
                if (u < .5f) Glitter(r, at, n, .36f * size * (1f - u / .5f), Ink, white ? Gold : White);
            });
        }

        // =====================================================================================
        //  THE RIFT'S OWN MOMENTS (the rift itself: Vfx.RiftFx)
        // =====================================================================================
        /// <summary>
        /// The Closing Cut. The cut goes level through the seam as wide as it strikes: the black half over it to one side, the white under it to the other. The seam is shorn in two, its ends run into the
        /// middle, and the last of it is one white point.
        /// </summary>
        void Closed(Vector2 at, Vector2 dir, float reach)
        {
            float way = dir.x >= 0f ? 1f : -1f;
            V.PrismSparks(at, 8, .9f);
            Beat("Tenkai closed", 8, (r, u) =>
            {
                float cut = Out(Mathf.Clamp01(u / .2f)), slip = Out(u), gone = Smooth(.42f, 1f, u), fade = 1f - Smooth(.88f, 1f, u);
                Vector2 d = new Vector2(way, .06f).normalized, n = Vector2.up;
                float half = reach * 1.5f, gap = .05f + .05f * slip, w = .1f * (1f - .7f * gone);
                Vector2 tail = at - d * half;
                Half(r, tail + n * gap + d * (half * 1.2f * gone), tail + n * gap + d * (2f * half * cut + .16f * slip), .05f * way, w, true, fade);
                Half(r, tail - n * gap + d * (half * .9f * gone - .1f * slip), tail - n * gap + d * (2f * half * cut * .94f), -.05f * way, w * .8f, false, fade);
                // the two ends of the seam, thrown apart along the cut and drawn in to it
                float high = 1.15f * (1f - Smooth(.1f, .7f, u));
                for (int s = -1; s <= 1; s += 2)
                    if (high > .05f) Seam(r, at + n * (s * (gap + .03f)) + d * (s * .14f * slip), at + n * (s * (gap + high)) + d * (s * .1f * slip), .13f * (1f - .5f * u), 3 + s, fade);
                if (u > .3f) Glitter(r, at, d, .8f * Mathf.Sin(Mathf.PI * Mathf.Clamp01((u - .3f) / .7f)), Ink, White);
            });
        }

        /// <summary>The cut a Hanging Retreat left opens: a white and a black one, crossed where he stood.</summary>
        void Hung(Vector2 at, Vector2 dir, float reach)
        {
            float way = dir.x >= 0f ? 1f : -1f;
            Beat("Tenkai hung", 8, (r, u) =>
            {
                float cut = Out(Mathf.Clamp01(u / .2f)), gone = Smooth(.35f, 1f, u), fade = 1f - Smooth(.86f, 1f, u), half = reach * 1.25f * (.35f + .65f * cut);
                Vector2 a = new Vector2(way * .5f, .86f), b = new Vector2(way * .8f, -.6f);
                Half(r, at - a * (half * (1f - .6f * gone)), at + a * half, .06f * way, .085f * (1f - .75f * gone), false, fade);
                Half(r, at - b * (half * (1f - .6f * gone)), at + b * half, -.06f * way, .095f * (1f - .75f * gone), true, fade);
            });
        }

        /// <summary>The Special out of the ground: one clean tear runs along the deck under him, and from it the air is torn up over the foe's head, black on the one side and white on the other.</summary>
        void Torn(Vector2 at)
        {
            float way = Facing;
            Beat("Tenkai torn", 8, (r, u) =>
            {
                // the deck: a single long lens, black in a gold lip, that opens the way he goes and runs shut
                float run = Out(Mathf.Clamp01(u / .3f)), shut = Smooth(.5f, 1f, u);
                Vector2 near = at + new Vector2(way * (-.75f + .7f * shut), .03f), end = at + new Vector2(way * Mathf.Lerp(.5f, 1.7f, run), .03f);
                Shard(r, near, end, 0f, .085f * (1f - shut) + .004f, .3f, Faded(Gold, 1f - shut));
                Shard(r, Vector2.Lerp(near, end, .03f), Vector2.Lerp(near, end, .97f), 0f, .06f * (1f - shut), .3f, Faded(Ink, 1f - shut));
                float up = Mathf.Lerp(.6f, 1f, Out(Mathf.Clamp01(u / .3f))), gone = Smooth(.4f, 1f, u), fade = 1f - Smooth(.86f, 1f, u), gap = .03f + .1f * Out(u);
                Vector2 foot = at + new Vector2(way * .8f, .05f + .9f * gone), top = at + new Vector2(way * 1.15f, .3f + 2.75f * up);
                Half(r, foot + Vector2.left * gap, top + Vector2.left * gap, .12f * way, .12f * (1f - .75f * gone), true, fade);
                Half(r, foot + Vector2.right * gap, top + Vector2.right * gap - Vector2.up * .2f, .12f * way, .09f * (1f - .75f * gone), false, fade);
            });
        }

        /// <summary>A torn piece of the black: straight up or down from the cut, jagged on both sides.</summary>
        internal static void Seam(Ribbon r, Vector2 a, Vector2 b, float width, int seed, float fade)
        {
            for (int pass = 0; pass < 2; pass++)
            {
                const int rows = 9;
                r.Break();
                for (int i = 0; i <= rows; i++)
                {
                    float t = i / (float)rows, w = width * Mathf.Pow(1f - t, .7f) * (1f + .3f * Dice(seed * 5 + i)) + (pass == 0 ? .016f : 0f);
                    Vector2 p = Vector2.Lerp(a, b, t) + Vector2.right * (.02f * Dice(seed + i * 3) * (1f - t));
                    Color c = Faded(pass == 0 ? Gold : Ink, fade);
                    r.Add(p + Vector2.left * w, p + Vector2.right * w, c, c);
                }
            }
        }

        /// <summary>The breach goes into the ground: the deck is parted before him, a low black lens with gold along its lips, and four plates of it stand up and fall.</summary>
        void Sundered(Vector2 at)
        {
            float way = Facing;
            Beat("Tenkai sundered", 8, (r, u) =>
            {
                float t = Out(Mathf.Clamp01(u / .35f)), gone = Smooth(.55f, 1f, u), fade = 1f - Smooth(.86f, 1f, u);
                Vector2 a = at + new Vector2(-way * .42f * t, .03f), b = at + new Vector2(way * 1.05f * t, .03f);
                Shard(r, a, b, 0f, .075f * (1f - gone), .3f, Faded(Gold, fade));
                Shard(r, Vector2.Lerp(a, b, .04f), Vector2.Lerp(a, b, .96f), 0f, .052f * (1f - gone), .3f, Faded(Ink, fade));
                for (int i = 0; i < 4; i++)
                {
                    float x = (i - 1f) * .26f + .06f, rise = Mathf.Sin(Mathf.PI * Mathf.Clamp01(u * 1.05f)), high = (.3f - .05f * Mathf.Abs(i - 1)) * rise;
                    Vector2 root = at + new Vector2(way * x * (.6f + .5f * t), .02f), top = root + new Vector2(way * (.05f + .06f * i) * rise, high);
                    if (high > .03f) Half(r, root, top, .02f * way, .05f * rise, i % 2 == 0, fade);
                }
            });
        }

        // =====================================================================================
        //  THE REST
        // =====================================================================================
        /// <summary>On a guard the black half stays on it and the white one is thrown back up over his head, still level with the cut it came in.</summary>
        void Turned(Vector2 at, Vector2 dir, float size)
        {
            Vector2 d = Axis(dir), back = Axis(-d + new Vector2(0f, .9f));
            Beat("Tenkai turned", 7, (r, u) =>
            {
                float t = Out(u), fade = 1f - Smooth(.55f, 1f, u);
                Vector2 n = Across(d) * Facing;
                Half(r, at - d * (.3f * size), at + d * (.06f * size), .02f, .06f * size * (1f - .6f * u), true, fade);
                Vector2 p = at + back * (.34f * size * t) + n * .05f, lie = KMath.Rot(d, Facing * 95f * t);
                Half(r, p - lie * (.26f * size), p + lie * (.26f * size), .04f, .05f * size * (1f - .5f * u), false, fade);
                if (u < .3f) Glitter(r, at, n, .36f * size * (1f - u / .3f), Ink, Gold);
            });
        }

        /// <summary>A parry: the two rails stand up before him and shut on the blow like a door. A perfect one is thrown open again, and the gap is there for an instant from top to bottom.</summary>
        void Shut(Vector2 at, Vector2 toward, bool perfect)
        {
            Vector2 d = Axis(new Vector2(toward.x, toward.y * .3f)), n = Across(d);
            float size = perfect ? 1.3f : 1f;
            Beat("Tenkai parry", 8, (r, u) =>
            {
                float shut = Out(Mathf.Clamp01(u / .25f)), again = perfect ? Out(Mathf.Clamp01((u - .25f) / .5f)) : 0f, gone = Smooth(.5f, 1f, u), fade = 1f - Smooth(.86f, 1f, u);
                float gap = size * (Mathf.Lerp(.24f, .05f, shut) + .15f * again), half = size * .44f * (1f - .35f * gone), w = .075f * size * (1f - .7f * gone);
                Half(r, at + d * gap - n * half, at + d * gap + n * (half * 1.05f), -.05f * size, w, true, fade);
                Half(r, at - d * gap - n * (half * .95f), at - d * gap + n * half, .05f * size, w * .8f, false, fade);
                if (u is > .12f and < .7f) Glitter(r, at, n, (perfect ? .62f : .42f) * (1f - (u - .12f) / .58f), Ink, perfect ? White : Gold);
            });
        }

        /// <summary>The hilt and the boots: one dull splinter that breaks in two, without gold or light.</summary>
        void Blunt(Vector2 at, Vector2 dir, float size, int frames)
        {
            Vector2 d = Axis(dir), n = Across(d);
            Beat("Tenkai blunt", frames, (r, u) =>
            {
                float t = Out(u), fade = 1f - Smooth(.55f, 1f, u);
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector2 a = at + n * (s * size * (.05f + .1f * t)) + d * (.1f * size * t), b = a + n * (s * .26f * size) - d * (.1f * size);
                    Rimmed(r, a, b, s * .04f * size, .046f * size * (1f - .5f * u), .3f, Faded(Ink, fade), Faded(s > 0 ? Slate : Dull, fade));
                }
            });
        }

        /// <summary>Guard: the two crossed, and a gold hair in the cracks of the black one.</summary>
        void Braced(Ribbon r)
        {
            Vector2 a = Weapon(.12f), b = Weapon(.96f);
            Jag(r, a, b, 3, 9, .012f, .014f, Ink);
            Jag(r, a, b, 3, 9, .012f, .006f, Amber);
        }

        /// <summary>A dash: the two of them flat over the deck behind him, the gap between.</summary>
        void Skim(Vector2 at, float way, float size)
        {
            Beat("Tenkai skim", 8, (r, u) =>
            {
                float t = Out(u), fade = 1f - Smooth(.5f, 1f, u), reach = size * (.45f + .45f * t);
                Vector2 a = at + new Vector2(way * size * (.06f + .3f * t), .02f), b = a + new Vector2(way * .1f, .12f);
                Half(r, a, a + new Vector2(way * reach, 0f), .02f * way, .034f * size * (1f - .5f * u), true, fade);
                Half(r, b, b + new Vector2(way * reach * .8f, .02f), .02f * way, .024f * size * (1f - .5f * u), false, fade);
            });
        }
    }
}
