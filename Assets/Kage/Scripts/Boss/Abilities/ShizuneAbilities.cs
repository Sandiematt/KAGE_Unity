using UnityEngine;
using static Kage.BossAbility;
using static Kage.ShizuneMoves;

namespace Kage
{
    /// <summary>
    /// Shizune taught where the brothers learned. The move sheet, with every blow in metres, is docs/act3-sprite-moves/shizune.md. Her two phases share no attack.
    /// <list type="bullet">
    /// <item><b>The Lesson</b> (this file): she waits, one blow at a time, each with an answer of its own. A string she has been shown too often she meets on its first blow
    /// (<see cref="Correction"/>, <see cref="ShizuneMemory"/>).</item>
    /// <item><b>The Examination</b> (ShizuneAbilities.Exam.cs): she leads, in strings with one beat that breaks the rhythm.</item>
    /// </list>
    /// Close up: ShizuneInside.cs. The ultimate: ShizuneExamination.cs. Frames are the move's own: she plays them 1.06 times as fast in her first phase and 1.18 in her second
    /// (<see cref="ActThreeSubBossLadder.Shizune"/>), so the first blow of each comes on frame 18 or later.
    /// </summary>
    public static partial class ShizuneAbilities
    {
        // ---------------------------------------------------------------- ids. Clips, cues and sounds go by them.
        /// <summary>Her normal moves (<see cref="ShizuneMoves"/>).</summary>
        public const string Measure = "shizune.measure", Hem = "shizune.hem", EyesUp = "shizune.eyesUp", CrossOut = "shizune.crossOut", Underline = "shizune.underline", Skyward = "shizune.skyward";
        public const string RuledLine = "shizune.ruledLine", FallingLeaf = "shizune.fallingLeaf", OnceMore = "shizune.onceMore", TurnThePage = "shizune.turnThePage",
            WholeCircle = "shizune.wholeCircle", Correction = "shizune.correction", CorrectionAnswer = "shizune.correction.answer", Noted = "shizune.noted";
        /// <summary>Chest to chest (<see cref="ShizuneInside"/>), and the shove of each phase (<see cref="PushAway"/>).</summary>
        public const string Footnote = "shizune.footnote", Sleeve = "shizune.sleeve", YourDistance = "shizune.yourDistance", Margin = "shizune.margin", DogEar = "shizune.dogEar", Dismissed = "shizune.dismissed";
        public const string UnbrokenLine = "shizune.unbrokenLine", OpeningQuestion = "shizune.openingQuestion", RunningHand = "shizune.runningHand", TwoLeaves = "shizune.twoLeaves",
            OverTheClass = "shizune.overTheClass", FullStop = "shizune.fullStop", FullStopRing = "shizune.fullStop.ring";
        /// <summary>The ultimate (<see cref="ShizuneExamination"/>): its entry, its questions, its close, and what happens when all of them were answered.</summary>
        public const string LastExamination = "shizune.lastExamination", QuestionHigh = "shizune.question.high", QuestionLow = "shizune.question.low", QuestionFall = "shizune.question.fall",
            ExaminationClose = "shizune.lastExamination.close", ExaminationPassed = "shizune.passed";
        /// <summary>The phase change.</summary>
        public const string TheBow = "shizune.bow", BowRing = "shizune.bow.ring";

        /// <summary>The stance of the second phase (<see cref="PhaseDef.stance"/>): the coat undone, the naginata over her head.</summary>
        public const string ExamStance = "exam";

        /// <summary>What she may do in "The Lesson", and in "The Examination".</summary>
        public static readonly string[] LessonKit = { RuledLine, FallingLeaf, OnceMore, TurnThePage, WholeCircle, Correction, Noted, Footnote, Sleeve, YourDistance };
        public static readonly string[] ExamKit = { UnbrokenLine, OpeningQuestion, RunningHand, TwoLeaves, OverTheClass, FullStop, Margin, DogEar, Dismissed, LastExamination };

