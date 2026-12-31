using UnityEngine;

namespace Kage
{
    /// <summary>
    /// What the legendary three of Act III draw with (<see cref="NisshokuFx"/>, <see cref="RyujinFx"/>, <see cref="TenkaiFx"/>): the way of the weapon as one even line with a side to it, and a few shapes
    /// that all end in a point. Nothing here allocates while a move runs.
    /// </summary>
    public abstract class LegendaryWeaponFx : Vfx.RareWeaponFx
    {
        /// <summary>The way an end of the weapon came, newest first, in equal steps. <see cref="side"/> points away from his hands at each of them.</summary>
        protected const int Steps = 28;
        protected readonly Vector2[] line = new Vector2[Steps + 1], side = new Vector2[Steps + 1];
        /// <summary>Metres of it.</summary>
        protected float length;

        /// <summary>The frame of the move on which it last met somebody, and whether that blow landed clean.</summary>
        protected int struck = -1;
        protected bool landed;
        /// <summary>Real seconds since he took it up: what flickers goes by this, also through a hit-stop.</summary>
        protected float clock;

        public override void Equip() => Forget();
        public override void Unequip() { Forget(); base.Unequip(); }
        public override void MoveStart(MoveDef move) { base.MoveStart(move); Forget(); }
        public override void MoveEnd(MoveDef move, bool cut) { base.MoveEnd(move, cut); Forget(); }
        protected virtual void Forget() { struck = -1; landed = false; }

        public override void Tick(float dt, float real)
        {
            clock += real;
            base.Tick(dt, real);
        }

        protected void Met(bool clean) { struck = Kage.moveFrame; landed |= clean; }

        /// <summary>The sparks of every colour that the legendary weapons of the first two acts shed as well.</summary>
        protected void Prism(in HitInfo info, Vector2 at, bool strong)
        {
            if (info.w.sword) V.PrismSparks(at, info.crit ? 7 : strong ? 5 : 2, .7f);
        }

        protected static Color Faded(Color c, float a) => new(c.r, c.g, c.b, c.a * Mathf.Clamp01(a));
        protected static float Smooth(float from, float to, float x)
        {
            float t = Mathf.Clamp01((x - from) / Mathf.Max(1e-5f, to - from));
            return t * t * (3f - 2f * t);
        }
        /// <summary>A throw of the dice that is the same each time it is asked, -1 to 1.</summary>
        protected static float Dice(int n) => Mathf.Repeat(Mathf.Sin(n * 127.1f + 11.7f) * 43758.547f, 2f) - 1f;

        // =====================================================================================
        //  THE WAY OF THE WEAPON
        // =====================================================================================
        /// <summary>
        /// Fills <see cref="line"/> with the way since frame <paramref name="from"/>, no longer than <paramref name="longest"/>. False while there is too little of it. The frames of a swing are few and far
        /// between, and the hands stop and start: it is rounded off and then laid out in equal steps, so no corner and no bunching is left.
        /// </summary>
        protected bool Trace(int from, bool lead, float longest)
        {
            length = 0f;
            if (count == 0) return false;
            int n = Swept(from, lead);
            if (n < 6) return false;
            for (int pass = 0; pass < 14; pass++)
            {
                Vector2 before = arc[0];
                for (int i = 1; i < n - 1; i++)
                {
                    Vector2 here = arc[i];
                    arc[i] = here * .5f + (before + arc[i + 1]) * .25f;
                    before = here;
                }
            }
            float whole = 0f;
            for (int i = 1; i < n; i++) whole += (arc[i] - arc[i - 1]).magnitude;
            length = Mathf.Min(longest, whole);
            if (length < .12f) return false;
            int at = 1;
            float passed = 0f, piece = (arc[1] - arc[0]).magnitude;
            for (int k = 0; k <= Steps; k++)
            {
                float want = length * k / Steps;
                while (passed + piece < want && at < n - 1) { passed += piece; at++; piece = (arc[at] - arc[at - 1]).magnitude; }
                line[k] = Vector2.Lerp(arc[at - 1], arc[at], piece > 1e-5f ? (want - passed) / piece : 0f);
            }
            Vector2 hand = lead ? path[0].leadGrip : path[0].grip;
            int mid = Steps / 3;
            float turn = Vector2.Dot(Across(line[mid - 1] - line[mid + 1]), line[mid] - hand) >= 0f ? 1f : -1f;
            for (int k = 0; k <= Steps; k++) side[k] = Across(Axis(line[Mathf.Max(0, k - 2)] - line[Mathf.Min(Steps, k + 2)])) * turn;
            return true;
        }

