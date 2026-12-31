using Kage.CombatLab;
using UnityEngine;
using static Kage.ActOnePlaces;

namespace Kage
{
    /// <summary>The few things that are seen of Soma. White lies between two lines of ink everywhere, or the sky would eat it.</summary>
    public partial class Vfx
    {
        static readonly Color SomaInk = KMath.Hex("#120D0B"), SomaPale = KMath.Hex("#FBF4DF"), SomaMist = KMath.Hex("#CDBE98"), SomaSand = KMath.Hex("#8F6B2C"), SomaStraw = KMath.Hex("#E9C24A");

        /// <summary>The hair, along the line that is laid: ink that opens to its full width and shuts, and one thread of light down the middle of it.</summary>
        internal static void Hairline(Ribbon r, float from, float to, float light, float ink, float left)
        {
            if (to - from < .03f || left < .05f) return;
            const int n = 26;
            for (int pass = 0; pass < 2; pass++)
            {
                float half = (pass == 0 ? light + ink : light) * left;
                Color c = pass == 0 ? SomaInk : Color.white;
                r.Break();
                for (int i = 0; i <= n; i++)
                {
                    float u = i / (float)n, s = Mathf.Lerp(from, to, u) * Brush.Steps;
                    int k = Mathf.Min(Brush.Steps - 1, (int)s);
                    // fuller on the side the edge went to, and drawn out long behind
                    float w = half * Mathf.Min(1f, Mathf.Pow(u * 6f, .8f)) * Mathf.Pow(1f - u, .55f) + (pass == 0 ? .004f : .0015f);
                    Vector2 p = Vector2.Lerp(Brush.Line[k], Brush.Line[k + 1], s - k), side = Vector2.Lerp(Brush.Side[k], Brush.Side[k + 1], s - k);
                    r.Add(p - side * (w * (pass == 0 ? .72f : 1f)), p + side * (w * (pass == 0 ? 1.28f : 1f)), c, c);
                }
            }
        }

        static void HairFrom(Ribbon r, Vector2 a, Vector2 b, float bow, float light, float ink, float left)
        {
            Brush.Straight(a, b, bow);
            Hairline(r, 0f, 1f, light, ink, left);
        }

        void SomaSpark(Vector2 at, float size, float frames)
        {
            Dyn("SomaSpark", MeshKit.Alpha, Order + 48, frames / 60f, false, (r, u) => Brush.Spark(r, at, 90f, size * (1f - u * u), SomaInk, Color.white));
        }

        internal void SomaGlint(Fighter f)
        {
            if (f?.move == null || f.rig == null || Among(OneCut, f.move.id)) return;         // in One Cut the foot tells, and only the foot
            Now(f);
            WardenRide("SomaGlint", f, f.MoveTime + 9f, (r, u) =>
            {
                var w = Coming(f);
                Vector2 at = HairTrail.Cuts(f, w, true) && !HairTrail.Cuts(f, w, false) && OffWeapon(f, .8f, out var near) ? near : Weapon(f, .8f);
                Brush.Spark(r, at.y > Floor(f) + 3.2f ? Weapon(f, .2f) : at, 90f, .24f * (1f - u * u), SomaInk, Color.white);
            });
        }

        // =====================================================================================  breath and dust
        /// <summary>
        /// A breath goes out at his mouth: a pale wisp with a dark edge that curls up at its end and thins. It is the truest thing about him: one breath, one cut.
        /// </summary>
        void SomaBreath(Fighter f, float size)
        {
            Vector2 mouth = Eyes(f) + new Vector2(f.facing * .10f, -.15f);
            float way = f.facing;
            Dyn("SomaBreath", MeshKit.Alpha, Order + 45, .44f * Mathf.Sqrt(size), false, (r, u) =>
            {
                float go = Brush.Out(Mathf.Clamp01(u * 1.5f + .34f)), left = 1f - Brush.Smooth(.35f, 1f, u);
                for (int k = 0; k <= Brush.Steps; k++)
                {
                    float t = k / (float)Brush.Steps, curl = t * t * (2.2f + 1.3f * u);
                    Vector2 p = new((.10f * u + .52f * go * t) * (1f - .30f * t * t), -.05f * t + .13f * go * (1f - Mathf.Cos(curl)) + .07f * u);
                    Brush.Line[k] = mouth + new Vector2(way * p.x, p.y) * size;
                }
                Vector2 last = Vector2.up;
                for (int k = 0; k <= Brush.Steps; k++)
                {
                    Vector2 d = Brush.Line[Mathf.Min(Brush.Steps, k + 1)] - Brush.Line[Mathf.Max(0, k - 1)];
                    if (d.sqrMagnitude > 1e-8f) last = new Vector2(-d.y, d.x).normalized;
                    Brush.Side[k] = last;
                }
                Wisp(r, (.050f * left + .019f) * size * Mathf.Clamp01(left * 4f), SomaInk);
                Wisp(r, .050f * left * size, SomaPale);
                for (int k = 0; k <= Brush.Steps; k++) Brush.Line[k] -= Brush.Side[k] * (.020f * left * size * way);
                Wisp(r, .017f * left * size, SomaMist);
            });
        }

