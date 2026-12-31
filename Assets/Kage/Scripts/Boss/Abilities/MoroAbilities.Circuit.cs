using UnityEngine;
using static Kage.MoroMoves;

namespace Kage
{
    /// <summary>
    /// "Short Circuit": the change that opens it (<see cref="Entry"/>), and what he does with a line in each hand. The one for the great hand is on his hit line; the other, and the current, strike with it
    /// in the same window (<see cref="MoroLines.Also"/>).
    /// </summary>
    public static partial class MoroAbilities
    {
        /// <summary>Where the two coppers land, metres ahead of him, and how high the current between them stands.</summary>
        internal const float NearCopper = 1.55f, FarCopper = 2.93f, Current = 0.42f;

        /// <summary>
        /// Short Circuit, his signature: both arms go back, and a copper comes down on either side of Kage. A third of a second later the current goes from one to the other, and no guard stops it. In at his
        /// feet, out past the far one or in the air, there is none.
        /// </summary>
        static MoveDef Circuits() => new MoveDef(ShortCircuit, "Short Circuit", 128)
            .Cast(14, Coil(), 0.00f, 1.40f, -0.60f, 2.80f, 0.10f, 1.50f, Ease.OutQuad)
            .Cast(26, Tall(), -0.26f, 1.52f, -2.30f, 1.20f, -0.22f, 1.40f, Ease.InOutQuad)
            .Cast(37, Tall().Chest(14f), -0.28f, 1.54f, -2.35f, 1.05f, -0.24f, 1.42f)
            .Cast(40, Drive(), 0.70f, 1.00f, FarCopper, 0.40f, 0.60f, 1.18f, Ease.OutExpo)
            .Cast(44, Drive(), 0.70f, 0.96f, FarCopper, 0.10f, 0.62f, 1.12f)
            .Cast(82, Drive(), 0.68f, 0.94f, FarCopper, 0.10f, 0.60f, 1.08f)
            .Home(128, Reared())
            .Travel(26, 39, 0.18f).Travel(96, 114, -0.16f)
            .Armour(20, 44)
            .Hit(40, 44, Both, 4, HitLevel.Mid, new Vector2(0.2f, 0f), stun: 20, hitstop: 6, shake: 0.18f, radius: 0.10f)
            .Vector(StrikeVector.HighOverhead).Segment(0.80f, 1f).Also(NearCopper, 0.90f, NearCopper, 0.10f)
            .Grounds(NearCopper - 0.2f, FarCopper)
            .Hit(62, 74, Both, 9, HitLevel.Unblockable, new Vector2(1.6f, 3.2f), stun: 30, hitstop: 12, shake: 0.42f, knockdown: true, heavy: true, radius: 0.24f)
            .Vector(StrikeVector.Mid).Segment(0.90f, 1f).Also(NearCopper + 0.15f, Current, FarCopper - 0.10f, Current)
            .Mark(4, MoroCues.CircuitOpen).Mark(45, MoroCues.CircuitSet).Mark(62, MoroCues.CircuitShut).Mark(75, MoroCues.CircuitSpent)
            .Gust(40, new Vector2(6f, -10f), 0.20f).Fx(8, 8, FxKind.Glint).Fx(38, 45, FxKind.TrailBlade).Fx(42, 42, FxKind.Dust).Fx(52, 52, FxKind.Glint).Sword();