        /// <summary>One of her arts: its beats, and when she may want it.</summary>
        static AbilityDef Art(MoveDef move, int release, double cd, float near, float far, float chance, System.Func<Fighter, Fighter, bool> when = null) =>
            Reg(GonryuCues.Beats(move, release).id, move, cd, near, far, chance, when);

        // ================================================================ The Lesson
        /// <summary>Ruled Line: level at the height of a head, drawn as along a rule. Whoever ducks is under it.</summary>
        static MoveDef Ruled() => new MoveDef(RuledLine, "Ruled Line", 62)
            .Key(10, One(Coil(), -0.20f, 1.24f, 178f, 0.26f, 1.06f), Ease.OutQuad)
            .Key(19, One(Coil(), -0.24f, HeadLine, 180f, 0.24f, 1.04f))
            .Key(22, One(Level(), 0.54f, HeadLine, 0f, -0.20f, 1.00f), Ease.OutExpo)
            .Key(27, One(Level(), 0.60f, HeadLine, 0f, -0.22f, 0.99f))
            .Key(36, One(Level(), 0.28f, 1.20f, -14f, -0.20f, 1.00f), Ease.OutQuad)
            .Key(62, Lesson(), Ease.InOutQuad)
            .Travel(13, 21, 0.18f).Travel(40, 52, -0.12f)
            .Hit(22, 27, Edge, 6, HitLevel.High, new Vector2(2.4f, 0.2f), stun: 22, hitstop: 7, shake: 0.16f, radius: HeadRadius)
            .Vector(StrikeVector.Mid).Segment(Cuts, 1f)
            .Gust(22, new Vector2(10f, 1f), 0.18f).Fx(20, 28, FxKind.TrailBlade).Sword();

        /// <summary>Falling Leaf: the whole naginata straight up on one arm, waiting there, and down. The blade stays in the deck. Nearer than its edge nothing falls.</summary>
        static MoveDef Leaf() => new MoveDef(FallingLeaf, "Falling Leaf", 74)
            .Key(12, One(Tall(), 0.10f, 1.72f, 92f, -0.17f, 1.00f), Ease.OutQuad)
            .Key(24, One(Tall(), 0.07f, 1.76f, 96f, -0.17f, 1.00f))
            .Key(27, One(Level(), 0.44f, 1.42f, 36f, -0.20f, 0.99f), Ease.InCubic)
            .Key(30, One(Drive(), 0.58f, 0.94f, -4f, -0.22f, 0.96f), Ease.Linear)
            .Key(33, One(Sunk(), 0.54f, 0.68f, -17f, -0.24f, 0.92f), Ease.Linear)
            .Key(50, One(Sunk(), 0.50f, 0.66f, -17f, -0.20f, 0.92f))
            .Key(74, Lesson(), Ease.InOutQuad)
            .Travel(16, 26, 0.24f).Travel(54, 66, -0.12f)
            .Hit(27, 33, Edge, 8, HitLevel.Overhead, new Vector2(2.2f, 0.8f), stun: 26, hitstop: 9, shake: 0.26f, heavy: true, radius: 0.085f, postureMul: 1.5f)
            .Vector(StrikeVector.HighOverhead).Segment(Cuts, 1f)
            .Mark(34, ShizuneCues.LeafStuck).Mark(51, ShizuneCues.LeafFree)
            .Gust(27, new Vector2(4f, -11f), 0.20f).Fx(12, 12, FxKind.Glint).Fx(25, 34, FxKind.TrailBlade).Fx(33, 33, FxKind.Dust).Sword();

