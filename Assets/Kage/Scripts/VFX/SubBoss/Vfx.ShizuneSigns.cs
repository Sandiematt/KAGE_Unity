using Kage.CombatLab;
using UnityEngine;
using static Kage.ActOnePlaces;
using static Kage.ShizuneAbilities;

namespace Kage
{
    /// <summary>What Shizune writes beside her strokes: the loaded brush, the notes, the door, the comma, the leaves of her school's ginkgo, and the three papers of the examination.</summary>
    public partial class Vfx
    {
        internal static readonly Color Sumi = KMath.Hex("#17110F"), Umber = KMath.Hex("#6A4326"), Paper = KMath.Hex("#FFF8E6"), Shu = KMath.Hex("#DE4A1C");
        static readonly Color PaperShade = KMath.Hex("#E4D2A6"), Ginkgo = KMath.Hex("#F2BE2C"), GinkgoDeep = KMath.Hex("#A96C12");

        // =====================================================================================  a blow: before it, and as it meets him
        /// <summary>A brush that has been dipped: a drop gathers under what will strike, and hangs there until it does.</summary>
        void Load(Fighter f)
        {
            WardenRide("ShizuneLoad", f, f.move.hits[^1].from, (r, _) =>
            {
                float t = f.MoveTime;
                int free = 0;
                foreach (var w in f.move.hits)
                {
                    if (t >= w.from && t <= w.to) return;
                    if (t > w.to) { free = w.to; continue; }
                    float u = Mathf.Clamp01((t - free) / Mathf.Max(1f, w.from - free));
                    Vector2 at = BrushEnd(f, w);
                    // under what strikes, or over it where the deck is close below
                    Loaded(r, at.y < Floor(f) + .30f ? new Vector2(at.x + f.facing * .10f, Floor(f) + .36f) : at, u);
                    if (t - free < 9f) Brush.Spark(r, at, 20f, .26f * (1f - (t - free) / 9f), Sumi, Paper);
                    if (w.level == HitLevel.Low && at.y < Floor(f) + .7f)
                    {
                        Brush.Straight(new Vector2(at.x, Floor(f) + .05f), new Vector2(at.x - f.facing * (.22f + .3f * u), Floor(f) + .05f), .01f);
                        Brush.Stroke(r, .06f, .3f, 1f, 3, Sumi, Umber);
                    }
                    return;
                }
            });
        }

        static void Loaded(Ribbon r, Vector2 at, float u)
        {
            float size = .052f + .034f * u;
            Brush.Drop(r, at + Vector2.down * (.05f + size * 1.2f), Vector2.down, size + .013f, Paper);
            Brush.Drop(r, at + Vector2.down * (.05f + size * 1.2f), Vector2.down, size, Sumi);
            Brush.Drop(r, at + new Vector2(-size * .34f, -.05f - size * 1.45f), Vector2.down, size * .24f, Paper);
        }

        /// <summary>The stroke goes on into him: one short dash of ink the way the blow went, ivory where it met, and what it throws off.</summary>
        internal void BrushMeets(Vector2 p, Vector2 d, float size, bool red)
        {
            d = d.sqrMagnitude > .01f ? d.normalized : Vector2.right;
            int seed = (int)(Mathf.Abs(p.x) * 31f) + 1;
            Dyn("ShizuneMeets", MeshKit.Alpha, Order + 52, .30f, true, (r, u) =>
            {
                float go = Brush.Out(u), left = 1f - Brush.Smooth(.3f, 1f, u);
                // a level blow is drawn a little uphill, one that falls or climbs as it came
                Vector2 slant = Mathf.Abs(d.y) > .35f ? d : KMath.Rot(d, d.x >= 0f ? 24f : -24f);
                Brush.Straight(p - slant * (size * .55f), p + slant * (size * (.5f + .45f * go)), size * .10f);
                Brush.Stroke(r, size * .40f * (.25f + .75f * left), .42f * left, 1f, seed, Sumi, red ? Shu : Umber);
                if (red) Brush.Hair(r, .05f, .8f, size * .05f, size * .05f * left, Shu);
                for (int i = 0; i < 7; i++)
                {
                    float turn = -62f + 21f * i + 15f * Brush.Dice(seed + i), far = size * (.35f + (.75f + .8f * Brush.Dice(i * 3 + seed)) * go);
                    Vector2 way = KMath.Rot(d, turn), at = p + way * far + Vector2.down * (.55f * u * u);
                    Brush.Drop(r, at, way + Vector2.down * (1.5f * u), size * (.055f + .05f * Brush.Dice(i + seed * 3)) * (1f - u * u), red && i % 3 == 0 ? Shu : Sumi);
                }
                if (u < .42f) Brush.Spark(r, p, KMath.Ang(slant) + 90f, size * .74f * (1f - u / .42f), Sumi, Paper);
            });
        }

