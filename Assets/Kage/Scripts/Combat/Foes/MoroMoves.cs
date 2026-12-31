using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Moro's normal moves, and the poses his abilities (<see cref="MoroAbilities"/>) share with them. The move sheet is docs/act3-sprite-moves/moro.md: his drawings and his effects are made from it.
    /// <para>
    /// His weapon is a line. On the skeleton it is a straight one from his hand to the copper at its end (<see cref="Cast"/>), as long as it has to be: it pays out of the pipe on his arm. The drawing bends
    /// it, and what strikes is where the copper is.
    /// </para>
    /// <para>"Live Line", his first phase: bowed, one line at a time.</para>
    /// <list type="table">
    /// <item><term>P or S, or either with forward</term><description>Tap: the copper into the ribs.</description></item>
    /// <item><term>P, K or S with down</term><description>Trip Wire: round along the deck. It lies on what is live there.</description></item>
    /// <item><term>K</term><description>Pipe Elbow.</description></item>
    /// <item><term>S or P + up</term><description>Call It In: the great arm thrown up. Against a jump.</description></item>
    /// </list>
    /// <para>"Short Circuit", his second: both lines. No move of the first phase is left, so each begins and ends in the stance he is drawn in (<see cref="MoroAbilities.Circuit"/>).</para>
    /// <list type="table">
    /// <item><term>P or S, or either with forward</term><description>Crossover: both lines thrown across each other.</description></item>
    /// <item><term>K, or P, K or S with down</term><description>Kick the Breaker: a clog at the shins.</description></item>
    /// <item><term>S or P + up</term><description>Overhead Line: both coppers up.</description></item>
    /// </list>
    /// He has no throw, no jump and no roll.
    /// </summary>
    public sealed class MoroMoves : FoeMoves
    {
        public readonly MoveDef tap, tripWire, callItIn, crossover, overheadLine;

        /// <summary>The copper alone, metres before his scale: what his hand holds when no line is out.</summary>
        public const float BladeLength = 0.42f;
        /// <summary>From the wrist to where the hit line is measured from, along it.</summary>
        internal const float Guard = 0.10f;

        internal static readonly HitPoint[] Line = { HitPoint.Blade };
        /// <summary>A blow with something beside the one line: the other line, or the current (<see cref="Also"/>).</summary>
        internal static readonly HitPoint[] Both = { HitPoint.Blade, HitPoint.Ring };

        // ---------------------------------------------------------------- the body. A pose is made new each time: two keys never share one.
        internal static Pose P() => new Pose();
        /// <summary>The great arm to a place, the small one to another, and the copper held at an angle.</summary>
        internal static Pose Hands(Pose p, float x, float y, float copper, float nx, float ny, float turned = 0f) => p.HandF(x, y).Blade(copper).HandN(nx, ny, turned);

        /// <summary>The stance of "Live Line" (Fighter.SubBossStance): the great arm hangs, the small hand holds the end of the sleeping line.</summary>
        internal static Pose Slack() => Hands(P().Hip(-0.04f, -0.14f, -4f).Chest(-22f).Head(16f).Feet(0.34f, -0.34f), 0.42f, 0.58f, -34f, 0.44f, 1.08f, 30f);
        /// <summary>The stance of "Short Circuit": low and long, the great fist by the deck, the small arm up with the second line over him.</summary>
        internal static Pose Reared() => Hands(P().Hip(-0.02f, -0.20f, -6f).Chest(-26f).Head(20f).Feet(0.46f, -0.40f), 0.60f, 0.44f, -20f, 0.24f, 1.62f, 60f);
        /// <summary>Weight on the back foot.</summary>
        internal static Pose Coil() => P().Hip(-0.12f, -0.20f, 6f).Chest(4f).Head(0f).Feet(0.34f, -0.38f);
        /// <summary>Behind a blow at chest height.</summary>
        internal static Pose Drive() => P().Hip(0.14f, -0.22f, -12f).Chest(-26f).Head(16f).Feet(0.48f, -0.38f);
        /// <summary>The same with his back straighter, for what has to stay at the height of a head.</summary>
        internal static Pose Level() => P().Hip(0.10f, -0.15f, -8f).Chest(-16f).Head(10f).Feet(0.46f, -0.36f);
        /// <summary>At his full height, which he seldom shows.</summary>
        internal static Pose Tall() => P().Hip(-0.06f, -0.05f, 6f).Chest(10f).Head(-6f).Feet(0.32f, -0.34f);
        /// <summary>Down on the back leg, and sunk over the front one, for what goes along the deck.</summary>
        internal static Pose Low() => P().Hip(-0.08f, -0.34f, 2f).Chest(-14f).Head(12f).Feet(0.36f, -0.42f);
        internal static Pose Sunk() => P().Hip(0.13f, -0.40f, -12f).Chest(-34f).Head(22f).Feet(0.50f, -0.40f);

        /// <summary>The angle and the length of a line from a wrist (body metres) to where the copper is, <paramref name="ahead"/> and <paramref name="up"/> in metres of the street.</summary>
        static (float angle, float metres) Way(float x, float y, float ahead, float up)
        {
            var d = new Vector2(ahead / Moro.BodyScale - x, up / Moro.BodyScale - y);
            return (Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, d.magnitude);
        }

        /// <summary>The builder he names (<see cref="CharacterDef.moveSet"/>).</summary>
        public static MoveSet Build(MoveSet family) => new MoroMoves(family);

        public MoroMoves(MoveSet family) : base(family)
        {
            // ---------------------------------------------------------------- Live Line
            tap = new MoveDef(MoroAbilities.Tap, "Tap", 60)
                .Cast(9, Coil(), -0.22f, 0.96f, 0.60f, 0.90f, 0.40f, 1.10f, Ease.OutQuad)
                .Cast(19, Coil(), -0.26f, 0.98f, 0.55f, 0.92f, 0.40f, 1.10f)
                .Cast(22, Drive(), 0.64f, 0.94f, 2.70f, 1.22f, -0.12f, 0.96f, Ease.OutExpo)
                .Cast(26, Drive(), 0.68f, 0.94f, 2.85f, 1.20f, -0.14f, 0.96f)
                .Cast(34, Drive(), 0.60f, 0.84f, 2.20f, 0.70f, -0.12f, 0.96f)
                .Home(60, Slack())
                .Travel(14, 21, 0.16f).Travel(36, 50, -0.12f)
                .Hit(22, 26, Line, 6, HitLevel.Mid, new Vector2(2.4f, 0.3f), stun: 22, hitstop: 7, shake: 0.18f, radius: 0.08f)
                .Vector(StrikeVector.Thrust).Segment(0.45f, 1f)
                .Gust(22, new Vector2(9f, 0f), 0.16f).Fx(21, 27, FxKind.TrailBlade).Fx(21, 21, FxKind.Dust).Sword().Cancel(38);

            tripWire = new MoveDef(MoroAbilities.TripWire, "Trip Wire", 66)
                .Cast(11, Low(), -0.24f, 0.62f, -1.90f, 0.10f, 0.34f, 1.00f, Ease.OutQuad)
                .Cast(23, Low(), -0.27f, 0.60f, -2.20f, 0.10f, 0.34f, 1.00f)
                .Cast(26, Sunk(), 0.62f, 0.44f, 2.60f, 0.20f, -0.20f, 0.84f, Ease.OutExpo)
                .Cast(31, Sunk(), 0.66f, 0.42f, 2.65f, 0.18f, -0.22f, 0.82f)
                .Cast(42, Sunk(), 0.60f, 0.42f, 2.30f, 0.10f, -0.16f, 0.84f)
                .Home(66, Slack())
                .Travel(16, 25, 0.12f).Travel(46, 58, -0.10f)
                .Hit(26, 31, Line, 6, HitLevel.Low, new Vector2(1.6f, 0.4f), stun: 23, hitstop: 6, shake: 0.18f, radius: 0.08f, postureMul: 1.2f)
                .Vector(StrikeVector.Low).Segment(0.2f, 1f)
                .Grounds(1.1f, 2.6f)
                .Gust(26, new Vector2(9f, -3f), 0.18f).Fx(24, 32, FxKind.TrailBlade).Fx(26, 26, FxKind.Dust).Sword();

            callItIn = new MoveDef(MoroAbilities.CallItIn, "Call It In", 64)
                .Cast(8, Low().Head(-4f), 0.02f, 0.52f, 0.30f, 0.12f, 0.36f, 1.06f, Ease.OutQuad)
                .Cast(17, Low().Head(-6f), -0.02f, 0.50f, 0.25f, 0.12f, 0.36f, 1.06f)
                .Cast(20, Tall().Hip(0.08f, -0.10f, -2f).Chest(0f), 0.56f, 1.10f, 1.45f, 3.25f, -0.14f, 0.98f, Ease.OutExpo)
                .Cast(26, Tall().Hip(0.08f, -0.05f, 2f).Chest(6f), 0.42f, 1.68f, 0.95f, 4.20f, -0.18f, 0.96f)
                .Cast(38, Tall().Hip(0.07f, -0.05f, 2f).Chest(7f), 0.38f, 1.70f, 0.85f, 3.30f, -0.18f, 0.96f)
                .Home(64, Slack())
                .Travel(12, 19, 0.14f).Travel(42, 54, -0.12f)
                .Hit(20, 26, Line, 7, HitLevel.Mid, new Vector2(1.6f, 5.6f), stun: 27, hitstop: 8, shake: 0.24f, launch: true, heavy: true, radius: 0.10f)
                .Vector(StrikeVector.Upward)
                .Gust(20, new Vector2(4f, 9f), 0.18f).Fx(3, 3, FxKind.Glint).Fx(18, 27, FxKind.TrailBlade).Fx(20, 20, FxKind.Dust).Sword();

            // ---------------------------------------------------------------- Short Circuit
            crossover = new MoveDef(MoroAbilities.Crossover, "Crossover", 84)
                .Cast(10, Coil(), 0.10f, 1.14f, 0.50f, 2.30f, 0.34f, 1.06f, Ease.OutQuad)
                .Cast(21, Coil(), 0.06f, 1.16f, 0.35f, 2.40f, 0.36f, 1.04f)
                .Cast(24, Drive(), 0.66f, 0.96f, 2.60f, 0.90f, 0.40f, 1.18f, Ease.OutExpo)
                .Cast(30, Drive(), 0.62f, 0.86f, 2.70f, 0.80f, 0.42f, 1.24f)
                .Cast(42, Drive(), 0.52f, 0.72f, 1.90f, 0.12f, 0.24f, 1.20f)
                .Home(84, Reared())
                .Travel(12, 23, 0.26f).Travel(48, 64, -0.14f)
                .Hit(24, 30, Both, 8, HitLevel.Mid, new Vector2(3.0f, 0.4f), stun: 25, hitstop: 8, shake: 0.24f, heavy: true, radius: 0.09f, postureMul: 1.25f)
                .Vector(StrikeVector.Mid).Segment(0.30f, 1f).Also(1.35f, 1.00f, 2.60f, 1.55f)
                .Gust(24, new Vector2(11f, 0f), 0.20f).Fx(22, 31, FxKind.TrailBlade).Fx(24, 24, FxKind.Dust).Sword().Cancel(44);

            overheadLine = new MoveDef(MoroAbilities.OverheadLine, "Overhead Line", 66)
                .Cast(8, Low().Head(-6f), 0.10f, 0.52f, 0.60f, 0.20f, 0.30f, 0.62f, Ease.OutQuad)
                .Cast(17, Low().Head(-8f), 0.06f, 0.50f, 0.55f, 0.18f, 0.28f, 0.60f)
                .Cast(20, Tall().Hip(0.08f, -0.10f, -2f).Chest(0f), 0.56f, 1.14f, 1.95f, 2.88f, 0.42f, 1.22f, Ease.OutExpo)
                .Cast(27, Tall().Hip(0.06f, -0.05f, 2f).Chest(6f), 0.44f, 1.62f, 1.55f, 3.95f, 0.30f, 1.66f)
                .Cast(42, Tall().Hip(0.05f, -0.05f, 2f).Chest(6f), 0.38f, 1.66f, 1.20f, 3.55f, 0.26f, 1.68f)
                .Home(66, Reared())
                .Travel(12, 19, 0.16f).Travel(46, 58, -0.12f)
                .Hit(20, 27, Both, 6, HitLevel.Mid, new Vector2(1.6f, 6.0f), stun: 28, hitstop: 9, shake: 0.26f, launch: true, heavy: true, radius: 0.10f)
                .Vector(StrikeVector.Upward).Also(0.75f, 2.00f, 1.05f, 3.80f)
                .Gust(20, new Vector2(4f, 10f), 0.20f).Fx(3, 3, FxKind.Glint).Fx(18, 28, FxKind.TrailBlade).Sword();

            GonryuCues.Beats(tap, 19);
            GonryuCues.Beats(tripWire, 23);
            GonryuCues.Beats(callItIn, 17);
            GonryuCues.Beats(crossover, 21);
            GonryuCues.Beats(overheadLine, 17);

            // the ribs, then the feet
            tap.chain[Btn.S] = tripWire;
        }

        /// <summary>He is in "Short Circuit". Until its entry begins the hank is still on his back and his buttons play the moves of the first phase.</summary>
        static bool Settled(Fighter self) => self?.Phases != null && self.Phases.Index > 0 && self.Phases.InStance;
        static MoveDef Art(string id) => AbilityCatalog.Get(id)?.move;

        public override MoveDef Select(Btn b, int fwd, int dy, bool air, Fighter self)
        {
            if (air) return null;
            if (Settled(self)) return b switch
            {
                Btn.P or Btn.S => dy > 0 ? overheadLine : dy < 0 ? Art(MoroAbilities.Breaker) : crossover,
                Btn.K => Art(MoroAbilities.Breaker),
                _ => null,
            };
            return b switch
            {
                Btn.P or Btn.S => dy > 0 ? callItIn : dy < 0 ? tripWire : tap,
                Btn.K => dy < 0 ? tripWire : Art(MoroAbilities.PipeElbow),
                _ => null,
            };
        }

        public override IEnumerable<MoveDef> Own => new[] { tap, tripWire, callItIn, crossover, overheadLine };

        internal override AttackPattern[] Book(AiTuning t) => Book(t, 0);

        internal override AttackPattern[] Book(AiTuning t, int phase) => phase == 0
            ? new[]
            {
                // one line at a time, and he looks at what it did
                new AttackPattern("tap", Taps, new PatternStep(Btn.P)),
                new AttackPattern("tap, trip wire", TapTrip, new PatternStep(Btn.P), AttackPatterns.Link(Btn.S, PatternResult.Block)),
                new AttackPattern("trip wire", Trips, new PatternStep(Btn.S, vertical: -1)),
                new AttackPattern("pipe elbow", Elbow, new PatternStep(Btn.K)),
                new AttackPattern("anti-air", t.antiAir, new PatternStep(Btn.S, vertical: 1, gate: PatternGate.Airborne)),
                new AttackPattern("punish", Punish, new PatternStep(Btn.P, gate: PatternGate.Recovering)),
                new AttackPattern("punish close", t.opening, new PatternStep(Btn.K, gate: PatternGate.Recovering)),
                new AttackPattern("wake", t.wake, new PatternStep(Btn.S, vertical: -1, gate: PatternGate.Down)),
            }
            : new[]
            {
                new AttackPattern("crossover", Crosses, new PatternStep(Btn.P)),
                new AttackPattern("kick the breaker", Kicks, new PatternStep(Btn.K)),
                new AttackPattern("anti-air", t.antiAir, new PatternStep(Btn.S, vertical: 1, gate: PatternGate.Airborne)),
                new AttackPattern("punish", Punish, new PatternStep(Btn.P, gate: PatternGate.Recovering)),
                new AttackPattern("punish close", t.opening, new PatternStep(Btn.K, gate: PatternGate.Recovering)),
                new AttackPattern("wake", t.wake, new PatternStep(Btn.P, gate: PatternGate.Down)),
            };

        // weight, furthest distance in metres, cooldown in frames
        static readonly AiTuning.PatternBand Taps = new(3f, 2.8f, 60) { near = 1.3f }, TapTrip = new(2f, 2.6f, 110) { near = 1.3f }, Trips = new(2f, 2.6f, 100) { near = 0.8f },
            Elbow = new(2f, 1.1f, 90), Punish = new(4f, 2.7f, 40) { near = 1.2f }, Crosses = new(3f, 2.7f, 60) { near = 1.1f }, Kicks = new(2f, 1.2f, 80);

        internal static float Out(float x, float y, float ahead, float up) => Way(x, y, ahead, up).metres - Guard - BladeLength;
        internal static float Aim(float x, float y, float ahead, float up) => Way(x, y, ahead, up).angle;
    }

    /// <summary>How Moro's moves are written: where the hand is, and where the copper is.</summary>
    static class MoroLines
    {
        /// <summary>
        /// A key with a line out: the great hand at (<paramref name="x"/>, <paramref name="y"/>) in the metres of his body, the copper <paramref name="ahead"/> of his feet and <paramref name="up"/> in metres
        /// of the street, as the drawing has it, and the small hand.
        /// </summary>
        internal static MoveDef Cast(this MoveDef m, int frame, Pose body, float x, float y, float ahead, float up, float nx, float ny, Ease e = Ease.OutQuad) =>
            m.Key(frame, body.HandF(x, y).Blade(MoroMoves.Aim(x, y, ahead, up)).HandN(nx, ny), e).Extend(frame, MoroMoves.Out(x, y, ahead, up), e);

        /// <summary>A key with nothing out but the copper in his hand.</summary>
        internal static MoveDef Hold(this MoveDef m, int frame, Pose pose, Ease e = Ease.OutQuad) => m.Key(frame, pose, e).Extend(frame, 0f, e);

        /// <summary>The last key: back in a stance, the line paid in again.</summary>
        internal static MoveDef Home(this MoveDef m, int frame, Pose stance) => m.Hold(frame, stance, Ease.InOutQuad);

        /// <summary>
        /// What the blow just added strikes with beside the line of the great hand: the other line, or the current, from one place to another in metres of the street ahead of his feet. One window and
        /// one hit log, so nobody is struck twice by it. Needs <see cref="MoroMoves.Both"/>.
        /// </summary>
        internal static MoveDef Also(this MoveDef m, float fromX, float fromY, float toX, float toY)
        {
            var (from, to) = (new Vector2(fromX, fromY), new Vector2(toX, toY));
            m.hits[m.hits.Count - 1].line = _ => (from, to);
            return m;
        }

        /// <summary>
        /// The blow just added lays the line on the deck between these places, metres ahead of him. If the deck is live there, the current goes home on the frame before it strikes, and the blow never
        /// comes (<see cref="MoroFloor.Ground"/>).
        /// </summary>
        internal static MoveDef Grounds(this MoveDef m, float near, float far) => m.Step(m.hits[m.hits.Count - 1].from - 1, f => MoroFloor.Of(f)?.Ground(near, far));

        /// <summary>From <paramref name="frame"/> a stretch lies marked between these places. The line is home on <paramref name="home"/>, and it goes live <see cref="MoroFloor.Warns"/> frames after.</summary>
        internal static MoveDef Lays(this MoveDef m, int frame, int home, float near, float far) =>
            m.Step(frame, f => MoroFloor.Of(f)?.Mark(near, far, home)).Step(home, f => MoroFloor.Of(f)?.Laid());
    }
}