        /// <summary>Once More: Measure, and before it is home again the same thrust at his shins.</summary>
        static MoveDef Again() => new MoveDef(OnceMore, "Once More", 84)
            .Key(9, One(Coil(), -0.10f, 0.98f, 2f, -0.20f, 1.00f, -0.24f), Ease.OutQuad)
            .Key(17, One(Coil(), -0.14f, 0.98f, 1f, -0.20f, 1.00f, -0.28f))
            .Key(20, One(Drive(), 0.52f, 0.98f, 0f, -0.22f, 0.98f), Ease.OutExpo)
            .Key(24, One(Drive(), 0.56f, 0.98f, 0f, -0.22f, 0.98f))
            .Key(36, One(Low(), 0.02f, 0.86f, -8f, -0.20f, 0.92f, -0.22f), Ease.InOutQuad)
            .Key(42, One(Low(), -0.01f, 0.86f, -8f, -0.20f, 0.92f, -0.24f))
            .Key(45, One(Sunk(), 0.54f, 0.66f, -15f, -0.24f, 0.90f), Ease.OutExpo)
            .Key(50, One(Sunk(), 0.58f, 0.65f, -15f, -0.24f, 0.90f))
            .Key(60, One(Sunk(), 0.44f, 0.68f, -14f, -0.22f, 0.92f))
            .Key(84, Lesson(), Ease.InOutQuad)
            .Travel(12, 19, 0.18f).Travel(36, 44, 0.24f).Travel(64, 76, -0.14f)
            .Hit(20, 24, Edge, 4, HitLevel.Mid, new Vector2(1.4f, 0f), stun: 18, hitstop: 5, shake: 0.11f, radius: 0.075f)
            .Vector(StrikeVector.Thrust).Segment(Cuts, 1f)
            .Hit(45, 50, Edge, 5, HitLevel.Low, new Vector2(2.6f, 0.3f), stun: 22, hitstop: 7, shake: 0.17f, heavy: true, radius: 0.085f)
            .Vector(StrikeVector.Thrust).Segment(Cuts, 1f)
            .Gust(20, new Vector2(8f, 0f), 0.14f).Gust(45, new Vector2(8f, -2f), 0.16f)
            .Fx(8, 8, FxKind.Glint).Fx(19, 25, FxKind.TrailBlade).Fx(32, 32, FxKind.Glint).Fx(44, 51, FxKind.TrailBlade).Fx(45, 45, FxKind.Dust).Sword();

        /// <summary>Turn the Page: a step back, the coat shutting before her, and the cut comes out from behind it at whoever followed.</summary>
        static MoveDef Page() => new MoveDef(TurnThePage, "Turn the Page", 68)
            .Key(8, One(Coil().Hip(-0.12f, -0.10f, 6f), -0.06f, 1.06f, 150f, 0.22f, 1.10f), Ease.OutQuad)
            .Key(20, One(Coil().Hip(-0.13f, -0.14f, 6f), -0.20f, 1.00f, 176f, 0.24f, 1.08f))
            .Key(23, One(Drive(), 0.54f, 0.92f, 0f, -0.20f, 0.98f), Ease.OutExpo)
            .Key(28, One(Drive(), 0.58f, 0.90f, -1f, -0.22f, 0.97f))
            .Key(38, One(Drive(), 0.32f, 0.92f, -14f, -0.22f, 0.98f), Ease.OutQuad)
            .Key(68, Lesson(), Ease.InOutQuad)
            .Travel(3, 14, -0.80f).Travel(19, 23, 0.16f)
            .Hit(23, 28, Edge, 6, HitLevel.Mid, new Vector2(2.8f, 0.3f), stun: 23, hitstop: 7, shake: 0.18f, heavy: true, radius: 0.085f)
            .Vector(StrikeVector.Mid).Segment(Cuts, 1f)
            .Mark(4, ShizuneCues.PageTurn)
            .Gust(4, new Vector2(-6f, 1f), 0.20f).Gust(23, new Vector2(10f, 0f), 0.18f).Fx(16, 16, FxKind.Glint).Fx(21, 29, FxKind.TrailBlade).Sword();

