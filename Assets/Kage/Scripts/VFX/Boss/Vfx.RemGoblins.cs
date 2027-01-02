using Kage.CombatLab;
using UnityEngine;
using static Kage.ActOnePlaces;
using C = Kage.RemCues;

namespace Kage
{
    /// <summary>
    /// The goblins Corrupted Rem calls out of the deck (Boss/Abilities/RemAbilities.Goblins.cs), drawn anew on every frame from what each is doing: a hunched thing of wet ink with arms that are too long, plates of
    /// bone along its back and two violet slits. It moves on threes, as the fight moves it. Nothing here is started or stopped for one that lives: what it is, is what is seen. One that ends leaves its look behind
    /// (<see cref="RemMind.Last"/>), and that falls apart by itself.
    /// </summary>
    public partial class Vfx
    {
        // =====================================================================================  the pen
        // A goblin is drawn in its own metres: ahead is +x, its middle on the deck is zero. The pen puts that into the world. One pen is enough, they are drawn one after another.
        static Vector2 _gbAt, _gbPivot, _gbCutAt, _gbCutOff;
        static float _gbFace, _gbCos, _gbSin, _gbFloor, _gbSize;
        static bool _gbCut;

        static void GbPen(Vector2 at, float face, float turn, Vector2 pivot, float floor, float size = 1f)
        {
            (_gbAt, _gbFace, _gbPivot, _gbFloor, _gbSize, _gbCut) = (at, face, pivot, floor, size, false);
            (_gbCos, _gbSin) = (Mathf.Cos(turn * Mathf.Deg2Rad), Mathf.Sin(turn * Mathf.Deg2Rad));
        }

        /// <summary>A place of its body in the world: nothing of it is under the deck, and of one that is cut only the half that is meant.</summary>
        static Vector2 Gb(Vector2 p)
        {
            if (_gbCut)
            {
                float over = Vector2.Dot(p - _gbCutAt, _gbCutOff);
                if (over < 0f) p -= _gbCutOff * over;
            }
            Vector2 d = (p - _gbPivot) * _gbSize;
            d = new Vector2(d.x * _gbCos - d.y * _gbSin, d.x * _gbSin + d.y * _gbCos) + _gbPivot;
            return new Vector2(_gbAt.x + d.x * _gbFace, Mathf.Max(_gbFloor, _gbAt.y + d.y));
        }

        static void GbLimb(Ribbon r, Vector2 a, Vector2 b, float wa, float wb, float more, Color c)
        {
            Vector2 d = b - a;
            if (d.sqrMagnitude < 1e-5f) return;
            d.Normalize();
            Vector2 n = new(-d.y, d.x);
            wa += more; wb += more;
            r.Break();
            r.Add(Gb(a - d * wa * .8f + n * wa * .5f), Gb(a - d * wa * .8f - n * wa * .5f), c, c);
            r.Add(Gb(a + n * wa), Gb(a - n * wa), c, c);
            r.Add(Gb(b + n * wb), Gb(b - n * wb), c, c);
            r.Add(Gb(b + d * wb * .8f + n * wb * .5f), Gb(b + d * wb * .8f - n * wb * .5f), c, c);
            r.Break();
        }

        static void GbTooth(Ribbon r, Vector2 foot, Vector2 tip, float half, Color c)
        {
            Vector2 d = (tip - foot).normalized, n = new Vector2(-d.y, d.x) * half;
            r.AddTriangle(Gb(foot + n), Gb(tip), Gb(foot - n), c, c, c);
        }

        /// <summary>The joint between two bones, bent to the side of <paramref name="bend"/>.</summary>
        static Vector2 GbJoint(Vector2 a, Vector2 b, float one, float two, float bend)
        {
            Vector2 d = b - a;
            float far = Mathf.Clamp(d.magnitude, .02f, (one + two) * .995f), along = (one * one - two * two + far * far) / (2f * far), up = Mathf.Sqrt(Mathf.Max(0f, one * one - along * along));
            d.Normalize();
            return a + d * along + new Vector2(-d.y, d.x) * (up * bend);
        }

        // =====================================================================================  how it holds itself
        struct GbPose
        {
            public Vector2 hip, chest, head, handN, handF, footN, footF;
            /// <summary>Degrees its head is turned up, how far its jaw is open (0 to 1), and how far its claws are spread.</summary>
            public float look, jaw, claws;
        }

        static GbPose GbMix(in GbPose a, in GbPose b, float t) => new()
        {
            hip = Vector2.Lerp(a.hip, b.hip, t), chest = Vector2.Lerp(a.chest, b.chest, t), head = Vector2.Lerp(a.head, b.head, t), handN = Vector2.Lerp(a.handN, b.handN, t), handF = Vector2.Lerp(a.handF, b.handF, t),
            footN = Vector2.Lerp(a.footN, b.footN, t), footF = Vector2.Lerp(a.footF, b.footF, t), look = Mathf.Lerp(a.look, b.look, t), jaw = Mathf.Lerp(a.jaw, b.jaw, t), claws = Mathf.Lerp(a.claws, b.claws, t),
        };

