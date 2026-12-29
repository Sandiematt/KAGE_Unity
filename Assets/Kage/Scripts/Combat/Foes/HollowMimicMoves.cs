using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The Hollow Mimic's moves (docs/act2-sprite-moves/hollow_mimic.md): what an echo kept of Kage's throw. It fights from the length of a throw, so
    /// everything it does chest to chest gets it back there, and half of what it does from there is a throw. The other half only looks like one.
    /// <list type="table">
    /// <item><term>P</term><description>Borrowed Knuckle: the left crescent's ring in the face. K after it kicks off.</description></item>
    /// <item><term>K</term><description>Room to Throw: a boot that shoves Kage out and carries the Mimic back off him.</description></item>
    /// <item><term>S</term><description>Three from Memory: neck, belly, and after a wait the ankles.</description></item>
    /// <item><term>S + forward</term><description>Stolen Step into a spent blow; from further off, Stay, two strides after a retreat.</description></item>
    /// <item><term>S + down, or P + down</term><description>Ankle Moon: a low cut, also at a Kage on the floor.</description></item>
    /// <item><term>K + down</term><description>Two Moons Down: both crescents from overhead. Its heavy blow, and its longest stand after one.</description></item>
    /// <item><term>S + up</term><description>Moon Up: against a jump.</description></item>
    /// <item><term>S + back</term><description>Cracked Mirror: a light blow from the front it catches is answered with Yours, which is P + back too.</description></item>
    /// <item><term>X</term><description>Like You Threw: Kage's knife, from a throw long enough to read.</description></item>
    /// <item><term>K + forward</term><description>Empty Hand: the same throw with nothing in it, and a cut under the guard it raised.</description></item>
    /// <item><term>X + forward</term><description>Borrowed Moon, its signature: the right crescent flies out past Kage, hangs there and comes home.</description></item>
    /// </list>
    /// P + forward, the shared AI's answer to a held guard, is the ankles under a high one and the two moons on a low one. Special + Down is still Kage's
    /// own knife (Fighter.Kunai.cs). It leaves at the same three tenths of its move as Like You Threw, so one drawing shows both. It has no throw
    /// of the body and nothing in the air. The left crescent is <see cref="HitPoint.BladeN"/>, the right one <see cref="HitPoint.Blade"/>.
    /// </summary>
    public sealed class HollowMimicMoves : FoeMoves
    {
        public readonly MoveDef knuckle, room, phrase, step, chase, ankle, moons, rise, mirror, yours, knife, lie, borrowed;

        /// <summary>Chest to chest (<see cref="CloseString"/>): the ring in his face and the moon at his ankles; or the ring, the boot and both moons from above.</summary>
        public readonly MoveDef ringAndAnkle, noRoom;
        public const string RingAndAnkle = "mimic.ringAndAnkle", NoRoom = "mimic.noRoom", ShoveId = "mimic.room";

        // ---- cues. Whoever plays one reads the move from args.owner.move ----
        /// <summary>The weapon that is about to strike gathers: the left crescent, the right one, both, the boot.</summary>
        public const string TellNearCue = "mimic.tell.near", TellFarCue = "mimic.tell.far", TellBothCue = "mimic.tell.both", TellFootCue = "mimic.tell.foot";
        /// <summary>It comes away, three or four frames before it is live.</summary>
        public const string LooseNearCue = "mimic.loose.near", LooseFarCue = "mimic.loose.far", LooseBothCue = "mimic.loose.both", LooseFootCue = "mimic.loose.foot";
        /// <summary>The first live frame of a blow, by the weapon that makes it.</summary>
        public const string CutNearCue = "mimic.cut.near", CutFarCue = "mimic.cut.far", CutBothCue = "mimic.cut.both", KnuckleCue = "mimic.cut.knuckle", KickCue = "mimic.cut.foot";
        /// <summary>A blow of its own touched Kage, or his guard, at the place it did (<see cref="OnBlow"/>). A thrown knife or crescent has cues of its own.</summary>
        public const string ContactCue = "mimic.contact", GuardedCue = "mimic.guarded";
        public const string KnifeTellCue = "mimic.knife.tell", KnifeThrowCue = "mimic.knife.throw", KnifeFlightCue = "mimic.knife.flight", KnifeHitCue = "mimic.knife.hit", KnifeEndCue = "mimic.knife.end";
        /// <summary>The false throw: ash between the fingers where the knife would shine, and ash let go.</summary>
        public const string LieTellCue = "mimic.lie.tell", LieThrowCue = "mimic.lie.throw";
        /// <summary>The stance is up and catches, it caught a blow, it is spent and stands open.</summary>
        public const string MirrorRaiseCue = "mimic.mirror.raise", MirrorCatchCue = "mimic.mirror.catch", MirrorSpentCue = "mimic.mirror.spent";
        public const string MoonTellCue = "mimic.moon.tell", MoonThrowCue = "mimic.moon.throw", MoonTurnCue = "mimic.moon.turn", MoonCallCue = "mimic.moon.call", MoonHomeCue = "mimic.moon.home",
            MoonFlightCue = "mimic.moon.flight", MoonHitCue = "mimic.moon.hit", MoonEndCue = "mimic.moon.end";

        static readonly HitPoint[] Near = { HitPoint.BladeN }, Far = { HitPoint.Blade }, Both = { HitPoint.Blade, HitPoint.BladeN }, Ring = { HitPoint.Fist }, Boot = { HitPoint.FootN };

        // ---- poses, in metres before the body scale of .96. Each key gets one of its own ----
        static Pose P() => new Pose().Dual();

        /// <summary>Between moves: its weight on the back foot, the left crescent high and upright, the right one low and level.</summary>
        static Pose Watch() => P().Hip(-.06f, -.14f, 5f).Chest(-4f).Head(2f).Feet(.30f, -.32f).HandN(.30f, 1.26f).BladeN(72f).HandF(.12f, .84f).Blade(14f);

        static Pose KnuckleBack() => P().Hip(-.04f, -.14f, 1f).Chest(2f).Head(0f).Feet(.28f, -.31f).HandN(.10f, 1.22f).BladeN(112f).HandF(.04f, .86f).Blade(20f);
        static Pose KnuckleOut() => P().Hip(.12f, -.12f, -8f).Chest(-24f).Head(12f).Feet(.36f, -.26f).HandN(.57f, 1.24f).BladeN(118f).HandF(-.06f, .92f).Blade(170f);

        static Pose KneeUp() => P().Hip(-.02f, -.07f, 8f).Chest(8f).Head(-4f).LegN(100f, -120f, 12f).FootF(-.20f, .13f).HandN(.24f, 1.24f).BladeN(100f).HandF(-.12f, .96f).Blade(168f);
        static Pose BootOut() => P().Hip(.28f, -.03f, 14f).Chest(14f).Head(-8f).LegN(88f, -4f, 12f).FootF(-.08f, .13f).HandN(.18f, 1.30f).BladeN(112f).HandF(-.08f, 1.00f).Blade(176f);
        static Pose HopOff() => P().Hip(-.08f, -.20f, 10f).Chest(-8f).Head(2f).FootN(.34f, .15f, 14f).FootF(-.34f, .13f).HandN(.32f, 1.16f).BladeN(70f).HandF(.00f, .90f).Blade(10f);

        static Pose NeckBack() => P().Hip(-.04f, -.15f, 2f).Chest(6f).Head(-2f).Feet(.30f, -.31f).HandN(.02f, 1.42f).BladeN(142f).HandF(.06f, .84f).Blade(16f);
        static Pose NeckCut(float y, float angle) => P().Hip(.12f, -.13f, -10f).Chest(-22f).Head(12f).Feet(.38f, -.26f).HandN(.58f, y).BladeN(angle).HandF(-.06f, .92f).Blade(168f);
        static Pose BellyBack() => P().Hip(.04f, -.14f, -4f).Chest(-2f).Head(3f).Feet(.36f, -.28f).HandN(.26f, .98f).BladeN(196f).HandF(-.24f, 1.14f).Blade(158f);
        static Pose BellyCut(float x, float y, float angle) => P().Hip(.13f, -.15f, -12f).Chest(-24f).Head(13f).Feet(.40f, -.26f).HandN(.06f, .98f).BladeN(196f).HandF(x, y).Blade(angle);
        /// <summary>The wait before the third cut: sunk on the back foot, the right crescent hung out behind.</summary>
        static Pose Forgot() => P().Hip(-.04f, -.24f, 0f).Chest(-12f).Head(8f).Feet(.34f, -.32f).HandN(.36f, 1.10f).BladeN(92f).HandF(-.26f, 1.00f).Blade(192f);
        static Pose ShinCut(float x, float y, float angle) => P().Hip(.12f, -.40f, -10f).Chest(-34f).Head(20f).Feet(.42f, -.30f).HandN(.02f, .90f).BladeN(150f).HandF(x, y).Blade(angle);

        static Pose Stoop() => P().Hip(-.03f, -.26f, -8f).Chest(-26f).Head(16f).Feet(.30f, -.34f).HandN(.34f, .92f).BladeN(196f).HandF(-.24f, .90f).Blade(184f);
        static Pose Arrive(float x, float y, float angle) => P().Hip(.13f, -.20f, -14f).Chest(-28f).Head(16f).Feet(.44f, -.34f).HandN(-.02f, 1.00f).BladeN(172f).HandF(x, y).Blade(angle);

        /// <summary>The left hand behind the ear, as Kage throws. The truth and the lie share it and the next one.</summary>
        static Pose Cocked() => P().Hip(-.07f, -.12f, 7f).Chest(8f).Head(-6f).Feet(.32f, -.32f).HandN(-.08f, 1.48f).BladeN(100f).HandF(.24f, 1.00f).Blade(24f);
        static Pose LetGo() => P().Hip(.06f, -.13f, -6f).Chest(-18f).Head(10f).Feet(.36f, -.28f).HandN(.58f, 1.22f).BladeN(10f).HandF(-.10f, .92f).Blade(168f);
        static Pose Under() => P().Hip(.02f, -.30f, -10f).Chest(-30f).Head(18f).Feet(.38f, -.34f).HandN(.42f, .94f).BladeN(30f).HandF(-.20f, .74f).Blade(200f);
        static Pose UnderCut(float x, float y, float angle) => P().Hip(.14f, -.42f, -12f).Chest(-34f).Head(20f).Feet(.44f, -.34f).HandN(.02f, .90f).BladeN(160f).HandF(x, y).Blade(angle);

        static Pose MoonsUp() => P().Hip(-.05f, -.08f, 7f).Chest(12f).Head(-8f).Feet(.26f, -.32f).HandN(-.12f, 1.56f).BladeN(152f).HandF(-.22f, 1.52f).Blade(162f);
        static Pose MoonsDown(float y, float angle) => P().Hip(.13f, -.18f, -12f).Chest(-28f).Head(14f).Feet(.42f, -.26f).HandN(.58f, y + .05f).BladeN(angle + 4f).HandF(.60f, y).Blade(angle);

        static Pose AnkleBack() => P().Hip(-.03f, -.38f, 0f).Chest(-24f).Head(15f).FootN(.26f, .13f).FootF(-.30f, .15f, -26f).HandN(-.08f, .80f).BladeN(168f).HandF(.20f, .72f).Blade(30f);
        static Pose AnkleCut(float x, float y, float angle) => P().Hip(.10f, -.42f, -10f).Chest(-34f).Head(20f).FootN(.38f, .13f).FootF(-.28f, .15f, -30f).HandN(x, y).BladeN(angle).HandF(-.08f, .80f).Blade(176f);

        static Pose RiseLow() => P().Hip(-.03f, -.30f, -4f).Chest(-22f).Head(14f).Feet(.32f, -.28f).HandN(.34f, 1.04f).BladeN(110f).HandF(-.10f, .68f).Blade(214f);
        static Pose RiseCut(float x, float y, float angle) => P().Hip(.12f, -.08f, -4f).Chest(-10f).Head(3f).FootN(.38f, .13f).FootF(-.20f, .15f, -20f).HandN(.10f, 1.02f).BladeN(190f).HandF(x, y).Blade(angle);

        static Pose Crossed() => P().Hip(-.05f, -.17f, 2f).Chest(-2f).Head(1f).Feet(.28f, -.34f).HandN(.34f, 1.18f).BladeN(126f).HandF(.32f, 1.04f).Blade(54f);
        static Pose Dropped() => P().Hip(-.03f, -.20f, -2f).Chest(-16f).Head(10f).Feet(.28f, -.34f).HandN(.26f, .90f).BladeN(-40f).HandF(.18f, .80f).Blade(-50f);
        static Pose YoursBack() => P().Hip(-.03f, -.18f, -2f).Chest(-10f).Head(6f).Feet(.30f, -.32f).HandN(-.04f, 1.44f).BladeN(150f).HandF(-.16f, .78f).Blade(206f);
        static Pose YoursCut() => P().Hip(.13f, -.14f, -10f).Chest(-24f).Head(13f).Feet(.42f, -.26f).HandN(.56f, .96f).BladeN(-14f).HandF(.58f, 1.16f).Blade(16f);

        static Pose MoonBack() => P().Hip(-.06f, -.20f, 2f).Chest(6f).Head(-2f).Feet(.30f, -.36f).HandN(.30f, 1.16f).BladeN(84f).HandF(-.40f, 1.10f).Blade(176f);
        static Pose MoonOut() => P().Hip(.10f, -.16f, -8f).Chest(-22f).Head(12f).Feet(.42f, -.30f).HandN(.10f, 1.06f).BladeN(120f).HandF(.62f, 1.10f).Blade(4f);
        /// <summary>The right hand stands open and empty in front of it.</summary>
        static Pose MoonWait() => P().Hip(.00f, -.14f, 0f).Chest(-8f).Head(4f).Feet(.36f, -.30f).HandN(.14f, 1.10f).BladeN(104f).HandF(.46f, 1.16f).Blade(30f);
        static Pose MoonPull() => P().Hip(-.06f, -.18f, 5f).Chest(2f).Head(0f).Feet(.34f, -.32f).HandN(.18f, 1.10f).BladeN(100f).HandF(.28f, 1.20f).Blade(60f);

        public static MoveSet Build(MoveSet family) => new HollowMimicMoves(family);

        public HollowMimicMoves(MoveSet family) : base(family)
        {
            // ---- chest to chest ----
            knuckle = Heard(new MoveDef("mimic.knuckle", "Borrowed Knuckle", 42))
                .Key(6, KnuckleBack()).Key(13, KnuckleBack()).Key(16, KnuckleOut(), Ease.OutExpo).Key(20, KnuckleOut()).Key(42, Watch(), Ease.InOutQuad)
                .Travel(11, 16, .16f)
                .Hit(16, 19, Ring, 4, HitLevel.High, new Vector2(1.0f, 0f), stun: 14, hitstop: 4, shake: .06f).Vector(StrikeVector.Thrust)
                .Cue(3, TellNearCue).Cue(13, LooseNearCue).Cue(16, KnuckleCue).Fx(14, 19, FxKind.TrailFist).Cancel(21);

            // the kick that lands is the kick it leaves by
            room = Heard(new MoveDef("mimic.room", "Room to Throw", 52))
                .Key(8, KneeUp()).Key(14, KneeUp()).Key(17, BootOut(), Ease.OutExpo).Key(21, BootOut()).Key(28, HopOff(), Ease.OutQuad).Key(36, HopOff()).Key(52, Watch(), Ease.InOutQuad)
                .Travel(12, 17, .12f).Travel(23, 34, -.90f)
                .Hit(17, 20, Boot, 4, HitLevel.Mid, new Vector2(3.8f, .5f), stun: 18, hitstop: 5, shake: .10f, radius: .11f, postureMul: 1.2f).Vector(StrikeVector.Thrust)
                .Cue(4, TellFootCue).Cue(14, LooseFootCue).Cue(17, KickCue).Fx(15, 20, FxKind.TrailFootN).Fx(23, 23, FxKind.Dust);

            // ---- the string: high, middle, a wait, low ----
            phrase = Heard(new MoveDef("mimic.phrase", "Three from Memory", 92))
                .Key(6, NeckBack()).Key(14, NeckBack()).Key(17, NeckCut(1.36f, 6f).HandN(.64f, 1.34f).BladeN(2f), Ease.OutExpo).Key(21, NeckCut(1.26f, -6f).HandN(.71f, 1.18f).BladeN(-18f), Ease.Linear)
                .Key(30, BellyBack(), Ease.InOutQuad).Key(34, BellyCut(.60f, 1.00f, 2f), Ease.OutExpo).Key(38, BellyCut(.52f, .94f, -14f))
                .Key(46, Forgot(), Ease.InOutQuad).Key(56, Forgot()).Key(59, ShinCut(.56f, .62f, -14f), Ease.OutExpo).Key(63, ShinCut(.52f, .58f, -18f))
                .Key(92, Watch(), Ease.InOutQuad)
                .Travel(12, 17, .20f).Travel(31, 34, .10f).Travel(56, 59, .12f).Travel(72, 86, -.30f)
                .Hit(17, 20, Near, 3, HitLevel.High, new Vector2(.5f, 0f), stun: 14, hitstop: 3, shake: .05f, radius: .07f).Vector(StrikeVector.Mid)
                .Hit(34, 37, Far, 4, HitLevel.Mid, new Vector2(.5f, 0f), stun: 16, hitstop: 4, shake: .06f, radius: .07f).Vector(StrikeVector.Mid)
                .Hit(59, 62, Far, 6, HitLevel.Low, new Vector2(1.2f, 0f), stun: 20, hitstop: 6, shake: .12f, radius: .08f, postureMul: 1.2f).Vector(StrikeVector.Low)
                .Cue(3, TellNearCue).Cue(14, LooseNearCue).Cue(17, CutNearCue).Cue(24, TellFarCue).Cue(31, LooseFarCue).Cue(34, CutFarCue).Cue(45, TellFarCue).Cue(56, LooseFarCue).Cue(59, CutFarCue)
                .Fx(16, 21, FxKind.TrailBladeN).Fx(33, 38, FxKind.TrailBlade).Fx(58, 63, FxKind.TrailBlade).Sword();

            // ---- into a spent blow, and after a retreat ----
            step = Rush(new MoveDef("mimic.step", "Stolen Step", 58), 17, 7, 1.2f).Travel(11, 18, 1.10f).Fx(11, 11, FxKind.Dust);
            chase = Rush(new MoveDef("mimic.chase", "Stay", 66), 24, 6, .8f).Travel(9, 25, 2.00f).Fx(9, 9, FxKind.Dust);

            // ---- low, and overhead ----
            ankle = Heard(new MoveDef("mimic.ankle", "Ankle Moon", 50))
                .Key(8, AnkleBack()).Key(13, AnkleBack()).Key(16, AnkleCut(.56f, .60f, -14f), Ease.OutExpo).Key(20, AnkleCut(.52f, .56f, -16f)).Key(50, Watch(), Ease.InOutQuad)
                .Travel(11, 16, .18f).Travel(30, 42, -.18f)
                .Hit(16, 20, Near, 5, HitLevel.Low, new Vector2(.8f, 0f), stun: 18, hitstop: 5, shake: .08f, otg: true, radius: .08f).Vector(StrikeVector.Low)
                .Cue(3, TellNearCue).Cue(13, LooseNearCue).Cue(16, CutNearCue).Fx(15, 20, FxKind.TrailBladeN).Fx(16, 16, FxKind.Dust).Sword();

            moons = Heard(new MoveDef("mimic.moons", "Two Moons Down", 78))
                .Key(9, MoonsUp()).Key(24, MoonsUp()).Key(28, MoonsDown(1.16f, 6f), Ease.InCubic).Key(32, MoonsDown(.86f, -28f)).Key(46, MoonsDown(.78f, -34f)).Key(78, Watch(), Ease.InOutQuad)
                .Travel(24, 28, .28f).Travel(56, 70, -.28f)
                .Hit(28, 32, Both, 11, HitLevel.Overhead, new Vector2(1.8f, .2f), stun: 26, hitstop: 9, shake: .30f, heavy: true, radius: .09f, postureMul: 1.5f).Vector(StrikeVector.HighOverhead)
                .Cue(6, TellBothCue).Cue(24, LooseBothCue).Cue(28, CutBothCue).Fx(26, 33, FxKind.TrailBlade).Fx(26, 33, FxKind.TrailBladeN).Fx(30, 30, FxKind.Dust).Sword();

            // ---- against a jump ----
            rise = Heard(new MoveDef("mimic.rise", "Moon Up", 56))
                .Key(7, RiseLow()).Key(13, RiseLow()).Key(16, RiseCut(.60f, 1.20f, 28f), Ease.OutExpo).Key(18, RiseCut(.56f, 1.34f, 46f)).Key(21, RiseCut(.36f, 1.54f, 78f)).Key(28, RiseCut(.32f, 1.55f, 84f))
                .Key(56, Watch(), Ease.InOutQuad)
                .Travel(12, 16, .30f).Travel(34, 46, -.30f)
                .Hit(16, 21, Far, 7, HitLevel.Mid, new Vector2(.5f, 5.4f), stun: 24, hitstop: 6, shake: .16f, launch: true, heavy: true, radius: .09f).Vector(StrikeVector.Upward)
                .Cue(3, TellFarCue).Cue(13, LooseFarCue).Cue(16, CutFarCue).Fx(15, 22, FxKind.TrailBlade).Sword();

            // ---- the mirror and what comes out of it ----
            yours = Heard(new MoveDef("mimic.yours", "Yours", 54))
                .Key(7, YoursBack()).Key(14, YoursBack()).Key(18, YoursCut().HandF(.45f, .84f).Blade(0f), Ease.OutExpo).Key(23, YoursCut().HandF(.62f, .58f).Blade(-6f), Ease.Linear).Key(54, Watch(), Ease.InOutQuad)
                .Travel(13, 18, .30f).Travel(34, 46, -.30f)
                .Hit(18, 22, Both, 8, HitLevel.Mid, new Vector2(2.6f, .5f), stun: 22, hitstop: 8, shake: .22f, heavy: true, radius: .09f, postureMul: 1.2f).Vector(StrikeVector.Mid)
                .Cue(3, TellBothCue).Cue(14, LooseBothCue).Cue(18, CutBothCue).Fx(17, 23, FxKind.TrailBlade).Fx(17, 23, FxKind.TrailBladeN).Sword();

            mirror = Heard(new MoveDef("mimic.mirror", "Cracked Mirror", 50))
                .Key(8, Crossed()).Key(30, Crossed()).Key(36, Dropped(), Ease.OutQuad).Key(42, Dropped()).Key(50, Watch(), Ease.InOutQuad)
                .Cue(8, MirrorRaiseCue).Cue(31, MirrorSpentCue).Sword();
            mirror.counterFrom = 8;
            mirror.counterTo = 30;
            mirror.counterFrontOnly = mirror.counterLightOnly = true;
            mirror.counterAnswer = yours;

            // ---- the truth and the lie. Both let go on frame 15 ----
            knife = new MoveDef("mimic.knife", "Like You Threw", 50)
                .Key(6, Cocked()).Key(12, Cocked()).Key(ThrowFrame, LetGo(), Ease.OutExpo).Key(20, LetGo()).Key(50, Watch(), Ease.InOutQuad)
                .Cue(5, KnifeTellCue).Cue(ThrowFrame, KnifeThrowCue).Step(ThrowFrame, SpendKnife).Throw(ThrowFrame, Knife, new Vector2(.60f, 1.12f));

            lie = Heard(new MoveDef("mimic.lie", "Empty Hand", 72))
                .Key(6, Cocked()).Key(12, Cocked()).Key(ThrowFrame, LetGo(), Ease.OutExpo).Key(23, Under(), Ease.InOutQuad).Key(28, Under())
                .Key(31, UnderCut(.58f, .58f, -10f), Ease.OutExpo).Key(35, UnderCut(.54f, .58f, -6f)).Key(72, Watch(), Ease.InOutQuad)
                .Travel(17, 31, 1.05f)
                .Hit(31, 35, Far, 6, HitLevel.Low, new Vector2(.6f, 0f), stun: 22, hitstop: 6, shake: .12f, radius: .08f).Vector(StrikeVector.Low)
                .Cue(5, LieTellCue).Cue(ThrowFrame, LieThrowCue).Cue(19, TellFarCue).Cue(28, LooseFarCue).Cue(31, CutFarCue).Fx(30, 35, FxKind.TrailBlade).Fx(17, 17, FxKind.Dust).Sword();

            // ---- the signature ----
            borrowed = new MoveDef(BorrowedId, "Borrowed Moon", 110)
                .Key(9, MoonBack()).Key(16, MoonBack()).Key(Out, MoonOut(), Ease.OutExpo).Key(28, MoonOut()).Key(38, MoonWait(), Ease.InOutQuad).Key(60, MoonWait())
                .Key(Call, MoonPull(), Ease.OutQuad).Key(Home - 4, MoonWait(), Ease.InOutQuad).Key(Home, MoonWait()).Key(92, MoonBack(), Ease.OutQuad).Key(110, Watch(), Ease.InOutQuad)
                .Cue(5, MoonTellCue).Cue(Out, MoonThrowCue).Cue(Turn, MoonTurnCue).Cue(Call, MoonCallCue).Cue(Home, MoonHomeCue)
                .Throw(Out, Moon, new Vector2(HandAhead, HandUp));

            knuckle.chain[Btn.K] = room;

            ringAndAnkle = CloseString.Make(RingAndAnkle, "Ring and Ankle", 70, new(knuckle, 16, 3, .34f), new(ankle, 38, 5, .12f));
            noRoom = CloseString.Make(NoRoom, "No Room", 108, new(knuckle, 16, 2, .34f), new(room, 36, 3, .12f), new(moons, 68, 7, .16f));
        }

        public override MoveDef Ability(string abilityId) => abilityId == ShoveId ? room : CloseString.Find(abilityId, ringAndAnkle, noRoom);

        /// <summary>One drawing, a stoop and a level cut out of the run, for the step and the longer chase.</summary>
        static MoveDef Rush(MoveDef m, int hit, int damage, float push) => Heard(m)
            .Key(8, Stoop()).Key(hit - 4, Stoop()).Key(hit, Arrive(.62f, 1.02f, 4f), Ease.OutExpo).Key(hit + 2, Arrive(.62f, 1.02f, 4f)).Key(hit + 5, Arrive(.56f, .94f, -12f)).Key(m.total, Watch(), Ease.InOutQuad)
            .Hit(hit, hit + 4, Far, damage, HitLevel.Mid, new Vector2(push, .2f), stun: 18, hitstop: 6, shake: .12f, radius: .08f).Vector(StrikeVector.Mid)
            .Cue(3, TellFarCue).Cue(hit - 4, LooseFarCue).Cue(hit, CutFarCue).Fx(hit - 1, hit + 5, FxKind.TrailBlade).Sword();

        // ---------------------------------------------------------------------------------------------- the knife
        /// <summary>The frame the left hand lets go on, in the throw and in the lie: three tenths of the throw, as in Kage's.</summary>
        const int ThrowFrame = 15;

        /// <summary>Kage's knife by its numbers (<see cref="Fighter.KunaiProjectile"/>), with a body: his shows only a glint, and this one comes at the player.</summary>
        static readonly ProjectileDef Knife = new()
        {
            id = "mimic.knife", hit = Fighter.KunaiProjectile.hit, speed = Fighter.KunaiProjectile.speed, radius = Fighter.KunaiProjectile.radius,
            lifeFrames = Fighter.KunaiProjectile.lifeFrames, maxHits = 1, bodyMesh = KnifeMesh,
            flightCue = KnifeFlightCue, hitCue = KnifeHitCue, endCue = KnifeEndCue,
        };

        /// <summary>It throws from the same five as Special + Down.</summary>
        static void SpendKnife(Fighter f)
        {
            f.SetKunaiCount(f.KunaiCount - 1);
            if (f.PresentsCombat) f.CombatAudio?.Play("proj_kunai_throw", SfxKind.Slash);
        }

        static Mesh KnifeMesh() => MeshKit.PolyMultiShared(new[]
        {
            (new Vector2[] { new(-.17f, 0f), new(-.15f, -.026f), new(-.12f, -.01f), new(-.03f, -.014f), new(-.01f, -.048f), new(.17f, 0f), new(-.01f, .048f), new(-.03f, .014f), new(-.12f, .01f), new(-.15f, .026f) }, HollowPalette.SteelDark),
            (new Vector2[] { new(-.115f, -.007f), new(-.03f, -.009f), new(-.03f, .009f), new(-.115f, .007f) }, HollowPalette.Mask),
            (new Vector2[] { new(-.004f, -.034f), new(.145f, 0f), new(-.004f, .034f), new(.012f, 0f) }, HollowPalette.Glow),
        }, Vector2.zero, "Hollow kunai");

        // ---------------------------------------------------------------------------------------------- the borrowed moon
        const string BorrowedId = "mimic.borrowed";
        /// <summary>The frames of the move on which the crescent leaves the hand, comes to a stop, is called and is back in it.</summary>
        const int Out = 20, Turn = 50, Call = 65, Home = 85;
        /// <summary>Metres it flies, and where the hand is that throws and catches it.</summary>
        const float Flies = 3.9f, HandAhead = .62f, HandUp = 1.12f;
        const float Spin = 24f;
        /// <summary>Frames after the call in which it is on its way and burns, but doesn't cut yet: long enough to be clear of whoever it hung in (about half a metre).</summary>
        const int Warns = 8;

        /// <summary>One crescent, so one cut: whoever it touches, or whose guard it meets, ends its flight.</summary>
        static readonly ProjectileDef Moon = new()
        {
            id = "mimic.moon", speed = 0f, radius = .16f, lifeFrames = 120, maxHits = 1, ignoreBounds = true, bodyMesh = CrescentMesh, steer = Fly, canHit = Cuts,
            hit = new HitWindow { dmg = 5, level = HitLevel.Mid, kb = new Vector2(.3f, .2f), stun = 16, hitstop = 5, shake = .08f, radius = .16f, sword = true, strikeVector = StrikeVector.Mid },
            flightCue = MoonFlightCue, hitCue = MoonHitCue, endCue = MoonEndCue,
        };

        sealed class Flight { public float from, turn; }

        /// <summary>
        /// Out and slower until it stands, a wait in which it cuts nobody, and home again faster and faster, all by the frames of the move that threw it. Its
        /// light goes by <see cref="Projectile.Harmless"/> and takes five frames to come back, so that ends with the call and the edge follows (<see cref="Cuts"/>). A
        /// Mimic struck out of that move has nothing left to hold it up with: the crescent ends where it is.
        /// </summary>
        static void Fly(Projectile p)
        {
            var f = p.Owner;
            if (f == null || f.state != FState.Attack || f.move == null || f.move.id != BorrowedId)
            {
                EffectCues.Play(MoonEndCue, p.Position, new CueArgs { owner = f, dir = new Vector2(p.Dir, 0f), scale = 1f });
                p.Kill();
                return;
            }
            float at = f.MoveTime;
            if (at >= Home) { p.Kill(); return; }
            if (p.Tag is not Flight way)
            {
                // it turns short of a wall instead of beyond it
                var b = p.Ctx.Bounds;
                float from = p.Position.x;
                p.Tag = way = new Flight { from = from, turn = p.Dir > 0f ? Mathf.Max(from, Mathf.Min(from + Flies, b.Right - .3f)) : Mathf.Min(from, Mathf.Max(from - Flies, b.Left + .3f)) };
            }
            float x = at < Turn ? Mathf.Lerp(way.from, way.turn, KMath.Apply(Ease.OutQuad, (at - Out) / (Turn - Out)))
                : at < Call ? way.turn
                : Mathf.Lerp(way.turn, f.Pos.x + f.facing * HandAhead, KMath.Apply(Ease.InQuad, (at - Call) / (Home - Call)));
            p.Harmless = at >= Turn && at < Call;
            p.Velocity = new Vector2((x - p.Position.x) / Time.fixedDeltaTime, 0f);
            p.transform.Rotate(0f, 0f, -p.Dir * Spin);
        }

        /// <summary>A Kage it hung in sees it burn and leave him before it cuts.</summary>
        static bool Cuts(Projectile p, IHittable _) => p.Owner != null && (p.Owner.MoveTime < Turn || p.Owner.MoveTime >= Call + Warns);

        static Mesh CrescentMesh() => MeshKit.PolyMultiShared(new[]
        {
            (Crescent(.225f, .205f, .075f), HollowPalette.SteelDark),
            (Crescent(.210f, .200f, .055f), HollowPalette.Steel),
            (Crescent(.212f, .208f, .016f), HollowPalette.Glow),
        }, Vector2.zero, "Hollow crescent");

        /// <summary>A disc of radius <paramref name="r"/> without one of radius <paramref name="bite"/> that lies <paramref name="back"/> behind it.</summary>
        static Vector2[] Crescent(float r, float bite, float back)
        {
            const int Steps = 14;
            float x = (bite * bite - r * r - back * back) / (2f * back), y = Mathf.Sqrt(Mathf.Max(0f, r * r - x * x));
            float outer = Mathf.Atan2(y, x) * Mathf.Rad2Deg, inner = Mathf.Atan2(y, x + back) * Mathf.Rad2Deg;
            var pts = new List<Vector2>();
            for (int i = 0; i <= Steps; i++) pts.Add(KMath.Dir(Mathf.Lerp(-outer, outer, i / (float)Steps)) * r);
            for (int i = 1; i < Steps; i++) pts.Add(KMath.Dir(Mathf.Lerp(inner, -inner, i / (float)Steps)) * bite + Vector2.left * back);
            return pts.ToArray();
        }

        // ---------------------------------------------------------------------------------------------- where a blow touches
        static readonly ConditionalWeakTable<FightContext, object> Listening = new();

        /// <summary>From this move's first frame on the fight tells <see cref="OnBlow"/> of every blow.</summary>
        static MoveDef Heard(MoveDef m) => m.Step(0, Listen);

        static void Listen(Fighter f)
        {
            if (f.ctx == null || Listening.TryGetValue(f.ctx, out _)) return;
            Listening.Add(f.ctx, new object());
            f.ctx.Events.Published += OnBlow;
        }

        /// <summary>The contact cues: only the fight knows on which frame and at which place a blow touches.</summary>
        static void OnBlow(CombatEvent e)
        {
            static bool Mimic(Fighter f) => f != null && f.CharacterId == HollowMimic.Id;
            var (cue, owner) = e.Type switch
            {
                CombatEventType.Hit when e.Window >= 0 && Mimic(e.Source) => (ContactCue, e.Source),
                CombatEventType.Blocked when e.Window >= 0 && Mimic(e.Source) => (GuardedCue, e.Source),
                CombatEventType.Countered when Mimic(e.Target) => (MirrorCatchCue, e.Target),
                _ => ((string)null, (Fighter)null),
            };
            // the fight has sounds of its own for all three
            if (cue != null) EffectCues.Play(cue, e.Contact, new CueArgs { owner = owner, muteSound = true, dir = new Vector2(owner.facing, 0f), scale = 1f });
        }

        // ---------------------------------------------------------------------------------------------- buttons and strings
        /// <summary>Forward with a crescent from further than this is the chase, nearer the step.</summary>
        internal const float ChaseFrom = 1.75f;

        public override MoveDef Select(Btn b, int fwd, int dy, bool air, Fighter self)
        {
            if (air) return null;
            var foe = self.opponent;
            switch (b)
            {
                case Btn.P:
                    if (dy < 0) return ankle;
                    if (fwd > 0) return foe != null && foe.IsGuarding && foe.LowGuard ? moons : ankle;
                    return fwd < 0 ? yours : knuckle;
                case Btn.K:
                    if (dy < 0) return moons;
                    return fwd > 0 ? lie : room;
                case Btn.S:
                    if (dy > 0) return rise;
                    if (dy < 0) return ankle;
                    if (fwd > 0) return foe != null && Mathf.Abs(foe.Pos.x - self.Pos.x) > ChaseFrom ? chase : step;
                    return fwd < 0 ? mirror : phrase;
                case Btn.X:
                    // Special + Down never gets here: it is Kage's knife
                    if (fwd > 0) return borrowed;
                    return self.KunaiCount > 0 ? knife : null;
                default: return null;
            }
        }

        public override IEnumerable<MoveDef> Own => new[] { knuckle, room, phrase, step, chase, ankle, moons, rise, mirror, yours, knife, lie, borrowed };

        /// <summary>What it does within reach. What it does from further out is its road style's (<see cref="EchoMimicStyle"/>).</summary>
        internal override AttackPattern[] Book(AiTuning t) => new[]
        {
            new AttackPattern("knuckle and kick", Inside, new PatternStep(Btn.P), AttackPatterns.Link(Btn.K)),
            new AttackPattern("kick off, then the knife", KickOff, new PatternStep(Btn.K), new PatternStep(Btn.X, wait: 6)),
            new AttackPattern("kick off, then the moon", KickMoon, new PatternStep(Btn.K), new PatternStep(Btn.X, 1, wait: 6)),
            new AttackPattern("three from memory", Phrase, new PatternStep(Btn.S)),
            new AttackPattern("ankle", t.low, new PatternStep(Btn.S, vertical: -1)),
            new AttackPattern("two moons", Moons, new PatternStep(Btn.K, vertical: -1)),
            new AttackPattern("mirror", Mirror, new PatternStep(Btn.S, -1)),
            new AttackPattern("yours", Yours, new PatternStep(Btn.P, -1)),
            new AttackPattern("empty hand", Lie, new PatternStep(Btn.K, 1)),
            new AttackPattern("rush", Step, new PatternStep(Btn.S, 1)),
            new AttackPattern("moon up", AntiAir, new PatternStep(Btn.S, vertical: 1, gate: PatternGate.Airborne)),
            new AttackPattern("punish step", t.opening, new PatternStep(Btn.S, 1, gate: PatternGate.Recovering)),
            new AttackPattern("punish phrase", t.opening, new PatternStep(Btn.S, gate: PatternGate.Recovering)),
            // neither of them floors a rising Kage again, and it doesn't stand over him for long
            new AttackPattern("wake ankle", Wake, new PatternStep(Btn.S, vertical: -1, gate: PatternGate.Down)),
            new AttackPattern("wake kick", Wake, new PatternStep(Btn.K, gate: PatternGate.Down)),
        };

        // weight, furthest distance in metres, cooldown in frames, lowest AI level
        static readonly AiTuning.PatternBand Inside = new(4f, .95f, 80), KickOff = new(4f, 1.1f, 110), KickMoon = new(1.2f, 1.1f, 420, .15f), Phrase = new(3f, 1.4f, 110),
            Moons = new(1.2f, 1.4f, 200), Mirror = new(1f, 1.4f, 220, .15f), Yours = new(.8f, 1.35f, 200), Lie = new(1f, 2.2f, 170) { near = .9f }, Step = new(1.5f, 2.2f, 110) { near = 1f },
            AntiAir = new(1f, 1.5f, 60), Wake = new(.6f, 2f, 260);
    }
}
