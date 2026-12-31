using UnityEngine;
using static Kage.BossAbility;
using static Kage.SomaMoves;

namespace Kage
{
    /// <summary>
    /// "Two Breaths": the change that opens it (<see cref="Entry"/>), and his pairs. Every first cut has one natural answer, and the second is already on its way to where that answer ends. It
    /// does not look: the pair sends it, always, and that is what makes it learnable. A parry of the first cut ends the pair, as a parry ends anything.
    /// </summary>
    public static partial class SomaAbilities
    {
        /// <summary>Reed and Root: the odachi at his head, and the short one along the deck for whoever stays down there.</summary>
        static MoveDef Root() => new MoveDef(ReedAndRoot, "Reed and Root", 104)
            .Key(9, Both(Coiled(), -0.22f, 1.26f, 176f, 0.46f, 1.04f, 14f), Ease.OutQuad)
            .Key(21, Both(Coiled(), -0.27f, HeadLine, 180f, 0.44f, 1.02f, 14f))
            .Key(24, Both(Level(), 0.56f, HeadLine, 0f, 0f, 0.96f, 150f), Ease.OutExpo)
            .Key(29, Both(Level(), 0.62f, HeadLine, 0f, -0.06f, 0.94f, 160f))
            .Key(41, Both(Sunk(), 0.10f, 1.34f, 60f, -0.24f, 0.56f, 196f), Ease.InOutQuad)
            .Key(47, Both(Sunk(), 0.02f, 1.38f, 74f, -0.26f, 0.52f, 198f))
            .Key(50, Both(Deep(), -0.16f, 1.34f, 130f, 0.58f, 0.40f, -10f), Ease.OutExpo)
            .Key(55, Both(Deep(), -0.20f, 1.34f, 136f, 0.62f, 0.38f, -12f))
            .Key(70, Both(Deep(), -0.18f, 1.34f, 136f, 0.50f, 0.44f, -14f))
            .Key(104, Open(), Ease.InOutQuad)
            .Travel(12, 23, 0.24f).Travel(38, 49, 0.50f).Travel(76, 90, -0.12f)
            .Hit(24, 29, Odachi, 7, HitLevel.High, new Vector2(0.8f, 0f), stun: 21, hitstop: 7, shake: 0.18f, radius: HeadRadius)
            .Vector(StrikeVector.Mid).Segment(Cuts, 1f)
            .Short(50, 55, 0.62f, 0.34f, -4f, 6, HitLevel.Low, StrikeVector.Low, 0.10f, last: true)
            .Armour(8, 29).Mark(34, SomaCues.Second)
            .Gust(24, new Vector2(11f, 1f), 0.18f).Gust(50, new Vector2(8f, -3f), 0.16f)
            .Fx(5, 5, FxKind.Glint).Fx(22, 30, FxKind.TrailBlade).Fx(48, 56, FxKind.TrailBladeN).Fx(50, 50, FxKind.Dust).Sword();

