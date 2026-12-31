using UnityEngine;
using static Kage.BossAbility;
using static Kage.GonryuMoves;

namespace Kage
{
    /// <summary>
    /// "The Broken Gate": the change that opens it (<see cref="Entry"/>), and what he does with the bar in one hand. Every great swing ends with it on his far side, and he stands open until it is
    /// home again: 34 frames at the least, 48 after <see cref="NoGateLeft"/>, 70 after <see cref="TheGateFalls"/>.
    /// </summary>
    public static partial class GonryuAbilities
    {
        /// <summary>
        /// Battering Ram: the bar under his arm, end first, and he runs. Jump over the end or roll under it. In the wall it sticks, and he with it.
        /// </summary>
        static MoveDef Ram()
        {
            Pose Under(Pose p) => One(p, 0.26f, 0.90f, 2f, 0.44f, 0.94f).ShaftSlide(-0.42f);
            var m = new MoveDef(BatteringRam, "Battering Ram", 106)
                .Key(10, Under(Low()), Ease.OutQuad)
                .Key(30, Under(Low().Hip(-0.10f, -0.34f, 2f)))
                .Key(36, Under(Drive().Hip(0.18f, -0.22f, -15f)), Ease.OutQuad)
                .Key(64, Under(Drive().Hip(0.18f, -0.22f, -15f)))
                .Key(80, One(Planted(), 0.12f, 1.00f, 30f, 0.34f, 1.00f), Ease.InOutQuad)
                .Key(106, Open(), Ease.InOutQuad)
                .Move(32, 64, 8.4f).Move(65, 72, 2.4f).Move(73, 73, 0f)
                .Armour(20, 64)
                .Hit(34, 64, Bar, 9, HitLevel.Mid, new Vector2(4.4f, 1.2f), stun: 27, hitstop: 10, shake: 0.34f, knockdown: true, heavy: true, radius: 0.12f, postureMul: 1.6f)
                .Vector(StrikeVector.Thrust).Segment(0.45f, 1f)
                .Mark(10, GonryuCues.RamScrape)
                .Gust(34, new Vector2(10f, 0f), 0.40f).Fx(10, 10, FxKind.Dust).Fx(18, 18, FxKind.Glint).Fx(34, 34, FxKind.Dust).Fx(33, 65, FxKind.TrailBlade).Sword();
            m.wallStagger = 60;
            return m;
        }

        /// <summary>Split Post: the whole bar straight up over him on one arm, and down. It stays in the deck until he has pulled it out.</summary>
        static MoveDef Post() => new MoveDef(SplitPost, "Split Post", 94)
            .Key(12, One(Tall(), 0.02f, 1.68f, 98f, 0.36f, 1.06f), Ease.OutQuad)
            .Key(27, One(Tall().Hip(-0.06f, -0.03f, 7f), 0.00f, 1.72f, 104f, 0.36f, 1.06f))
            .Key(30, One(Drive(), 0.52f, 1.42f, 40f, -0.20f, 1.02f), Ease.InCubic)
            .Key(33, One(Sunk(), 0.64f, 0.86f, -4f, -0.26f, 0.92f), Ease.Linear)
            .Key(36, One(Sunk(), 0.58f, 0.62f, -13f, -0.28f, 0.90f), Ease.Linear)
            .Key(74, One(Sunk(), 0.54f, 0.58f, -13f, 0.20f, 0.72f))
            .Key(94, Open(), Ease.InOutQuad)
            .Travel(18, 29, 0.46f).Travel(78, 90, -0.12f)
            .Armour(12, 30)
            .Hit(30, 36, Bar, 10, HitLevel.Overhead, new Vector2(2.4f, 1.8f), stun: 29, hitstop: 12, shake: 0.42f, knockdown: true, heavy: true, radius: 0.10f, postureMul: 1.9f)
            .Vector(StrikeVector.HighOverhead)
            .Mark(37, GonryuCues.PostStuck).Mark(75, GonryuCues.PostFree)
            .Gust(30, new Vector2(4f, -12f), 0.22f).Fx(14, 14, FxKind.Glint).Fx(28, 37, FxKind.TrailBlade).Fx(36, 36, FxKind.Dust).Sword();

