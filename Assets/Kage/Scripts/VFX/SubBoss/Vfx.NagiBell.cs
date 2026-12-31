using System.Collections.Generic;
using Kage.CombatLab;
using UnityEngine;
using static Kage.ActOnePlaces;

namespace Kage
{
    /// <summary>
    /// The bell's own shapes (docs/act3-subbosses-vfx.md): open lines of bronze that beat, with their echoes behind them. A ring is told by its shape before its colour: a plate on the deck with waves
    /// ahead of it, a hoop on end, a brow that is open below, and the note, which is a whole bell's mouth. Akari's rings are iron, shut, spiked, gold on black: nothing here has a tooth or a filled body
    /// but the note's rim.
    /// </summary>
    public partial class Vfx
    {
        internal static readonly Color BellInk = KMath.Hex("#101B17"), Bronze = KMath.Hex("#3E9C7C"), BronzeDeep = KMath.Hex("#1F5A49"), Patina = KMath.Hex("#CFF3DC"), BellGold = KMath.Hex("#D8952F"),
            BellCloth = KMath.Hex("#24332E"), Still = KMath.Hex("#E9ECE2");

        internal enum BellShape { Plate, Hoop, Brow, Note }

        /// <summary>
        /// A round line that is heavy on one side, or a part of one: <paramref name="heavy"/> is the angle of the heavy side, <paramref name="from"/> and <paramref name="to"/> where it opens. An open one
        /// ends in points.
        /// </summary>
        internal static void Hoop(Ribbon r, Vector2 c, float rx, float ry, float lean, float half, float thin, float heavy, float from, float to, Color col, float inner = -1f, float outer = 1f)
        {
            if (half < .0015f || rx < .01f || ry < .005f || col.a <= .02f || Mathf.Abs(to - from) < 4f) return;
            bool shut = Mathf.Abs(to - from) > 359f;
            const int n = 34;
            float cos = Mathf.Cos(lean * Mathf.Deg2Rad), sin = Mathf.Sin(lean * Mathf.Deg2Rad);
            r.Break();
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n, a = Mathf.Lerp(from, to, t) * Mathf.Deg2Rad, ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                float side = .5f + .5f * Mathf.Cos(a - heavy * Mathf.Deg2Rad), w = Mathf.Lerp(thin, half, side * side);
                if (!shut) w *= Mathf.Min(1f, Mathf.Sin(Mathf.PI * t) * 2.6f);
                Vector2 p = new(ca * rx, sa * ry), o = new Vector2(ca / rx, sa / ry).normalized;
                Vector2 Turned(Vector2 v) => c + new Vector2(v.x * cos - v.y * sin, v.x * sin + v.y * cos);
                r.Add(Turned(p + o * (w * inner)), Turned(p + o * (w * outer)), col, col);
            }
        }

