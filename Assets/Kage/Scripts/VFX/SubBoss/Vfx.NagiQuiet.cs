using Kage.CombatLab;
using UnityEngine;
using static Kage.ActOnePlaces;
using static Kage.NagiAbilities;

namespace Kage
{
    /// <summary>What Nagi listens for, waits for and gathers. The pictures of the hush itself are painted here for <see cref="NagiHushView"/>.</summary>
    public partial class Vfx
    {
        // =====================================================================================  before a blow
        /// <summary>Which ring is coming, small, where it will leave the bell.</summary>
        void Hints(Fighter f)
        {
            var rings = RingsOf(f.move.id);
            bool silent = CombatLook.PhaseTwo(f);
            WardenRide("NagiHints", f, rings[^1].frame, (r, _) =>
            {
                float free = f.move.hits.Count > 0 ? f.move.hits[^1].to + 8f : 0f;
                foreach (var (frame, shape) in rings)
                {
                    if (f.MoveTime >= frame) { free = frame + 3f; continue; }
                    if (f.MoveTime < free) return;
                    float u = Mathf.Clamp01((f.MoveTime - free) / Mathf.Max(1f, frame - free));
                    BellHint(r, shape, new Vector2(f.Pos.x + f.facing * (NagiRings.Born + .30f), Floor(f) + HeightOf(shape)), f.facing, u, silent);
                    return;
                }
            });
        }

        /// <summary>What will strike is lit: on the bell two lips of light at its mouth that draw together, and a scrape on the stone when it goes round low.</summary>
        void BellWarns(Fighter f)
        {
            WardenRide("NagiWarns", f, f.move.hits[^1].from, (r, _) =>
            {
                float t = f.MoveTime, free = 0f;
                foreach (var w in f.move.hits)
                {
                    if (t >= w.from && t <= w.to) return;
                    if (t > w.to) { free = w.to; continue; }
                    float u = Mathf.Clamp01((t - free) / Mathf.Max(1f, w.from - free));
                    Vector2 at = NagiEnd(f, w);
                    bool bound = CombatLook.PhaseTwo(f);
                    Color c = bound ? Still : Patina;
                    float reach = Mathf.Lerp(.46f, .30f, u), half = .014f + .012f * u;
                    for (int s = 0; s < 2; s++)
                    {
                        float a = s * 180f + 40f * u;
                        Hoop(r, at, reach, reach, 0f, half + .016f, .01f, a, a - 46f, a + 46f, BellInk);
                        Hoop(r, at, reach, reach, 0f, half, .003f, a, a - 41f, a + 41f, c);
                    }
                    if (t - free < 9f) Brush.Spark(r, at, 40f, .30f * (1f - (t - free) / 9f), BellInk, c);
                    if (w.level == HitLevel.Low && at.y < Floor(f) + .7f)
                        for (int i = 0; i < 3; i++)
                        {
                            float k = Mathf.Repeat(t * .11f + i / 3f, 1f);
                            Vector2 p = new(at.x - f.facing * (.10f + .34f * k), Floor(f) + .04f + .30f * k * (1f - k));
                            Brush.Splinter(r, p, p + new Vector2(-f.facing * .13f, .05f), 0f, .024f * (1f - k), .3f, BellInk);
                        }
                    return;
                }
            });
        }

        /// <summary>Bows of air drawn in to the bell, or to the fist, over so many frames.</summary>
        void Gathers(Fighter f, bool fist, float frames, float size)
        {
            float start = f.MoveTime;
            WardenRide("NagiGathers", f, start + frames, (r, u) =>
            {
                Vector2 at = fist ? HandL(f) : Bell(f);
                if (at.y > Floor(f) + 3.0f) at = Eyes(f) + Vector2.up * .3f;
                bool bound = CombatLook.PhaseTwo(f) && f.move.id != OneNoteLast;
                for (int i = 0; i < 6; i++)
                {
                    float k = Mathf.Repeat((f.MoveTime - start) / 13f + i / 3f, 1f), a = i * 60f + 14f, far = size * (.95f - .75f * k), half = .030f * Mathf.Sin(Mathf.PI * k) * (.6f + .6f * u);
                    if (far < .1f) continue;
                    Hoop(r, at, far, far, 0f, half + .012f, .004f, a, a - 24f, a + 24f, BellInk);
                    Hoop(r, at, far, far, 0f, half * .62f, .002f, a, a - 20f, a + 20f, bound ? Still : Patina);
                }
            });
        }

