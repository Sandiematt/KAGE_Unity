using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Tsugumi's normal moves and two of her strings chest to chest, the others being in <see cref="TsugumiInside"/> (docs/act2-sprite-moves/tsugumi.md, docs/foe-move-sets.md). She fights two ways, and the two
    /// share no drawing.
    /// <para>
    /// "Delivery", upright at throwing distance: she touches him once or twice, never at the same height, and is gone again.
    /// </para>
    /// <list type="table">
    /// <item><term>P, or S</term><description>Paper Slit: the far knife drawn from her shoulder level across him.</description></item>
    /// <item><term>K, or S + down</term><description>Doorstep: she sinks, turns, and her heel goes along the deck at his ankles.</description></item>
    /// <item><term>P + back, or P + down</term><description>Wax Seal: both knives raised, held, and stamped down. An overhead.</description></item>
    /// <item><term>P + forward</term><description>At a held guard: Doorstep under a high one, Wax Seal over a low one.</description></item>
    /// <item><term>S or K + forward</term><description>Dart: a short run-in cut. The lunge.</description></item>
    /// <item><term>S + up</term><description>Rising Knife, against a jump (<see cref="TsugumiAbilities"/>).</description></item>
    /// </list>
    /// <para>
    /// "Return to Sender", low with both knives reversed: she comes in with her knee, her knives and from the air, and does not go away again.
    /// </para>
    /// <list type="table">
    /// <item><term>P, or S</term><description>Talon: one knife down at his face, the other up under his ribs.</description></item>
    /// <item><term>K, or S or K + forward</term><description>Flying Knee. The lunge.</description></item>
    /// <item><term>S or K + down</term><description>Skim: a glide along the deck and a cut at his ankles.</description></item>
    /// <item><term>P + back, or P + down</term><description>Stoop: up, the wings open, and down on him with both knives. An overhead.</description></item>
    /// <item><term>P + forward</term><description>At a held guard: Skim under a high one, Stoop over a low one.</description></item>
    /// <item><term>S + up</term><description>Homing Knee, against a jump.</description></item>
    /// </list>
    /// In the air she has one blow in each phase, straight down. She has no throw: a held guard is opened by height. Her frames are authored for the speed she
    /// plays them at (<see cref="ActTwoSubBossLadder.Tsugumi"/>), so a windup of 18 is still 15 on the clock.
    /// </summary>
    public class TsugumiMoves : FoeMoves
    {
        public readonly MoveDef slit, doorstep, waxSeal, waxSealAir, dart;
        public readonly MoveDef talon, skim, flyingKnee, stoop, stoopAir;

        // The far hand (her left) holds Blade and FistF, the near one (her right) BladeN and Fist. Each knife counts with the hand that holds it: up close he
        // stands inside its point.
        internal static readonly HitPoint[] FarKnife = { HitPoint.Blade, HitPoint.FistF }, NearKnife = { HitPoint.BladeN, HitPoint.Fist },
            Knives = { HitPoint.Blade, HitPoint.BladeN, HitPoint.FistF, HitPoint.Fist }, Hands = { HitPoint.FistF, HitPoint.Fist },
            Elbow = { HitPoint.Fist }, Knee = { HitPoint.KneeN }, Heel = { HitPoint.FootN, HitPoint.ShinN };

        // ---------------------------------------------------------------------------------------------- poses
        internal static Pose T() => new Pose().Dual();
        /// <summary>Delivery: weight on the back foot, the far knife's point at chin height, the near one low behind her hip.</summary>
        internal static Pose Ready() => TsugumiAbilities.Stance(new Pose());
        /// <summary>Return to Sender: low and forward, both knives turned back along her forearms.</summary>
        internal static Pose Sender() => T().Hip(0.05f, -0.27f, -12f).Chest(-24f).Head(24f).Feet(0.42f, -0.42f).HandF(0.40f, 0.86f).Blade(-164f).HandN(0.22f, 0.74f).BladeN(-158f);
        internal static Pose Lean(float hip, float drop, float chest) => T().Hip(hip, drop, chest * 0.5f).Chest(chest).Head(-chest * 0.8f).Feet(0.44f, -0.34f);
        /// <summary>Weight back on the far foot, ready to go.</summary>
        internal static Pose Wound(float drop) => T().Hip(-0.10f, drop, 6f).Chest(8f).Head(-6f).Feet(0.32f, -0.38f);

        static Pose SlitDrawn() => Wound(-0.18f).HandF(-0.10f, 1.18f).Blade(158f).HandN(-0.16f, 0.86f).BladeN(-40f);
        static Pose SlitCut() => Lean(0.12f, -0.18f, -14f).HandF(0.70f, 0.96f).Blade(6f).HandN(-0.26f, 0.90f).BladeN(-150f);
        static Pose SlitThrough() => Lean(0.13f, -0.20f, -18f).HandF(0.62f, 0.86f).Blade(-24f).HandN(-0.28f, 0.90f).BladeN(-156f);

        static Pose SweepCoil() => T().Hip(-0.04f, -0.36f, 8f).Chest(-10f).Head(6f).LegN(74f, -112f, 10f).FootF(-0.20f, 0.14f, -12f).HandF(0.24f, 1.00f).Blade(60f).HandN(-0.22f, 0.78f).BladeN(-120f);
        static Pose Sweep(float thigh) => T().Hip(0.12f, -0.43f, 8f).Chest(8f).Head(-6f).LegN(thigh, -2f, 24f).FootF(-0.26f, 0.15f, -26f).HandF(0.10f, 1.02f).Blade(96f).HandN(-0.38f, 0.60f).BladeN(-130f);

        static Pose SealRaised() => T().Hip(-0.05f, -0.03f, 6f).Chest(14f).Head(-10f).Feet(0.26f, -0.28f, 0.17f).HandF(0.03f, 1.66f).Blade(114f).HandN(0.09f, 1.62f).BladeN(124f);
        static Pose SealStruck() => Lean(0.13f, -0.24f, -22f).HandF(0.64f, 0.92f).Blade(-20f).HandN(0.62f, 0.88f).BladeN(-34f);
        static Pose SealPressed() => Lean(0.13f, -0.38f, -34f).HandF(0.56f, 0.52f).Blade(-38f).HandN(0.54f, 0.50f).BladeN(-52f);

        static Pose DartLow() => T().Hip(-0.10f, -0.28f, 8f).Chest(-26f).Head(18f).Feet(0.38f, -0.42f).HandF(-0.12f, 0.92f).Blade(168f).HandN(0.20f, 0.82f).BladeN(-30f);
        static Pose DartCut() => Lean(0.13f, -0.20f, -18f).HandF(0.72f, 0.96f).Blade(4f).HandN(-0.20f, 0.84f).BladeN(-150f);

        static Pose TalonRaised() => T().Hip(-0.02f, -0.20f, 2f).Chest(4f).Head(2f).Feet(0.36f, -0.38f).HandN(-0.06f, 1.50f).BladeN(-128f).HandF(0.34f, 0.96f).Blade(-150f);
        static Pose TalonDown() => Lean(0.13f, -0.20f, -16f).HandN(0.66f, 1.24f).BladeN(-38f).HandF(-0.06f, 0.90f).Blade(-120f);
        static Pose TalonPulled() => Lean(0.14f, -0.24f, -22f).HandN(0.60f, 1.02f).BladeN(-56f).HandF(-0.10f, 0.84f).Blade(-110f);
        static Pose HookLow() => Lean(0.02f, -0.32f, -14f).HandF(-0.08f, 0.66f).Blade(-66f).HandN(0.30f, 0.98f).BladeN(-120f);
        static Pose HookIn() => Lean(0.15f, -0.22f, -14f).HandF(0.74f, 0.86f).Blade(12f).HandN(-0.16f, 0.96f).BladeN(-140f);
        static Pose HookUp() => Lean(0.15f, -0.14f, -10f).HandF(0.66f, 1.02f).Blade(30f).HandN(-0.18f, 0.96f).BladeN(-140f);

        static Pose SkimWing() => T().Hip(0.02f, -0.38f, -10f).Chest(-30f).Head(26f).Feet(0.44f, -0.44f).HandN(-0.36f, 0.78f).BladeN(-168f).HandF(-0.30f, 0.94f).Blade(-172f);
        static Pose SkimCut(float knife) => T().Hip(0.14f, -0.45f, -16f).Chest(-34f).Head(30f).Feet(0.50f, -0.46f).HandN(0.68f, 0.36f).BladeN(knife).HandF(-0.34f, 0.92f).Blade(-168f);

        static Pose KneeCrouch() => T().Hip(0f, -0.38f, -8f).Chest(-24f).Head(20f).Feet(0.34f, -0.36f).HandN(0.10f, 0.76f).BladeN(-150f).HandF(0.18f, 0.84f).Blade(-150f);
        static Pose KneeDriven(float thigh) => T().Hip(0.18f, 0.02f, 6f).Chest(4f).Head(-2f).LegN(thigh, -114f, 10f).LegF(-26f, -58f, -20f).HandN(-0.30f, 0.98f).BladeN(-170f).HandF(-0.22f, 1.34f).Blade(150f);
        static Pose KneeLanded() => T().Hip(0.02f, -0.36f, -10f).Chest(-22f).Head(20f).Feet(0.40f, -0.34f).HandN(0.12f, 0.68f).BladeN(-150f).HandF(0.30f, 0.80f).Blade(-150f);

        static Pose StoopCrouch() => T().Hip(0f, -0.40f, -6f).Chest(-26f).Head(24f).Feet(0.32f, -0.34f).HandN(-0.22f, 0.66f).BladeN(-150f).HandF(-0.14f, 0.74f).Blade(-150f);
        internal static Pose StoopHang() => T().Hip(0f, 0f, 4f).Chest(10f).Head(-14f).LegN(58f, -100f).LegF(24f, -80f).HandN(0.08f, 1.64f).BladeN(-100f).HandF(0.02f, 1.68f).Blade(-100f);
        internal static Pose StoopPoint() => T().Hip(0.04f, 0f, -14f).Chest(-30f).Head(24f).LegN(44f, -76f).LegF(6f, -60f).HandN(0.44f, 0.82f).BladeN(-62f).HandF(0.46f, 0.86f).Blade(-56f);
        internal static Pose StoopDown() => T().Hip(0.06f, -0.42f, -12f).Chest(-36f).Head(30f).Feet(0.36f, -0.36f).HandN(0.50f, 0.48f).BladeN(-58f).HandF(0.52f, 0.52f).Blade(-50f);

        /// <summary>The builder she names (<see cref="CharacterDef.moveSet"/>).</summary>
        public static MoveSet Build(MoveSet family) => new TsugumiMoves(family);

        public TsugumiMoves(MoveSet family) : base(family)
        {
            // ---------------------------------------------------------------- Delivery
            slit = SlitMove();

            doorstep = DoorstepMove();

            waxSeal = new MoveDef("tsugumi.waxSeal", "Wax Seal", 68)
                .Key(10, SealRaised(), Ease.OutQuad).Key(23, SealRaised())
                .Key(26, SealStruck().HandF(0.69f, 0.83f).Blade(-34f), Ease.InCubic).Key(27, SealStruck().HandF(0.69f, 0.83f).Blade(-34f))
                .Key(30, SealPressed().HandF(0.55f, 0.51f).Blade(-40f), Ease.Linear).Key(42, SealPressed())
                .Key(68, Ready(), Ease.InOutQuad)
                .Travel(16, 26, .46f).Travel(46, 60, -.40f)
                .Hit(26, 30, Knives, 9, HitLevel.Overhead, new Vector2(2.0f, 0.4f), stun: 26, hitstop: 9, shake: 0.26f, heavy: true, otg: true, radius: 0.11f, postureMul: 1.4f).Vector(StrikeVector.HighOverhead)
                .Cue(4, TsugumiAbilities.SealTellCue, sound: false).Accent(26, TsugumiAbilities.SealStampCue).Cue(40, TsugumiAbilities.FadeCue, sound: false)
                .Fx(4, 4, FxKind.Glint).Fx(28, 28, FxKind.Dust).Sword();

            // out of her jump: she hangs with both knives up, then falls on them
            waxSealAir = Drop("tsugumi.waxSeal.air", "Airmail", SealRaised(), SealStruck(), SealPressed(), Ready(), TsugumiAbilities.SealTellCue, TsugumiAbilities.SealStampCue, 7);

            dart = new MoveDef("tsugumi.dart", "Dart", 48)
                .Key(9, DartLow(), Ease.OutQuad).Key(17, DartLow())
                .Key(20, DartCut(), Ease.OutExpo).Key(28, DartCut())
                .Key(48, Ready(), Ease.InOutQuad)
                .Travel(12, 21, 1.00f).Travel(22, 25, .12f)
                .Hit(20, 25, FarKnife, 5, HitLevel.Mid, new Vector2(2.0f, 0.2f), stun: 20, hitstop: 5, shake: 0.10f, radius: 0.12f).Vector(StrikeVector.Mid)
                .Cue(6, TsugumiAbilities.DashTellCue, sound: false).Accent(20, TsugumiAbilities.DashCutCue).Cue(29, TsugumiAbilities.FadeCue, sound: false)
                .Fx(12, 12, FxKind.Dust).Sword().Cancel(26);

            // ---------------------------------------------------------------- Return to Sender
            talon = TalonMove();

            skim = new MoveDef("tsugumi.skim", "Skim", 52)
                .Key(8, SkimWing(), Ease.OutQuad).Key(17, SkimWing())
                .Key(20, SkimCut(-24f), Ease.OutExpo).Key(22, SkimCut(-24f))
                .Key(25, SkimCut(-6f), Ease.InCubic).Key(31, SkimCut(-6f))
                .Key(52, Sender(), Ease.InOutQuad)
                .Travel(9, 20, 1.05f).Travel(21, 26, .14f)
                .Hit(20, 25, NearKnife, 6, HitLevel.Low, new Vector2(1.2f, 0f), stun: 24, hitstop: 5, shake: 0.12f, radius: 0.12f).Vector(StrikeVector.Low)
                .Cue(5, TsugumiAbilities.SkimTellCue, sound: false).Accent(20, TsugumiAbilities.SkimCutCue).Cue(30, TsugumiAbilities.FadeCue, sound: false)
                .Fx(10, 10, FxKind.Dust).Sword().Cancel(26);

            flyingKnee = new MoveDef("tsugumi.flyingKnee", "Flying Knee", 58)
                .Key(9, KneeCrouch(), Ease.OutQuad).Key(16, KneeCrouch())
                .Key(20, KneeDriven(100f), Ease.OutExpo).Key(22, KneeDriven(100f))
                .Key(26, KneeDriven(108f), Ease.InCubic).Key(31, KneeDriven(92f))
                .Key(37, KneeLanded(), Ease.OutQuad).Key(43, KneeLanded())
                .Key(58, Sender(), Ease.InOutQuad)
                .Travel(16, 27, 1.45f).Move(16, 16, 7.25f, 4.4f, true)
                .Hit(20, 26, Knee, 8, HitLevel.Mid, new Vector2(3.0f, 0.8f), stun: 24, hitstop: 8, shake: 0.20f, heavy: true, radius: 0.16f, postureMul: 1.3f).Vector(StrikeVector.Thrust)
                .Cue(4, TsugumiAbilities.KneeTellCue, sound: false).Cue(16, TsugumiAbilities.KneeLeapCue, sound: false).Cue(20, TsugumiAbilities.KneeHitCue, sound: false).Cue(37, TsugumiAbilities.FadeCue, sound: false)
                .Fx(16, 16, FxKind.Dust).Fx(37, 37, FxKind.Dust).Cancel(39);

            stoop = Stoop("tsugumi.stoop", "Stoop", 10)
                .Cue(5, TsugumiAbilities.StoopTellCue, sound: false).Fx(5, 5, FxKind.Glint);
            stoopAir = Drop("tsugumi.stoop.air", "Falling Post", StoopHang(), StoopPoint(), StoopDown(), Sender(), TsugumiAbilities.StoopTellCue, TsugumiAbilities.StoopFallCue, 8);

            slit.chain[Btn.K] = doorstep;
            slit.chain[Btn.P] = waxSeal;
            dart.chain[Btn.K] = doorstep;
            dart.chain[Btn.S] = slit;
            doorstep.chain[Btn.P] = waxSeal;
            talon.chain[Btn.K] = flyingKnee;
            talon.chain[Btn.S] = skim;
            talon.chain[Btn.P] = stoop;
            skim.chain[Btn.K] = flyingKnee;
            skim.chain[Btn.P] = stoop;
            flyingKnee.chain[Btn.S] = talon;
        }

        // ---------------------------------------------------------------------------------------------- shared shapes
        /// <summary>Paper Slit. Written once for its button and for the strings that are cut from it (<see cref="TsugumiInside"/>), as are Doorstep and Talon.</summary>
        internal static MoveDef SlitMove() => new MoveDef("tsugumi.slit", "Paper Slit", 44)
            .Key(9, SlitDrawn(), Ease.OutQuad).Key(15, SlitDrawn())
            .Key(18, SlitCut(), Ease.OutExpo).Key(19, SlitCut())
            .Key(21, SlitThrough(), Ease.InCubic).Key(27, SlitThrough())
            .Key(44, Ready(), Ease.InOutQuad)
            .Travel(8, 18, .32f).Travel(27, 38, -.32f)
            .Hit(18, 21, FarKnife, 5, HitLevel.Mid, new Vector2(1.2f, 0.2f), stun: 20, hitstop: 5, shake: 0.09f, radius: 0.10f).Vector(StrikeVector.Mid)
            .Cue(4, TsugumiAbilities.SlitTellCue, sound: false).Accent(18, TsugumiAbilities.SlitCutCue).Cue(24, TsugumiAbilities.FadeCue, sound: false)
            .Sword().Cancel(22);

        internal static MoveDef DoorstepMove() => new MoveDef("tsugumi.doorstep", "Doorstep", 48)
            .Key(9, SweepCoil(), Ease.OutQuad).Key(17, SweepCoil())
            .Key(20, Sweep(66f), Ease.OutExpo).Key(22, Sweep(66f))
            .Key(25, Sweep(60f), Ease.InCubic).Key(30, Sweep(60f))
            .Key(48, Ready(), Ease.InOutQuad)
            .Travel(8, 20, .34f).Travel(30, 42, -.34f)
            .Hit(20, 25, Heel, 6, HitLevel.Low, new Vector2(1.5f, 0f), stun: 22, hitstop: 5, shake: 0.10f, radius: 0.12f).Vector(StrikeVector.Low)
            .Cue(5, TsugumiAbilities.SweepTellCue, sound: false).Accent(20, TsugumiAbilities.SweepCutCue).Cue(29, TsugumiAbilities.FadeCue, sound: false)
            .Fx(18, 18, FxKind.Dust).Cancel(26);

        internal static MoveDef TalonMove() => new MoveDef("tsugumi.talon", "Talon", 63)
            .Key(9, TalonRaised(), Ease.OutQuad).Key(16, TalonRaised())
            .Key(19, TalonDown(), Ease.OutExpo).Key(20, TalonDown())
            .Key(22, TalonPulled(), Ease.InCubic)
            .Key(30, HookLow(), Ease.InOutQuad).Key(33, HookLow())
            .Key(36, HookIn(), Ease.OutExpo).Key(37, HookIn())
            .Key(40, HookUp(), Ease.InCubic).Key(45, HookUp())
            .Key(63, Sender(), Ease.InOutQuad)
            .Travel(9, 19, .34f).Travel(28, 36, .26f)
            .Hit(19, 22, NearKnife, 4, HitLevel.High, new Vector2(0.6f, 0f), stun: 24, hitstop: 5, shake: 0.09f, radius: 0.11f).Vector(StrikeVector.HighOverhead)
            .Hit(36, 40, FarKnife, 5, HitLevel.Mid, new Vector2(1.6f, 0.4f), stun: 22, hitstop: 6, shake: 0.12f, radius: 0.11f).Vector(StrikeVector.Upward)
            .Cue(4, TsugumiAbilities.TalonTellCue, sound: false).Accent(19, TsugumiAbilities.TalonCutCue).Accent(36, TsugumiAbilities.TalonCutCue)
            .Cue(44, TsugumiAbilities.FadeCue, sound: false).Sword().Cancel(41);

        /// <summary>The knee of her leap for a Kage she already stands against: a hop into him instead of a jump at him.</summary>
        internal static MoveDef KneeInside() => new MoveDef("tsugumi.knee.inside", "Knee", 46)
            .Key(7, KneeCrouch(), Ease.OutQuad).Key(14, KneeCrouch())
            .Key(18, KneeDriven(100f), Ease.OutExpo).Key(20, KneeDriven(100f))
            .Key(24, KneeDriven(108f), Ease.InCubic).Key(30, KneeLanded(), Ease.OutQuad)
            .Travel(14, 24, .40f).Move(14, 14, 2.2f, 2.2f, true)
            .Hit(18, 24, Knee, 5, HitLevel.Mid, new Vector2(1f, 0f), radius: 0.16f).Vector(StrikeVector.Thrust)
            .Fx(14, 14, FxKind.Dust);

        /// <summary>
        /// Up over the spot where he stood on frame 12, a hang with the wings open, and down in front of it. Whoever has left that spot is not hit. The answer of
        /// her False Address is the same leap (<see cref="TsugumiAbilities"/>), and the dives of Dead Letters are drawn from it.
        /// </summary>
        internal static MoveDef Stoop(string id, string name, int dmg) => new MoveDef(id, name, 72)
            .Key(6, StoopCrouch(), Ease.OutQuad).Key(12, StoopCrouch())
            .Key(20, StoopHang(), Ease.OutQuad).Key(28, StoopHang())
            .Key(32, StoopPoint(), Ease.InCubic).Key(33, StoopPoint())
            .Key(36, StoopDown(), Ease.InCubic).Key(48, StoopDown())
            .Key(72, Sender(), Ease.InOutQuad)
            .Vault(12, 35, -0.72f, 1.9f, 0.3f, 0.35f).NoPush(12, 34)
            .Hit(32, 36, Knives, dmg, HitLevel.Overhead, new Vector2(2.2f, 0.6f), stun: 28, hitstop: 10, shake: 0.30f, heavy: true, otg: true, radius: 0.12f, postureMul: 1.4f).Vector(StrikeVector.HighOverhead)
            .Accent(20, TsugumiAbilities.StoopWingsCue).Accent(29, TsugumiAbilities.StoopFallCue).Cue(35, TsugumiAbilities.StoopLandCue, sound: false).Cue(48, TsugumiAbilities.FadeCue, sound: false)
            .Fx(12, 12, FxKind.Dust).Fx(35, 35, FxKind.Dust).Sword();

        /// <summary>The one blow she has in the air: a hang, both knives over her head, and straight down on them.</summary>
        static MoveDef Drop(string id, string name, Pose raised, Pose struck, Pose down, Pose rest, string tell, string cut, int dmg) => new MoveDef(id, name, 66)
            .Key(6, raised, Ease.OutQuad).Key(19, raised)
            .Key(22, struck, Ease.InCubic).Key(33, struck)
            .Key(38, down, Ease.OutQuad).Key(46, down)
            .Key(66, rest, Ease.InOutQuad)
            .Hang(1, 19)
            .Move(1, 19, 0f).Move(20, 20, 3.4f, -11.5f, true).Move(21, 33, 3.4f).Move(34, 66, 0f)
            .Hit(22, 33, Knives, dmg, HitLevel.Overhead, new Vector2(1.4f, 0f), stun: 24, hitstop: 7, shake: 0.18f, heavy: true, otg: true, radius: 0.12f).Vector(StrikeVector.HighOverhead)
            .Cue(3, tell, sound: false).Accent(22, cut).Cue(40, TsugumiAbilities.FadeCue, sound: false)
            .Fx(3, 3, FxKind.Glint).Sword().Air(endsOnLanding: false);

        /// <summary>The same leap knee as her lunge, thrown up instead of forward: her Rising Knife once she is the Sender (<see cref="AbilityDef"/>, MoveDef.variantFor).</summary>
        internal static MoveDef HomingKnee() => new MoveDef("tsugumi.risingKnife.sender", "Homing Knee", 56)
            .Key(7, KneeCrouch(), Ease.OutQuad).Key(14, KneeCrouch())
            .Key(18, KneeDriven(104f), Ease.OutExpo).Key(20, KneeDriven(104f))
            .Key(25, KneeDriven(116f), Ease.InCubic).Key(34, KneeDriven(92f))
            .Key(42, KneeLanded(), Ease.OutQuad).Key(46, KneeLanded())
            .Key(56, Sender(), Ease.InOutQuad)
            .Travel(15, 25, .55f).Move(15, 15, 3f, 7.0f, true)
            .Hit(18, 25, Knee, 7, HitLevel.Mid, new Vector2(1.2f, 3.8f), stun: 24, hitstop: 7, shake: 0.18f, launch: true, radius: 0.20f).Vector(StrikeVector.Upward).Crit()
            .Cue(4, TsugumiAbilities.RiseTellCue, sound: false).Cue(15, TsugumiAbilities.KneeLeapCue, sound: false).Accent(18, TsugumiAbilities.RiseCutCue).Cue(42, TsugumiAbilities.FadeCue, sound: false)
            .Fx(15, 15, FxKind.Dust);

        // ---------------------------------------------------------------------------------------------- chest to chest
        static Pose BackHeld(Pose p) => p.HandF(-0.14f, 0.92f).Blade(150f);
        static Pose ElbowOut() => BackHeld(T().Hip(0.13f, -0.17f, -10f).Chest(-18f).Head(14f).Feet(0.45f, -0.32f)).HandN(0.46f, 1.08f, 120f).BladeN(150f);
        static Pose HeelUp() => BackHeld(T().Hip(-0.02f, -0.06f, 8f).Chest(8f).Head(-6f).LegN(92f, -96f, 10f).FootF(-0.14f, 0.13f)).HandN(0.30f, 1.12f).BladeN(110f);
        static Pose HeelDown() => BackHeld(T().Hip(0.10f, -0.20f, -7f).Chest(-14f).Head(10f).FootN(0.55f, 0.13f).FootF(-0.26f, 0.14f, -16f)).HandN(0.28f, 1.08f).BladeN(110f);
        static Pose RingsBack() => Wound(-0.20f).HandN(-0.12f, 0.94f).BladeN(168f).HandF(-0.08f, 0.98f).Blade(168f);
        static Pose RingsOut() => T().Hip(0.17f, -0.20f, -13f).Chest(-26f).Head(20f).Feet(0.48f, -0.33f).HandN(0.76f, 0.88f).BladeN(172f).HandF(0.78f, 0.92f).Blade(172f);

        /// <summary>
        /// Cold Call, Delivery: he has come to the door himself. An elbow under his chin, a heel on his foot, and the rings of both knives into his middle,
        /// which puts her back where she can throw.
        /// </summary>
        internal static readonly MoveDef ColdCall = new MoveDef("tsugumi.coldCall", "Cold Call", 85)
            .Key(7, BackHeld(Wound(-0.18f)).HandN(-0.12f, 1.04f).BladeN(120f), Ease.OutQuad).Key(16, BackHeld(Wound(-0.18f)).HandN(-0.14f, 1.04f).BladeN(120f))
            .Key(19, ElbowOut(), Ease.OutQuad).Key(22, ElbowOut())
            .Key(29, HeelUp(), Ease.InOutQuad).Key(33, HeelUp())
            .Key(36, HeelDown(), Ease.OutQuad).Key(39, HeelDown())
            .Key(47, RingsBack(), Ease.InOutQuad).Key(51, RingsBack())
            .Key(55, RingsOut(), Ease.OutQuad).Key(58, RingsOut())
            .Key(85, Ready(), Ease.InOutQuad)
            .Travel(9, 17, .24f).Travel(27, 34, .10f).Travel(44, 53, .18f).Travel(61, 76, -.62f)
            .Hit(18, 21, Elbow, 3, HitLevel.High, new Vector2(0.5f, 0f), stun: 20, hitstop: 5, shake: 0.10f, radius: 0.13f).Vector(StrikeVector.Mid)
            .Hit(35, 39, Heel, 3, HitLevel.Low, new Vector2(0.4f, 0f), stun: 20, hitstop: 5, shake: 0.10f, radius: 0.13f).Vector(StrikeVector.Low)
            .Hit(54, 58, Hands, 5, HitLevel.Mid, new Vector2(2.8f, 0.3f), stun: 24, hitstop: 8, shake: 0.20f, heavy: true, radius: 0.14f, postureMul: 1.3f).Vector(StrikeVector.Thrust)
            .Cue(4, TsugumiAbilities.ColdCallTellCue, sound: false).Cue(18, TsugumiAbilities.ColdCallBlowCue, sound: false).Cue(35, TsugumiAbilities.ColdCallBlowCue, sound: false)
            .Cue(54, TsugumiAbilities.ColdCallBlowCue, sound: false).Cue(62, TsugumiAbilities.FadeCue, sound: false).Fx(35, 35, FxKind.Dust);

        static Pose StabNear(float x, float y, float knife) => Lean(0.13f, -0.24f, -18f).HandN(x, y).BladeN(knife).HandF(-0.06f, 0.84f).Blade(-60f);
        static Pose StabFar(float x, float y, float knife) => Lean(0.13f, -0.20f, -16f).HandF(x, y).Blade(knife).HandN(-0.10f, 0.80f).BladeN(-60f);
        static Pose StabLow(float knife) => T().Hip(0.12f, -0.43f, -14f).Chest(-32f).Head(28f).Feet(0.46f, -0.42f).HandN(0.60f, 0.38f).BladeN(knife).HandF(0.10f, 0.92f).Blade(-60f);
        static Pose BetweenFar() => Lean(0.06f, -0.26f, -14f).HandF(0.02f, 1.02f).Blade(-40f).HandN(0.24f, 0.86f).BladeN(-50f);
        static Pose BetweenLow() => Lean(0.06f, -0.34f, -22f).HandN(0.02f, 0.70f).BladeN(-50f).HandF(0.26f, 0.98f).Blade(-60f);
        static Pose BothBack() => T().Hip(-0.06f, -0.22f, 4f).Chest(6f).Head(0f).Feet(0.36f, -0.38f).HandN(-0.14f, 1.06f).BladeN(-30f).HandF(-0.10f, 1.12f).Blade(-20f);
        static Pose BothIn() => Lean(0.16f, -0.24f, -24f).HandN(0.62f, 0.86f).BladeN(4f).HandF(0.64f, 0.92f).Blade(-6f);
        static Pose BothOut() => Lean(0.17f, -0.24f, -26f).HandN(0.66f, 0.82f).BladeN(-10f).HandF(0.68f, 0.96f).Blade(12f);

        /// <summary>
        /// Express, Return to Sender: ribs, throat, thigh, and both knives at once. One beat between any two, a longer one before the low stab and before the last.
        /// </summary>
        internal static readonly MoveDef Express = new MoveDef("tsugumi.express", "Express", 96)
            .Key(7, Lean(-0.02f, -0.28f, -10f).HandN(-0.12f, 0.84f).BladeN(-40f).HandF(0.24f, 0.98f).Blade(-60f), Ease.OutQuad).Key(16, Lean(-0.02f, -0.28f, -10f).HandN(-0.14f, 0.84f).BladeN(-36f).HandF(0.24f, 0.98f).Blade(-60f))
            .Key(18, StabNear(0.56f, 0.90f, 0f), Ease.OutExpo).Key(21, StabNear(0.56f, 0.90f, 0f))
            .Key(28, BetweenFar(), Ease.InOutQuad).Key(31, BetweenFar())
            .Key(33, StabFar(0.56f, 1.10f, 6f), Ease.OutExpo).Key(36, StabFar(0.56f, 1.12f, 8f))
            .Key(44, BetweenLow(), Ease.InOutQuad).Key(48, BetweenLow())
            .Key(50, StabLow(-18f), Ease.OutExpo).Key(53, StabLow(-10f))
            .Key(62, BothBack(), Ease.InOutQuad).Key(66, BothBack())
            .Key(69, BothIn(), Ease.OutExpo).Key(73, BothOut(), Ease.InCubic).Key(80, BothOut())
            .Key(96, Sender(), Ease.InOutQuad)
            .Travel(9, 17, .20f).Travel(26, 32, .08f).Travel(42, 49, .10f).Travel(60, 68, .16f)
            .Hit(18, 20, NearKnife, 2, HitLevel.Mid, new Vector2(0.4f, 0f), stun: 18, hitstop: 4, shake: 0.07f, radius: 0.11f).Vector(StrikeVector.Thrust)
            .Hit(33, 35, FarKnife, 2, HitLevel.High, new Vector2(0.4f, 0f), stun: 20, hitstop: 4, shake: 0.07f, radius: 0.11f).Vector(StrikeVector.Thrust)
            .Hit(50, 53, NearKnife, 3, HitLevel.Low, new Vector2(0.4f, 0f), stun: 22, hitstop: 5, shake: 0.09f, radius: 0.12f).Vector(StrikeVector.Low)
            .Hit(69, 73, Knives, 5, HitLevel.Mid, new Vector2(2.4f, 0.4f), stun: 24, hitstop: 8, shake: 0.20f, heavy: true, radius: 0.12f, postureMul: 1.3f).Vector(StrikeVector.Thrust)
            .Cue(4, TsugumiAbilities.ExpressTellCue, sound: false).Accent(18, TsugumiAbilities.ExpressStabCue).Accent(33, TsugumiAbilities.ExpressStabCue)
            .Accent(50, TsugumiAbilities.ExpressStabCue).Accent(69, TsugumiAbilities.ExpressStabCue).Cue(78, TsugumiAbilities.FadeCue, sound: false).Sword();

        // ---------------------------------------------------------------------------------------------- buttons
        /// <summary>
        /// "Return to Sender", her second phase, from the frame she begins to show it (<see cref="PhaseController.InStance"/>). Until then she still has the first
        /// phase's moves: a string of hers may ask for one in the moment between the two.
        /// </summary>
        internal static bool IsSender(Fighter self) => self?.Phases != null && self.Phases.Index > 0 && self.Phases.InStance;

        /// <summary>He holds his guard low: it opens from above.</summary>
        static bool GuardsLow(Fighter self) => self?.opponent != null && self.opponent.IsGuarding && self.opponent.LowGuard;

        public override MoveDef Select(Btn b, int fwd, int dy, bool air, Fighter self)
        {
            bool sender = IsSender(self);
            if (b is not (Btn.P or Btn.K or Btn.S)) return null;
            if (air) return sender ? stoopAir : waxSealAir;
            if (sender) return b switch
            {
                Btn.P => dy < 0 || fwd < 0 ? stoop : fwd > 0 ? GuardsLow(self) ? stoop : skim : talon,
                Btn.K => dy < 0 ? skim : flyingKnee,
                _ => dy > 0 ? TsugumiAbilities.HomingKnee : dy < 0 ? skim : fwd > 0 ? flyingKnee : talon,
            };
            return b switch
            {
                Btn.P => dy < 0 || fwd < 0 ? waxSeal : fwd > 0 ? GuardsLow(self) ? waxSeal : doorstep : slit,
                Btn.K => dy < 0 ? doorstep : fwd > 0 ? dart : doorstep,
                _ => dy > 0 ? TsugumiAbilities.RisingKnife : dy < 0 ? doorstep : fwd > 0 ? dart : slit,
            };
        }

        public override IEnumerable<MoveDef> Own => new[] { slit, doorstep, waxSeal, waxSealAir, dart, talon, skim, flyingKnee, stoop, stoopAir };

        // ---------------------------------------------------------------------------------------------- strings
        internal override AttackPattern[] Book(AiTuning t) => Book(t, 0);

        internal override AttackPattern[] Book(AiTuning t, int phase) => phase == 0
            ? new[]
            {
                // "Delivery": one touch, or two at different heights, and out of reach again
                new AttackPattern("deliver", Deliver, new PatternStep(Btn.S), AttackPatterns.Link(Btn.K, PatternResult.Hit)),
                new AttackPattern("ring and run", RingAndRun, new PatternStep(Btn.K), AttackPatterns.Link(Btn.P, PatternResult.Hit)),
                new AttackPattern("dart", Darts, new PatternStep(Btn.S, 1), AttackPatterns.Link(Btn.K, PatternResult.Block)),
                new AttackPattern("seal", Seals, new PatternStep(Btn.P, -1)),
                new AttackPattern("open the guard", Guards, new PatternStep(Btn.P, 1, gate: PatternGate.Guarding)),
                new AttackPattern("anti-air", t.antiAir, new PatternStep(Btn.S, vertical: 1, gate: PatternGate.Airborne)),
                new AttackPattern("punish", t.opening, new PatternStep(Btn.S, gate: PatternGate.Recovering), AttackPatterns.Link(Btn.K, PatternResult.Hit)),
                new AttackPattern("punish low", t.opening, new PatternStep(Btn.K, gate: PatternGate.Recovering)),
                new AttackPattern("punish far", OpeningFar, new PatternStep(Btn.S, 1, gate: PatternGate.Recovering), AttackPatterns.Link(Btn.S, PatternResult.Hit)),
                new AttackPattern("wake", t.wake, new PatternStep(Btn.S, gate: PatternGate.Down)),
                new AttackPattern("wake low", t.wake, new PatternStep(Btn.K, gate: PatternGate.Down)),
                new AttackPattern("wake seal", WakeOver, new PatternStep(Btn.P, -1, gate: PatternGate.Down)),
            }
            : new[]
            {
                // "Return to Sender": the strings run on whatever he does, and every link is at another height than the one before
                new AttackPattern("face and floor", FaceFloor, new PatternStep(Btn.P), AttackPatterns.Link(Btn.S)),
                new AttackPattern("face and sky", FaceSky, new PatternStep(Btn.P), AttackPatterns.Link(Btn.P)),
                new AttackPattern("skim and rise", SkimRise, new PatternStep(Btn.K, vertical: -1), AttackPatterns.Link(Btn.K)),
                new AttackPattern("skim and stoop", SkimStoop, new PatternStep(Btn.S, vertical: -1), AttackPatterns.Link(Btn.P, PatternResult.Block)),
                new AttackPattern("knee in", KneeIn, new PatternStep(Btn.K), AttackPatterns.Link(Btn.S)),
                new AttackPattern("stoop", Stoops, new PatternStep(Btn.P, -1)),
                new AttackPattern("open the guard", Guards, new PatternStep(Btn.P, 1, gate: PatternGate.Guarding)),
                new AttackPattern("anti-air", t.antiAir, new PatternStep(Btn.S, vertical: 1, gate: PatternGate.Airborne)),
                new AttackPattern("punish", t.opening, new PatternStep(Btn.P, gate: PatternGate.Recovering), AttackPatterns.Link(Btn.K, PatternResult.Hit)),
                new AttackPattern("punish low", t.opening, new PatternStep(Btn.S, vertical: -1, gate: PatternGate.Recovering), AttackPatterns.Link(Btn.K, PatternResult.Hit)),
                new AttackPattern("punish far", OpeningFar, new PatternStep(Btn.K, gate: PatternGate.Recovering), AttackPatterns.Link(Btn.S, PatternResult.Hit)),
                new AttackPattern("wake", t.wake, new PatternStep(Btn.P, gate: PatternGate.Down), AttackPatterns.Link(Btn.S, PatternResult.Block)),
                new AttackPattern("wake low", t.wake, new PatternStep(Btn.S, vertical: -1, gate: PatternGate.Down)),
                new AttackPattern("wake stoop", WakeOver, new PatternStep(Btn.P, -1, gate: PatternGate.Down)),
            };

        // weight, furthest distance in metres, cooldown in frames, lowest AI level
        static readonly AiTuning.PatternBand Deliver = new(3f, 1.55f, 60), RingAndRun = new(2f, 1.3f, 80), Darts = new(2.5f, 2.5f, 90), Seals = new(1.4f, 1.5f, 130), Guards = new(3f, 1.35f, 85),
            OpeningFar = new(1f, 2.6f, 45), WakeOver = new(0.7f, 1.8f, 100),
            FaceFloor = new(3f, 1.5f, 80), FaceSky = new(1.8f, 1.5f, 130, 0.1f), SkimRise = new(2.5f, 2.2f, 95), SkimStoop = new(1.6f, 2.2f, 120, 0.1f), KneeIn = new(2.5f, 2.4f, 85), Stoops = new(1.6f, 2.4f, 140);
    }
}
