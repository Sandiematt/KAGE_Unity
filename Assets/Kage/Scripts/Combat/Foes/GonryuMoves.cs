using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Gonryu's normal moves, and the poses his abilities (<see cref="GonryuAbilities"/>) share with them. The move sheet is docs/act3-sprite-moves/gonryu.md: his drawings
    /// and his effects are made from it.
    /// <para>"The Shut Gate", his first phase: squared up, the gate's bar level before him in both hands. He holds the road at the end of it.</para>
    /// <list type="table">
    /// <item><term>P or S, or either with forward</term><description>Keep Off: the end of the bar into the breastbone. S after it sweeps the deck.</description></item>
    /// <item><term>P, K or S with down</term><description>Mind the Step: the bar round along the stones.</description></item>
    /// <item><term>K</term><description>Doorstep: a heel on his foot and the bar's short end.</description></item>
    /// <item><term>S or P + up</term><description>No Way Over: the front end ripped up. Against a jump.</description></item>
    /// </list>
    /// <para>"The Broken Gate", his second: the boards are off, the bar lies behind his neck, and every blow is swung at arm's length out of it. No move of the first phase is
    /// left, so each begins and ends in the stance he is drawn in (<see cref="GonryuAbilities.Broken"/>).</para>
    /// <list type="table">
    /// <item><term>P or S, or either with forward</term><description>Off the Hinges: level through everything ahead. K after it brings it back at the head.</description></item>
    /// <item><term>K, or P, K or S with down</term><description>Open Hand: the empty hand, clawed.</description></item>
    /// <item><term>S or P + up</term><description>Torn Out: dragged up from behind him into the sky.</description></item>
    /// </list>
    /// He has no throw, no jump and no roll: he is as heavy as what he keeps.
    /// </summary>
    public sealed class GonryuMoves : FoeMoves
    {
        public readonly MoveDef keepOff, step, over, hinge, hingeBack, tornOut;

        /// <summary>Metres from the guard to the end of the bar, before his scale: 3.2 m of the street from his hips with both arms behind it.</summary>
        public const float BladeLength = 1.50f;
        /// <summary>How far the bar runs on through his hands when it bars the road (<see cref="GonryuAbilities.TollBar"/>): 3.7 m, and nothing else of his goes so far.</summary>
        public const float TollSlide = 0.30f;

        internal static readonly HitPoint[] Bar = { HitPoint.Blade };

        // ---------------------------------------------------------------- the body. A pose is made new each time: two keys never share one.
        internal static Pose P() => new Pose();
        /// <summary>Both hands on the bar.</summary>
        internal static Pose Two(Pose p, float x, float y, float blade, float slide = 0f)
        {
            p.HandF(x, y).Blade(blade).Grip();
            return slide != 0f ? p.ShaftSlide(slide) : p;
        }
        /// <summary>One hand at the end of it, the other wherever it helps him.</summary>
        internal static Pose One(Pose p, float x, float y, float blade, float nx, float ny, float turned = 0f) => p.HandF(x, y).Blade(blade).HandN(nx, ny, turned);

        /// <summary>The stance of "The Shut Gate" (Fighter.SubBossStance), how every move of it begins and ends.</summary>
        internal static Pose Shut() => Two(P().Hip(-0.02f, -0.10f, 1f).Chest(-3f).Head(2f).Feet(0.36f, -0.34f), 0.33f, 1.07f, 3f);
        /// <summary>The stance of "The Broken Gate": the bar behind his neck, his free fist ahead of him.</summary>
        internal static Pose Open() => One(P().Hip(-0.05f, -0.10f, 4f).Chest(8f).Head(-5f).Feet(0.42f, -0.36f), -0.14f, 1.46f, 166f, 0.44f, 1.06f);
        /// <summary>Weight on the back foot.</summary>
        internal static Pose Coil() => P().Hip(-0.10f, -0.18f, 6f).Chest(8f).Head(-5f).Feet(0.34f, -0.38f);
        /// <summary>Behind a blow at chest height.</summary>
        internal static Pose Drive() => P().Hip(0.15f, -0.19f, -11f).Chest(-22f).Head(11f).Feet(0.50f, -0.36f);
        /// <summary>The same upright, for a bar that has to stay at the height of a head.</summary>
        internal static Pose Level() => P().Hip(0.12f, -0.12f, -8f).Chest(-14f).Head(7f).Feet(0.46f, -0.36f);
        /// <summary>At his full height.</summary>
        internal static Pose Tall() => P().Hip(-0.04f, -0.04f, 5f).Chest(11f).Head(-7f).Feet(0.32f, -0.32f);
        /// <summary>Down on the back leg, and sunk over the front one, for what goes along the deck.</summary>
        internal static Pose Low() => P().Hip(-0.08f, -0.33f, 3f).Chest(-14f).Head(10f).Feet(0.36f, -0.40f);
        internal static Pose Sunk() => P().Hip(0.13f, -0.38f, -10f).Chest(-32f).Head(18f).Feet(0.52f, -0.36f);
        /// <summary>Square and heavy, both feet planted.</summary>
        internal static Pose Planted() => P().Hip(-0.03f, -0.18f, 1f).Chest(-3f).Head(1f).Feet(0.38f, -0.40f);

        /// <summary>The builder he names (<see cref="CharacterDef.moveSet"/>).</summary>
        public static MoveSet Build(MoveSet family) => new GonryuMoves(family);

        public GonryuMoves(MoveSet family) : base(family)
        {
            // ---------------------------------------------------------------- The Shut Gate
            keepOff = new MoveDef(GonryuAbilities.KeepOff, "Keep Off", 66)
                .Key(10, Two(Coil(), -0.02f, 1.06f, 4f), Ease.OutQuad)
                .Key(21, Two(Coil(), -0.06f, 1.06f, 4f))
                .Key(24, Two(Drive(), 0.62f, 1.04f, 0f), Ease.OutExpo)
                .Key(29, Two(Drive(), 0.67f, 1.02f, 0f))
                .Key(38, Two(Drive(), 0.60f, 1.00f, 0f))
                .Key(66, Shut(), Ease.InOutQuad)
                .Travel(14, 23, 0.18f).Travel(42, 56, -0.14f)
                .Hit(24, 29, Bar, 6, HitLevel.Mid, new Vector2(4.6f, 0.3f), stun: 22, hitstop: 7, shake: 0.18f, radius: 0.09f, postureMul: 1.3f)
                .Vector(StrikeVector.Thrust).Segment(0.55f, 1f)
                .Gust(24, new Vector2(10f, 0f), 0.18f).Fx(23, 30, FxKind.TrailBlade).Fx(22, 22, FxKind.Dust).Sword().Cancel(44);

            step = new MoveDef(GonryuAbilities.MindTheStep, "Mind the Step", 64)
                .Key(10, Two(Low(), 0.08f, 0.76f, 170f), Ease.OutQuad)
                .Key(21, Two(Low(), 0.05f, 0.74f, 172f))
                .Key(24, Two(Sunk(), 0.60f, 0.55f, -10f), Ease.OutExpo)
                .Key(27, Two(Sunk(), 0.64f, 0.53f, -11f))
                .Key(30, Two(Sunk(), 0.52f, 0.50f, -12f), Ease.InCubic)
                .Key(39, Two(Sunk(), 0.48f, 0.50f, -11f))
                .Key(64, Shut(), Ease.InOutQuad)
                .Travel(14, 23, 0.16f).Travel(42, 56, -0.12f)
                .Hit(24, 30, Bar, 6, HitLevel.Low, new Vector2(1.6f, 0.4f), stun: 23, hitstop: 6, shake: 0.18f, radius: 0.09f, postureMul: 1.2f)
                .Vector(StrikeVector.Low)
                .Gust(24, new Vector2(9f, -3f), 0.18f).Fx(22, 31, FxKind.TrailBlade).Fx(24, 24, FxKind.Dust).Sword();

            over = new MoveDef(GonryuAbilities.NoWayOver, "No Way Over", 60)
                .Key(8, Two(Low(), 0.20f, 0.84f, -14f), Ease.OutQuad)
                .Key(17, Two(Low().Head(-8f), 0.17f, 0.82f, -15f))
                .Key(20, Two(Tall().Hip(0.08f, -0.08f, -1f).Chest(1f), 0.46f, 1.34f, 34f), Ease.OutExpo)
                .Key(26, Two(Tall().Hip(0.08f, -0.04f, 1f).Chest(7f), 0.34f, 1.70f, 70f))
                .Key(35, Two(Tall().Hip(0.07f, -0.04f, 1f).Chest(8f), 0.31f, 1.72f, 75f))
                .Key(60, Shut(), Ease.InOutQuad)
                .Travel(12, 19, 0.16f).Travel(38, 50, -0.14f)
                .Hit(20, 26, Bar, 7, HitLevel.Mid, new Vector2(1.6f, 5.6f), stun: 27, hitstop: 8, shake: 0.24f, launch: true, heavy: true, radius: 0.10f)
                .Vector(StrikeVector.Upward).Segment(0.32f, 1f)
                .Gust(20, new Vector2(4f, 9f), 0.18f).Fx(3, 3, FxKind.Glint).Fx(18, 27, FxKind.TrailBlade).Fx(20, 20, FxKind.Dust).Sword();

            // ---------------------------------------------------------------- The Broken Gate
            hinge = new MoveDef(GonryuAbilities.OffTheHinges, "Off the Hinges", 80)
                .Key(9, One(Coil(), -0.26f, 1.24f, 176f, 0.42f, 1.10f), Ease.OutQuad)
                .Key(19, One(Coil(), -0.30f, 1.20f, 178f, 0.40f, 1.10f))
                .Key(22, One(Drive(), 0.62f, 1.10f, 4f, -0.24f, 1.02f), Ease.OutExpo)
                .Key(25, One(Drive(), 0.67f, 1.07f, 0f, -0.28f, 1.00f))
                .Key(28, One(Drive(), 0.52f, 1.04f, -4f, -0.28f, 0.98f), Ease.InCubic)
                .Key(44, One(Drive().Chest(-28f), 0.10f, 1.02f, -26f, -0.26f, 0.98f), Ease.OutQuad)
                .Key(60, One(Coil(), -0.06f, 1.18f, 60f, 0.10f, 1.02f), Ease.InOutQuad)
                .Key(80, Open(), Ease.InOutQuad)
                .Travel(10, 21, 0.42f).Travel(50, 66, -0.12f)
                .Hit(22, 27, Bar, 8, HitLevel.Mid, new Vector2(3.0f, 0.4f), stun: 25, hitstop: 8, shake: 0.24f, heavy: true, radius: 0.10f, postureMul: 1.25f)
                .Vector(StrikeVector.Mid)
                .Gust(22, new Vector2(11f, 0f), 0.20f).Fx(20, 29, FxKind.TrailBlade).Fx(22, 22, FxKind.Dust).Sword().Cancel(33);

            hingeBack = new MoveDef(GonryuAbilities.BackAgain, "And Back Again", 76)
                .Key(10, One(Coil(), -0.16f, 1.16f, 192f, 0.34f, 1.18f), Ease.OutQuad)
                .Key(21, One(Coil(), -0.20f, 1.16f, 190f, 0.32f, 1.18f))
                .Key(24, One(Level(), 0.60f, 1.07f, 1f, -0.24f, 1.02f), Ease.OutExpo)
                .Key(29, One(Level(), 0.66f, 1.055f, 0f, -0.26f, 1.00f))
                .Key(42, One(Level().Chest(4f), 0.24f, 1.30f, 40f, -0.20f, 1.02f), Ease.OutQuad)
                .Key(76, Open(), Ease.InOutQuad)
                .Travel(12, 23, 0.30f).Travel(50, 64, -0.12f)
                .Hit(24, 29, Bar, 7, HitLevel.High, new Vector2(2.6f, 0.3f), stun: 24, hitstop: 8, shake: 0.22f, heavy: true, radius: GonryuAbilities.HeadBar)
                .Vector(StrikeVector.Mid)
                .Gust(24, new Vector2(10f, 1f), 0.18f).Fx(22, 30, FxKind.TrailBlade).Sword();

            tornOut = new MoveDef(GonryuAbilities.TornOut, "Torn Out", 74)
                .Key(8, One(Low(), -0.24f, 0.74f, 196f, 0.36f, 0.98f), Ease.OutQuad)
                .Key(17, One(Low(), -0.28f, 0.72f, 198f, 0.34f, 0.98f))
                .Key(20, One(Drive(), 0.52f, 0.80f, -4f, -0.18f, 0.96f), Ease.OutExpo)
                .Key(22, One(Drive().Chest(-8f), 0.52f, 1.08f, 26f, -0.20f, 0.96f), Ease.Linear)
                .Key(27, One(Tall().Hip(0.08f, -0.03f, 1f), 0.26f, 1.74f, 80f, -0.18f, 0.94f))
                .Key(46, One(Tall().Hip(0.05f, -0.03f, 2f), 0.12f, 1.76f, 102f, -0.12f, 0.96f))
                .Key(74, Open(), Ease.InOutQuad)
                .Travel(10, 19, 0.32f).Travel(48, 62, -0.12f)
                .Hit(20, 27, Bar, 8, HitLevel.Mid, new Vector2(1.6f, 6.0f), stun: 28, hitstop: 9, shake: 0.28f, launch: true, heavy: true, radius: 0.10f)
                .Vector(StrikeVector.Upward)
                .Gust(20, new Vector2(4f, 10f), 0.20f).Fx(3, 3, FxKind.Glint).Fx(18, 28, FxKind.TrailBlade).Fx(20, 20, FxKind.Dust).Sword();

            GonryuCues.Beats(keepOff, 21);
            GonryuCues.Beats(step, 21);
            GonryuCues.Beats(over, 17);
            GonryuCues.Beats(hinge, 19);
            GonryuCues.Beats(hingeBack, 21);
            GonryuCues.Beats(tornOut, 17);

            // the breast, then the ankle; the belly, then the head
            keepOff.chain[Btn.S] = step;
            hinge.chain[Btn.K] = hingeBack;
        }

        /// <summary>He is in "The Broken Gate". Until its entry begins the boards are still on him and his buttons play the moves of the first phase.</summary>
        static bool Settled(Fighter self) => self?.Phases != null && self.Phases.Index > 0 && self.Phases.InStance;
        static MoveDef Art(string id) => AbilityCatalog.Get(id)?.move;

        public override MoveDef Select(Btn b, int fwd, int dy, bool air, Fighter self)
        {
            if (air) return null;
            if (Settled(self)) return b switch
            {
                Btn.P or Btn.S => dy > 0 ? tornOut : dy < 0 ? Art(GonryuAbilities.OpenHand) : hinge,
                Btn.K => Art(GonryuAbilities.OpenHand),
                _ => null,
            };
            return b switch
            {
                Btn.P or Btn.S => dy > 0 ? over : dy < 0 ? step : keepOff,
                Btn.K => dy < 0 ? step : Art(GonryuAbilities.Doorstep),
                _ => null,
            };
        }

        public override IEnumerable<MoveDef> Own => new[] { keepOff, step, over, hinge, hingeBack, tornOut };

        internal override AttackPattern[] Book(AiTuning t) => Book(t, 0);

        internal override AttackPattern[] Book(AiTuning t, int phase) => phase == 0
            ? new[]
            {
                // one blow from the end of the bar, and he looks at what it did
                new AttackPattern("keep off", Off, new PatternStep(Btn.P)),
                new AttackPattern("keep off, mind the step", OffStep, new PatternStep(Btn.P), AttackPatterns.Link(Btn.S, PatternResult.Block)),
                new AttackPattern("mind the step", Step, new PatternStep(Btn.S, vertical: -1)),
                new AttackPattern("doorstep", Door, new PatternStep(Btn.K)),
                new AttackPattern("anti-air", t.antiAir, new PatternStep(Btn.S, vertical: 1, gate: PatternGate.Airborne)),
                new AttackPattern("punish", Punish, new PatternStep(Btn.P, gate: PatternGate.Recovering)),
                new AttackPattern("punish close", t.opening, new PatternStep(Btn.K, gate: PatternGate.Recovering)),
                new AttackPattern("wake", t.wake, new PatternStep(Btn.S, vertical: -1, gate: PatternGate.Down)),
            }
            : new[]
            {
                new AttackPattern("off the hinges", Hinge, new PatternStep(Btn.P)),
                new AttackPattern("there and back", Both, new PatternStep(Btn.P), AttackPatterns.Link(Btn.K)),
                new AttackPattern("open hand", Hand, new PatternStep(Btn.K)),
                new AttackPattern("anti-air", t.antiAir, new PatternStep(Btn.S, vertical: 1, gate: PatternGate.Airborne)),
                new AttackPattern("punish", Punish, new PatternStep(Btn.P, gate: PatternGate.Recovering), AttackPatterns.Link(Btn.K, PatternResult.Hit)),
                new AttackPattern("punish close", t.opening, new PatternStep(Btn.K, gate: PatternGate.Recovering)),
                new AttackPattern("wake", t.wake, new PatternStep(Btn.P, gate: PatternGate.Down)),
            };

        // weight, furthest distance in metres, cooldown in frames
        static readonly AiTuning.PatternBand Off = new(3f, 3.1f, 60) { near = 1.5f }, OffStep = new(2f, 2.9f, 110) { near = 1.5f }, Step = new(2f, 2.9f, 100) { near = 0.9f },
            Door = new(2f, 1.15f, 90), Punish = new(4f, 3.0f, 40) { near = 1.4f },
            Hinge = new(3f, 3.0f, 60) { near = 0.8f }, Both = new(2.5f, 2.9f, 100) { near = 0.8f }, Hand = new(2f, 1.2f, 80);
    }
}