        /// <summary>Through and Back: a long thrust, and the short sword out behind his own back at whoever rolled through it. He does not turn round for it.</summary>
        static MoveDef Back() => new MoveDef(ThroughAndBack, "Through and Back", 110)
            .Key(10, Both(Coiled(), -0.10f, 1.22f, 6f, 0.40f, 1.10f, 40f), Ease.OutQuad)
            .Key(23, Both(Coiled(), -0.16f, 1.20f, 3f, 0.38f, 1.10f, 44f))
            .Key(26, Both(Cut(), 0.62f, 1.06f, 0f, -0.10f, 1.02f, 160f), Ease.OutExpo)
            .Key(31, Both(Cut(), 0.66f, 1.05f, 0f, -0.14f, 1.02f, 166f))
            .Key(44, Both(Level(), 0.46f, 1.04f, -8f, 0.14f, 1.06f, 172f), Ease.InOutQuad)
            .Key(53, Both(Level(), 0.44f, 1.04f, -9f, 0.16f, 1.06f, 174f))
            .Key(56, Both(Tall().Hip(-0.06f, -0.16f, 8f).Chest(18f), 0.42f, 1.02f, -10f, -0.52f, 1.02f, 180f), Ease.OutExpo)
            .Key(62, Both(Tall().Hip(-0.08f, -0.16f, 9f).Chest(20f), 0.42f, 1.02f, -10f, -0.56f, 1.02f, 180f))
            .Key(76, Both(Tall().Hip(-0.05f, -0.16f, 7f).Chest(16f), 0.38f, 1.04f, -8f, -0.44f, 1.02f, 176f))
            .Key(110, Open(), Ease.InOutQuad)
            .Travel(16, 27, 0.60f).Travel(80, 94, -0.16f)
            .Hit(26, 31, Odachi, 8, HitLevel.Mid, new Vector2(2.4f, 0.2f), stun: 24, hitstop: 8, shake: 0.20f, radius: 0.075f, postureMul: 1.2f)
            .Vector(StrikeVector.Thrust).Segment(Cuts, 1f)
            .Short(56, 62, -0.56f, 1.02f, 180f, 7, HitLevel.Mid, StrikeVector.Thrust, 0.12f, last: true)
            .Armour(8, 31).Mark(38, SomaCues.Second)
            .Gust(26, new Vector2(11f, 0f), 0.20f).Gust(56, new Vector2(-8f, 0f), 0.16f)
            .Fx(6, 6, FxKind.Glint).Fx(25, 32, FxKind.TrailBlade).Fx(26, 26, FxKind.Dust).Fx(40, 40, FxKind.Glint).Fx(55, 63, FxKind.TrailBladeN).Sword();

        /// <summary>Door and Wall: down where he stands. The point stops at the height of a knee, and runs on after whoever stepped back.</summary>
        static MoveDef Door() => new MoveDef(DoorAndWall, "Door and Wall", 112)
            .Key(10, Both(Tall(), -0.18f, 1.70f, 112f, 0.44f, 1.24f, 34f), Ease.OutQuad)
            .Key(25, Both(Tall().Chest(12f), -0.21f, 1.74f, 116f, 0.42f, 1.26f, 38f))
            .Key(28, Both(Cut(), 0.38f, 1.40f, 40f, 0f, 1.00f, 150f), Ease.InCubic)
            .Key(31, Both(Cut(), 0.58f, 0.96f, 0f, -0.14f, 0.96f, 176f), Ease.Linear)
            .Key(33, Both(Cut(), 0.60f, 0.72f, -12f, -0.18f, 0.94f, 186f), Ease.Linear)
            .Key(46, Both(Sunk(), 0.12f, 0.88f, 2f, 0.44f, 0.96f, 20f), Ease.InOutQuad)
            .Key(57, Both(Sunk(), 0.04f, 0.88f, 3f, 0.44f, 0.96f, 20f))
            .Key(60, Both(Cut(), 0.60f, 0.92f, 2f, -0.18f, 0.96f, 170f), Ease.OutExpo)
            .Key(65, Both(Cut(), 0.65f, 0.92f, 1f, -0.22f, 0.96f, 174f))
            .Key(80, Both(Cut(), 0.52f, 0.92f, 2f, -0.16f, 0.96f, 160f))
            .Key(112, Open(), Ease.InOutQuad)
            .Travel(14, 27, 0.14f).Travel(48, 61, 0.86f).Travel(84, 98, -0.16f)
            .Hit(28, 33, Odachi, 9, HitLevel.Overhead, new Vector2(1.2f, 0.2f), stun: 25, hitstop: 9, shake: 0.24f, radius: 0.085f, postureMul: 1.4f)
            .Vector(StrikeVector.HighOverhead).Segment(Cuts, 1f)
            .Hit(60, 65, Odachi, 8, HitLevel.Mid, new Vector2(3.4f, 0.4f), stun: 26, hitstop: 9, shake: 0.26f, heavy: true, radius: 0.08f, postureMul: 1.3f)
            .Vector(StrikeVector.Thrust).Segment(Cuts, 1f)
            .Armour(8, 33).Mark(40, SomaCues.Second)
            .Gust(28, new Vector2(4f, -11f), 0.18f).Gust(60, new Vector2(12f, 0f), 0.20f)
            .Fx(10, 10, FxKind.Glint).Fx(26, 34, FxKind.TrailBlade).Fx(46, 46, FxKind.Glint).Fx(58, 66, FxKind.TrailBlade).Fx(60, 60, FxKind.Dust).Sword();

