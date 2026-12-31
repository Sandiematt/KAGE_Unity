using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Nagi's normal moves, and the poses that <see cref="NagiAbilities"/> shares with them. The move sheet is docs/act3-sprite-moves/nagi.md: the drawings and the effects are made from it.
    /// <para>
    /// The weapon is a bell without a tongue. On the skeleton it is a straight line from the left fist to the mouth of the bell: a hand's breadth of cord while it is held (<see cref="Hands"/>), and as
    /// long as it has to be when it is swung (<see cref="NagiLinesOfCord.Swing"/>). Only the bell strikes, never the cord.
    /// </para>
    /// <para>"The Toll", the first phase: upright, and the rings do the walking.</para>
    /// <list type="table">
    /// <item><term>P or S, or either with forward</term><description>The Weight: the bell across, on a metre of cord.</description></item>
    /// <item><term>P, K or S with down</term><description>Threshold: round the feet.</description></item>
    /// <item><term>K</term><description>Cold Rim.</description></item>
    /// <item><term>S or P + up</term><description>Swallows. Against a jump.</description></item>
    /// </list>
    /// <para>"The Hush", the second: low, the bell bound in cloth on its long sling. No move of the first phase is left.</para>
    /// <list type="table">
    /// <item><term>P or S, or either with forward</term><description>Slack Water: two level circles, a short one and the whole sling.</description></item>
    /// <item><term>P or S with down</term><description>Undertow: a slide on the knee.</description></item>
    /// <item><term>K</term><description>Low Tide.</description></item>
    /// <item><term>S or P + up</term><description>Updraught.</description></item>
    /// </list>
    /// Nagi has no throw, no jump and no roll.
    /// </summary>
    public sealed class NagiMoves : FoeMoves
    {
        public readonly MoveDef weight, threshold, swallow, slackWater, undertow, updraught;

        /// <summary>From the cord's knot to the mouth of the bell, metres before Nagi's scale: what the fist holds when no cord is out.</summary>
        public const float BladeLength = 0.42f;
        /// <summary>From the wrist to where the hit line is measured from, along it.</summary>
        internal const float Guard = 0.10f;

        internal static readonly HitPoint[] Bell = { HitPoint.Blade };

        // ---------------------------------------------------------------- the body. A pose is made new each time: two keys never share one.
        internal static Pose P() => new Pose();
        /// <summary>The fist with the bell to a place, the open hand to another, and the bell at an angle: -90 hangs.</summary>
        internal static Pose Hands(Pose p, float x, float y, float bell, float nx, float ny, float turned = 0f) => p.HandF(x, y).Blade(bell).HandN(nx, ny, turned);

        /// <summary>The stance of "The Toll" (Fighter.ActTwoStance): upright, feet together, the bell before the breast and the palm beside it.</summary>
        internal static Pose Stilled() => Hands(P().Hip(0f, -0.02f, 0f).Chest(-2f).Head(4f).Feet(0.10f, -0.12f), 0.36f, 1.28f, -90f, 0.18f, 0.98f, 60f);
        /// <summary>The stance of "The Hush": one knee nearly on the deck, the open palm ahead, the bound bell behind the hip.</summary>
        internal static Pose Hushed() => Hands(P().Hip(-0.06f, -0.38f, -6f).Chest(-20f).Head(12f).Feet(0.40f, -0.46f), -0.28f, 0.66f, 214f, 0.58f, 0.92f, 20f);

        internal static Pose Upright() => P().Hip(-0.02f, -0.03f, 2f).Chest(4f).Head(-2f).Feet(0.14f, -0.18f);
        /// <summary>The whole back turned away with the palm.</summary>
        internal static Pose Turned() => P().Hip(-0.08f, -0.06f, 6f).Chest(12f).Head(-4f).Feet(0.18f, -0.26f);
        internal static Pose Leaning() => P().Hip(0.10f, -0.10f, -8f).Chest(-16f).Head(10f).Feet(0.34f, -0.30f);
        /// <summary>Bent down to the bell at the shins.</summary>
        internal static Pose Bent() => P().Hip(-0.10f, -0.22f, -14f).Chest(-52f).Head(26f).Feet(0.16f, -0.22f);
        internal static Pose Tall() => P().Hip(0f, 0f, 4f).Chest(10f).Head(-10f).Feet(0.14f, -0.16f);
        /// <summary>Low, for what Nagi does in the hush: gathered on the back leg, behind a blow, and down on the front knee.</summary>
        internal static Pose Gathered() => P().Hip(-0.14f, -0.34f, 6f).Chest(6f).Head(-2f).Feet(0.34f, -0.46f);
        internal static Pose Lunged() => P().Hip(0.18f, -0.34f, -12f).Chest(-28f).Head(16f).Feet(0.56f, -0.50f);
        internal static Pose Kneeling() => P().Hip(0.02f, -0.48f, -8f).Chest(-26f).Head(16f).Feet(0.42f, -0.40f);

        /// <summary>The angle and the length of the cord from a wrist (body metres) to where the bell is, <paramref name="ahead"/> and <paramref name="up"/> in metres of the street.</summary>
        static (float angle, float metres) Way(float x, float y, float ahead, float up)
        {
            var d = new Vector2(ahead / Nagi.BodyScale - x, up / Nagi.BodyScale - y);
            return (Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, d.magnitude);
        }

        /// <summary>The builder Nagi's character names (<see cref="CharacterDef.moveSet"/>).</summary>
        public static MoveSet Build(MoveSet family) => new NagiMoves(family);

        public NagiMoves(MoveSet family) : base(family)
        {
            // ---------------------------------------------------------------- The Toll
            weight = new MoveDef(NagiAbilities.TheWeight, "The Weight", 72)
                .Swing(10, Turned(), 0.10f, 1.10f, -0.50f, 0.30f, 0.34f, 1.06f, Ease.OutQuad)
                .Swing(21, Turned(), 0.02f, 1.12f, -0.95f, 0.22f, 0.36f, 1.08f)
                .Swing(24, Leaning(), 0.56f, 1.06f, 2.10f, 1.05f, -0.10f, 1.00f, Ease.OutExpo)
                .Swing(29, Leaning(), 0.52f, 1.12f, 2.40f, 1.20f, -0.16f, 1.02f)
                .Swing(42, Leaning(), 0.30f, 1.10f, 1.10f, 0.50f, -0.04f, 1.02f, Ease.InOutQuad)
                .Home(72, Stilled())
                .Travel(14, 23, 0.14f).Travel(48, 60, -0.12f)
                .Hit(24, 29, Bell, 7, HitLevel.Mid, new Vector2(2.8f, 0.4f), stun: 24, hitstop: 8, shake: 0.22f, heavy: true, radius: 0.17f, postureMul: 1.3f)
                .Vector(StrikeVector.Mid).Segment(0.62f, 1f)
                .Gust(24, new Vector2(9f, 1f), 0.20f).Fx(22, 30, FxKind.TrailBlade).Fx(24, 24, FxKind.Dust).Sword();

            threshold = new MoveDef(NagiAbilities.Threshold, "Threshold", 74)
                .Swing(11, Bent().Chest(-30f), -0.10f, 0.70f, -0.90f, 0.14f, 0.36f, 0.96f, Ease.OutQuad)
                .Swing(23, Bent().Chest(-28f), -0.20f, 0.66f, -1.30f, 0.14f, 0.38f, 0.98f)
                .Swing(26, Kneeling(), 0.56f, 0.56f, 2.30f, 0.24f, -0.20f, 0.86f, Ease.OutExpo)
                .Swing(31, Kneeling(), 0.54f, 0.54f, 2.50f, 0.25f, -0.24f, 0.86f)
                .Swing(44, Kneeling(), 0.40f, 0.60f, 1.30f, 0.14f, -0.10f, 0.90f, Ease.InOutQuad)
                .Home(74, Stilled())
                .Travel(16, 25, 0.10f).Travel(50, 62, -0.08f)
                .Hit(26, 31, Bell, 6, HitLevel.Low, new Vector2(1.6f, 1.4f), stun: 24, hitstop: 7, shake: 0.20f, knockdown: true, radius: 0.14f, postureMul: 1.1f)
                .Vector(StrikeVector.Low).Segment(0.60f, 1f)
                .Gust(26, new Vector2(9f, -3f), 0.18f).Fx(24, 32, FxKind.TrailBlade).Fx(26, 26, FxKind.Dust).Sword();

            swallow = new MoveDef(NagiAbilities.Swallows, "Swallows", 60)
                .Hold(8, Hands(P().Hip(-0.02f, -0.20f, 0f).Chest(-6f).Head(-10f).Feet(0.18f, -0.22f), 0.30f, 0.90f, 60f, 0.16f, 0.70f))
                .Hold(17, Hands(P().Hip(-0.03f, -0.24f, 0f).Chest(-4f).Head(-14f).Feet(0.18f, -0.22f), 0.28f, 0.84f, 70f, 0.14f, 0.62f))
                .Swing(20, Tall(), 0.50f, 1.40f, 1.00f, 2.10f, 0.24f, 1.20f, Ease.OutExpo)
                .Swing(26, Tall(), 0.42f, 1.66f, 1.20f, 2.80f, 0.20f, 1.30f)
                .Swing(36, Tall(), 0.36f, 1.60f, 0.90f, 2.60f, 0.18f, 1.24f)
                .Home(60, Stilled())
                .Hit(20, 26, Bell, 6, HitLevel.Mid, new Vector2(1.4f, 5.6f), stun: 27, hitstop: 8, shake: 0.22f, launch: true, heavy: true, radius: 0.18f)
                .Vector(StrikeVector.Upward).Segment(0.40f, 1f)
                .Gust(20, new Vector2(3f, 9f), 0.18f).Fx(3, 3, FxKind.Glint).Fx(18, 27, FxKind.TrailBlade).Sword();

            // ---------------------------------------------------------------- The Hush
            slackWater = new MoveDef(NagiAbilities.SlackWater, "Slack Water", 106)
                .Swing(9, Gathered(), -0.20f, 0.80f, -0.90f, 0.60f, 0.50f, 0.96f, Ease.OutQuad)
                .Swing(21, Gathered(), -0.24f, 0.86f, -1.00f, 1.10f, 0.46f, 0.98f)
                .Swing(24, Leaning(), 0.42f, 1.02f, 1.40f, 1.15f, 0.10f, 1.00f, Ease.OutExpo)
                .Swing(28, Leaning(), 0.40f, 1.06f, 1.60f, 1.20f, 0.04f, 1.00f)
                .Swing(40, Gathered(), -0.20f, 1.10f, -1.60f, 1.20f, 0.36f, 1.00f, Ease.InOutQuad)
                .Swing(51, Gathered(), -0.28f, 1.10f, -2.20f, 1.10f, 0.42f, 1.00f)
                .Swing(54, Lunged(), 0.56f, 0.98f, 2.60f, 1.15f, -0.16f, 0.94f, Ease.OutExpo)
                .Swing(59, Lunged(), 0.54f, 1.00f, 2.80f, 1.20f, -0.20f, 0.94f)
                .Swing(74, Lunged(), 0.30f, 0.86f, 1.50f, 0.20f, 0.10f, 0.92f, Ease.InOutQuad)
                .Home(106, Hushed())
                .Travel(14, 23, 0.10f).Travel(42, 53, 0.14f).Travel(78, 94, -0.14f)
                .Hit(24, 28, Bell, 4, HitLevel.Mid, new Vector2(1.0f, 0.1f), stun: 26, hitstop: 6, shake: 0.14f, radius: 0.17f)
                .Vector(StrikeVector.Mid).Segment(0.50f, 1f)
                .Hit(54, 59, Bell, 7, HitLevel.Mid, new Vector2(3.2f, 0.4f), stun: 26, hitstop: 9, shake: 0.28f, heavy: true, radius: 0.17f, postureMul: 1.4f)
                .Vector(StrikeVector.Mid).Segment(0.62f, 1f)
                .Gust(24, new Vector2(7f, 0f), 0.16f).Gust(54, new Vector2(11f, 0f), 0.22f).Fx(22, 29, FxKind.TrailBlade).Fx(52, 60, FxKind.TrailBlade).Fx(54, 54, FxKind.Dust).Sword();

            undertow = new MoveDef(NagiAbilities.Undertow, "Undertow", 80)
                .Hold(10, Hands(Kneeling().Hip(-0.10f, -0.46f, -4f), -0.30f, 0.62f, 200f, 0.52f, 0.30f))
                .Hold(22, Hands(Kneeling().Hip(-0.14f, -0.48f, -2f), -0.36f, 0.60f, 196f, 0.50f, 0.20f))
                .Swing(26, Kneeling(), 0.44f, 0.40f, 1.40f, 0.22f, -0.16f, 0.70f, Ease.OutExpo)
                .Swing(33, Kneeling(), 0.48f, 0.38f, 1.60f, 0.25f, -0.22f, 0.70f)
                .Swing(48, Kneeling(), 0.20f, 0.46f, 0.80f, 0.14f, 0.20f, 0.72f, Ease.InOutQuad)
                .Home(80, Hushed())
                .Travel(20, 36, 2.2f)
                .Hit(26, 33, Bell, 7, HitLevel.Low, new Vector2(1.4f, 2.0f), stun: 25, hitstop: 8, shake: 0.24f, knockdown: true, radius: 0.16f, postureMul: 1.2f)
                .Vector(StrikeVector.Low)
                .Gust(24, new Vector2(10f, -2f), 0.24f).Fx(20, 20, FxKind.Dust).Fx(24, 34, FxKind.TrailBlade).Fx(30, 30, FxKind.Dust).Sword();

            updraught = new MoveDef(NagiAbilities.Updraught, "Updraught", 62)
                .Swing(9, Gathered().Head(-10f), -0.24f, 0.60f, -0.70f, 0.14f, 0.50f, 1.00f, Ease.OutQuad)
                .Swing(19, Gathered().Head(-14f), -0.28f, 0.58f, -0.90f, 0.14f, 0.50f, 1.04f)
                .Swing(22, Upright(), 0.40f, 1.20f, 1.50f, 1.80f, 0.10f, 1.00f, Ease.OutExpo)
                .Swing(28, Tall(), 0.36f, 1.62f, 1.50f, 2.90f, 0.02f, 1.00f)
                .Swing(38, Tall(), 0.26f, 1.60f, 0.90f, 2.90f, 0.06f, 1.00f)
                .Home(62, Hushed())
                .Travel(14, 21, 0.10f)
                .Hit(22, 28, Bell, 6, HitLevel.Mid, new Vector2(1.4f, 5.8f), stun: 28, hitstop: 8, shake: 0.24f, launch: true, heavy: true, radius: 0.18f)
                .Vector(StrikeVector.Upward).Segment(0.50f, 1f)
                .Gust(22, new Vector2(4f, 10f), 0.20f).Fx(3, 3, FxKind.Glint).Fx(20, 29, FxKind.TrailBlade).Sword();

            GonryuCues.Beats(weight, 21);
            GonryuCues.Beats(threshold, 23);
            GonryuCues.Beats(swallow, 17);
            GonryuCues.Beats(slackWater, 21);
            GonryuCues.Beats(undertow, 22);
            GonryuCues.Beats(updraught, 19);
        }

        /// <summary>Nagi is in "The Hush". Until the vow begins, the buttons play the moves of the first phase.</summary>
        internal static bool Settled(Fighter self) => self?.Phases != null && self.Phases.Index > 0 && self.Phases.InStance;
        static MoveDef Art(string id) => AbilityCatalog.Get(id)?.move;

        public override MoveDef Select(Btn b, int fwd, int dy, bool air, Fighter self)
        {
            if (air) return null;
            var m = Settled(self) ? Quiet(b, dy) : Tolling(b, dy);
            // no blow so soon after a ring that he can't have come down from his jump
            return m == null || self == null || NagiRings.Fair(self, m.hits.Count > 0 ? m.hits[0].from : 0) ? m : null;
        }

        MoveDef Tolling(Btn b, int dy) => b switch
        {
            Btn.P or Btn.S => dy > 0 ? swallow : dy < 0 ? threshold : weight,
            Btn.K => dy < 0 ? threshold : Art(NagiAbilities.ColdRim),
            _ => null,
        };

        MoveDef Quiet(Btn b, int dy) => b switch
        {
            Btn.P or Btn.S => dy > 0 ? updraught : dy < 0 ? undertow : slackWater,
            Btn.K => dy < 0 ? undertow : Art(NagiAbilities.LowTide),
            _ => null,
        };

        public override IEnumerable<MoveDef> Own => new[] { weight, threshold, swallow, slackWater, undertow, updraught };

        internal override AttackPattern[] Book(AiTuning t) => Book(t, 0);

        internal override AttackPattern[] Book(AiTuning t, int phase) => phase == 0
            ? new[]
            {
                new AttackPattern("the weight", Weights, new PatternStep(Btn.P)),
                new AttackPattern("threshold", Thresholds, new PatternStep(Btn.S, vertical: -1)),
                new AttackPattern("cold rim", Rims, new PatternStep(Btn.K)),
                new AttackPattern("anti-air", t.antiAir, new PatternStep(Btn.S, vertical: 1, gate: PatternGate.Airborne)),
                new AttackPattern("punish", Punish, new PatternStep(Btn.P, gate: PatternGate.Recovering)),
                new AttackPattern("punish close", t.opening, new PatternStep(Btn.K, gate: PatternGate.Recovering)),
                new AttackPattern("wake", t.wake, new PatternStep(Btn.S, vertical: -1, gate: PatternGate.Down)),
            }
            : new[]
            {
                new AttackPattern("slack water", Waters, new PatternStep(Btn.P)),
                new AttackPattern("undertow", Tows, new PatternStep(Btn.S, vertical: -1)),
                new AttackPattern("low tide", Tides, new PatternStep(Btn.K)),
                new AttackPattern("anti-air", t.antiAir, new PatternStep(Btn.S, vertical: 1, gate: PatternGate.Airborne)),
                new AttackPattern("punish", Punish, new PatternStep(Btn.P, gate: PatternGate.Recovering)),
                new AttackPattern("punish close", t.opening, new PatternStep(Btn.K, gate: PatternGate.Recovering)),
                new AttackPattern("wake", t.wake, new PatternStep(Btn.S, vertical: -1, gate: PatternGate.Down)),
            };

        // weight, furthest distance in metres, cooldown in frames
        static readonly AiTuning.PatternBand Weights = new(2f, 2.5f, 110) { near = 1.4f }, Thresholds = new(2f, 2.5f, 120) { near = 1.1f }, Rims = new(2f, 1.1f, 100),
            Punish = new(4f, 2.4f, 50) { near = 1.3f }, Waters = new(3f, 2.7f, 80) { near = 1.0f }, Tows = new(2f, 3.4f, 110) { near = 1.4f }, Tides = new(2f, 1.1f, 80);

        internal static float Out(float x, float y, float ahead, float up) => Way(x, y, ahead, up).metres - Guard - BladeLength;
        internal static float Aim(float x, float y, float ahead, float up) => Way(x, y, ahead, up).angle;
    }

    /// <summary>How a swing of the bell is written: where the fist is, and where the bell is.</summary>
    static class NagiLinesOfCord
    {
        /// <summary>
        /// A key with cord out: the fist at (<paramref name="x"/>, <paramref name="y"/>) in the metres of Nagi's body, the mouth of the bell <paramref name="ahead"/> of the feet and
        /// <paramref name="up"/> in metres of the street, as the drawing has it, and the open hand.
        /// </summary>
        internal static MoveDef Swing(this MoveDef m, int frame, Pose body, float x, float y, float ahead, float up, float nx, float ny, Ease e = Ease.OutQuad) =>
            m.Key(frame, body.HandF(x, y).Blade(NagiMoves.Aim(x, y, ahead, up)).HandN(nx, ny), e).Extend(frame, NagiMoves.Out(x, y, ahead, up), e);
    }
}
