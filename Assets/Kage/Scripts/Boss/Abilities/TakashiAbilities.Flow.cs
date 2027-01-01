using System.Runtime.CompilerServices;
using UnityEngine;
using static Kage.TakashiMoves;

namespace Kage
{
    /// <summary>
    /// The Master's Flow, the second half of phase I. At four fifths of his health he draws the ring-guard sword (<see cref="Unsheathe"/>). The hands are the same and each of them now ends in steel: a kick that
    /// becomes a draw, an elbow that becomes a turn, a sweep with the sword coming down after it. Alone among them <see cref="IaiFlash"/> passes through a guard. When he puts the blade home
    /// (<see cref="Zanshin"/>), what his last cuts have left in the air tears open, and his hand stays on the grip.
    /// </summary>
    public static partial class TakashiAbilities
    {
        static Pose Out => Drawn();

        // ================================================================ where his last cuts went
        /// <summary>The last three places a cut of his went through, for the click of the scabbard.</summary>
        sealed class Cuts
        {
            public readonly (float x, float y, float facing, int frame)[] at = new (float, float, float, int)[3];
            public int next;
        }
        static readonly ConditionalWeakTable<Fighter, Cuts> Hung = new();
        /// <summary>A cut is remembered for this many frames, and its echo warns for these before it opens.</summary>
        const int Remembered = 200, EchoWarns = 14;

        /// <summary>Every cut of the move is remembered where it went through the air.</summary>
        static MoveDef Remembers(this MoveDef m)
        {
            foreach (var w in m.hits)
            {
                if (!w.sword) continue;
                float ahead = Mathf.Max(1.1f, w.line(w.to).Item2.x * .62f), up = w.line(w.to).Item2.y;
                m.Step(w.from + 1, f =>
                {
                    if (f.ctx == null) return;
                    var cuts = Hung.GetValue(f, _ => new Cuts());
                    cuts.at[cuts.next++ % cuts.at.Length] = (f.Pos.x + f.facing * ahead, up, f.facing, f.ctx.Clock.Frame + 1);
                });
            }
            return m;
        }

        /// <summary>An echo of a cut: a hairline that hangs for <see cref="EchoWarns"/> frames where the blade went, and opens. It is guarded and parried as the cut was.</summary>
        static readonly HazardDef Echo = new()
        {
            id = "takashi.echo", telegraphFrames = EchoWarns, strikeFrames = 3, size = new Vector2(2.1f, 2.0f), telegraphCue = TakashiCues.EchoHangs, strikeCue = TakashiCues.EchoOpens,
            hit = new HitWindow { dmg = 4, level = HitLevel.Mid, kb = new Vector2(1.6f, .4f), stun = 24, hitstop = 7, shake = .18f, heavy = true, sword = true, postureMul = 1.3f, strikeVector = StrikeVector.Mid },
        };

        /// <summary>The click: every cut still remembered opens, six frames apart, the oldest first. One that has been forgotten leaves a single one before him.</summary>
        static void Clicks(Fighter f)
        {
            if (f.ctx == null) return;
            int now = f.ctx.Clock.Frame, laid = 0;
            if (Hung.TryGetValue(f, out var cuts))
                for (int i = 0; i < cuts.at.Length; i++)
                {
                    ref var cut = ref cuts.at[(cuts.next + i) % cuts.at.Length];
                    if (cut.frame > 0 && now - cut.frame < Remembered) Hazard.Spawn(f.ctx, f, Echo, new Vector2(cut.x, f.Floor), EchoWarns + 6 * laid++);
                    cut.frame = 0;
                }
            if (laid == 0) Hazard.Spawn(f.ctx, f, Echo, new Vector2(f.Pos.x + f.facing * 1.7f, f.Floor), EchoWarns);
        }

        /// <summary>A level cut that goes on, one that ends the string, and one that falls.</summary>
        static MoveDef Shine(this MoveDef m, int from, int to) => m.Fx(from - 2, to + 1, FxKind.TrailBlade);