        /// <summary>High Line, Low Line: one copper by the lantern, one on the deck. The upper always goes first.</summary>
        static MoveDef Heights() => new MoveDef(HighLow, "High Line, Low Line", 98)
            .Cast(9, Coil(), -0.10f, 1.36f, -0.40f, 2.20f, 0.10f, 0.62f, Ease.OutQuad)
            .Cast(19, Coil(), -0.14f, 1.38f, -0.60f, 2.30f, 0.06f, 0.58f)
            .Cast(22, Level(), 0.58f, 1.13f, 2.60f, 1.54f, -0.14f, 0.70f, Ease.OutExpo)
            .Cast(26, Level(), 0.62f, 1.125f, 2.70f, 1.54f, -0.18f, 0.66f)
            .Cast(38, Low(), -0.14f, 0.62f, -1.60f, 0.16f, 0.30f, 1.10f, Ease.InOutQuad)
            .Cast(47, Low(), -0.18f, 0.60f, -1.80f, 0.14f, 0.30f, 1.12f)
            .Cast(50, Sunk(), 0.66f, 0.42f, 2.70f, 0.20f, -0.18f, 0.90f, Ease.OutExpo)
            .Cast(55, Sunk(), 0.70f, 0.40f, 2.80f, 0.16f, -0.20f, 0.88f)
            .Cast(68, Sunk(), 0.62f, 0.40f, 2.50f, 0.10f, -0.14f, 0.90f)
            .Home(98, Reared())
            .Travel(12, 21, 0.14f).Travel(38, 49, 0.20f).Travel(74, 88, -0.14f)
            .Hit(22, 26, Line, 4, HitLevel.High, new Vector2(0.6f, 0f), stun: 21, hitstop: 6, shake: 0.14f, radius: HeadLine)
            .Vector(StrikeVector.Mid).Segment(0.20f, 1f)
            .Hit(50, 55, Line, 6, HitLevel.Low, new Vector2(2.0f, 1.6f), stun: 25, hitstop: 8, shake: 0.22f, knockdown: true, radius: 0.08f, postureMul: 1.2f)
            .Vector(StrikeVector.Low).Segment(0.20f, 1f)
            .Grounds(1.1f, 2.8f)
            .Mark(4, MoroCues.LineHigh).Mark(30, MoroCues.LineLow)
            .Gust(22, new Vector2(9f, 1f), 0.16f).Gust(50, new Vector2(9f, -3f), 0.16f)
            .Fx(20, 27, FxKind.TrailBlade).Fx(48, 56, FxKind.TrailBlade).Fx(50, 50, FxKind.Dust).Sword();

        /// <summary>
        /// Two Circuits: the coppers are struck together and the deck is charged in two places, one at his feet and one behind Kage, with a gap between them that a man stands in at his ease
        /// (<see cref="MoroFloor.Gap"/>). With Kage beyond it the far one is not laid at all.
        /// </summary>
        static MoveDef Pair() => new MoveDef(TwoCircuits, "Two Circuits", 92)
            .Cast(12, Coil(), 0.30f, 1.20f, 0.70f, 1.80f, 0.40f, 1.24f, Ease.OutQuad)
            .Cast(27, Coil(), 0.34f, 1.16f, 0.75f, 1.70f, 0.42f, 1.18f)
            .Cast(30, Sunk(), 0.66f, 0.44f, 1.95f, 0.14f, 0.60f, 0.60f, Ease.OutExpo)
            .Cast(34, Sunk(), 0.68f, 0.40f, 2.00f, 0.12f, 0.62f, 0.56f)
            .Cast(56, Sunk(), 0.62f, 0.40f, 2.00f, 0.10f, 0.58f, 0.58f)
            .Home(92, Reared())
            .Travel(18, 29, 0.10f).Travel(62, 78, -0.12f)
            .Hit(30, 34, Line, 4, HitLevel.Low, new Vector2(1.0f, 0.4f), stun: 22, hitstop: 6, shake: 0.18f, radius: 0.09f)
            .Vector(StrikeVector.Low).Segment(0.20f, 1f)
            .Lays(4, 34, 1.20f, 2.00f).Lays(5, 34, 3.00f, 3.60f)
            .Mark(12, MoroCues.CoppersMeet)
            .Gust(30, new Vector2(8f, -4f), 0.18f).Fx(8, 8, FxKind.Glint).Fx(28, 35, FxKind.TrailBlade).Fx(31, 31, FxKind.Dust).Sword();