        /// <summary>Under the Floor: he turns his back, the bar goes down to the stones and round. A full jump clears it.</summary>
        static MoveDef Floor() => new MoveDef(UnderTheFloor, "Under the Floor", 80)
            .Key(10, One(Coil(), -0.22f, 0.96f, 184f, 0.36f, 1.04f), Ease.OutQuad)
            .Key(23, One(Low(), -0.26f, 0.72f, 192f, 0.34f, 0.92f))
            .Key(26, One(Sunk(), 0.58f, 0.56f, -10f, -0.26f, 0.92f), Ease.OutExpo)
            .Key(30, One(Sunk(), 0.64f, 0.54f, -11f, -0.28f, 0.90f))
            .Key(33, One(Sunk(), 0.50f, 0.52f, -12f, -0.28f, 0.90f), Ease.InCubic)
            .Key(46, One(Sunk(), 0.30f, 0.54f, -18f, -0.26f, 0.92f))
            .Key(80, Open(), Ease.InOutQuad)
            .Travel(14, 25, 0.30f).Travel(52, 66, -0.12f)
            .Hit(26, 33, Bar, 7, HitLevel.Low, new Vector2(1.6f, 2.2f), stun: 25, hitstop: 8, shake: 0.24f, knockdown: true, radius: 0.09f, postureMul: 1.2f)
            .Vector(StrikeVector.Low)
            .Gust(26, new Vector2(10f, -3f), 0.20f).Fx(24, 34, FxKind.TrailBlade).Fx(26, 26, FxKind.Dust).Sword();

        /// <summary>No Gate Left, his signature: round with the bar at arm's length, twice. The first turn is at a head, the second at a belt, and then he stands bowed over it.</summary>
        static MoveDef TwoTurns() => new MoveDef(NoGateLeft, "No Gate Left", 128)
            .Key(12, One(Coil(), -0.24f, 1.18f, 178f, 0.40f, 1.08f), Ease.OutQuad)
            .Key(25, One(Coil(), -0.28f, 1.18f, 180f, 0.38f, 1.08f))
            .Key(28, One(Level(), 0.60f, 1.07f, 1f, -0.24f, 1.02f), Ease.OutExpo)
            .Key(33, One(Level(), 0.66f, 1.055f, 0f, -0.28f, 1.00f))
            .Key(44, One(Coil(), -0.22f, 1.10f, 186f, 0.30f, 1.06f), Ease.InOutQuad)
            .Key(53, One(Coil(), -0.26f, 1.06f, 186f, 0.32f, 1.04f))
            .Key(56, One(Drive(), 0.62f, 0.94f, -2f, -0.26f, 0.98f), Ease.OutExpo)
            .Key(61, One(Drive(), 0.66f, 0.90f, -4f, -0.28f, 0.96f))
            .Key(72, One(Sunk(), 0.44f, 0.70f, -12f, -0.10f, 0.84f), Ease.OutQuad)
            .Key(108, One(Sunk().Hip(0.10f, -0.34f, -8f), 0.42f, 0.70f, -12f, 0.06f, 0.80f))
            .Key(128, Open(), Ease.InOutQuad)
            .Travel(14, 27, 0.46f).Travel(40, 55, 0.62f).Travel(110, 122, -0.10f)
            .Armour(16, 56)
            .Hit(28, 33, Bar, 7, HitLevel.High, new Vector2(0.9f, 0f), stun: 27, hitstop: 7, shake: 0.22f, radius: HeadBar)
            .Vector(StrikeVector.Mid)
            .Hit(56, 61, Bar, 8, HitLevel.Mid, new Vector2(3.6f, 1.6f), stun: 28, hitstop: 11, shake: 0.38f, knockdown: true, heavy: true, radius: 0.10f, postureMul: 1.5f)
            .Vector(StrikeVector.Mid)
            .Mark(6, GonryuCues.TurnHigh).Mark(36, GonryuCues.TurnMid)
            .Gust(28, new Vector2(11f, 0f), 0.22f).Gust(56, new Vector2(11f, -2f), 0.22f)
            .Fx(6, 6, FxKind.Glint).Fx(26, 34, FxKind.TrailBlade).Fx(28, 28, FxKind.Dust).Fx(54, 62, FxKind.TrailBlade).Fx(56, 56, FxKind.Dust).Sword();

