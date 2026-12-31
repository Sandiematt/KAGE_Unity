using UnityEngine;
using static Kage.BossAbility;
using static Kage.GonryuMoves;

namespace Kage
{
    /// <summary>
    /// Gonryu keeps the outer gate with the gate's own bar. The move sheet, with every blow in metres, is docs/act3-sprite-moves/gonryu.md. His two phases share no attack.
    /// <list type="bullet">
    /// <item><b>The Shut Gate</b> (this file): he holds the road at the end of the bar, bars it (<see cref="TollBar"/>), stands the bar up as a wall that light blows don't move
    /// (<see cref="Barred"/>), and comes on behind his shoulder, slowly. The way in is under the bar, or behind it.</item>
    /// <item><b>The Broken Gate</b> (GonryuAbilities.Broken.cs): the boards are off, one hand swings the bar at arm's length, and each great swing leaves him open.</item>
    /// </list>
    /// Close up: GonryuInside.cs. Frames are the move's own: he plays them 0.98 times as fast in his first phase and 1.12 in his second (<see cref="ActThreeSubBossLadder.Gonryu"/>).
    /// </summary>
    public static partial class GonryuAbilities
    {
        // ---------------------------------------------------------------- ids. Clips, cues and sounds go by them.
        /// <summary>His normal moves (<see cref="GonryuMoves"/>).</summary>
        public const string KeepOff = "gonryu.keepOff", MindTheStep = "gonryu.step", NoWayOver = "gonryu.over",
            OffTheHinges = "gonryu.hinge", BackAgain = "gonryu.hingeBack", TornOut = "gonryu.tornOut";
        public const string TollBar = "gonryu.tollBar", ClosingTime = "gonryu.shoulder", Barred = "gonryu.barred", Timber = "gonryu.timber", MindYourHead = "gonryu.head", TheWatch = "gonryu.watch";
        /// <summary>Chest to chest (<see cref="GonryuInside"/>), and the shove of each phase (<see cref="PushAway"/>).</summary>
        public const string WhoGoesThere = "gonryu.whoGoes", Doorstep = "gonryu.doorstep", BoltedTwice = "gonryu.bolted", ShutOut = "gonryu.shutOut",
            OpenHand = "gonryu.openHand", BothLeaves = "gonryu.bothLeaves", TheYoke = "gonryu.yoke", GetOut = "gonryu.getOut";
        public const string BatteringRam = "gonryu.ram", SplitPost = "gonryu.splitPost", UnderTheFloor = "gonryu.floor", NoGateLeft = "gonryu.noGateLeft", DownItComes = "gonryu.leap",
            TheGateFalls = "gonryu.gateFalls", GateShock = "gonryu.gateFalls.shock";
        /// <summary>The phase change.</summary>
        public const string TheBrokenGate = "gonryu.broken";

        /// <summary>The stance of the second phase (<see cref="PhaseDef.stance"/>): no boards, the bar behind his neck.</summary>
        public const string Broken = "broken";

        /// <summary>What he may do in "The Shut Gate", and in "The Broken Gate".</summary>
        public static readonly string[] ShutKit = { TollBar, ClosingTime, Barred, MindYourHead, TheWatch, WhoGoesThere, Doorstep, BoltedTwice, ShutOut };
        public static readonly string[] BrokenKit = { BatteringRam, SplitPost, UnderTheFloor, NoGateLeft, DownItComes, OpenHand, BothLeaves, TheYoke, GetOut, TheGateFalls };

        /// <summary>
        /// The radius of a blow that is ducked, metres. The bar flies level at 1.56 m of the street, so its lower edge clears a Kage who crouches and it still meets the head of one who stands.
        /// </summary>
        internal const float HeadBar = 0.055f;

        internal static readonly HitPoint[] NearFist = { HitPoint.Fist }, Arms = { HitPoint.Fist, HitPoint.FistF, HitPoint.Hilt, HitPoint.Ring }, BarEnd = { HitPoint.Hilt }, Crown = { HitPoint.Head },
            Heel = { HitPoint.FootN, HitPoint.ShinN }, Knee = { HitPoint.KneeN }, Leaf = { HitPoint.Fist, HitPoint.KneeN, HitPoint.Head };

