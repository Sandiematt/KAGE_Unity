using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Kuroe's normal moves (SAN-183), timed and measured from the drawings of her brush-staff (docs/foe-move-sets.md). She writes at arm's
    /// length: she stands where only the brush reaches (<see cref="CharacterDef.fightRange"/>), puts single strokes on a Kage who waits there,
    /// thrusts at one who backs off and turns the staff round herself when he gets inside it.
    /// <list type="table">
    /// <item><term>P</term><description>Nib Check: a quick thrust at his face.</description></item>
    /// <item><term>S</term><description>Strike Through: drawn from far behind her, then level across him. Her line through a name.</description></item>
    /// <item><term>S or K + down</term><description>Two Dots: a thrust at his shins, a beat, a thrust at his throat.</description></item>
    /// <item><term>P + back, or P + down</term><description>Blot Out: raised over her head and slammed on the deck. An overhead, her heaviest blow.
    /// In "Redacted" the ink runs on along the floor and bursts a moment later.</description></item>
    /// <item><term>K + forward</term><description>Clean Margin: one full turn with the staff level, which throws back whoever came too close.</description></item>
    /// <item><term>S + forward</term><description>Long Line: a deep level thrust. The lunge.</description></item>
    /// <item><term>K, or P + forward</term><description>Dismissal: a high boot that shoves a guard back.</description></item>
    /// <item><term>S + up</term><description>Flourish: up from the deck into the sky, against a jump.</description></item>
    /// </list>
    /// Her counter stance, her casts and her longer strings are abilities (<see cref="KuroeAbilities"/>). She has no throw and nothing in the
    /// air: no drawing shows one.
    /// </summary>
    public class KuroeMoves : FoeMoves
    {
        public readonly MoveDef nib, strike, dots, blot, wetBlot, wheel, line, boot, flourish;

        static readonly HitPoint[] Brush = { HitPoint.Blade };
        static readonly HitPoint[] Boot = { HitPoint.FootN, HitPoint.ShinN };

        static Pose P() => new Pose();

        /// <summary>The spear family's stance, which she stands in between moves (Fighter.WeaponStance).</summary>
        internal static Pose Guard() => P().Hip(0.02f, -0.12f, -4f).Chest(-10f).Head(8f).Feet(0.34f, -0.32f).HandF(0.32f, 1.00f).Blade(18f).Grip();

        /// <summary>A deep lunge with the staff at (<paramref name="x"/>, <paramref name="y"/>).</summary>
        internal static Pose Lunge(float x, float y, float blade) =>
            P().Hip(0.12f, -0.18f, -11f).Chest(-22f).Head(12f).Feet(0.44f, -0.32f).HandF(x, y).Blade(blade).Grip();
        /// <summary>Raised over her head, and the brush coming down on the deck: Blot Out and the smash that follows Sumi Barai are one stroke.</summary>
        internal static Pose Raised() => P().Hip(-0.04f, -0.06f, 6f).Chest(16f).Head(-10f).Feet(0.28f, -0.30f).HandF(0.04f, 1.74f).Blade(118f).Grip();
        internal static Pose Smashed() => P().Hip(0.12f, -0.36f, -12f).Chest(-38f).Head(20f).Feet(0.44f, -0.32f).HandF(0.48f, 0.64f).Blade(-5f).Grip();
        internal static Pose Pressed() => P().Hip(0.12f, -0.38f, -12f).Chest(-38f).Head(20f).Feet(0.44f, -0.32f).HandF(0.42f, 0.70f).Blade(-23f).Grip();
        /// <summary>The staff drawn back level behind her, and the level cut out of it: Strike Through and the answer of her Censure.</summary>
        internal static Pose Drawn() => P().Hip(-0.06f, -0.16f, 8f).Chest(12f).Head(-6f).Feet(0.28f, -0.34f).HandF(-0.30f, 1.18f).Blade(172f).Grip();
        internal static Pose Cut() => P().Hip(0.10f, -0.14f, -10f).Chest(-20f).Head(11f).Feet(0.40f, -0.30f).HandF(0.38f, 0.96f).Blade(7f).Grip();
        internal static Pose CutThrough() => P().Hip(0.10f, -0.15f, -10f).Chest(-22f).Head(12f).Feet(0.40f, -0.30f).HandF(0.22f, 1.04f).Blade(-8f).Grip();

        /// <summary>The builder she names (<see cref="CharacterDef.moveSet"/>).</summary>
        public static MoveSet Build(MoveSet family) => new KuroeMoves(family);

        public KuroeMoves(MoveSet family) : base(family)
        {
            nib = new MoveDef("kuroe.nib", "Nib Check", 32)
                .Key(6, P().Hip(-0.05f, -0.12f, 4f).Chest(4f).Head(-2f).Feet(0.30f, -0.32f).HandF(-0.08f, 1.10f).Blade(8f).Grip(), Ease.OutQuad)
                .Key(9, P().Hip(-0.05f, -0.12f, 4f).Chest(4f).Head(-2f).Feet(0.30f, -0.32f).HandF(-0.10f, 1.10f).Blade(8f).Grip())
                .Key(11, P().Hip(0.10f, -0.12f, -9f).Chest(-18f).Head(10f).Feet(0.40f, -0.30f).HandF(0.52f, 1.13f).Blade(6f).Grip(), Ease.OutExpo)
                .Key(15, P().Hip(0.10f, -0.12f, -9f).Chest(-18f).Head(10f).Feet(0.40f, -0.30f).HandF(0.53f, 1.10f).Blade(6f).Grip())
                .Key(32, Guard(), Ease.InOutQuad)
                .Travel(8, 11, .13f)
                .Hit(11, 14, Brush, 4, HitLevel.High, new Vector2(1.2f, 0f), stun: 16, hitstop: 4, shake: 0.06f, radius: 0.08f)
                .Vector(StrikeVector.Thrust).Segment(0.20f, 1f)
                .Fx(10, 15, FxKind.TrailBlade).Sword().Cancel(15);

            strike = new MoveDef("kuroe.strike", "Strike Through", 46)
                .Key(8, Drawn(), Ease.OutQuad)
                .Key(14, Drawn())
                .Key(17, Cut(), Ease.OutExpo)
                .Key(19, Cut())
                .Key(21, CutThrough(), Ease.InCubic)
                .Key(28, CutThrough())
                .Key(46, Guard(), Ease.InOutQuad)
                .Travel(13, 17, .15f).Travel(30, 38, -.12f)
                .Hit(16, 20, Brush, 5, HitLevel.Mid, new Vector2(2.4f, 0.3f), stun: 20, hitstop: 6, shake: 0.14f, radius: 0.09f)
                .Vector(StrikeVector.Mid).Segment(0.15f, 1f)
                .Fx(14, 21, FxKind.TrailBlade).Sword().Cancel(21);

            dots = new MoveDef("kuroe.dots", "Two Dots", 52)
                .Key(7, P().Hip(-0.05f, -0.22f, 2f).Chest(-10f).Head(7f).Feet(0.32f, -0.34f).HandF(-0.14f, 0.94f).Blade(-10f).Grip(), Ease.OutQuad)
                .Key(10, P().Hip(-0.05f, -0.22f, 2f).Chest(-10f).Head(7f).Feet(0.32f, -0.34f).HandF(-0.16f, 0.94f).Blade(-10f).Grip())
                .Key(13, P().Hip(0.12f, -0.28f, -10f).Chest(-26f).Head(15f).Feet(0.46f, -0.32f).HandF(0.53f, 0.84f).Blade(-20f).Grip(), Ease.OutExpo)
                .Key(17, P().Hip(0.12f, -0.28f, -10f).Chest(-26f).Head(15f).Feet(0.46f, -0.32f).HandF(0.54f, 0.82f).Blade(-20f).Grip())
                .Key(23, P().Hip(0.02f, -0.18f, 0f).Chest(-4f).Head(4f).Feet(0.40f, -0.32f).HandF(-0.04f, 1.04f).Blade(8f).Grip(), Ease.InOutQuad)
                .Key(26, P().Hip(0.12f, -0.18f, -8f).Chest(-14f).Head(6f).Feet(0.46f, -0.32f).HandF(0.52f, 1.10f).Blade(18f).Grip(), Ease.OutExpo)
                .Key(30, P().Hip(0.12f, -0.18f, -8f).Chest(-14f).Head(6f).Feet(0.46f, -0.32f).HandF(0.53f, 1.11f).Blade(18f).Grip())
                .Key(52, Guard(), Ease.InOutQuad)
                .Travel(9, 13, .47f).Travel(36, 46, -.42f)
                .Hit(13, 16, Brush, 3, HitLevel.Low, new Vector2(0.6f, 0f), stun: 20, hitstop: 4, shake: 0.08f, radius: 0.09f)
                .Vector(StrikeVector.Low).Segment(0.20f, 1f)
                .Hit(26, 30, Brush, 4, HitLevel.High, new Vector2(2.0f, 0.4f), stun: 20, hitstop: 6, shake: 0.13f, radius: 0.09f)
                .Vector(StrikeVector.Thrust).Segment(0.20f, 1f)
                .Fx(12, 17, FxKind.TrailBlade).Fx(24, 31, FxKind.TrailBlade).Sword().Cancel(31);

            blot = Blot("kuroe.blot", false);
            wetBlot = Blot("kuroe.blot.wet", true);

            wheel = new MoveDef("kuroe.wheel", "Clean Margin", 58)
                .Key(8, P().Hip(-0.05f, -0.16f, 8f).Chest(6f).Head(-2f).Feet(0.32f, -0.34f).HandF(-0.26f, 1.06f).Blade(178f).Grip(), Ease.OutQuad)
                .Key(17, P().Hip(-0.05f, -0.16f, 8f).Chest(6f).Head(-2f).Feet(0.32f, -0.34f).HandF(-0.28f, 1.06f).Blade(180f).Grip())
                .Key(20, P().Hip(0.10f, -0.16f, -8f).Chest(-16f).Head(9f).Feet(0.42f, -0.32f).HandF(0.30f, 1.02f).Blade(4f).Grip(), Ease.OutExpo)
                .Key(25, P().Hip(0.10f, -0.16f, -8f).Chest(-16f).Head(9f).Feet(0.42f, -0.32f).HandF(0.32f, 1.00f).Blade(0f).Grip())
                .Key(36, P().Hip(0.04f, -0.15f, -2f).Chest(-6f).Head(5f).Feet(0.38f, -0.32f).HandF(-0.10f, 1.04f).Blade(100f).Grip(), Ease.OutQuad)
                .Key(58, Guard(), Ease.InOutQuad)
                .Travel(4, 19, .30f).Travel(30, 52, -.36f)
                .Hit(20, 24, Brush, 6, HitLevel.Mid, new Vector2(5.0f, 1.2f), stun: 26, hitstop: 9, shake: 0.28f, knockdown: true, heavy: true, radius: 0.10f, postureMul: 1.3f)
                .Vector(StrikeVector.Mid).Segment(0.05f, 1f)
                .Fx(17, 25, FxKind.TrailBlade).Fx(14, 14, FxKind.Dust).Sword();

            line = new MoveDef("kuroe.line", "Long Line", 52)
                .Key(8, P().Hip(-0.08f, -0.16f, 6f).Chest(6f).Head(-3f).Feet(0.30f, -0.34f).HandF(-0.26f, 0.94f).Blade(3f).Grip(), Ease.OutQuad)
                .Key(16, P().Hip(-0.08f, -0.17f, 6f).Chest(6f).Head(-3f).Feet(0.30f, -0.34f).HandF(-0.28f, 0.94f).Blade(3f).Grip())
                .Key(19, Lunge(0.64f, 0.95f, 3f), Ease.OutExpo)
                .Key(24, Lunge(0.66f, 0.94f, 2f))
                .Key(32, Lunge(0.62f, 0.94f, 2f))
                .Key(52, Guard(), Ease.InOutQuad)
                .Travel(14, 19, .56f).Travel(32, 44, -.46f)
                .Hit(19, 23, Brush, 6, HitLevel.Mid, new Vector2(3.2f, 0.4f), stun: 22, hitstop: 7, shake: 0.18f, heavy: true, radius: 0.09f)
                .Vector(StrikeVector.Thrust).Segment(0.20f, 1f)
                .Fx(17, 24, FxKind.TrailBlade).Fx(17, 17, FxKind.Dust).Sword();

            boot = new MoveDef("kuroe.boot", "Dismissal", 36)
                .Key(7, P().Hip(0.02f, -0.07f, 10f).Chest(8f).Head(-4f).LegN(100f, -118f, 10f).FootF(-0.18f, 0.13f).HandF(-0.12f, 1.02f).Blade(92f).HandN(0.14f, 1.24f, 10f))
                .Key(12, P().Hip(0.42f, -0.02f, 18f).Chest(18f).Head(-9f).LegN(110f, -2f, 14f).FootF(0.06f, 0.13f).HandF(-0.16f, 1.02f).Blade(96f).HandN(0.10f, 1.26f, 10f), Ease.OutExpo)
                .Key(16, P().Hip(0.42f, -0.02f, 18f).Chest(18f).Head(-9f).LegN(98f, -2f, 14f).FootF(0.06f, 0.13f).HandF(-0.16f, 1.02f).Blade(96f).HandN(0.10f, 1.26f, 10f))
                .Key(36, Guard(), Ease.InOutQuad)
                .Travel(6, 11, .45f).Travel(19, 29, -.45f)
                .Hit(12, 15, Boot, 3, HitLevel.Mid, new Vector2(4.6f, 0.6f), stun: 20, hitstop: 6, shake: 0.14f, radius: 0.11f, postureMul: 1.4f)
                .Vector(StrikeVector.Thrust)
                .Fx(11, 15, FxKind.TrailFootN).Cancel(16);

            flourish = new MoveDef("kuroe.flourish", "Flourish", 48)
                .Key(6, P().Hip(0.02f, -0.30f, -4f).Chest(-22f).Head(14f).Feet(0.34f, -0.32f).HandF(0.10f, 0.86f).Blade(-32f).EdgeUp().Grip(), Ease.OutQuad)
                .Key(12, P().Hip(0.02f, -0.31f, -4f).Chest(-22f).Head(14f).Feet(0.34f, -0.32f).HandF(0.08f, 0.86f).Blade(-32f).EdgeUp().Grip())
                .Key(15, P().Hip(0.08f, -0.08f, -2f).Chest(-2f).Head(0f).Feet(0.38f, -0.30f).HandF(0.40f, 1.18f).Blade(26f).EdgeUp().Grip(), Ease.OutExpo)
                .Key(17, P().Hip(0.08f, -0.07f, 0f).Chest(2f).Head(-3f).Feet(0.38f, -0.30f).HandF(0.38f, 1.24f).Blade(34f).EdgeUp().Grip())
                .Key(20, P().Hip(0.08f, -0.04f, 2f).Chest(10f).Head(-8f).Feet(0.36f, -0.30f).HandF(0.18f, 1.48f).Blade(64f).EdgeUp().Grip(), Ease.OutQuad)
                .Key(28, P().Hip(0.06f, -0.04f, 2f).Chest(10f).Head(-8f).Feet(0.36f, -0.30f).HandF(0.10f, 1.52f).Blade(82f).EdgeUp().Grip())
                .Key(48, Guard(), Ease.InOutQuad)
                .Travel(10, 15, .30f).Travel(32, 42, -.24f)
                .Hit(15, 20, Brush, 5, HitLevel.Mid, new Vector2(0.6f, 6.6f), stun: 28, hitstop: 7, shake: 0.20f, launch: true, heavy: true, radius: 0.10f)
                .Vector(StrikeVector.Upward).Segment(0.15f, 1f)
                .Fx(13, 21, FxKind.TrailBlade).Fx(13, 13, FxKind.Dust).Sword();

            nib.chain[Btn.S] = strike;
            nib.chain[Btn.P] = dots;
            strike.chain[Btn.S] = blot;
            dots.chain[Btn.S] = strike;
            boot.chain[Btn.S] = line;
        }

        static MoveDef Blot(string id, bool wet)
        {
            var m = new MoveDef(id, "Blot Out", 64)
                .Key(9, Raised(), Ease.OutQuad)
                .Key(23, Raised(), Ease.InOutQuad)
                .Key(26, Smashed(), Ease.InCubic)
                .Key(28, Smashed())
                .Key(30, Pressed(), Ease.InCubic)
                .Key(42, Pressed())
                .Key(64, Guard(), Ease.InOutQuad)
                .Travel(18, 26, .43f).Travel(44, 56, -.40f)
                .Hit(26, 30, Brush, 9, HitLevel.Overhead, new Vector2(2.2f, 1.6f), stun: 26, hitstop: 9, shake: 0.32f, knockdown: true, heavy: true, otg: true, radius: 0.11f, postureMul: 1.5f)
                .Vector(StrikeVector.HighOverhead).Segment(0.10f, 1f)
                .Fx(24, 31, FxKind.TrailBlade).Fx(27, 27, FxKind.Dust).Cue(27, KuroeAbilities.InkSlamCue).Sword();
            // From the brush outwards: the same line, warning and burst as the one her two-cut leaves.
            if (wet) m.Hazard(27, KuroeAbilities.InkSparkLine, 2.6f);
            return m;
        }

        /// <summary>"Redacted", her second phase.</summary>
        static bool Redacted(Fighter self) => self?.Phases != null && self.Phases.Index > 0;

        public override MoveDef Select(Btn b, int fwd, int dy, bool air, Fighter self)
        {
            if (air) return null;
            var heavy = Redacted(self) ? wetBlot : blot;
            switch (b)
            {
                case Btn.P:
                    if (dy < 0 || fwd < 0) return heavy;
                    return fwd > 0 ? boot : nib;
                case Btn.K:
                    if (dy < 0) return dots;
                    return fwd > 0 ? wheel : boot;
                case Btn.S:
                    if (dy > 0) return flourish;
                    if (dy < 0) return dots;
                    return fwd > 0 ? line : strike;
                default: return null;
            }
        }

        public override IEnumerable<MoveDef> Own => new[] { nib, strike, dots, blot, wetBlot, wheel, line, boot, flourish };

        internal override AttackPattern[] Book(AiTuning t) => Book(t, 0);

        internal override AttackPattern[] Book(AiTuning t, int phase) => phase == 0
            ? new[]
            {
                // "The Black Line": one stroke, then she looks at it. Only a blow that landed is followed by another.
                new AttackPattern("check", Check, new PatternStep(Btn.P), AttackPatterns.Link(Btn.S, PatternResult.Hit)),
                new AttackPattern("line", Line, new PatternStep(Btn.S)),
                new AttackPattern("dots", Dots, new PatternStep(Btn.S, vertical: -1)),
                new AttackPattern("blot", BlotOut, new PatternStep(Btn.P, -1)),
                // a guarded stroke, a long pause, then the shins
                new AttackPattern("pause", Pause, new PatternStep(Btn.S), new PatternStep(Btn.S, vertical: -1, wait: 16, after: PatternResult.Block)),
                new AttackPattern("margin", Margin, new PatternStep(Btn.K, 1)),
                new AttackPattern("dismiss", Dismiss, new PatternStep(Btn.K, gate: PatternGate.Guarding), new PatternStep(Btn.S, 1, wait: t.resetWait)),
                new AttackPattern("anti-air", t.antiAir, new PatternStep(Btn.S, vertical: 1, gate: PatternGate.Airborne)),
                // a whiff in front of her is answered at three heights
                new AttackPattern("punish", t.opening, new PatternStep(Btn.S, gate: PatternGate.Recovering)),
                new AttackPattern("punish low", Opening, new PatternStep(Btn.S, vertical: -1, gate: PatternGate.Recovering)),
                new AttackPattern("punish far", OpeningFar, new PatternStep(Btn.S, 1, gate: PatternGate.Recovering)),
                new AttackPattern("punish close", OpeningClose, new PatternStep(Btn.K, 1, gate: PatternGate.Recovering)),
                new AttackPattern("wake", t.wake, new PatternStep(Btn.K, gate: PatternGate.Down)),
                new AttackPattern("wake dots", t.wake, new PatternStep(Btn.S, vertical: -1, gate: PatternGate.Down)),
            }
            : new[]
            {
                // "Redacted": the strokes run into each other, and change height as they do
                new AttackPattern("cross out", CrossOut, new PatternStep(Btn.S), AttackPatterns.Link(Btn.S)),
                new AttackPattern("run on", RunOn, new PatternStep(Btn.P), AttackPatterns.Link(Btn.P), AttackPatterns.Link(Btn.S, PatternResult.Hit)),
                new AttackPattern("dots", Dots, new PatternStep(Btn.S, vertical: -1), AttackPatterns.Link(Btn.S)),
                // the check that comes to nothing, a beat, and the wet blot from overhead
                new AttackPattern("hesitate", Hesitate, new PatternStep(Btn.P), new PatternStep(Btn.P, -1, wait: 6)),
                new AttackPattern("blot", BlotOut, new PatternStep(Btn.P, -1), new PatternStep(Btn.S, 1, wait: 0)),
                new AttackPattern("margin", Margin, new PatternStep(Btn.K, 1), new PatternStep(Btn.S, 1, after: PatternResult.Whiff)),
                new AttackPattern("dismiss", Dismiss, new PatternStep(Btn.K, gate: PatternGate.Guarding), AttackPatterns.Link(Btn.S)),
                new AttackPattern("anti-air", t.antiAir, new PatternStep(Btn.S, vertical: 1, gate: PatternGate.Airborne)),
                new AttackPattern("punish", t.opening, new PatternStep(Btn.S, gate: PatternGate.Recovering), AttackPatterns.Link(Btn.S, PatternResult.Block)),
                new AttackPattern("punish low", Opening, new PatternStep(Btn.S, vertical: -1, gate: PatternGate.Recovering), AttackPatterns.Link(Btn.S, PatternResult.Hit)),
                new AttackPattern("punish far", OpeningFar, new PatternStep(Btn.S, 1, gate: PatternGate.Recovering)),
                new AttackPattern("punish close", OpeningClose, new PatternStep(Btn.K, 1, gate: PatternGate.Recovering)),
                new AttackPattern("wake", t.wake, new PatternStep(Btn.K, gate: PatternGate.Down)),
                new AttackPattern("wake dots", t.wake, new PatternStep(Btn.S, vertical: -1, gate: PatternGate.Down), AttackPatterns.Link(Btn.S, PatternResult.Hit)),
                // ink on the spot where he gets up
                new AttackPattern("wake blot", WakeBlot, new PatternStep(Btn.P, -1, gate: PatternGate.Down)),
            };

        // weight, furthest distance in metres, cooldown in frames, lowest AI level
        static readonly AiTuning.PatternBand Check = new(3f, 2.1f, 45), Line = new(2f, 2.0f, 80), Dots = new(2f, 2.1f, 95), BlotOut = new(1.4f, 1.9f, 130),
            Pause = new(1.5f, 2.0f, 130, 0.25f), Margin = new(5f, 1.45f, 90), Dismiss = new(2.5f, 1.2f, 110, 0.15f),
            CrossOut = new(2.5f, 2.0f, 90), RunOn = new(2.5f, 2.1f, 90), Hesitate = new(1.5f, 1.9f, 130, 0.15f),
            Opening = new(0.8f, 4f, 60), OpeningFar = new(1f, 4f, 60), OpeningClose = new(5f, 1.7f, 50), WakeBlot = new(0.7f, 2f, 90);
    }
}
