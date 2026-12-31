using UnityEngine;
using static Kage.ShizuneMoves;

namespace Kage
{
    /// <summary>
    /// "The Examination": the change that opens it (<see cref="Entry"/>), and the strings she leads with. In each of them she stops once, in a full pose, about twice as long as between the
    /// other blows: nothing guards her there, and a blow that reaches her ends the string.
    /// </summary>
    public static partial class ShizuneAbilities
    {
        /// <summary>The Unbroken Line, her signature: a level cut, a coil with her back to him in which she only holds, the longest lunge there is out of it, and up.</summary>
        static MoveDef Line() => new MoveDef(UnbrokenLine, "The Unbroken Line", 158)
            .Key(10, Two(Coil(), -0.10f, 1.34f, 150f), Ease.OutQuad)
            .Key(21, Two(Coil(), -0.14f, 1.32f, 156f))
            .Key(24, Two(Drive(), 0.50f, 0.96f, 2f), Ease.OutExpo)
            .Key(29, Two(Drive(), 0.56f, 0.94f, -2f))
            .Key(46, One(Low(), -0.22f, 0.92f, 180f, 0.24f, 0.94f), Ease.InOutQuad)
            .Key(75, One(Low(), -0.24f, 0.92f, 180f, 0.24f, 0.94f, 0.12f))
            .Key(78, One(Drive().Hip(0.18f, -0.22f, -12f), 0.60f, 0.96f, 0f, -0.30f, 1.00f, 0.22f), Ease.OutExpo)
            .Key(84, One(Drive().Hip(0.20f, -0.22f, -12f), 0.62f, 0.95f, -1f, -0.32f, 1.00f, 0.24f))
            .Key(100, Two(Low(), 0.06f, 0.78f, -24f), Ease.InOutQuad)
            .Key(109, Two(Low(), 0.03f, 0.76f, -26f))
            .Key(112, Two(Drive().Chest(-6f), 0.48f, 1.12f, 26f), Ease.OutExpo)
            .Key(118, Two(Tall().Hip(0.08f, -0.03f), 0.34f, 1.60f, 68f))
            .Key(132, Two(Tall(), 0.22f, 1.62f, 84f))
            .Key(158, Exam(), Ease.InOutQuad)
            .Travel(12, 23, 0.40f).Travel(34, 46, 0.30f).Travel(70, 79, 0.90f).Travel(100, 111, 0.40f).Travel(136, 150, -0.12f)
            .Hit(24, 29, Edge, 5, HitLevel.Mid, new Vector2(1.6f, 0f), stun: 20, hitstop: 6, shake: 0.16f, radius: 0.085f)
            .Vector(StrikeVector.Mid).Segment(Cuts, 1f)
            .Hit(78, 84, Edge, 9, HitLevel.Mid, new Vector2(2.4f, 0.2f), stun: 28, hitstop: 10, shake: 0.32f, heavy: true, radius: 0.09f, postureMul: 1.5f)
            .Vector(StrikeVector.Mid).Segment(Cuts, 1f)
            .Hit(112, 118, Edge, 6, HitLevel.Mid, new Vector2(1.8f, 5.4f), stun: 28, hitstop: 9, shake: 0.28f, launch: true, heavy: true, radius: 0.10f)
            .Vector(StrikeVector.Upward).Segment(Cuts, 1f)
            .Mark(46, ShizuneCues.LineHeld)
            .Gust(24, new Vector2(10f, 0f), 0.20f).Gust(78, new Vector2(12f, 0f), 0.26f).Gust(112, new Vector2(3f, 10f), 0.20f)
            .Fx(6, 6, FxKind.Glint).Fx(22, 30, FxKind.TrailBlade).Fx(66, 66, FxKind.Glint).Fx(76, 85, FxKind.TrailBlade).Fx(78, 78, FxKind.Dust).Fx(110, 119, FxKind.TrailBlade).Sword();