        /// <summary>
        /// The Whole Circle, her signature: her feet come together, the haft runs out until she has it by its foot alone, and she draws one ring round herself at the height of a head.
        /// Duck, or be inside it: the haft hurts nobody.
        /// </summary>
        static MoveDef Circle() => new MoveDef(WholeCircle, "The Whole Circle", 106)
            .Key(14, One(Tall().Hip(0f, 0f, 1f), 0.10f, 1.22f, 178f, -0.12f, 1.02f), Ease.InOutQuad)
            .Key(36, One(Tall().Hip(-0.02f, -0.02f, 3f), -0.22f, HeadLine, 180f, 0.20f, 1.04f, 0.20f), Ease.InOutQuad)
            .Key(43, One(Coil(), -0.26f, HeadLine, 180f, 0.22f, 1.04f, 0.30f))
            .Key(46, One(Level(), 0.50f, HeadLine, 0f, -0.24f, 1.02f, 0.28f), Ease.OutExpo)
            .Key(54, One(Level(), 0.58f, HeadLine, 0f, -0.28f, 1.02f, 0.28f))
            .Key(70, One(Coil(), -0.10f, 1.06f, -30f, -0.22f, 1.00f, 0.10f), Ease.OutQuad)
            .Key(88, One(Coil(), -0.08f, 1.02f, -34f, -0.20f, 0.98f, 0f))
            .Key(106, Lesson(), Ease.InOutQuad)
            .Travel(30, 44, 0.30f).Travel(90, 102, -0.12f)
            .Armour(30, 46)
            .Hit(46, 54, Edge, 10, HitLevel.High, new Vector2(3.4f, 2.0f), stun: 29, hitstop: 11, shake: 0.34f, knockdown: true, heavy: true, radius: HeadRadius, postureMul: 1.6f)
            .Vector(StrikeVector.Mid).Segment(Cuts, 1f)
            .Mark(14, ShizuneCues.CircleSet).Mark(46, ShizuneCues.CircleRing)
            .Gust(44, new Vector2(12f, 1f), 0.30f).Fx(16, 16, FxKind.Glint).Fx(43, 56, FxKind.TrailBlade).Fx(46, 46, FxKind.Dust).Sword();

        /// <summary>
        /// The Correction: the point goes down before her and the foot of the haft up behind her head. What he throws from the front runs off it, and the answer comes up out of the deck.
        /// Left unstruck she has shut a door on nobody, and has to open it again.
        /// </summary>
        static MoveDef Door()
        {
            Pose Shut() => Two(P().Hip(-0.02f, -0.05f, 2f).Chest(2f).Head(1f).Feet(0.26f, -0.24f), 0.24f, 1.44f, -64f, -0.16f, 0.46f);
            var m = new MoveDef(Correction, "The Correction", 62)
                .Key(3, Shut(), Ease.OutExpo)
                .Key(34, Shut())
                .Key(62, Lesson(), Ease.InOutQuad)
                .Mark(1, Correction + GonryuCues.Windup).Mark(3, ShizuneCues.DoorShut).Mark(35, ShizuneCues.DoorOpen)
                .Fx(2, 2, FxKind.Glint).Sword();
            m.counterFrom = 3;
            m.counterTo = 34;
            m.counterFrontOnly = true;
            m.counterAnswer = GonryuCues.Beats(Corrected(), 33);
            return m;
        }

        /// <summary>
        /// One cut from the deck to over his head, in one hand. It has a tell of its own, so his guard is back before it lands: he reels for 28 frames at the shut door. The haft strikes too, because at the door
        /// he stands nearer than the blade.
        /// </summary>
        static MoveDef Corrected() => new MoveDef(CorrectionAnswer, "Corrected", 84)
            .Key(7, One(Low(), 0.10f, 0.84f, -26f, -0.12f, 0.98f), Ease.OutQuad)
            .Key(33, One(Low(), 0.06f, 0.80f, -28f, -0.14f, 0.98f))
            .Key(36, One(Drive().Chest(-10f), 0.44f, 0.90f, 4f, -0.17f, 0.99f), Ease.OutExpo)
            .Key(39, One(Drive().Chest(-4f), 0.46f, 1.24f, 34f, -0.17f, 1.00f), Ease.Linear)
            .Key(42, One(Tall().Hip(0.05f, -0.03f), 0.38f, 1.56f, 56f, -0.17f, 1.00f), Ease.Linear)
            .Key(56, One(Tall(), 0.30f, 1.64f, 66f, -0.17f, 1.00f))
            .Key(84, Lesson(), Ease.InOutQuad)
            .Travel(28, 35, 0.24f).Travel(60, 72, -0.12f)
            .Hit(36, 42, Edge, 8, HitLevel.Mid, new Vector2(1.8f, 5.0f), stun: 27, hitstop: 9, shake: 0.26f, launch: true, heavy: true, radius: 0.09f, postureMul: 1.3f)
            .Vector(StrikeVector.Upward)
            .Gust(36, new Vector2(4f, 9f), 0.20f).Fx(3, 3, FxKind.Glint).Fx(34, 43, FxKind.TrailBlade).Fx(36, 36, FxKind.Dust).Sword();