        /// <summary>Over the Hump: only the small arm moves, and the line that stood over him falls ahead.</summary>
        static MoveDef Hump() => new MoveDef(OverTheHump, "Over the Hump", 86)
            .Cast(12, Coil(), -0.10f, 1.56f, -1.20f, 2.90f, 0.34f, 0.70f, Ease.OutQuad)
            .Cast(25, Coil(), -0.14f, 1.58f, -1.70f, 2.60f, 0.32f, 0.66f)
            .Cast(28, Level(), 0.54f, 1.28f, 2.10f, 2.20f, 0.24f, 0.70f, Ease.InCubic)
            .Cast(31, Drive(), 0.68f, 0.94f, 2.60f, 0.90f, 0.10f, 0.72f, Ease.Linear)
            .Cast(33, Drive(), 0.66f, 0.80f, 2.60f, 0.16f, 0.06f, 0.70f, Ease.Linear)
            .Cast(60, Drive(), 0.60f, 0.76f, 2.60f, 0.10f, 0.06f, 0.70f)
            .Home(86, Reared())
            .Travel(16, 27, 0.16f).Travel(64, 78, -0.14f)
            .Hit(28, 33, Line, 8, HitLevel.Overhead, new Vector2(2.4f, 0.4f), stun: 26, hitstop: 9, shake: 0.30f, heavy: true, radius: 0.09f, postureMul: 1.5f)
            .Vector(StrikeVector.HighOverhead).Segment(0.30f, 1f)
            .Grounds(1.1f, 2.6f)
            .Gust(28, new Vector2(5f, -11f), 0.20f).Fx(8, 8, FxKind.Glint).Fx(26, 34, FxKind.TrailBlade).Fx(32, 32, FxKind.Dust).Sword();

        /// <summary>Backlash: the lines go quiet, he sinks back with the great arm behind him, and springs. The beast of the fight, and the one blow of it that is only an arm.</summary>
        static MoveDef Swipe() => new MoveDef(Backlash, "Backlash", 90)
            .Hold(12, Hands(Coil(), -0.36f, 0.92f, 180f, 0.44f, 1.14f))
            .Hold(27, Hands(Coil().Hip(-0.18f, -0.28f, 8f), -0.42f, 0.88f, 184f, 0.46f, 1.16f))
            .Hold(30, Hands(Drive(), 0.76f, 1.06f, 10f, -0.30f, 1.18f), Ease.OutExpo)
            .Hold(33, Hands(Drive(), 0.84f, 0.78f, -20f, -0.34f, 1.28f), Ease.Linear)
            .Hold(36, Hands(Sunk(), 0.60f, 0.50f, -50f, -0.36f, 1.30f), Ease.Linear)
            .Hold(66, Hands(Sunk(), 0.30f, 0.46f, -80f, -0.32f, 1.20f))
            .Home(90, Reared())
            .Travel(22, 32, 1.0f).Travel(68, 82, -0.20f)
            .Armour(12, 32)
            .Hit(30, 36, GreatArm, 9, HitLevel.Mid, new Vector2(3.8f, 1.2f), stun: 28, hitstop: 11, shake: 0.36f, knockdown: true, heavy: true, radius: 0.18f, postureMul: 1.6f)
            .Vector(StrikeVector.Mid)
            .Mark(8, MoroCues.LinesQuiet)
            .Gust(30, new Vector2(11f, -2f), 0.22f).Fx(8, 8, FxKind.Glint).Fx(22, 22, FxKind.Dust).Fx(28, 37, FxKind.TrailBlade).Sword();

        /// <summary>Both Ways: a copper before him and one behind. For a Kage who has got behind him.</summary>
        static MoveDef Ways() => new MoveDef(BothWays, "Both Ways", 78)
            .Cast(9, Planted(), 0.24f, 1.06f, 0.70f, 1.90f, 0.10f, 1.12f, Ease.OutQuad)
            .Cast(20, Planted(), 0.20f, 1.08f, 0.60f, 2.00f, 0.14f, 1.12f)
            .Cast(23, Planted(), 0.66f, 1.00f, 2.50f, 1.24f, -0.60f, 1.04f, Ease.OutExpo)
            .Cast(28, Planted(), 0.68f, 0.99f, 2.60f, 1.20f, -0.62f, 1.03f)
            .Cast(42, Planted(), 0.52f, 0.80f, 1.80f, 0.20f, -0.44f, 0.86f)
            .Home(78, Reared())
            .Hit(23, 28, Both, 6, HitLevel.High, new Vector2(2.6f, 0.4f), stun: 25, hitstop: 8, shake: 0.24f, heavy: true, radius: 0.09f)
            .Vector(StrikeVector.Thrust).Segment(0.20f, 1f).Also(-2.40f, 1.60f, -0.70f, 1.56f)
            .Mark(4, MoroCues.CoppersPart)
            .Gust(23, new Vector2(8f, 0f), 0.16f).Gust(23, new Vector2(-8f, 0f), 0.16f).Fx(4, 4, FxKind.Glint).Fx(21, 29, FxKind.TrailBlade).Sword();