        /// <summary>Fills <see cref="line"/> straight back along the weapon from its point: a thrust has gone that way, whatever the hands did on it.</summary>
        protected void Along(Vector2 grip, Vector2 tip, float metres)
        {
            Vector2 back = Axis(grip - tip), up = Across(back) * -Facing;
            length = metres;
            for (int k = 0; k <= Steps; k++) (line[k], side[k]) = (tip + back * (metres * k / Steps), up);
        }

        /// <summary>How much of a stroke is left at <paramref name="frame"/>: whole until <paramref name="to"/>, or three frames after it struck.</summary>
        protected float Left(int frame, int from, int to, int fade = 4)
        {
            if (struck >= from) to = Mathf.Min(to, struck + 3);
            return frame < from || frame > to ? 0f : Mathf.Clamp01((to - frame + 1f) / fade);
        }

        protected enum Cut
        {
            /// <summary>A point at both ends, fullest in the middle.</summary>
            Sickle,
            /// <summary>Full just behind its point, then drawn out.</summary>
            Horn,
            /// <summary>One width nearly all along; the ends are cut slanting, as the end of a blade is.</summary>
            Rail,
        }

        static float Full(Cut cut, float t) => cut switch
        {
            Cut.Sickle => Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Clamp01(t)), .72f),
            Cut.Horn => Mathf.Min(1f, t * 7f) * Mathf.Pow(1f - t, .85f),
            _ => Mathf.Min(1f, t * 8f) * Mathf.Min(1f, (1f - t) * 2.4f),
        };

        /// <summary>
        /// A stroke along <see cref="line"/> from share <paramref name="a"/> to <paramref name="b"/> of it. Its middle lies <paramref name="head"/> metres to the side at its newest end and
        /// <paramref name="tail"/> at its oldest, bent out by <paramref name="bulge"/>. Drawn from <paramref name="inner"/> to <paramref name="outer"/> of its half width.
        /// </summary>
        protected void Lane(Ribbon r, float a, float b, float head, float tail, float bulge, float width, Cut cut, Color c, float inner = -1f, float outer = 1f)
        {
            if (b - a < .04f || width < .002f || c.a <= .02f) return;
            const int n = 22;
            r.Break();
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n, s = (a + (b - a) * t) * Steps;
                int k = Mathf.Min(Steps - 1, (int)s);
                Vector2 p = Vector2.Lerp(line[k], line[k + 1], s - k), o = Vector2.Lerp(side[k], side[k + 1], s - k);
                float off = Mathf.Lerp(head, tail, t) + bulge * Mathf.Sin(Mathf.PI * t), w = width * Full(cut, t);
                r.Add(p + o * (off + w * inner), p + o * (off + w * outer), c, c);
            }
        }

        // =====================================================================================
        //  SHAPES
        // =====================================================================================
        /// <summary>A splinter of a blade: a point at each end, widest at <paramref name="belly"/> of its length, bent by <paramref name="bow"/>.</summary>
        protected static void Shard(Ribbon r, Vector2 a, Vector2 b, float bow, float width, float belly, Color c, float inner = -1f, float outer = 1f)
        {
            Vector2 span = b - a, n = Across(Axis(span));
            width = Mathf.Min(width, span.magnitude * .24f);            // one that has only begun is a short splinter and no diamond
            if (width < .002f || c.a <= .02f) return;
            const int steps = 12;
            r.Break();
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps, w = width * (t < belly ? Mathf.Pow(t / belly, .7f) : Mathf.Pow((1f - t) / (1f - belly), .85f));
                Vector2 p = a + span * t + n * (bow * 4f * t * (1f - t)), across = Across(Axis(span + n * (bow * 4f * (1f - 2f * t))));
                r.Add(p + across * (w * inner), p + across * (w * outer), c, c);
            }
        }

        /// <summary>The same with a dark rim round it.</summary>
        protected static void Rimmed(Ribbon r, Vector2 a, Vector2 b, float bow, float width, float belly, Color rim, Color c, float edge = .014f)
        {
            Vector2 d = Axis(b - a) * (edge * 2.4f);
            Shard(r, a - d, b + d, bow, width + edge, belly, rim);
            Shard(r, a, b, bow, width, belly, c);
        }

        /// <summary>A flash at a place: two splinters crossed, the long one along <paramref name="d"/>. For three frames.</summary>
        protected static void Glitter(Ribbon r, Vector2 at, Vector2 d, float size, Color rim, Color c)
        {
            if (size < .02f) return;
            Vector2 n = Across(d);
            Rimmed(r, at - n * (.27f * size), at + n * (.27f * size), 0f, .045f * size, .5f, rim, c);
            Rimmed(r, at - d * (.5f * size), at + d * (.72f * size), 0f, .06f * size, .42f, rim, c);
        }

        static readonly Vector2[] Corner = new Vector2[16];

        /// <summary>
        /// A jagged way from <paramref name="a"/> to <paramref name="b"/>: hard corners, no curve, drawn out to a point at its end and as thin where it starts. The same <paramref name="seed"/> gives
        /// the same way, so a rim, a body and a heart can lie on each other.
        /// </summary>
        protected static void Jag(Ribbon r, Vector2 a, Vector2 b, int seed, int corners, float wild, float width, Color c)
        {
            if (width < .002f || c.a <= .02f) return;
            corners = Mathf.Clamp(corners, 2, Corner.Length - 1);
            Vector2 span = b - a, n = Across(span);
            for (int i = 0; i <= corners; i++)
            {
                float t = i / (float)corners;
                if (i > 0 && i < corners) t += Dice(seed * 31 + i * 7) * .32f / corners;
                float off = i == 0 || i == corners ? 0f : (i % 2 == 0 ? 1f : -1f) * wild * (.55f + .45f * Dice(seed * 17 + i * 5));
                Corner[i] = a + span * t + n * off;
            }
            Kinked(r, Corner, corners, width, c, false);
        }

        /// <summary>A line with hard corners through <paramref name="p"/>[0 .. last], mitred, drawn out to a point at its ends or shut.</summary>
        protected static void Kinked(Ribbon r, Vector2[] p, int last, float width, Color c, bool shut)
        {
            r.Break();
            for (int i = 0; i <= last; i++)
            {
                Vector2 into = Axis(i > 0 ? p[i] - p[i - 1] : shut ? p[0] - p[last - 1] : p[1] - p[0]), on = Axis(i < last ? p[i + 1] - p[i] : shut ? p[1] - p[0] : p[last] - p[last - 1]);
                Vector2 n = Across(Axis(into + on));
                float t = i / (float)last, w = width * (shut ? 1f : i == 0 ? .3f : i == last ? .04f : Mathf.Lerp(1f, .7f, t)) / Mathf.Max(.55f, Vector2.Dot(n, Across(on)));
                r.Add(p[i] - n * w, p[i] + n * w, c, c);
            }
        }

        /// <summary>A sickle on a round, from one angle to another: its outer edge is the round itself, its inner one bites into it. <paramref name="inner"/> and <paramref name="outer"/>, 0 at the round
        /// to 1 at its full depth, choose a strip of it.</summary>
        protected static void Sickle(Ribbon r, Vector2 c, float radius, float from, float to, float depth, Color col, float inner = 1f, float outer = 0f)
        {
            if (Mathf.Abs(to - from) < 6f || radius < .01f || col.a <= .02f) return;
            const int n = 22;
            r.Break();
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n, w = depth * Full(Cut.Sickle, t);
                Vector2 d = KMath.Dir(Mathf.Lerp(from, to, t));
                r.Add(c + d * (radius - w * inner), c + d * (radius - w * outer), col, col);
            }
        }

        protected static void Disc(Ribbon r, Vector2 c, float radius, Color col)
        {
            if (radius < .008f || col.a <= .02f) return;
            const int n = 14;                               // slices from the left to the right
            r.Break();
            for (int i = 0; i <= n; i++)
            {
                float a = Mathf.PI * i / n;
                Vector2 h = new(-Mathf.Cos(a) * radius, Mathf.Sin(a) * radius);
                r.Add(c + new Vector2(h.x, -h.y), c + h, col, col);
            }
        }

        /// <summary>A round line of one width.</summary>
        protected static void Hoop(Ribbon r, Vector2 c, float radius, float half, Color col)
        {
            if (radius < .01f || half < .001f || col.a <= .02f) return;
            const int n = 36;
            r.Break();
            for (int i = 0; i <= n; i++)
            {
                Vector2 d = KMath.Dir(360f * i / n);
                r.Add(c + d * (radius - half), c + d * (radius + half), col, col);
            }
        }
    }
}