        /// <summary>Opening Question: she runs with the naginata trailing, and the point swings ahead of her eight frames before it comes.</summary>
        static MoveDef Question() => new MoveDef(OpeningQuestion, "Opening Question", 84)
            .Key(10, One(Low().Hip(0.04f, -0.16f, -10f).Chest(-12f), -0.26f, 0.92f, 188f, 0.22f, 1.02f), Ease.OutQuad)
            .Key(32, One(Drive().Hip(0.10f, -0.14f, -12f), -0.26f, 0.94f, 186f, 0.24f, 1.02f))
            .Key(38, Two(Coil().Hip(0.02f, -0.16f, -2f), -0.06f, 1.00f, 2f, -0.24f, 0.40f), Ease.InOutQuad)
            .Key(42, Two(Drive(), 0.54f, 0.98f, 0f), Ease.OutExpo)
            .Key(47, Two(Drive(), 0.60f, 0.98f, 0f))
            .Key(58, Two(Drive(), 0.42f, 0.98f, 2f))
            .Key(84, Exam(), Ease.InOutQuad)
            .Move(12, 41, 4.4f).Move(42, 52, 2.6f).Move(53, 53, 0f)
            .Hit(42, 47, Edge, 7, HitLevel.Mid, new Vector2(3.8f, 0.6f), stun: 25, hitstop: 8, shake: 0.24f, heavy: true, radius: 0.08f, postureMul: 1.3f)
            .Vector(StrikeVector.Thrust).Segment(Cuts, 1f)
            .Gust(42, new Vector2(10f, 0f), 0.24f).Fx(12, 12, FxKind.Dust).Fx(34, 34, FxKind.Glint).Fx(41, 48, FxKind.TrailBlade).Sword();

        /// <summary>Running Hand: across at the head, back at the ribs, both arms up, and there she stops. Then it falls.</summary>
        static MoveDef Hand() => new MoveDef(RunningHand, "Running Hand", 130)
            .Key(9, Two(Coil(), -0.16f, HeadLine, 176f, 0f, 0.34f), Ease.OutQuad)
            .Key(18, Two(Coil(), -0.20f, HeadLine, 180f, 0f, 0.34f))
            .Key(21, Two(Level(), 0.46f, HeadLine, 0f), Ease.OutExpo)
            .Key(25, Two(Level(), 0.52f, HeadLine, 0f))
            .Key(33, Two(Coil(), -0.16f, 1.00f, 184f, 0f, 0.34f), Ease.InOutQuad)
            .Key(36, Two(Coil(), -0.18f, 0.98f, 184f, 0f, 0.34f))
            .Key(39, Two(Drive(), 0.50f, 0.92f, 0f), Ease.OutExpo)
            .Key(43, Two(Drive(), 0.54f, 0.90f, -2f))
            .Key(52, Two(Tall(), 0.04f, 1.60f, 100f, 0f, 0.34f), Ease.InOutQuad)
            .Key(79, Two(Tall(), 0.01f, 1.62f, 106f, 0f, 0.34f))
            .Key(82, Two(Drive(), 0.40f, 1.34f, 34f), Ease.InCubic)
            .Key(85, Two(Drive(), 0.56f, 0.94f, -3f), Ease.Linear)
            .Key(88, Two(Sunk(), 0.52f, 0.68f, -17f), Ease.Linear)
            .Key(102, Two(Sunk(), 0.48f, 0.66f, -17f))
            .Key(130, Exam(), Ease.InOutQuad)
            .Travel(12, 20, 0.22f).Travel(30, 38, 0.20f).Travel(72, 81, 0.30f).Travel(106, 120, -0.12f)
            .Hit(21, 25, Edge, 4, HitLevel.High, new Vector2(0.9f, 0f), stun: 15, hitstop: 5, shake: 0.13f, radius: HeadRadius)
            .Vector(StrikeVector.Mid).Segment(Cuts, 1f)
            .Hit(39, 43, Edge, 4, HitLevel.Mid, new Vector2(1.0f, 0f), stun: 20, hitstop: 6, shake: 0.14f, radius: 0.085f)
            .Vector(StrikeVector.Mid).Segment(Cuts, 1f)
            .Hit(82, 88, Edge, 9, HitLevel.Overhead, new Vector2(2.4f, 1.6f), stun: 28, hitstop: 10, shake: 0.32f, knockdown: true, heavy: true, radius: 0.085f, postureMul: 1.6f)
            .Vector(StrikeVector.HighOverhead).Segment(Cuts, 1f)
            .Mark(52, ShizuneCues.HandHeld)
            .Gust(21, new Vector2(10f, 1f), 0.16f).Gust(39, new Vector2(10f, 0f), 0.16f).Gust(82, new Vector2(4f, -12f), 0.22f)
            .Fx(6, 6, FxKind.Glint).Fx(20, 26, FxKind.TrailBlade).Fx(38, 44, FxKind.TrailBlade).Fx(68, 68, FxKind.Glint).Fx(80, 89, FxKind.TrailBlade).Fx(88, 88, FxKind.Dust).Sword();

