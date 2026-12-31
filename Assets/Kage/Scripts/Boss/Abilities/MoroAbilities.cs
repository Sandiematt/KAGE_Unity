using UnityEngine;
using static Kage.BossAbility;
using static Kage.MoroMoves;

namespace Kage
{
    /// <summary>
    /// Moro keeps the pipes that feed the Echo System, and Kage is a fault in the line. The move sheet, with every blow in metres, is docs/act3-sprite-moves/moro.md. His two phases share no attack.
    /// <list type="bullet">
    /// <item><b>Live Line</b> (this file): one line at a time from 2 to 3 m. He charges a stretch of the deck (<see cref="MoroFloor"/>) and waits for Kage to run out of ground. Whoever puts that stretch
    /// between them makes him strike it, and then he hangs in his own current (<see cref="Grounded"/>).</item>
    /// <item><b>Short Circuit</b> (MoroAbilities.Circuit.cs): both lines at once, a copper before Kage and one behind him, and the current between them.</item>
    /// </list>
    /// Close up: MoroInside.cs. Frames are the move's own: he plays them 1.02 times as fast in his first phase and 1.15 in his second (<see cref="ActThreeSubBossLadder.Moro"/>).
    /// </summary>
    public static partial class MoroAbilities
    {
        // ---------------------------------------------------------------- ids. Clips, cues and sounds go by them.
        /// <summary>His normal moves (<see cref="MoroMoves"/>).</summary>
        public const string Tap = "moro.tap", TripWire = "moro.tripWire", CallItIn = "moro.callItIn", Crossover = "moro.crossover", OverheadLine = "moro.overheadLine";
        public const string LayTheLine = "moro.layTheLine", LongSpan = "moro.longSpan", SlackWire = "moro.slackWire", TakeUpSlack = "moro.slack", Haul = "moro.slack.haul", DeadWeight = "moro.deadWeight";
        /// <summary>Chest to chest (<see cref="MoroInside"/>), and the shove of each phase (<see cref="PushAway"/>).</summary>
        public const string PipeElbow = "moro.pipeElbow", Porcelain = "moro.porcelain", OpenValve = "moro.openValve", StandClear = "moro.standClear",
            BetweenHands = "moro.betweenHands", Breaker = "moro.breaker", Surge = "moro.surge";
        public const string ShortCircuit = "moro.shortCircuit", HighLow = "moro.highLow", TwoCircuits = "moro.twoCircuits", OverTheHump = "moro.overTheHump", Backlash = "moro.backlash",
            BothWays = "moro.bothWays", ReelIn = "moro.reelIn", EverythingOn = "moro.everythingOn";
        /// <summary>The phase change, the current that comes home, and what bites on the deck.</summary>
        public const string HeUnwinds = "moro.unwinds", GroundedId = "moro.grounded", GroundedOpen = "moro.grounded.circuit", LiveDeck = "moro.liveDeck", UnwindShock = "moro.unwinds.shock";

        /// <summary>The stance of the second phase (<see cref="PhaseDef.stance"/>): the hank off his back, the second line over him.</summary>
        public const string Circuit = "circuit";

        /// <summary>What he may do in "Live Line", and in "Short Circuit".</summary>
        public static readonly string[] LineKit = { LayTheLine, LongSpan, SlackWire, TakeUpSlack, DeadWeight, PipeElbow, Porcelain, OpenValve, StandClear };
        public static readonly string[] CircuitKit = { ShortCircuit, HighLow, TwoCircuits, OverTheHump, Backlash, BothWays, ReelIn, BetweenHands, Breaker, Surge, EverythingOn };

        /// <summary>The radius of a line that is ducked, metres: it flies at 1.62 m of the street, so its lower edge clears a Kage who crouches and it still meets the head of one who stands.</summary>
        internal const float HeadLine = 0.055f;

        internal static readonly HitPoint[] GreatFist = { HitPoint.FistF }, GreatArm = { HitPoint.FistF, HitPoint.Hilt }, SmallFist = { HitPoint.Fist }, Clog = { HitPoint.FootN, HitPoint.ShinN },
            Shin = { HitPoint.FootN, HitPoint.ShinN, HitPoint.KneeN }, Knee = { HitPoint.KneeN }, Valve = { HitPoint.FistF, HitPoint.Ring }, AllRound = { HitPoint.Fist, HitPoint.FistF, HitPoint.Ring };