        // ================================================================ the draw at four fifths of his health
        /// <summary>A wave of air without a blow in it: whoever stands near is put back two metres.</summary>
        static readonly HazardDef DrawShock = new()
        {
            id = Unsheathe + ".wave", telegraphFrames = 0, strikeFrames = 2, size = new Vector2(5.4f, 2.4f), telegraphCue = null, strikeCue = TakashiCues.UnsheatheShock,
            hit = new HitWindow { dmg = 0, level = HitLevel.Unblockable, kb = new Vector2(7.0f, 1.2f), stun = 22, hitstop = 4, shake = .4f, heavy = true },
        };

        static MoveDef DrawsIt() => new MoveDef(Unsheathe, "The Draw", 96)
            .Key(8, Hands(Coiled(), .34f, .92f, .24f, .88f), Ease.OutQuad).Key(30, Hands(Coiled().Hip(-.10f, -.30f, 8f), .32f, .92f, .22f, .88f))
            .Key(42, One(Driven(), .50f, 1.18f, 20f, -.18f, 1.00f), Ease.InCubic).Key(46, One(Driven(), .46f, 1.44f, 54f, -.24f, 1.00f), Ease.OutExpo)
            .Key(60, One(Wide(), .36f, 1.20f, 8f, -.10f, .96f), Ease.InOutQuad).Key(82, One(Wide(), .36f, 1.20f, 8f, -.10f, .96f)).Key(96, Out, Ease.InOutQuad)
            .Invuln(0, 80).NoPush(0, 60)
            .Mark(6, TakashiCues.UnsheatheGrip).Mark(28, TakashiCues.RingGlint).Hazard(44, DrawShock, 0f)
            .Fx(42, 48, FxKind.TrailBlade).Gust(44, new Vector2(9f, 4f), .3f).Sword();

        // ================================================================ cuts
        /// <summary>Master's Cuts: inward, and back out. A hand's breadth of time lies between them, no more.</summary>
        static MoveDef TwoCuts() => new MoveDef(MasterCut, "Master's Cuts", 90)
            .Key(8, One(Coiled(), -.16f, 1.30f, 150f), Ease.OutQuad).Key(14, One(Coiled(), -.20f, 1.32f, 156f))
            .Key(18, Point(Driven(), 2.45f, 1.25f, 6f), Ease.OutExpo).Key(23, Point(Driven(), 2.30f, 1.05f, -8f)).Key(32, One(Coiled().Chest(-26f), .10f, 1.06f, 200f), Ease.InOutQuad).Key(36, One(Coiled().Chest(-28f), .06f, 1.04f, 204f))
            .Key(40, Point(Driven().Chest(-4f), 2.50f, 1.15f, 2f), Ease.OutExpo).Key(46, Point(Driven().Chest(0f), 2.34f, 1.30f, 12f)).Key(58, Point(Driven().Chest(0f), 2.28f, 1.30f, 14f))
            .Key(90, Out, Ease.InOutQuad)
            .Travel(8, 18, .28f).Travel(30, 40, .34f).Travel(64, 78, -.16f)
            .Cut(18, 22, HitLevel.Mid, 8, 2.45f, 1.25f, StrikeVector.Mid, last: false).Cut(40, 44, HitLevel.Mid, 9, 2.50f, 1.15f, StrikeVector.Mid, posture: 1.5f)
            .Remembers().Armour(8, 22).Fx(4, 4, FxKind.Glint).Shine(18, 22).Shine(40, 44).Gust(18, new Vector2(8f, 1f), .16f).Gust(40, new Vector2(9f, 1f), .16f).Sword();

        /// <summary>Flash-Draw: low, the sword asleep again, the ring at his hip in crimson and gold. Then he stands three metres further on. No guard holds it; a parry does, and so does not being there.</summary>
        static MoveDef Flash() => new MoveDef(IaiFlash, "Flash-Draw", 96)
            .Key(6, Hands(Deep().Hip(-.06f, -.40f, 6f), .30f, .84f, .20f, .82f), Ease.OutQuad).Key(26, Hands(Deep().Hip(-.08f, -.44f, 7f), .28f, .82f, .18f, .80f))
            .Key(32, Point(Driven(), 2.45f, 1.10f, 2f), Ease.OutExpo).Key(38, Point(Driven(), 2.40f, 1.20f, 10f)).Key(62, Point(Driven(), 2.36f, 1.22f, 12f)).Key(96, Out, Ease.InOutQuad)
            .Travel(24, 35, 3.40f).NoPush(22, 42)
            .Cut(32, 37, HitLevel.Mid, 12, 2.45f, 1.10f, StrikeVector.Mid, down: true, posture: 1.8f, push: 3.6f, inside: .05f, radius: .14f).NoGuard()
            .Remembers().Armour(6, 37).Mark(6, TakashiCues.RingGlint).Mark(20, TakashiCues.RingGlint).Fx(33, 38, FxKind.TrailBlade).Fx(25, 25, FxKind.Dust).Fx(25, 36, FxKind.AfterImage).Gust(26, new Vector2(14f, 1f), .3f).Sword();