        /// <summary>Held off: the hairs of the brush are bent back, and nothing is written.</summary>
        internal void BrushTurned(Vector2 p, Vector2 back)
        {
            back = back.sqrMagnitude > .01f ? back.normalized : Vector2.left;
            Dyn("ShizuneTurned", MeshKit.Alpha, Order + 52, .22f, true, (r, u) =>
            {
                float go = Brush.Out(u), left = 1f - u;
                for (int i = 0; i < 5; i++)
                {
                    Vector2 way = KMath.Rot(back, -58f + 29f * i), a = p + way * (.05f + .13f * go);
                    Brush.Splinter(r, a, a + way * (.13f + .19f * go), (i - 2) * .02f, .021f * left, .3f, Sumi);
                }
                Brush.Spark(r, p, 45f, .24f * (1f - go), Sumi, Paper);
            });
        }

        /// <summary>A hand, a sandal, an elbow: a blot with a tail and no more.</summary>
        void Dab(Vector2 p, float way, float size)
        {
            Dyn("ShizuneDab", MeshKit.Alpha, BehindBothOf(3), .2f, false, (r, u) =>
            {
                Brush.Straight(p + new Vector2(way * .1f, 0f), p - new Vector2(way * size * (1.1f - .3f * u), 0f), .05f * way);
                Brush.Stroke(r, size * .38f * (1f - u), .3f, 1f, 5, Sumi, Umber);
            });
        }

        static int BehindBothOf(int under) => FightBuilder.FoeSortOrder - under;

        /// <summary>Sand off the deck in short strokes, as with a brush nearly dry.</summary>
        void BrushScuff(Vector2 p, float size, float way)
        {
            Dyn("ShizuneScuff", MeshKit.Alpha, BehindBothOf(6), .34f, false, (r, u) =>
            {
                float go = Brush.Out(u), left = 1f - u * u;
                for (int i = 0; i < 6; i++)
                {
                    float s = i < 4 ? way : -way, k = Brush.Dice(i + 5);
                    Vector2 a = p + new Vector2(s * size * (.06f + (.2f + .55f * k) * go), .035f), b = a + new Vector2(s * size * (.16f + .2f * k), size * (.05f + .17f * Brush.Dice(i * 5)) * (.4f + .6f * go));
                    Brush.Splinter(r, a, b, -.03f * s * size, size * .042f * left, .35f, i % 2 == 0 ? Sumi : Umber);
                }
            });
        }

        /// <summary>The blade goes into the deck: two cracks, and the boards spit.</summary>
        void Stuck(Vector2 p, float way, float size)
        {
            BrushScuff(p, size, way);
            BrushScuff(p, size * .8f, -way);
            Dyn("ShizuneStuck", MeshKit.Alpha, BehindBothOf(5), .42f, false, (r, u) =>
            {
                float go = Brush.Out(Mathf.Clamp01(u * 4f)), left = 1f - Brush.Smooth(.45f, 1f, u);
                for (int i = 0; i < 5; i++)
                {
                    float lean = (i - 2) * 27f;
                    Vector2 a = p + new Vector2((i - 2) * .11f * size, .02f);
                    Brush.Splinter(r, a, a + KMath.Dir(90f - lean) * (size * (.52f - .09f * Mathf.Abs(i - 2)) * go), .015f * (i - 2), size * .04f * left, .22f, Sumi);
                }
            });
        }

        /// <summary>The stroke is done: two drops off the point.</summary>
        void Shaken(Fighter f)
        {
            var w = f.move.hits.Count > 0 ? f.move.hits[^1] : null;
            Vector2 p = BrushEnd(f, w);
            float deck = Floor(f);
            Dyn("ShizuneShaken", MeshKit.Alpha, BehindBothOf(3), .42f, false, (r, u) =>
            {
                for (int i = 0; i < 2; i++)
                {
                    float t = Mathf.Max(0f, u * .42f - i * .05f);
                    Vector2 at = p + new Vector2(f.facing * (.05f - .11f * i), -4.9f * t * t - .03f);
                    if (at.y > deck + .05f) Brush.Drop(r, at, Vector2.down, .034f - .01f * i, Sumi);
                    else Brush.Splinter(r, new Vector2(at.x - .07f, deck + .035f), new Vector2(at.x + .07f, deck + .035f), 0f, .016f * (1f - u), .5f, Sumi);
                }
            });
        }