        /// <summary>The palm meets bronze through cloth: what would have been a ring falls in on itself.</summary>
        void Muffled(Vector2 at, Vector2 palm, float way)
        {
            Dyn("NagiMuffled", MeshKit.Alpha, Order + 46, .20f, false, (r, u) =>
            {
                float left = 1f - u, size = Mathf.Lerp(.42f, .16f, Brush.Out(u));
                Hoop(r, at, size, size * 1.1f, 0f, .034f * left, .02f * left, 90f, 0f, 360f, BellInk);
                Hoop(r, at, size, size * 1.1f, 0f, .016f * left, .008f * left, 90f, 0f, 360f, Still);
                Brush.Spark(r, palm, 10f, .26f * (1f - Brush.Out(u)), BellInk, Color.white);
            });
        }

        /// <summary>A ring has met somebody, or has flown its way: it comes apart into the bows it was made of.</summary>
        void BellBroken(Vector2 at, float way, bool met)
        {
            Dyn("NagiBroken", MeshKit.Alpha, Order + 50, met ? .28f : .20f, true, (r, u) =>
            {
                float go = Brush.Out(u), left = 1f - u, size = met ? .27f : .20f;
                for (int i = 0; i < 5; i++)
                {
                    float a = i * 72f + 20f;
                    Vector2 c = at + KMath.Dir(a) * ((met ? .42f : .12f) * go);
                    Hoop(r, c, size, size, 0f, .036f * left, .004f, a, a - 30f, a + 30f, BellInk);
                    Hoop(r, c, size, size, 0f, .019f * left, .002f, a, a - 25f, a + 25f, i % 2 == 0 ? Patina : Bronze);
                }
                if (met) Brush.Spark(r, at, 18f, .46f * (1f - Brush.Smooth(0f, .6f, u)), BellInk, Color.white);
            });
        }

        /// <summary>Evening Bell: the cord runs out in loops from the fist.</summary>
        void CordLoops(Fighter f)
        {
            float start = f.MoveTime;
            WardenRide("NagiLoops", f, f.move.hits[0].from - 2f, (r, u) =>
            {
                Vector2 hand = HandL(f);
                for (int i = 0; i < 3; i++)
                {
                    float k = Mathf.Clamp01((f.MoveTime - start + 4f - i * 5f) / 10f);
                    if (k <= 0f) continue;
                    Vector2 c = hand + new Vector2(-f.facing * (.10f + .19f * i), -.20f - .11f * i);
                    Hoop(r, c, .20f, .13f, 24f * f.facing, .030f, .026f, 270f, 90f, 90f + 360f * k, BellInk);
                    Hoop(r, c, .20f, .13f, 24f * f.facing, .013f, .010f, 270f, 90f, 90f + 360f * k, BronzeDeep);
                }
            });
        }

        /// <summary>By the Ear: for half a second there is a hum on both sides of his head.</summary>
        void Hums(Fighter f)
        {
            var him = f.opponent;
            if (him == null || Mathf.Abs(him.Pos.x - f.Pos.x) > 2f) return;
            Dyn("NagiHums", MeshKit.Alpha, Order + 54, .5f, false, (r, u) =>
            {
                if (him == null) return;
                Vector2 at = him.Pos + Vector2.up * 1.42f;
                float left = 1f - Brush.Smooth(.4f, 1f, u);
                for (int s = 0; s < 2; s++)
                    for (int i = 0; i < 3; i++)
                    {
                        float size = .34f + .115f * i + .02f * Mathf.Sin(u * 130f + i * 2f), a = s * 180f;
                        Hoop(r, at, size, size, 0f, (.030f - .005f * i) * left, .004f, a, a - 38f, a + 38f, BellInk);
                        Hoop(r, at, size, size, 0f, (.015f - .003f * i) * left, .002f, a, a - 33f, a + 33f, Patina);
                    }
            });
        }

        // =====================================================================================  nagi: the wind drops
        /// <summary>Everything stops: over Nagi's head a wave lies down until it is a level line, and stays one as long as nothing moves.</summary>
        void Calm(Fighter f, float until, float size)
        {
            float start = f.MoveTime;
            WardenRide("NagiCalm", f, until - 2f, (r, u) =>
            {
                float t = f.MoveTime - start, high = .15f * (1f - Brush.Smooth(1f, 15f, t)), grown = Brush.Out(Mathf.Clamp01((t + 3f) / 5f)) * size;
                Vector2 at = f.Pos + new Vector2(0f, Mathf.Max(2.15f, Eyes(f).y - f.Pos.y + .55f));
                for (int line = 0; line < 2; line++)
                {
                    float half = (line == 0 ? .56f : .34f) * grown;
                    for (int k = 0; k <= Brush.Steps; k++)
                    {
                        float v = k / (float)Brush.Steps * 2f - 1f;
                        Brush.Line[k] = at + new Vector2(v * half, high * Mathf.Sin(v * 8f + line * 1.6f) * (1f - v * v * .5f) - line * .13f);
                        Brush.Side[k] = Vector2.up;
                    }
                    Level(r, .046f, BellInk);
                    Level(r, .024f, Still);
                }
            });
        }

