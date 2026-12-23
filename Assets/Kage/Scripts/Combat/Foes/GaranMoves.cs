using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Garan's normal moves (SAN-184), timed and measured from his drawings (docs/foe-move-sets.md). He is slow to start and brutal up close. The
    /// cleaver hangs on his back: fists, feet and the clinch leave it there, and only a cut takes it into his hands and puts it back, inside
    /// the same move. So no cut is ever cut short by another move.
    /// <list type="table">
    /// <item><term>P</term><description>Straight and Rise: a straight right to the chest, then a left uppercut.</description></item>
    /// <item><term>K, or P + forward</term><description>Gate Kick: a front kick that shoves a guard back.</description></item>
    /// <item><term>K + down</term><description>Shin Cutter: a low kick.</description></item>
    /// <item><term>P + back, or P + down</term><description>Stormfall: the cleaver raised over his horns and brought down on the deck. An overhead, his heaviest cut.</description></item>
    /// <item><term>S, or S + forward</term><description>Hew: a step and a slanting cut. The lunge.</description></item>
    /// <item><term>K + forward</term><description>Wide Arc: one level sweep from behind his hip to right across the front of him.</description></item>
    /// <item><term>S + down</term><description>Hamstring: a level cut at the shins.</description></item>
    /// <item><term>S + up</term><description>Rend: dragged low behind him, then ripped up. Against a jump.</description></item>
    /// <item><term>S in "Stormbroken"</term><description>Broken Storm: the wide arc run straight into the overhead, two swings on one draw.</description></item>
    /// </list>
    /// "Thunderstruck", his first phase, is karate with a single heavy cut now and then. In "Stormbroken" the cleaver comes off his back for every
    /// other blow. His stomps, palms, slams, the charge and the clinch are abilities (<see cref="GaranAbilities"/>).
    /// </summary>
    public class GaranMoves : FoeMoves
    {
        public readonly MoveDef seiken, gateKick, shin, fall, hew, arc, hamstring, rend, storm;

        static readonly HitPoint[] Cleaver = { HitPoint.Blade };
        static readonly HitPoint[] RightFist = { HitPoint.Fist };
        static readonly HitPoint[] LeftFist = { HitPoint.FistF };
        static readonly HitPoint[] Foot = { HitPoint.FootN, HitPoint.ShinN };

        static Pose P() => new Pose();

        /// <summary>His stance between moves (Fighter.SubBossStance).</summary>
        internal static Pose Guard() => P().Hip(-0.025f, -0.15f, 1f).Chest(2f).Head(-3f).Feet(0.40f, -0.36f).HandF(0.21f, 1.02f).Blade(62f).Grip();
        /// <summary>Low and wide with both fists up: how a blow of his hands or feet begins and ends.</summary>
        internal static Pose Fists() => P().Hip(-0.02f, -0.16f, 0f).Chest(-6f).Head(4f).Feet(0.38f, -0.34f).HandN(0.26f, 1.24f, 20f).HandF(0.20f, 1.12f, 20f);

        static Pose Hold(Pose p, float x, float y, float blade) => p.HandF(x, y).Blade(blade).Grip();
        /// <summary>His hand goes over his shoulder to the grip on his back. Every cut starts and ends with it.</summary>
        static Pose Reach() => Hold(P().Hip(-0.03f, -0.14f, 3f).Chest(4f).Head(-3f).Feet(0.36f, -0.34f), -0.10f, 1.50f, 236f);
        static Pose Lean(float hip = 0.10f, float drop = -0.16f, float chest = -20f) => P().Hip(hip, drop, -8f).Chest(chest).Head(12f).Feet(0.42f, -0.32f);

        static Pose Level() => Hold(P().Hip(-0.06f, -0.18f, 6f).Chest(4f).Head(-2f).Feet(0.34f, -0.34f), -0.26f, 1.02f, 180f);
        static Pose Raised() => Hold(P().Hip(-0.08f, -0.06f, 8f).Chest(18f).Head(-10f).Feet(0.30f, -0.32f), -0.06f, 1.72f, 150f);
        static Pose Fallen() => Hold(Lean(0.12f, -0.24f, -24f), 0.40f, 0.76f, -1f);
        static Pose Buried() => Hold(Lean(0.10f, -0.32f, -34f), 0.02f, 0.70f, -23f);

        /// <summary>The builder he names (<see cref="CharacterDef.moveSet"/>).</summary>
        public static MoveSet Build(MoveSet family) => new GaranMoves(family);

        public GaranMoves(MoveSet family) : base(family)
        {
            // ---------------------------------------------------------------- fists and feet: the cleaver stays on his back
            seiken = new MoveDef("garan.seiken", "Straight and Rise", 52)
                .Key(6, Fists().Hip(-0.06f, -0.20f, 5f).Chest(6f).HandN(-0.06f, 1.08f, 10f).HandF(0.34f, 1.18f, 20f), Ease.OutQuad)
                .Key(11, Fists().Hip(-0.06f, -0.20f, 5f).Chest(6f).HandN(-0.08f, 1.06f, 10f).HandF(0.34f, 1.18f, 20f))
                .Key(13, Fists().Hip(0.17f, -0.18f, -8f).Chest(-24f).Head(14f).HandN(0.82f, 0.98f, 0f).HandF(0.12f, 1.14f, 20f), Ease.OutExpo)
                .Key(17, Fists().Hip(0.17f, -0.18f, -8f).Chest(-24f).Head(14f).HandN(0.82f, 0.98f, 0f).HandF(0.12f, 1.14f, 20f))
                .Key(24, Fists().Hip(-0.02f, -0.34f, 2f).Chest(-20f).Head(12f).HandN(0.32f, 1.16f, 20f).HandF(-0.04f, 0.60f, 10f), Ease.InOutQuad)
                .Key(29, Fists().Hip(-0.02f, -0.36f, 2f).Chest(-22f).Head(12f).HandN(0.34f, 1.16f, 20f).HandF(-0.06f, 0.58f, 10f))
                .Key(32, Fists().Hip(0.12f, -0.16f, -8f).Chest(-10f).Head(4f).HandF(0.62f, 0.89f).HandN(0.16f, 1.14f, 20f), Ease.OutExpo)
                .Key(34, Fists().Hip(0.12f, -0.16f, -8f).Chest(-10f).Head(4f).HandF(0.62f, 0.89f).HandN(0.16f, 1.14f, 20f))
                .Key(36, Fists().Hip(0.08f, -0.06f, -2f).Chest(8f).Head(-6f).HandF(0.40f, 1.58f).HandN(0.14f, 1.10f, 20f), Ease.InCubic)
                .Key(52, Guard(), Ease.InOutQuad)
                .Travel(8, 12, .10f).Travel(27, 32, .16f).Travel(40, 48, -.16f)
                .Hit(12, 16, RightFist, 7, HitLevel.Mid, new Vector2(1.0f, 0f), stun: 22, hitstop: 6, shake: 0.14f, radius: 0.12f)
                .Vector(StrikeVector.Thrust)
                .Hit(32, 36, LeftFist, 7, HitLevel.Mid, new Vector2(1.6f, 3.6f), stun: 24, hitstop: 8, shake: 0.24f, launch: true, heavy: true, radius: 0.13f)
                .Vector(StrikeVector.Upward)
                .Fx(11, 17, FxKind.TrailFist).Fx(31, 36, FxKind.TrailFist).Fx(30, 30, FxKind.Dust).Cancel(40);

            gateKick = new MoveDef("garan.gateKick", "Gate Kick", 38)
                .Key(8, Fists().Hip(0.04f, -0.08f, 8f).Chest(8f).Head(-4f).LegN(96f, -112f, 10f).FootF(-0.18f, 0.13f), Ease.OutQuad)
                .Key(11, Fists().Hip(0.04f, -0.08f, 8f).Chest(8f).Head(-4f).LegN(98f, -112f, 10f).FootF(-0.18f, 0.13f))
                .Key(13, Fists().Hip(0.24f, 0f, 14f).Chest(16f).Head(-8f).LegN(104f, -2f, 14f).FootF(-0.08f, 0.13f), Ease.OutExpo)
                .Key(17, Fists().Hip(0.26f, 0f, 14f).Chest(16f).Head(-8f).LegN(96f, -2f, 14f).FootF(-0.08f, 0.13f))
                .Key(38, Guard(), Ease.InOutQuad)
                .Travel(5, 12, .38f).Travel(20, 32, -.36f)
                .Hit(13, 17, Foot, 6, HitLevel.Mid, new Vector2(4.6f, 0.6f), stun: 22, hitstop: 7, shake: 0.18f, radius: 0.12f, postureMul: 1.5f)
                .Vector(StrikeVector.Thrust)
                .Fx(12, 17, FxKind.TrailFootN).Cancel(20);

            shin = new MoveDef("garan.shin", "Shin Cutter", 38)
                .Key(8, Fists().Hip(0.02f, -0.12f, 8f).Chest(6f).LegN(82f, -104f, 10f).FootF(-0.20f, 0.14f), Ease.OutQuad)
                .Key(11, Fists().Hip(0.02f, -0.12f, 8f).Chest(6f).LegN(82f, -104f, 10f).FootF(-0.20f, 0.14f))
                .Key(13, Fists().Hip(0.26f, -0.12f, 12f).Chest(14f).Head(-6f).LegN(70f, -2f, 20f).FootF(-0.10f, 0.14f), Ease.OutExpo)
                .Key(17, Fists().Hip(0.28f, -0.14f, 12f).Chest(14f).Head(-6f).LegN(62f, -2f, 20f).FootF(-0.10f, 0.14f))
                .Key(38, Guard(), Ease.InOutQuad)
                .Travel(5, 12, .38f).Travel(20, 32, -.36f)
                .Hit(13, 17, Foot, 9, HitLevel.Low, new Vector2(1.4f, 0f), stun: 22, hitstop: 6, shake: 0.14f, radius: 0.12f)
                .Vector(StrikeVector.Low)
                .Fx(12, 17, FxKind.TrailFootN).Cancel(19);

            // ---------------------------------------------------------------- the cleaver, drawn and put away inside each move
            fall = new MoveDef("garan.fall", "Stormfall", 66)
                .Key(5, Reach(), Ease.OutQuad)
                .Key(12, Raised(), Ease.OutQuad)
                .Key(24, Raised())
                .Key(28, Fallen(), Ease.InCubic)
                .Key(30, Fallen())
                .Key(32, Buried(), Ease.InCubic)
                .Key(44, Buried())
                .Key(58, Reach(), Ease.InOutQuad)
                .Key(66, Guard(), Ease.InOutQuad)
                .Travel(6, 14, .18f).Travel(46, 60, -.20f)
                .Armour(10, 32)
                .Hit(28, 32, Cleaver, 15, HitLevel.Overhead, new Vector2(1.8f, -3.0f), stun: 32, hitstop: 12, shake: 0.50f, knockdown: true, heavy: true, otg: true, radius: 0.11f, postureMul: 1.6f)
                .Vector(StrikeVector.HighOverhead).Segment(0.05f, 1f)
                .Gust(28, new Vector2(5.5f, -11f), 0.20f)
                .Fx(26, 33, FxKind.TrailBlade).Fx(30, 30, FxKind.Dust).Sword();

            hew = new MoveDef("garan.hew", "Hew", 48)
                .Key(5, Reach(), Ease.OutQuad)
                .Key(9, Hold(P().Hip(-0.05f, -0.10f, 6f).Chest(12f).Head(-7f).Feet(0.32f, -0.32f), 0.02f, 1.52f, 128f), Ease.OutQuad)
                .Key(14, Hold(P().Hip(-0.05f, -0.10f, 6f).Chest(12f).Head(-7f).Feet(0.32f, -0.32f), 0.02f, 1.54f, 130f))
                .Key(16, Hold(Lean(), 0.28f, 0.88f, -3f), Ease.OutExpo)
                .Key(18, Hold(Lean(), 0.28f, 0.88f, -3f))
                .Key(20, Hold(Lean(0.12f, -0.24f, -28f), 0.25f, 0.95f, -36f), Ease.InCubic)
                .Key(28, Hold(Lean(0.12f, -0.24f, -28f), 0.25f, 0.95f, -36f))
                .Key(38, Reach(), Ease.InOutQuad)
                .Key(48, Guard(), Ease.InOutQuad)
                .Travel(6, 16, .52f)
                .Armour(9, 20)
                .Hit(16, 20, Cleaver, 9, HitLevel.Mid, new Vector2(2.4f, 0.2f), stun: 24, hitstop: 8, shake: 0.22f, heavy: true, radius: 0.10f)
                .Vector(StrikeVector.Mid).Segment(0.05f, 1f)
                .Gust(16, new Vector2(9.5f, -5f), 0.16f)
                .Fx(14, 21, FxKind.TrailBlade).Fx(12, 12, FxKind.Dust).Sword();

            arc = new MoveDef("garan.arc", "Wide Arc", 54)
                .Key(5, Reach(), Ease.OutQuad)
                .Key(10, Level(), Ease.OutQuad)
                .Key(16, Level())
                .Key(18, Hold(Lean(), 0.36f, 0.62f, 11f), Ease.OutExpo)
                .Key(21, Hold(Lean(), 0.36f, 0.62f, 11f))
                .Key(23, Hold(Lean(), 0.24f, 0.69f, 4f), Ease.InCubic)
                .Key(32, Hold(Lean(), 0.34f, 0.72f, 20f))
                .Key(44, Reach(), Ease.InOutQuad)
                .Key(54, Guard(), Ease.InOutQuad)
                .Travel(8, 18, .16f).Travel(34, 46, -.16f)
                .Armour(10, 23)
                .Hit(18, 23, Cleaver, 9, HitLevel.Mid, new Vector2(4.6f, 1.2f), stun: 28, hitstop: 10, shake: 0.34f, knockdown: true, heavy: true, radius: 0.11f, postureMul: 1.4f)
                .Vector(StrikeVector.Mid).Segment(0.05f, 1f)
                .Gust(18, new Vector2(12f, 1f), 0.18f)
                .Fx(16, 24, FxKind.TrailBlade).Fx(14, 14, FxKind.Dust).Sword();

            hamstring = new MoveDef("garan.hamstring", "Hamstring", 46)
                .Key(5, Reach(), Ease.OutQuad)
                .Key(9, Hold(P().Hip(-0.04f, -0.32f, 4f).Chest(-12f).Head(8f).Feet(0.34f, -0.34f), -0.16f, 0.66f, 212f), Ease.OutQuad)
                .Key(13, Hold(P().Hip(-0.04f, -0.34f, 4f).Chest(-12f).Head(8f).Feet(0.34f, -0.34f), -0.16f, 0.66f, 212f))
                .Key(15, Hold(Lean(0.10f, -0.36f, -30f), 0.40f, 0.54f, -10f), Ease.OutExpo)
                .Key(17, Hold(Lean(0.10f, -0.36f, -30f), 0.40f, 0.54f, -10f))
                .Key(18, Hold(Lean(0.12f, -0.36f, -32f), 0.46f, 0.60f, -6f), Ease.InCubic)
                .Key(27, Hold(Lean(0.10f, -0.36f, -30f), 0.34f, 0.62f, -4f))
                .Key(37, Reach(), Ease.InOutQuad)
                .Key(46, Guard(), Ease.InOutQuad)
                .Travel(8, 16, .42f).Travel(28, 40, -.10f)
                .Hit(15, 19, Cleaver, 6, HitLevel.Low, new Vector2(1.6f, 0.4f), stun: 24, hitstop: 7, shake: 0.20f, knockdown: true, heavy: true, radius: 0.10f)
                .Vector(StrikeVector.Low).Segment(0.05f, 1f)
                .Gust(15, new Vector2(9f, -2.5f), 0.15f)
                .Fx(14, 20, FxKind.TrailBlade).Sword();

            rend = new MoveDef("garan.rend", "Rend", 60)
                .Key(5, Reach(), Ease.OutQuad)
                .Key(10, Hold(P().Hip(-0.08f, -0.24f, 6f).Chest(-8f).Head(6f).Feet(0.32f, -0.34f), -0.18f, 0.80f, -154f).EdgeUp(), Ease.OutQuad)
                .Key(18, Hold(P().Hip(-0.10f, -0.26f, 6f).Chest(-8f).Head(6f).Feet(0.32f, -0.34f), -0.20f, 0.80f, -152f).EdgeUp())
                .Key(20, Hold(Lean(0.10f, -0.18f, -12f), 0.30f, 0.80f, 14f).EdgeUp(), Ease.OutExpo)
                .Key(22, Hold(Lean(0.10f, -0.18f, -12f), 0.30f, 0.80f, 14f).EdgeUp())
                .Key(26, Hold(Lean(0.10f, -0.10f, 2f), 0.34f, 0.82f, 49f).EdgeUp(), Ease.InCubic)
                .Key(36, Hold(Lean(0.08f, -0.06f, 10f), 0.36f, 1.02f, 84f).EdgeUp())
                .Key(48, Reach(), Ease.InOutQuad)
                .Key(60, Guard(), Ease.InOutQuad)
                .Travel(10, 19, .40f).Travel(38, 52, -.30f)
                .Armour(10, 26)
                .Hit(20, 26, Cleaver, 15, HitLevel.Mid, new Vector2(2.0f, 6.0f), stun: 30, hitstop: 11, shake: 0.40f, launch: true, knockdown: true, heavy: true, radius: 0.11f, postureMul: 1.5f)
                .Vector(StrikeVector.Upward).Segment(0.05f, 1f)
                .Gust(20, new Vector2(8.5f, 10f), 0.20f)
                .Fx(18, 27, FxKind.TrailBlade).Fx(14, 14, FxKind.Dust).Sword();

            storm = new MoveDef("garan.storm", "Broken Storm", 82)
                .Key(5, Reach(), Ease.OutQuad)
                .Key(9, Level(), Ease.OutQuad)
                .Key(15, Level())
                .Key(17, Hold(Lean(), 0.36f, 0.62f, 11f), Ease.OutExpo)
                .Key(20, Hold(Lean(), 0.36f, 0.62f, 11f))
                .Key(22, Hold(Lean(), 0.24f, 0.69f, 4f), Ease.InCubic)
                .Key(32, Raised(), Ease.InOutQuad)
                .Key(43, Raised())
                .Key(46, Fallen(), Ease.InCubic)
                .Key(48, Fallen())
                .Key(50, Buried(), Ease.InCubic)
                .Key(60, Buried())
                .Key(73, Reach(), Ease.InOutQuad)
                .Key(82, Guard(), Ease.InOutQuad)
                .Travel(8, 17, .16f).Travel(34, 44, .18f).Travel(62, 76, -.28f)
                .Armour(9, 50)
                .Hit(17, 22, Cleaver, 6, HitLevel.Mid, new Vector2(1.0f, 0f), stun: 26, hitstop: 8, shake: 0.28f, heavy: true, radius: 0.11f, postureMul: 1.3f)
                .Vector(StrikeVector.Mid).Segment(0.05f, 1f)
                .Hit(46, 50, Cleaver, 10, HitLevel.Overhead, new Vector2(2.0f, -2.6f), stun: 32, hitstop: 12, shake: 0.48f, knockdown: true, heavy: true, radius: 0.11f, postureMul: 1.5f)
                .Vector(StrikeVector.HighOverhead).Segment(0.05f, 1f)
                .Gust(17, new Vector2(12f, 1f), 0.18f).Gust(46, new Vector2(5.5f, -11f), 0.20f)
                .Fx(15, 23, FxKind.TrailBlade).Fx(44, 51, FxKind.TrailBlade).Fx(48, 48, FxKind.Dust).Sword();

            // Only his hands and feet lead into anything: a cut has to put the cleaver back first.
            seiken.chain[Btn.K] = shin;
            seiken.chain[Btn.S] = hew;
            shin.chain[Btn.K] = gateKick;
            shin.chain[Btn.P] = seiken;
            shin.chain[Btn.S] = arc;
            gateKick.chain[Btn.S] = hew;
        }

        /// <summary>"Stormbroken", his second phase.</summary>
        static bool Broken(Fighter self) => self?.Phases != null && self.Phases.Index > 0;

        public override MoveDef Select(Btn b, int fwd, int dy, bool air, Fighter self)
        {
            if (air) return null;
            switch (b)
            {
                case Btn.P:
                    if (dy < 0 || fwd < 0) return fall;
                    return fwd > 0 ? gateKick : seiken;
                case Btn.K:
                    if (dy < 0) return shin;
                    return fwd > 0 ? arc : gateKick;
                case Btn.S:
                    if (dy > 0) return rend;
                    if (dy < 0) return hamstring;
                    return fwd > 0 || !Broken(self) ? hew : storm;
                default: return null;
            }
        }

        public override IEnumerable<MoveDef> Own => new[] { seiken, gateKick, shin, fall, hew, arc, hamstring, rend, storm };

        internal override AttackPattern[] Book(AiTuning t) => Book(t, 0);

        internal override AttackPattern[] Book(AiTuning t, int phase) => phase == 0
            ? new[]
            {
                // "Thunderstruck": karate, a string at a time, and one heavy cut on its own
                new AttackPattern("karate", Karate, new PatternStep(Btn.P), AttackPatterns.Link(Btn.K, PatternResult.Block)),
                new AttackPattern("legs", Legs, new PatternStep(Btn.K, vertical: -1), AttackPatterns.Link(Btn.P, PatternResult.Hit)),
                new AttackPattern("fall", Fall, new PatternStep(Btn.P, -1)),
                new AttackPattern("hew", Hew, new PatternStep(Btn.S)),
                new AttackPattern("gate", Gate, new PatternStep(Btn.K, gate: PatternGate.Guarding), new PatternStep(Btn.P, wait: t.resetWait)),
                new AttackPattern("anti-air", t.antiAir, new PatternStep(Btn.S, vertical: 1, gate: PatternGate.Airborne)),
                new AttackPattern("punish", t.opening, new PatternStep(Btn.P, gate: PatternGate.Recovering)),
                new AttackPattern("punish leg", t.opening, new PatternStep(Btn.K, vertical: -1, gate: PatternGate.Recovering), AttackPatterns.Link(Btn.K, PatternResult.Hit)),
                new AttackPattern("punish kick", t.opening, new PatternStep(Btn.K, gate: PatternGate.Recovering)),
                new AttackPattern("punish hew", t.opening, new PatternStep(Btn.S, gate: PatternGate.Recovering)),
                new AttackPattern("wake", t.wake, new PatternStep(Btn.K, vertical: -1, gate: PatternGate.Down)),
                new AttackPattern("wake kick", t.wake, new PatternStep(Btn.K, gate: PatternGate.Down)),
                new AttackPattern("wake fall", WakeCut, new PatternStep(Btn.P, -1, gate: PatternGate.Down)),
            }
            : new[]
            {
                // "Stormbroken": the fists open and the cleaver finishes, high and low
                new AttackPattern("storm", Storm, new PatternStep(Btn.S)),
                new AttackPattern("fist and hew", FistHew, new PatternStep(Btn.P), AttackPatterns.Link(Btn.S)),
                new AttackPattern("leg and arc", LegArc, new PatternStep(Btn.K, vertical: -1), AttackPatterns.Link(Btn.S)),
                new AttackPattern("legs", LegsOn, new PatternStep(Btn.K, vertical: -1), AttackPatterns.Link(Btn.K), new PatternStep(Btn.S, 1, wait: 0)),
                new AttackPattern("low and high", LowHigh, new PatternStep(Btn.S, vertical: -1), new PatternStep(Btn.P, -1, wait: 4)),
                new AttackPattern("arc", Arc, new PatternStep(Btn.K, 1)),
                new AttackPattern("gate", Gate, new PatternStep(Btn.K, gate: PatternGate.Guarding), AttackPatterns.Link(Btn.S)),
                new AttackPattern("anti-air", t.antiAir, new PatternStep(Btn.S, vertical: 1, gate: PatternGate.Airborne)),
                new AttackPattern("punish", t.opening, new PatternStep(Btn.P, gate: PatternGate.Recovering), AttackPatterns.Link(Btn.S, PatternResult.Block)),
                new AttackPattern("punish low", t.opening, new PatternStep(Btn.S, vertical: -1, gate: PatternGate.Recovering)),
                new AttackPattern("punish arc", t.opening, new PatternStep(Btn.K, 1, gate: PatternGate.Recovering)),
                new AttackPattern("punish storm", t.opening, new PatternStep(Btn.S, gate: PatternGate.Recovering)),
                new AttackPattern("wake", t.wake, new PatternStep(Btn.K, gate: PatternGate.Down)),
                new AttackPattern("wake legs", t.wake, new PatternStep(Btn.K, vertical: -1, gate: PatternGate.Down), AttackPatterns.Link(Btn.K, PatternResult.Hit)),
                new AttackPattern("wake arc", WakeCut, new PatternStep(Btn.K, 1, gate: PatternGate.Down)),
                new AttackPattern("wake low", WakeCut, new PatternStep(Btn.S, vertical: -1, gate: PatternGate.Down)),
                new AttackPattern("wake fall", WakeCut, new PatternStep(Btn.P, -1, gate: PatternGate.Down)),
            };

        // weight, furthest distance in metres, cooldown in frames, lowest AI level
        static readonly AiTuning.PatternBand Karate = new(3f, 1.3f, 55), Legs = new(2.5f, 1.35f, 70), Fall = new(2f, 1.45f, 110), Hew = new(2f, 1.45f, 95),
            Gate = new(2f, 1.3f, 100, 0.1f), WakeCut = new(0.8f, 2f, 90),
            Storm = new(2.5f, 1.45f, 130), FistHew = new(3f, 1.3f, 85), LegArc = new(2f, 1.35f, 110), LegsOn = new(1f, 1.35f, 120),
            LowHigh = new(2f, 1.45f, 110, 0.1f), Arc = new(2.5f, 1.45f, 80);
    }
}