        /// <summary>Reel In: a copper bites the deck beside Kage and hurts nobody. Then the line goes tight and he comes along it, shoulder first.</summary>
        static MoveDef Reel() => new MoveDef(ReelIn, "Reel In", 96)
            .Cast(10, Coil(), -0.20f, 1.10f, 0.20f, 1.90f, 0.40f, 1.06f, Ease.OutQuad)
            .Cast(16, Drive(), 0.70f, 0.90f, 3.30f, 0.10f, 0.20f, 0.96f, Ease.OutExpo)
            .Cast(26, Low(), 0.52f, 0.72f, 3.20f, 0.10f, 0.46f, 0.80f, Ease.InOutQuad)
            .Cast(38, Drive().Hip(0.20f, -0.26f, -16f), 0.40f, 0.78f, 1.60f, 0.20f, 0.30f, 0.84f)
            .Hold(46, Hands(Drive().Hip(0.20f, -0.26f, -16f), 0.34f, 0.86f, 0f, 0.26f, 0.90f))
            .Hold(66, Hands(Planted(), 0.36f, 0.76f, -20f, 0.24f, 1.00f), Ease.InOutQuad)
            .Home(96, Reared())
            .Travel(28, 46, 2.5f).Travel(47, 52, 0.18f)
            .Armour(28, 46)
            .Hit(38, 46, Shoulder, 7, HitLevel.Mid, new Vector2(3.4f, 0.8f), stun: 26, hitstop: 9, shake: 0.30f, heavy: true, radius: 0.20f, postureMul: 1.4f)
            .Vector(StrikeVector.Thrust)
            .Mark(16, MoroCues.CopperBites).Mark(26, MoroCues.LineTight)
            .Gust(38, new Vector2(9f, 0f), 0.26f).Fx(6, 6, FxKind.Glint).Fx(16, 16, FxKind.Dust).Fx(30, 30, FxKind.Dust).Fx(40, 40, FxKind.Dust).Sword();

        static readonly HitPoint[] Shoulder = { HitPoint.FistF, HitPoint.Fist, HitPoint.Head, HitPoint.KneeN };

        /// <summary>The share of his health from which he turns everything on.</summary>
        public const float OnAt = 0.34f;
        static bool Failing(Fighter self, Fighter kage) => self != null && self.health <= self.maxHealth * OnAt;

