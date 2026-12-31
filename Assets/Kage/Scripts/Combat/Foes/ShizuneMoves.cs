using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Shizune's normal moves, and the poses her abilities (<see cref="ShizuneAbilities"/>) share with them. The move sheet is docs/act3-sprite-moves/shizune.md.
    /// <para>"The Lesson", her first phase: upright, the naginata beside her in one hand. One blow at a time.</para>
    /// <list type="table">
    /// <item><term>P or S, or either with forward</term><description>Measure: one long thrust. S after it straightens the hem.</description></item>
    /// <item><term>P, K or S with down</term><description>Straighten the Hem: round at the ankles.</description></item>
    /// <item><term>K</term><description>Footnote: a heel on his foot and the ferrule.</description></item>
    /// <item><term>S or P + up</term><description>Eyes Up: against a jump.</description></item>
    /// </list>
    /// <para>"The Examination", her second: the naginata over her head in both hands. No move of the first phase is left.</para>
    /// <list type="table">
    /// <item><term>P or S, or either with forward</term><description>Cross Out: one slant, a held beat, the other. S after it underlines.</description></item>
    /// <item><term>P, K or S with down</term><description>Underline: a reap that never leaves the deck.</description></item>
    /// <item><term>K</term><description>Margin: the haft under his jaw, then the knee.</description></item>
    /// <item><term>S or P + up</term><description>Skyward: against a jump.</description></item>
    /// </list>
    /// </summary>
    public sealed class ShizuneMoves : FoeMoves
    {
        public readonly MoveDef measure, hem, eyesUp, crossOut, underline, skyward;

        /// <summary>Metres from her fist to the point, before her scale, less the 8 cm every blade's line begins ahead of the fist.</summary>
        public const float BladeLength = 1.48f;

        internal static readonly HitPoint[] Edge = { HitPoint.Blade };
        /// <summary>The blade and the last hand of haft below it: nearer than that a long blow passes Kage by.</summary>
        internal const float Cuts = 0.55f;
        /// <summary>A cut that is ducked flies level at this height with this radius, so it meets a Kage who stands and clears one who crouches.</summary>
        internal const float HeadLine = 1.145f, HeadRadius = 0.055f;

        // ---------------------------------------------------------------- the body. A pose is made new each time: two keys never share one.
        internal static Pose P() => new Pose();
        /// <summary>The naginata in one hand, the other wherever it helps her.</summary>
        internal static Pose One(Pose p, float x, float y, float blade, float nx, float ny, float slide = 0f)
        {
            p.HandF(x, y).Blade(blade).HandN(nx, ny);
            return slide != 0f ? p.ShaftSlide(slide) : p;
        }
        /// <summary>Both hands: the other one <paramref name="apart"/> metres further along the haft.</summary>
        internal static Pose Two(Pose p, float x, float y, float blade, float slide = 0f, float apart = 0.42f)
        {
            var ahead = new Vector2(x, y) + KMath.Dir(blade) * apart;
            return One(p, x, y, blade, ahead.x, ahead.y, slide);
        }

        /// <summary>The stance of "The Lesson" (Fighter.SubBossStance): the haft upright beside her, the free hand on the small of her back.</summary>
        internal static Pose Lesson() => One(P().Hip(0f, 0f, 1f).Chest(3f).Head(-2f).Feet(0.17f, -0.15f), 0.18f, 1.17f, 93f, -0.17f, 1.00f, -0.30f);
        /// <summary>The stance of "The Examination": a long lunge under the naginata, its point on his eyes.</summary>
        internal static Pose Exam() => Two(P().Hip(0.02f, -0.12f, -2f).Chest(-3f).Head(3f).Feet(0.50f, -0.46f), 0.05f, 1.47f, -13f, 0.08f, 0.44f);

        internal static Pose Coil() => P().Hip(-0.09f, -0.12f, 5f).Chest(9f).Head(-5f).Feet(0.30f, -0.34f);
        internal static Pose Drive() => P().Hip(0.15f, -0.16f, -10f).Chest(-19f).Head(10f).Feet(0.50f, -0.38f);
        internal static Pose Level() => P().Hip(0.10f, -0.08f, -6f).Chest(-11f).Head(6f).Feet(0.42f, -0.34f);
        internal static Pose Tall() => P().Hip(-0.02f, -0.01f, 3f).Chest(8f).Head(-5f).Feet(0.22f, -0.22f);
        internal static Pose Low() => P().Hip(-0.07f, -0.32f, 3f).Chest(-14f).Head(10f).Feet(0.38f, -0.40f);
        internal static Pose Sunk() => P().Hip(0.12f, -0.36f, -10f).Chest(-30f).Head(18f).Feet(0.54f, -0.38f);

        /// <summary>The builder she names (<see cref="CharacterDef.moveSet"/>).</summary>
        public static MoveSet Build(MoveSet family) => new ShizuneMoves(family);

        public ShizuneMoves(MoveSet family) : base(family)
        {
            // ---------------------------------------------------------------- The Lesson
            measure = new MoveDef(ShizuneAbilities.Measure, "Measure", 56)
                .Key(9, One(Coil(), -0.10f, 0.98f, 2f, -0.20f, 1.00f, -0.24f), Ease.OutQuad)
                .Key(17, One(Coil(), -0.14f, 0.98f, 1f, -0.20f, 1.00f, -0.28f))
                .Key(20, One(Drive(), 0.58f, 0.98f, 0f, -0.22f, 0.98f), Ease.OutExpo)
                .Key(25, One(Drive(), 0.60f, 0.98f, 0f, -0.22f, 0.98f))
                .Key(34, One(Drive(), 0.52f, 0.98f, 2f, -0.20f, 0.98f))
                .Key(56, Lesson(), Ease.InOutQuad)
                .Travel(12, 19, 0.20f).Travel(36, 48, -0.12f)
                .Hit(20, 25, Edge, 6, HitLevel.Mid, new Vector2(3.0f, 0.2f), stun: 20, hitstop: 6, shake: 0.13f, radius: 0.075f)
                .Vector(StrikeVector.Thrust).Segment(Cuts, 1f)
                .Gust(20, new Vector2(8f, 0f), 0.16f).Fx(8, 8, FxKind.Glint).Fx(19, 26, FxKind.TrailBlade).Sword().Cancel(38);

            hem = new MoveDef(ShizuneAbilities.Hem, "Straighten the Hem", 62)
                .Key(10, One(Coil(), -0.18f, 0.86f, 188f, 0.28f, 1.02f), Ease.OutQuad)
                .Key(20, One(Low(), -0.24f, 0.70f, 194f, 0.26f, 0.90f))
                .Key(23, One(Sunk(), 0.54f, 0.56f, -9f, -0.24f, 0.92f), Ease.OutExpo)
                .Key(26, One(Sunk(), 0.60f, 0.54f, -10f, -0.26f, 0.90f))
                .Key(29, One(Sunk(), 0.48f, 0.53f, -11f, -0.26f, 0.90f), Ease.InCubic)
                .Key(38, One(Sunk(), 0.30f, 0.56f, -16f, -0.24f, 0.92f))
                .Key(62, Lesson(), Ease.InOutQuad)
                .Travel(14, 22, 0.16f).Travel(42, 54, -0.12f)
                .Hit(23, 28, Edge, 6, HitLevel.Low, new Vector2(1.4f, 0.4f), stun: 22, hitstop: 6, shake: 0.15f, radius: 0.085f, postureMul: 1.1f)
                .Vector(StrikeVector.Low).Segment(Cuts, 1f)
                .Gust(23, new Vector2(9f, -2f), 0.18f).Fx(21, 30, FxKind.TrailBlade).Fx(23, 23, FxKind.Dust).Sword();

            eyesUp = new MoveDef(ShizuneAbilities.EyesUp, "Eyes Up", 58)
                .Key(8, One(Low().Head(-10f), 0.10f, 0.80f, -18f, -0.18f, 0.96f), Ease.OutQuad)
                .Key(16, One(Low().Head(-12f), 0.07f, 0.78f, -20f, -0.18f, 0.96f))
                .Key(19, One(Tall().Hip(0.06f, -0.06f), 0.44f, 1.34f, 42f, -0.18f, 0.98f), Ease.OutExpo)
                .Key(25, One(Tall().Hip(0.05f, -0.01f), 0.32f, 1.68f, 74f, -0.17f, 0.99f))
                .Key(36, One(Tall(), 0.28f, 1.68f, 80f, -0.17f, 1.00f))
                .Key(58, Lesson(), Ease.InOutQuad)
                .Travel(12, 18, 0.12f).Travel(38, 50, -0.10f)
                .Hit(19, 25, Edge, 7, HitLevel.Mid, new Vector2(1.6f, 5.4f), stun: 26, hitstop: 8, shake: 0.20f, launch: true, heavy: true, radius: 0.10f)
                .Vector(StrikeVector.Upward).Segment(Cuts, 1f)
                .Gust(19, new Vector2(3f, 9f), 0.18f).Fx(3, 3, FxKind.Glint).Fx(17, 26, FxKind.TrailBlade).Sword();

            // ---------------------------------------------------------------- The Examination
            crossOut = new MoveDef(ShizuneAbilities.CrossOut, "Cross Out", 98)
                .Key(9, Two(Coil(), -0.02f, 1.52f, 118f), Ease.OutQuad)
                .Key(18, Two(Coil(), -0.05f, 1.54f, 124f))
                .Key(21, Two(Drive(), 0.42f, 1.30f, 26f), Ease.InCubic)
                .Key(24, Two(Drive(), 0.56f, 1.02f, -2f), Ease.Linear)
                .Key(26, Two(Drive(), 0.52f, 0.86f, -15f), Ease.Linear)
                // the beat that breaks: the blade behind her other shoulder, and nothing moves
                .Key(36, Two(Coil(), -0.14f, 1.14f, 160f, 0f, 0.34f), Ease.InOutQuad)
                .Key(51, Two(Coil(), -0.17f, 1.14f, 162f, 0f, 0.34f))
                .Key(54, Two(Drive(), 0.54f, 0.98f, 2f), Ease.OutExpo)
                .Key(60, Two(Drive(), 0.60f, 0.94f, -2f))
                .Key(70, Two(Drive(), 0.44f, 0.94f, -6f))
                .Key(98, Exam(), Ease.InOutQuad)
                .Travel(12, 20, 0.24f).Travel(44, 53, 0.28f).Travel(74, 88, -0.12f)
                .Hit(21, 26, Edge, 5, HitLevel.Overhead, new Vector2(1.6f, 0.2f), stun: 20, hitstop: 6, shake: 0.15f, radius: 0.085f)
                .Vector(StrikeVector.HighOverhead).Segment(Cuts, 1f)
                .Hit(54, 60, Edge, 7, HitLevel.Mid, new Vector2(3.2f, 0.3f), stun: 24, hitstop: 8, shake: 0.22f, heavy: true, radius: 0.085f, postureMul: 1.25f)
                .Vector(StrikeVector.Mid).Segment(Cuts, 1f)
                .Mark(36, ShizuneCues.CrossHeld)
                .Gust(21, new Vector2(5f, -8f), 0.18f).Gust(54, new Vector2(10f, 0f), 0.18f).Fx(19, 27, FxKind.TrailBlade).Fx(52, 61, FxKind.TrailBlade).Fx(54, 54, FxKind.Dust).Sword().Cancel(72);

            underline = new MoveDef(ShizuneAbilities.Underline, "Underline", 66)
                .Key(9, Two(Low(), -0.18f, 0.74f, 184f, 0f, -0.36f), Ease.OutQuad)
                .Key(19, Two(Low().Hip(-0.10f, -0.38f, 4f), -0.22f, 0.68f, 188f, 0f, -0.36f))
                .Key(22, Two(Sunk().Hip(0.10f, -0.42f, -8f), 0.56f, 0.50f, -7f), Ease.OutExpo)
                .Key(25, Two(Sunk().Hip(0.12f, -0.42f, -8f), 0.59f, 0.49f, -8f))
                .Key(28, Two(Sunk().Hip(0.10f, -0.42f, -8f), 0.50f, 0.48f, -9f), Ease.InCubic)
                .Key(44, Two(Sunk().Hip(0.06f, -0.42f, -6f), 0.40f, 0.52f, -9f))
                .Key(66, Exam(), Ease.InOutQuad)
                .Travel(12, 21, 0.50f).Travel(48, 60, -0.10f)
                .Hit(22, 27, Edge, 7, HitLevel.Low, new Vector2(1.6f, 1.6f), stun: 24, hitstop: 7, shake: 0.18f, knockdown: true, radius: 0.085f, postureMul: 1.15f)
                .Vector(StrikeVector.Low).Segment(Cuts, 1f)
                .Gust(22, new Vector2(10f, -3f), 0.18f).Fx(20, 29, FxKind.TrailBlade).Fx(22, 22, FxKind.Dust).Sword();

            skyward = new MoveDef(ShizuneAbilities.Skyward, "Skyward", 60)
                .Key(8, Two(Coil().Head(-9f), -0.10f, 0.92f, -34f, -0.10f), Ease.OutQuad)
                .Key(16, Two(Low().Head(-12f), -0.12f, 0.82f, -36f, -0.10f))
                .Key(19, Two(Drive().Chest(-6f).Head(-4f), 0.46f, 1.22f, 38f), Ease.OutExpo)
                .Key(26, Two(Tall().Hip(0.07f, -0.02f), 0.28f, 1.66f, 80f))
                .Key(38, Two(Tall().Hip(0.05f, -0.02f), 0.20f, 1.66f, 92f))
                .Key(60, Exam(), Ease.InOutQuad)
                .Travel(11, 18, 0.16f).Travel(40, 52, -0.10f)
                .Hit(19, 26, Edge, 6, HitLevel.Mid, new Vector2(1.6f, 5.8f), stun: 27, hitstop: 8, shake: 0.22f, launch: true, heavy: true, radius: 0.10f)
                .Vector(StrikeVector.Upward).Segment(Cuts, 1f)
                .Gust(19, new Vector2(3f, 10f), 0.18f).Fx(3, 3, FxKind.Glint).Fx(17, 27, FxKind.TrailBlade).Fx(19, 19, FxKind.Dust).Sword();

            GonryuCues.Beats(measure, 17);
            GonryuCues.Beats(hem, 20);
            GonryuCues.Beats(eyesUp, 16);
            GonryuCues.Beats(crossOut, 18);
            GonryuCues.Beats(underline, 19);
            GonryuCues.Beats(skyward, 16);

            // the breast, then the ankles; the ribs, then the ankles
            measure.chain[Btn.S] = hem;
            crossOut.chain[Btn.S] = underline;
        }

        /// <summary>She is in "The Examination". Until its entry begins the coat is shut and her buttons play the moves of the first phase.</summary>
        static bool Settled(Fighter self) => self?.Phases != null && self.Phases.Index > 0 && self.Phases.InStance;
        static MoveDef Art(string id) => AbilityCatalog.Get(id)?.move;

        public override MoveDef Select(Btn b, int fwd, int dy, bool air, Fighter self)
        {
            if (air) return null;
            bool exam = Settled(self);
            return b switch
            {
                Btn.P or Btn.S => dy > 0 ? exam ? skyward : eyesUp : dy < 0 ? exam ? underline : hem : exam ? crossOut : measure,
                Btn.K => dy < 0 ? exam ? underline : hem : Art(exam ? ShizuneAbilities.Margin : ShizuneAbilities.Footnote),
                _ => null,
            };
        }

        public override IEnumerable<MoveDef> Own => new[] { measure, hem, eyesUp, crossOut, underline, skyward };

        internal override AttackPattern[] Book(AiTuning t) => Book(t, 0);

        internal override AttackPattern[] Book(AiTuning t, int phase) => phase == 0
            ? new[]
            {
                new AttackPattern("measure", Point, new PatternStep(Btn.P)),
                new AttackPattern("measure, then the hem", PointHem, new PatternStep(Btn.P), AttackPatterns.Link(Btn.S, PatternResult.Block)),
                new AttackPattern("the hem", Hem, new PatternStep(Btn.S, vertical: -1)),
                new AttackPattern("footnote", Near, new PatternStep(Btn.K)),
                new AttackPattern("anti-air", t.antiAir, new PatternStep(Btn.S, vertical: 1, gate: PatternGate.Airborne)),
                new AttackPattern("punish", Punish, new PatternStep(Btn.P, gate: PatternGate.Recovering)),
                new AttackPattern("punish close", t.opening, new PatternStep(Btn.K, gate: PatternGate.Recovering)),
                new AttackPattern("wake", t.wake, new PatternStep(Btn.S, vertical: -1, gate: PatternGate.Down)),
            }
            : new[]
            {
                new AttackPattern("cross out", Cross, new PatternStep(Btn.P)),
                new AttackPattern("cross out and underline", CrossUnder, new PatternStep(Btn.P), AttackPatterns.Link(Btn.S)),
                new AttackPattern("underline", Hem, new PatternStep(Btn.S, vertical: -1)),
                new AttackPattern("margin", Near, new PatternStep(Btn.K)),
                new AttackPattern("anti-air", t.antiAir, new PatternStep(Btn.S, vertical: 1, gate: PatternGate.Airborne)),
                new AttackPattern("punish", Punish, new PatternStep(Btn.P, gate: PatternGate.Recovering)),
                new AttackPattern("punish close", t.opening, new PatternStep(Btn.K, gate: PatternGate.Recovering)),
                new AttackPattern("wake", t.wake, new PatternStep(Btn.S, vertical: -1, gate: PatternGate.Down)),
            };

        // weight, furthest distance in metres, cooldown in frames
        static readonly AiTuning.PatternBand Point = new(3f, 2.8f, 70) { near = 1.4f }, PointHem = new(2f, 2.7f, 120) { near = 1.4f }, Hem = new(2f, 2.7f, 100) { near = 1.0f },
            Near = new(2f, 1.1f, 80), Punish = new(4f, 2.7f, 40) { near = 1.3f }, Cross = new(3f, 2.6f, 70) { near = 1.0f }, CrossUnder = new(2.5f, 2.5f, 120) { near = 1.0f };
    }
}