        /// <summary>
        /// One ring of the bell in flight, <paramref name="way"/> its direction, <paramref name="age"/> seconds since it was struck. <paramref name="silent"/>: struck in the hush; the same shape in still
        /// grey, without an echo. <paramref name="his"/>: turned back at Nagi, white at its heart and its echoes gone over to the other side.
        /// </summary>
        internal static void BellRing(Ribbon r, BellShape shape, Vector2 at, float way, float age, bool silent, bool his)
        {
            if (shape == BellShape.Note) { BellNote(r, at, way, age, his); return; }
            float born = Brush.Out(Mathf.Clamp01((age + .02f) / .10f)), beat = silent ? 0f : Mathf.Sin(age * 62f), front = way > 0f ? 0f : 180f;
            Color body = silent ? Still : his ? Color.white : Bronze, light = silent ? Color.white : Patina;
            var (rx, ry, lean) = shape switch { BellShape.Plate => (.50f, .115f, 0f), BellShape.Hoop => (.165f, .41f, 0f), _ => (.42f, .235f, -13f * way) };
            float grow = Mathf.Lerp(.55f, 1f, born) * (1f + .035f * beat), half = shape == BellShape.Hoop ? .046f : .040f;
            (rx, ry) = (rx * grow, ry * (2f - Mathf.Lerp(.55f, 1f, born)) * (1f - .03f * beat));
            // echoes: the half of it that looks back, each thinner than the one before
            for (int e = 3; e >= 1 && !silent; e--)
            {
                float back = way * (.19f * e + .05f) * born, k = 1f - .15f * e;
                Vector2 c = at - new Vector2(back, shape == BellShape.Brow ? .02f * e : 0f);
                float a = shape == BellShape.Brow ? 90f : front + 180f, open = shape == BellShape.Brow ? 62f : 74f;
                Hoop(r, c, rx * k, ry * k, lean, .030f - .006f * e, .010f, a, a - open, a + open, BellInk);
                Hoop(r, c, rx * k, ry * k, lean, .016f - .004f * e, .003f, a, a - open + 5f, a + open - 5f, his ? Patina : Bronze);
            }
            if (shape == BellShape.Brow)
            {
                // an eyebrow: open below, so there is a way under it
                Vector2 c = at + Vector2.down * .10f;
                Hoop(r, c, rx, ry * 1.25f, lean, half + .034f, .02f, 90f, -14f, 194f, BellInk);
                Hoop(r, c, rx, ry * 1.25f, lean, half + .012f, .004f, 90f, -8f, 188f, body);
                Hoop(r, c, rx, ry * 1.25f, lean, half + .008f, .002f, 90f, 16f, 164f, light, .30f, .72f);
                Hoop(r, c, rx * .62f, ry * .62f, lean, .030f, .012f, 90f, 0f, 180f, BellInk);
                Hoop(r, c, rx * .62f, ry * .62f, lean, .015f, .004f, 90f, 6f, 174f, body);
                return;
            }
            Hoop(r, at, rx, ry, lean, half + .024f, .026f, front, 0f, 360f, BellInk);
            Hoop(r, at, rx, ry, lean, half, .011f, front, 0f, 360f, body);
            Hoop(r, at, rx, ry, lean, half, .010f, front, front - 78f, front + 78f, light, .25f, .75f);
            if (his) Hoop(r, at, rx * .66f, ry * .70f, lean, .024f, .012f, front, 0f, 360f, BellInk);
            if (shape != BellShape.Plate) return;
            // it pushes the waves of Nagi's hem before it, one tier over the next
            for (int k = 0; k < 3; k++)
            {
                float u = Mathf.Repeat(age * 2.6f + k / 3f, 1f), size = .135f * Mathf.Sin(Mathf.PI * u) + .01f;
                Vector2 c = new(at.x + way * (rx + .08f + .50f * u), at.y - .125f);
                Hoop(r, c, size, size * 1.15f, 0f, .024f, .016f, 90f, 0f, 180f, BellInk);
                Hoop(r, c, size, size * 1.15f, 0f, .011f, .005f, 90f, 6f, 174f, body);
            }
        }