        /// <summary>Zanshin: the back of the blade over the mouth of the scabbard, and home. On the click his last cuts open in the air. Then he waits with his hand on the grip for somebody to come and ask.</summary>
        static MoveDef Home()
        {
            var m = new MoveDef(Zanshin, "Zanshin", 92)
                .Key(10, One(Wide(), .30f, 1.24f, 96f, .20f, .92f), Ease.OutQuad).Key(22, One(Wide(), .36f, 1.10f, 182f, .20f, .90f), Ease.InOutQuad).Key(38, Hands(Wide().Head(6f), .32f, .94f, .22f, .88f), Ease.InOutQuad)
                .Key(46, Hands(Coiled(), .30f, .90f, .20f, .86f), Ease.InOutQuad).Key(76, Hands(Coiled(), .30f, .89f, .20f, .85f)).Key(92, Out, Ease.InOutQuad)
                .Mark(40, TakashiCues.Click).Step(40, Clicks).Mark(46, TakashiCues.RingGlint).Sword();
            m.counterFrom = 46;
            m.counterTo = 76;
            m.counterFrontOnly = true;
            m.counterAnswer = SheathCut();
            return m;
        }

        /// <summary>What the Sheath Keeps: the answer to whoever struck at a man with his sword put away. Whoever stops at one blow has his guard up in time.</summary>
        static MoveDef SheathCut() => GonryuCues.Beats(new MoveDef(SheathCounter, "What the Sheath Keeps", 72)
            .Key(6, Hands(Deep().Hip(-.04f, -.36f, 5f), .30f, .84f, .20f, .82f), Ease.OutQuad).Key(11, Hands(Deep().Hip(-.05f, -.38f, 6f), .28f, .84f, .18f, .82f))
            .Key(14, Point(Driven(), 2.45f, 1.20f, 8f), Ease.OutExpo).Key(20, Point(Driven().Chest(-4f), 2.20f, 1.90f, 34f)).Key(40, Point(Driven().Chest(-2f), 2.16f, 1.92f, 36f)).Key(72, Out, Ease.InOutQuad)
            .Travel(6, 14, .45f)
            .Cut(14, 19, HitLevel.Mid, 12, 2.45f, 1.20f, StrikeVector.Mid, down: true, posture: 1.8f, push: 3.4f, inside: .10f, radius: .12f)
            .Remembers().Armour(0, 19).Mark(2, TakashiCues.RingGlint).Shine(14, 19).Gust(14, new Vector2(10f, 3f), .2f).Sword(), 12);