        /// <summary>Two Leaves: she turns on the way in, twice. One at the head, one at the feet.</summary>
        static MoveDef Leaves() => new MoveDef(TwoLeaves, "Two Leaves", 106)
            .Key(11, Two(Coil(), -0.18f, 1.26f, 176f, 0f, 0.34f), Ease.OutQuad)
            .Key(22, Two(Coil(), -0.22f, HeadLine, 180f, 0f, 0.34f))
            .Key(25, Two(Level(), 0.50f, HeadLine, 0f), Ease.OutExpo)
            .Key(30, Two(Level(), 0.56f, HeadLine, 0f))
            .Key(44, One(Low(), -0.22f, 0.72f, 192f, 0.24f, 0.90f), Ease.InOutQuad)
            .Key(51, One(Low(), -0.25f, 0.70f, 193f, 0.24f, 0.90f))
            .Key(54, One(Sunk(), 0.56f, 0.55f, -9f, -0.24f, 0.90f), Ease.OutExpo)
            .Key(57, One(Sunk(), 0.59f, 0.54f, -10f, -0.26f, 0.90f))
            .Key(60, One(Sunk(), 0.50f, 0.52f, -11f, -0.26f, 0.90f), Ease.InCubic)
            .Key(74, One(Sunk(), 0.34f, 0.56f, -16f, -0.24f, 0.92f))
            .Key(106, Exam(), Ease.InOutQuad)
            .Travel(10, 24, 0.72f).Travel(38, 53, 0.66f).Travel(80, 94, -0.12f)
            .Hit(25, 30, Edge, 4, HitLevel.High, new Vector2(0.9f, 0f), stun: 20, hitstop: 6, shake: 0.15f, radius: HeadRadius)
            .Vector(StrikeVector.Mid).Segment(Cuts, 1f)
            .Hit(54, 59, Edge, 6, HitLevel.Low, new Vector2(1.6f, 1.8f), stun: 25, hitstop: 8, shake: 0.22f, knockdown: true, radius: 0.085f, postureMul: 1.2f)
            .Vector(StrikeVector.Low).Segment(Cuts, 1f)
            .Mark(8, ShizuneCues.LeafHigh).Mark(36, ShizuneCues.LeafLow)
            .Gust(25, new Vector2(11f, 1f), 0.18f).Gust(54, new Vector2(9f, -3f), 0.18f)
            .Fx(8, 8, FxKind.Glint).Fx(23, 31, FxKind.TrailBlade).Fx(36, 36, FxKind.Glint).Fx(52, 61, FxKind.TrailBlade).Fx(54, 54, FxKind.Dust).Sword();

        /// <summary>Over the Class: she plants the foot of the haft, swings up over it and over him, and strikes where he stood.</summary>
        static MoveDef Over() => new MoveDef(OverTheClass, "Over the Class", 102)
            .Key(12, Two(Low(), 0.34f, 1.10f, 104f, -0.24f, -0.34f), Ease.OutQuad)
            .Key(23, Two(Low().Hip(0f, -0.36f, -4f), 0.36f, 1.06f, 100f, -0.24f, -0.34f))
            .Key(30, Two(P().Hip(0.02f, 0f, -14f).Chest(-10f).LegN(70f, -80f, 10f).LegF(34f, -70f, 10f), 0.10f, 1.30f, 60f), Ease.OutQuad)
            .Key(46, Two(P().Hip(0.02f, -0.04f, 6f).Chest(12f).LegN(58f, -76f, 10f).LegF(20f, -62f, 10f), -0.02f, 1.62f, 116f), Ease.InOutQuad)
            .Key(55, Two(Coil(), -0.04f, 1.60f, 118f))
            .Key(58, Two(Drive(), 0.40f, 1.34f, 34f), Ease.InCubic)
            .Key(61, Two(Drive(), 0.54f, 0.94f, -3f), Ease.Linear)
            .Key(64, Two(Sunk(), 0.50f, 0.68f, -17f), Ease.Linear)
            .Key(78, Two(Sunk(), 0.46f, 0.66f, -17f))
            .Key(102, Exam(), Ease.InOutQuad)
            .Vault(24, 48, 1.45f, 1.55f, 0.6f, 0.3f).NoPush(24, 48)
            .Hit(58, 64, Edge, 8, HitLevel.Overhead, new Vector2(2.4f, 1.4f), stun: 27, hitstop: 9, shake: 0.30f, knockdown: true, heavy: true, radius: 0.085f, postureMul: 1.5f)
            .Vector(StrikeVector.HighOverhead).Segment(Cuts, 1f)
            .Mark(24, ShizuneCues.OverLeave).Mark(48, ShizuneCues.OverLand)
            .Gust(58, new Vector2(4f, -12f), 0.22f).Fx(10, 10, FxKind.Glint).Fx(24, 24, FxKind.Dust).Fx(48, 48, FxKind.Dust).Fx(56, 65, FxKind.TrailBlade).Sword();