        /// <summary>Down It Comes: he squats, leaps to within the bar's length of where Kage stood, and it lands before he does.</summary>
        static MoveDef Leap() => new MoveDef(DownItComes, "Down It Comes", 100)
            .Key(12, One(Low(), -0.24f, 0.90f, 196f, 0.36f, 0.96f), Ease.OutQuad)
            .Key(21, One(Low().Hip(-0.08f, -0.42f, 2f), -0.26f, 0.86f, 196f, 0.36f, 0.92f))
            .Key(28, One(P().Hip(0.02f, -0.02f, 6f).Chest(16f).Head(-8f).LegN(64f, -88f, 10f).LegF(24f, -74f, 10f), -0.06f, 1.66f, 122f, 0.34f, 1.20f), Ease.OutQuad)
            .Key(40, One(P().Hip(0.02f, -0.03f, 4f).Chest(14f).Head(-6f).LegN(58f, -76f, 10f).LegF(20f, -62f, 10f), -0.04f, 1.70f, 112f, 0.32f, 1.20f))
            .Key(44, One(Drive(), 0.52f, 1.36f, 30f, -0.18f, 1.02f), Ease.InCubic)
            .Key(47, One(Sunk(), 0.64f, 0.80f, -6f, -0.24f, 0.90f), Ease.Linear)
            .Key(50, One(Sunk(), 0.58f, 0.62f, -13f, -0.26f, 0.88f), Ease.Linear)
            .Key(76, One(Sunk(), 0.54f, 0.60f, -13f, 0.04f, 0.78f))
            .Key(100, Open(), Ease.InOutQuad)
            .Vault(22, 44, -2.1f, 1.35f, 0.5f, 0.4f).NoPush(22, 44)
            .Armour(8, 44)
            .Hit(44, 50, Bar, 9, HitLevel.Overhead, new Vector2(2.4f, 1.8f), stun: 29, hitstop: 12, shake: 0.44f, knockdown: true, heavy: true, radius: 0.10f, postureMul: 1.7f)
            .Vector(StrikeVector.HighOverhead)
            .Mark(22, GonryuCues.LeapLeave).Mark(45, GonryuCues.LeapLand)
            .Gust(44, new Vector2(4f, -12f), 0.22f).Fx(8, 8, FxKind.Glint).Fx(22, 22, FxKind.Dust).Fx(42, 51, FxKind.TrailBlade).Fx(46, 46, FxKind.Dust).Sword();

        /// <summary>The share of his health from which he lets the gate fall.</summary>
        public const float FallsAt = 0.36f;
        static bool Falling(Fighter self, Fighter kage) => self != null && self.health <= self.maxHealth * FallsAt;