        /// <summary>Noted: the foot of the haft knocks on the deck. A string she has seen often enough is known from this blow on, and never without it.</summary>
        static MoveDef Tap() => new MoveDef(Noted, "Noted", 30)
            .Key(8, One(P().Hip(0f, 0f, 1f).Chest(4f).Head(-3f).Feet(0.17f, -0.15f), 0.19f, 1.28f, 93f, -0.17f, 1.00f, -0.30f), Ease.OutQuad)
            .Key(12, One(P().Hip(0f, -0.01f, 1f).Chest(2f).Head(1f).Feet(0.17f, -0.15f), 0.18f, 1.12f, 92f, -0.17f, 1.00f, -0.30f), Ease.InCubic)
            .Key(18, One(P().Hip(0f, -0.01f, 1f).Chest(2f).Head(1f).Feet(0.17f, -0.15f), 0.18f, 1.13f, 92f, -0.17f, 1.00f, -0.30f))
            .Key(30, Lesson(), Ease.InOutQuad)
            .Cue(12, ShizuneCues.Known).Fx(12, 12, FxKind.Dust).Sword();

        static bool Meets(Fighter self) => ShizuneMemory.Of(self) is { Meets: true };
        static bool Notes(Fighter self) => ShizuneMemory.Of(self) is { HasSomethingToNote: true };

        // ================================================================ her kit
        /// <summary>Registers everything she has beside her normal moves, and the strings her rung plays (<see cref="ActThreeSubBossLadder.Shizune"/>): each phase only among its own.</summary>
        public static void Register()
        {
            ShizuneCues.Register();

            // The Lesson
            Art(Ruled(), 19, 4.4, 1.3f, 2.8f, 0.5f);
            Art(Leaf(), 24, 5.6, 1.2f, 2.7f, 0.5f);
            Art(Again(), 17, 5.2, 1.5f, 2.9f, 0.5f);
            Art(Page(), 20, 5.0, 0.8f, 2.2f, 0.45f);
            Art(Circle(), 43, 9.0, 1.2f, 3.1f, 0.55f).weight = 1.6f;
            // Reactions, and only when her memory says so: nothing else may put them on, not even a phase that shows its whole kit.
            var door = Reg(Correction, Door(), 1.0, 0f, 2.6f, 1f, (self, _) => Meets(self));
            var tap = Reg(Noted, Tap(), 0.5, 0f, 9f, 1f, (self, kage) => Notes(self) && kage != null && !kage.InAttackMove);
            door.reactive = tap.reactive = true;
            door.mayStart = Meets;
            tap.mayStart = Notes;

            RegisterExam();
            ShizuneExamination.Register();
            ShizuneInside.Register();

            var rung = ActThreeSubBossLadder.Shizune;
            rung.Chain(WholeCircle);            // nothing follows it: she stands wound in her own coat
            rung.Chain(RuledLine, FallingLeaf);
            rung.Chain(FallingLeaf);
            rung.Chain(OnceMore, RuledLine);
            rung.Chain(TurnThePage, OnceMore, RuledLine);
            rung.Chain(YourDistance, WholeCircle, OnceMore);
            StringsExam(rung);
            ShizuneInside.Strings(rung);
        }
    }
}