        /// <summary>Two Shores: he turns his back and both blades go out, the long one at a head, and six frames after it the short one at an ankle. Inside them there is nothing.</summary>
        static MoveDef Shores() => new MoveDef(TwoShores, "Two Shores", 98)
            .Key(12, Both(Coiled().Chest(16f), -0.24f, 1.24f, 176f, -0.16f, 0.72f, 190f), Ease.OutQuad)
            .Key(27, Both(Coiled().Chest(17f), -0.28f, HeadLine, 180f, -0.22f, 0.62f, 194f))
            .Key(30, Both(Level(), 0.56f, HeadLine, 0f, 0.10f, 0.46f, -20f), Ease.OutExpo)
            .Key(34, Both(Level(), 0.62f, HeadLine, 0f, 0.30f, 0.44f, -16f), Ease.Linear)
            .Key(36, Both(Level(), 0.62f, 1.18f, -1f, 0.58f, 0.40f, -10f), Ease.Linear)
            .Key(41, Both(Level(), 0.60f, 1.16f, -3f, 0.61f, 0.39f, -12f))
            .Key(56, Both(Coiled().Chest(-4f), 0.40f, 1.06f, -24f, 0.36f, 0.60f, -26f), Ease.OutQuad)
            .Key(70, Both(Coiled().Chest(-4f), 0.36f, 1.04f, -26f, 0.34f, 0.62f, -26f))
            .Key(98, Open(), Ease.InOutQuad)
            .Travel(14, 28, 0.22f).Travel(72, 88, -0.10f)
            .Hit(30, 34, Odachi, 7, HitLevel.High, new Vector2(1.8f, 0.2f), stun: 24, hitstop: 8, shake: 0.20f, radius: HeadRadius)
            .Vector(StrikeVector.Mid).Segment(Cuts, 1f)
            .Short(36, 41, 0.62f, 0.34f, -4f, 6, HitLevel.Low, StrikeVector.Low, 0.10f, last: true)
            .Beyond(1.05f)
            .Armour(10, 41)
            .Gust(30, new Vector2(11f, 0f), 0.22f).Fx(8, 8, FxKind.Glint).Fx(28, 37, FxKind.TrailBlade).Fx(34, 42, FxKind.TrailBladeN).Fx(30, 30, FxKind.Dust).Sword();

