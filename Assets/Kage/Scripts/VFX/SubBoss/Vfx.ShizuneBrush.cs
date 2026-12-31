using System.Collections.Generic;
using Kage.CombatLab;
using UnityEngine;
using static Kage.ActOnePlaces;

namespace Kage
{
    /// <summary>
    /// A line laid out in equal steps, and what a brush leaves along it. Shizune writes with it, and the bell and the odachi of the two after her borrow the line. One buffer for all: whoever lays a line
    /// draws it before the next is laid. Nothing here allocates.
    /// </summary>
    internal static class Brush
    {
        internal const int Steps = 30;
        /// <summary>The line from its wet end to its dry one, and the way to its heavy side at each step.</summary>
        internal static readonly Vector2[] Line = new Vector2[Steps + 1], Side = new Vector2[Steps + 1];
        static readonly Vector2[] Raw = new Vector2[160];
        /// <summary>Metres of it.</summary>
        internal static float Length;

        internal static Color Fade(Color c, float a) => new(c.r, c.g, c.b, c.a * Mathf.Clamp01(a));
        internal static float Dice(int n) => Mathf.Repeat(Mathf.Sin(n * 127.1f + 11.7f) * 43758.547f, 1f);
        internal static float Smooth(float from, float to, float x)
        {
            float t = Mathf.Clamp01((x - from) / Mathf.Max(1e-5f, to - from));
            return t * t * (3f - 2f * t);
        }
        internal static float Out(float t) => 1f - (1f - t) * (1f - t) * (1f - t);
        static Vector2 Across(Vector2 v) => new(-v.y, v.x);

        // ------------------------------------------------------------------ laying a line
        /// <summary>The way a weapon went, newest first. The drawings of a swing are few and far apart: the corners are rounded off, then it is cut into equal steps. The heavy side is the outer one.</summary>
        internal static bool Way(List<Vector2> newestLast, Vector2 hand, float longest, float floor)
        {
            int n = Mathf.Min(newestLast.Count, Raw.Length);
            Length = 0f;
            if (n < 3) return false;
            for (int i = 0; i < n; i++) Raw[i] = newestLast[newestLast.Count - 1 - i];
            for (int pass = 0; pass < 22; pass++)
            {
                Vector2 before = Raw[0];
                for (int i = 1; i < n - 1; i++)
                {
                    Vector2 here = Raw[i];
                    Raw[i] = here * .5f + (before + Raw[i + 1]) * .25f;
                    before = here;
                }
            }
            for (int i = 0; i < n; i++) Raw[i].y = Mathf.Max(floor + .03f, Raw[i].y);
            float whole = 0f;
            for (int i = 1; i < n; i++) whole += (Raw[i] - Raw[i - 1]).magnitude;
            Length = Mathf.Min(whole, longest);
            if (Length < .08f) return false;
            int at = 1;
            float passed = 0f, piece = (Raw[1] - Raw[0]).magnitude;
            for (int k = 0; k <= Steps; k++)
            {
                float want = Length * k / Steps;
                while (passed + piece < want && at < n - 1) { passed += piece; at++; piece = (Raw[at] - Raw[at - 1]).magnitude; }
                Line[k] = Vector2.Lerp(Raw[at - 1], Raw[at], piece > 1e-5f ? (want - passed) / piece : 0f);
            }
            Sided();
            int mid = Steps / 3;
            if (Vector2.Dot(Side[mid], Line[mid] - hand) < 0f) for (int k = 0; k <= Steps; k++) Side[k] = -Side[k];
            return true;
        }

        /// <summary>From <paramref name="a"/> to <paramref name="b"/>, bent out by <paramref name="bow"/> to the left of its way. Its heavy side is that one.</summary>
        internal static void Straight(Vector2 a, Vector2 b, float bow)
        {
            Vector2 span = b - a, n = Across(span.normalized);
            Length = span.magnitude;
            for (int k = 0; k <= Steps; k++) { float t = k / (float)Steps; Line[k] = a + span * t + n * (4f * bow * t * (1f - t)); }
            Sided();
            if (bow < 0f) for (int k = 0; k <= Steps; k++) Side[k] = -Side[k];
        }

        /// <summary>A round, or a part of one, from one angle to another. The heavy side is the outer one.</summary>
        internal static void Round(Vector2 c, float rx, float ry, float from, float to)
        {
            Length = Mathf.Abs(to - from) * Mathf.Deg2Rad * (rx + ry) * .5f;
            for (int k = 0; k <= Steps; k++)
            {
                float a = Mathf.Lerp(from, to, k / (float)Steps) * Mathf.Deg2Rad;
                Line[k] = c + new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry);
                Side[k] = new Vector2(Mathf.Cos(a) / Mathf.Max(.02f, rx), Mathf.Sin(a) / Mathf.Max(.02f, ry)).normalized;
            }
        }