        /// <summary>Eclipse Cleave: a whole turn that walks two and a half metres, a second one higher, and all of it down. The first can be guarded, the second ducked, the third stepped out of.</summary>
        static MoveDef Cleave() => new MoveDef(EclipseCleave, "Eclipse Cleave", 108)
            .Key(9, One(Coiled().Chest(-24f), .08f, 1.04f, 200f), Ease.OutQuad).Key(17, One(Coiled().Chest(-28f), .04f, 1.02f, 206f))
            .Key(22, Point(Driven(), 2.35f, 1.25f, 4f), Ease.OutExpo).Key(28, One(Wide().Chest(22f), -.34f, 1.22f, 176f), Ease.Linear).Key(34, One(Wide().Chest(-18f), .10f, 1.30f, 196f), Ease.Linear)
            .Key(38, Point(Level(), 2.30f, 1.55f, 4f), Ease.OutExpo).Key(44, One(Tall(), -.10f, 1.66f, 130f), Ease.InOutQuad).Key(55, One(Tall().Chest(13f), -.12f, 1.72f, 120f))
            .Key(60, Point(Driven(), 2.10f, 1.60f, 16f), Ease.InCubic).Key(66, Point(Deep(), 2.35f, .65f, -18f), Ease.Linear).Key(84, Point(Deep(), 2.30f, .62f, -20f)).Key(108, Out, Ease.InOutQuad)
            .Travel(10, 60, 2.40f)
            .Cut(22, 28, HitLevel.Mid, 7, 2.35f, 1.25f, StrikeVector.Mid, last: false, push: 1.6f).Cut(38, 43, HitLevel.High, 7, 2.30f, 1.55f, StrikeVector.Mid, last: false, push: 1.4f, radius: .07f)
            .Cut(60, 66, HitLevel.Overhead, 13, 2.35f, .65f, StrikeVector.HighOverhead, sweep: 70f, down: true, posture: 2.0f)
            .Remembers().Armour(10, 43).Fx(5, 5, FxKind.Glint).Shine(22, 28).Shine(38, 43).Shine(60, 66).Fx(48, 48, FxKind.Glint).Fx(64, 64, FxKind.Dust).Gust(22, new Vector2(9f, 1f), .2f).Gust(60, new Vector2(4f, -11f), .2f).Sword();
        static Pose Level() => P().Hip(.08f, -.20f, -5f).Chest(-9f).Head(5f).Feet(.54f, -.50f);

        // ================================================================ hand and steel
        /// <summary>Gate, then Edge: the heel throws Kage to where the draw is longest.</summary>
        static MoveDef KickThenDraw() => new MoveDef(KickDraw, "Gate, then Edge", 102)
            .Key(8, Hands(Coiled(), -.06f, 1.14f, .26f, 1.24f), Ease.OutQuad).Key(14, Kicked(96f, -118f)).Key(18, Kicked(98f, -6f, 34f), Ease.OutExpo).Key(23, Kicked(98f, -6f, 34f))
            .Key(34, Hands(Deep().Hip(-.04f, -.36f, 5f), .30f, .84f, .20f, .82f), Ease.InOutQuad).Key(44, Hands(Deep().Hip(-.05f, -.40f, 6f), .28f, .82f, .18f, .80f))
            .Key(48, Point(Driven(), 2.45f, 1.15f, 4f), Ease.OutExpo).Key(54, Point(Driven(), 2.34f, 1.40f, 16f)).Key(70, Point(Driven(), 2.30f, 1.42f, 18f)).Key(102, Out, Ease.InOutQuad)
            .Travel(9, 18, .30f).Travel(36, 48, .60f).Travel(76, 90, -.16f)
            .Blow(18, 22, HitLevel.Mid, 6, 1.30f, 1.42f, StrikeVector.Thrust, last: false, push: 3.4f, radius: .14f)
            .Cut(48, 53, HitLevel.Mid, 11, 2.45f, 1.15f, StrikeVector.Mid, down: true, posture: 1.6f, push: 3.2f)
            .Remembers().Fx(4, 4, FxKind.Glint).Fx(17, 23, FxKind.TrailFootN).Mark(32, TakashiCues.RingGlint).Shine(48, 53).Gust(18, new Vector2(8f, 1f), .16f).Gust(48, new Vector2(10f, 1f), .2f).Sword();