        /// <summary>One of his arts: its beats, and when he may want it.</summary>
        static AbilityDef Art(MoveDef move, int release, double cd, float near, float far, float chance, System.Func<Fighter, Fighter, bool> when = null) =>
            Reg(GonryuCues.Beats(move, release).id, move, cd, near, far, chance, when);

        /// <summary>Kage has started two quick blows at him within a second and is in front of him.</summary>
        internal static bool Pressed(Fighter self, Fighter kage) =>
            self != null && kage != null && kage.LightAttacksWithin(60) >= 2 && (kage.Pos.x - self.Pos.x) * self.facing > 0f;

        // ================================================================ Live Line
        /// <summary>
        /// Lay the Line: down on the back leg, and the line goes out along the deck. Where its end lay the deck is charged. The mark is there from the first frames, so the stretch is known before the
        /// blow that lays it.
        /// </summary>
        static MoveDef Lay() => new MoveDef(LayTheLine, "Lay the Line", 78)
            .Cast(9, Low(), -0.20f, 0.70f, -2.40f, 0.12f, 0.40f, 1.06f, Ease.OutQuad)
            .Cast(23, Low(), -0.25f, 0.66f, -3.00f, 0.12f, 0.40f, 1.08f)
            .Cast(26, Sunk(), 0.66f, 0.40f, 2.80f, 0.14f, -0.24f, 0.86f, Ease.OutExpo)
            .Cast(31, Sunk(), 0.70f, 0.38f, 2.92f, 0.13f, -0.26f, 0.84f)
            .Cast(48, Sunk(), 0.62f, 0.38f, 2.90f, 0.10f, -0.20f, 0.86f)
            .Home(78, Slack())
            .Travel(14, 25, 0.12f).Travel(54, 68, -0.10f)
            .Hit(26, 31, Line, 5, HitLevel.Low, new Vector2(1.6f, 0.4f), stun: 23, hitstop: 6, shake: 0.18f, radius: 0.08f, postureMul: 1.1f)
            .Vector(StrikeVector.Low).Segment(0.25f, 1f)
            .Lays(4, 31, 1.45f, 2.95f)
            .Gust(26, new Vector2(9f, -3f), 0.20f).Fx(6, 6, FxKind.Glint).Fx(24, 32, FxKind.TrailBlade).Fx(26, 26, FxKind.Dust).Sword();

        /// <summary>
        /// Long Span, his signature: the line goes out behind him, his whole back bends the wrong way, and it stands over him in one arch before it comes down as long as it is. Nobody nearer than his
        /// arm is met by it, and he lies over it until it is home.
        /// </summary>
        static MoveDef Span() => new MoveDef(LongSpan, "Long Span", 112)
            .Cast(12, Coil(), -0.24f, 0.86f, -2.80f, 0.16f, 0.36f, 1.12f, Ease.InOutQuad)
            .Cast(22, Coil(), -0.28f, 0.90f, -3.20f, 0.20f, 0.36f, 1.12f)
            .Cast(34, Tall().Chest(18f), -0.16f, 1.56f, -3.10f, 1.60f, 0.20f, 1.50f, Ease.InOutQuad)
            .Cast(41, Tall().Chest(20f), -0.14f, 1.62f, -2.90f, 2.20f, 0.20f, 1.54f)
            .Cast(44, Level(), 0.60f, 1.16f, 2.60f, 1.30f, 0.30f, 1.00f, Ease.InCubic)
            .Cast(47, Drive(), 0.70f, 0.84f, 2.88f, 0.40f, 0.10f, 0.92f, Ease.Linear)
            .Cast(50, Sunk(), 0.68f, 0.52f, 2.93f, 0.14f, 0.04f, 0.84f, Ease.Linear)
            .Cast(82, Sunk(), 0.62f, 0.48f, 2.90f, 0.10f, 0.02f, 0.84f)
            .Home(112, Slack())
            .Travel(30, 43, 0.18f).Travel(88, 102, -0.16f)
            .Armour(26, 44)
            .Hit(44, 50, Line, 10, HitLevel.Overhead, new Vector2(2.8f, 0.4f), stun: 29, hitstop: 11, shake: 0.40f, heavy: true, radius: 0.09f, postureMul: 1.8f)
            .Vector(StrikeVector.HighOverhead).Segment(0.35f, 1f)
            .Grounds(1.2f, 2.95f)
            .Mark(12, MoroCues.SpanOut).Mark(34, MoroCues.SpanArch).Mark(50, MoroCues.SpanDown)
            .Gust(44, new Vector2(5f, -12f), 0.24f).Fx(14, 14, FxKind.Glint).Fx(42, 51, FxKind.TrailBlade).Fx(48, 48, FxKind.Dust).Sword();