        // =====================================================================================  what she knows of him
        /// <summary>Noted: the haft knocks, and a tick in red ink is set beside his head and ringed, as in the margin of a pupil's page.</summary>
        void Noted(Fighter f)
        {
            Vector2 foot = Point(f, SpritePoint.Scabbard, Feet(f));
            BrushMeets(foot, Vector2.up, .40f, false);
            KageGame.I?.Hud?.Float(f.Pos + Vector2.up * 2.75f, "NOTED", ShizunePartSet.Straw, .7f);
            var him = f.opponent;
            if (him == null) return;
            Dyn("ShizuneNoted", MeshKit.Alpha, Order + 58, 1.0f, false, (r, u) =>
            {
                if (him == null || f == null) return;
                float t = u * 60f, gone = Brush.Smooth(.78f, 1f, u);
                Vector2 at = him.Pos + new Vector2(-him.facing * .62f, 1.98f);
                Slip(r, at, .42f, .42f, 5f * f.facing, Mathf.Clamp01(t / 3f) * (1f - gone));
                if (gone > .4f) return;
                Tick(r, at, .19f, Mathf.Clamp01((t - 2f) / 6f));
                if (t < 9f) return;
                Brush.Round(at, .165f, .155f, 110f, 110f + 338f * Mathf.Clamp01((t - 8f) / 9f));
                Brush.Stroke(r, .036f, .7f, 1f, 4, Shu, Shu);
            });
        }

        static void Tick(Ribbon r, Vector2 at, float size, float drawn)
        {
            Vector2 a = at + new Vector2(-.42f, .12f) * size, low = at + new Vector2(-.10f, -.36f) * size, b = at + new Vector2(.52f, .50f) * size;
            Brush.Splinter(r, a, Vector2.Lerp(a, low, Mathf.Clamp01(drawn * 3f)), 0f, size * .13f, .7f, Shu);
            if (drawn > .33f) Brush.Splinter(r, low - (b - low) * .06f, Vector2.Lerp(low, b, (drawn - .33f) / .67f), -.05f * size, size * .15f, .22f, Shu);
        }

        /// <summary>
        /// The Correction stands: a bracket of ink before her on his side, with the red line of a teacher along it. It is there on the frame the blade goes down and as long as nothing gets past it.
        /// Then its hairs come apart.
        /// </summary>
        void Door(Fighter f)
        {
            var m = f.move;
            float start = f.MoveTime, last = m.counterTo;
            Track("ShizuneDoor", MeshKit.Alpha, Order + 44, (m.total + 12f) / 30f, (r, _) =>
            {
                if (!Playing(f, m)) return false;
                float t = f.MoveTime - start, over = Mathf.Clamp01((f.MoveTime - last) / 9f);
                if (over >= 1f) return false;
                Vector2 c = f.Pos + new Vector2(f.facing * (.36f + .10f * over), 1.12f);
                float open = 74f * Brush.Out(Mathf.Clamp01((t + 2f) / 4f));
                if (f.facing > 0f) Brush.Round(c, .46f, .60f, open, -open);
                else Brush.Round(c, .46f, .60f, 180f - open, 180f + open);
                float beat = 1f + .10f * Mathf.Sin(t * .42f);
                Brush.Stroke(r, .20f * beat * (1f - .6f * over), .74f * (1f - over), 1f, 9, Sumi, Sumi);
                Brush.Hair(r, .02f, .93f * (1f - over), .062f, .027f * (1f - over), Shu);
                Brush.Hair(r, .06f, .70f * (1f - over), -.028f, .009f * (1f - over), Paper);
                // it is hinged above and below: two dabs of red
                for (int s = 0; s < 2 && over < .3f; s++)
                {
                    Vector2 end = Brush.Line[s == 0 ? 0 : Brush.Steps];
                    Brush.Splinter(r, end - new Vector2(f.facing * .13f, 0f), end + new Vector2(f.facing * .11f, 0f), 0f, .036f, .5f, Sumi);
                    Brush.Splinter(r, end - new Vector2(f.facing * .10f, 0f), end + new Vector2(f.facing * .08f, 0f), 0f, .018f, .5f, Shu);
                }
                return true;
            });
        }