        /// <summary>One of his arts: its beats, and when he may want it.</summary>
        static AbilityDef Art(MoveDef move, int release, double cd, float near, float far, float chance, System.Func<Fighter, Fighter, bool> when = null) =>
            Reg(GonryuCues.Beats(move, release).id, move, cd, near, far, chance, when);

        /// <summary>Kage has started two quick blows at him within a second and is in front of him.</summary>
        static bool Pressed(Fighter self, Fighter kage) =>
            self != null && kage != null && kage.LightAttacksWithin(60) >= 2 && (kage.Pos.x - self.Pos.x) * self.facing > 0f;

        // ================================================================ The Shut Gate
        /// <summary>
        /// Toll Bar, his signature: the bar goes up on its end until it stands over him like a mast, waits, and comes down level across the whole road. There it stays for a while, at the height of
        /// a head (<see cref="GonryuTollBar"/>): a Kage who stands is kept out, one who ducks walks in under it to a man with both arms stretched out.
        /// </summary>
        static MoveDef Toll() => new MoveDef(TollBar, "Toll Bar", 106)
            .Key(12, Two(Coil(), 0.24f, 1.28f, 52f), Ease.OutQuad)
            .Key(22, Two(Tall(), 0.12f, 1.60f, 91f), Ease.InOutQuad)
            .Key(33, Two(Tall().Hip(-0.05f, -0.03f, 6f), 0.10f, 1.64f, 95f))
            .Key(38, Two(Level(), 0.50f, 1.42f, 34f, 0.12f), Ease.InCubic)
            .Key(41, Two(Level(), 0.62f, 1.13f, 7f, 0.26f), Ease.Linear)
            .Key(44, Two(Level(), 0.67f, 1.06f, 0f, TollSlide), Ease.OutQuad)
            .Key(68, Two(Level(), 0.66f, 1.055f, 0f, TollSlide))
            .Key(84, Two(Drive(), 0.46f, 0.98f, -6f, 0.10f), Ease.InOutQuad)
            .Key(106, Shut(), Ease.InOutQuad)
            .Travel(24, 37, 0.20f).Travel(80, 96, -0.20f)
            .Armour(14, 44)
            .Hit(38, 44, Bar, 9, HitLevel.Overhead, new Vector2(4.4f, 0.2f), stun: 28, hitstop: 10, shake: 0.36f, heavy: true, radius: HeadBar, postureMul: 1.7f)
            .Vector(StrikeVector.HighOverhead)
            .Step(1, GonryuTollBar.Watch)
            .Mark(1, GonryuCues.TollMark).Mark(22, GonryuCues.TollMast).Mark(45, GonryuCues.TollShut).Mark(69, GonryuCues.TollOpen)
            .Gust(38, new Vector2(4f, -11f), 0.22f).Fx(8, 8, FxKind.Glint).Fx(36, 45, FxKind.TrailBlade).Fx(44, 44, FxKind.Dust).Sword();

        /// <summary>
        /// Closing Time: he drops behind the near leaf, the ring knocks once, and the gate walks. Light blows glance off it; a heavy one stops him, and whoever rolls past him has his back.
        /// </summary>
        static MoveDef Shoulder() => new MoveDef(ClosingTime, "Closing Time", 98)
            .Key(12, Two(Low().Chest(-8f), 0.04f, 0.98f, 74f).HandN(0.30f, 1.14f, 60f), Ease.OutQuad)
            .Key(28, Two(Low().Chest(-8f), 0.03f, 0.98f, 76f).HandN(0.30f, 1.14f, 60f))
            .Key(40, Two(Drive().Hip(0.18f, -0.26f, -14f), 0.08f, 0.98f, 70f).HandN(0.52f, 1.12f, 70f), Ease.InOutQuad)
            .Key(62, Two(Drive().Hip(0.20f, -0.26f, -14f), 0.08f, 0.98f, 68f).HandN(0.54f, 1.10f, 70f))
            .Key(76, Two(Planted(), 0.16f, 1.02f, 40f), Ease.InOutQuad)
            .Key(98, Shut(), Ease.InOutQuad)
            .Move(26, 39, 1.6f).Travel(40, 62, 1.75f)
            .Armour(4, 62)
            .Hit(40, 62, Leaf, 8, HitLevel.Mid, new Vector2(4.2f, 0.5f), stun: 26, hitstop: 9, shake: 0.30f, heavy: true, radius: 0.18f, postureMul: 1.6f)
            .Vector(StrikeVector.Thrust)
            .Mark(6, GonryuCues.Knock).Mark(28, GonryuCues.Stride).Mark(44, GonryuCues.Stride).Mark(58, GonryuCues.Stride)
            .Gust(40, new Vector2(8f, 0f), 0.30f).Fx(6, 6, FxKind.Glint).Fx(40, 40, FxKind.Dust).Fx(58, 58, FxKind.Dust).Sword();