        /// <summary>Bone, then Steel: the elbow, and with the weight of it once round.</summary>
        static MoveDef ElbowThenTurn() => new MoveDef(ElbowTurn, "Bone, then Steel", 98)
            .Key(8, One(Coiled(), -.14f, 1.20f, 190f, .30f, 1.16f), Ease.OutQuad).Key(14, One(Coiled(), -.16f, 1.22f, 192f, .32f, 1.16f))
            .Key(17, One(Driven().Chest(-28f), .24f, 1.22f, 190f, .10f, 1.10f), Ease.OutExpo).Key(21, One(Driven().Chest(-30f), .26f, 1.16f, 192f, .08f, 1.08f))
            .Key(32, One(Coiled().Chest(-34f), .02f, 1.02f, 210f), Ease.InOutQuad).Key(38, One(Coiled().Chest(-38f), -.02f, 1.00f, 214f))
            .Key(42, Point(Driven(), 2.35f, 1.20f, 2f), Ease.OutExpo).Key(48, One(Level().Chest(20f), -.30f, 1.24f, 170f), Ease.Linear).Key(64, One(Level().Chest(18f), -.28f, 1.24f, 168f)).Key(98, Out, Ease.InOutQuad)
            .Travel(9, 17, .24f).Travel(28, 42, .30f).Travel(72, 86, -.16f)
            .Blow(17, 20, HitLevel.High, 5, .58f, 1.52f, StrikeVector.HighOverhead, last: false, posture: 1.5f, push: .8f).Cut(42, 48, HitLevel.Mid, 11, 2.35f, 1.20f, StrikeVector.Mid, down: true, posture: 1.6f, inside: .10f)
            .Remembers().Armour(6, 20).Fx(4, 4, FxKind.Glint).Fx(16, 21, FxKind.TrailFist).Fx(30, 30, FxKind.Glint).Shine(42, 48).Gust(42, new Vector2(9f, 1f), .2f).Sword();

        /// <summary>Reap and Fall: the feet from under him, and the sword down on where he lies. Jump the first and the second falls beside you.</summary>
        static MoveDef SweepThenFall() => new MoveDef(ReapAndFall, "Reap and Fall", 108)
            .Key(9, One(Deep(), -.20f, .96f, 170f), Ease.OutQuad).Key(15, One(Deep().Hip(.02f, -.46f, 2f), -.24f, .92f, 172f))
            .Key(19, One(Deep().Hip(.02f, -.48f, 6f).FootN(.66f, .13f), -.18f, .90f, 176f), Ease.OutExpo).Key(25, One(Deep().Hip(.02f, -.48f, 6f).FootN(.64f, .13f), -.18f, .90f, 176f))
            .Key(40, One(Tall(), -.06f, 1.68f, 116f), Ease.InOutQuad).Key(51, One(Tall().Chest(13f), -.10f, 1.74f, 122f))
            .Key(56, Point(Driven(), 2.10f, 1.50f, 12f), Ease.InCubic).Key(62, Point(Deep(), 2.35f, .60f, -20f), Ease.Linear).Key(82, Point(Deep(), 2.30f, .58f, -21f)).Key(108, Out, Ease.InOutQuad)
            .Travel(9, 19, .28f).Travel(40, 56, .40f).Travel(86, 98, -.14f)
            .Blow(19, 23, HitLevel.Low, 6, .80f, .20f, StrikeVector.Low, last: false, posture: 1.1f, push: .6f, radius: .12f).Cut(56, 62, HitLevel.Overhead, 13, 2.35f, .60f, StrikeVector.HighOverhead, sweep: 75f, down: true, posture: 2.0f)
            .Remembers().Fx(4, 4, FxKind.Glint).Fx(18, 24, FxKind.TrailFootN).Fx(19, 19, FxKind.Dust).Fx(44, 44, FxKind.Glint).Shine(56, 62).Fx(61, 61, FxKind.Dust).Armour(40, 62).Gust(56, new Vector2(4f, -11f), .2f).Sword();