        static Vector2 Gv(float x, float y) => new(x, y);
        static readonly GbPose GbLow = new() { hip = Gv(-.34f, .30f), chest = Gv(.06f, .33f), head = Gv(.44f, .29f), handN = Gv(.52f, .02f), handF = Gv(-.10f, .02f), footN = Gv(-.50f, .02f), footF = Gv(-.24f, .02f), look = -2f, jaw = .35f, claws = .9f };
        static readonly GbPose GbRears = new() { hip = Gv(-.22f, .36f), chest = Gv(-.02f, .66f), head = Gv(.24f, .84f), handN = Gv(.52f, .50f), handF = Gv(.40f, .28f), footN = Gv(-.34f, .02f), footF = Gv(-.04f, .02f), look = -4f, jaw = .8f, claws = 1.2f };
        static readonly GbPose GbTense = new() { hip = Gv(-.36f, .36f), chest = Gv(-.02f, .22f), head = Gv(.36f, .19f), handN = Gv(.48f, .02f), handF = Gv(-.16f, .02f), footN = Gv(-.40f, .02f), footF = Gv(-.20f, .02f), look = 12f, jaw = .2f, claws = 1f };
        static readonly GbPose GbFlies = new() { hip = Gv(-.28f, .02f), chest = Gv(.10f, .03f), head = Gv(.40f, .04f), handN = Gv(.74f, .26f), handF = Gv(.72f, -.20f), footN = Gv(-.76f, -.06f), footF = Gv(-.68f, .12f), look = -2f, jaw = 1f, claws = 1.3f };
        static readonly GbPose GbBall = new() { hip = Gv(-.14f, -.08f), chest = Gv(.06f, .12f), head = Gv(.20f, -.04f), handN = Gv(.04f, -.22f), handF = Gv(-.10f, -.20f), footN = Gv(.10f, -.24f), footF = Gv(.00f, -.24f), look = -50f, jaw = .4f, claws = .3f };
        static readonly GbPose GbHolds = new() { hip = Gv(-.14f, -.24f), chest = Gv(.02f, .06f), head = Gv(.16f, .24f), handN = Gv(.30f, .18f), handF = Gv(.26f, .02f), footN = Gv(.20f, -.40f), footF = Gv(.10f, -.30f), look = -26f, jaw = .2f, claws = .5f };

        static GbPose GbStands(in GoblinLook g)
        {
            int beat = g.stride / 3;
            float d0 = TkDie(g.seed + beat), d1 = TkDie(g.seed + beat * 3 + 7);
            switch (g.state)
            {
                case GoblinState.Pool:
                case GoblinState.Rises:
                {
                    // the arms first, straight up out of it; then the claws go into the deck, and it pulls
                    float t = g.state == GoblinState.Pool ? g.age - g.pool : g.age;
                    float reach = Brush.Smooth(-10f, -4f, t), claw = TkQuick((t + 1f) / 4f), pull = t < 4f ? 0f : Mathf.Floor((t - 3f) / 3f) * 3f / 10f;
                    var p = GbLow;
                    Vector2 deep = new(0f, -.80f);
                    (p.hip, p.chest, p.head) = (new Vector2(-.10f, .28f) + deep, new Vector2(.02f, .34f) + deep, new Vector2(.14f, .46f) + deep);
                    Vector2 upN = Gv(.20f, -.20f + .74f * reach), upF = Gv(-.06f, -.24f + .58f * Brush.Smooth(-7f, -1f, t));
                    (p.handN, p.handF) = (Vector2.Lerp(upN, Gv(.46f, .03f), claw), Vector2.Lerp(upF, Gv(-.34f, .03f), TkQuick((t - 2f) / 4f)));
                    (p.footN, p.footF, p.claws, p.jaw, p.look) = (Gv(-.20f, -.5f), Gv(.02f, -.5f), 1.2f, .9f, 30f);
                    var top = GbRears;
                    (top.handN, top.handF, top.hip, top.chest, top.head) = (Gv(.46f, .03f), Gv(-.34f, .03f), Gv(-.10f, .22f), Gv(.04f, .48f), Gv(.24f, .66f));
                    return GbMix(p, top, Mathf.Clamp01(pull));
                }
                case GoblinState.Crawls:
                {
                    if (g.waits)
                    {
                        // on its hands, up, a twitch of the head, and down again
                        float up = beat % 9 is 2 or 3 or 4 ? 1f : beat % 9 is 1 or 5 ? .45f : 0f;
                        var w = GbMix(GbLow, GbRears, up);
                        w.head += Gv(.05f * (d0 - .5f), .05f * (d1 - .5f));
                        w.look += 40f * (d1 - .5f);
                        return w;
                    }
                    var p = GbLow;
                    bool near = beat % 2 == 0, rushes = beat % 8 is 6 or 7;
                    float go = rushes ? .20f : .11f;
                    p.handN += Gv(near ? go : -go * 1.3f, near ? .0f : .02f);
                    p.handF += Gv(near ? -go : go * 1.2f, near ? .05f : 0f);
                    p.footN += Gv(near ? -go : go, near ? 0f : .03f);
                    p.footF += Gv(near ? go : -go, near ? .03f : 0f);
                    p.hip.y += near ? .05f : -.01f;
                    p.chest.y += near ? -.02f : .05f;
                    p.head += Gv(.03f * (d0 - .5f), .07f * (d1 - .5f));
                    p.look += 34f * (d0 - .5f);
                    if (rushes) { p.hip.y -= .05f; p.chest.y -= .07f; p.head += Gv(.08f, -.06f); p.jaw = .9f; }
                    return p;
                }
                case GoblinState.Signs:
                {
                    var p = GbMix(GbLow, GbTense, TkQuick(g.age / 4f));
                    // it does not move: only what it is about to do runs through it
                    float shake = g.age > 6 ? .008f * (g.age % 2 * 2 - 1) : 0f;
                    p.chest.x += shake; p.head.x += shake; p.hip.x -= shake;
                    return p;
                }
                case GoblinState.Leaps: return GbMix(GbTense, GbFlies, TkQuick((g.age + 2f) / 4f)) is var l && g.age < 2 ? GbLift(l, -.24f) : GbFlies;
                case GoblinState.Tumbles: return g.at.y > g.floor + .26f ? GbBall : GbMix(GbBall, GbLift(GbLow, -.22f), Brush.Smooth(10f, 22f, g.age));
                case GoblinState.Clings: return GbHolds;
                case GoblinState.Turned: return GbBall;
                default: return GbLow;
            }
        }