        // =====================================================================================  the beat that breaks
        /// <summary>A comma: the sentence stops, and goes on. It hangs over her as long as she holds, and runs out as the time does.</summary>
        void Comma(Fighter f)
        {
            float start = f.MoveTime, until = start;
            foreach (var w in f.move.hits) if (w.from > start) { until = w.from; break; }
            WardenRide("ShizuneComma", f, until - 2f, (r, u) =>
            {
                float pop = Brush.Out(Mathf.Clamp01((f.MoveTime - start + 2f) / 4f)), size = .165f * pop * (1f - .5f * u * u);
                Vector2 at = Eyes(f) + new Vector2(-f.facing * .05f, .70f), way = KMath.Dir(-47f);
                Brush.Drop(r, at, way, size + .030f, Sumi);
                Brush.Drop(r, at, way, size + .014f, Paper);
                Brush.Drop(r, at, way, size, Sumi);
                Brush.Splinter(r, at + new Vector2(-.95f, .55f) * size, at + new Vector2(.12f, -.10f) * size, .16f * size, .11f * size, .6f, Paper);
            });
        }

        /// <summary>The line as one body, blunt where it begins.</summary>
        static void Solid(Ribbon r, float half, Color c)
        {
            r.Break();
            for (int k = 0; k <= Brush.Steps; k++)
            {
                float t = k / (float)Brush.Steps, w = half * Mathf.Sqrt(Mathf.Clamp01(1f - Mathf.Pow(1f - Mathf.Min(1f, t * 6f), 2f)));
                r.Add(Brush.Line[k] - Brush.Side[k] * w, Brush.Line[k] + Brush.Side[k] * w, c, c);
            }
        }

        // =====================================================================================  leaves and pages
        /// <summary>A ginkgo leaf, the fan of it up: a cleft in the middle, ribs, and its stalk.</summary>
        static void Leaf(Ribbon r, Vector2 at, float size, float turn, float open)
        {
            if (size < .02f) return;
            const int n = 14;
            for (int pass = 0; pass < 2; pass++)
            {
                float s = pass == 0 ? size + .022f : size;
                Vector2 heart = at - KMath.Dir(turn) * (size * .42f);
                Color edge = pass == 0 ? Sumi : Ginkgo, root = pass == 0 ? Sumi : GinkgoDeep;
                Vector2 before = default;
                for (int i = 0; i <= n; i++)
                {
                    float v = i / (float)n * 2f - 1f, cleft = 1f - .42f * Mathf.Exp(-v * v * 70f), rim = s * (1f - .10f * Mathf.Abs(v)) * cleft * (1f + .035f * Mathf.Sin(i * 2.6f));
                    Vector2 lie = KMath.Dir(v * 66f);
                    lie.y *= open;                                        // it turns over as it falls
                    Vector2 p = heart + KMath.Rot(lie * rim, turn);
                    if (i > 0) r.AddTriangle(heart - KMath.Dir(turn) * (pass == 0 ? .02f : 0f), before, p, root, edge, edge);
                    before = p;
                }
                Brush.Splinter(r, heart + KMath.Dir(turn) * (.05f * size), heart - KMath.Rot(new Vector2(size * .62f, size * .16f), turn), .05f * size, pass == 0 ? .021f : .009f, .2f, pass == 0 ? Sumi : GinkgoDeep);
                if (pass == 0) continue;
                for (int i = -2; i <= 2; i++)
                {
                    if (i == 0) continue;
                    Vector2 lie = KMath.Dir(i * 24f);
                    lie.y *= open;
                    Brush.Splinter(r, heart, heart + KMath.Rot(lie * (size * .78f), turn), 0f, .007f, .3f, GinkgoDeep);
                }
            }
        }