        /// <summary>Along the line, thin at the mouth and fullest before its end.</summary>
        static void Wisp(Ribbon r, float half, Color c)
        {
            if (half < .003f) return;
            r.Break();
            for (int k = 0; k <= Brush.Steps; k++)
            {
                float t = k / (float)Brush.Steps, w = half * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow(Mathf.Clamp(t, .002f, .998f), 1.35f)), .7f);
                r.Add(Brush.Line[k] - Brush.Side[k] * w, Brush.Line[k] + Brush.Side[k] * w, c, c);
            }
        }

        /// <summary>He breathes in: three wisps run to his mouth and are gone in it.</summary>
        void Inward(Fighter f)
        {
            float start = f.MoveTime;
            WardenRide("SomaInward", f, start + 24f, (r, u) =>
            {
                Vector2 mouth = Eyes(f) + new Vector2(f.facing * .08f, -.15f);
                for (int i = 0; i < 3; i++)
                {
                    float k = Mathf.Clamp01((f.MoveTime - start + 5f - i * 4f) / 16f);
                    if (k <= 0f || k >= 1f) continue;
                    Vector2 d = KMath.Dir(24f - 26f * i);
                    d.x *= f.facing;
                    Vector2 a = mouth + d * (.95f * (1f - k)), b = mouth + d * (.95f * (1f - k) + .40f * Mathf.Sin(Mathf.PI * k));
                    float half = .034f * Mathf.Sin(Mathf.PI * k);
                    Brush.Splinter(r, a, b, .05f * (i - 1), half + .016f, .3f, SomaInk);
                    Brush.Splinter(r, a, b, .05f * (i - 1), half, .3f, SomaPale);
                }
            });
        }

        /// <summary>The sandal on the stone: sand in low flat puffs with an ink edge, and one straw out of the plait.</summary>
        void SomaDust(Vector2 p, float size, float way)
        {
            Dyn("SomaDust", MeshKit.Alpha, BehindBothOf(-520), .46f, false, (r, u) =>
            {
                float go = Brush.Out(Mathf.Clamp01(u * 1.3f + .12f)), left = 1f - Brush.Smooth(.3f, 1f, u);
                for (int pass = 0; pass < 2; pass++)
                    for (int i = 0; i < 4; i++)
                    {
                        float s = i == 3 ? -way : way, k = Brush.Dice(i + 3);
                        Vector2 a = p + new Vector2(s * size * (.05f + (.10f + .24f * i % .5f) * go), .035f), b = a + new Vector2(s * size * (.20f + .16f * k), size * (.05f + .13f * k) * (.3f + go));
                        Brush.Splinter(r, a, b, .05f * s * size, size * .058f * left + (pass == 0 ? .015f * Mathf.Clamp01(left * 3f) : 0f), .55f, pass == 0 ? SomaInk : i % 2 == 0 ? SomaMist : SomaSand);
                    }
                float t = u * .46f;
                Vector2 at = p + new Vector2(way * (.16f + .9f * t) * size, .05f + 1.7f * t - 4.4f * t * t);
                if (at.y > p.y) StrawPiece(r, at, 30f + 500f * t * way, .12f * size, 0);
            });
        }

        static void StrawPiece(Ribbon r, Vector2 at, float turn, float half, int cutEnd)
        {
            Vector2 d = KMath.Dir(turn), n = new(-d.y, d.x);
            for (int pass = 0; pass < 2; pass++)
            {
                float g = pass == 0 ? .012f : 0f, w = .013f + g;
                // one end is cut slanting
                Vector2 a = at - d * (half + g), b = at + d * (half + g), slant = d * (cutEnd == 0 ? 0f : .035f);
                Color c = pass == 0 ? SomaInk : SomaStraw;
                r.Break();
                r.Add(a - n * w - slant, a + n * w + slant, c, c);
                r.Add(b - n * w * .7f, b + n * w * .7f, c, c);
                r.Break();
            }
        }

        // =====================================================================================  what he meets
        /// <summary>
        /// A cut that lands: for the length of the hit-stop one short hair across the place, and when the world moves again a straw that was whole lies in the air in two halves, and they fall. The long line of
        /// the edge comes with them (<see cref="HairTrail"/>).
        /// </summary>
        internal void SomaCuts(Vector2 p, Vector2 d, float size)
        {
            d = d.sqrMagnitude > .01f ? d.normalized : Vector2.right;
            Vector2 lie = Mathf.Abs(d.y) > .35f ? d : KMath.Rot(d, d.x >= 0f ? -13f : 13f);
            Dyn("SomaNick", MeshKit.Alpha, Order + 52, .17f, true, (r, u) =>
                HairFrom(r, p + lie * (size * .95f), p - lie * (size * 1.05f), .02f, .017f * (1f - .5f * u), .034f, 1f - u * u));
            Dyn("SomaStraw", MeshKit.Alpha, Order + 50, .50f, false, (r, u) =>
            {
                float t = u * .50f, left = 1f - Brush.Smooth(.8f, 1f, u);
                Vector2 n = new(-lie.y, lie.x);
                if (n.y < 0f) n = -n;
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector2 at = p + n * (s * size * (.20f + .55f * t)) + d * (.45f * t) + Vector2.down * (3.2f * t * t);
                    StrawPiece(r, at, KMath.Ang(n) + (s < 0 ? 180f : 0f) + s * 210f * t, size * .21f * left, 1);
                }
            });
        }

        /// <summary>An elbow, a palm, the end of the scabbard, or a guard: two dull chips and nothing white.</summary>
        internal void SomaKnocks(Vector2 p, Vector2 d, float size)
        {
            d = d.sqrMagnitude > .01f ? d.normalized : Vector2.right;
            Dyn("SomaKnocks", MeshKit.Alpha, Order + 50, .20f, true, (r, u) =>
            {
                float go = Brush.Out(u + .1f), left = 1f - u * u;
                for (int pass = 0; pass < 2; pass++)
                    for (int i = -1; i <= 1; i++)
                    {
                        Vector2 lie = KMath.Rot(d, i * 48f), a = p + lie * (size * (.08f + .30f * go));
                        Brush.Splinter(r, a, a + lie * (size * (i == 0 ? .62f : .44f)), .02f * i, size * .085f * left + (pass == 0 ? .015f * left : 0f), .4f, pass == 0 ? SomaInk : SomaMist);
                    }
            });
        }

        // =====================================================================================  what says that something is coming
        /// <summary>Chest to chest there is no foot to watch: a small light stands on what will strike.</summary>
        void SomaWarns(Fighter f)
        {
            WardenRide("SomaWarns", f, f.move.hits[0].from, (r, u) =>
            {
                Vector2 at = f.move.id == SomaAbilities.TurnedAway ? Weapon(f, 1f) : ActOnePlaces.Contact(f, f.move.hits[0]);
                at.y = Mathf.Max(at.y, Floor(f) + .16f);
                Brush.Spark(r, at, 90f, Mathf.Lerp(.27f, .15f, Mathf.Clamp01(u * 2.2f)), SomaInk, Color.white);
            });
        }

        /// <summary>The Held Breath: everything stops, and so does the dust in the air round him. As the foot goes out it falls.</summary>
        void Motes(Fighter f)
        {
            var m = f.move;
            Vector2 at = f.Pos;
            float foot = m.hits[0].from - 20f;
            Track("SomaMotes", MeshKit.Alpha, Order + 44, (m.total + 12f) / 30f, (r, _) =>
            {
                if (!Playing(f, m)) return false;
                float t = f.MoveTime, falls = Mathf.Max(0f, t - foot) / 60f, came = Brush.Out(Mathf.Clamp01((t - 11f) / 5f));
                if (falls > .55f) return false;
                for (int i = 0; i < 9; i++)
                {
                    float x = -1.05f + 2.4f * Brush.Dice(i * 2 + 5), y = .55f + 1.9f * Brush.Dice(i * 3 + 1);
                    Vector2 p = at + new Vector2(f.facing * x, y - 6f * falls * falls);
                    if (p.y < Floor(f) + .03f) continue;
                    float size = (.030f + .022f * Brush.Dice(i + 20)) * came;
                    if (i % 3 == 0) { StrawPiece(r, p, 40f + i * 47f + 260f * falls, size * 1.9f, 0); continue; }
                    Blot(r, p, size + .013f, SomaInk);
                    Blot(r, p, size, SomaPale);
                }
                return true;
            });
        }

        /// <summary>Eyes Shut: a lid, shut, over his head for as long as he listens. The white goes out of his face under it.</summary>
        void Lids(Fighter f)
        {
            var m = f.move;
            float start = f.MoveTime;
            WardenRide("SomaLids", f, m.counterTo + 1f, (r, u) =>
            {
                float pop = Brush.Out(Mathf.Clamp01((f.MoveTime - start + 2f) / 4f));
                Vector2 at = new(f.Pos.x + f.facing * .05f, Eyes(f).y + .72f);
                for (int pass = 0; pass < 2; pass++)
                {
                    float g = pass == 0 ? .018f : 0f;
                    Color c = pass == 0 ? SomaInk : Color.white;
                    Hoop(r, at + Vector2.up * .12f, .23f * pop, .16f * pop, 0f, .026f + g, .012f + g, 270f, 198f, 342f, c);
                    for (int i = -1; i <= 1; i++)
                    {
                        Vector2 root = at + new Vector2(.11f * i, -.075f + .035f * Mathf.Abs(i)) * pop;
                        Brush.Splinter(r, root, root + new Vector2(.05f * i, -.10f) * pop, 0f, .011f + g, .25f, c);
                    }
                }
                if (f.MoveTime - start < 9f) Brush.Spark(r, Eyes(f), 0f, .22f * (1f - (f.MoveTime - start) / 9f), SomaInk, Color.white);
            });
        }

        /// <summary>Crossed: two short hairs over the place where the blades lie on each other, as long as they do.</summary>
        void CrossSign(Fighter f)
        {
            WardenRide("SomaCross", f, f.move.counterTo + 1f, (r, u) =>
            {
                Vector2 at = Chest(f) + new Vector2(f.facing * .48f, .10f);
                if (OffWeapon(f, .45f, out var near)) at = Vector2.Lerp(near, Weapon(f, .25f), .35f);
                float grown = Brush.Out(Mathf.Clamp01(u * 7f + .35f)), beat = 1f + .08f * Mathf.Sin(f.MoveTime * .35f);
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector2 d = KMath.Dir(90f + 42f * s) * (.36f * grown * beat);
                    HairFrom(r, at + d, at - d, 0f, .016f, .022f, 1f);
                }
            });
        }

        /// <summary>The Swallow Turns: the edge goes over, and a light runs up it from the guard to the point.</summary>
        void AlongEdge(Fighter f)
        {
            WardenRide("SomaEdge", f, f.move.hits[^1].from - 1f, (r, u) =>
            {
                Vector2 a = Weapon(f, 0f), b = Weapon(f, 1f), d = (b - a).normalized, n = new(-d.y * f.facing, d.x * f.facing);
                float at = Mathf.Lerp(-.05f, 1.02f, Brush.Out(u));
                HairFrom(r, Vector2.Lerp(a, b, Mathf.Min(1f, at + .06f)) + n * .05f, Vector2.Lerp(a, b, Mathf.Max(0f, at - .5f * (1f - .6f * u))) + n * .05f, 0f, .016f, .020f, 1f);
                Brush.Spark(r, Vector2.Lerp(a, b, at) + n * .05f, KMath.Ang(d) + 90f, .24f * (1f - u * .5f), SomaInk, Color.white);
            });
        }

        /// <summary>He looks, and it shows where: a glance over his head, level and near, or level and long.</summary>
        void Glance(Fighter f)
        {
            var him = f.opponent;
            float far = him != null ? Mathf.Abs(him.Pos.x - f.Pos.x) : 9f;
            bool up = him != null && !him.Grounded;
            float start = f.MoveTime;
            WardenRide("SomaGlance", f, f.move.total - 2f, (r, u) =>
            {
                Vector2 d = up ? new Vector2(.45f * f.facing, 1f).normalized : new Vector2(f.facing, far <= SomaLastStair.Near ? -.30f : -.03f).normalized, eye = Eyes(f) + d * .16f;
                float grown = Brush.Out(Mathf.Clamp01((f.MoveTime - start + 1.5f) / 5f)), left = 1f - Brush.Smooth(.6f, 1f, u), reach = up ? .85f : far <= SomaLastStair.Near ? .55f : 1.35f;
                HairFrom(r, eye + d * (reach * grown), eye, 0f, .017f, .022f, left);
                Brush.Spark(r, eye + d * (reach * grown), KMath.Ang(d), .20f * left, SomaInk, Color.white);
            });
        }

        // =====================================================================================  The Empty Scabbard
        /// <summary>The cord round his sleeves is pulled tight: its two ends snap out, lemon at the tips.</summary>
        void Tied(Fighter f)
        {
            Vector2 at = Chest(f) + new Vector2(-f.facing * .20f, .16f);
            float way = -f.facing;
            Dyn("SomaCord", MeshKit.Alpha, Order + 42, .30f, false, (r, u) =>
            {
                float go = Brush.Out(Mathf.Clamp01(u * 2.4f + .1f)), left = 1f - Brush.Smooth(.6f, 1f, u);
                for (int s = 0; s < 2; s++)
                {
                    Vector2 b = at + new Vector2(way * (.62f + .14f * s) * go, .22f - .32f * s - .10f * u);
                    Brush.Splinter(r, at, b, (.13f - .2f * s) * (1f - u), .036f * left, .75f, SomaInk);
                    Brush.Splinter(r, Vector2.Lerp(at, b, .68f), b, (.02f - .03f * s) * (1f - u), .020f * left, .7f, SomaStraw);
                }
            });
        }

        /// <summary>The deck over exactly the stretch it will go: a hair laid on the stone with a stop at each end, and notches that run along it the way it comes.</summary>
        void ScabbardLane(Vector2 pos, in CueArgs a)
        {
            var h = a.follow != null ? a.follow.GetComponent<Hazard>() : null;
            float half = a.size.x * .5f, way = a.owner != null ? a.owner.facing : 1f;
            Track("SomaLane", MeshKit.Alpha, BehindBothOf(8), a.seconds + 1f, (r, _) =>
            {
                if (h == null || !h.Alive || h.Struck) return false;
                float u = Mathf.Clamp01(h.Age / (float)Mathf.Max(1, h.TelegraphFrames));
                Vector2 low = pos + Vector2.up * .06f;
                Brush.Splinter(r, low + Vector2.left * half, low + Vector2.right * half, 0f, .034f, .5f, SomaInk);
                Brush.Splinter(r, low + Vector2.left * (half - .05f), low + Vector2.right * (half - .05f), 0f, .012f, .5f, Color.white);
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector2 end = pos + Vector2.right * (s * (half - .02f));
                    Brush.Splinter(r, end, end + Vector2.up * .34f, 0f, .030f, .3f, SomaInk);
                }
                for (int i = 0; i < 5; i++)
                {
                    float k = Mathf.Repeat(i / 5f + h.Age * (.012f + .014f * u), 1f), grown = Mathf.Min(1f, Mathf.Sin(Mathf.PI * k) * 2.4f);
                    Vector2 tip = low + new Vector2(way * half * (k * 1.8f - .9f), .17f);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Vector2 tail = tip + new Vector2(-way * .23f, .125f * s) * grown;
                        Brush.Splinter(r, tip + new Vector2(way * .03f, -.012f * s), tail, 0f, .044f * grown, .3f, SomaInk);
                        Brush.Splinter(r, tip, Vector2.Lerp(tip, tail, .84f), 0f, .019f * grown, .3f, SomaStraw);
                    }
                }
                return true;
            });
        }

        /// <summary>It goes: sand runs under it, and one hair lies on the deck where it has been.</summary>
        void ScabbardGoes(Vector2 pos, float wide, float way)
        {
            Dyn("SomaGoes", MeshKit.Alpha, BehindBothOf(7), .55f, false, (r, u) =>
            {
                float gone = 1f - (1f - u) * (1f - u), left = 1f - Brush.Smooth(.45f, 1f, u);
                Vector2 from = pos + new Vector2(-way * wide * .5f, .045f), at = from + new Vector2(way * wide * gone, 0f);
                HairFrom(r, at, Vector2.Lerp(from, at, .7f * u), 0f, .012f, .020f, left);
                for (int pass = 0; pass < 2; pass++)
                    for (int i = 0; i < 6; i++)
                    {
                        float k = i / 6f, born = gone - .09f * i;
                        if (born <= 0f) continue;
                        Vector2 p = from + new Vector2(way * wide * born, 0f);
                        float puff = (1f - k) * left;
                        Brush.Splinter(r, p, p + new Vector2(-way * (.34f - .03f * i), .10f + .12f * Brush.Dice(i)), .05f, .060f * puff + (pass == 0 ? .014f * Mathf.Clamp01(puff * 3f) : 0f), .5f, pass == 0 ? SomaInk : i % 2 == 0 ? SomaMist : SomaSand);
                    }
            });
        }
    }
}