        /// <summary>
        /// Everything On: at the head, at the feet, each with its own mark, and then both lines stand over him in one arch and come down along the whole deck before him. Only at his feet is there none.
        /// It is more than he can carry: it goes home through him every time (<see cref="MoroFloor.Hang"/>).
        /// </summary>
        static MoveDef Everything() => new MoveDef(EverythingOn, "Everything On", 170)
            .Cast(16, Coil(), -0.10f, 1.40f, -0.60f, 2.60f, 0.10f, 1.50f, Ease.InOutQuad)
            .Cast(47, Coil().Hip(-0.14f, -0.22f, 8f), -0.16f, 1.42f, -0.90f, 2.40f, 0.06f, 1.52f)
            .Cast(50, Level(), 0.60f, 1.13f, 2.70f, 1.54f, 0.30f, 1.10f, Ease.OutExpo)
            .Cast(55, Level(), 0.62f, 1.125f, 2.80f, 1.54f, 0.26f, 1.08f)
            .Cast(68, Low(), -0.20f, 0.64f, -1.90f, 0.16f, 0.30f, 1.00f, Ease.InOutQuad)
            .Cast(81, Low(), -0.24f, 0.62f, -2.10f, 0.14f, 0.30f, 1.00f)
            .Cast(84, Sunk(), 0.66f, 0.42f, 2.70f, 0.20f, -0.20f, 0.88f, Ease.OutExpo)
            .Cast(90, Sunk(), 0.70f, 0.40f, 2.80f, 0.16f, -0.22f, 0.86f)
            .Cast(106, Tall().Chest(16f), -0.14f, 1.62f, -1.60f, 3.00f, -0.04f, 1.66f, Ease.InOutQuad)
            .Cast(127, Tall().Chest(20f), -0.18f, 1.66f, -2.40f, 2.80f, -0.08f, 1.70f)
            .Cast(130, Level(), 0.54f, 1.30f, 2.20f, 2.40f, 0.44f, 1.36f, Ease.InCubic)
            .Cast(134, Drive(), 0.70f, 0.86f, 2.80f, 0.60f, 0.62f, 0.94f, Ease.Linear)
            .Cast(138, Sunk(), 0.68f, 0.46f, 2.92f, 0.14f, 0.60f, 0.54f, Ease.Linear)
            .Cast(152, Sunk(), 0.66f, 0.44f, 2.92f, 0.12f, 0.58f, 0.52f)
            .Home(170, Reared())
            .Travel(36, 49, 0.30f).Travel(70, 83, 0.30f).Travel(110, 128, 0.20f)
            .Armour(10, 138)
            .Hit(50, 55, Line, 6, HitLevel.High, new Vector2(0.9f, 0f), stun: 30, hitstop: 8, shake: 0.26f, radius: HeadLine)
            .Vector(StrikeVector.Mid).Segment(0.15f, 1f)
            .Hit(84, 90, Line, 6, HitLevel.Low, new Vector2(0.9f, 0f), stun: 30, hitstop: 8, shake: 0.26f, radius: 0.08f)
            .Vector(StrikeVector.Low).Segment(0.15f, 1f)
            .Hit(130, 138, Line, 11, HitLevel.Overhead, new Vector2(2.8f, 2.2f), stun: 32, hitstop: 14, shake: 0.55f, knockdown: true, heavy: true, radius: 0.12f, postureMul: 2.0f)
            .Vector(StrikeVector.HighOverhead).Segment(0.30f, 1f)
            .HazardAlso(96, WholeDeck, 1.95f)
            .Step(152, f => MoroFloor.Of(f)?.Hang())
            .Mark(10, MoroCues.EverythingHigh).Mark(58, MoroCues.EverythingLow).Mark(96, MoroCues.EverythingArch).Mark(138, MoroCues.EverythingDown)
            .Gust(50, new Vector2(10f, 1f), 0.22f).Gust(84, new Vector2(9f, -3f), 0.22f).Gust(130, new Vector2(4f, -13f), 0.28f)
            .Fx(6, 6, FxKind.Glint).Fx(48, 56, FxKind.TrailBlade).Fx(82, 91, FxKind.TrailBlade).Fx(84, 84, FxKind.Dust).Fx(100, 100, FxKind.Glint).Fx(128, 139, FxKind.TrailBlade).Fx(138, 138, FxKind.Dust).Sword();

        /// <summary>The deck under the arch, from 1.05 to 2.85 m. It lies marked from the frame the lines go up, can be guarded, and does not come if he is knocked out of the blow. At his feet there is none.</summary>
        static readonly HazardDef WholeDeck = new()
        {
            id = EverythingOn + ".shock", telegraphFrames = 43, withMove = true, endsWithMove = true, strikeFrames = 7, size = new Vector2(1.8f, 0.5f),
            hit = new HitWindow { dmg = 6, level = HitLevel.Mid, kb = new Vector2(1.6f, 3.2f), stun = 26, hitstop = 9, shake = 0.45f, knockdown = true, heavy = true, postureMul = 1.3f },
            telegraphCue = MoroCues.DeckMark, strikeCue = MoroCues.DeckShock,
        };