        /// <summary>Falling Leaf: a leaf comes off the raised blade and is on the deck as the blade is, on the place where it will be.</summary>
        void Falls(Fighter f)
        {
            float at = f.move.hits[0].from, reach = Mathf.Min(2.5f, f.StrikeExtent(f.move, f.move.hits[0]) - .25f);
            WardenRide("ShizuneFalls", f, at + 1f, (r, _) =>
            {
                float u = Mathf.Clamp01(f.MoveTime / at), sway = Mathf.Sin(u * 9.4f);
                Vector2 p = f.Pos + new Vector2(f.facing * (reach + .20f * sway * (1f - u)), Mathf.Lerp(2.35f, .16f, u * u * (.55f + .45f * u)));
                Leaf(r, p, .29f, 90f + 38f * sway * (1f - .4f * u), .35f + .65f * Mathf.Abs(Mathf.Cos(u * 6f)));
            });
        }

        /// <summary>Two Leaves: which one is coming. The leaf hangs at the height of his head, or lies at the height of his feet.</summary>
        void LeafSign(Fighter f, float high, float until)
        {
            float start = f.MoveTime;
            WardenRide("ShizuneLeaf", f, until, (r, u) =>
            {
                float t = f.MoveTime - start, pop = Brush.Out(Mathf.Clamp01((t + 2f) / 5f));
                Vector2 p = f.Pos + new Vector2(f.facing * (1.12f + .16f * u), high + .05f * Mathf.Sin(t * .3f));
                Leaf(r, p, .33f * pop, (high > 1f ? 90f : -90f) + 12f * Mathf.Sin(t * .22f), .92f);
            });
        }

        /// <summary>Turn the Page: a written page goes over before her, bent as paper bends, and shuts.</summary>
        void Page(Fighter f)
        {
            WardenRide("ShizunePage", f, f.MoveTime + 14f, (r, u) =>
            {
                float turn = Mathf.Cos(Brush.Smooth(0f, 1f, u * .92f + .08f) * Mathf.PI), wide = .74f * turn, bend = .34f * (1f - turn * turn), left = 1f - Brush.Smooth(.80f, 1f, u);
                Vector2 spine = f.Pos + new Vector2(f.facing * .46f, .66f);
                Vector2 On(float across, float up) => spine + new Vector2(f.facing * (wide * across), .92f * up + bend * Mathf.Sin(across * 2.5f) - .07f * across + .02f);
                const int n = 14;
                for (int pass = 0; pass < 2; pass++)
                {
                    float g = pass == 0 ? .026f : 0f, away = f.facing * Mathf.Sign(wide);
                    r.Break();
                    for (int i = 0; i <= n; i++)
                    {
                        float t = i / (float)n;
                        Vector2 grow = new(away * g * (t * 2f - 1f), g);
                        Color c = Brush.Fade(pass == 0 ? Sumi : Color.Lerp(PaperShade, Paper, Mathf.Sin(t * 2.6f)), left);
                        r.Add(On(t, 0f) + new Vector2(grow.x, -grow.y), On(t, 1f) + grow, c, c);
                    }
                }
                for (int i = 0; i < 4; i++)
                {
                    float x = .20f + .20f * i;
                    Brush.Splinter(r, On(x, .88f), On(x, .16f + .22f * Brush.Dice(i + 2)), .008f, .024f * Mathf.Abs(turn) * left + .003f, .16f, Sumi);
                }
            });
        }

        // =====================================================================================  rings
        /// <summary>The Whole Circle, while she says nothing: a small round at the height of his head, which the brush closes as her time runs out.</summary>
        void CircleSign(Fighter f)
        {
            WardenRide("ShizuneCircleSign", f, f.move.hits[0].from, (r, u) =>
            {
                Vector2 c = f.Pos + new Vector2(f.facing * 1.22f, 1.60f);
                Brush.Round(c, .37f, .125f, 200f, 200f + 346f * (.34f + .66f * u));
                Brush.Stroke(r, .095f, .82f, 1f, 2, Sumi, Umber);
                Brush.Hair(r, .02f, .7f, .018f, .008f, Paper);
            });
        }