        /// <summary>Down the Stair: he runs with the odachi trailing, cuts as he goes by, and puts the short sword back under his arm into whoever chases him.</summary>
        static MoveDef Down() => new MoveDef(DownTheStair, "Down the Stair", 118)
            .Key(9, Both(Sunk().Hip(0.02f, -0.18f, -10f).Chest(-12f), -0.30f, 1.04f, 186f, 0.40f, 1.10f, 20f), Ease.OutQuad)
            .Key(28, Both(Cut().Hip(0.10f, -0.16f, -12f), -0.32f, 1.04f, 184f, 0.38f, 1.12f, 22f))
            .Key(34, Both(Cut(), 0.48f, 1.02f, 6f, -0.10f, 1.00f, 150f), Ease.OutExpo)
            .Key(39, Both(Cut(), 0.60f, 0.98f, -3f, -0.16f, 0.98f, 160f))
            .Key(54, Both(Level(), 0.36f, 0.98f, -14f, 0.14f, 1.02f, 176f), Ease.InOutQuad)
            .Key(63, Both(Level(), 0.34f, 0.98f, -14f, 0.16f, 1.02f, 178f))
            .Key(66, Both(Tall().Hip(-0.06f, -0.18f, 8f).Chest(18f), 0.36f, 0.98f, -14f, -0.52f, 0.98f, 180f), Ease.OutExpo)
            .Key(71, Both(Tall().Hip(-0.08f, -0.18f, 9f).Chest(20f), 0.36f, 0.98f, -14f, -0.56f, 0.98f, 180f))
            .Key(84, Both(Tall().Hip(-0.05f, -0.16f, 7f).Chest(16f), 0.34f, 1.00f, -12f, -0.44f, 1.00f, 176f))
            .Key(118, Open(), Ease.InOutQuad)
            .Move(12, 40, 6.2f).Move(41, 50, 2.6f).Move(51, 51, 0f).NoPush(26, 62)
            .Hit(34, 39, Odachi, 9, HitLevel.Mid, new Vector2(1.0f, 0.2f), stun: 25, hitstop: 8, shake: 0.24f, radius: 0.085f, postureMul: 1.3f)
            .Vector(StrikeVector.Mid).Segment(0f, 1f)
            .Short(66, 71, -0.56f, 0.98f, 180f, 6, HitLevel.Mid, StrikeVector.Thrust, 0.12f, last: true)
            .Armour(12, 39).Mark(48, SomaCues.Second)
            .Gust(34, new Vector2(12f, 0f), 0.24f).Gust(66, new Vector2(-8f, 0f), 0.16f)
            .Fx(9, 9, FxKind.Glint).Fx(12, 12, FxKind.Dust).Fx(32, 40, FxKind.TrailBlade).Fx(52, 52, FxKind.Glint).Fx(64, 72, FxKind.TrailBladeN).Sword();

        /// <summary>
        /// The Swallow Turns, his signature: down on the place where Kage stands. The blade stops a hand over the deck, the edge turns over, and it goes back up the line it came by. Behind him there is
        /// nothing of it.
        /// </summary>
        static MoveDef Turns() => new MoveDef(Swallow, "The Swallow Turns", 142)
            .Key(12, Both(Tall(), -0.20f, 1.70f, 118f, 0.62f, 1.32f, 30f), Ease.OutQuad)
            .Key(30, Both(Tall().Chest(11f), -0.26f, 1.75f, 112f, 0.50f, 1.54f, 42f))
            .Key(34, Both(Cut(), 0.44f, 1.34f, 26f, 0.04f, 0.72f, 150f), Ease.InCubic)
            .Key(37, Both(Cut(), 0.60f, 0.92f, -4f, -0.14f, 0.78f, 186f), Ease.Linear)
            .Key(40, Both(Deep(), 0.63f, 0.58f, -22f, -0.22f, 0.82f, 198f), Ease.Linear)
            .Key(56, Both(Deep(), 0.65f, 0.55f, -25f, -0.23f, 0.82f, 200f))
            .Key(66, Both(Deep(), 0.64f, 0.58f, -26f, -0.19f, 0.78f, 194f), Ease.InOutQuad)
            .Key(70, Both(Cut(), 0.70f, 0.96f, 8f, 0.60f, 0.82f, -6f), Ease.OutExpo)
            .Key(73, Both(Level().Chest(4f), 0.62f, 1.28f, 34f, 0.52f, 0.82f, -8f), Ease.Linear)
            .Key(78, Both(Tall(), 0.30f, 1.60f, 66f, 0.42f, 0.90f, -8f), Ease.Linear)
            .Key(100, Both(Tall(), 0.10f, 1.66f, 84f, 0.36f, 1.00f, -4f))
            .Key(142, Open(), Ease.InOutQuad)
            .Travel(16, 32, 0.22f).Travel(60, 71, 0.24f).Travel(106, 124, -0.12f)
            .Hit(34, 40, Odachi, 11, HitLevel.Overhead, new Vector2(0.8f, 0f), stun: 28, hitstop: 10, shake: 0.30f, heavy: true, radius: 0.085f, postureMul: 1.6f)
            .Vector(StrikeVector.HighOverhead).Segment(Cuts, 1f)
            .Hit(70, 78, Odachi, 13, HitLevel.Mid, new Vector2(2.2f, 6.0f), stun: 32, hitstop: 13, shake: 0.42f, launch: true, heavy: true, radius: 0.10f, postureMul: 1.7f)
            .Vector(StrikeVector.Upward).Segment(Cuts, 1f)
            .Armour(10, 78)
            .Mark(44, SomaCues.Second).Mark(58, SomaCues.SwallowTurn)
            .Gust(34, new Vector2(4f, -13f), 0.22f).Gust(70, new Vector2(3f, 13f), 0.26f)
            .Fx(12, 12, FxKind.Glint).Fx(32, 41, FxKind.TrailBlade).Fx(40, 40, FxKind.Dust).Fx(58, 58, FxKind.Glint).Fx(68, 79, FxKind.TrailBlade).Fx(70, 70, FxKind.Dust).Sword();