        /// <summary>Full Stop: the highest leap there is, and straight down with both arms on the place where he stood. A ring runs out from the point.</summary>
        static MoveDef Stop() => new MoveDef(FullStop, "Full Stop", 116)
            .Key(12, Two(Low(), 0.02f, 0.88f, 70f), Ease.OutQuad)
            .Key(27, Two(Low().Hip(-0.04f, -0.42f, 2f), 0f, 0.80f, 74f))
            .Key(36, Two(P().Hip(0.02f, 0f, 8f).Chest(16f).Head(-6f).LegN(62f, -88f, 10f).LegF(22f, -74f, 10f), -0.02f, 1.62f, 112f), Ease.OutQuad)
            .Key(48, Two(P().Hip(0.02f, 0f, 4f).Chest(10f).Head(2f).LegN(60f, -84f, 10f).LegF(20f, -70f, 10f), 0.02f, 1.64f, 104f))
            .Key(52, Two(Drive(), 0.40f, 1.30f, 32f), Ease.InCubic)
            .Key(55, Two(Drive(), 0.52f, 0.92f, -5f), Ease.Linear)
            .Key(58, Two(Sunk().Hip(0.12f, -0.44f, -12f), 0.48f, 0.62f, -19f), Ease.Linear)
            .Key(94, Two(Sunk().Hip(0.12f, -0.44f, -12f), 0.46f, 0.60f, -19f))
            .Key(116, Exam(), Ease.InOutQuad)
            .Vault(28, 52, -1.75f, 2.0f, 0.5f, 0.4f).NoPush(28, 52)
            .Hit(52, 58, Edge, 10, HitLevel.Overhead, new Vector2(2.4f, 2.0f), stun: 30, hitstop: 12, shake: 0.42f, knockdown: true, heavy: true, radius: 0.09f, postureMul: 1.8f)
            .Vector(StrikeVector.HighOverhead).Segment(Cuts, 1f)
            .HazardOnTargetAlso(28, StopRing)       // where he stands as she leaves the deck, which is what she jumps at
            .Mark(28, ShizuneCues.StopLeave).Mark(58, ShizuneCues.StopLand).Mark(95, ShizuneCues.StopFree)
            .Gust(52, new Vector2(3f, -13f), 0.26f).Fx(10, 10, FxKind.Glint).Fx(28, 28, FxKind.Dust).Fx(50, 59, FxKind.TrailBlade).Fx(58, 58, FxKind.Dust).Sword();

        /// <summary>The ring of Full Stop: along the deck, low, on the heels of the blade. A jump clears it. It lies marked round the place she jumps at for as long as she is in the air.</summary>
        static readonly HazardDef StopRing = new()
        {
            id = FullStopRing,
            telegraphFrames = 31, withMove = true, endsWithMove = true,
            strikeFrames = 6,
            size = new Vector2(2.9f, 0.32f),
            hit = new HitWindow { dmg = 4, level = HitLevel.Low, kb = new Vector2(1.6f, 0.6f), stun = 22, hitstop = 6, shake = 0.24f },
            telegraphCue = ShizuneCues.StopMark, strikeCue = ShizuneCues.StopStrike,
        };

