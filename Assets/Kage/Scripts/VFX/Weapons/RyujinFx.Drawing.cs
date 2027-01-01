using UnityEngine;

namespace Kage
{
    public sealed partial class RyujinFx
    {
        static readonly Color Ink = KMath.Hex("#0f0719"), Night = KMath.Hex("#1d0b38"), Deep = KMath.Hex("#4a1590"), Violet = KMath.Hex("#8f35ea"), Lilac = KMath.Hex("#d3a4ff"),
            Ivory = KMath.Hex("#fff3d4"), Brass = KMath.Hex("#c98a1e"), White = KMath.Hex("#fdf8ff"), Dull = KMath.Hex("#5a4a6b");

        /// <summary>Metres from the middle point out to a horn, in the drawing.</summary>
        const float Apart = .165f;

        /// <summary>The lightning jumps to a new way this often, a second.</summary>
        int Jump(int salt) => (int)(clock * 26f) * 13 + salt;

        // =====================================================================================
        //  THE THREE HORNS
        // =====================================================================================
        /// <summary>One of the outer two: ink, the dark of the braid, violet on the side away from the middle, and a cut facet of light.</summary>
        void Horn(Ribbon r, float a, float b, float head, float tail, float bulge, float width, float fade)
        {
            float out_ = head >= 0f ? 1f : -1f;
            Lane(r, a - .012f, b, head, tail, bulge, width + .015f, Cut.Horn, Faded(Ink, fade));
            Lane(r, a + .015f, b - .04f, head, tail, bulge, width, Cut.Horn, Faded(Deep, fade));
            Lane(r, a + .015f, b - .06f, head, tail, bulge, width, Cut.Horn, Faded(Violet, fade), out_ > 0f ? -.1f : -1f, out_ > 0f ? 1f : .1f);
            Lane(r, a + .03f, Mathf.Lerp(a, b, .5f), head, tail, bulge, width * .8f, Cut.Horn, Faded(Lilac, fade), out_ > 0f ? .5f : -.9f, out_ > 0f ? .9f : -.5f);
        }

        /// <summary>The middle one: a straight point of ivory with brass on one side.</summary>
        void Point(Ribbon r, float a, float b, float off, float width, float fade)
        {
            Lane(r, a, b, off, off, 0f, width + .015f, Cut.Horn, Faded(Ink, fade));
            Lane(r, a + .02f, b - .05f, off, off, 0f, width, Cut.Horn, Faded(Brass, fade));
            Lane(r, a + .02f, b - .1f, off, off, 0f, width, Cut.Horn, Faded(Ivory, fade), -.35f, .6f);
        }

        /// <summary>A thrust: the middle point ahead, a horn to either side of it that bows out and runs back into it, as the fork itself is made.</summary>
        void Thrust(Ribbon r, int from, int to, float size, float longest)
        {
            float left = to == 0 ? 0f : Left(path[0].frame, from, to);
            if (left <= 0f || !Trace(from - 1, false, longest)) return;
            float gone = length, grown = Mathf.Clamp01(gone / (longest * .4f)), wide = size * (.35f + .65f * grown) * (.35f + .65f * left), fade = Mathf.Min(1f, left * 1.8f);
            Along(path[0].grip, path[0].tip, Mathf.Min(longest, .55f + gone * 1.1f) * (.4f + .6f * left));
            float start = .12f / length;
            // they stand a hand wider than the drawn horns, so that they are seen beside them, and meet far behind over the braid
            for (int s = -1; s <= 1; s += 2) Horn(r, start, .9f, s * Apart * 1.12f * size, 0f, s * .115f * size, .056f * wide, fade);
            Point(r, 0f, 1f, 0f, .036f * wide, fade);
        }