        /// <summary>The line, pointed at both ends.</summary>
        static void Level(Ribbon r, float half, Color c)
        {
            r.Break();
            for (int k = 0; k <= Brush.Steps; k++)
            {
                float t = k / (float)Brush.Steps, w = half * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Clamp(t, .004f, .996f)), .45f);
                r.Add(Brush.Line[k] - Brush.Side[k] * w, Brush.Line[k] + Brush.Side[k] * w, c, c);
            }
        }

        // =====================================================================================  listening
        /// <summary>Found: three strokes leap from the open palm the way he is. Lost: three drops go out one after the other over the head.</summary>
        void Listens(Fighter f, bool found)
        {
            Dyn("NagiListens", MeshKit.Alpha, Order + 56, found ? .34f : .62f, false, (r, u) =>
            {
                if (f == null || f.rig == null) return;
                if (found)
                {
                    float go = Brush.Out(Mathf.Clamp01(u * 2.5f + .15f)), left = 1f - Brush.Smooth(.45f, 1f, u);
                    Vector2 at = HandL(f);
                    for (int i = -1; i <= 1; i++)
                    {
                        Vector2 d = KMath.Dir(i * 27f);
                        d.x *= f.facing;
                        Vector2 a = at + d * (.20f + .16f * go), b = a + d * ((i == 0 ? .48f : .32f) * go);
                        Brush.Splinter(r, a - d * .03f, b + d * .05f, 0f, .052f * left, .7f, BellInk);
                        Brush.Splinter(r, a, b, 0f, .028f * left, .7f, Patina);
                    }
                    return;
                }
                Vector2 head = f.Pos + new Vector2(0f, Eyes(f).y - f.Pos.y + .62f);
                for (int i = 0; i < 3; i++)
                {
                    float gone = Brush.Smooth(.25f + .22f * i, .42f + .22f * i, u), size = .062f * (1f - gone) * Brush.Out(Mathf.Clamp01(u * 9f + .3f));
                    Vector2 p = head + new Vector2(f.facing * (.21f * (i - 1)), -.12f * gone);
                    if (size < .008f) continue;
                    Blot(r, p, size + .018f, BellInk);
                    Blot(r, p, size, Still);
                }
            });
        }

        /// <summary>Nagi is deaf: the ring he turned back goes on round the hood, a broken hoop that shakes, until Nagi hears again.</summary>
        void Deafening(Fighter f)
        {
            float lasts = Tuning.Get<NagiTuning>().deaf / 60f;
            Dyn("NagiDeaf", MeshKit.Alpha, Order + 47, lasts, false, (r, u) =>
            {
                if (f == null || f.rig == null || f.state == FState.KO) return;
                float t = u * lasts, left = 1f - Brush.Smooth(.8f, 1f, u);
                Vector2 at = Eyes(f) + new Vector2(-f.facing * .06f, .10f);
                for (int i = 0; i < 5; i++)
                {
                    float a = i * 72f + t * 210f, size = .50f + .030f * Mathf.Sin(t * 70f + i * 2f);
                    Hoop(r, at, size, size * .92f, 0f, .034f * left, .004f, a, a - 27f, a + 27f, BellInk);
                    Hoop(r, at, size, size * .92f, 0f, .018f * left, .002f, a, a - 22f, a + 22f, i % 2 == 0 ? Color.white : Bronze);
                }
            });
        }

        /// <summary>One ear on the deck: rounds run in to it from both sides. Nobody else's run inward.</summary>
        void Listening(Fighter f)
        {
            float start = f.MoveTime;
            WardenRide("NagiEar", f, f.move.total - 14f, (r, u) =>
            {
                Vector2 at = new(HandL(f).x, Floor(f) + .07f);
                for (int i = 0; i < 3; i++)
                {
                    float k = Mathf.Repeat((f.MoveTime - start) / 30f + i / 3f, 1f), size = Mathf.Lerp(.95f, .14f, k), half = .024f * Mathf.Sin(Mathf.PI * k);
                    Hoop(r, at, size, size * .085f, 0f, half + .012f, half + .006f, 90f, 0f, 360f, BellInk);
                    Hoop(r, at, size, size * .085f, 0f, half * .6f, half * .4f, 90f, 0f, 360f, Patina);
                }
            });
        }

        /// <summary>Where You Stood: the open palm shows the way.</summary>
        void Points(Fighter f)
        {
            float start = f.MoveTime;
            WardenRide("NagiPoints", f, f.move.hits[0].from - 6f, (r, u) =>
            {
                Vector2 at = HandL(f), d = Vector2.right * f.facing;
                for (int i = 0; i < 3; i++)
                {
                    float k = Mathf.Repeat((f.MoveTime - start) / 15f + i / 3f, 1f), half = .040f * Mathf.Sin(Mathf.PI * Mathf.Min(1f, k + .12f));
                    Vector2 a = at + d * (.20f + .72f * k);
                    Brush.Splinter(r, a - d * .03f, a + d * .21f, 0f, half + .014f, .6f, BellInk);
                    Brush.Splinter(r, a, a + d * .17f, 0f, half * .6f, .6f, Still);
                }
            });
        }

        // =====================================================================================  the vow and the note
        /// <summary>The surplice: round the bell with it, or off it.</summary>
        void Cloth(Vector2 at, float way, bool falls)
        {
            Dyn("NagiCloth", MeshKit.Alpha, Order + 42, falls ? .66f : .42f, false, (r, u) =>
            {
                float left = 1f - Brush.Smooth(.72f, 1f, u);
                for (int k = 0; k <= Brush.Steps; k++)
                {
                    float t = k / (float)Brush.Steps;
                    Brush.Line[k] = falls
                        ? at + new Vector2(way * (.10f + .55f * t + .35f * u), .22f - 1.5f * u * u * (1.2f - .5f * t) + .09f * Mathf.Sin(t * 7f + u * 9f))
                        : at + new Vector2(Mathf.Cos(t * 9f * u + 1f) * (.34f - .10f * u), .20f - .40f * t + .06f * Mathf.Sin(t * 9f * u));
                }
                for (int k = 0; k <= Brush.Steps; k++)
                {
                    Vector2 d = (Brush.Line[Mathf.Min(Brush.Steps, k + 1)] - Brush.Line[Mathf.Max(0, k - 1)]).normalized;
                    Brush.Side[k] = new Vector2(-d.y, d.x);
                }
                Level(r, .115f * left, BellInk);
                Level(r, .090f * left, BellCloth);
                for (int k = 0; k <= Brush.Steps; k++) Brush.Line[k] += Brush.Side[k] * (.055f * left);
                Level(r, .012f * left, BellGold);
            });
        }

        /// <summary>The note leaves: the one great thing. Three whole rounds stand out from the bell at once, the deck jumps, and everything green comes off the bronze.</summary>
        void Rung(Fighter f)
        {
            Vector2 at = Bell(f), feet = Feet(f);
            float way = f.facing;
            GameFeel.Shake(.45f);
            BellFlakes(at, way, 14, 1.9f);
            BellStone(new Vector2(at.x, feet.y), 1.7f, false);
            Dyn("NagiNote", MeshKit.Alpha, Order + 45, .32f, false, (r, u) =>
            {
                float left = 1f - Brush.Smooth(.2f, 1f, u);
                for (int k = 0; k < 3; k++)
                {
                    float go = Brush.Out(Mathf.Clamp01(u * 1.7f - k * .13f)), size = .30f + (.86f - .20f * k) * go;
                    if (go <= 0f || left < .14f) continue;
                    Hoop(r, at, size, size, 0f, (.105f - .02f * k) * left + .012f * left, .03f * left, way > 0f ? 0f : 180f, 0f, 360f, BellInk);
                    Hoop(r, at, size, size, 0f, (.070f - .014f * k) * left, .012f * left, way > 0f ? 0f : 180f, 0f, 360f, k == 1 ? BellGold : k == 0 ? Bronze : Patina);
                }
                Brush.Spark(r, at, 8f, .95f * (1f - Brush.Smooth(0f, .6f, u)), BellInk, Color.white);
            });
        }

        /// <summary>It has come home: the rounds fall in on Nagi, and break.</summary>
        void ComesHome(Fighter f)
        {
            Vector2 at = Chest(f);
            BellFlakes(at, -f.facing, 12, 1.5f);
            Dyn("NagiHome", MeshKit.Alpha, Order + 45, .5f, false, (r, u) =>
            {
                float left = 1f - Brush.Smooth(.6f, 1f, u);
                for (int k = 0; k < 3 && left > .1f; k++)
                {
                    float size = Mathf.Lerp(1.45f - .35f * k, .20f, Brush.Out(Mathf.Clamp01(u * 1.6f)));
                    for (int i = 0; i < 4; i++)
                    {
                        float a = i * 90f + 34f * k + 90f * u, open = Mathf.Lerp(43f, 20f, u);
                        Hoop(r, at, size, size, 0f, .050f * left, .008f, a, a - open, a + open, BellInk);
                        Hoop(r, at, size, size, 0f, .028f * left, .004f, a, a - open + 4f, a + open - 4f, k == 1 ? BellGold : Patina);
                    }
                }
            });
        }

        // =====================================================================================  the hush, painted for NagiHushView
        /// <summary>
        /// The ground of it: inside, the colour goes a little out of the street, most at the deck and nothing over their heads. It ends at an edge that is drawn. Waves come up to that edge from outside and
        /// stop there; within it the water lies level. In the last second the edge comes apart into dashes.
        /// </summary>
        internal static void HushGround(Ribbon r, float left, float right, float deck, float open, float t, bool lifts)
        {
            if (open <= .01f || right - left < .1f) return;
            Color ash = KMath.Hex("#A7AFA6"), low = Brush.Fade(ash, .40f * open), mid = Brush.Fade(ash, .30f * open), none = Brush.Fade(ash, 0f);
            r.Break();
            r.Add(new Vector2(left, deck - .22f), new Vector2(right, deck - .22f), none, none);
            r.Add(new Vector2(left, deck), new Vector2(right, deck), low, low);
            r.Add(new Vector2(left, deck + 1.5f), new Vector2(right, deck + 1.5f), mid, mid);
            r.Add(new Vector2(left, deck + 3.6f), new Vector2(right, deck + 3.6f), none, none);
            r.Break();
            HushEdge(r, left, deck, -1f, open, t, lifts);
            HushEdge(r, right, deck, 1f, open, t, lifts);
        }

        static void HushEdge(Ribbon r, float x, float deck, float outward, float open, float t, bool lifts)
        {
            float high = 2.9f * open;
            int pieces = lifts ? 7 : 1;
            for (int i = 0; i < pieces; i++)
            {
                float a = i / (float)pieces, b = lifts ? a + .55f / pieces : 1f, sway = lifts ? .035f * Mathf.Sin(t * 31f + i * 2f) : 0f;
                Vector2 p = new(x + sway, deck + high * a), q = new(x - sway, deck + high * b);
                float w = 1f - .6f * a;
                Brush.Splinter(r, p, q, 0f, .066f * w, lifts ? .4f : .08f, BellInk);
                Brush.Splinter(r, p + Vector2.up * .03f, q - Vector2.up * .05f, 0f, .036f * w, lifts ? .4f : .08f, Bronze);
                Brush.Splinter(r, p + new Vector2(-outward * .008f, .05f), Vector2.Lerp(p, q, .7f), 0f, .009f * w, .1f, Patina);
            }
            // outside: small waves that come up to it, and are gone
            for (int i = 0; i < 3; i++)
            {
                float k = Mathf.Repeat(t * .8f + i / 3f, 1f), size = .115f * Mathf.Sin(Mathf.PI * Mathf.Min(1f, k * 1.15f)) * open;
                if (size < .02f) continue;
                Vector2 c = new(x + outward * (.92f - .80f * k), deck + .015f);
                Hoop(r, c, size, size * .9f, 0f, .026f, .016f, 90f, 0f, 180f, BellInk);
                Hoop(r, c, size, size * .9f, 0f, .012f, .005f, 90f, 6f, 174f, Bronze);
            }
            // inside: level
            for (int i = 0; i < 3; i++)
            {
                float y = deck + .045f + .055f * i, from = .07f + .05f * i, to = .95f - .23f * i;
                Brush.Splinter(r, new Vector2(x - outward * from, y), new Vector2(x - outward * to * open, y), 0f, .021f, .12f, BellInk);
                Brush.Splinter(r, new Vector2(x - outward * (from + .02f), y), new Vector2(x - outward * (to - .05f) * open, y), 0f, .009f, .12f, Still);
            }
        }

        /// <summary>
        /// How loud he is, at his feet. Quiet: one small still round. Between: two, wider, that go out. Heard: three heavy ones a stride wide, and strokes leap up from the outermost. It can be told from the
        /// shape alone.
        /// </summary>
        internal static void HushRipples(Ribbon r, Vector2 feet, int loud, float run)
        {
            Color c = loud switch { 0 => NagiHushView.Grey, 1 => NagiHushView.Amber, _ => NagiHushView.Red };
            float wide = loud switch { 0 => .30f, 1 => .64f, _ => 1.02f }, half = loud switch { 0 => .013f, 1 => .023f, _ => .036f };
            Vector2 at = feet + Vector2.up * .05f;
            for (int i = 0; i <= loud; i++)
            {
                float u = loud == 0 ? .92f + .08f * Mathf.Sin(run * Mathf.PI * 2f) : (i + run) / (loud + 1f), size = Mathf.Lerp(.17f, wide, u), w = half * (loud == 0 ? 1f : 1.1f - .75f * u * u);
                Hoop(r, at, size, size * .13f, 0f, w + .017f, w + .010f, 90f, 0f, 360f, BellInk);
                Hoop(r, at, size, size * .13f, 0f, w, w * .7f, 90f, 0f, 360f, c);
            }
            if (loud < 2) return;
            for (int i = 0; i < 6; i++)
            {
                float s = i < 3 ? -1f : 1f, k = i % 3, leap = Mathf.Sin(Mathf.PI * Mathf.Repeat(run + k * .33f, 1f));
                Vector2 a = at + new Vector2(s * (.58f + .21f * k), .02f), b = a + new Vector2(s * (.05f + .05f * k), .15f + .22f * leap);
                Brush.Splinter(r, a, b, 0f, .036f, .3f, BellInk);
                Brush.Splinter(r, a + Vector2.up * .025f, Vector2.Lerp(a, b, .84f), 0f, .018f, .3f, c);
            }
        }

        /// <summary>Where the last noise was: a small bell hangs over the place from nothing, and a round lies under it. It shrinks as it is forgotten. White, with a line down to the deck, when Dead Calm is
        /// on its way there.</summary>
        internal static void HushPlace(Ribbon r, Vector2 at, float old, float t, bool struck)
        {
            float size = Mathf.Lerp(1f, .62f, old), sway = 9f * Mathf.Sin(t * 3.1f) * (struck ? 0f : 1f);
            Color c = struck ? Color.white : Bronze;
            Hoop(r, at + Vector2.up * .05f, .36f * size, .052f * size, 0f, .036f, .030f, 90f, 0f, 360f, BellInk);
            Hoop(r, at + Vector2.up * .05f, .36f * size, .052f * size, 0f, .016f, .012f, 90f, 0f, 360f, c);
            Vector2 top = at + Vector2.up * (.72f * size + .10f);
            for (int pass = 0; pass < 2; pass++)
            {
                float g = pass == 0 ? .026f : 0f;
                Color col = pass == 0 ? BellInk : c;
                r.Break();
                const int n = 9;
                for (int i = 0; i <= n; i++)
                {
                    float u = i / (float)n, w = (.055f + .085f * Mathf.Sqrt(u) + (u > .82f ? .035f * (u - .82f) / .18f : 0f)) * size + g, y = -.30f * size * u + (i == 0 ? g : i == n ? -g : 0f);
                    r.Add(top + KMath.Rot(new Vector2(-w, y), sway), top + KMath.Rot(new Vector2(w, y), sway), col, col);
                }
            }
            for (int i = 0; i < 2; i++)
            {
                float y = -(.09f + .11f * i) * size, w = (.085f + .025f * i) * size;
                Vector2 a = top + KMath.Rot(new Vector2(-w, y), sway), b = top + KMath.Rot(new Vector2(w, y), sway);
                Brush.Splinter(r, a, b, 0f, .012f, .5f, struck ? BellInk : BellGold);
            }
            Blot(r, top + KMath.Rot(new Vector2(0f, .045f * size), sway), .045f * size + .016f, BellInk);
            Blot(r, top + KMath.Rot(new Vector2(0f, .045f * size), sway), .026f * size, c);
            if (struck) Brush.Splinter(r, top + Vector2.down * (.36f * size), at + Vector2.up * .07f, 0f, .034f, .3f, BellInk);
            if (struck) Brush.Splinter(r, top + Vector2.down * (.38f * size), at + Vector2.up * .10f, 0f, .015f, .3f, Color.white);
        }
    }
}