        /// <summary>The ring of The Bow, round her on both sides.</summary>
        static readonly HazardDef TheBowRing = new()
        {
            id = BowRing,
            telegraphFrames = 26, withMove = true, endsWithMove = true,
            strikeFrames = 5,
            size = new Vector2(3.6f, 0.32f),
            hit = new HitWindow { dmg = 5, level = HitLevel.Low, kb = new Vector2(4.2f, 0.6f), stun = 23, hitstop = 7, shake = 0.24f, heavy = true },
            telegraphCue = ShizuneCues.BowMark, strikeCue = ShizuneCues.BowStrike,
        };

        /// <summary>
        /// The Bow (<see cref="PhaseDef.enterMove"/>): she lifts the naginata a hand's breadth and its foot comes down: a ring along the deck, marked for 26 frames. Then she bows to him, once, as
        /// one bows to somebody worth examining, undoes the cord of her coat, and takes the naginata over her head. Nothing hurts her before the cord. What she knew of him is forgotten.
        /// </summary>
        public static readonly MoveDef Entry = new MoveDef(TheBow, "The Bow", 118)
            .Key(12, One(Tall(), 0.18f, 1.34f, 93f, 0.02f, 1.04f, -0.30f), Ease.InOutQuad)
            .Key(25, One(Tall(), 0.18f, 1.38f, 93f, 0.02f, 1.04f, -0.30f))
            .Key(28, One(P().Hip(0f, -0.03f, 1f).Chest(1f).Head(2f).Feet(0.15f, -0.13f), 0.18f, 1.14f, 91f, 0.02f, 1.02f, -0.30f), Ease.InCubic)
            .Key(38, One(P().Hip(0f, -0.03f, 1f).Chest(0f).Head(2f).Feet(0.15f, -0.13f), 0.18f, 1.14f, 91f, 0.04f, 1.00f, -0.30f))
            .Key(50, One(P().Hip(-0.06f, -0.04f, -14f).Chest(-30f).Head(-6f).Feet(0.15f, -0.13f), 0.26f, 1.06f, 91f, 0.06f, 0.86f, -0.30f), Ease.InOutQuad)
            .Key(66, One(P().Hip(-0.06f, -0.04f, -15f).Chest(-32f).Head(-6f).Feet(0.15f, -0.13f), 0.26f, 1.05f, 91f, 0.06f, 0.84f, -0.30f))
            .Key(78, One(Tall(), 0.20f, 1.16f, 92f, 0.10f, 1.16f, -0.30f), Ease.InOutQuad)
            .Key(88, One(Tall().Chest(12f), 0.24f, 1.18f, 90f, -0.30f, 1.14f, -0.30f), Ease.OutQuad)
            .Key(100, Two(Coil(), 0.06f, 1.44f, 40f), Ease.InOutQuad)
            .Key(118, Exam(), Ease.InOutQuad)
            .Invuln(0, 70).Armour(0, 96)
            .HazardAlso(2, TheBowRing, 0f)
            .Mark(4, ShizuneCues.BowLift).Mark(28, ShizuneCues.BowKnock).Mark(44, ShizuneCues.BowDown).Mark(80, ShizuneCues.BowCord).Mark(106, ShizuneCues.BowReady)
            .Gust(80, new Vector2(6f, 4f), 0.40f).Fx(4, 4, FxKind.Glint).Fx(28, 28, FxKind.Dust).Fx(80, 80, FxKind.Dust).Sword();

        static void RegisterExam()
        {
            Art(Line(), 21, 11.0, 1.2f, 3.4f, 0.6f).weight = 1.6f;
            Art(Question(), 38, 7.0, 2.6f, 5.6f, 0.55f);
            Art(Hand(), 18, 6.4, 1.1f, 2.8f, 0.5f);
            Art(Leaves(), 22, 6.0, 1.6f, 3.4f, 0.5f);
            Art(Over(), 23, 8.0, 0.8f, 2.6f, 0.45f);
            Art(Stop(), 27, 9.0, 2.0f, 4.8f, 0.5f);
        }

        static void StringsExam(SubBossTier rung)
        {
            rung.Chain(UnbrokenLine);           // nothing follows the signature
            rung.Chain(OpeningQuestion, RunningHand, TwoLeaves);
            rung.Chain(RunningHand, OverTheClass);
            rung.Chain(TwoLeaves, FullStop, OpeningQuestion);
            rung.Chain(OverTheClass, TwoLeaves, UnbrokenLine);
            rung.Chain(FullStop);
            rung.Chain(Dismissed, OpeningQuestion, FullStop, UnbrokenLine);
        }
    }
}