        /// <summary>A sweep: the point outermost, then a gap, the horns inside it one shorter than the other, each on a round of its own. They run together behind.</summary>
        void Sweep(Ribbon r, int from, int to, float size, float longest)
        {
            float left = to == 0 ? 0f : Left(path[0].frame, from, to);
            if (left <= 0f || !Trace(from - 1, false, longest)) return;
            float grown = Mathf.Clamp01(length / (longest * .5f)), wide = size * grown * (.45f + .55f * left), end = .35f + .65f * left, fade = Mathf.Min(1f, left * 1.8f);
            Horn(r, .06f, end * .66f, -.3f * size, -.12f * size, 0f, .036f * wide, fade);
            Horn(r, .02f, end * .84f, -.155f * size, -.06f * size, 0f, .05f * wide, fade);
            Point(r, 0f, end, 0f, .042f * wide, fade);
        }

        // =====================================================================================
        //  THE LIGHTNING. Never without a blow that landed
        // =====================================================================================
        /// <summary>Thin and hard-cornered: ink, violet, and a white heart.</summary>
        static void Bolt(Ribbon r, Vector2 a, Vector2 b, int seed, int corners, float wild, float width, float fade)
        {
            Jag(r, a, b, seed, corners, wild, width + .017f, Faded(Ink, fade));
            Jag(r, a, b, seed, corners, wild, width, Faded(Violet, fade));
            Jag(r, a, b, seed, corners, wild, width * .42f, Faded(White, fade));
        }

        /// <summary>Where the points of the drawn fork are: -1 and 1 the horns, 0 the middle one.</summary>
        static Vector2 Tine(Vector2 neck, Vector2 point, int which, float along)
        {
            Vector2 d = point - neck;
            return neck + d * (which == 0 ? along : along * .74f) + Across(Axis(d)) * (which * Apart * Mathf.Lerp(.7f, 1f, along));
        }

        /// <summary>The claim has gone through him and on into the deck: what was in the points runs out along it, both ways.</summary>
        void Earthed(Vector2 at)
        {
            at = new Vector2(Kage.Pos.x + Facing * RyujinMoves.ClaimAhead, Kage.Floor + .06f);
            Beat("Ryujin earthed", 9, (r, u) =>
            {
                float left = 1f - u, far = .5f + 1.2f * Out(u);
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector2 end = at + new Vector2(s * far, .02f);
                    Bolt(r, at, end, Jump(s + (int)(u * 6f)), 7, .12f * left, .03f * left + .006f, 1f);
                    Bolt(r, at + new Vector2(s * far * .5f, 0f), at + new Vector2(s * far * .7f, .45f * left), Jump(s + 3), 3, .08f, .014f * left + .004f, 1f);
                }
            });
        }

