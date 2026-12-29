using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Sayo's normal moves (docs/act2-sprite-moves/sayo.md, docs/foe-move-sets.md). She has two hands, and a phase for each.
    /// <para>
    /// <b>The count.</b> Everything she does is counted in <see cref="Count"/> frames. In "Quiet Hand" the sword is in its scabbard, and before it leaves her
    /// thumb pushes the guard open: a click and a sliver of light. The cut lands <see cref="Count"/> frames after the click, whatever came before it. She may stand
    /// with her hand over the grip for a blink or for most of a second: the pause says nothing, the click never lies. In "Second Hand" the sword is out, and the
    /// scabbard tapped on its spine is the click. The blows inside a string are the same count apart, and where one is held longer it is tapped again.
    /// </para>
    /// <para>"Quiet Hand", her first phase: one draw at a time, and the sword goes home after it.</para>
    /// <list type="table">
    /// <item><term>P</term><description>Grip Strike: the sheathed sword rammed grip first. No click, because no steel leaves.</description></item>
    /// <item><term>S</term><description>First Draw: from the scabbard level through his middle. S again: Low Return, back across his shins.</description></item>
    /// <item><term>S + back</term><description>Slow Hand. <b>S + forward</b> Dash Cut, the lunge. <b>S + up</b> Rising Cut, against a jump.</description></item>
    /// <item><term>K, K or S + down</term><description>Mist Sweep. <b>K + back</b> Fading Step, out of reach with her hand on the grip.</description></item>
    /// <item><term>P + forward</term><description>Scabbard Throw, on a Kage who holds his guard against her. <b>P + back</b> Overhead.</description></item>
    /// </list>
    /// <para>"Second Hand": the sword stays out and high, and the scabbard is her other weapon. Strings that change height, and the hand changes with them.</para>
    /// <list type="table">
    /// <item><term>P</term><description>Butt Strike: the end of the scabbard into his chest.</description></item>
    /// <item><term>S</term><description>Second Cut: down through his shoulder. The lunge, S + forward, is Quiet Pierce, and S + up is Moonrise.</description></item>
    /// <item><term>K, K or S + down</term><description>Hook and Fall: the scabbard behind his knee, then the sword on his head.</description></item>
    /// <item><term>P + forward or back</term><description>Falling Moon. She has no throw now: both her hands are full.</description></item>
    /// </list>
    /// The moves with an ability id are in <see cref="SayoAbilities"/>. She has nothing in the air.
    /// </summary>
    public class SayoMoves : FoeMoves
    {
        /// <summary>Frames of her moves from the click (or the tap) to the cut, and from one blow of a string to the next.</summary>
        public const int Count = 18;

        internal static readonly HitPoint[] Blade = { HitPoint.Blade }, Hilt = { HitPoint.Hilt };
        /// <summary>The scabbard in her left hand, and the fist round it for a Kage who stands inside it. The first point is the one measured against the drawing.</summary>
        internal static readonly HitPoint[] Saya = { HitPoint.BladeN, HitPoint.Fist };
        internal static readonly HitPoint[] Both = { HitPoint.Blade, HitPoint.BladeN };

        // ---------------------------------------------------------------------------------------------- Quiet Hand: the sword in its scabbard
        static Pose P() => new Pose();
        /// <summary>Her stance between moves (Fighter.SubBossStance): the sheathed blade runs back from the grip, the left hand is on the scabbard's mouth.</summary>
        internal static Pose Quiet() => P().Hip(-0.04f, -0.13f, 2f).Chest(-4f).Head(3f).Feet(0.28f, -0.28f).HandF(0.24f, 0.79f).Blade(-148f).HandN(0.10f, 0.78f);
        /// <summary>The hand closed on the grip, the hips wound back: every draw but the low one comes out of this one picture.</summary>
        internal static Pose Coil() => P().Hip(-0.08f, -0.20f, 6f).Chest(-14f).Head(9f).Feet(0.32f, -0.36f).HandF(0.17f, 0.78f).Blade(-152f).HandN(0.07f, 0.78f);
        /// <summary>The same, sunk on the back heel: the low draw.</summary>
        internal static Pose Sunk() => P().Hip(-0.10f, -0.33f, 7f).Chest(-20f).Head(14f).Feet(0.36f, -0.38f).HandF(0.12f, 0.58f).Blade(-160f).HandN(0.03f, 0.58f);
        /// <summary>A cut with the arm out, the left hand pulling the scabbard back past her hip.</summary>
        internal static Pose Drawn(float x, float y, float blade, float lean = -16f, float drop = -0.17f, float hip = 0.09f) => P().Hip(hip, drop, lean * .4f).Chest(lean).Head(-lean * .6f)
            .Feet(0.44f, -0.32f).HandF(x, y).Blade(blade).HandN(-0.16f, 0.80f);
        /// <summary>The cut is over: the point low in front of her, the scabbard back. A link starts here with the blade still out.</summary>
        internal static Pose Spent() => Drawn(0.42f, 0.72f, -24f, -12f);
        /// <summary>The point turned back to the scabbard's mouth: the way home of every draw.</summary>
        internal static Pose Homing() => P().Hip(-0.01f, -0.16f, 0f).Chest(-8f).Head(8f).Feet(0.34f, -0.31f).HandF(0.40f, 0.92f).Blade(-164f).HandN(0.08f, 0.80f);

        // ---------------------------------------------------------------------------------------------- Second Hand: the sword out, the scabbard in the left hand
        /// <summary>How every move of the second phase begins and ends: the right hand high behind her head with the blade rising forward over it, the scabbard hanging ahead of her at the belt.</summary>
        internal static Pose Second() => P().Hip(-0.03f, -0.10f, 3f).Chest(4f).Head(-3f).Feet(0.30f, -0.30f).HandF(-0.14f, 1.40f).Blade(30f).HandN(0.32f, 0.96f).BladeN(-64f);
        /// <summary>The blade gone back past upright, and the scabbard come up from below to its spine: the tap.</summary>
        internal static Pose Tapped() => P().Hip(-0.07f, -0.15f, 6f).Chest(8f).Head(-4f).Feet(0.30f, -0.34f).HandF(0.02f, 1.36f).Blade(112f).HandN(0.14f, 1.30f).BladeN(150f);
        /// <summary>A forward step into a blow of either hand.</summary>
        internal static Pose Into(float lean = -16f, float drop = -0.17f, float hip = 0.10f) => P().Hip(hip, drop, lean * .4f).Chest(lean).Head(-lean * .6f).Feet(0.44f, -0.32f);
        /// <summary>The sword held up out of the way while the scabbard works.</summary>
        internal static Pose Kept(Pose p) => p.HandF(-0.08f, 1.34f).Blade(130f);

        public static readonly MoveDef FirstDraw, LowReturn, GripStrike, SecondCut, ButtStrike, ScabbardThrow, ScabbardMiss, FadingStep;

        static SayoMoves()
        {
            // ---------------------------------------------------------------- Quiet Hand
            FirstDraw = SayoAbilities.New("sayo.firstDraw", "First Draw", 54)
                .Key(4, Coil(), Ease.OutQuad).Key(20, Coil())
                .Key(22, Drawn(0.40f, 0.94f, -6f), Ease.OutExpo).Key(23, Drawn(0.40f, 0.94f, -6f))
                .Key(25, Drawn(0.47f, 0.97f, 1f, -18f), Ease.InCubic).Key(30, Spent(), Ease.OutQuad).Key(34, Spent())
                .Key(44, Homing(), Ease.InOutQuad).Key(54, Quiet(), Ease.InOutQuad)
                .Travel(16, 22, .24f).Travel(38, 50, -.24f)
                .Hit(22, 25, Blade, 5, HitLevel.Mid, new Vector2(1.2f, 0f), stun: 15, hitstop: 5, shake: 0.09f, radius: 0.10f).Vector(StrikeVector.Mid)
                .Clicks(4).Beat(22, SayoAbilities.Cut).Beat(48, SayoAbilities.Home).Sword().Cancel(26);

            // Never a first blow: it goes on from First Draw or Pocket Cuts, with the blade already out.
            LowReturn = SayoAbilities.New("sayo.lowReturn", "Low Return", 46)
                .Key(6, Drawn(0.30f, 0.62f, 16f, -20f, -0.28f, 0.02f), Ease.OutQuad).Key(12, Drawn(0.28f, 0.60f, 18f, -20f, -0.30f, 0.01f))
                .Key(14, Drawn(0.42f, 0.44f, -16f, -30f, -0.36f, 0.10f), Ease.OutExpo).Key(15, Drawn(0.42f, 0.44f, -16f, -30f, -0.36f, 0.10f))
                .Key(17, Drawn(0.48f, 0.42f, -12f, -32f, -0.37f, 0.12f), Ease.InCubic).Key(25, Spent(), Ease.OutQuad)
                .Key(36, Homing(), Ease.InOutQuad).Key(46, Quiet(), Ease.InOutQuad)
                .Travel(8, 14, .16f).Travel(28, 42, -.16f)
                .Hit(14, 17, Blade, 6, HitLevel.Low, new Vector2(1.4f, 0f), stun: 20, hitstop: 5, shake: 0.10f, radius: 0.12f).Vector(StrikeVector.Low)
                .Beat(4, SayoAbilities.Dip).Beat(14, SayoAbilities.Cut).Beat(40, SayoAbilities.Home).Sword();

            GripStrike = SayoAbilities.New("sayo.gripStrike", "Grip Strike", 44)
                .Key(5, Rammed(-0.02f, 0.92f, 8f, -0.20f), Ease.OutQuad).Key(17, Rammed(-0.04f, 0.92f, 9f, -0.21f))
                .Key(19, Rammed(0.63f, 0.97f, -16f, -0.17f), Ease.OutExpo).Key(20, Rammed(0.63f, 0.97f, -16f, -0.17f)).Key(22, Rammed(0.66f, 1.00f, -20f, -0.17f), Ease.OutQuad).Key(27, Rammed(0.50f, 0.96f, -16f, -0.17f))
                .Key(44, Quiet(), Ease.InOutQuad)
                .Travel(12, 19, .24f).Travel(28, 40, -.20f)
                .Hit(19, 22, Hilt, 4, HitLevel.Mid, new Vector2(0.8f, 0f), stun: 17, hitstop: 5, shake: 0.09f, radius: 0.13f).Vector(StrikeVector.Thrust)
                .Beat(4, SayoAbilities.Gather).Beat(19, SayoAbilities.Cut).Beat(38, SayoAbilities.Home).Cancel(26);

            // Both hands leave the sword: the one thing she does without a click that no guard stops. The scabbard goes behind his neck and her hip under him.
            ScabbardMiss = new MoveDef("sayo.scabbardThrow.miss", "Scabbard Throw", 70)
                .Key(6, Open(-0.02f, 1.02f), Ease.OutQuad).Key(20, Open(-0.03f, 1.04f)).Key(23, Open(0.46f, 1.14f, -18f), Ease.OutExpo).Key(34, Open(0.44f, 1.08f, -20f)).Key(46, Open(0.20f, 0.90f, -14f), Ease.InOutQuad)
                .Key(70, Quiet(), Ease.InOutQuad)
                .Travel(14, 22, .22f).Travel(46, 62, -.22f);
            ScabbardThrow = SayoAbilities.New("sayo.scabbardThrow", "Scabbard Throw", 70)
                .Key(6, Open(-0.02f, 1.02f), Ease.OutQuad).Key(20, Open(-0.03f, 1.04f)).Key(23, Open(0.46f, 1.14f, -18f), Ease.OutExpo)
                .Key(30, P().Hip(0.06f, -0.24f, -6f).Chest(-10f).Head(5f).Feet(0.34f, -0.26f).HandN(0.30f, 1.42f).HandF(0.24f, 1.36f).Blade(-170f), Ease.InOutQuad)
                .Key(38, P().Hip(-0.04f, -0.17f, 6f).Chest(14f).Head(-10f).Feet(0.30f, -0.28f).HandN(-0.06f, 1.58f).HandF(-0.12f, 1.52f).Blade(168f))
                .Key(46, P().Hip(-0.06f, -0.33f, -12f).Chest(-40f).Head(20f).Feet(0.28f, -0.32f).HandN(-0.40f, 0.64f).HandF(-0.36f, 0.56f).Blade(-124f), Ease.InQuad).Key(52, P().Hip(-0.05f, -0.30f, -8f).Chest(-30f).Head(16f).Feet(0.28f, -0.32f).HandN(-0.34f, 0.62f).HandF(-0.30f, 0.56f).Blade(-130f))
                .Key(70, Quiet(), Ease.InOutQuad)
                .Travel(14, 22, .22f)
                .Fx(4, 4, FxKind.Glint).Fx(46, 46, FxKind.Dust)
                .Beat(4, SayoAbilities.Danger).Beat(22, SayoAbilities.Grab).Beat(46, SayoAbilities.Cut).Beat(64, SayoAbilities.Home);
            ScabbardThrow.isThrow = true;
            ScabbardThrow.grabFrame = 22;
            ScabbardThrow.releaseFrame = 46;
            ScabbardThrow.throwDmg = 10;
            ScabbardThrow.whiff = ScabbardMiss;

            // Back out of reach along the ground with her hand on the grip. She is open from the moment her heel is down again.
            FadingStep = new MoveDef("backflip", "Fading Step", 40)
                .Key(4, Coil(), Ease.OutQuad)
                .Key(8, P().Hip(-0.06f, -0.12f, 9f).Chest(4f).Head(-2f).FootN(0.30f, 0.18f, 12f).FootF(-0.24f, 0.15f, -18f).HandF(0.20f, 0.84f).Blade(-150f).HandN(0.08f, 0.82f), Ease.OutExpo)
                .Key(15, P().Hip(-0.05f, -0.13f, 8f).Chest(4f).Head(-2f).FootN(0.32f, 0.15f, 8f).FootF(-0.28f, 0.14f, -14f).HandF(0.20f, 0.84f).Blade(-150f).HandN(0.08f, 0.82f), Ease.Linear)
                .Key(22, Coil(), Ease.OutQuad).Key(28, Coil()).Key(40, Quiet(), Ease.InOutQuad)
                .Travel(3, 15, -1.45f).Invuln(2, 12)
                .Fx(3, 3, FxKind.Dust).Fx(4, 12, FxKind.AfterImage).Fx(16, 16, FxKind.Dust).Normalize();

            // ---------------------------------------------------------------- Second Hand
            SecondCut = SayoAbilities.New("sayo.secondCut", "Second Cut", 56)
                .Key(4, Tapped(), Ease.OutQuad).Key(20, Tapped())
                .Key(22, Into().HandF(0.42f, 1.10f).Blade(16f).HandN(-0.06f, 1.02f).BladeN(64f), Ease.OutExpo).Key(23, Into().HandF(0.42f, 1.10f).Blade(16f).HandN(-0.06f, 1.02f).BladeN(64f))
                .Key(25, Into(-22f, -0.21f, 0.12f).HandF(0.46f, 0.86f).Blade(-12f).HandN(-0.10f, 0.98f).BladeN(66f), Ease.InCubic).Key(33, Into(-20f, -0.21f, 0.11f).HandF(0.40f, 0.72f).Blade(-34f).HandN(-0.08f, 1.00f).BladeN(64f))
                .Key(56, Second(), Ease.InOutQuad)
                .Travel(15, 22, .28f).Travel(38, 50, -.24f)
                .Hit(22, 25, Blade, 6, HitLevel.Mid, new Vector2(1.2f, 0f), stun: 18, hitstop: 5, shake: 0.11f, radius: 0.10f).Vector(StrikeVector.Mid)
                .Taps(4).Beat(22, SayoAbilities.Cut).Beat(48, SayoAbilities.Home).Sword().Cancel(28);

            ButtStrike = SayoAbilities.New("sayo.buttStrike", "Butt Strike", 46)
                .Key(5, Butted(-0.12f, 1.02f, 8f, -0.18f), Ease.OutQuad).Key(18, Butted(-0.14f, 1.02f, 9f, -0.19f))
                .Key(20, Butted(0.43f, 0.98f, -16f, -0.17f).BladeN(-3f), Ease.OutExpo).Key(21, Butted(0.48f, 0.97f, -16f, -0.17f).BladeN(-5f)).Key(23, Butted(0.49f, 0.96f, -20f, -0.17f).BladeN(-5f), Ease.InCubic).Key(29, Butted(0.26f, 0.99f, -16f, -0.17f))
                .Key(46, Second(), Ease.InOutQuad)
                .Travel(13, 20, .22f).Travel(30, 42, -.20f)
                .Hit(20, 23, Saya, 4, HitLevel.Mid, new Vector2(0.8f, 0f), stun: 17, hitstop: 5, shake: 0.10f, radius: 0.12f).Vector(StrikeVector.Thrust).Wood()
                .Taps(2).Beat(20, SayoAbilities.Cut).Beat(40, SayoAbilities.Home).Cancel(27);

            FirstDraw.chain[Btn.S] = LowReturn;
            GripStrike.chain[Btn.S] = FirstDraw;
            ButtStrike.chain[Btn.S] = SecondCut;       // and SecondCut goes on into Hook and Fall, which is an ability (SayoAbilities.RegisterSecondHand)
        }

        /// <summary>The sheathed sword in both hands, grip first: Grip Strike and Hilt Check.</summary>
        internal static Pose Rammed(float x, float y, float lean, float drop) => P().Hip(lean < 0f ? 0.12f : -0.09f, drop, lean * .45f).Chest(lean).Head(-lean * .6f)
            .Feet(lean < 0f ? 0.46f : 0.32f, lean < 0f ? -0.32f : -0.36f).HandF(x, y).Blade(176f).HandN(x - 0.26f, y - 0.04f);
        /// <summary>The scabbard level in her left hand, its end first: Butt Strike and Scabbard Check.</summary>
        internal static Pose Butted(float x, float y, float lean, float drop) => Kept(P().Hip(lean < 0f ? 0.12f : -0.09f, drop, lean * .45f).Chest(lean).Head(-lean * .6f)
            .Feet(lean < 0f ? 0.46f : 0.32f, lean < 0f ? -0.32f : -0.36f)).HandN(x, y).BladeN(2f);
        /// <summary>Both hands on the scabbard with the sword in it, held level across her: the throw.</summary>
        internal static Pose Open(float x, float y, float lean = 8f) => P().Hip(lean < 0f ? 0.10f : -0.07f, -0.17f, lean * .4f).Chest(lean).Head(-lean * .6f).Feet(lean < 0f ? 0.42f : 0.32f, -0.33f)
            .HandN(x, y).HandF(x - 0.04f, y - 0.10f).Blade(172f);

        /// <summary>The builder she names (<see cref="CharacterDef.moveSet"/>).</summary>
        public static MoveSet Build(MoveSet family) => new SayoMoves(family);

        public SayoMoves(MoveSet family) : base(family)
        {
            backflip = FadingStep;
            throwGrab = ScabbardThrow;
            throwWhiff = ScabbardMiss;
        }

        /// <summary>
        /// "Second Hand", once she has begun to draw for it. The phase opens a frame or more before that (<see cref="PhaseController.InStance"/>), and until then the scabbard is in her sash
        /// and her buttons are still those of "Quiet Hand": the shared AI asks for them on that frame too, and nothing is no answer.
        /// </summary>
        internal static bool InSecond(Fighter self) => self?.Phases != null && self.Phases.Index > 0 && self.Phases.InStance;

        /// <summary>He stands against her, where the scabbard goes round his neck.</summary>
        static bool Holds(Fighter self) => self?.opponent != null && Mathf.Abs(self.opponent.Pos.x - self.Pos.x) < ScabbardThrow.grabRange && self.opponent.CanBeThrown;

        public override MoveDef Select(Btn b, int fwd, int dy, bool air, Fighter self)
        {
            if (air) return null;
            if (InSecond(self)) return b switch
            {
                Btn.P => fwd != 0 ? SayoAbilities.FallingMoonMove : dy < 0 ? SecondCut : ButtStrike,
                Btn.K => fwd < 0 ? backflip : SayoAbilities.HookMove,
                Btn.S => dy > 0 ? SayoAbilities.MoonriseMove : dy < 0 ? SayoAbilities.HookMove : fwd > 0 ? SayoAbilities.PierceMove : SecondCut,
                _ => null,
            };
            return b switch
            {
                Btn.P => fwd > 0 ? (Holds(self) ? throwGrab : GripStrike) : fwd < 0 ? SayoAbilities.OverheadMove : dy < 0 ? FirstDraw : GripStrike,
                Btn.K => fwd < 0 ? backflip : SayoAbilities.SweepMove,
                Btn.S => dy > 0 ? SayoAbilities.RisingMove : dy < 0 ? SayoAbilities.SweepMove : fwd > 0 ? SayoAbilities.DashMove : fwd < 0 ? SayoAbilities.SlowMove : FirstDraw,
                _ => null,
            };
        }

        public override IEnumerable<MoveDef> Own => new[] { FirstDraw, LowReturn, GripStrike, ScabbardThrow, SecondCut, ButtStrike };

        internal override AttackPattern[] Book(AiTuning t) => Book(t, 0);

        internal override AttackPattern[] Book(AiTuning t, int phase) => phase == 0
            ? new[]
            {
                // "Quiet Hand": one draw, and a second only over a blow that touched him
                new AttackPattern("first and low", FirstLow, new PatternStep(Btn.S), AttackPatterns.Link(Btn.S, PatternResult.Block)),
                new AttackPattern("grip and draw", GripDraw, new PatternStep(Btn.P), AttackPatterns.Link(Btn.S)),
                new AttackPattern("slow hand", SlowHand, new PatternStep(Btn.S, -1)),
                new AttackPattern("fade and return", FadeReturn, new PatternStep(Btn.K, -1), new PatternStep(Btn.S, 1, wait: 0)),
                new AttackPattern("under the guard", Under, new PatternStep(Btn.K, gate: PatternGate.Guarding)),
                new AttackPattern("anti-air", t.antiAir, new PatternStep(Btn.S, vertical: 1, gate: PatternGate.Airborne)),
                new AttackPattern("punish", t.opening, new PatternStep(Btn.S, gate: PatternGate.Recovering), AttackPatterns.Link(Btn.S, PatternResult.Hit)),
                new AttackPattern("punish grip", t.opening, new PatternStep(Btn.P, gate: PatternGate.Recovering), AttackPatterns.Link(Btn.S, PatternResult.Hit)),
                new AttackPattern("punish sweep", t.opening, new PatternStep(Btn.K, gate: PatternGate.Recovering)),
                new AttackPattern("punish far", OpeningFar, new PatternStep(Btn.S, 1, gate: PatternGate.Recovering)),
                new AttackPattern("wake", t.wake, new PatternStep(Btn.S, gate: PatternGate.Down), AttackPatterns.Link(Btn.S, PatternResult.Block)),
                new AttackPattern("wake grip", t.wake, new PatternStep(Btn.P, gate: PatternGate.Down)),
                new AttackPattern("wake slow", WakeSlow, new PatternStep(Btn.S, -1, gate: PatternGate.Down)),
            }
            : new[]
            {
                // "Second Hand": from one hand to the other, and from one height to the next
                new AttackPattern("cut and hook", CutHook, new PatternStep(Btn.S), AttackPatterns.Link(Btn.K)),
                new AttackPattern("butt and cut", ButtCut, new PatternStep(Btn.P), AttackPatterns.Link(Btn.S), AttackPatterns.Link(Btn.K, PatternResult.Hit)),
                new AttackPattern("hook", Hooks, new PatternStep(Btn.K)),
                new AttackPattern("pierce", Pierces, new PatternStep(Btn.S, 1)),
                new AttackPattern("break the guard", Moons, new PatternStep(Btn.P, 1, gate: PatternGate.Guarding)),
                new AttackPattern("anti-air", t.antiAir, new PatternStep(Btn.S, vertical: 1, gate: PatternGate.Airborne)),
                new AttackPattern("punish", t.opening, new PatternStep(Btn.S, gate: PatternGate.Recovering), AttackPatterns.Link(Btn.K, PatternResult.Hit)),
                new AttackPattern("punish butt", t.opening, new PatternStep(Btn.P, gate: PatternGate.Recovering), AttackPatterns.Link(Btn.S, PatternResult.Hit)),
                new AttackPattern("punish hook", t.opening, new PatternStep(Btn.K, gate: PatternGate.Recovering)),
                new AttackPattern("punish far", OpeningFar, new PatternStep(Btn.S, 1, gate: PatternGate.Recovering)),
                new AttackPattern("wake", t.wake, new PatternStep(Btn.S, gate: PatternGate.Down), AttackPatterns.Link(Btn.K, PatternResult.Block)),
                new AttackPattern("wake butt", t.wake, new PatternStep(Btn.P, gate: PatternGate.Down), AttackPatterns.Link(Btn.S)),
                new AttackPattern("wake hook", WakeSlow, new PatternStep(Btn.K, gate: PatternGate.Down)),
            };

        // weight, furthest distance in metres, cooldown in frames, lowest AI level
        static readonly AiTuning.PatternBand FirstLow = new(3f, 1.45f, 70), GripDraw = new(2.5f, 1.15f, 85), SlowHand = new(2f, 1.5f, 150), FadeReturn = new(1.5f, 1.2f, 200),
            Under = new(2f, 1.5f, 110), OpeningFar = new(1f, 3.0f, 45), WakeSlow = new(0.8f, 1.8f, 90),
            CutHook = new(3f, 1.5f, 80), ButtCut = new(3f, 1.15f, 85), Hooks = new(2f, 1.35f, 100), Pierces = new(1.5f, 2.6f, 110), Moons = new(2f, 1.5f, 150);
    }
}