        /// <summary>The One Note: the mouth of the bell itself, as high as three men. A rim of dark bronze with its studs between two lines of gold, and the air behind it rung out in long bows.</summary>
        static void BellNote(Ribbon r, Vector2 at, float way, float age, bool his)
        {
            float born = Brush.Out(Mathf.Clamp01((age + .02f) / .13f)), beat = Mathf.Sin(age * 58f), front = way > 0f ? 0f : 180f;
            float rx = .50f * born * (1f + .03f * beat), ry = 1.70f * Mathf.Lerp(.30f, 1f, born);
            Color light = his ? Color.white : Patina;
            for (int e = 4; e >= 1; e--)
            {
                Vector2 c = at - new Vector2(way * (.30f * e + .06f * beat * e) * born, 0f);
                float k = 1f - .075f * e, a = front + 180f;
                Hoop(r, c, rx * k, ry * k, 0f, .056f - .008f * e, .012f, a, a - 78f, a + 78f, BellInk);
                Hoop(r, c, rx * k, ry * k, 0f, .034f - .006f * e, .003f, a, a - 73f, a + 73f, e % 2 == 0 ? BronzeDeep : Bronze);
            }
            Hoop(r, at, rx, ry, 0f, .150f, .085f, front, 0f, 360f, BellInk);
            Hoop(r, at, rx, ry, 0f, .122f, .060f, front, 0f, 360f, BronzeDeep);
            Hoop(r, at, rx, ry, 0f, .122f, .060f, front, 0f, 360f, BellGold, .74f, 1f);
            Hoop(r, at, rx, ry, 0f, .122f, .060f, front, 0f, 360f, BellGold, -1f, -.78f);
            Hoop(r, at, rx, ry, 0f, .122f, .060f, front, front - 84f, front + 84f, light, .34f, .60f);
            // the studs of the bell's shoulder run round it
            for (int i = 0; i < 18; i++)
            {
                float a = (i * 20f + age * 150f * way) * Mathf.Deg2Rad, side = .5f + .5f * Mathf.Cos(a - front * Mathf.Deg2Rad);
                Vector2 p = at + new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry);
                float s = Mathf.Lerp(.022f, .050f, side);
                Blot(r, p, s + .014f, BellInk);
                Blot(r, p, s, his ? Color.white : BellGold);
            }
            if (his) Hoop(r, at, rx * .56f, ry * .86f, 0f, .045f, .02f, front, 0f, 360f, BellInk);
            if (his) Hoop(r, at, rx * .56f, ry * .86f, 0f, .026f, .008f, front, 0f, 360f, Color.white);
        }

        /// <summary>The air before the bell takes the shape of the ring that is coming: small, where it will be born.</summary>
        static void BellHint(Ribbon r, BellShape shape, Vector2 at, float way, float u, bool silent)
        {
            var (rx, ry, lean) = shape switch { BellShape.Plate => (.34f, .072f, 0f), BellShape.Hoop => (.10f, .27f, 0f), _ => (.28f, .17f, -13f * way) };
            float k = .72f + .28f * u, w = .013f + .012f * u;
            Color c = silent ? Still : Bronze;
            float from = shape == BellShape.Brow ? 184f : 360f, to = shape == BellShape.Brow ? -4f : 0f;         // whole from its first frame: half a hoop is a brow
            if (shape == BellShape.Brow) at += Vector2.down * .05f;
            Hoop(r, at, rx * k, ry * k, lean, w + .017f, .022f, 90f, shape == BellShape.Brow ? 187f : 360f, shape == BellShape.Brow ? -7f : 0f, BellInk);
            Hoop(r, at, rx * k, ry * k, lean, w, .007f, 90f, from, to, c);
        }

        /// <summary>The bronze is struck: two bows go out from it over <paramref name="open"/> degrees to each side, the palm is white, and green flakes come off. Before a ring they are narrow, so that
        /// nothing round is seen beside it.</summary>
        internal void BellStruck(Vector2 at, Vector2 palm, float way, float size, bool flakes, float open = 112f)
        {
            Dyn("NagiStruck", MeshKit.Alpha, Order + 48, .26f, false, (r, u) =>
            {
                float go = Brush.Out(u), left = 1f - Brush.Smooth(.25f, 1f, u);
                for (int k = 0; k < 2 && left > .14f; k++)
                {
                    float grown = size * (.30f + (.50f + .34f * k) * go), a = way > 0f ? 0f : 180f;
                    Hoop(r, at, grown, grown * 1.12f, 0f, .036f * left, .010f * left, a, a - open - 6f, a + open + 6f, BellInk);
                    Hoop(r, at, grown, grown * 1.12f, 0f, .020f * left, .003f * left, a, a - open, a + open, k == 0 ? Patina : Bronze);
                }
                Brush.Spark(r, palm, 12f, size * .62f * (1f - Brush.Smooth(0f, .6f, u)), BellInk, Color.white);
            });
            if (flakes) BellFlakes(at, way, 6, size);
        }

        /// <summary>Flakes of verdigris, that turn as they fall.</summary>
        void BellFlakes(Vector2 at, float way, int count, float size)
        {
            Dyn("NagiFlakes", MeshKit.Alpha, Order + 40, .62f, false, (r, u) =>
            {
                float t = u * .62f;
                for (int i = 0; i < count; i++)
                {
                    float k = Brush.Dice(i * 3 + 2);
                    Vector2 p = at + new Vector2(way * (.12f + (1.3f * k - .35f) * t) * size + (k - .5f) * .3f, .10f + (1.1f * Brush.Dice(i + 9) - .2f) * t - 3.4f * t * t), d = KMath.Dir(i * 70f + 420f * t);
                    float s = (.034f + .03f * k) * (1f - u * u);
                    Brush.Splinter(r, p - d * (s * 1.7f), p + d * (s * 1.7f), 0f, s * .75f + .010f, .4f, BellInk);
                    Brush.Splinter(r, p - d * (s * 1.3f), p + d * (s * 1.3f), 0f, s * .6f, .4f, i % 2 == 0 ? Bronze : Patina);
                }
            });
        }

        /// <summary>A blow of the bell on a body. Bare, it rings; wound in cloth it is a thud: threads of the cloth and nothing round.</summary>
        internal void BellBlow(Vector2 p, Vector2 d, float size, bool bound)
        {
            float way = d.x >= 0f ? 1f : -1f;
            if (!bound) { BellStruck(p, p, way, size, true); return; }
            Dyn("NagiThud", MeshKit.Alpha, Order + 48, .24f, true, (r, u) =>
            {
                float go = Brush.Out(u), left = 1f - u;
                for (int i = 0; i < 8; i++)
                {
                    Vector2 lie = KMath.Dir(i * 45f + 14f), a = p + lie * (size * (.12f + .28f * go));
                    Brush.Splinter(r, a, a + lie * (size * (.26f + .20f * Brush.Dice(i))), .03f, size * .085f * left + .004f, .3f, BellInk);
                    if (i % 2 == 0) Brush.Splinter(r, a + lie * .02f, a + lie * (size * .22f), .02f, size * .034f * left, .3f, Still);
                }
                Brush.Spark(r, p, 30f, size * .5f * (1f - go), BellInk, Still);
            });
        }

        /// <summary>The bell stands on the stone: a plate of dust, three cracks.</summary>
        void BellStone(Vector2 at, float size, bool bound)
        {
            Dyn("NagiStone", MeshKit.Alpha, BehindBothOf(5), .44f, false, (r, u) =>
            {
                float go = Brush.Out(u), left = 1f - Brush.Smooth(.3f, 1f, u);
                for (int s = -1; s <= 1; s += 2)
                    for (int i = 0; i < 4; i++)
                    {
                        float k = Brush.Dice(i + s + 7);
                        Vector2 a = at + new Vector2(s * size * (.16f + (.18f + .20f * i) * go), .03f), b = a + new Vector2(s * size * (.10f + .1f * k), size * (.10f + .26f * k) * (.5f + .5f * go));
                        Brush.Splinter(r, a, b, -.03f * s, size * .06f * left, .3f, i % 2 == 0 ? BellInk : BronzeDeep);
                    }
                if (left < .14f) return;
                Hoop(r, at + Vector2.up * .06f, size * (.35f + .65f * go), .05f + .03f * go, 0f, .030f * left, .02f * left, 90f, 0f, 360f, BellInk);
                if (!bound) Hoop(r, at + Vector2.up * .06f, size * (.35f + .65f * go), .05f + .03f * go, 0f, .014f * left, .009f * left, 90f, 0f, 360f, Patina);
            });
        }
    }

    /// <summary>
    /// The way of the bell on its cord. Bare it leaves the heavy line of its mouth and two that beat after it, wider apart the older they are. Wound in cloth it leaves one dull band with a seam: in the
    /// hush there is nothing to beat.
    /// </summary>
    internal sealed class BellTrail : DrawnCutTrail
    {
        readonly List<Vector2> _way = new(160);
        internal BellTrail(Fighter f, Transform parent) : base("NagiBell", parent, .22f, Vfx.BehindBoth(f, 4), f, MeshKit.Alpha) { }
        protected override bool Turns => true;
        protected override Vector2 Hold(Fighter f) => CombatLook.PhaseTwo(f) ? HandR(f) : HandL(f);
        protected override bool Edge(Fighter f, MoveDef m, HitWindow w, out Vector2 inner, out Vector2 outer)
        {
            inner = Weapon(f, 0f);
            outer = Weapon(f, .82f);
            return Vfx.BrushBlade(w);
        }

        protected override void DrawStroke(List<Section> secs, bool live)
        {
            _way.Clear();
            foreach (var s in secs) _way.Add(s.b);
            float old = secs[^1].age, left = 1f - old, floor = Floor(owner);
            if (!Brush.Way(_way, Hold(owner), PhaseTwo ? 4.2f : 3.0f, floor)) return;
            float grown = Mathf.Clamp01(Brush.Length / 1.0f);
            var r = ribs[0];
            if (PhaseTwo)
            {
                Brush.Hair(r, 0f, left, 0f, .150f * grown * left + .014f, Vfx.BellInk);
                Brush.Hair(r, .02f, .94f * left, 0f, .128f * grown * left, Vfx.BellCloth);
                Brush.Hair(r, .03f, .80f * left, .055f * grown, .013f * left, Vfx.Still);
                Brush.Hair(r, .05f, .66f * left, -.050f * grown, .008f * left, Vfx.Still);
                return;
            }
            Brush.Hair(r, 0f, left, .02f, .135f * grown * left + .016f, Vfx.BellInk);
            Brush.Hair(r, .02f, .95f * left, .02f, .112f * grown * left, Vfx.BronzeDeep);
            Brush.Hair(r, .02f, .90f * left, .07f * grown, .042f * grown * left, Vfx.Bronze);
            Brush.Hair(r, .02f, .74f * left, .095f * grown, .012f * left, Vfx.Patina);
            for (int e = 1; e <= 2; e++)
            {
                float off = -(.13f + .11f * e * (.5f + 1.3f * old)) * grown;
                Brush.Hair(r, .05f * e, (.86f - .14f * e) * left, off, (.030f - .006f * e) * left + .003f, Vfx.BellInk);
                Brush.Hair(r, .05f * e + .02f, (.82f - .14f * e) * left, off, (.014f - .003f * e) * left, Vfx.Bronze);
            }
        }
    }
}