        // ================================================================ the phase change
        /// <summary>What lies round him goes live as the hank falls (from 30 marked, on 58 live): 1.6 m to either side, low, and it pushes.</summary>
        static readonly HazardDef LooseCable = new()
        {
            id = UnwindShock, telegraphFrames = 28, withMove = true, endsWithMove = true, strikeFrames = 7, size = new Vector2(3.2f, 0.24f),
            hit = new HitWindow { dmg = 5, level = HitLevel.Low, kb = new Vector2(3.2f, 1.6f), stun = 24, hitstop = 8, shake = 0.30f, heavy = true, postureMul = 1.0f },
            telegraphCue = MoroCues.DeckMark, strikeCue = MoroCues.DeckShock,
        };

        /// <summary>
        /// He Unwinds (<see cref="PhaseDef.enterMove"/>): the copper of the great arm goes into the deck, the small hand over his shoulder into the hank, and he hauls it off his back turn after turn. What lies
        /// round him goes live once, his coat falls to the rope, and the second line gets up behind him. Nothing hurts him before that, and whoever comes in after it has the first blow of the phase.
        /// </summary>
        public static readonly MoveDef Entry = new MoveDef(HeUnwinds, "He Unwinds", 126)
            .Cast(14, Low(), 0.60f, 0.62f, 1.90f, 0.06f, 0.10f, 1.40f, Ease.InOutQuad)
            .Cast(30, Low().Chest(-22f), 0.58f, 0.60f, 1.90f, 0.06f, -0.16f, 1.44f)
            .Cast(44, Coil(), 0.52f, 0.70f, 1.90f, 0.06f, 0.04f, 1.72f, Ease.InOutQuad)
            .Cast(58, Tall(), 0.50f, 0.80f, 1.90f, 0.06f, 0.46f, 1.34f, Ease.OutExpo)
            .Cast(92, Tall().Chest(4f), 0.48f, 0.78f, 1.90f, 0.06f, 0.50f, 1.26f)
            .Home(126, Reared())
            .Invuln(0, 76).Armour(0, 126)
            .HazardAlso(30, LooseCable, 0f)
            .Mark(14, MoroCues.UnwindBite).Mark(30, MoroCues.UnwindHaul).Mark(46, MoroCues.UnwindBurst).Mark(64, MoroCues.UnwindCoat).Mark(78, MoroCues.LitAgain).Mark(104, MoroCues.UnwindReady)
            .Gust(46, new Vector2(3f, 8f), 0.40f).Fx(14, 14, FxKind.Dust).Fx(46, 46, FxKind.Dust).Fx(58, 58, FxKind.Dust).Sword();

        static Pose Planted() => P().Hip(-0.02f, -0.20f, 0f).Chest(-8f).Head(4f).Feet(0.40f, -0.42f);

        static void RegisterCircuit()
        {
            Art(Circuits(), 37, 10.0, 1.3f, 3.1f, 0.6f).weight = 1.6f;
            Art(Heights(), 19, 4.6, 1.0f, 2.9f, 0.5f);
            Art(Pair(), 27, 9.0, 0.8f, 3.4f, 0.5f).mayStart = MoroFloor.MayLay;
            Art(Hump(), 25, 5.0, 1.0f, 2.7f, 0.5f);
            Art(Swipe(), 27, 6.5, 0.8f, 2.4f, 0.5f);
            // Kage behind him, or just gone past him
            Art(Ways(), 20, 4.0, 0f, 2.5f, 0.8f, (self, kage) => self != null && kage != null && (kage.Pos.x - self.Pos.x) * self.facing < 0f).reactive = true;
            Art(Reel(), 28, 7.0, 2.4f, 4.4f, 0.55f);
            Art(Everything(), 47, 26, 1.4f, 3.4f, 1f, Failing).weight = 3f;
        }

        static void StringsOfCircuit(SubBossTier rung)
        {
            rung.Chain(ShortCircuit);           // nothing follows the signature or the ultimate
            rung.Chain(EverythingOn);
            rung.Chain(TwoCircuits, OverTheHump, ReelIn);
            rung.Chain(HighLow, OverTheHump, Backlash);
            rung.Chain(OverTheHump, HighLow, ShortCircuit);
            rung.Chain(Backlash, HighLow, Surge);
            rung.Chain(ReelIn, BetweenHands, Backlash);
            rung.Chain(BothWays, HighLow, Backlash);
            rung.Chain(Surge, ShortCircuit, TwoCircuits, HighLow);
        }
    }
}