        /// <summary>
        /// Crossed: the short sword across the long one before his breast, and nothing moves. What Kage throws at it from the front is caught, and the short one is already loose
        /// (<see cref="Uncrossed"/>). It is to "Two Breaths" what <see cref="EyesShut"/> is to "One Cut".
        /// </summary>
        static MoveDef Crossed()
        {
            Pose Shut() => Both(Wide(), 0.34f, 0.98f, 58f, 0.42f, 1.22f, 118f);
            var m = new MoveDef(CrossedBlades, "Crossed", 60)
                .Key(4, Shut(), Ease.OutExpo)
                .Key(34, Shut())
                .Key(60, Open(), Ease.InOutQuad)
                .Mark(1, CrossedBlades + GonryuCues.Windup).Fx(3, 3, FxKind.Glint).Sword();
            m.counterFrom = 4;
            m.counterTo = 34;
            m.counterFrontOnly = true;
            m.counterAnswer = GonryuCues.Beats(Uncrossed(), 16);
            return m;
        }

        /// <summary>The caught blade goes one way, and the short sword the other: across the belly, out of a twist that shows it.</summary>
        static MoveDef Uncrossed() => new MoveDef(CrossedAnswer, "Uncrossed", 64)
            .Key(8, Both(Coiled(), 0.10f, 1.30f, 96f, -0.12f, 1.04f, 168f), Ease.OutQuad)
            .Key(16, Both(Coiled(), 0.04f, 1.34f, 106f, -0.16f, 1.02f, 172f))
            .Key(19, Both(Cut(), -0.14f, 1.42f, 136f, 0.60f, 1.00f, 2f), Ease.OutExpo)
            .Key(24, Both(Cut(), -0.18f, 1.42f, 138f, 0.62f, 0.98f, -4f))
            .Key(38, Both(Cut(), -0.16f, 1.44f, 138f, 0.52f, 0.96f, -10f))
            .Key(64, Open(), Ease.InOutQuad)
            .Travel(9, 18, 0.26f).Travel(42, 56, -0.12f)
            .Short(19, 24, 0.62f, 1.00f, 0f, 9, HitLevel.Mid, StrikeVector.Mid, 0.12f, last: true)
            .Armour(0, 24)
            .Gust(19, new Vector2(8f, 0f), 0.18f).Fx(3, 3, FxKind.Glint).Fx(17, 25, FxKind.TrailBladeN).Sword();

        // ---------------------------------------------------------------- the change
        /// <summary>The empty scabbard goes along the deck, spinning, at the height of a shin. It lies marked for as long as it is behind him.</summary>
        static readonly HazardDef Slide = new()
        {
            id = ScabbardSlide,
            telegraphFrames = 24, withMove = true, endsWithMove = true,
            strikeFrames = 7,
            size = new Vector2(3.6f, 0.34f),
            hit = new HitWindow { dmg = 6, level = HitLevel.Low, kb = new Vector2(2.4f, 1.6f), stun = 24, hitstop = 7, shake = 0.24f, knockdown = true, heavy = true },
            telegraphCue = SomaCues.ScabbardMark, strikeCue = SomaCues.ScabbardStrike,
        };
        const int Thrown = 57;