        static void Sided()
        {
            for (int k = 0; k <= Steps; k++) Side[k] = Across((Line[Mathf.Min(Steps, k + 1)] - Line[Mathf.Max(0, k - 1)]).normalized);
        }

        static void At(float t, out Vector2 p, out Vector2 n)
        {
            float s = Mathf.Clamp01(t) * Steps;
            int k = Mathf.Min(Steps - 1, (int)s);
            p = Vector2.Lerp(Line[k], Line[k + 1], s - k);
            n = Vector2.Lerp(Side[k], Side[k + 1], s - k);
        }

        // ------------------------------------------------------------------ what is drawn along it
        const int Hairs = 7;

        /// <summary>
        /// One stroke along the line: pressed down at its wet end, then so many hairs side by side. From <paramref name="splits"/> on they come apart and run dry one after the other, the middle ones last.
        /// <paramref name="width"/> is the whole width in metres, <paramref name="ends"/> how much of the line is still there.
        /// </summary>
        internal static void Stroke(Ribbon r, float width, float splits, float ends, int seed, Color ink, Color lit, float fade = 1f)
        {
            if (width < .004f || ends < .04f || fade <= .02f) return;
            const int n = 18;
            float hair = width / Hairs;
            for (int h = 0; h < Hairs; h++)
            {
                float mid = 1f - Mathf.Abs(h - (Hairs - 1) * .5f) / (Hairs * .5f);
                float end = ends * Mathf.Lerp(.66f + .22f * Dice(seed * 7 + h), 1f, mid * mid), split = Mathf.Min(splits * ends, end * .92f);
                float off = (h + .5f) * hair - width * .42f;                    // the heavy side is .58 of it
                var c = Fade(h == 0 ? lit : ink, fade);
                r.Break();
                for (int i = 0; i <= n; i++)
                {
                    float t = end * i / n, dry = Mathf.Clamp01((t - split) / Mathf.Max(.02f, end - split));
                    // a chisel at the wet end, set slanting
                    float press = Mathf.Clamp01((t + .008f) / (.045f + .05f * h / Hairs)), belly = Mathf.Pow(press, .6f) * (1f + .16f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t * 2.2f)));
                    float w = hair * .54f * (1f - dry * (.35f + .65f * dry));
                    At(t, out var p, out var side);
                    float o = off * belly * (1f + .10f * dry);
                    r.Add(p + side * (o - w * belly), p + side * (o + w * belly), c, c);
                }
            }
        }

        /// <summary>A line of one colour beside the line, pointed at both ends: the light on the cutting side.</summary>
        internal static void Hair(Ribbon r, float from, float to, float off, float half, Color c)
        {
            if (to - from < .03f || half < .0015f || c.a <= .02f) return;
            const int n = 16;
            r.Break();
            for (int i = 0; i <= n; i++)
            {
                float u = i / (float)n, w = half * Mathf.Min(1f, u * 7f) * Mathf.Pow(1f - u, .6f) + .0008f;
                At(Mathf.Lerp(from, to, u), out var p, out var side);
                r.Add(p + side * (off - w), p + side * (off + w), c, c);
            }
        }

        // ------------------------------------------------------------------ small things
        /// <summary>A drop: round at its foot, drawn out to a point against its way.</summary>
        internal static void Drop(Ribbon r, Vector2 p, Vector2 way, float size, Color c)
        {
            if (size < .004f || c.a <= .02f) return;
            Vector2 d = way.sqrMagnitude > 1e-6f ? way.normalized : Vector2.down, n = Across(d);
            int k = size > .06f ? 20 : 9;
            r.Break();
            for (int i = 0; i <= k; i++)
            {
                float t = i / (float)k, w = size * (t < .62f ? Mathf.Pow(t / .62f, 1.5f) : Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow((t - .62f) / .38f, 2f))));
                Vector2 at = p + d * (size * (3.1f * t - 2.1f));
                r.Add(at - n * w, at + n * w, c, c);
            }
        }

        /// <summary>A point at each end, widest at <paramref name="belly"/>.</summary>
        internal static void Splinter(Ribbon r, Vector2 a, Vector2 b, float bow, float half, float belly, Color c)
        {
            Vector2 span = b - a;
            if (half < .002f || c.a <= .02f || span.sqrMagnitude < 1e-5f) return;
            Vector2 n = Across(span.normalized);
            const int k = 10;
            r.Break();
            for (int i = 0; i <= k; i++)
            {
                float t = i / (float)k, w = half * (t < belly ? Mathf.Pow(t / belly, .7f) : Mathf.Pow((1f - t) / (1f - belly), .85f));
                Vector2 p = a + span * t + n * (4f * bow * t * (1f - t));
                r.Add(p - n * w, p + n * w, c, c);
            }
        }

        /// <summary>The light on an edge: two crossed splinters of ivory, each in an ink one.</summary>
        internal static void Spark(Ribbon r, Vector2 at, float turn, float size, Color ink, Color light)
        {
            if (size < .02f) return;
            for (int pass = 0; pass < 2; pass++)
                for (int s = 0; s < 2; s++)
                {
                    Vector2 d = KMath.Dir(turn + s * 90f) * (size * (s == 0 ? 1f : .56f));
                    if (pass == 0) Splinter(r, at - d * 1.16f, at + d * 1.16f, 0f, size * .13f + .014f, .5f, ink);
                    else Splinter(r, at - d * .92f, at + d * .92f, 0f, size * .085f, .5f, light);
                }
        }
    }

    /// <summary>The way her blade went, as one stroke of ink: wet and whole behind the point, dry at the end it began with.</summary>
    internal sealed class BrushTrail : DrawnCutTrail
    {
        readonly List<Vector2> _way = new(160);
        internal BrushTrail(Fighter f, Transform parent) : base("ShizuneBrush", parent, .27f, Vfx.BehindBoth(f, 4), f, MeshKit.Alpha) { }
        protected override float Lead => 3f;
        protected override bool Turns => true;
        /// <summary>The drawn weapon is only the blade: what it turns round is her hand.</summary>
        protected override Vector2 Hold(Fighter f) => HandR(f);

        protected override bool Edge(Fighter f, MoveDef m, HitWindow w, out Vector2 inner, out Vector2 outer)
        {
            inner = Weapon(f, .2f);
            outer = Weapon(f, .96f);
            return Vfx.BrushBlade(w);
        }

        protected override void DrawStroke(List<Section> secs, bool live)
        {
            _way.Clear();
            var w = Cutting ?? _last;
            if (Cutting != null) _red = owner.move?.id == ShizuneAbilities.CorrectionAnswer;
            float old = secs[^1].age, level = w == null ? 0f : w.level == HitLevel.High ? .92f : w.level == HitLevel.Mid && !w.launch ? .55f : 0f, height = secs[^1].b.y;
            bool thrust = w != null && w.strikeVector == StrikeVector.Thrust;
            _last = w;
            // A spinning cut is seen from its edge, which sags. One at the height of his head is ruled straight at that height: he ducks by it.
            foreach (var s in secs) _way.Add(new Vector2(s.b.x, Mathf.Abs(s.b.y - height) < 1.1f ? Mathf.Lerp(s.b.y, height, level) : s.b.y));
            if (thrust)
            {
                // the shaft hides the way of a thrust: the stroke lies along its under side, from the point to where the blow began
                Vector2 tip = secs[^1].b, back = (secs[^1].a - tip).normalized, under = Vector2.down * .115f;
                Brush.Straight(tip + under * .4f, tip + back * (2.1f * (1f - .25f * old)) + under, owner.facing * -.02f);
                for (int k = 0; k <= Brush.Steps; k++) if (Brush.Side[k].y > 0f) Brush.Side[k] = -Brush.Side[k];
            }
            else if (!Brush.Way(_way, HandR(owner), 3.3f, Floor(owner))) return;
            bool heavy = w != null && w.heavy, red = _red;
            float grown = Mathf.Clamp01(Brush.Length / .9f), left = 1f - old, wide = (heavy ? .245f : .165f) * grown * (.35f + .65f * left);
            int seed = (int)(secs[^1].t * 7f);
            Brush.Stroke(ribs[0], wide, .46f * left * left, 1f, seed, Vfx.Sumi, red ? Vfx.Shu : Vfx.Umber);
            if (red) Brush.Hair(ribs[0], .02f, .8f * left, wide * .30f, wide * .13f * left, Vfx.Shu);
            else Brush.Hair(ribs[0], .015f, .60f * left, wide * .40f, wide * .075f * left, Vfx.Paper);
        }
        HitWindow _last;
        bool _red;
    }
}