        /// <summary>
        /// Barred: the bar stood on its end before him, both hands shut round it. A light blow from the front that meets it only sets it falling (<see cref="Timber"/>). A heavy one goes through,
        /// a blow from behind too, and left alone he has to lift it out again.
        /// </summary>
        static MoveDef Wall()
        {
            var m = new MoveDef(Barred, "Barred", 74)
                .Key(9, Two(Planted(), 0.34f, 1.18f, 88f), Ease.OutQuad)
                .Key(54, Two(Planted().Hip(-0.04f, -0.20f, 1f), 0.35f, 1.16f, 90f))
                .Key(74, Shut(), Ease.InOutQuad)
                .Mark(1, Barred + GonryuCues.Windup).Mark(13, GonryuCues.BarredSet).Mark(55, GonryuCues.BarredLift)
                .Fx(3, 3, FxKind.Glint).Fx(13, 13, FxKind.Dust).Sword();
            m.counterFrom = 14;
            m.counterTo = 54;
            m.counterFrontOnly = m.counterLightOnly = true;
            m.counterAnswer = GonryuCues.Beats(Tipped(), 19);
            return m;
        }

        /// <summary>Timber: the struck wall goes over on whoever struck it. An overhead with its own windup, so his guard is back before it lands.</summary>
        static MoveDef Tipped() => new MoveDef(Timber, "Timber", 72)
            .Key(8, Two(Planted(), 0.30f, 1.24f, 96f), Ease.OutQuad)
            .Key(19, Two(Planted().Hip(-0.05f, -0.16f, 3f), 0.28f, 1.27f, 98f))
            .Key(22, Two(Level(), 0.46f, 1.30f, 42f), Ease.InCubic)
            .Key(25, Two(Drive(), 0.60f, 0.96f, 0f), Ease.Linear)
            .Key(28, Two(Sunk(), 0.56f, 0.62f, -11f), Ease.Linear)
            .Key(44, Two(Sunk(), 0.52f, 0.58f, -12f))
            .Key(72, Shut(), Ease.InOutQuad)
            .Travel(16, 24, 0.14f).Travel(48, 62, -0.14f)
            .Hit(22, 28, Bar, 7, HitLevel.Overhead, new Vector2(2.6f, 0.2f), stun: 24, hitstop: 8, shake: 0.28f, heavy: true, radius: 0.09f, postureMul: 1.4f)
            .Vector(StrikeVector.HighOverhead)
            .Mark(1, GonryuCues.TimberFall)
            .Gust(22, new Vector2(4f, -10f), 0.20f).Fx(4, 4, FxKind.Glint).Fx(20, 29, FxKind.TrailBlade).Fx(28, 28, FxKind.Dust).Sword();

        /// <summary>Mind Your Head: level from over his far shoulder, at the height of a head for as far as the bar goes. Whoever ducks is under it.</summary>
        static MoveDef HighBar() => new MoveDef(MindYourHead, "Mind Your Head", 70)
            .Key(10, Two(Coil(), -0.12f, 1.34f, 172f), Ease.OutQuad)
            .Key(23, Two(Coil(), -0.15f, 1.34f, 174f))
            .Key(26, Two(Level(), 0.60f, 1.07f, 0f), Ease.OutExpo)
            .Key(32, Two(Level(), 0.65f, 1.055f, 0f))
            .Key(42, Two(Level(), 0.52f, 1.08f, -8f))
            .Key(70, Shut(), Ease.InOutQuad)
            .Travel(16, 25, 0.16f).Travel(46, 60, -0.14f)
            .Hit(26, 32, Bar, 7, HitLevel.High, new Vector2(2.8f, 0.2f), stun: 25, hitstop: 8, shake: 0.22f, heavy: true, radius: HeadBar)
            .Vector(StrikeVector.Mid)
            .Gust(26, new Vector2(10f, 1f), 0.18f).Fx(24, 33, FxKind.TrailBlade).Fx(26, 26, FxKind.Dust).Sword();