        /// <summary>
        /// The Gate Falls, once he has little left to lose. Two wide turns, at the head and along the deck, each with its own mark, and then the bar goes up in both hands and the shadow of a gate
        /// lies across the road until it comes down there. The ground breaks under it once more. After it the bar is in the deck to the bands, and he can't get it out for longer than after
        /// anything else he does.
        /// </summary>
        static MoveDef GateFalls() => new MoveDef(TheGateFalls, "The Gate Falls", 240)
            .Key(14, One(Coil(), -0.24f, 1.18f, 178f, 0.40f, 1.08f), Ease.InOutQuad)
            .Key(45, One(Coil().Hip(-0.13f, -0.20f, 8f), -0.29f, 1.18f, 180f, 0.38f, 1.08f))
            .Key(48, One(Level(), 0.60f, 1.07f, 1f, -0.24f, 1.02f), Ease.OutExpo)
            .Key(54, One(Level(), 0.66f, 1.055f, 0f, -0.28f, 1.00f))
            .Key(66, One(Low(), -0.24f, 0.74f, 192f, 0.34f, 0.92f), Ease.InOutQuad)
            .Key(75, One(Low(), -0.27f, 0.72f, 192f, 0.34f, 0.92f))
            .Key(78, One(Sunk(), 0.58f, 0.56f, -10f, -0.26f, 0.92f), Ease.OutExpo)
            .Key(84, One(Sunk(), 0.62f, 0.54f, -11f, -0.28f, 0.90f))
            .Key(100, Two(Tall(), 0.04f, 1.66f, 98f), Ease.InOutQuad)
            .Key(121, Two(Tall().Hip(-0.06f, -0.02f, 8f).Chest(14f), 0.00f, 1.72f, 106f))
            .Key(124, Two(Drive(), 0.50f, 1.42f, 42f), Ease.InCubic)
            .Key(128, Two(Sunk(), 0.62f, 0.86f, -4f), Ease.Linear)
            .Key(132, Two(Sunk().Hip(0.12f, -0.44f, -12f).Chest(-36f), 0.54f, 0.56f, -14f), Ease.Linear)
            .Key(162, Two(Sunk().Hip(0.12f, -0.44f, -12f).Chest(-36f), 0.53f, 0.55f, -14f))
            .Key(180, Two(Sunk().Hip(0.02f, -0.34f, -2f).Chest(-18f), 0.46f, 0.62f, -14f), Ease.InOutQuad)
            .Key(212, Two(Sunk().Hip(0.06f, -0.38f, -6f).Chest(-26f), 0.50f, 0.58f, -14f))
            .Key(240, Open(), Ease.InOutQuad)
            .Travel(34, 47, 0.46f).Travel(64, 77, 0.40f).Travel(104, 122, 0.36f).Travel(218, 232, -0.12f)
            .Armour(10, 124)
            .Hit(48, 54, Bar, 6, HitLevel.High, new Vector2(1.2f, 0f), stun: 30, hitstop: 8, shake: 0.26f, radius: HeadBar)
            .Vector(StrikeVector.Mid)
            .Hit(78, 84, Bar, 6, HitLevel.Low, new Vector2(1.2f, 0f), stun: 30, hitstop: 8, shake: 0.26f, radius: 0.09f)
            .Vector(StrikeVector.Low)
            .Hit(124, 132, Bar, 10, HitLevel.Overhead, new Vector2(2.6f, 2.0f), stun: 32, hitstop: 14, shake: 0.55f, knockdown: true, heavy: true, radius: 0.11f, postureMul: 2.0f)
            .Vector(StrikeVector.HighOverhead)
            .HazardAlso(90, GateShockDef, 1.75f)
            .Mark(12, GonryuCues.GateHigh).Mark(56, GonryuCues.GateLow).Mark(90, GonryuCues.GateShadow).Mark(132, GonryuCues.GateDown).Mark(150, GonryuCues.GateStuck)
            .Gust(48, new Vector2(11f, 0f), 0.22f).Gust(78, new Vector2(9f, -3f), 0.22f).Gust(124, new Vector2(4f, -13f), 0.26f)
            .Fx(6, 6, FxKind.Glint).Fx(46, 55, FxKind.TrailBlade).Fx(48, 48, FxKind.Dust).Fx(76, 85, FxKind.TrailBlade).Fx(78, 78, FxKind.Dust)
            .Fx(94, 94, FxKind.Glint).Fx(122, 133, FxKind.TrailBlade).Fx(132, 132, FxKind.Dust).Fx(138, 138, FxKind.Dust).Sword();

        /// <summary>
        /// The road under the gate. It lies marked from the frame the bar goes up, it can be guarded, and it does not come when he is knocked out of the blow. Behind him nothing falls.
        /// </summary>
        static readonly HazardDef GateShockDef = new()
        {
            id = GateShock,
            telegraphFrames = 48, withMove = true, endsWithMove = true,
            strikeFrames = 7,
            size = new Vector2(2.3f, 0.5f),
            hit = new HitWindow
            {
                dmg = 7, level = HitLevel.Mid, kb = new Vector2(1.8f, 3.4f),
                stun = 26, hitstop = 9, shake = 0.45f, knockdown = true, heavy = true, postureMul = 1.4f,
            },
            telegraphCue = GonryuCues.GateMark, strikeCue = GonryuCues.GateStrike,
        };