        /// <summary>Whirlwind, then the Fall: two turns of the leg across the yard, and the blade comes down with him.</summary>
        static MoveDef HurricaneThenFall()
        {
            Pose Turn(float thigh) => One(P().Hip(0f, .22f, 2f).Chest(4f).Head(-4f), -.24f, 1.30f, 160f, .22f, 1.24f).LegN(thigh, -4f, 14f).LegF(34f, -84f);
            return new MoveDef(WhirlwindFall, "Whirlwind, then the Fall", 110)
                .Key(9, One(Deep(), -.22f, 1.04f, 166f), Ease.OutQuad).Key(14, One(Deep(), -.24f, 1.04f, 168f))
                .Key(20, Turn(96f), Ease.OutQuad).Key(26, Turn(58f), Ease.Linear).Key(32, Turn(96f), Ease.Linear).Key(38, Turn(60f), Ease.Linear)
                .Key(54, One(Tall().Hip(0f, .10f, 4f), -.08f, 1.74f, 118f), Ease.InOutQuad).Key(60, Point(Driven(), 2.05f, 1.60f, 16f), Ease.InCubic).Key(66, Point(Deep(), 2.30f, .70f, -17f), Ease.Linear)
                .Key(84, Point(Deep(), 2.26f, .68f, -18f)).Key(110, Out, Ease.InOutQuad)
                .Travel(14, 56, 2.50f)
                .Blow(20, 23, HitLevel.High, 4, 1.25f, 1.25f, StrikeVector.Mid, last: false, push: 3.2f, radius: .16f).Blow(32, 35, HitLevel.High, 4, 1.25f, 1.25f, StrikeVector.Mid, last: false, push: 3.0f, radius: .16f)
                .Cut(60, 66, HitLevel.Overhead, 12, 2.30f, .70f, StrikeVector.HighOverhead, sweep: 70f, down: true, posture: 1.9f)
                .Remembers().Armour(14, 35).Fx(4, 4, FxKind.Glint).Fx(14, 14, FxKind.Dust).Fx(19, 36, FxKind.TrailFootN).Fx(48, 48, FxKind.Glint).Shine(60, 66).Fx(65, 65, FxKind.Dust)
                .Gust(20, new Vector2(8f, 2f), .2f).Gust(60, new Vector2(4f, -11f), .2f).Sword();
        }

        // ================================================================ one for each thing Kage does
        /// <summary>Heaven Cut: straight up before him, for whoever comes from there.</summary>
        static MoveDef Upward() => new MoveDef(RisingCut, "Heaven Cut", 72)
            .Key(8, One(Deep().Head(-12f), .10f, .86f, 216f), Ease.OutQuad).Key(15, One(Deep().Head(-14f), .06f, .82f, 220f))
            .Key(19, Point(Tall().Head(-14f), 2.00f, 1.70f, 40f), Ease.OutExpo).Key(25, Point(Tall().Head(-16f), 1.55f, 2.55f, 66f)).Key(40, Point(Tall().Head(-12f), 1.40f, 2.60f, 72f)).Key(72, Out, Ease.InOutQuad)
            .Travel(8, 18, .14f)
            .Cut(19, 25, HitLevel.Mid, 10, 1.55f, 2.55f, StrikeVector.Upward, sweep: -75f, launch: true, posture: 1.5f, push: 1.2f, radius: .14f)
            .Remembers().Fx(4, 4, FxKind.Glint).Shine(19, 25).Fx(19, 19, FxKind.Dust).Gust(19, new Vector2(2f, 10f), .2f).Sword();

        /// <summary>Under the River: he slides a metre and a half on one knee with the edge at the shins. For a standing guard.</summary>
        static MoveDef Slide() => new MoveDef(LowCut, "Under the River", 84)
            .Key(10, One(Deep(), -.16f, .92f, 190f), Ease.OutQuad).Key(18, One(Deep().Hip(0f, -.50f, -4f), -.20f, .76f, 186f))
            .Key(24, Point(Deep().Hip(.08f, -.54f, -8f), 2.40f, .28f, -4f), Ease.OutExpo).Key(31, Point(Deep().Hip(.08f, -.54f, -8f), 2.36f, .28f, -3f)).Key(50, Point(Deep(), 2.28f, .32f, -4f)).Key(84, Out, Ease.InOutQuad)
            .Travel(12, 31, 1.50f).Travel(60, 74, -.16f)
            .Cut(23, 31, HitLevel.Low, 9, 2.40f, .28f, StrikeVector.Low, down: true, posture: 1.3f, push: 1.6f)
            .Remembers().Armour(12, 31).Fx(5, 5, FxKind.Glint).Shine(23, 31).Fx(14, 14, FxKind.Dust).Fx(24, 24, FxKind.Dust).Gust(20, new Vector2(12f, -2f), .24f).Sword();

