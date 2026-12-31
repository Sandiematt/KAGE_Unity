using UnityEngine;

namespace Kage
{
    public sealed partial class TenkaiFx
    {
        static readonly Color Ink = KMath.Hex("#0b0710"), Slate = KMath.Hex("#2b2534"), Gold = KMath.Hex("#ffc63f"), Amber = KMath.Hex("#c47a12"),
            White = KMath.Hex("#fdfcff"), Shade = KMath.Hex("#b9b6d6"), Dull = KMath.Hex("#6a6473");

        // =====================================================================================
        //  THE TWO CUTS
        // =====================================================================================
        /// <summary>
        /// A swing: the ink outermost, then the gap, then the light, side by side all the way and cut off slanting at their ends, the light a little behind as the white rail is behind the black one.
        /// </summary>
        void Rails(Ribbon r, int from, int to, float size, float longest)
        {
            float left = to == 0 ? 0f : Left(path[0].frame, from, to);
            if (left <= 0f || !Trace(from - 1, false, longest)) return;
            float grown = Mathf.Clamp01(length / (longest * .45f)), w = size * grown * (.3f + .7f * left), end = .3f + .7f * left, fade = Mathf.Min(1f, left * 1.8f);
            // the gap opens as the two of them go thin
            float ink = -.02f * size, light = ink - (.155f + .04f * (1f - left)) * size;
            Lane(r, 0f, end, ink, ink, 0f, .062f * w, Cut.Rail, Faded(Ink, fade));
            Lane(r, .03f, end * .93f, ink, ink, 0f, .062f * w, Cut.Rail, Faded(Slate, fade), .1f, .62f);
            Vein(r, .05f, end * .8f, ink, .03f * w, .0085f * size, left, Faded(Gold, fade));
            Lane(r, .035f, end * .94f, light, light, 0f, .045f * w + .015f, Cut.Rail, Faded(Ink, fade));
            Lane(r, .045f, end * .92f, light, light, 0f, .045f * w, Cut.Rail, Faded(Shade, fade));
            Lane(r, .045f, end * .92f, light, light, 0f, .045f * w, Cut.Rail, Faded(White, fade), -.45f, 1f);
        }

        /// <summary>
        /// A thrust: the drawn sword is itself the gap. The black one runs back over it and the white one under it, from beside the points to far behind his hands.
        /// </summary>
        void Through(Ribbon r, int from, int to, float size, float longest)
        {
            float left = Left(path[0].frame, from, to);
            if (left <= 0f || !Trace(from - 1, false, longest)) return;
            float gone = length, w = size * Mathf.Clamp01(.3f + gone / (longest * .4f)) * (.3f + .7f * left), fade = Mathf.Min(1f, left * 1.8f);
            Along(path[0].grip, path[0].tip, Mathf.Min(longest, .8f + gone * 1.2f) * (.45f + .55f * left));
            float ink = .165f + .05f * (1f - left), light = -.155f - .05f * (1f - left);
            Lane(r, 0f, 1f, ink * .72f, ink, .03f, .056f * w, Cut.Rail, Faded(Ink, fade));
            Lane(r, .04f, .92f, ink * .72f, ink, .03f, .056f * w, Cut.Rail, Faded(Slate, fade), .1f, .62f);
            Vein(r, .08f, .8f, ink, .026f * w, .008f * size, left, Faded(Gold, fade));
            Lane(r, .04f, .93f, light * .72f, light, -.03f, .042f * w + .015f, Cut.Rail, Faded(Ink, fade));
            Lane(r, .05f, .91f, light * .72f, light, -.03f, .042f * w, Cut.Rail, Faded(Shade, fade));
            Lane(r, .05f, .91f, light * .72f, light, -.03f, .042f * w, Cut.Rail, Faded(White, fade), -.45f, 1f);
        }

        static readonly Vector2[] Way = new Vector2[16];

        /// <summary>The gold in the cracks of the black one: a kinked hair, broken in two places. It shines once the blow has landed.</summary>
        void Vein(Ribbon r, float a, float b, float off, float wild, float width, float left, Color c)
        {
            if (b - a < .15f || wild < .006f) return;
            if (landed) width *= 1.7f;
            // three cracks of unlike length, each with long and short kinks: a crack, not a wave
            const int pieces = 3, corners = 6;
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

        /// <summary>One half of a cut in the air: a long splinter, black with a vein or white in a black rim.</summary>
        static void Half(Ribbon r, Vector2 a, Vector2 b, float bow, float width, bool ink, float fade)
        {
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
                float grown = .3f + .7f * Out(Mathf.Clamp01(u / .22f)), slip = Out(u), gone = Smooth(.4f, 1f, u), fade = 1f - Smooth(.86f, 1f, u);
                float half = .46f * size * grown, gap = size * (.045f + .085f * slip), w = .07f * size * (1f - .75f * gone), go = .2f * size * slip;
                Half(r, at + n * gap - d * (half * (1f - .5f * gone) - go), at + n * gap + d * (half + go), .035f * size, w, true, fade);
                Half(r, at - n * gap - d * (half + go), at - n * gap + d * (half * (1f - .5f * gone) - go), -.035f * size, w * .8f, false, fade);
                if (size < 1.2f || !sparks) return;
                // flakes of the black one, gold on the break
                for (int i = 0; i < 5; i++)
                {
                    float a = (i - 2) * 34f;
                    Vector2 way = KMath.Rot(d, a + (i % 2 == 0 ? 0f : 180f)), p = at + way * (size * (.14f + .4f * Out(u))) - Vector2.up * (.16f * u * u);
                    float l = size * .1f * (1f - u * u);
                    Vector2 lie = KMath.Rot(way, 60f * u);
                    r.AddTriangle(p - Across(lie) * (l * .42f), p + Across(lie) * (l * .42f), p + lie * l * 1.35f, Faded(Ink, fade), Faded(Ink, fade), Faded(Amber, fade));
                }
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
                float high = .6f * (1f - Smooth(.1f, .7f, u));
                for (int s = -1; s <= 1; s += 2)
                    if (high > .05f) Seam(r, at + n * (s * (gap + .03f)) + d * (s * .14f * slip), at + n * (s * (gap + high)) + d * (s * .1f * slip), .075f * (1f - .5f * u), 3 + s, fade);
                if (u > .3f) Glitter(r, at, d, .8f * Mathf.Sin(Mathf.PI * Mathf.Clamp01((u - .3f) / .7f)), Ink, White);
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

        /// <summary>Guard: a gold hair in the gap of the hanging sword.</summary>
        void Braced(Ribbon r, Vector2 a, Vector2 b)
        {
            Jag(r, a, b, 3, 9, .012f, .016f, Ink);
            Jag(r, a, b, 3, 9, .012f, .007f, Amber);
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