        /// <summary>
        /// The boards come off (<see cref="PhaseDef.enterMove"/>): he stands the bar behind him, folds up behind his boards, and breathes out. They burst off him and come down one after another, the kosode
        /// falls to his belt, and the bar goes over his shoulders. Nothing hurts him before that, and it hurts nobody. What has fallen stays there (<see cref="GonryuBoards"/>).
        /// </summary>
        public static readonly MoveDef Entry = new MoveDef(TheBrokenGate, "The Broken Gate", 114)
            .Key(16, One(Planted(), -0.42f, 1.02f, 90f, 0.24f, 1.12f, 60f), Ease.InOutQuad)
            .Key(28, One(P().Hip(-0.02f, -0.26f, -4f).Chest(-28f).Head(16f).Feet(0.38f, -0.40f), -0.44f, 0.98f, 90f, 0.18f, 1.06f, 70f), Ease.InOutQuad)
            .Key(46, One(P().Hip(-0.02f, -0.28f, -4f).Chest(-31f).Head(18f).Feet(0.38f, -0.40f), -0.44f, 0.97f, 90f, 0.16f, 1.04f, 70f))
            .Key(52, One(Tall().Hip(-0.02f, -0.08f, 3f).Chest(12f).Head(-12f).Feet(0.42f, -0.40f), -0.48f, 1.06f, 90f, 0.50f, 1.46f), Ease.OutExpo)
            .Key(82, One(Tall().Hip(-0.02f, -0.09f, 3f).Chest(13f).Head(-12f).Feet(0.42f, -0.40f), -0.48f, 1.06f, 90f, 0.50f, 1.44f))
            .Key(100, One(Coil(), -0.24f, 1.36f, 142f, 0.36f, 1.10f), Ease.InOutQuad)
            .Key(114, Open(), Ease.InOutQuad)
            .Invuln(0, 84).Armour(0, 114)
            .Step(88, GonryuBoards.Lay)
            .Mark(16, GonryuCues.BrokenStand).Mark(24, GonryuCues.BrokenDraw).Mark(48, GonryuCues.BrokenBurst).Mark(68, GonryuCues.BrokenFall).Mark(100, GonryuCues.BrokenReady)
            .Gust(48, new Vector2(4f, 8f), 0.40f).Fx(16, 16, FxKind.Dust).Fx(48, 48, FxKind.Dust).Fx(64, 64, FxKind.Dust).Fx(70, 70, FxKind.Dust).Sword();

        static void RegisterBroken()
        {
            Art(Ram(), 32, 8.5, 2.2f, 6.5f, 0.55f);
            Art(Post(), 27, 6.0, 1.2f, 3.0f, 0.5f);
            Art(Floor(), 23, 4.6, 0.8f, 3.0f, 0.5f);
            Art(TwoTurns(), 25, 9.0, 0.8f, 3.2f, 0.6f).weight = 1.6f;
            Art(Leap(), 22, 8.0, 2.2f, 5.0f, 0.5f);
            Art(GateFalls(), 45, 50, 1.2f, 3.4f, 1f, Falling).weight = 3f;
        }

        static void StringsBroken(SubBossTier rung)
        {
            rung.Chain(NoGateLeft);             // nothing follows the signature or the ultimate: the opening is the point
            rung.Chain(TheGateFalls);
            rung.Chain(SplitPost, UnderTheFloor, GetOut);
            rung.Chain(UnderTheFloor, SplitPost, BatteringRam);
            rung.Chain(BatteringRam, SplitPost, NoGateLeft);
            rung.Chain(DownItComes, UnderTheFloor, NoGateLeft);
            rung.Chain(GetOut, BatteringRam, DownItComes, NoGateLeft);
        }
    }
}