        /// <summary>Slack Wire: the arm goes up beside the lantern and the line comes round level at a head. Whoever ducks is under it.</summary>
        static MoveDef Wire() => new MoveDef(SlackWire, "Slack Wire", 62)
            .Cast(10, Coil(), -0.10f, 1.44f, -0.70f, 1.10f, 0.40f, 1.08f, Ease.OutQuad)
            .Cast(21, Coil(), -0.14f, 1.46f, -0.90f, 1.20f, 0.40f, 1.08f)
            .Cast(24, Level(), 0.58f, 1.13f, 2.60f, 1.54f, -0.16f, 1.00f, Ease.OutExpo)
            .Cast(29, Level(), 0.62f, 1.125f, 2.70f, 1.54f, -0.18f, 1.00f)
            .Cast(40, Level(), 0.42f, 0.98f, 1.90f, 0.60f, -0.12f, 1.00f)
            .Home(62, Slack())
            .Travel(14, 23, 0.12f).Travel(42, 54, -0.10f)
            .Hit(24, 29, Line, 6, HitLevel.High, new Vector2(2.4f, 0.2f), stun: 24, hitstop: 7, shake: 0.18f, radius: HeadLine)
            .Vector(StrikeVector.Mid).Segment(0.20f, 1f)
            .Gust(24, new Vector2(10f, 1f), 0.18f).Fx(6, 6, FxKind.Glint).Fx(22, 30, FxKind.TrailBlade).Sword();

        /// <summary>Take Up the Slack: he throws it past Kage's feet and it comes back. Whoever it caught comes with it, over whatever lies between them.</summary>
        static MoveDef Slacken()
        {
            var m = new MoveDef(TakeUpSlack, "Take Up the Slack", 76)
                .Cast(12, Coil(), -0.22f, 0.92f, 0.10f, 0.40f, 0.36f, 1.06f, Ease.OutQuad)
                .Cast(24, Coil(), -0.26f, 0.90f, 0.00f, 0.36f, 0.36f, 1.06f)
                .Cast(28, Drive(), 0.68f, 0.62f, 2.80f, 0.24f, 0.30f, 0.84f, Ease.OutExpo)
                .Cast(33, Drive(), 0.70f, 0.58f, 2.90f, 0.20f, 0.34f, 0.80f)
                .Cast(48, Sunk(), 0.40f, 0.56f, 1.60f, 0.10f, 0.34f, 0.70f, Ease.InOutQuad)
                .Home(76, Slack())
                .Travel(18, 27, 0.12f).Travel(50, 64, -0.12f)
                .Hit(28, 33, Line, 3, HitLevel.Low, Vector2.zero, stun: 44, hitstop: 6, shake: 0.16f, radius: 0.09f)
                .Vector(StrikeVector.Low).Segment(0.35f, 1f)
                .Grounds(1.2f, 2.9f)
                .Gust(28, new Vector2(8f, -3f), 0.18f).Fx(8, 8, FxKind.Glint).Fx(26, 34, FxKind.TrailBlade).Fx(28, 28, FxKind.Dust).Sword();
            m.onContact = GonryuCues.Beats(new MoveDef(Haul, "Take Up the Slack", 54)
                .Cast(4, Drive(), 0.66f, 0.56f, 2.50f, 0.20f, 0.52f, 0.62f)
                .Cast(20, Coil().Hip(-0.16f, -0.28f, 10f).Chest(14f), 0.02f, 0.92f, 1.20f, 0.20f, 0.16f, 0.86f, Ease.InOutQuad)
                .Cast(32, Coil().Hip(-0.16f, -0.28f, 10f).Chest(14f), -0.06f, 0.94f, 1.00f, 0.20f, 0.10f, 0.86f)
                .Home(54, Slack())
                .Pull(3, 20, 5.4f).Mark(3, MoroCues.HaulOn).Fx(4, 4, FxKind.Dust).Sword(), 3);
            m.contactRequiresHit = true;
            return m;
        }

