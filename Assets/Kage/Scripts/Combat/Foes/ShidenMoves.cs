using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Shiden's normal moves (SAN-186), timed and measured from the drawings of his cross-bladed spear (docs/foe-move-sets.md). He fights by the
    /// drill book: the point stays between him and Kage, one thrust sets up the next, and whoever gets past the point meets the shaft or his boot.
    /// He stands where only the spear reaches (<see cref="CharacterDef.fightRange"/>).
    /// <list type="table">
    /// <item><term>P</term><description>Probe: a snap of the wrists at Kage's face. The start of most strings.</description></item>
    /// <item><term>S</term><description>Centre Line: drawn back, then his whole weight behind a level thrust.</description></item>
    /// <item><term>S + forward</term><description>Gate Lunge: the same thrust from further out, a metre of ground with it. The lunge.</description></item>
    /// <item><term>K + down, or K + forward</term><description>Twin Fang: the shin, then the throat, a step forward with each.</description></item>
    /// <item><term>S + down</term><description>Ankle Reap: a wide sweep along the deck that takes the legs.</description></item>
    /// <item><term>P + down, or P + back</term><description>Felled Banner: the shaft from over his crest to the deck. An overhead, and it reaches a Kage who is down.</description></item>
    /// <item><term>K, or P + forward</term><description>Out of the Line: his boot in the chest. It hurts little and throws a Kage inside the point back out onto it.</description></item>
    /// <item><term>S + up</term><description>Rising Serpent: up out of a crouch into the sky, against a jump.</description></item>
    /// <item><term>P + up</term><description>Collar Point: a rising thrust over a guard, or at a jump that comes in low.</description></item>
    /// <item><term>Any, in the air</term><description>Falling Point: down behind the point.</description></item>
    /// </list>
    /// His brace, his counter-guard, his kata and his lightning are abilities (<see cref="ShidenAbilities"/>). He has no throw: no spearman lets go of
    /// the shaft to take hold of a man.
    /// </summary>
    public class ShidenMoves : FoeMoves
    {
        public readonly MoveDef probe, centre, lunge, fang, reap, fell, boot, rise, collar, fall;

        // The whole line, from behind his leading hand to the point: a Kage inside the point stands against the shaft.
        internal static readonly HitPoint[] Spear = { HitPoint.Blade };
        /// <summary>A thrust with his weight behind it: the leading knee comes with the shaft, so it also meets a Kage who is bent over in front of him.</summary>
        internal static readonly HitPoint[] Weight = { HitPoint.Blade, HitPoint.KneeN };
        static readonly HitPoint[] Boot = { HitPoint.FootN, HitPoint.ShinN, HitPoint.KneeN };

        static Pose P() => new Pose();
        internal static Pose Hold(Pose p, float x, float y, float blade) => p.HandF(x, y).Blade(blade).Grip();

        /// <summary>How his moves begin and end: upright, the spear steep in both hands.</summary>
        internal static Pose Ready() => PoseLib.Stance();
        internal static Pose Upright() => P().Hip(-0.05f, -0.14f, -2f).Chest(2f).Head(-4f).Feet(0.26f, -0.32f);
        /// <summary>Behind the point with his whole weight.</summary>
        internal static Pose Driven() => P().Hip(0.18f, -0.24f, -14f).Chest(-26f).Head(13f).Feet(0.52f, -0.34f);
        /// <summary>Sunk over the leading leg, for a point that goes low.</summary>
        internal static Pose Sunk() => P().Hip(0.12f, -0.38f, -10f).Chest(-32f).Head(18f).Feet(0.48f, -0.32f);
        internal static Pose Coiled() => Hold(Upright().Hip(-0.14f, -0.20f, 8f), 0.04f, 1.02f, 8f);

        /// <summary>The level thrust that Centre Line, Gate Lunge and Yielding Point share, as it goes in and as it stands.</summary>
        internal static Pose Thrust() => Hold(Driven(), 0.76f, 0.99f, 0f);
        internal static Pose ThrustEnd() => Hold(Driven(), 0.80f, 0.97f, -1f);
        /// <summary>Over his crest, and down on the deck: Felled Banner and Gate Splitter.</summary>
        internal static Pose OverCrest() => Hold(Upright().Chest(12f), 0.04f, 1.84f, 104f);
        internal static Pose Felled() => Hold(Sunk(), 0.55f, 0.56f, -7f);
        internal static Pose FelledEnd() => Hold(Sunk(), 0.55f, 0.53f, -11f);
        /// <summary>The wide low sweep: Ankle Reap and Storm Furrow.</summary>
        internal static Pose Reaped() => Hold(Sunk(), 0.60f, 0.57f, -8f);
        internal static Pose ReapedEnd() => Hold(Sunk(), 0.45f, 0.54f, -12f);

        /// <summary>The builder he names (<see cref="CharacterDef.moveSet"/>).</summary>
        public static MoveSet Build(MoveSet family) => new ShidenMoves(family);

        public ShidenMoves(MoveSet family) : base(family)
        {
            // ---------------------------------------------------------------- the point
            probe = new MoveDef("shiden.probe", "Probe", 31)
                .Key(7, Hold(Upright(), -0.02f, 1.14f, 8f), Ease.OutQuad).Key(9, Hold(Upright(), -0.04f, 1.14f, 8f))
                .Key(12, Hold(Driven().Hip(0.12f, -0.14f, -10f), 0.68f, 1.19f, 5f), Ease.OutExpo)
                .Key(14, Hold(Driven().Hip(0.12f, -0.14f, -10f), 0.72f, 1.15f, 5f))
                .Key(17, Hold(Driven().Hip(0.12f, -0.14f, -10f), 0.72f, 1.15f, 5f))
                .Key(31, Ready(), Ease.InOutQuad)
                .Travel(8, 12, .22f)
                .Hit(12, 15, Spear, 5, HitLevel.High, new Vector2(0.9f, 0f), stun: 18, hitstop: 4, shake: 0.07f, radius: 0.09f)
                .Vector(StrikeVector.Thrust)
                .Fx(11, 16, FxKind.TrailBlade).Sword().Cancel(17);

            centre = Line("shiden.centre", "Centre Line", 18, 42, .62f, 8, false);
            lunge = Line("shiden.lunge", "Gate Lunge", 22, 49, 1.05f, 9, true);

            // the drawing steps in with each point
            fang = new MoveDef("shiden.fang", "Twin Fang", 51)
                .Key(7, Hold(Sunk().Hip(-0.06f, -0.30f, 2f).Chest(-14f), -0.04f, 0.88f, -8f), Ease.OutQuad)
                .Key(9, Hold(Sunk().Hip(-0.06f, -0.30f, 2f).Chest(-14f), -0.06f, 0.88f, -8f))
                .Key(12, Hold(Sunk(), 0.69f, 0.71f, -14f), Ease.OutExpo)
                .Key(16, Hold(Sunk(), 0.77f, 0.76f, -14f))
                .Key(22, Hold(Upright(), -0.02f, 1.10f, 10f), Ease.InOutQuad)
                .Key(26, Hold(Driven().Chest(-14f).Head(4f), 0.75f, 1.05f, 19f), Ease.OutExpo)
                .Key(28, Hold(Driven().Chest(-14f).Head(4f), 0.75f, 1.05f, 19f))
                .Key(30, Hold(Driven().Chest(-14f).Head(4f), 0.62f, 0.97f, 20f), Ease.InCubic)
                .Key(35, Hold(Driven().Chest(-14f).Head(4f), 0.50f, 0.95f, 20f))
                .Key(51, Ready(), Ease.InOutQuad)
                .Travel(8, 12, .46f).Travel(18, 26, .62f)
                .Hit(12, 15, Spear, 5, HitLevel.Low, new Vector2(0.5f, 0f), stun: 22, hitstop: 4, shake: 0.09f, radius: 0.10f)
                .Vector(StrikeVector.Low)
                .Hit(26, 30, Spear, 6, HitLevel.High, new Vector2(2.0f, 0.5f), stun: 22, hitstop: 6, shake: 0.14f, radius: 0.10f)
                .Vector(StrikeVector.Thrust)
                .Fx(11, 16, FxKind.TrailBlade).Fx(25, 31, FxKind.TrailBlade).Sword().Cancel(32);

            // ---------------------------------------------------------------- the edge
            reap = new MoveDef("shiden.reap", "Ankle Reap", 54)
                .Key(8, Hold(Upright(), 0.10f, 0.96f, 160f), Ease.OutQuad).Key(15, Hold(Upright(), 0.08f, 0.94f, 164f))
                .Key(18, Reaped(), Ease.OutExpo).Key(20, Reaped())
                .Key(23, ReapedEnd(), Ease.InCubic).Key(32, ReapedEnd())
                .Key(54, Ready(), Ease.InOutQuad)
                .Travel(6, 18, .34f)
                .Hit(18, 23, Spear, 6, HitLevel.Low, new Vector2(1.6f, 1.6f), stun: 22, hitstop: 6, shake: 0.16f, knockdown: true, otg: true, radius: 0.12f)
                .Vector(StrikeVector.Low)
                .Fx(16, 24, FxKind.TrailBlade).Fx(18, 18, FxKind.Dust).Sword();

            fell = new MoveDef("shiden.fell", "Felled Banner", 60)
                .Key(10, OverCrest(), Ease.OutQuad).Key(20, OverCrest())
                .Key(23, Felled(), Ease.InCubic).Key(25, Felled())
                .Key(27, FelledEnd(), Ease.InCubic).Key(38, FelledEnd())
                .Key(60, Ready(), Ease.InOutQuad)
                .Travel(14, 23, .40f).Travel(40, 52, -.20f)
                .Hit(23, 27, Spear, 8, HitLevel.Overhead, new Vector2(2.0f, 1.2f), stun: 26, hitstop: 8, shake: 0.24f, heavy: true, otg: true, radius: 0.12f, postureMul: 1.4f)
                .Vector(StrikeVector.HighOverhead)
                .Fx(6, 6, FxKind.Glint).Fx(21, 28, FxKind.TrailBlade).Fx(24, 24, FxKind.Dust).Sword();

            // ---------------------------------------------------------------- inside the point
            boot = new MoveDef("shiden.boot", "Out of the Line", 38)
                // the knee is up in front of him as the blow begins, so it also meets a Kage who touches him
                .Key(8, Chambered(), Ease.OutQuad).Key(12, Chambered())
                .Key(14, Kicked(106f), Ease.OutExpo)
                .Key(17, Kicked(96f)).Key(38, Ready(), Ease.InOutQuad)
                .Travel(6, 12, .40f).Travel(20, 32, -.40f)
                .Hit(12, 16, Boot, 4, HitLevel.Mid, new Vector2(6.4f, 0.8f), stun: 24, hitstop: 6, shake: 0.16f, radius: 0.13f, postureMul: 1.5f)
                .Vector(StrikeVector.Thrust)
                .Fx(11, 16, FxKind.TrailFootN).Cancel(18);

            // ---------------------------------------------------------------- up
            rise = new MoveDef("shiden.rise", "Rising Serpent", 52)
                .Key(7, Hold(Sunk().Hip(-0.02f, -0.34f, -2f), 0.12f, 0.86f, 34f), Ease.OutQuad).Key(11, Hold(Sunk().Hip(-0.02f, -0.34f, -2f), 0.10f, 0.86f, 36f))
                .Key(14, Hold(P().Hip(0.10f, -0.02f, 0f).Chest(8f).Head(-8f).Feet(0.38f, -0.30f), 0.47f, 1.80f, 57f), Ease.OutExpo)
                .Key(26, Hold(P().Hip(0.10f, -0.02f, 0f).Chest(8f).Head(-8f).Feet(0.38f, -0.30f), 0.47f, 1.82f, 58f))
                .Key(52, Ready(), Ease.InOutQuad)
                .Travel(6, 14, .44f).Travel(30, 44, -.30f)
                .Hit(14, 20, Spear, 6, HitLevel.Mid, new Vector2(0.8f, 6.2f), stun: 28, hitstop: 7, shake: 0.2f, launch: true, heavy: true, radius: 0.12f)
                .Vector(StrikeVector.Upward)
                .Fx(12, 21, FxKind.TrailBlade).Fx(12, 12, FxKind.Dust).Sword();

            collar = new MoveDef("shiden.collar", "Collar Point", 40)
                .Key(7, Hold(Upright(), 0.02f, 0.96f, 18f), Ease.OutQuad).Key(10, Hold(Upright(), 0f, 0.96f, 18f))
                .Key(13, Hold(Driven().Chest(-10f).Head(2f), 0.62f, 1.02f, 27f), Ease.OutExpo)
                .Key(15, Hold(Driven().Chest(-10f).Head(2f), 0.62f, 1.02f, 27f))
                .Key(17, Hold(Driven().Chest(-10f).Head(2f), 0.66f, 1.06f, 28f))
                .Key(21, Hold(Driven().Chest(-10f).Head(2f), 0.64f, 1.06f, 28f))
                .Key(40, Ready(), Ease.InOutQuad)
                .Travel(7, 13, .46f).Travel(22, 34, -.30f)
                .Hit(13, 17, Spear, 5, HitLevel.High, new Vector2(1.8f, 1.2f), stun: 20, hitstop: 5, shake: 0.12f, radius: 0.12f)
                .Vector(StrikeVector.Thrust)
                .Fx(12, 18, FxKind.TrailBlade).Sword();

            fall = new MoveDef("shiden.fall", "Falling Point", 48)
                .Key(6, Hold(P().Hip(0f, 0f, 2f).Chest(8f).Head(-6f).LegN(66f, -100f).LegF(20f, -70f), 0.10f, 1.60f, 12f), Ease.OutQuad)
                .Key(13, Hold(P().Hip(0f, 0f, 2f).Chest(8f).Head(-6f).LegN(66f, -100f).LegF(20f, -70f), 0.10f, 1.60f, -8f))
                .Key(17, Dived(), Ease.OutExpo).Key(30, Dived())
                .Key(48, Ready(), Ease.InOutQuad)
                .Hit(17, 30, Spear, 6, HitLevel.Overhead, new Vector2(1.6f, 0.4f), stun: 22, hitstop: 7, shake: 0.18f, heavy: true, otg: true, radius: 0.12f)
                .Vector(StrikeVector.HighOverhead)
                .Fx(3, 3, FxKind.Glint).Fx(16, 30, FxKind.TrailBlade).Sword().Air(endsOnLanding: false);

            // the drill: a probe opens every line, and each point leads into the next
            probe.chain[Btn.S] = centre;
            probe.chain[Btn.K] = fang;
            probe.chain[Btn.P] = fell;
            centre.chain[Btn.S] = reap;
            centre.chain[Btn.K] = fang;
            fang.chain[Btn.S] = centre;
            fang.chain[Btn.K] = reap;
            boot.chain[Btn.S] = lunge;
            boot.chain[Btn.P] = probe;
        }

        internal static Pose Chambered() => P().Hip(0.02f, -0.07f, 10f).Chest(8f).Head(-4f).LegN(96f, -112f, 10f).FootF(-0.18f, 0.13f).HandF(-0.06f, 1.02f).Blade(88f).Grip();
        internal static Pose Kicked(float thigh) => P().Hip(0.46f, -0.02f, 17f).Chest(16f).Head(-8f).LegN(thigh, -4f, 14f).FootF(0.02f, 0.13f).HandF(-0.12f, 1.02f).Blade(92f).Grip();
        static Pose Dived() => Hold(P().Hip(0.05f, 0f, -18f).Chest(-34f).Head(22f).LegN(30f, -50f).LegF(-20f, -50f), 0.71f, 0.94f, -35f);

        static MoveDef Line(string id, string name, int from, int total, float step, int dmg, bool heavy)
        {
            var m = new MoveDef(id, name, total)
                .Key(8, Coiled(), Ease.OutQuad).Key(from - 3, Coiled())
                .Key(from, Thrust(), Ease.OutExpo)
                .Key(from + 4, ThrustEnd()).Key(from + 9, ThrustEnd())
                .Key(total, Ready(), Ease.InOutQuad)
                .Travel(from - 5, from, step).Travel(from + 12, total - 8, -.30f)
                .Hit(from, from + 4, Weight, dmg, HitLevel.Mid, new Vector2(heavy ? 3.4f : 2.6f, 0.4f), stun: heavy ? 23 : 21, hitstop: 6, shake: heavy ? 0.18f : 0.14f, heavy: heavy, radius: 0.10f)
                .Vector(StrikeVector.Thrust)
                .Fx(from - 1, from + 5, FxKind.TrailBlade).Fx(from - 3, from - 3, FxKind.Dust).Sword();
            return heavy ? m : m.Cancel(from + 7);
        }

        /// <summary>"Hold the Line", his second phase.</summary>
        static bool Holding(Fighter self) => self?.Phases != null && self.Phases.Index > 0;

        public override MoveDef Select(Btn b, int fwd, int dy, bool air, Fighter self)
        {
            if (air) return b == Btn.X ? null : fall;
            switch (b)
            {
                case Btn.P:
                    if (dy > 0) return collar;
                    if (dy < 0 || fwd < 0) return fell;
                    return fwd > 0 ? boot : probe;
                case Btn.K:
                    return dy < 0 || fwd > 0 ? fang : boot;
                case Btn.S:
                    if (dy > 0) return rise;
                    if (dy < 0) return reap;
                    return fwd > 0 ? lunge : centre;
                default: return null;
            }
        }

        public override IEnumerable<MoveDef> Own => new[] { probe, centre, lunge, fang, reap, fell, boot, rise, collar, fall };

        internal override AttackPattern[] Book(AiTuning t) => Book(t, 0);

        internal override AttackPattern[] Book(AiTuning t, int phase) => phase == 0
            ? new[]
            {
                // "Vanguard": one line at a time, from the edge of his reach. What lands is followed up, what is guarded is not.
                new AttackPattern("probe", Probe, new PatternStep(Btn.P), AttackPatterns.Link(Btn.K, PatternResult.Hit)),
                new AttackPattern("centre", Centre, new PatternStep(Btn.S)),
                new AttackPattern("fangs", Fangs, new PatternStep(Btn.K, vertical: -1), AttackPatterns.Link(Btn.S, PatternResult.Hit)),
                new AttackPattern("lunge", Lunges, new PatternStep(Btn.S, 1)),
                new AttackPattern("reap", Reap, new PatternStep(Btn.S, vertical: -1)),
                // inside the point: the boot, and the point again as he staggers back onto it
                new AttackPattern("out", Out, new PatternStep(Btn.K), new PatternStep(Btn.S, 1, wait: 0, after: PatternResult.Hit)),
                new AttackPattern("collar", Collar, new PatternStep(Btn.P, vertical: 1, gate: PatternGate.Guarding)),
                new AttackPattern("anti-air", t.antiAir, new PatternStep(Btn.S, vertical: 1, gate: PatternGate.Airborne)),
                new AttackPattern("anti-air point", t.antiAir, new PatternStep(Btn.P, vertical: 1, gate: PatternGate.Airborne)),
                // a whiff in front of him is the drill's favourite lesson
                new AttackPattern("punish", t.opening, new PatternStep(Btn.S, gate: PatternGate.Recovering), AttackPatterns.Link(Btn.S, PatternResult.Hit)),
                new AttackPattern("punish probe", t.opening, new PatternStep(Btn.P, gate: PatternGate.Recovering), AttackPatterns.Link(Btn.K, PatternResult.Hit)),
                new AttackPattern("punish far", OpeningFar, new PatternStep(Btn.S, 1, gate: PatternGate.Recovering)),
                new AttackPattern("punish close", OpeningClose, new PatternStep(Btn.K, gate: PatternGate.Recovering), new PatternStep(Btn.S, 1, wait: 0, after: PatternResult.Hit)),
                new AttackPattern("wake", Wake, new PatternStep(Btn.P, gate: PatternGate.Down)),
                new AttackPattern("wake centre", Wake, new PatternStep(Btn.S, gate: PatternGate.Down)),
                new AttackPattern("wake fell", WakeFell, new PatternStep(Btn.P, -1, gate: PatternGate.Down)),
                new AttackPattern("measure", Measure, new PatternStep(Btn.None)),
            }
            : new[]
            {
                // "Hold the Line": the whole drill, guarded or not. Every string changes height, and none of them starts from the same line.
                new AttackPattern("drill", Drill, new PatternStep(Btn.P), AttackPatterns.Link(Btn.K), AttackPatterns.Link(Btn.S), AttackPatterns.Link(Btn.K)),
                new AttackPattern("high and low", HighLow, new PatternStep(Btn.S), AttackPatterns.Link(Btn.K), AttackPatterns.Link(Btn.K)),
                new AttackPattern("fangs", FangsOn, new PatternStep(Btn.K, vertical: -1), AttackPatterns.Link(Btn.S), AttackPatterns.Link(Btn.S)),
                // the probe that comes to nothing, and the banner from overhead
                new AttackPattern("feint", Feint, new PatternStep(Btn.P), AttackPatterns.Link(Btn.P)),
                new AttackPattern("lunge", LungesOn, new PatternStep(Btn.S, 1), new PatternStep(Btn.P, wait: 0), AttackPatterns.Link(Btn.S, PatternResult.Hit)),
                new AttackPattern("out", Out, new PatternStep(Btn.K), AttackPatterns.Link(Btn.S)),
                new AttackPattern("collar", Collar, new PatternStep(Btn.P, vertical: 1, gate: PatternGate.Guarding), new PatternStep(Btn.S, vertical: -1, wait: 0)),
                new AttackPattern("anti-air", t.antiAir, new PatternStep(Btn.S, vertical: 1, gate: PatternGate.Airborne)),
                new AttackPattern("anti-air point", t.antiAir, new PatternStep(Btn.P, vertical: 1, gate: PatternGate.Airborne)),
                new AttackPattern("punish", t.opening, new PatternStep(Btn.S, gate: PatternGate.Recovering), AttackPatterns.Link(Btn.K)),
                new AttackPattern("punish probe", t.opening, new PatternStep(Btn.P, gate: PatternGate.Recovering), AttackPatterns.Link(Btn.K), AttackPatterns.Link(Btn.S, PatternResult.Hit)),
                new AttackPattern("punish far", OpeningFar, new PatternStep(Btn.S, 1, gate: PatternGate.Recovering)),
                new AttackPattern("punish close", OpeningClose, new PatternStep(Btn.K, gate: PatternGate.Recovering), AttackPatterns.Link(Btn.S)),
                new AttackPattern("wake", Wake, new PatternStep(Btn.P, gate: PatternGate.Down), AttackPatterns.Link(Btn.K)),
                new AttackPattern("wake fangs", Wake, new PatternStep(Btn.K, vertical: -1, gate: PatternGate.Down), AttackPatterns.Link(Btn.S, PatternResult.Hit)),
                new AttackPattern("wake fell", WakeFell, new PatternStep(Btn.P, -1, gate: PatternGate.Down)),
                // off the deck and down behind the point
                new AttackPattern("leap", Leap, new PatternStep(Btn.None, 1, 1), new PatternStep(Btn.S, wait: 4)),
                new AttackPattern("measure", Measure, new PatternStep(Btn.None)),
            };

        // weight, furthest distance in metres, cooldown in frames, lowest AI level
        static readonly AiTuning.PatternBand Probe = new(4f, 2.75f, 40), Centre = new(2.5f, 2.9f, 60), Fangs = new(4f, 2.8f, 55), Lunges = new(2f, 3.3f, 80),
            Reap = new(2f, 2.5f, 90), Out = new(8f, 1.3f, 50), Collar = new(2f, 2.4f, 90),
            Drill = new(5f, 2.75f, 50), HighLow = new(3f, 2.9f, 60), FangsOn = new(4f, 2.8f, 55), Feint = new(2f, 2.4f, 90), LungesOn = new(3f, 3.3f, 60),
            Leap = new(4.5f, 3.6f, 150),
            // with every string cooling down he holds his distance. The shared AI would walk in on him, and a spear is no use there.
            Measure = new(0.02f, 2.7f, 0),
            OpeningFar = new(1f, 4f, 30), OpeningClose = new(4f, 1.3f, 30), Wake = new(1f, 2f, 130), WakeFell = new(0.5f, 2.4f, 150);
    }
}