        /// <summary>And the round itself, drawn in one breath as wide as she reaches: behind the two of them on the far side, before them on the near one.</summary>
        void Circle(Fighter f)
        {
            float rx = f.StrikeExtent(f.move, f.move.hits[0]) - .1f, way = f.facing;
            Vector2 c = f.Pos + Vector2.up * 1.60f;
            for (int half = 0; half < 2; half++)
            {
                bool near = half == 0;
                Dyn("ShizuneCircle", MeshKit.Alpha, near ? Order + 40 : BehindBoth(f, 7), .5f, false, (r, u) =>
                {
                    float t = u * 30f, drawn = Mathf.Clamp01((t + (near ? 1.5f : -1.5f)) / 3.5f), old = Brush.Smooth(.36f, 1f, u);
                    if (drawn <= .02f) return;
                    float from = near ? 180f : 0f, to = from + 180f * drawn * (near ? 1f : .86f);
                    if (way < 0f) { from = 540f - from; to = 540f - to; }
                    Brush.Round(c, rx * (1f + .03f * u), .29f, to, Mathf.Lerp(from, to, .9f * old));
                    float wide = (near ? .30f : .17f) * (1f - .75f * old);
                    Brush.Stroke(r, wide, near ? .95f - .9f * old : .55f - .5f * old, 1f, near ? 5 : 8, Sumi, Umber);
                    if (near) Brush.Hair(r, .01f, .92f - .6f * old, wide * .36f, wide * .07f, Paper);
                });
            }
        }

        /// <summary>A round on the deck over exactly the ground that will be struck. All of it is there from the first frame as a thin line; the brush goes over it, and it strikes as the brush comes home.</summary>
        void BrushMark(Vector2 pos, in CueArgs a)
        {
            var h = a.follow != null ? a.follow.GetComponent<Hazard>() : null;
            float half = a.size.x * .5f;
            Track("ShizuneMark", MeshKit.Alpha, BehindBothOf(8), a.seconds + 1f, (r, _) =>
            {
                if (h == null || !h.Alive || h.Struck) return false;
                float u = Mathf.Clamp01(h.Age / (float)Mathf.Max(1, h.TelegraphFrames));
                Vector2 c = pos + Vector2.up * .125f;
                Brush.Round(c, half - .02f, .095f, 90f, 450f);
                Brush.Stroke(r, .034f, 1f, 1f, 1, Sumi, Sumi);
                Brush.Round(c, half - .02f, .095f, 90f, 90f + 360f * Mathf.Max(.04f, u));
                Brush.Stroke(r, .095f, .9f, 1f, 3, Sumi, Umber);
                Brush.Hair(r, .01f, .97f, .020f, .010f, Paper);
                for (int s = -1; s <= 1; s += 2)
                    Brush.Splinter(r, pos + new Vector2(s * (half - .03f), .02f), pos + new Vector2(s * (half + .03f), .40f + .05f * Mathf.Sin(h.Age * .5f)), 0f, .034f, .25f, Sumi);
                return true;
            });
        }

        /// <summary>It goes off along the deck: ink is thrown up in a crown over the whole width, highest at its two ends.</summary>
        void BrushSplash(Vector2 pos, float half)
        {
            Dyn("ShizuneSplash", MeshKit.Alpha, Order + 38, .40f, false, (r, u) =>
            {
                float go = Brush.Out(Mathf.Clamp01(u * 3.2f)), left = 1f - Brush.Smooth(.25f, 1f, u);
                for (int s = -1; s <= 1; s += 2)
                {
                    Brush.Straight(pos + new Vector2(s * half * go, .07f), pos + new Vector2(s * half * go * .12f, .06f), .03f * s);
                    Brush.Stroke(r, .15f * left, .5f * left, 1f, 7 + s, Sumi, Umber);
                    Brush.Hair(r, .01f, .6f * left, .03f, .011f * left, Paper);
                    for (int i = 0; i < 6; i++)
                    {
                        float k = (i + 1) / 6f, high = (.12f + .36f * k * k) * Mathf.Sin(Mathf.PI * Mathf.Clamp01(.18f + .82f * u)) * (.7f + .5f * Brush.Dice(i + s));
                        Vector2 root = pos + new Vector2(s * half * k * go, .03f);
                        Brush.Splinter(r, root, root + new Vector2(s * high * .5f, high), -.03f * s, .040f * left, .25f, i % 3 == 1 ? Umber : Sumi);
                        if (i % 2 == 1) Brush.Drop(r, root + new Vector2(s * high * .8f, high * 1.35f), new Vector2(s, 1f - 3f * u), .030f * left, Sumi);
                    }
                }
            });
        }