        static GbPose GbLift(GbPose p, float up)
        {
            Vector2 d = new(0f, up);
            p.hip += d; p.chest += d; p.head += d; p.handN += d; p.handF += d; p.footN += d; p.footF += d;
            return p;
        }

        // =====================================================================================  its body
        static void GbArm(Ribbon r, in GbPose p, bool near, float more, Color c)
        {
            const float arm = .40f;
            Vector2 hand = near ? p.handN : p.handF, from = p.chest + Gv(near ? .07f : -.01f, .02f), elbow = GbJoint(from, hand, arm, arm, hand.x < from.x ? -1f : 1f);
            GbLimb(r, from, elbow, .056f, .030f, more, c);
            GbLimb(r, elbow, hand, .034f, .024f, more, c);
            // the elbow is a thorn
            Vector2 up = (elbow - (from + hand) * .5f).normalized;
            GbTooth(r, elbow, elbow + up * (.10f + more), .026f + more * .8f, c);
            Vector2 d = (hand - elbow).normalized;
            if (hand.y < .06f) d = Gv(hand.x < from.x ? .6f : .95f, -.3f).normalized;
            Vector2 n = new(-d.y, d.x);
            for (int i = -1; i <= 1; i++) GbTooth(r, hand - d * .02f, hand + d * (.16f + more) + n * (i * .085f * p.claws), .022f + more * .8f, c);
        }

        static void GbLeg(Ribbon r, in GbPose p, bool near, float more, Color c)
        {
            const float leg = .27f;
            Vector2 foot = near ? p.footN : p.footF, knee = GbJoint(p.hip, foot, leg, leg, 1f);
            GbLimb(r, p.hip, knee, .064f, .036f, more, c);
            GbLimb(r, knee, foot, .038f, .024f, more, c);
            GbLimb(r, foot, foot + Gv(.10f, 0f), .024f, .012f, more, c);
        }

        static void GbTrunk(Ribbon r, in GbPose p, float more, Color c)
        {
            // bent like a bow that is drawn
            Vector2 span = p.chest - p.hip, hunch = new Vector2(-span.y, span.x).normalized * .09f;
            r.Break();
            Vector2 before = p.hip - span.normalized * .07f;
            for (int i = 0; i <= 7; i++)
            {
                float t = i / 7f, w = Mathf.Lerp(.07f, .125f, Mathf.Sin(Mathf.PI * (.15f + .70f * t))) * (i == 0 ? .5f : i == 7 ? .6f : 1f) + more;
                Vector2 q = p.hip - span.normalized * .07f + (span + span.normalized * .13f) * t + hunch * (4f * t * (1f - t)), d = i == 0 ? span.normalized : (q - before).normalized, n = new(-d.y, d.x);
                before = q;
                r.Add(Gb(q + n * w), Gb(q - n * w), c, c);
            }
            r.Break();
            GbLimb(r, p.chest, p.head, .066f, .050f, more, c);
        }

        /// <summary>A long skull, two horns of hair laid back, and its jaw hanging.</summary>
        static void GbHead(Ribbon r, in GbPose p, float more, Color c)
        {
            Vector2 a = KMath.Dir(p.look), m = new(-a.y, a.x), j = KMath.Dir(p.look - 12f - 34f * p.jaw);
            r.Break();
            r.Add(Gb(p.head - a * (.19f + more) + m * .040f), Gb(p.head - a * (.17f + more) - m * .010f), c, c);
            r.Add(Gb(p.head - a * .07f + m * (.125f + more)), Gb(p.head - a * .07f - m * (.075f + more)), c, c);
            r.Add(Gb(p.head + a * .07f + m * (.092f + more)), Gb(p.head + a * .06f - m * (.036f + more)), c, c);
            r.Add(Gb(p.head + a * (.25f + more) + m * .012f), Gb(p.head + a * (.25f + more) - m * .014f), c, c);
            r.Break();
            GbTooth(r, p.head - m * .04f - a * .02f, p.head - m * .05f + j * (.22f + more), .042f + more, c);
            for (int i = 0; i < 2; i++) GbTooth(r, p.head - a * (.05f + .07f * i) + m * .08f, p.head - a * (.25f + .05f * i + more) + m * (.19f - .07f * i), .032f + more * .8f, c);
        }

        /// <summary>One part of it over what is behind it: the light round it, the dark, and its ink. Each part has its own rim, or its arms would be lost before its body.</summary>
        static void GbPart(Ribbon r, in GbPose p, int part, Color rim, float light = .028f)
        {
            for (int pass = 0; pass < 3; pass++)
            {
                float more = pass == 0 ? light : pass == 1 ? light * .5f : 0f;
                Color c = pass == 0 ? rim : pass == 1 ? RmDark : RmInk;
                switch (part)
                {
                    case 0: GbArm(r, p, false, more, c); GbLeg(r, p, false, more, c); break;
                    case 1: GbTrunk(r, p, more, c); GbLeg(r, p, true, more, c); break;
                    case 2: GbArm(r, p, true, more, c); break;
                    default: GbHead(r, p, more, c); break;
                }
            }
        }

