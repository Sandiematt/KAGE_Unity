using System;
using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>What Utsushi can borrow. Every move of Kage's, with any weapon, comes back as one of these six (<see cref="UtsushiMoves.KindOf"/>).</summary>
    public enum Technique { Cut, Thrust, Fall, Heel, Wheel, Throw }

    /// <summary>
    /// Utsushi's normal moves: a crescent in each hand, and in the first phase nothing of its own. The animators draw them from
    /// docs/act2-sprite-moves/utsushi.md, which has every frame and distance.
    /// <para>
    /// "Borrowed Face" is Kage in a mirror that is slightly off. It has six techniques, all of them his, struck from the wrong side. They are what its
    /// buttons play and also what it gives back when it has stolen one (<see cref="UtsushiAbilities.Copy"/>, <see cref="UtsushiAbilities.Echo"/>), so whoever
    /// has learned to beat one beats it wherever it turns up.
    /// </para>
    /// <list type="table">
    /// <item><term>S</term><description>Mirrored Cut: drawn from the wrong hip, level through him.</description></item>
    /// <item><term>S + forward</term><description>Mirrored Thrust: a deep step behind the near blade. The lunge.</description></item>
    /// <item><term>P + back, or P + down</term><description>Mirrored Fall: both blades from overhead. An overhead, the heaviest blow of the phase.</description></item>
    /// <item><term>K, P, or S + up</term><description>Mirrored Heel: a high roundhouse. It also meets a jump.</description></item>
    /// <item><term>K + forward, S or K + down</term><description>Mirrored Wheel: the ankles, one whole turn, then the ribs.</description></item>
    /// <item><term>P + forward</term><description>Mirrored Throw: over the shoulder. When it misses it throws nobody, to the end, like a mime.</description></item>
    /// </list>
    /// <para>
    /// "Borrowed Blade" wears the body back to front. Its cuts come out of a turned back, and two of them strike twice: the blade, and a beat later the
    /// echo of it, where the blade was. The echo belongs to the move (<see cref="HazardDef.endsWithMove"/>): strike Utsushi while it stands open and it never comes.
    /// </para>
    /// <list type="table">
    /// <item><term>S, or P</term><description>Said Twice: a backhand level through him, and its echo.</description></item>
    /// <item><term>S or K + forward</term><description>Back to Front: it walks into him backwards and drives both blades out behind it. The lunge.</description></item>
    /// <item><term>K, or S, K, P + down, P + forward or back</term><description>Cut Hem: both blades round at his ankles, and their echo along the floor.</description></item>
    /// <item><term>S + up</term><description>Curtain Rise: crossed on the floor and torn open upwards. Against a jump.</description></item>
    /// </list>
    /// In its play (<see cref="UtsushiAbilities.Masquerade"/>) it puts the borrowed face on again: the masks strike with the techniques, echoed.
    /// <para>The moves are static fields: the timing export finds those that only code starts by them.</para>
    /// </summary>
    public class UtsushiMoves : FoeMoves
    {
        internal static readonly HitPoint[] Far = { HitPoint.Blade }, Near = { HitPoint.BladeN }, Both = { HitPoint.Blade, HitPoint.BladeN };
        /// <summary>The whole leg: Kage may be nearer than the foot.</summary>
        internal static readonly HitPoint[] Leg = { HitPoint.FootN, HitPoint.ShinN, HitPoint.KneeN };

        // ---------------------------------------------------------------- bodies (metres before the body scale of 1.32)
        internal static Pose T() => new Pose().Dual();
        /// <summary>A lean at the waist over planted feet.</summary>
        internal static Pose Lean(float hip, float drop, float chest) => T().Hip(hip, drop, chest * .5f).Chest(chest).Head(-chest * .6f).Feet(.42f, -.32f);
        /// <summary>How a move of the first phase begins and ends: Kage's stance from the wrong side.</summary>
        internal static Pose Face() => T().Hip(-.04f, -.13f, 4f).Chest(5f).Head(-3f).Feet(.31f, -.28f).HandF(.24f, 1.17f).Blade(85f).HandN(.28f, .93f).BladeN(30f);
        /// <summary>How a move of the second begins and ends: the wrists crossed before the chest, a blade out past each side of the head.</summary>
        internal static Pose Worn() => T().Hip(-.03f, -.18f, 5f).Chest(6f).Head(-4f).Feet(.36f, -.36f).HandF(.33f, 1.06f).Blade(136f).HandN(.35f, 1.14f).BladeN(44f);

        // the six
        static Pose Sheathed() => Lean(-.05f, -.22f, 8f).HandF(-.16f, .92f).Blade(202f).HandN(.16f, 1.00f).BladeN(150f);
        static Pose Slashed() => Lean(.14f, -.22f, -22f).HandF(.70f, .90f).Blade(2f).HandN(-.10f, .98f).BladeN(168f);
        static Pose SlashedOut() => Lean(.12f, -.20f, -18f).HandF(.66f, 1.02f).Blade(16f).HandN(-.14f, .98f).BladeN(172f);
        static Pose Aimed() => Lean(-.10f, -.24f, 8f).HandN(-.20f, 1.00f).BladeN(2f).HandF(.34f, 1.18f).Blade(74f);
        static Pose Ran() => Lean(.18f, -.26f, -24f).HandN(.80f, .98f).BladeN(0f).HandF(-.02f, .98f).Blade(166f);
        static Pose Lifted() => Lean(-.05f, -.10f, 16f).HandF(-.02f, 1.62f).Blade(124f).HandN(.08f, 1.56f).BladeN(110f);
        static Pose Fell() => Lean(.13f, -.30f, -26f).HandF(.68f, .88f).Blade(-12f).HandN(.74f, .84f).BladeN(-26f);
        static Pose FellOut() => Lean(.12f, -.36f, -32f).HandF(.62f, .66f).Blade(-24f).HandN(.66f, .62f).BladeN(-36f);
        static Pose HeelCocked() => T().Hip(.02f, -.07f, 10f).Chest(10f).Head(-6f).LegN(98f, -112f, 10f).FootF(-.18f, .13f).HandF(-.10f, 1.06f).Blade(96f).HandN(.20f, 1.22f).BladeN(70f);
        static Pose Heeled() => T().Hip(.34f, -.03f, 17f).Chest(16f).Head(-9f).LegN(112f, -4f, 14f).FootF(.00f, .13f).HandF(-.20f, 1.02f).Blade(104f).HandN(.06f, 1.20f).BladeN(84f);
        /// <summary>The hips follow the shin in: the boot is where it is drawn by now, and whoever stands against it was met on the way.</summary>
        static Pose HeeledIn() => Heeled().Hip(.45f, -.03f, 17f);
        static Pose HeeledOut() => T().Hip(.46f, -.03f, 17f).Chest(16f).Head(-9f).LegN(101f, -4f, 14f).FootF(.00f, .13f).HandF(-.20f, 1.02f).Blade(104f).HandN(.06f, 1.20f).BladeN(84f);
        static Pose WheelSunk() => Lean(-.04f, -.38f, -12f).HandF(-.22f, .62f).Blade(196f).HandN(.22f, .92f).BladeN(60f);
        static Pose WheelLow() => Lean(.12f, -.42f, -34f).HandF(.62f, .40f).Blade(-8f).HandN(.02f, .84f).BladeN(150f);
        static Pose WheelCoiled() => Lean(.02f, -.22f, 4f).HandN(-.16f, 1.02f).BladeN(182f).HandF(.10f, 1.00f).Blade(130f);
        static Pose WheelRound() => Lean(.14f, -.22f, -22f).HandN(.74f, .94f).BladeN(0f).HandF(-.04f, .98f).Blade(160f);
        static Pose WheelOut() => Lean(.12f, -.20f, -18f).HandN(.70f, 1.02f).BladeN(12f).HandF(-.08f, 1.00f).Blade(166f);
        static Pose HandsOpen() => Lean(-.04f, -.16f, 6f).HandF(.30f, 1.30f).Blade(150f).HandN(.32f, 1.18f).BladeN(130f);
        static Pose Seized() => Lean(.13f, -.16f, -22f).HandF(.62f, 1.10f).Blade(-172f).HandN(.66f, 1.02f).BladeN(168f);
        static Pose Hauled() => Lean(-.04f, -.18f, 14f).HandF(-.06f, 1.56f).Blade(172f).HandN(.02f, 1.50f).BladeN(160f);
        static Pose Flung() => Lean(-.06f, -.34f, -40f).HandF(-.10f, .66f).Blade(-120f).HandN(-.06f, .74f).BladeN(-130f);

        // the body worn back to front
        static Pose Averted() => Lean(-.07f, -.22f, 10f).HandN(-.14f, 1.02f).BladeN(196f).HandF(.04f, 1.10f).Blade(150f);
        static Pose Backhand() => Lean(.14f, -.22f, -20f).HandN(.74f, .92f).BladeN(2f).HandF(-.02f, .96f).Blade(164f);
        static Pose BackhandOut() => Lean(.12f, -.20f, -16f).HandN(.68f, 1.02f).BladeN(16f).HandF(-.08f, .98f).Blade(170f);
        static Pose BackFirst() => T().Hip(-.02f, -.18f, -4f).Chest(-10f).Head(6f).Feet(.30f, -.30f).HandF(.02f, 1.00f).Blade(8f).HandN(.06f, .94f).BladeN(2f);
        static Pose BackStabbed() => T().Hip(.22f, -.24f, -10f).Chest(-14f).Head(8f).Feet(.46f, -.30f).HandF(.58f, .96f).Blade(4f).HandN(.62f, .88f).BladeN(-2f);
        internal static Pose HemSunk() => Lean(-.03f, -.40f, -8f).HandF(-.12f, .60f).Blade(190f).HandN(-.04f, .68f).BladeN(172f);
        internal static Pose HemCut() => Lean(.12f, -.42f, -32f).HandF(.58f, .38f).Blade(-6f).HandN(.56f, .46f).BladeN(-4f);
        static Pose CurtainLow() => Lean(.00f, -.40f, -26f).HandF(.32f, .54f).Blade(-26f).HandN(.28f, .56f).BladeN(-58f).EdgeUp();
        static Pose CurtainTorn() => Lean(.10f, -.16f, -12f).HandF(.60f, 1.12f).Blade(35f).HandN(.58f, 1.02f).BladeN(12f).EdgeUp();
        static Pose CurtainOpen() => Lean(.04f, -.10f, 8f).HandF(.30f, 1.56f).Blade(78f).HandN(.34f, 1.38f).BladeN(50f).EdgeUp();

        // ---------------------------------------------------------------- echoes
        /// <summary>
        /// The echo of a blow: it hangs where the blade was and strikes there a beat later, weaker. It keeps to the frames of its move, and is gone if
        /// Utsushi is knocked out of it.
        /// </summary>
        static HazardDef EchoOf(string id, int beat, Vector2 size, int dmg, HitLevel level, Vector2 kb, string mark, string strike) => new()
        {
            id = id,
            telegraphFrames = beat, withMove = true, endsWithMove = true,
            strikeFrames = 3,
            size = size,
            hit = new HitWindow { dmg = dmg, level = level, kb = kb, stun = 18, hitstop = 4, shake = .10f },
            telegraphCue = mark,
            strikeCue = strike,
        };

        /// <summary>Frames from the middle of a blow to its echo.</summary>
        public const int Beat = 26;
        internal static readonly HazardDef CutEcho = EchoOf("utsushi.echo.cut", Beat, new Vector2(1.3f, 1.5f), 3, HitLevel.Mid, new Vector2(1.4f, .3f),
            UtsushiAbilities.EchoMarkCue, UtsushiAbilities.EchoStrikeCue);
        internal static readonly HazardDef HemEcho = EchoOf("utsushi.echo.hem", Beat, new Vector2(1.7f, .4f), 2, HitLevel.Low, new Vector2(.8f, .4f),
            UtsushiAbilities.EchoLowMarkCue, UtsushiAbilities.EchoLowStrikeCue);
        internal static readonly HazardDef FallEcho = EchoOf("utsushi.echo.fall", Beat + 2, new Vector2(1.1f, 1.7f), 4, HitLevel.Overhead, new Vector2(1.6f, .4f),
            UtsushiAbilities.EchoFallMarkCue, UtsushiAbilities.EchoFallStrikeCue);

        // ---------------------------------------------------------------- the six (each is built twice: plain, and for a mask of the play)
        static MoveDef CutOf(string id, int total) => new MoveDef(id, "Mirrored Cut", total)
            .Key(8, Sheathed(), Ease.OutQuad).Key(14, Sheathed())
            .Key(17, Slashed(), Ease.OutExpo).Key(19, Slashed())
            .Key(21, SlashedOut(), Ease.InCubic).Key(30, SlashedOut())
            .Key(total, Face(), Ease.InOutQuad)
            .Travel(10, 17, .24f).Travel(30, 42, -.20f)
            .Hit(17, 21, Far, 5, HitLevel.Mid, new Vector2(1.6f, .3f), stun: 19, hitstop: 6, shake: .12f, radius: .10f).Vector(StrikeVector.Mid)
            .Fx(14, 22, FxKind.TrailBlade).Sword().Staged(4);

        static MoveDef ThrustOf(string id, int total) => new MoveDef(id, "Mirrored Thrust", total)
            .Key(8, Aimed(), Ease.OutQuad).Key(15, Aimed())
            .Key(18, Ran(), Ease.OutExpo).Key(22, Ran()).Key(30, Ran())
            .Key(total, Face(), Ease.InOutQuad)
            .Travel(11, 18, .66f).Travel(32, 46, -.36f)
            .Hit(18, 22, Near, 5, HitLevel.Mid, new Vector2(2.6f, .3f), stun: 21, hitstop: 7, shake: .16f, heavy: true, radius: .10f).Vector(StrikeVector.Thrust)
            .Fx(15, 23, FxKind.TrailBladeN).Fx(16, 16, FxKind.Dust).Sword().Staged(5);

        static MoveDef FallOf(string id, int total) => new MoveDef(id, "Mirrored Fall", total)
            .Key(9, Lifted(), Ease.OutQuad).Key(21, Lifted())
            .Key(24, Fell(), Ease.InCubic).Key(26, Fell())
            .Key(28, FellOut(), Ease.InCubic).Key(42, FellOut())
            .Key(total, Face(), Ease.InOutQuad)
            .Travel(16, 24, .30f).Travel(44, 56, -.26f)
            .Hit(24, 28, Both, 8, HitLevel.Overhead, new Vector2(1.8f, .8f), stun: 26, hitstop: 9, shake: .28f, knockdown: true, heavy: true, radius: .11f, postureMul: 1.3f).Vector(StrikeVector.HighOverhead)
            .Fx(4, 4, FxKind.Glint).Fx(21, 29, FxKind.TrailBlade).Fx(21, 29, FxKind.TrailBladeN).Fx(28, 28, FxKind.Dust).Sword().Staged(4, heavy: true);

        static MoveDef HeelOf(string id, int total) => new MoveDef(id, "Mirrored Heel", total)
            .Key(8, HeelCocked(), Ease.OutQuad).Key(13, HeelCocked())
            .Key(16, Heeled(), Ease.OutExpo).Key(18, HeeledIn(), Ease.OutQuad)
            .Key(20, HeeledOut(), Ease.InCubic).Key(24, HeeledOut())
            .Key(total, Face(), Ease.InOutQuad)
            .Travel(8, 16, .26f).Travel(26, 38, -.24f)
            .Hit(16, 20, Leg, 4, HitLevel.High, new Vector2(1.8f, .4f), stun: 19, hitstop: 6, shake: .12f, radius: .11f).Vector(StrikeVector.Mid)
            .Fx(13, 21, FxKind.TrailFootN).Staged(4);

        static MoveDef WheelOf(string id, int total) => new MoveDef(id, "Mirrored Wheel", total)
            .Key(8, WheelSunk(), Ease.OutQuad).Key(14, WheelSunk())
            .Key(17, WheelLow(), Ease.OutExpo).Key(20, WheelLow())
            .Key(28, WheelCoiled(), Ease.InOutQuad).Key(33, WheelCoiled())
            .Key(36, WheelRound(), Ease.OutExpo).Key(38, WheelRound())
            .Key(40, WheelOut(), Ease.InCubic).Key(48, WheelOut())
            .Key(total, Face(), Ease.InOutQuad)
            .Travel(9, 17, .22f).Travel(28, 36, .20f).Travel(50, 64, -.30f)
            .Hit(17, 20, Far, 3, HitLevel.Low, new Vector2(.4f, 0f), stun: 18, hitstop: 5, shake: .09f, radius: .10f).Vector(StrikeVector.Low)
            .Hit(36, 40, Near, 5, HitLevel.Mid, new Vector2(2.2f, .4f), stun: 22, hitstop: 7, shake: .18f, heavy: true, radius: .10f).Vector(StrikeVector.Mid)
            .Fx(14, 21, FxKind.TrailBlade).Fx(33, 41, FxKind.TrailBladeN).Fx(17, 17, FxKind.Dust).Sword().Staged(4);

        /// <summary>
        /// Over the shoulder. A grab that closes on nobody goes on with the same drawings to the end: it throws the air, and stands there with its back bent.
        /// </summary>
        static MoveDef ThrowOf(string id, MoveDef whiff)
        {
            var m = new MoveDef(id, "Mirrored Throw", 66)
                .Key(9, HandsOpen(), Ease.OutQuad).Key(16, HandsOpen())
                .Key(20, Seized(), Ease.OutExpo).Key(24, Seized())
                .Key(33, Hauled(), Ease.InOutQuad)
                .Key(42, Flung(), Ease.InQuad).Key(50, Flung())
                .Key(66, Face(), Ease.InOutQuad)
                .Travel(12, 20, .28f).Travel(52, 62, -.12f)
                .Fx(4, 4, FxKind.Glint).Fx(42, 42, FxKind.Dust)
                .Cue(4, UtsushiAbilities.HeavyTellCue).Cue(20, UtsushiAbilities.GrabCue, sound: false).Cue(42, UtsushiAbilities.FadeCue, sound: false);
            if (whiff == null) return m;
            m.isThrow = true;
            m.whiff = whiff;
            m.grabFrame = 20;
            m.releaseFrame = 42;
            m.throwDmg = 9;
            m.grabRange = 1.05f;
            m.carryFrom = .85f;
            m.carryTo = -.9f;
            m.carryHeight = 1.55f;
            return m;
        }

        /// <summary>A technique as a mask of the play strikes it. Light blows don't stop it before it has landed. After that anything does, and its echo with it.</summary>
        static MoveDef Masked(MoveDef m, int laid, HazardDef echo, float ahead) =>
            m.Armour(0, Fighter.LastActiveFrame(m)).Hazard(laid, echo, ahead).Cue(0, UtsushiAbilities.MaskWornCue, sound: false);

        // ---------------------------------------------------------------- the moves
        /// <summary>The six techniques, borrowed: what its buttons play in "Borrowed Face", and what a copy of Kage's last move comes back as.</summary>
        public static readonly MoveDef Cut = CutOf("utsushi.mirrorCut", 46).Cancel(24), Thrust = ThrustOf("utsushi.mirrorThrust", 52), Fall = FallOf("utsushi.mirrorFall", 62),
            Heel = HeelOf("utsushi.mirrorHeel", 44).Cancel(22), Wheel = WheelOf("utsushi.mirrorWheel", 70),
            ThrowMissed = ThrowOf("utsushi.mirrorThrow.whiff", null), Throw = ThrowOf("utsushi.mirrorThrow", ThrowMissed);

        /// <summary>The same blows on the same frames as the masks of its play strike them: armoured until they land, and echoed.</summary>
        public static readonly MoveDef MaskCut = Masked(CutOf("utsushi.maskCut", 56), 19, CutEcho, 1.15f), MaskThrust = Masked(ThrustOf("utsushi.maskThrust", 58), 20, CutEcho, 1.3f),
            MaskFall = Masked(FallOf("utsushi.maskFall", 68), 26, FallEcho, 1.2f), MaskHeel = Masked(HeelOf("utsushi.maskHeel", 56), 18, CutEcho, 1.1f),
            MaskWheel = Masked(WheelOf("utsushi.maskWheel", 76), 38, CutEcho, 1.15f);

        public static readonly MoveDef SaidTwice = new MoveDef("utsushi.saidTwice", "Said Twice", 68)
            .Key(8, Averted(), Ease.OutQuad).Key(14, Averted())
            .Key(17, Backhand(), Ease.OutExpo).Key(19, Backhand())
            .Key(21, BackhandOut(), Ease.InCubic).Key(38, BackhandOut())
            .Key(68, Worn(), Ease.InOutQuad)
            .Travel(9, 17, .22f).Travel(52, 64, -.18f)
            .Hit(17, 21, Near, 4, HitLevel.Mid, new Vector2(.8f, 0f), stun: 18, hitstop: 5, shake: .10f, radius: .10f).Vector(StrikeVector.Mid)
            .Hazard(19, CutEcho, 1.15f)
            .Fx(14, 22, FxKind.TrailBladeN).Sword().Cancel(24).Staged(4);

        public static readonly MoveDef BackToFront = new MoveDef("utsushi.backToFront", "Back to Front", 58)
            .Key(7, BackFirst(), Ease.OutQuad).Key(16, BackFirst())
            .Key(19, BackStabbed().HandF(.44f, .84f).Blade(-12f), Ease.OutExpo).Key(23, BackStabbed().HandF(.45f, .80f).Blade(-11f), Ease.Linear).Key(32, BackStabbed())
            .Key(58, Worn(), Ease.InOutQuad)
            .Travel(5, 18, .85f).Travel(34, 50, -.25f)
            .Hit(19, 23, Both, 5, HitLevel.Mid, new Vector2(2.6f, .3f), stun: 21, hitstop: 7, shake: .18f, heavy: true, radius: .10f).Vector(StrikeVector.Thrust)
            .Fx(16, 24, FxKind.TrailBlade).Fx(16, 24, FxKind.TrailBladeN).Fx(18, 18, FxKind.Dust).Sword()
            .Cue(5, UtsushiAbilities.WalkBackCue, sound: false).Cue(12, UtsushiAbilities.WalkBackCue, sound: false).Staged(3);

        public static readonly MoveDef Hem = new MoveDef("utsushi.hemCut", "Cut Hem", 68)
            .Key(8, HemSunk(), Ease.OutQuad).Key(14, HemSunk())
            .Key(17, HemCut(), Ease.OutExpo).Key(21, HemCut()).Key(36, HemCut())
            .Key(68, Worn(), Ease.InOutQuad)
            .Travel(9, 17, .20f).Travel(52, 64, -.16f)
            .Hit(17, 21, Both, 3, HitLevel.Low, new Vector2(.5f, 0f), stun: 18, hitstop: 5, shake: .10f, radius: .10f).Vector(StrikeVector.Low)
            .Hazard(19, HemEcho, 1.15f)
            .Fx(14, 22, FxKind.TrailBlade).Fx(14, 22, FxKind.TrailBladeN).Fx(17, 17, FxKind.Dust).Sword().Cancel(24).Staged(4);

        public static readonly MoveDef Curtain = new MoveDef("utsushi.curtainRise", "Curtain Rise", 58)
            .Key(8, CurtainLow(), Ease.OutQuad).Key(14, CurtainLow())
            .Key(17, CurtainTorn(), Ease.OutExpo).Key(19, CurtainTorn())
            .Key(22, CurtainOpen(), Ease.InCubic).Key(34, CurtainOpen())
            .Key(58, Worn(), Ease.InOutQuad)
            .Travel(11, 17, .24f).Travel(38, 52, -.20f)
            .Hit(17, 22, Both, 5, HitLevel.Mid, new Vector2(.8f, 5.4f), stun: 26, hitstop: 7, shake: .20f, launch: true, heavy: true, radius: .11f).Vector(StrikeVector.Upward)
            .Fx(14, 23, FxKind.TrailBlade).Fx(14, 23, FxKind.TrailBladeN).Fx(14, 14, FxKind.Dust).Sword().Staged(4);

        static UtsushiMoves()
        {
            Cut.chain[Btn.S] = Thrust;
            Cut.chain[Btn.K] = Heel;
            Heel.chain[Btn.S] = Cut;
            SaidTwice.chain[Btn.S] = Hem;
            SaidTwice.chain[Btn.K] = BackToFront;
            Hem.chain[Btn.S] = Curtain;
        }

        /// <summary>The builder it names (<see cref="CharacterDef.moveSet"/>).</summary>
        public static MoveSet Build(MoveSet family) => new UtsushiMoves(family);

        public UtsushiMoves(MoveSet family) : base(family)
        {
            throwGrab = Throw;
            throwWhiff = ThrowMissed;
        }

        // ---------------------------------------------------------------- borrowing
        static readonly Dictionary<string, Technique> Known = new();

        /// <summary>
        /// Which of the six stands for a move of Kage's, whatever weapon it came from. The answer to it stays the same: a blow at his ankles comes back
        /// as the one that begins at the ankles, a blow from above as the one from above.
        /// </summary>
        public static Technique KindOf(MoveDef his)
        {
            if (his == null) return Technique.Cut;
            if (!Known.TryGetValue(his.id, out var kind)) Known[his.id] = kind = Read(his);
            return kind;
        }

        static Technique Read(MoveDef m)
        {
            bool Named(params string[] words)
            {
                foreach (string word in words) if (m.id.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0) return true;
                return false;
            }
            if (m.isThrow) return Technique.Throw;
            if (m.hits.Count == 0) return m.HasProjectile ? Technique.Thrust : Technique.Cut;      // a kunai or a crescent comes back as the straight one
            var first = m.hits[0];
            if (first.level == HitLevel.Low) return Technique.Wheel;
            foreach (var w in m.hits) if (w.level == HitLevel.Overhead) return Technique.Fall;
            if (Named("wheel", "cyclone", "orbit")) return Technique.Wheel;
            var with = first.points[0];
            if (with is HitPoint.FootN or HitPoint.FootF or HitPoint.ShinN or HitPoint.ShinF or HitPoint.KneeN) return Technique.Heel;
            if (with is HitPoint.Fist or HitPoint.FistF or HitPoint.Hilt || first.strikeVector == StrikeVector.Thrust ||
                Named("thrust", "lunge", "poke", "stab", "skewer", "tsuki", "rush")) return Technique.Thrust;
            return Technique.Cut;
        }

        /// <summary>Its own technique for a kind.</summary>
        internal static MoveDef Of(Technique kind) => kind switch
        {
            Technique.Thrust => Thrust,
            Technique.Fall => Fall,
            Technique.Heel => Heel,
            Technique.Wheel => Wheel,
            Technique.Throw => Throw,
            _ => Cut,
        };

        /// <summary>The same as a mask of the play strikes it. A thrown Kage could not see the next mask light up, so nobody throws there: that mask kicks.</summary>
        static MoveDef MaskOf(Technique kind) => kind switch
        {
            Technique.Thrust => MaskThrust,
            Technique.Fall => MaskFall,
            Technique.Heel or Technique.Throw => MaskHeel,
            Technique.Wheel => MaskWheel,
            _ => MaskCut,
        };

        /// <summary>How far from Kage a mask hangs, metres: where its technique reaches him and he can still step out of it.</summary>
        static float Hangs(Technique kind) => kind switch { Technique.Thrust => 1.75f, Technique.Heel or Technique.Throw => 1.2f, _ => 1.3f };

        /// <summary>
        /// From one mask to the next: gone for 14 frames. The mask it will come out of lights up on the first of them, on the far side of Kage, and stays where
        /// it is however he moves.
        /// </summary>
        static MoveDef StepTo(Technique kind)
        {
            float away = Hangs(kind);
            return new MoveDef("utsushi.betweenMasks", "Between Masks", 14)
                .Key(0, Face()).Key(14, Face())
                .Vanish(0, 13).Invuln(0, 13).NoPush(0, 13)
                .Step(0, f => UtsushiAbilities.MarkAcross(f, away)).Step(10, UtsushiAbilities.StepToMark)
                .Cue(0, UtsushiAbilities.MaskLightCue, sound: false).Cue(13, UtsushiAbilities.MaskStepCue, sound: false);
        }

        static readonly Dictionary<Technique, MoveDef> Steps = new()
        {
            [Technique.Cut] = StepTo(Technique.Cut), [Technique.Thrust] = StepTo(Technique.Thrust), [Technique.Fall] = StepTo(Technique.Fall),
            [Technique.Heel] = StepTo(Technique.Heel), [Technique.Wheel] = StepTo(Technique.Wheel), [Technique.Throw] = StepTo(Technique.Throw),
        };
        static readonly Dictionary<(Technique, Technique, Technique), MoveDef> Plays = new();

        /// <summary>Three masks one after the other, each lit before it strikes, and then the end of the play. Put together once for each trio.</summary>
        internal static MoveDef PlayOf(Technique first, Technique second, Technique third)
        {
            if (Plays.TryGetValue((first, second, third), out var play)) return play;
            play = UtsushiAbilities.UnmaskedMove;
            foreach (var kind in new[] { third, second, first }) play = Steps[kind].WithFollowUp(MaskOf(kind).WithFollowUp(play));
            return Plays[(first, second, third)] = play;
        }

        // ---------------------------------------------------------------- buttons
        /// <summary>
        /// "Borrowed Blade", its second phase, from the frame its face begins to turn (<see cref="PhaseController.InStance"/>). Until then it has the first phase's
        /// drawings, and so it keeps that phase's moves: its buttons are never empty, for a string that is waiting for Kage to get up asks what they play.
        /// </summary>
        internal static bool Reversed(Fighter self) => self?.Phases != null && self.Phases.Index > 0 && self.Phases.InStance;

        public override MoveDef Select(Btn b, int fwd, int dy, bool air, Fighter self)
        {
            if (air) return null;
            if (Reversed(self)) return b switch
            {
                Btn.P => dy < 0 || fwd != 0 ? Hem : SaidTwice,
                Btn.K => dy < 0 || fwd <= 0 ? Hem : BackToFront,
                Btn.S => dy > 0 ? Curtain : dy < 0 ? Hem : fwd > 0 ? BackToFront : SaidTwice,
                _ => null,
            };
            return b switch
            {
                Btn.P => dy < 0 || fwd < 0 ? Fall : fwd > 0 ? Throw : Heel,
                Btn.K => dy < 0 || fwd > 0 ? Wheel : Heel,
                Btn.S => dy > 0 ? Heel : dy < 0 ? Wheel : fwd > 0 ? Thrust : Cut,
                _ => null,
            };
        }

        /// <summary>What its buttons play, and at the end what only its play does (<see cref="PlayOf"/>), named so that the timing export writes it.</summary>
        public override IEnumerable<MoveDef> Own => new[]
        {
            Cut, Thrust, Fall, Heel, Wheel, Throw, SaidTwice, BackToFront, Hem, Curtain,
            MaskCut, MaskThrust, MaskFall, MaskHeel, MaskWheel, Steps[Technique.Cut],
        };

        internal override AttackPattern[] Book(AiTuning t) => Book(t, 0);

        internal override AttackPattern[] Book(AiTuning t, int phase) => phase == 0
            ? new[]
            {
                // "Borrowed Face": one stroke of his at a time, and the second when he has stopped waiting for it
                new AttackPattern("cut", Cuts, new PatternStep(Btn.S), AttackPatterns.Link(Btn.S, PatternResult.Hit)),
                new AttackPattern("cut and heel", CutHeel, new PatternStep(Btn.S), AttackPatterns.Link(Btn.K, PatternResult.Block)),
                new AttackPattern("late", Late, new PatternStep(Btn.K), new PatternStep(Btn.S, 1, wait: 10)),
                new AttackPattern("too late", TooLate, new PatternStep(Btn.S), new PatternStep(Btn.P, -1, wait: 20, after: PatternResult.Block)),
                new AttackPattern("wheel", Wheels, new PatternStep(Btn.K, 1)),
                new AttackPattern("fall", Falls, new PatternStep(Btn.P, -1)),
                new AttackPattern("thrust", Thrusts, new PatternStep(Btn.S, 1)),
                new AttackPattern("take hold", Hold, new PatternStep(Btn.P, 1, gate: PatternGate.Guarding)),
                new AttackPattern("anti-air", t.antiAir, new PatternStep(Btn.S, vertical: 1, gate: PatternGate.Airborne)),
                new AttackPattern("punish", t.opening, new PatternStep(Btn.S, gate: PatternGate.Recovering), AttackPatterns.Link(Btn.S, PatternResult.Hit)),
                new AttackPattern("punish heel", t.opening, new PatternStep(Btn.K, gate: PatternGate.Recovering), AttackPatterns.Link(Btn.S, PatternResult.Hit)),
                new AttackPattern("punish far", t.opening, new PatternStep(Btn.S, 1, gate: PatternGate.Recovering)),
                new AttackPattern("wake cut", t.wake, new PatternStep(Btn.S, gate: PatternGate.Down)),
                new AttackPattern("wake heel", t.wake, new PatternStep(Btn.K, gate: PatternGate.Down), AttackPatterns.Link(Btn.S, PatternResult.Block)),
                new AttackPattern("wake wheel", t.wake, new PatternStep(Btn.K, 1, gate: PatternGate.Down)),
            }
            : new[]
            {
                // "Borrowed Blade": it lets a cut say itself twice, or cuts itself short and goes on somewhere else. He can't know which until the beat
                new AttackPattern("said twice", Twice, new PatternStep(Btn.S), new PatternStep(Btn.S, 1, wait: 6, after: PatternResult.Block)),
                new AttackPattern("interrupted", Interrupted, new PatternStep(Btn.S), AttackPatterns.Link(Btn.S), AttackPatterns.Link(Btn.S, PatternResult.Hit)),
                new AttackPattern("turned round", TurnedRound, new PatternStep(Btn.S), AttackPatterns.Link(Btn.K, PatternResult.Block)),
                new AttackPattern("hem", Hems, new PatternStep(Btn.S, vertical: -1)),
                new AttackPattern("hem and curtain", HemCurtain, new PatternStep(Btn.S, vertical: -1), AttackPatterns.Link(Btn.S)),
                new AttackPattern("back first", BackIn, new PatternStep(Btn.S, 1), new PatternStep(Btn.S, vertical: -1, wait: 8, after: PatternResult.Block)),
                new AttackPattern("under the guard", UnderGuard, new PatternStep(Btn.S, vertical: -1, gate: PatternGate.Guarding)),
                new AttackPattern("anti-air", t.antiAir, new PatternStep(Btn.S, vertical: 1, gate: PatternGate.Airborne)),
                new AttackPattern("punish", t.opening, new PatternStep(Btn.S, gate: PatternGate.Recovering), AttackPatterns.Link(Btn.S, PatternResult.Hit)),
                new AttackPattern("punish low", t.opening, new PatternStep(Btn.S, vertical: -1, gate: PatternGate.Recovering), AttackPatterns.Link(Btn.S, PatternResult.Hit)),
                new AttackPattern("punish far", t.opening, new PatternStep(Btn.S, 1, gate: PatternGate.Recovering)),
                new AttackPattern("wake twice", t.wake, new PatternStep(Btn.S, gate: PatternGate.Down)),
                new AttackPattern("wake hem", t.wake, new PatternStep(Btn.S, vertical: -1, gate: PatternGate.Down)),
                new AttackPattern("wake back first", t.wake, new PatternStep(Btn.S, 1, gate: PatternGate.Down)),
            };

        // weight, furthest distance in metres, cooldown in frames, lowest AI level
        static readonly AiTuning.PatternBand Cuts = new(3f, 1.55f, 60), CutHeel = new(2f, 1.45f, 85), Late = new(2.5f, 1.4f, 95), TooLate = new(1.6f, 1.45f, 150, .15f),
            Wheels = new(2f, 1.5f, 100), Falls = new(1.4f, 1.45f, 130), Thrusts = new(2.5f, 2.2f, 90), Hold = new(2.5f, .95f, 140, .1f),
            Twice = new(3f, 1.55f, 70), Interrupted = new(3f, 1.5f, 80), TurnedRound = new(2f, 1.5f, 95), Hems = new(2f, 1.5f, 90), HemCurtain = new(2f, 1.45f, 110, .1f),
            BackIn = new(2.5f, 2.2f, 95), UnderGuard = new(2.5f, 1.5f, 100);
    }

    static class UtsushiStaging
    {
        /// <summary>
        /// The four moments its effects hang on: the tell on <paramref name="tell"/>, the release three frames before each blow, as its trail opens, the contact on
        /// the blow's first frame and the fading two after the last one is spent. What each draws goes by the move (docs/act2-sprite-moves/utsushi.md).
        /// </summary>
        internal static MoveDef Staged(this MoveDef m, int tell, bool heavy = false)
        {
            m.Cue(tell, heavy ? UtsushiAbilities.HeavyTellCue : UtsushiAbilities.TellCue, sound: false);
            foreach (var w in m.hits) m.Cue(w.from - 3, UtsushiAbilities.ReleaseCue, sound: false).Cue(w.from, UtsushiAbilities.ContactCue, sound: false);
            return m.Cue(Fighter.LastActiveFrame(m) + 2, UtsushiAbilities.FadeCue, sound: false);
        }
    }
}