        // =====================================================================================  The Bow
        /// <summary>The ivory cord of her coat comes undone and falls away behind her.</summary>
        void Cord(Fighter f)
        {
            Vector2 at = Chest(f) + new Vector2(f.facing * .16f, -.12f);
            float way = -f.facing;
            Dyn("ShizuneCord", MeshKit.Alpha, Order + 42, .62f, false, (r, u) =>
            {
                float left = 1f - Brush.Smooth(.7f, 1f, u), go = Brush.Out(u);
                for (int k = 0; k <= Brush.Steps; k++)
                {
                    float t = k / (float)Brush.Steps;
                    Brush.Line[k] = at + new Vector2(way * (.95f * go * t + .28f * go), .16f * Mathf.Sin(t * 6.5f + u * 7f) * (.25f + t) - .95f * u * u - .12f * t);
                }
                Vector2 before = Vector2.up;
                for (int k = 0; k <= Brush.Steps; k++)
                {
                    Vector2 d = (Brush.Line[Mathf.Min(Brush.Steps, k + 1)] - Brush.Line[Mathf.Max(0, k - 1)]).normalized;
                    Brush.Side[k] = before = new Vector2(-d.y, d.x);
                }
                Solid(r, .036f * left, Umber);
                Solid(r, .020f * left, Paper);
                for (int s = 0; s < 2; s++) Brush.Drop(r, Brush.Line[s == 0 ? 0 : Brush.Steps], Vector2.down, .046f * left, Umber);
            });
        }

        // =====================================================================================  The Last Examination
        /// <summary>The three papers. They hang behind her shoulder from the moment she asks; each comes forward as it is asked, with its question on it, and goes back with her mark.</summary>
        sealed class Papers
        {
            public Fighter of;
            public int asked = -1;
            public float now, askedAt = -9f;
            public readonly int[] kind = { -1, -1, -1 }, mark = new int[3];
            public readonly float[] markedAt = new float[3];
        }
        Papers _papers;

        void Paperwork(Fighter f)
        {
            var p = _papers = new Papers { of = f };
            Track("ShizunePapers", MeshKit.Alpha, Order + 43, 16f, (r, u) =>
            {
                if (_papers != p || f == null || f.rig == null || !f.IsAttacking || f.move == null || !Examining(f.move.id)) return false;
                p.now = u * 16f;
                for (int i = 0; i < 3; i++) DrawPaper(r, f, p, i);
                return true;
            });
        }

        static bool Examining(string id) => id is LastExamination or QuestionHigh or QuestionLow or QuestionFall or ExaminationClose or ExaminationPassed;

        void Ask(Fighter f, int kind)
        {
            if (_papers == null || _papers.of != f) Paperwork(f);
            var p = _papers;
            if (p.asked >= 2) p.asked = -1;
            p.asked++;
            (p.kind[p.asked], p.mark[p.asked], p.askedAt) = (kind, 0, p.now);
        }

        void Marked(Fighter f, bool right)
        {
            var p = _papers;
            if (p == null || p.of != f || p.asked < 0) return;
            p.mark[p.asked] = right ? 1 : -1;
            p.markedAt[p.asked] = p.now;
        }

        /// <summary>
        /// The question is a sign and no letter: a spot of red for the man, a stroke of ink for the blade. Over the spot: duck. Under it: jump. Down through the place where it stands: get under. The
        /// paper hangs at the same height as the blow comes in.
        /// </summary>
        static void DrawPaper(Ribbon r, Fighter f, Papers p, int i)
        {
            float rise = Brush.Out(Mathf.Clamp01((p.now - i * .06f) / .22f)), way = f.facing;
            Vector2 home = f.Pos + new Vector2(-way * (.62f + .36f * i), 2.62f + .05f * Mathf.Sin(p.now * 2.1f + i));
            bool on = i == p.asked;
            float fore = on ? Brush.Out(Mathf.Clamp01((p.now - p.askedAt + .035f) / .10f)) : 0f;
            if (p.mark[i] != 0) fore = i == p.asked ? 1f - Brush.Smooth(.30f, .55f, p.now - p.markedAt[i]) : 0f;
            float high = p.kind[i] switch { 0 => 1.92f, 1 => .62f, _ => 2.30f };
            Vector2 at = Vector2.Lerp(home, f.Pos + new Vector2(way * 1.22f, high), fore);
            float size = Mathf.Lerp(.27f, .62f, fore) * rise;
            Slip(r, at, size * .84f, size, (4f - 4f * i) * (1f - fore), 1f);
            if (p.kind[i] < 0 || size < .1f) return;
            float drawn = Brush.Out(Mathf.Clamp01((p.now - p.askedAt + .05f) / .12f));
            if (!on) drawn = 1f;
            Vector2 man = at + size * (p.kind[i] switch { 0 => new Vector2(0f, -.20f), 1 => new Vector2(0f, .16f), _ => new Vector2(0f, -.33f) });
            Vector2 from, to;
            (from, to) = p.kind[i] switch
            {
                0 => (new Vector2(-.32f * way, .12f), new Vector2(.33f * way, .14f)),
                1 => (new Vector2(-.32f * way, -.22f), new Vector2(.33f * way, -.20f)),
                _ => (new Vector2(0f, .43f), new Vector2(0f, -.12f)),
            };
            Blot(r, man, size * .115f, Shu);
            Brush.Straight(at + from * size, at + Vector2.Lerp(from, to, drawn) * size, p.kind[i] == 2 ? .01f * size : .035f * size * way);
            Brush.Stroke(r, size * .19f, .55f, 1f, 11 + i, Sumi, Sumi);
            if (p.mark[i] == 0) return;
            float made = Mathf.Clamp01((p.now - p.markedAt[i]) / .12f);
            if (p.mark[i] > 0)
            {
                Brush.Round(at, size * .36f, size * .40f, 100f, 100f + 345f * made);
                Brush.Stroke(r, size * .085f, .7f, 1f, 3, Shu, Shu);
            }
            else
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector2 a = at + new Vector2(-.32f * s, .36f) * size, b = at + new Vector2(.32f * s, -.36f) * size;
                    float half = Mathf.Clamp01(made * 2f - (s < 0 ? 0f : 1f));
                    if (half <= 0f) continue;
                    Brush.Straight(a, Vector2.Lerp(a, b, half), .02f * size);
                    Brush.Stroke(r, size * .10f, .6f, 1f, 5 + s, Shu, Shu);
                }
        }