        /// <summary>After a blow that landed: a rung in each gap of the fork, from horn to point.</summary>
        void Gaps(Ribbon r, Vector2 neck, Vector2 point, float left)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                // two rungs in each gap at first, then one
                Bolt(r, Tine(neck, point, s, .95f), Tine(neck, point, 0, .66f), Jump(s), 3, .05f, .013f * (.5f + .5f * left), Mathf.Min(1f, left * 2.4f));
                if (left > .5f) Bolt(r, Tine(neck, point, 0, .4f), Tine(neck, point, s, .5f), Jump(s + 5), 3, .045f, .01f, 1f);
            }
        }

        /// <summary>Somebody is in the air before him: one spark after the other runs from horn to horn of the drawn fork. It is thin and says only that the fork would find him now.</summary>
        void Beckon(Ribbon r, Vector2 neck, Vector2 point)
        {
            int beat = (int)(clock * 15f), side = beat % 2 == 0 ? 1 : -1;
            Vector2 d = Axis(point - neck), high = Tine(neck, point, side, 1.02f), low = Tine(neck, point, -side, 1.02f), over = point + d * .1f;
            // round the outside of the points, where the sky is behind it and not the ivory
            Bolt(r, high, over, Jump(beat), 3, .06f, .021f, 1f);
            Bolt(r, over, low, Jump(beat + 9), 3, .06f, .016f, 1f);
            Glitter(r, high, d, .16f + .08f * (beat % 3), Ink, White);
        }

        /// <summary>On the way up with the fork behind his head the storm goes into the horns: more of it the nearer he is to the blow.</summary>
        void Gather(Ribbon r, Vector2 neck, Vector2 point, float how)
        {
            Vector2 d = Axis(point - neck), n = Across(d), over = point + d * (.2f + .35f * how);
            for (int s = -1; s <= 1; s += 2)
            {
                Bolt(r, Tine(neck, point, s, 1f), Tine(neck, point, 0, .6f), Jump(s), 3, .05f, .012f + .008f * how, 1f);
                if (how > .45f) Bolt(r, Tine(neck, point, s, 1f), over + n * (s * .05f), Jump(s + 7), 4, .07f, .016f * how, 1f);
            }
        }

        /// <summary>The storm comes down where the points have gone into the deck: one bolt out of the sky, and what is left of it runs out along the deck to both sides.</summary>
        void Stormfall()
        {
            // the fight says so a moment before the drawing on show is the one with the points in the deck: the place is taken with the first picture of it
            float floor = Kage.Floor + .04f, x = float.NaN;
            float soft = GameFeel.reduceFlash ? .5f : 1f;
            Beat("Ryujin stormfall", 8, (r, u) =>
            {
                if (float.IsNaN(x)) x = Weapon(1f).x;
                Vector2 foot = new(x, floor);
                float fade = 1f - Smooth(.45f, 1f, u), thick = (.062f - .04f * u) * (.6f + .4f * soft);
                int seed = Jump(3);
                Vector2 top = foot + new Vector2(-.55f * Facing, 4.6f), mid = foot + new Vector2(.16f * Facing + .1f * Dice(seed), 2.3f);
                Bolt(r, top, mid, seed, 7, .17f, thick, fade);
                Bolt(r, mid, foot, seed + 3, 6, .13f, thick * .9f, fade);
                if (u < .5f) Bolt(r, mid, mid + new Vector2(.62f * Facing, -.72f), seed + 5, 4, .1f, thick * .4f, fade);
                float t = Out(Mathf.Clamp01(u / .4f));
                for (int s = -1; s <= 1; s += 2)
                    Bolt(r, foot, foot + new Vector2(s * 1.15f * t, .05f), seed + 11 * s, 6, .07f, .024f * (1f - .5f * u), fade);
            });
        }

        /// <summary>
        /// The mark of a blow: three points driven in side by side, and a rung of lightning in either gap. <paramref name="live"/>: without them.
        /// </summary>
        void Pierced(Vector2 at, Vector2 dir, float size, bool live)
        {
            Vector2 d = Axis(dir), n = Across(d);
            Beat("Ryujin pierced", 8, (r, u) =>
            {
                float grown = Out(Mathf.Clamp01(u / .28f)), gone = Smooth(.42f, 1f, u), fade = 1f - Smooth(.84f, 1f, u);
                Vector2 At(int s, float t) => at + d * (size * (Mathf.Lerp(-.26f, s == 0 ? .5f : .34f, t) + .1f * u)) + n * (s * size * Mathf.Lerp(.11f, .17f, t));
                for (int s = -1; s <= 1; s++)
                {
                    float from = gone * .8f, w = (s == 0 ? .042f : .05f) * size * (1f - .4f * gone);
                    Rimmed(r, At(s, from), At(s, Mathf.Max(from + .1f, grown)), s * .035f * size, w, .45f, Faded(Ink, fade), Faded(s == 0 ? u < .4f ? Ivory : Brass : u < .3f ? Violet : Deep, fade));
                    if (s != 0) Shard(r, At(s, Mathf.Lerp(from, 1f, .25f)), At(s, Mathf.Max(from + .1f, grown * .92f)), s * .035f * size, w * .5f, .4f, Faded(u < .5f ? Lilac : Violet, fade), s > 0 ? 0f : -1f, s > 0 ? 1f : 0f);
                }
                if (!live || u > .8f) return;
                for (int s = -1; s <= 1; s += 2)
                {
                    int seed = Jump(s * 3);
                    Bolt(r, At(s, .85f), At(0, .55f), seed, 3, .05f * size, .014f * size, fade);
                    if (size > 1.1f) Bolt(r, At(0, .75f), At(s, 1f) + n * (s * .2f * size) + d * (.12f * size), seed + 9, 4, .055f * size, .012f * size, fade);
                }
            });
        }

        /// <summary>
        /// Dragon's Claim, the one great discharge: the three horns go right through him, and from their points a bolt goes out in each direction the fork has, breaks once, and is gone.
        /// </summary>
        void Discharge(Vector2 at, Vector2 dir)
        {
            Vector2 d = Axis(new Vector2(dir.x, dir.y * .4f)), n = Across(d);
            float up = Facing;
            Pierced(at, d, 1.6f, true);
            Beat("Ryujin discharge", 8, (r, u) =>
            {
                float t = Out(Mathf.Clamp01(u / .3f)), fade = 1f - Smooth(.7f, 1f, u), thin = 1f - .6f * u;
                for (int s = -1; s <= 1; s++)
                {
                    int seed = Jump(s * 11);
                    Vector2 root = at + d * .34f + n * (s * .22f), knee = root + d * (.62f * t) + n * (s * .3f * t), end = knee + d * ((s == 0 ? .75f : .42f) * t) + n * (s * -.08f + .06f * Dice(seed));
                    Bolt(r, root, knee, seed, 5, .085f, .026f * thin, fade);
                    Bolt(r, knee, end, seed + 3, 4, .07f, .019f * thin, fade);
                    if (s != 0) Bolt(r, knee, knee + n * (s * .34f * t) + d * (.1f * t), seed + 5, 3, .05f, .013f * thin, fade);
                }
                // and home along the shaft, over his own hands' side of the fork
                if (u < .5f) Bolt(r, at - d * .1f + n * (.2f * up), at - d * .62f + n * (.1f * up), Jump(40), 4, .05f, .013f, fade);
            });
        }

        // =====================================================================================
        //  THE DRAGON
        // =====================================================================================
        // Its head from the side, looking along x, one metre from the mane to the nose. The two jaws turn about their corner.
        static readonly Vector2 Hinge = new(.34f, .02f);
        static readonly Vector2[] Skull = P(.34f, .02f, .45f, .1f, .57f, .1f, .61f, .0f, .66f, .11f, .77f, .115f, .82f, -.07f, .88f, .125f, .97f, .14f, 1.03f, .22f, .99f, .32f, .89f, .33f, .81f, .27f, .69f, .31f, .62f, .43f,
                .49f, .46f, .4f, .42f, .33f, .47f),
            Jaw = P(.34f, .02f, .45f, -.07f, .57f, -.1f, .62f, .01f, .67f, -.11f, .75f, -.12f, .8f, .04f, .85f, -.12f, .92f, -.13f, .93f, -.21f, .84f, -.27f, .7f, -.25f, .64f, -.45f, .55f, -.24f, .38f, -.2f, .24f, -.29f),
            Mane = P(.33f, .47f, .06f, .56f, .17f, .37f, -.13f, .34f, .07f, .19f, -.19f, .05f, .07f, .01f, -.08f, -.2f, .24f, -.29f),
            Antler = P(.42f, .44f, .34f, .66f, .17f, .8f, -.08f, .86f, -.26f, 1f), Tines = P(.34f, .66f, .43f, .82f, .42f, 1f), Brow = P(.17f, .8f, .16f, .95f, .07f, 1.1f),
            Whisker = P(.95f, .33f, 1.08f, .42f, 1.17f, .56f, 1.17f, .72f, 1.07f, .82f, .96f, .8f);
        // What is dark inside the lines: across the skull and across the jaw, a point below and one above it.
        static readonly Vector2[] SkullBody = P(.34f, .02f, .33f, .47f, .45f, .1f, .42f, .42f, .57f, .1f, .52f, .455f, .61f, .0f, .62f, .43f, .66f, .11f, .69f, .31f, .77f, .115f, .8f, .275f, .82f, -.07f, .85f, .3f, .88f, .125f, .89f, .33f,
                .97f, .14f, .99f, .32f, 1.03f, .22f, 1.03f, .22f),
            JawBody = P(.24f, -.29f, .34f, .02f, .38f, -.2f, .45f, -.07f, .55f, -.24f, .57f, -.1f, .64f, -.45f, .62f, .01f, .7f, -.25f, .67f, -.11f, .77f, -.26f, .75f, -.12f, .84f, -.27f, .8f, .04f, .89f, -.24f, .85f, -.12f, .93f, -.21f, .92f, -.13f);
        static readonly Vector2 ManeRoot = new(.28f, .1f);
        static readonly Vector2 EyeBack = new(.52f, .36f), EyeFront = new(.68f, .27f);

        static Vector2[] P(params float[] xy)
        {
            var p = new Vector2[xy.Length / 2];
            for (int i = 0; i < p.Length; i++) p[i] = new Vector2(xy[2 * i], xy[2 * i + 1]);
            return p;
        }

        static readonly Vector2[] Bent = new Vector2[24];

        /// <summary>
        /// The dragon's outline round the dark: ink, violet, and a white hair of a heart, the same light as the bolts but steady and three times as strong. <paramref name="corner"/> is where its jaws meet,
        /// <paramref name="open"/> half the degrees between them.
        /// </summary>
        void Dragon(Ribbon r, Vector2 corner, Vector2 along, float size, float open, float fade)
        {
            if (fade <= .03f) return;
            Vector2 up = Across(along) * Facing;
            float drop = -open * 1.35f;             // it is the lower jaw that falls open
            open *= .65f;
            Color dark = Faded(Night, fade);
            for (int i = 1; i < Mane.Length; i++) r.AddTriangle(Put(ManeRoot, 0f), Put(Mane[i - 1], 0f), Put(Mane[i], 0f), dark, dark, dark);
            r.AddTriangle(Put(SkullBody[1], open), Put(Hinge, 0f), Put(JawBody[0], drop), dark, dark, dark);
            Body(JawBody, drop);
            Body(SkullBody, open);
            for (int pass = 0; pass < 3; pass++)
            {
                float w = pass == 0 ? .037f : pass == 1 ? .024f : .0065f;
                Color c = Faded(pass == 0 ? Ink : pass == 1 ? Violet : White, fade);
                Line(Mane, 0f, .85f);
                Line(Antler, open * .6f, 1.35f);
                Line(Tines, open * .6f, 1f);
                Line(Brow, open * .6f, 1f);
                Line(Jaw, drop, 1.1f);
                Line(Skull, open, 1.2f);
                Line(Whisker, open, .7f);
                // the eye is the one thing of it that is full
                Vector2 a = Put(EyeBack, open), b = Put(EyeFront, open);
                Shard(r, a, b, -.02f * Facing * size, (pass == 0 ? .05f : pass == 1 ? .034f : .02f) * size, .4f, c);

                void Line(Vector2[] p, float turn, float thick)
                {
                    for (int i = 0; i < p.Length; i++) Bent[i] = Put(p[i], turn);
                    Kinked(r, Bent, p.Length - 1, w * thick * size, c, false);
                }
            }

            void Body(Vector2[] p, float turn)
            {
                r.Break();
                for (int i = 0; i < p.Length; i += 2) r.Add(Put(p[i], turn), Put(p[i + 1], turn), dark, dark);
            }

            Vector2 Put(Vector2 p, float turn)
            {
                Vector2 q = KMath.Rot(p - Hinge, turn);
                return corner + (along * q.x + up * q.y) * size;
            }
        }

        /// <summary>
        /// He hangs between the horns: the jaws come round him out of the neck of the fork, shut on him in five frames and are gone in two more; the hit-stop of the catch holds them. After that the bolts from horn to horn go on for as long as he
        /// is held.
        /// </summary>
        void Held(Ribbon r, Vector2 neck, Vector2 point, int since)
        {
            Vector2 d = Axis(point - neck);
            float shut = Out(Mathf.Clamp01(since / 5f));
            // it looks at him and not at the sky, however steep the shaft stands
            float steep = KMath.Ang(new Vector2(d.x * Facing, d.y));
            Vector2 looks = KMath.Dir(Mathf.Clamp(steep, -12f, 26f));
            looks.x *= Facing;
            // gone before the shaft is drawn back past his own head
            if (since < 7) Dragon(r, neck + d * .02f + looks * .02f, looks, 1.3f, Mathf.Lerp(40f, 17f, shut), 1f - Smooth(3f, 7f, since));
            Vector2 tip = Tine(neck, point, 0, 1f), over = tip + d * .12f;
            for (int s = -1; s <= 1; s += 2)
            {
                Bolt(r, Tine(neck, point, s, 1f), over, Jump(s), 4, .05f, .015f, 1f);
                Bolt(r, Tine(neck, point, s, .55f), Tine(neck, point, 0, .5f), Jump(s + 7), 3, .045f, .011f, 1f);
            }
        }

        /// <summary>The instant of the catch: two horns shut over the place from both sides, and a white splinter between them.</summary>
        void Snap(Vector2 at)
        {
            Beat("Ryujin snap", 6, (r, u) =>
            {
                float l = 1f - u;
                Glitter(r, at, Axis(new Vector2(Facing, .5f)), .7f * l, Ink, White);
            });
        }

        // =====================================================================================
        //  WITHOUT LIGHTNING
        // =====================================================================================
        /// <summary>On a guard the three points are bent apart and skid off it, dark.</summary>
        void Splayed(Vector2 at, Vector2 dir, float size)
        {
            Vector2 d = Axis(dir), n = Across(d);
            Beat("Ryujin splayed", 7, (r, u) =>
            {
                float t = Out(u), fade = 1f - Smooth(.5f, 1f, u);
                for (int s = -1; s <= 1; s++)
                {
                    Vector2 way = Axis(-d * .55f + n * (s == 0 ? .75f * Facing : s * 1.1f)), a = at + n * (s * .1f * size) + way * (.05f + .2f * t) * size;
                    Rimmed(r, a, a + way * (.34f * size * (1f - .4f * u)), s * .06f * size, .042f * size * (1f - .5f * u), .3f, Faded(Ink, fade), Faded(s == 0 ? Brass : Deep, fade));
                }
                if (u < .3f) Glitter(r, at, n, .3f * size * (1f - u / .3f), Ink, Ivory);
            });
        }

        /// <summary>A parry: the blow is taken between the two horns, which shut on it like a hand, and thrown back along the middle point. No lightning: nothing has landed.</summary>
        void Caught(Vector2 at, Vector2 toward, bool perfect)
        {
            Vector2 d = Axis(toward), n = Across(d);
            float size = perfect ? 1.25f : .95f;
            Beat("Ryujin parry", 8, (r, u) =>
            {
                float shut = Out(Mathf.Clamp01(u / .35f)), gone = Smooth(.5f, 1f, u), fade = 1f - Smooth(.84f, 1f, u);
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector2 root = at - d * (.2f * size) + n * (s * .1f * size), tip = at + d * (.36f * size) + n * (s * Mathf.Lerp(.46f, .2f, shut) * size);
                    root = Vector2.Lerp(root, tip, gone * .8f);
                    Rimmed(r, root, tip, s * -.13f * size * (1f - gone), .062f * size * (1f - .4f * gone), .38f, Faded(Ink, fade), Faded(Deep, fade));
                    Shard(r, root, tip, s * -.13f * size * (1f - gone), .058f * size * (1f - .4f * gone), .38f, Faded(Violet, fade), s > 0 ? 0f : -1f, s > 0 ? 1f : 0f);
                }
                float go = Out(u);
                Rimmed(r, at + d * (size * (-.1f + .35f * go)), at + d * (size * (.1f + .75f * go)), 0f, .045f * size * (1f - gone), .4f, Faded(Ink, fade), Faded(Ivory, fade));
                if (perfect && u < .6f) Glitter(r, at + d * .1f, d, .6f * (1f - u / .6f), Ink, White);
            });
        }

        /// <summary>The gold butt: two blunt rings of brass broken open, no point and no violet in it.</summary>
        void Knob(Vector2 at, Vector2 dir, float size, int frames)
        {
            float lean = KMath.Ang(Axis(dir));
            Beat("Ryujin butt", frames, (r, u) =>
            {
                float t = Out(u), fade = 1f - Smooth(.6f, 1f, u);
                for (int i = 0; i < 2; i++)
                {
                    float radius = size * (.12f + .1f * i + .12f * t), half = (62f - 14f * i) * (1f - .4f * u);
                    Vector2 c = at - Axis(dir) * (.06f * size) + Axis(dir) * (.14f * size * t);
                    Sickle(r, c, radius + .014f, lean - half - 6f, lean + half + 6f, .062f * size + .028f, Faded(Ink, fade));
                    Sickle(r, c, radius, lean - half, lean + half, .062f * size, Faded(i == 0 && u < .35f ? Ivory : Brass, fade));
                }
            });
        }

        /// <summary>A boot: three scales, one over the other.</summary>
        void Scales(Vector2 at, Vector2 dir, float size, int frames)
        {
            Vector2 d = Axis(dir), n = Across(d);
            float lean = KMath.Ang(d);
            Beat("Ryujin scales", frames, (r, u) =>
            {
                float t = Out(u), fade = 1f - Smooth(.55f, 1f, u);
                for (int s = -1; s <= 1; s++)
                {
                    Vector2 c = at + d * (size * (.1f * t - .08f * Mathf.Abs(s))) + n * (s * size * (.13f + .05f * t));
                    Sickle(r, c, size * .14f + .012f, lean - 84f, lean + 84f, size * .07f + .024f, Faded(Ink, fade));
                    Sickle(r, c, size * .14f, lean - 76f, lean + 76f, size * .07f, Faded(Dull, fade));
                }
            });
        }

        /// <summary>Guard: a dull line of ivory between the horns, where a blow will be taken.</summary>
        static void Barred(Ribbon r, Vector2 neck, Vector2 point)
        {
            Vector2 a = Tine(neck, point, -1, .95f), b = Tine(neck, point, 1, .95f), n = Axis(point - neck);
            Rimmed(r, a, b, -.05f, .014f, .5f, Ink, Dull, .01f);
        }

        /// <summary>A dash: three thin horns lie back from his heel, the middle one the longest.</summary>
        void Skim(Vector2 at, float way, float size)
        {
            Beat("Ryujin skim", 8, (r, u) =>
            {
                float t = Out(u), fade = 1f - Smooth(.5f, 1f, u);
                for (int s = 0; s < 3; s++)
                {
                    Vector2 a = at + new Vector2(way * size * (.06f + .3f * t + (s == 1 ? 0f : .1f)), .02f + .085f * s);
                    Rimmed(r, a, a + new Vector2(way * size * (s == 1 ? .75f : .5f) * (.5f + .5f * t), .02f * s), .025f * way * (s - 1), .021f * size * (1f - .5f * u), .22f, Faded(Ink, fade), Faded(s == 1 ? Brass : Violet, fade));
                }
            });
        }
    }
}