        /// <summary>Dead Weight: the great fist over the lantern, and down. It lies on the stones for a while.</summary>
        static MoveDef Weight() => new MoveDef(DeadWeight, "Dead Weight", 84)
            .Hold(14, Hands(Tall(), -0.04f, 1.66f, 120f, 0.36f, 1.12f))
            .Hold(31, Hands(Tall().Chest(14f), -0.10f, 1.70f, 126f, 0.36f, 1.12f))
            .Hold(34, Hands(Drive(), 0.78f, 1.10f, 0f, -0.10f, 1.00f), Ease.InCubic)
            .Hold(37, Hands(Sunk(), 0.86f, 0.56f, -40f, -0.16f, 0.88f), Ease.Linear)
            .Hold(40, Hands(Sunk().Hip(0.16f, -0.44f, -14f), 0.84f, 0.18f, -30f, -0.18f, 0.84f), Ease.Linear)
            .Hold(66, Hands(Sunk().Hip(0.16f, -0.44f, -14f), 0.82f, 0.17f, -30f, -0.14f, 0.84f))
            .Home(84, Slack())
            .Travel(20, 33, 0.30f).Travel(68, 80, -0.18f)
            .Armour(14, 34)
            .Hit(34, 40, GreatArm, 9, HitLevel.Overhead, new Vector2(2.4f, 1.6f), stun: 28, hitstop: 11, shake: 0.40f, knockdown: true, heavy: true, radius: 0.17f, postureMul: 1.7f)
            .Vector(StrikeVector.HighOverhead)
            .Grounds(0.8f, 1.7f)
            .Gust(34, new Vector2(3f, -12f), 0.20f).Fx(10, 10, FxKind.Glint).Fx(32, 41, FxKind.TrailBlade).Fx(39, 39, FxKind.Dust).Sword();

        // ================================================================ his weakness
        /// <summary>
        /// The current has gone home through him. It throws him up straight for the only time in the fight, then he hangs there with the lantern out. He strikes at nothing and nothing covers him.
        /// The second is the same with the hank off his back, and he comes out of it with both lines up: a move of its own, because a clip shows a move in one stance only.
        /// </summary>
        public static readonly MoveDef Grounded = Hangs(GroundedId, Slack()), GroundedInCircuit = Hangs(GroundedOpen, Reared());

        static MoveDef Hangs(string id, Pose after) => new MoveDef(id, "Grounded", 120)
            .Cast(3, Tall().Chest(16f).Head(-16f), 0.60f, 1.00f, 2.90f, 0.20f, 0.22f, 1.60f, Ease.OutExpo)
            .Cast(38, Tall().Chest(18f).Head(-18f), 0.62f, 1.02f, 2.90f, 0.20f, 0.20f, 1.64f)
            .Cast(56, Low().Chest(-34f).Head(26f), 0.44f, 0.36f, 2.60f, 0.10f, 0.30f, 0.50f, Ease.InOutQuad)
            .Cast(100, Low().Chest(-36f).Head(28f), 0.42f, 0.34f, 2.50f, 0.10f, 0.30f, 0.46f)
            .Home(120, after)
            .SelfPosture(2, 0.22f)
            .Mark(1, MoroCues.Struck).Mark(48, MoroCues.Dark).Mark(104, MoroCues.LitAgain)
            .Gust(1, new Vector2(1f, 9f), 0.30f).Fx(2, 2, FxKind.Dust).Sword();

        // ================================================================ his kit
        /// <summary>Registers everything he has beside his normal moves, and the strings his rung plays (<see cref="ActThreeSubBossLadder.Moro"/>): each phase only among its own.</summary>
        public static void Register()
        {
            MoroCues.Register();

            // Live Line
            var lay = Art(Lay(), 23, 7.0, 1.2f, 4.2f, 0.6f);
            lay.mayStart = MoroFloor.MayLay;
            lay.weight = 1.6f;
            Art(Span(), 41, 9.0, 1.4f, 3.1f, 0.5f).weight = 1.3f;
            Art(Wire(), 21, 4.4, 1.0f, 2.8f, 0.5f);
            Art(Slacken(), 24, 7.5, 1.7f, 3.0f, 0.45f);
            Art(Weight(), 31, 6.0, 0.6f, 1.7f, 0.5f);

            RegisterCircuit();
            MoroInside.Register();

            var rung = ActThreeSubBossLadder.Moro;
            rung.Chain(LongSpan);           // nothing follows it: he lies over it, and that is the opening
            rung.Chain(LayTheLine, SlackWire, LongSpan);
            rung.Chain(SlackWire, TakeUpSlack, LayTheLine);
            rung.Chain(TakeUpSlack, DeadWeight, SlackWire);
            rung.Chain(StandClear, LongSpan, LayTheLine);
            StringsOfCircuit(rung);
            MoroInside.Strings(rung);
        }
    }
}