        static void Blot(Ribbon r, Vector2 at, float size, Color c)
        {
            const int n = 16;
            Vector2 before = at + new Vector2(size, 0f);
            for (int i = 1; i <= n; i++)
            {
                float a = i * Mathf.PI * 2f / n;
                Vector2 p = at + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (size * (i == n ? 1f : 1f + .035f * Mathf.Sin(i * 2.3f)));
                r.AddTriangle(at, before, p, c, c, c);
                before = p;
            }
        }

        /// <summary>A slip of paper with an ink edge, heavier below.</summary>
        static void Slip(Ribbon r, Vector2 at, float wide, float high, float turn, float open)
        {
            if (open <= .03f || high < .03f) return;
            for (int pass = 0; pass < 2; pass++)
            {
                float g = pass == 0 ? .020f : 0f;
                Vector2 Corner(float x, float y) => at + KMath.Rot(new Vector2(x * (wide * .5f + g), (y * .5f * high + (y > 0f ? g : -g * 1.6f)) * open), turn);
                Color top = pass == 0 ? Sumi : Paper, foot = pass == 0 ? Sumi : PaperShade;
                r.Break();
                r.Add(Corner(-1f, 1f), Corner(1f, 1f), top, top);
                r.Add(Corner(-1f, -.25f), Corner(1f, -.25f), top, top);
                r.Add(Corner(-1f, -1f), Corner(1f, -1f), foot, foot);
                r.Break();
            }
        }

        /// <summary>Three right answers: the flower a teacher draws round full marks.</summary>
        void Flower(Fighter f)
        {
            float start = f.MoveTime;
            WardenRide("ShizuneFlower", f, f.move.total - 16f, (r, u) =>
            {
                float t = f.MoveTime - start, left = 1f - Brush.Smooth(.86f, 1f, u);
                Vector2 at = f.Pos + new Vector2(f.facing * .98f, 1.85f);
                Slip(r, at, .78f, .80f, -4f * f.facing, Mathf.Clamp01((t + 1f) / 4f) * left);
                if (left < .6f) return;
                Brush.Round(at, .13f, .13f, 90f, 90f + 500f * Mathf.Clamp01(t / 10f));
                Brush.Stroke(r, .042f, .8f, 1f, 2, Shu, Shu);
                float petals = Mathf.Clamp01((t - 8f) / 20f) * 6f;
                for (int i = 0; i < 6 && petals > i; i++)
                {
                    float a = 90f - 60f * i;
                    Brush.Round(at + KMath.Dir(a) * .215f, .112f, .112f, a + 112f, a + 112f - 224f * Mathf.Clamp01(petals - i));
                    Brush.Stroke(r, .044f, .75f, 1f, i, Shu, Shu);
                }
            });
        }
    }
}