        /// <summary>The Long Lesson: the point, further than it looks, and the edge outward after it. Roll through the first.</summary>
        static MoveDef Lunge() => new MoveDef(LungeThrust, "The Long Lesson", 96)
            .Key(9, One(Coiled(), -.30f, 1.14f, 6f, .30f, 1.14f), Ease.OutQuad).Key(19, One(Coiled(), -.34f, 1.14f, 4f, .32f, 1.14f))
            .Key(24, Point(Driven(), 2.75f, 1.20f, 0f), Ease.OutExpo).Key(30, Point(Driven(), 2.72f, 1.20f, 0f)).Key(40, One(Coiled().Chest(-20f), .12f, 1.08f, 198f), Ease.InOutQuad)
            .Key(46, Point(Level(), 2.45f, 1.20f, 6f), Ease.OutExpo).Key(52, Point(Level().Chest(0f), 2.30f, 1.36f, 16f)).Key(66, Point(Level().Chest(0f), 2.26f, 1.36f, 17f)).Key(96, Out, Ease.InOutQuad)
            .Travel(14, 26, 1.10f).Travel(38, 46, .20f).Travel(72, 86, -.20f)
            .Cut(24, 29, HitLevel.Mid, 10, 2.75f, 1.20f, StrikeVector.Thrust, last: false, posture: 1.4f, push: .8f).Cut(46, 51, HitLevel.Mid, 8, 2.45f, 1.20f, StrikeVector.Mid, posture: 1.4f)
            .Remembers().Fx(5, 5, FxKind.Glint).Shine(24, 29).Shine(46, 51).Fx(24, 24, FxKind.Dust).Gust(24, new Vector2(12f, 0f), .2f).Sword();

        /// <summary>The Ring: the guard of the sword against his breast, and room.</summary>
        static MoveDef RingShove() => new MoveDef(Pommel, "The Ring", 56)
            .Key(8, One(Coiled(), .06f, 1.18f, 84f, .10f, 1.06f), Ease.OutQuad).Key(14, One(Coiled(), .02f, 1.18f, 86f, .06f, 1.06f))
            .Key(17, One(Driven(), .58f, 1.10f, 78f, .44f, 1.02f), Ease.OutExpo).Key(22, One(Driven(), .60f, 1.08f, 76f, .46f, 1.00f)).Key(56, Out, Ease.InOutQuad)
            .Travel(8, 17, .30f).Travel(34, 46, -.18f)
            .Blow(17, 21, HitLevel.Mid, 4, .85f, 1.35f, StrikeVector.Thrust, posture: 1.4f, push: PushAway.Shove + .6f, radius: .16f)
            .Armour(3, 21).Fx(3, 3, FxKind.Glint).Gust(17, new Vector2(7f, 0f), .16f).Sword();

        /// <summary>The Last Form: the longest leap he has and everything behind the edge. It can be walked out of under him.</summary>
        static MoveDef Leap() => new MoveDef(LeapExecution, "The Last Form", 110)
            .Key(10, One(Deep(), -.14f, 1.10f, 150f), Ease.OutQuad).Key(16, One(Deep(), -.16f, 1.10f, 152f))
            .Key(30, One(P().Hip(0f, .46f, -4f).Chest(12f).Head(-4f), -.04f, 1.80f, 118f).LegN(70f, -90f).LegF(20f, -96f), Ease.OutQuad).Key(37, One(P().Hip(0f, .40f, -4f).Chest(14f).Head(-4f), -.08f, 1.82f, 124f).LegN(70f, -90f).LegF(20f, -96f))
            .Key(42, Point(Driven(), 2.05f, 1.60f, 16f), Ease.InCubic).Key(48, Point(Deep(), 2.30f, .60f, -20f), Ease.Linear).Key(76, Point(Deep(), 2.26f, .58f, -21f)).Key(110, Out, Ease.InOutQuad)
            .Travel(16, 42, 2.60f).NoPush(18, 40)
            .Cut(42, 48, HitLevel.Overhead, 15, 2.30f, .60f, StrikeVector.HighOverhead, sweep: 80f, down: true, posture: 2.4f, push: 3.0f, radius: .13f)
            .Remembers().Armour(8, 48).Fx(5, 5, FxKind.Glint).Fx(16, 16, FxKind.Dust).Fx(34, 34, FxKind.Glint).Shine(42, 48).Fx(47, 47, FxKind.Dust).Fx(47, 47, FxKind.Shockwave).Gust(42, new Vector2(4f, -13f), .26f).Sword();