        /// <summary>
        /// The Empty Scabbard (<see cref="PhaseDef.enterMove"/>): he draws once more, and does not put the sword back. The scabbard comes off his back and goes along the deck at Kage's shins, marked for
        /// 24 frames. The cord that carried it goes round his sleeves. And the hand that has never touched the short sword takes it. Nothing hurts him before that.
        /// </summary>
        public static readonly MoveDef Entry = GonryuCues.Beats(new MoveDef(EmptyScabbard, "The Empty Scabbard", 132)
            .Key(10, Grip(Standing()), Ease.OutQuad)
            .Key(24, One(Standing(), -0.12f, 1.66f, 124f, 0.30f, 1.00f), Ease.InOutQuad)
            .Key(41, One(Sunk().Hip(-0.05f, -0.22f, 5f), -0.36f, 1.30f, 150f, -0.10f, 0.90f), Ease.InOutQuad)
            .Key(53, One(Sunk().Hip(-0.06f, -0.24f, 6f), -0.38f, 1.28f, 152f, -0.16f, 0.88f))
            .Key(Thrown, One(Cut(), -0.46f, 1.08f, 162f, 0.62f, 0.80f), Ease.OutExpo)
            .Key(68, One(Cut(), -0.46f, 1.10f, 162f, 0.64f, 0.82f))
            .Key(84, One(Standing(), -0.14f, 1.52f, 128f, 0.26f, 1.46f), Ease.InOutQuad)
            .Key(96, One(Standing(), -0.14f, 1.52f, 127f, 0.28f, 1.50f))
            .Key(108, Both(Parted(), -0.12f, 1.52f, 130f, 0.40f, 0.90f, -20f), Ease.InOutQuad)
            .Key(120, Both(Wide(), -0.12f, 1.51f, 136f, 0.50f, 1.02f, 20f), Ease.OutQuad)
            .Key(132, Open(), Ease.InOutQuad)
            .Invuln(0, 96).Armour(0, 120)
            .HazardAlso(Thrown - 24, Slide, 2.3f)
            .Step(Thrown, SomaScabbard.Lay)
            .Mark(30, SomaCues.ScabbardLoose).Mark(Thrown, SomaCues.ScabbardThrow).Mark(84, SomaCues.ScabbardTie).Mark(102, SomaCues.ScabbardUntie).Mark(120, SomaCues.ScabbardReady)
            .Gust(Thrown, new Vector2(12f, -2f), 0.24f).Gust(88, new Vector2(3f, 3f), 0.30f).Fx(33, 33, FxKind.Glint).Fx(Thrown, Thrown, FxKind.Dust).Fx(108, 108, FxKind.Glint).Sword(), 53);

        static void RegisterBreaths()
        {
            Art(Root(), 21, 6.0, 1.1f, 2.6f, 0.5f);
            Art(Back(), 23, 6.4, 1.3f, 3.0f, 0.5f);
            Art(Door(), 25, 7.0, 1.2f, 3.0f, 0.5f);
            Art(Shores(), 27, 7.0, 1.1f, 2.5f, 0.45f);
            Art(Down(), 28, 8.0, 2.6f, 5.6f, 0.55f);
            Art(Turns(), 31, 12.0, 1.1f, 2.7f, 0.55f).weight = 1.6f;
            Reg(CrossedBlades, Crossed(), 2.4, 0f, 2.0f, 1f, (_, _) => false).reactive = true;        // for his style alone, as Eyes Shut is
        }

        static void StringsOfBreaths(SubBossTier rung)
        {
            rung.Chain(Swallow);            // nothing follows the signature
            rung.Chain(TwoShores);
            rung.Chain(ReedAndRoot, ThroughAndBack);
            rung.Chain(ThroughAndBack, DoorAndWall);
            rung.Chain(DoorAndWall, TwoShores);
            rung.Chain(DownTheStair, ReedAndRoot);
        }
    }
}