        /// <summary>The plates along its back, and its ribs.</summary>
        static void GbSpine(Ribbon r, in GbPose p, Color bone, Color dark, int seed)
        {
            Vector2 span = p.chest - p.hip, hunch = new Vector2(-span.y, span.x).normalized * .09f, n = hunch.normalized, d = span.normalized;
            for (int i = 0; i < 6; i++)
            {
                float t = .02f + i * .19f;
                Vector2 q = p.hip + span * t + hunch * (4f * t * (1f - t));
                float h = .070f + .060f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t)) + .02f * TkDie(seed + i);
                GbTooth(r, q + n * .080f, q + n * (.100f + h) - d * .060f, .046f, RmInk);
                GbTooth(r, q + n * .088f, q + n * (.078f + h) - d * .048f, .026f, i % 2 == 0 ? bone : dark);
            }
            for (int i = 0; i < 3; i++)
            {
                Vector2 q = p.hip + span * (.40f + .2f * i);
                GbLimb(r, q + n * .05f, q - n * .05f + d * .03f, .009f, .004f, 0f, dark);
            }
        }

        /// <summary>Its two eyes, violet and narrow, and teeth when its mouth is open.</summary>
        static void GbFace(Ribbon r, in GbPose p, Color bone, Color eye, Color heart)
        {
            Vector2 a = KMath.Dir(p.look), m = new(-a.y, a.x);
            for (int i = 0; i < 2; i++)
            {
                Vector2 e = p.head + a * (.110f - .115f * i) + m * (.030f + .020f * i);
                float s = i == 0 ? 1.05f : .95f;
                GbLimb(r, e - a * .038f * s + m * .018f, e + a * .040f * s - m * .010f, .024f * s, .010f * s, 0f, eye);
                GbLimb(r, e - a * .014f * s + m * .007f, e + a * .020f * s - m * .004f, .007f * s, .004f * s, 0f, heart);
            }
            if (p.jaw > .55f) for (int i = 0; i < 4; i++) GbTooth(r, p.head + a * (.06f + .045f * i) - m * .028f, p.head + a * (.06f + .045f * i) - m * .078f, .012f, bone);
        }

        static void GbBody(Ribbon r, in GbPose p, int seed, bool pale)
        {
            Color rim = pale ? RmPale : RmLight;
            GbPart(r, p, 0, pale ? RmPale : RmMid);
            GbPart(r, p, 1, rim);
            GbSpine(r, p, RmSoft, RmLight, seed);
            GbPart(r, p, 2, rim);
            GbPart(r, p, 3, rim);
            GbFace(r, p, RmSoft, pale ? RmPale : RmLight, RmSoft);
        }

        // =====================================================================================  the pool
        /// <summary>A tear in the deck with something wet in it: black, a torn rim that is lit, and bubbles that come up and break. <paramref name="open"/>: 0 shut to 1.</summary>
        static void RmPool(Ribbon r, float x, float floor, float half, float open, float t, int seed, Color rim, Color glow)
        {
            if (open <= .03f) return;
            Vector2 c = new(x, floor + .012f);
            float wide = half * open;
            for (int pass = 0; pass < 3; pass++)
            {
                const int k = 26;
                Color col = pass == 0 ? RmInk : pass == 1 ? rim : RmInk;
                float more = pass == 0 ? .045f : pass == 1 ? .022f : -.012f;
                r.Break();
                for (int i = 0; i <= k; i++)
                {
                    float u = i / (float)k * 2f - 1f, arch = Mathf.Sqrt(Mathf.Max(0f, 1f - u * u)), torn = TkDie(seed + i * 5 + (int)(t * 10f) * 3) - .5f;
                    float h = (.062f + .034f * torn) * arch * open + more * Mathf.Min(1f, arch * 2f);
                    Vector2 q = c + new Vector2(u * (wide + more), 0f);
                    r.Add(q + new Vector2(0f, Mathf.Max(0f, h)), q - new Vector2(0f, Mathf.Max(0f, h * .85f)), col, col);
                }
                r.Break();
            }
            // cracks that ran ahead of it
            for (int i = 0; i < 4; i++)
            {
                float s = i % 2 == 0 ? 1f : -1f, far = wide * (1.15f + .45f * TkDie(seed + i * 9));
                RmVein(r, c + new Vector2(s * wide * .9f, 0f), c + new Vector2(s * far, -.03f + .03f * i), seed + i * 7, .02f, .013f * open, rim, 5, .1f);
            }
            for (int i = 0; i < 5; i++)
            {
                float u = Mathf.Repeat(t * (1.5f + TkDie(seed + i)) + TkDie(seed + i * 3), 1f), s = (.030f + .034f * TkDie(seed + i * 13)) * open * Mathf.Min(1f, u * 3f);
                Vector2 q = c + new Vector2((TkDie(seed + i * 17) * 2f - 1f) * wide * .72f, .03f + .16f * u * u);
                if (u > .86f) { RmHoop(r, q, s * 1.5f, .006f, glow); continue; }
                TkHoop(r, q, s * .5f, s * .5f + .012f, rim, 1f);
                TkHoop(r, q, s * .5f, s * .5f, RmInk, 1f);
                TkHoop(r, q + new Vector2(-s * .3f, s * .35f), s * .12f, s * .12f, glow, 1f);
            }
        }

        // =====================================================================================  those that live
        sealed partial class RemPresence
        {
            /// <summary>Every goblin he has, its pool under both of them and itself before them.</summary>
            void Goblins()
            {
                if (RemMind.Peek(_f)?.Pack is not { } pack) return;
                foreach (var one in pack) if (!one.Gone) GbDraws(_behind, _front, one.look, _time);
            }
        }

        static void GbDraws(Ribbon under, Ribbon r, in GoblinLook g, float time)
        {
            bool coming = g.state is GoblinState.Pool or GoblinState.Rises;
            float open = g.state == GoblinState.Pool ? TkQuick(g.age / 9f) : coming ? 1f : g.state == GoblinState.Crawls && g.stride < 16 ? 1f - g.stride / 16f : 0f;
            RmPool(under, g.well, g.floor, .42f, open, time, g.seed, RmLight, RmSoft);
            if (g.state == GoblinState.Pool && g.age < g.pool - 10) return;

            var p = GbStands(g);
            bool air = g.state is GoblinState.Leaps or GoblinState.Tumbles or GoblinState.Clings or GoblinState.Turned;
            float turn = g.state switch
            {
                GoblinState.Leaps => KMath.Ang(new Vector2(Mathf.Abs(g.way.x), g.way.y)) * .8f,
                GoblinState.Tumbles => g.at.y > g.floor + .26f ? -g.age * 26f : 0f,
                GoblinState.Turned => g.age * 38f,
                _ => 0f,
            };
            if (g.state == GoblinState.Turned) GbMissile(r, g);
            else if (g.state == GoblinState.Leaps)
                // black hair of it still hangs where it was
                for (int i = 0; i < 4; i++)
                {
                    Vector2 back = -g.way.normalized, off = new Vector2(-back.y, back.x) * (.09f * (i - 1.5f));
                    float far = Mathf.Min(1f, g.age / 5f) * (.75f + .35f * TkDie(g.seed + i));
                    RmTalon(r, g.at + off, g.at + off + back * far, .044f, .05f * (i - 1.5f), g.seed + i * 7 + g.age / 3, .35f, RmInk);
                    RmTalon(r, g.at + off, g.at + off + back * (far * .8f), .016f, .05f * (i - 1.5f), g.seed + i * 7 + g.age / 3, .35f, RmMid);
                }
            GbPen(g.at, g.face, turn, air ? Vector2.zero : Gv(0f, .3f), g.floor);
            GbBody(r, p, g.seed, g.taken && g.age / 3 % 2 == 0);

            // it is wet: it drips, and what has dripped runs out on the deck
            if (g.state != GoblinState.Turned)
                for (int i = 0; i < 3; i++)
                {
                    float u = Mathf.Repeat(g.age * .041f + TkDie(g.seed + i * 5), 1f);
                    Vector2 from = Gb(Vector2.Lerp(p.hip, p.head, .2f + .35f * i) - Gv(0f, .10f));
                    float fall = from.y - g.floor;
                    if (fall < .05f) continue;
                    Vector2 q = from - new Vector2(0f, Mathf.Min(fall, fall * u * u * 1.5f));
                    if (q.y > g.floor + .02f) Brush.Drop(r, q, Vector2.down, .020f, RmInk);
                    else TkHoop(r, new Vector2(q.x, g.floor + .012f), .03f + .05f * u, .03f, RmInk, .15f);
                }
            if (g.state != GoblinState.Signs) return;
            // the one thing that must never be missed
            float s = g.age < 4 ? TkQuick((g.age + 1f) / 4f) * 1.2f : g.age > 13 ? 1.25f : 1f + .08f * (g.age / 2 % 2);
            RmSpark(r, g.at + new Vector2(g.face * .10f, .72f), .40f * s, RmPale);
        }

        /// <summary>Thrown back: a comet of ink, its edge pale, and it turns so fast that it is only a ring.</summary>
        static void GbMissile(Ribbon r, in GoblinLook g)
        {
            Vector2 d = g.way.normalized, n = new(-d.y, d.x);
            float far = Mathf.Min(1f, g.age / 4f);
            int beat = g.age / 2;
            for (int pass = 0; pass < 3; pass++)
                for (int i = -1; i <= 1; i++)
                {
                    float half = (i == 0 ? .25f : .13f) + (pass == 0 ? .028f : pass == 1 ? .004f : -.06f), long_ = (i == 0 ? 1.75f : 1.15f) * far;
                    if (half < .03f) continue;
                    RmTalon(r, g.at + n * (i * .15f), g.at + n * (i * .24f) - d * long_, half, .10f * i, g.seed + beat + i * 9, .30f, pass == 0 ? RmPale : pass == 1 ? RmLight : RmInk);
                }
            float a = g.age * -41f;
            for (int i = 0; i < 3; i++)
            {
                TkHoop(r, g.at, .35f, .030f, RmPale, 1f, a + i * 120f, a + i * 120f + 78f);
                TkHoop(r, g.at, .29f, .022f, RmLight, 1f, a + i * 120f + 20f, a + i * 120f + 95f);
            }
            TkHoop(r, g.at, .13f, .13f, RmInk, 1f);
        }

        // =====================================================================================  those that end
        /// <summary>In two halves along the way of the blade. They turn over, fall, and run out on the deck; the ink goes with the blade.</summary>
        void GbCutInTwo(GoblinLook g)
        {
            var p = GbStands(g);
            bool air = g.state is GoblinState.Leaps or GoblinState.Tumbles or GoblinState.Clings;
            Vector2 mid = air ? Vector2.zero : Gv(.02f, .32f), at = g.at + new Vector2(mid.x * g.face, mid.y), way = g.way.sqrMagnitude > 1e-4f ? g.way.normalized : Vector2.right;
            // never along its back: a cut that is seen goes across it
            Vector2 own = new(way.x * g.face, way.y);
            if (Mathf.Abs(own.y) < .45f) own = new Vector2(own.x, own.y < 0f ? -.62f : .62f).normalized;
            Vector2 off = new(-own.y, own.x), edge = new(own.x * g.face, own.y);
            Dyn("GoblinCut", MeshKit.Alpha, Order + 46, .62f, false, (r, u) =>
            {
                float t = u * .62f, size = 1f - Brush.Smooth(.62f, 1f, u);
                for (int i = -1; i <= 1; i += 2)
                {
                    Vector2 side = off * i, world = new(side.x * g.face, side.y);
                    Vector2 go = world * (.10f + 1.5f * TkQuick(t * 2.6f) * .42f) + new Vector2(way.x * .5f * t, (1.6f + .5f * i) * t - 5.6f * t * t);
                    Vector2 foot = g.at + go;
                    if (foot.y + mid.y < g.floor + .12f) foot.y = g.floor + .12f - mid.y;
                    GbPen(foot, g.face, i * 190f * t, mid, g.floor, size);
                    (_gbCut, _gbCutAt, _gbCutOff) = (true, mid, side);
                    GbBody(r, p, g.seed, false);
                    _gbCut = false;
                    // where it was cut it is light for a moment
                    if (u < .4f) GbLimb(r, mid - own * .24f, mid + own * .24f, .020f * (1f - u * 2.5f), .012f * (1f - u * 2.5f), 0f, RmPale);
                }
                // the cut itself
                float left = 1f - Brush.Smooth(0f, .42f, u);
                if (left > .02f) RmRent(r, at - edge * .78f, at + edge * .92f, .050f * left, .05f, g.seed, RmLight);
                // and a fan of ink out of it, with the blade
                float a0 = KMath.Ang(edge), fan = TkQuick(u * 2.4f), thin = 1f - Brush.Smooth(.3f, .9f, u);
                for (int i = 0; i < 11; i++)
                {
                    float k = TkDie(g.seed + i * 3);
                    Vector2 d = KMath.Dir(a0 + (i - 5) * 12f + 7f * (k - .5f));
                    float far = (.45f + .85f * k) * fan;
                    Vector2 a = at + d * (far * (.25f + .6f * u)), b = at + d * far + Vector2.down * (1.6f * t * t);
                    float w = (.030f + .028f * k) * thin;
                    RmTalon(r, a, b, w + .012f * thin, .04f, g.seed + i, .25f, i % 3 == 0 ? RmLight : RmDark);
                    RmTalon(r, a, b, w, .04f, g.seed + i, .25f, RmInk);
                    if (i % 2 == 0) Brush.Drop(r, b + d * .08f, d, .030f * thin, RmInk);
                }
                // what is left of it on the deck
                float pool = Brush.Smooth(.25f, .6f, u) * (1f - Brush.Smooth(.8f, 1f, u));
                TkHoop(r, new Vector2(at.x, g.floor + .012f), .22f * pool, .22f * pool, RmInk, .13f);
            });
        }

        /// <summary>It goes back into the deck it came from: it sags, and the black closes over it.</summary>
        void GbSinks(GoblinLook g)
        {
            if (g.state is GoblinState.None) return;
            var p = GbStands(g);
            bool air = g.state is GoblinState.Leaps or GoblinState.Tumbles or GoblinState.Clings or GoblinState.Turned;
            Dyn("GoblinSinks", MeshKit.Alpha, Order + 43, .42f, false, (r, u) =>
            {
                float open = Mathf.Sin(Mathf.PI * Mathf.Clamp01(u * 1.05f)), down = u * u;
                RmPool(r, g.at.x, g.floor, .36f, open, u * .42f, g.seed, RmMid, RmLight);
                if (u > .85f) return;
                if (g.state == GoblinState.Pool) return;
                GbPen(g.at - new Vector2(0f, down * (air ? g.at.y - g.floor + .4f : .95f)), g.face, 0f, air ? Vector2.zero : Gv(0f, .3f), g.floor, 1f - .25f * u);
                GbBody(r, p, g.seed, false);
            });
        }

        /// <summary>It has gone into him, and he comes apart in amethyst: rays, two rings, and ink that is torn out of him on the other side.</summary>
        void GbBurstsInHim(Fighter f, GoblinLook g, Vector2 at)
        {
            Vector2 d = g.way.sqrMagnitude > .01f ? g.way.normalized : Vector2.right;
            RemShock(f);
            GameFeel.Shake(.30f);
            GameFeel.Kick(d, .16f);
            RemRound(at, .15f, 1.35f, .050f, .34f, RmLight);
            RemFlecks(at, new Vector2(-d.y, d.x), 16, .25f, g.seed, .085f, 1.8f, RmLight, .55f, true);
            Dyn("GoblinBursts", MeshKit.Alpha, Order + 55, .46f, true, (r, u) =>
            {
                float go = TkQuick(u * 2.6f), left = 1f - Brush.Smooth(.22f, 1f, u);
                for (int pass = 0; pass < 3; pass++)
                    for (int i = 0; i < 14; i++)
                    {
                        float k = TkDie(g.seed + i * 3);
                        Vector2 way = (KMath.Dir(i * 360f / 14f + 20f * k) + d * .9f).normalized;
                        float far = (.55f + 1.05f * k) * go, w = (.050f + .035f * k) * left;
                        RmTalon(r, at + way * (far * (.12f + .70f * u)), at + way * far, pass == 0 ? w + .018f * left : pass == 1 ? w : w * .42f, .05f * (k - .5f), g.seed + i, .28f, pass == 0 ? RmInk : pass == 1 ? i % 2 == 0 ? RmLight : RmMid : RmPale);
                    }
                // out of his back
                for (int i = 0; i < 5; i++)
                    RmStrand(r, at, KMath.Dir(KMath.Ang(d) + (i - 2) * 17f), 1.7f * go * (1f - .12f * Mathf.Abs(i - 2)), .22f, i * 1.7f + u * 5f, .060f * left, i % 2 == 0 ? RmInk : RmDark, .5f * u);
                RmSpark(r, at, .95f * Mathf.Clamp01(1f - 2.2f * u), RmPale, 30f);
            });
        }

        /// <summary>A little of it bursts on a guard, or is bitten into him.</summary>
        void GbSpatters(Vector2 at, Vector2 way, int seed, float size)
        {
            Vector2 d = way.sqrMagnitude > .01f ? way.normalized : Vector2.right;
            Dyn("GoblinSpatters", MeshKit.Alpha, Order + 53, .32f, true, (r, u) =>
            {
                float go = TkQuick(u * 2.5f), left = 1f - Brush.Smooth(.2f, 1f, u);
                for (int i = 0; i < 10; i++)
                {
                    float k = TkDie(seed + i);
                    Vector2 a = (KMath.Dir(i * 36f + 24f * k) - d * .6f).normalized, b = at + a * ((.25f + .45f * k) * size * go) + Vector2.down * (.5f * u * u);
                    Brush.Splinter(r, at + a * (.10f * size * go), b, .03f, .052f * left * size, .6f, i % 2 == 0 ? RmLight : RmDark);
                    Brush.Splinter(r, at + a * (.10f * size * go), b, .03f, .034f * left * size, .6f, RmInk);
                    Brush.Drop(r, b, a, .032f * left * size, RmInk);
                }
            });
        }

        // =====================================================================================  the snare
        /// <summary>A hand of ink that comes up out of the deck: a forearm, and four fingers that close. <paramref name="shut"/>: 0 open to 1.</summary>
        static void RmHandUp(Ribbon r, Vector2 foot, Vector2 wrist, float side, float shut, int seed, Color rim)
        {
            Vector2 way = (wrist - foot).normalized;
            float half = .075f;
            for (int pass = 0; pass < 2; pass++)
            {
                float more = pass == 0 ? .022f : 0f;
                Color c = pass == 0 ? rim : RmInk;
                Vector2 n = new(-way.y, way.x);
                r.Break();
                r.Add(foot + n * (half * 1.5f + more), foot - n * (half * 1.5f + more), c, c);
                r.Add(Vector2.Lerp(foot, wrist, .55f) + n * (half * .62f + more), Vector2.Lerp(foot, wrist, .55f) - n * (half * .62f + more), c, c);
                r.Add(wrist + n * (half + more), wrist - n * (half + more), c, c);
                r.Add(wrist + way * (.09f + more) + n * (half * .9f + more), wrist + way * (.09f + more) - n * (half * .9f + more), c, c);
                r.Break();
                for (int i = 0; i < 4; i++)
                {
                    float a0 = KMath.Ang(way) + side * Mathf.Lerp(58f - 30f * i, -48f - 14f * i, shut);
                    Vector2 root = wrist + way * .08f + n * (side * (.055f - .037f * i)), d = KMath.Dir(a0);
                    RmTalon(r, root, root + d * (.25f + .03f * TkDie(seed + i) + more), .030f + more * .8f, side * .05f * (1f - 2f * shut), seed + i, .12f, c);
                }
            }
        }

        /// <summary>The pool under Kage's feet, in the colour of what nothing stops, and the hands that grow out of it in the last dozen frames and close.</summary>
        internal void RemSnarePool(Fighter f, Transform follow, float seconds, Vector2 size)
        {
            float floor = Floor(f), half = Mathf.Max(.3f, size.x * .5f);
            int seed = Mathf.RoundToInt(follow.position.x * 71f);
            Vector2 at = follow.position;
            Track("RemSnarePool", MeshKit.Alpha, UnderThem(f, 6), seconds + .6f, (r, u) =>
            {
                float t = u * (seconds + .6f);
                if (follow == null) return false;
                at = follow.position;
                RmPool(r, at.x, floor, half, TkQuick(t * 6f), t, seed, RmDoom, RmDoom);
                // a ring closes on it until the hands are there
                float k = Mathf.Clamp01(t / seconds);
                if (k < 1f) for (int i = 0; i < 3; i++) TkHoop(r, new Vector2(at.x, floor + .015f), Mathf.Lerp(half * 1.9f, half * .95f, k * k), .018f + .012f * k, RmDoom, .15f, i * 120f + 60f * k, i * 120f + 60f * k + 84f);
                return true;
            });
            Track("RemSnareHands", MeshKit.Alpha, Order + 43, seconds + .6f, (r, u) =>
            {
                float t = u * (seconds + .6f), up = TkQuick((t - (seconds - .21f)) / .15f), shut = TkQuick((t - seconds) / .07f);
                if (follow == null) return false;
                if (up <= .02f) return true;
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector2 foot = new(at.x + s * half * .72f, floor - .02f), wrist = foot + new Vector2(-s * (.03f + .20f * shut), (.44f - .12f * shut) * up);
                    RmHandUp(r, foot, wrist, s, shut, seed + s * 5, RmDoom);
                }
                return true;
            });
        }

        /// <summary>They have him: two arms round his shins, for as long as he cannot move.</summary>
        internal void RemSnareHolds(Fighter f, Transform him, float seconds)
        {
            float floor = Floor(f);
            int seed = Mathf.RoundToInt(him.position.x * 71f);
            Track("RemSnareHolds", MeshKit.Alpha, Order + 43, seconds, (r, u) =>
            {
                if (him == null || f == null || f.opponent == null || f.opponent.state != FState.Hitstun) return false;
                float t = u * seconds, left = 1f - Brush.Smooth(.86f, 1f, u), pull = .02f * Mathf.Sin(t * 38f);
                Vector2 at = him.position;
                RmPool(r, at.x, floor, .50f * left, 1f, t, seed, RmLight, RmSoft);
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector2 foot = new(at.x + s * .36f, floor - .02f), wrist = new(at.x + s * (.17f + pull), floor + (.34f + pull * s) * left);
                    RmHandUp(r, foot, wrist, s, 1f, seed + s * 5, RmLight);
                }
                return true;
            });
        }

        // =====================================================================================  out of its back
        /// <summary>He goes down into his own shadow: it opens under him and shuts over him, and a few strands stay a moment longer.</summary>
        internal void RemSinks(Fighter f)
        {
            float x = f.Pos.x, floor = Floor(f);
            int seed = Mathf.RoundToInt(x * 43f);
            Dyn("RemSinks", MeshKit.Alpha, UnderThem(f, 6), .46f, false, (r, u) => RmPool(r, x, floor, .72f, Mathf.Sin(Mathf.PI * Mathf.Clamp01(u * 1.02f)), u * .46f, seed, RmLight, RmSoft));
            Dyn("RemSinkStrands", MeshKit.Alpha, Order + 45, .40f, false, (r, u) =>
            {
                float up = Mathf.Sin(Mathf.PI * Mathf.Min(1f, u * 1.1f));
                for (int i = 0; i < 9; i++)
                {
                    float s = i / 4f - 1f, k = TkDie(seed + i);
                    Vector2 foot = new(x + s * .52f, floor), way = KMath.Dir(90f + s * 24f - s * 50f * u);
                    RmStrand(r, foot, way, (.5f + .9f * k) * up, .18f, i * 2f + u * 7f, .065f * (1f - u * .6f), RmLight);
                    RmStrand(r, foot, way, (.5f + .9f * k) * up, .18f, i * 2f + u * 7f, .045f * (1f - u * .6f), RmInk);
                }
            });
        }

        /// <summary>The back of it splits, and he stands up out of it.</summary>
        internal void RemComesOut(Fighter f, Vector2 at)
        {
            int seed = Mathf.RoundToInt(at.x * 59f);
            RemDeckRing(f, at.x, 1.2f, .32f);
            RemFlecks(at + Vector2.up * .5f, Vector2.up, 14, .5f, seed, .08f, 1.4f, RmLight, .5f);
            GameFeel.Shake(.14f);
            Dyn("RemComesOut", MeshKit.Alpha, Order + 45, .38f, false, (r, u) =>
            {
                float go = TkQuick(u * 3f), left = 1f - Brush.Smooth(.3f, 1f, u);
                for (int i = 0; i < 8; i++)
                {
                    // two walls of skin that fall open to both sides
                    float s = i % 2 == 0 ? 1f : -1f, k = TkDie(seed + i * 3);
                    Vector2 foot = at + new Vector2(s * .10f, .02f), top = foot + KMath.Dir(90f - s * (14f + 58f * go * (.4f + .6f * k))) * ((.9f + .8f * k) * go);
                    float w = (.085f + .04f * k) * left;
                    RmTalon(r, foot, top, w + .022f * left, s * .16f, seed + i, .25f, RmLight);
                    RmTalon(r, foot, top, w, s * .16f, seed + i, .25f, RmInk);
                }
            });
        }

        // =====================================================================================  the cues
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        internal static void RegisterRemGoblins()
        {
            static GoblinLook Last(Fighter f) => RemMind.Peek(f) is { } mind ? mind.Last : default;
            RmOn(C.GoblinPool, "rift_runs", null, _ => .82f);
            RmOn(C.GoblinRises, "siphon_fold", (v, f, at, _) =>
            {
                v.RemFlecks(at + Vector2.up * .08f, Vector2.right, 7, .3f, Mathf.RoundToInt(at.x * 31f), .055f, 1f, RmMid, .4f);
                v.RemDeckRing(f, at.x, .6f, .26f);
            }, _ => 1.25f);
            RmOn(C.GoblinSigns, "glint", null, _ => 1.25f);
            RmOn(C.GoblinLeaps, "crush_leaps", (v, f, at, _) => v.RemDeckBurst(f, at.x, .30f, .24f, RmMid), _ => 1.5f);
            RmOn(C.GoblinTurned, "clash_lands", (v, f, at, _) =>
            {
                Vector2 p = f.opponent != null && f.opponent.LastParryContact != default ? f.opponent.LastParryContact : at;
                v.RemParried(p, -f.facing, true);
                GameFeel.Shake(.16f);
            });
            RmOn(C.GoblinBursts, "burst", (v, f, at, _) => v.GbBurstsInHim(f, Last(f), at));
            RmOn(C.GoblinCut, "scar_shards_broken", (v, f, _, _) => v.GbCutInTwo(Last(f)), _ => .85f);
            RmOn(C.GoblinBites, "snare_hold", (v, f, at, _) => v.GbSpatters(at, Vector2.up, Mathf.RoundToInt(at.x * 47f), .7f), _ => 1.35f);
            RmOn(C.GoblinGuarded, "shell", (v, f, at, _) => v.GbSpatters(at, Last(f).way, Mathf.RoundToInt(at.x * 47f), 1.15f), _ => 1.2f);
            RmOn(C.GoblinFades, "siphon_wisp", (v, f, _, _) => v.GbSinks(Last(f)), _ => .8f);

            RmOn(C.SnareStamps, "crush_lands", (v, f, _, _) => v.RemDeckBurst(f, f.Pos.x + f.facing * .45f, .5f, .30f, RmMid), _ => 1.1f);
            RmOn(C.SnarePool, "snare", (v, f, _, a) => { if (a.follow != null) v.RemSnarePool(f, a.follow, a.seconds, a.size); });
            RmOn(C.SnareHands, "snare_slam", (v, f, at, _) => v.RemDeckBurst(f, at.x, .55f, .34f, RmDoom));
            RmOn(C.SnareHolds, "snare_hold", (v, f, _, a) => { if (a.follow != null) v.RemSnareHolds(f, a.follow, a.seconds); });
            RmOn(C.SnareCut, "scar_shards_broken", (v, f, at, _) =>
            {
                v.GbSpatters(at + new Vector2(-.3f, .34f), Vector2.down, 11, 1f);
                v.GbSpatters(at + new Vector2(.3f, .34f), Vector2.down, 29, 1f);
            });
            RmOn(C.ShadowSinks, "blink_out", (v, f, _, _) => v.RemSinks(f));
            RmOn(C.ShadowBursts, "blink_in", (v, f, at, _) => v.RemComesOut(f, at));
        }
    }
}