        // ================================================================ his kit
        static partial void RegisterFlow()
        {
            const int flow = MastersFlow;
            UnsheatheMove = GonryuCues.Beats(DrawsIt(), 42);
            Art(flow, TwoCuts(), 16, 1.4, .3f, 2.7f, .7f).weight = 1.5f;
            Art(flow, Flash(), 30, 6.5, 1.2f, 5.8f, .5f);
            Art(flow, Home(), 38, 9.0, .8f, 4.2f, .35f);
            Art(flow, Cleave(), 20, 6.0, .6f, 4.2f, .45f);
            Art(flow, KickThenDraw(), 16, 4.2, .4f, 1.9f, .6f);
            Close(flow, ElbowThenTurn(), 15, 3.0);
            Art(flow, SweepThenFall(), 17, 4.6, .3f, 1.5f, .5f);
            Art(flow, HurricaneThenFall(), 18, 6.0, 1.4f, 4.0f, .5f);
            Art(flow, Upward(), 17, 2.2, 0f, 2.0f, .7f, (_, kage) => kage != null && !kage.Grounded);
            Art(flow, Slide(), 21, 3.6, .7f, 3.7f, .5f);
            Art(flow, Lunge(), 22, 3.6, .9f, 3.6f, .6f);
            Shove(flow, RingShove(), 15, 1.45f);
            Art(flow, Leap(), 40, 7.5, 1.7f, 4.8f, .45f);
        }

        // ================================================================ what he goes straight into
        static partial void RegisterStrings()
        {
            void From(string id, params string[] next)
            {
                // a string names only what is there
                if (AbilityCatalog.Get(id) == null) return;
                var there = System.Array.FindAll(next, n => AbilityCatalog.Get(n) != null);
                if (there.Length > 0) BossTuning.Current.Chain(Takashi.Id, id, there);
            }
            // ---- bare hands. In the Susanoo the first that his phase has is taken, which there is one of the giant's.
            From(Flurry, TitanGauntlet, Collarbone, RibBreaker, SnapKick, GateKicker);
            From(Collarbone, ColossalTrap, RibBreaker, GateKicker, Reaping);
            From(RibBreaker, SovereignPressure, Crescent, OldHeel, Flurry);
            From(SnapKick, TitanSwipe, Flurry, OldHeel, Reaping);
            From(Reaping, Tsunami, Headbutt, Collarbone);
            From(GateKicker, EclipseBeam, FlyingKnee, Whirlwind);
            From(Whirlwind, Collarbone, Reaping, SnapKick);
            From(FlyingKnee, Clinch, RibBreaker, Collarbone);
            From(OldHeel, Reaping, FlyingKnee);
            From(Shoulder, FlyingKnee, Whirlwind);
            From(Crescent, Collarbone, Flurry);
            From(BackFlip, FlyingKnee, Flurry);
            From(SovereignPressure, Tsunami, EclipseBeam, HeavenSplitter);
            From(TitanGauntlet, Collarbone, TitanSwipe, Reaping);
            From(TitanGrasp, HeavenSplitter, Tsunami);
            From(TitanSwipe, SovereignPressure, TitanGauntlet);
            // ---- hands and steel
            From(MasterCut, KickDraw, ElbowTurn, LungeThrust, Zanshin);
            From(KickDraw, LungeThrust, LowCut, Zanshin);
            From(ElbowTurn, ReapAndFall, MasterCut);
            From(ReapAndFall, MasterCut, Zanshin);
            From(WhirlwindFall, MasterCut, ElbowTurn);
            From(LowCut, MasterCut, RisingCut, KickDraw);
            From(LungeThrust, EclipseCleave, MasterCut);
            From(EclipseCleave, Zanshin, KickDraw);
            From(Pommel, LungeThrust, IaiFlash, WhirlwindFall);
            From(IaiFlash, Zanshin);
            From(LeapExecution, Zanshin, KickDraw);
            DomainStrings(From);
        }
        /// <summary>Phase III's own (TakashiAbilities.Domain.cs).</summary>
        static partial void DomainStrings(System.Action<string, string[]> from);
    }
}