        /// <summary>The Watch Is Called: two strides with the bar held out before him, and a blow of it on each. He can't turn between them.</summary>
        static MoveDef Watch() => new MoveDef(TheWatch, "The Watch Is Called", 90)
            .Key(12, Two(Coil(), 0.02f, 1.10f, 4f), Ease.OutQuad)
            .Key(27, Two(Coil(), -0.01f, 1.10f, 4f))
            .Key(30, Two(Drive(), 0.55f, 1.06f, 0f), Ease.OutExpo)
            .Key(36, Two(Drive(), 0.57f, 1.05f, 0f))
            .Key(44, Two(Planted(), 0.16f, 1.10f, 4f), Ease.InOutQuad)
            .Key(47, Two(Planted(), 0.14f, 1.10f, 4f))
            .Key(50, Two(Drive(), 0.62f, 1.05f, 0f), Ease.OutExpo)
            .Key(56, Two(Drive(), 0.64f, 1.03f, 0f))
            .Key(64, Two(Drive(), 0.58f, 1.02f, 0f))
            .Key(90, Shut(), Ease.InOutQuad)
            .Travel(18, 30, 0.62f).Travel(38, 50, 0.70f).Travel(68, 80, -0.10f)
            .Hit(30, 35, Bar, 5, HitLevel.Mid, new Vector2(2.2f, 0f), stun: 20, hitstop: 6, shake: 0.16f, radius: 0.09f)
            .Vector(StrikeVector.Thrust).Segment(0.45f, 1f)
            .Hit(50, 55, Bar, 5, HitLevel.Mid, new Vector2(3.8f, 0.3f), stun: 23, hitstop: 8, shake: 0.22f, heavy: true, radius: 0.09f, postureMul: 1.3f)
            .Vector(StrikeVector.Thrust).Segment(0.45f, 1f)
            .Mark(8, GonryuCues.WatchOne).Mark(38, GonryuCues.WatchTwo)
            .Gust(30, new Vector2(9f, 0f), 0.16f).Gust(50, new Vector2(10f, 0f), 0.16f)
            .Fx(29, 36, FxKind.TrailBlade).Fx(30, 30, FxKind.Dust).Fx(49, 56, FxKind.TrailBlade).Fx(50, 50, FxKind.Dust).Sword();

        // ================================================================ his kit
        /// <summary>Registers everything he has beside his normal moves, and the strings his rung plays (<see cref="ActThreeSubBossLadder.Gonryu"/>): each phase only among its own.</summary>
        public static void Register()
        {
            GonryuCues.Register();

            // The Shut Gate
            Art(Toll(), 34, 9.0, 1.5f, 3.9f, 0.55f).weight = 1.6f;
            Art(Shoulder(), 38, 7.5, 1.6f, 4.2f, 0.5f);
            Art(Wall(), 9, 7.0, 0f, 1.8f, 0.45f, Pressed).reactive = true;
            Art(HighBar(), 23, 4.4, 1.0f, 3.1f, 0.5f);
            Art(Watch(), 27, 6.0, 2.0f, 3.9f, 0.5f);

            RegisterBroken();
            GonryuInside.Register();

            var rung = ActThreeSubBossLadder.Gonryu;
            rung.Chain(TollBar);            // nothing follows it: under the bar is the opening
            rung.Chain(ClosingTime, ShutOut, MindYourHead);
            rung.Chain(MindYourHead, TheWatch, ClosingTime);
            rung.Chain(TheWatch, MindYourHead, TollBar);
            rung.Chain(ShutOut, TollBar, TheWatch, MindYourHead);
            StringsBroken(rung);
            GonryuInside.Strings(rung);
        }
    }
}
