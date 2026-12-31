using UnityEngine;
using static Kage.BossAbility;
using static Kage.SomaMoves;

namespace Kage
{
    /// <summary>
    /// Soma, the last student, has been taught one cut. The move sheet, with every blow in metres, is docs/act3-sprite-moves/soma.md. His two phases share no attack.
    /// <list type="bullet">
    /// <item><b>One Cut</b> (this file): one blow at a time, each a draw out of the scabbard on his back, each with an answer of its own and a long way home after it. The foot tells the truth
    /// (<see cref="SomaLines.Foot"/>), the shoulder lies (<see cref="Nothing"/>). Whoever hacks at him while he stands still strikes a man who has shut his eyes and is listening
    /// (<see cref="EyesShut"/>).</item>
    /// <item><b>Two Breaths</b> (SomaAbilities.Breaths.cs): two cuts, and the second waits where the answer to the first would have left Kage.</item>
    /// </list>
    /// Close up: SomaInside.cs. The ultimate: SomaLastStair.cs. Frames are the move's own: he plays them as they are written in his first phase and 1.16 times as fast in his second
    /// (<see cref="ActThreeSubBossLadder.Soma"/>), so the first blow of each comes on frame 19 or later there.
    /// </summary>
    public static partial class SomaAbilities
    {
        // ---------------------------------------------------------------- ids. Clips, cues and sounds go by them.
        /// <summary>His normal moves (<see cref="SomaMoves"/>).</summary>
        public const string FallingSleeve = "soma.fallingSleeve", LowWater = "soma.lowWater", BirdOverTheStair = "soma.birdOverTheStair", ShorterWord = "soma.shorterWord", StepAndSky = "soma.stepAndSky",
            UnderTheEaves = "soma.underTheEaves";
        public const string PlumbLine = "soma.plumbLine", Reed = "soma.reed", Threshold = "soma.threshold", StepNotTaken = "soma.stepNotTaken", HeldBreath = "soma.heldBreath", Nothing = "soma.nothing",
            EyesShut = "soma.eyesShut", EyesOpen = "soma.eyesOpen";
        /// <summary>Chest to chest (<see cref="SomaInside"/>), and the shove of each phase (<see cref="PushAway"/>).</summary>
        public const string TurnedAway = "soma.turnedAway", OneStepDown = "soma.stairKnee", MakeRoom = "soma.makeRoom", ShortAnswer = "soma.shortAnswer", BothDoors = "soma.bothDoors", NoRoom = "soma.noRoom";
        public const string ReedAndRoot = "soma.reedAndRoot", ThroughAndBack = "soma.throughAndBack", DoorAndWall = "soma.doorAndWall", TwoShores = "soma.twoShores", DownTheStair = "soma.downTheStair",
            Swallow = "soma.swallow", CrossedBlades = "soma.crossed", CrossedAnswer = "soma.crossedAnswer";
        /// <summary>The ultimate (<see cref="SomaLastStair"/>): the first breath, the look, the three second ones, and what is left of him when neither found Kage.</summary>
        public const string LastStair = "soma.lastStair", LastLook = "soma.lastLook", LastAbove = "soma.last.above", LastNear = "soma.last.near", LastFar = "soma.last.far", LastSpent = "soma.lastSpent";
        /// <summary>The phase change, and the scabbard that goes along the deck in it.</summary>
        public const string EmptyScabbard = "soma.emptyScabbard", ScabbardSlide = "soma.emptyScabbard.slide";

        /// <summary>The stance of the second phase (<see cref="PhaseDef.stance"/>): both swords out, the sleeves tied back, no scabbard.</summary>
        public const string TwoStance = "two";

        /// <summary>What he may do in "One Cut", and in "Two Breaths". The ultimate is no ability of his: his phase forces it (<see cref="PhaseDef.lastStand"/>).</summary>
        public static readonly string[] OneKit = { PlumbLine, Reed, Threshold, StepNotTaken, HeldBreath, Nothing, EyesShut, TurnedAway, OneStepDown, MakeRoom };
        public static readonly string[] TwoKit = { ReedAndRoot, ThroughAndBack, DoorAndWall, TwoShores, DownTheStair, Swallow, CrossedBlades, ShortAnswer, BothDoors, NoRoom };

        /// <summary>One of his arts: its beats, and when he may want it.</summary>
        static AbilityDef Art(MoveDef move, int release, double cd, float near, float far, float chance, System.Func<Fighter, Fighter, bool> when = null) =>
            Reg(GonryuCues.Beats(move, release).id, move, cd, near, far, chance, when);

        // ================================================================ One Cut
        /// <summary>Plumb Line: straight up out of the scabbard, straight down. The blade stays at the height of a knee. Nearer than its edge nothing falls.</summary>
        static MoveDef Plumb() => new MoveDef(PlumbLine, "Plumb Line", 96)
            .Key(9, Grip(Parted(), 0.46f, 1.06f), Ease.OutQuad)
            .Key(23, Grip(Parted(), 0.48f, 1.08f))
            .Key(29, One(Tall(), -0.10f, 1.76f, 112f, 0.44f, 1.24f), Ease.InOutQuad)
            .Key(32, Two(Cut(), 0.38f, 1.44f, 44f), Ease.InCubic)
            .Key(35, Two(Cut(), 0.58f, 0.98f, 2f), Ease.Linear)
            .Key(38, Two(Cut(), 0.60f, 0.70f, -13f), Ease.Linear)
            .Key(62, Two(Cut(), 0.60f, 0.72f, -11f))
            .Return(74, 86, 96)
            .Travel(8, 16, 0.10f).Travel(26, 32, 0.12f).Travel(64, 78, -0.10f)
            .Hit(32, 38, Odachi, 12, HitLevel.Overhead, new Vector2(2.4f, 1.4f), stun: 30, hitstop: 11, shake: 0.32f, knockdown: true, heavy: true, radius: 0.085f, postureMul: 1.7f)
            .Vector(StrikeVector.HighOverhead).Segment(Cuts, 1f)
            .Foot(6)
            .Gust(32, new Vector2(4f, -12f), 0.20f).Fx(29, 29, FxKind.Glint).Fx(30, 39, FxKind.TrailBlade).Fx(38, 38, FxKind.Dust).Sword();

        /// <summary>Reed: level from behind his neck, at the height of a head. Whoever ducks is under it.</summary>
        static MoveDef Neck() => new MoveDef(Reed, "Reed", 84)
            .Key(8, Grip(Parted(), 0.48f, 1.20f), Ease.OutQuad)
            .Key(19, Grip(Parted(), 0.50f, 1.22f))
            .Key(24, One(Coiled(), -0.26f, HeadLine, 180f, 0.36f, 1.14f), Ease.InOutQuad)
            .Key(27, One(Level(), 0.56f, HeadLine, 0f, -0.28f, 1.00f), Ease.OutExpo)
            .Key(32, One(Level(), 0.62f, HeadLine, 0f, -0.32f, 0.99f))
            .Key(46, One(Level(), 0.50f, 1.18f, -10f, -0.28f, 1.00f))
            .Return(62, 74, 84)
            .Travel(6, 14, 0.12f).Travel(20, 27, 0.18f).Travel(50, 64, -0.10f)
            .Hit(27, 32, Odachi, 10, HitLevel.High, new Vector2(2.6f, 0.2f), stun: 27, hitstop: 9, shake: 0.24f, heavy: true, radius: HeadRadius, postureMul: 1.4f)
            .Vector(StrikeVector.Mid).Segment(Cuts, 1f)
            .Foot(5)
            .Gust(27, new Vector2(11f, 1f), 0.18f).Fx(25, 33, FxKind.TrailBlade).Sword();

        /// <summary>Threshold: the point comes over his head and straight out. It is for whoever waits at three metres for something to happen.</summary>
        static MoveDef Point() => new MoveDef(Threshold, "Threshold", 80)
            .Key(7, Grip(Parted(), 0.42f, 1.00f), Ease.OutQuad)
            .Key(16, Grip(Parted(), 0.44f, 1.00f))
            .Key(21, Two(Coiled(), 0.06f, 1.30f, 14f), Ease.InOutQuad)
            .Key(24, One(Cut(), 0.62f, 1.06f, 0f, -0.30f, 0.98f), Ease.OutExpo)
            .Key(29, One(Cut(), 0.66f, 1.05f, 0f, -0.32f, 0.98f))
            .Key(44, One(Cut(), 0.52f, 1.05f, 2f, -0.26f, 0.98f))
            .Return(58, 70, 80)
            .Travel(4, 12, 0.14f).Travel(17, 25, 0.46f).Travel(46, 60, -0.16f)
            .Hit(24, 29, Odachi, 10, HitLevel.Mid, new Vector2(3.0f, 0.2f), stun: 26, hitstop: 9, shake: 0.22f, heavy: true, radius: 0.075f, postureMul: 1.3f)
            .Vector(StrikeVector.Thrust).Segment(Cuts, 1f)
            .Foot(4)
            .Gust(24, new Vector2(11f, 0f), 0.20f).Fx(20, 20, FxKind.Glint).Fx(23, 30, FxKind.TrailBlade).Fx(24, 24, FxKind.Dust).Sword();

        /// <summary>The Step Not Taken: the back foot goes, his hand on the grip, as if he left. He stops, and cuts the place where one would follow him to.</summary>
        static MoveDef Leaving() => new MoveDef(StepNotTaken, "The Step Not Taken", 88)
            .Key(8, Grip(P().Hip(-0.08f, -0.08f, 5f).Chest(6f).Head(-3f).Feet(0.24f, -0.46f), 0.30f, 1.06f), Ease.OutQuad)
            .Key(24, Grip(P().Hip(-0.09f, -0.12f, 6f).Chest(7f).Head(-3f).Feet(0.30f, -0.50f), 0.32f, 1.08f))
            .Key(28, One(Coiled(), -0.08f, 1.70f, 116f, 0.36f, 1.20f), Ease.InCubic)
            .Key(30, Two(Cut(), 0.40f, 1.32f, 34f), Ease.OutExpo)
            .Key(33, Two(Cut(), 0.58f, 0.96f, -2f), Ease.Linear)
            .Key(35, Two(Cut(), 0.58f, 0.80f, -14f), Ease.Linear)
            .Key(52, Two(Cut(), 0.54f, 0.78f, -15f))
            .Return(66, 78, 88)
            .Travel(3, 18, -0.60f).Travel(25, 31, 0.32f)
            .Hit(30, 35, Odachi, 11, HitLevel.Mid, new Vector2(2.8f, 0.4f), stun: 28, hitstop: 10, shake: 0.28f, heavy: true, radius: 0.085f, postureMul: 1.4f)
            .Vector(StrikeVector.HighOverhead).Segment(Cuts, 1f)
            .Foot(4)
            .Gust(30, new Vector2(6f, -8f), 0.18f).Fx(28, 36, FxKind.TrailBlade).Sword();

        /// <summary>
        /// The Held Breath, his signature: his hand on the grip and nothing on him moving for most of a second. Then the foot, and one level cut from behind his back to as far as he reaches.
        /// Inside it the blade passes beyond whoever rolled in. After it he is open for longer than after any other blow in the act.
        /// </summary>
        static MoveDef Breath() => new MoveDef(HeldBreath, "The Held Breath", 150)
            .Key(12, Grip(Standing(), 0.18f, 0.95f), Ease.InOutQuad)
            .Key(48, Grip(Standing().Chest(5f), 0.18f, 0.95f))
            .Key(56, Grip(Parted(), 0.40f, 0.98f), Ease.OutQuad)
            .Key(64, Grip(Parted().Hip(-0.03f, -0.16f, 3f), 0.46f, 0.96f))
            .Key(67, One(Coiled(), -0.32f, 1.34f, 200f, 0.60f, 0.86f), Ease.InCubic)
            .Key(70, One(Cut(), 0.58f, 1.03f, 1f, -0.24f, 0.86f), Ease.OutExpo)
            .Key(76, One(Cut(), 0.64f, 1.03f, 3f, -0.32f, 0.80f))
            .Key(110, One(Cut(), 0.58f, 1.10f, 5f, -0.32f, 0.82f))
            .Return(126, 140, 150)
            .Travel(50, 58, 0.12f).Travel(64, 70, 0.50f).Travel(112, 128, -0.16f)
            .Hit(70, 76, Odachi, 16, HitLevel.Mid, new Vector2(4.0f, 2.2f), stun: 32, hitstop: 14, shake: 0.44f, knockdown: true, heavy: true, radius: 0.085f, postureMul: 1.8f)
            .Vector(StrikeVector.Mid).Segment(Cuts, 1f)
            .Foot(50).Armour(12, 76)
            .Mark(12, SomaCues.BreathStill)
            .Gust(69, new Vector2(14f, 1f), 0.34f).Fx(14, 14, FxKind.Glint).Fx(68, 77, FxKind.TrailBlade).Fx(70, 70, FxKind.Dust).Sword();

        /// <summary>
        /// Nothing: the lie, and the only one he tells. The shoulder and the hand of a true cut to the last joint, and his feet stay where they are. It strikes nobody. It is for whoever answers a shoulder.
        /// </summary>
        static MoveDef Lie() => new MoveDef(Nothing, "Nothing", 40)
            .Key(9, Grip(Standing().Chest(1f)), Ease.OutQuad)
            .Key(27, Grip(Standing().Chest(0f)))
            .Key(40, Still(), Ease.InOutQuad)
            .Mark(3, SomaCues.Shoulder).Sword();

        /// <summary>
        /// Eyes Shut: both hands hang, the white goes out of his face, and he listens. Whoever strikes a man who stands like that is heard: the blow runs off the sheathed sword, and he has opened
        /// his eyes (<see cref="Opened"/>). Left alone he has listened to nobody, and is open while he looks up again.
        /// </summary>
        static MoveDef Listens()
        {
            var m = new MoveDef(EyesShut, "Eyes Shut", 72)
                .Key(5, Grip(Standing().Head(8f), 0.10f, 0.92f), Ease.OutQuad)
                .Key(44, Grip(Standing().Head(9f), 0.10f, 0.92f))
                .Key(72, Still(), Ease.InOutQuad)
                .Mark(1, EyesShut + GonryuCues.Windup).Mark(5, SomaCues.EyesShut).Mark(45, SomaCues.EyesOpen).Sword();
            m.counterFrom = 5;
            m.counterTo = 44;
            m.counterFrontOnly = true;
            m.counterAnswer = GonryuCues.Beats(Opened(), 13);
            return m;
        }

        /// <summary>And opened: one step past the blow he has just heard, and one cut. Its tell is long enough for whoever stops to have his guard up. Whoever goes on hacking has not.</summary>
        static MoveDef Opened() => new MoveDef(EyesOpen, "And Opened", 70)
            .Key(5, Grip(Parted(), 0.42f, 1.06f), Ease.OutQuad)
            .Key(12, One(Coiled(), -0.10f, 1.64f, 124f, 0.38f, 1.14f), Ease.InOutQuad)
            .Key(16, Two(Cut(), 0.42f, 1.22f, 22f), Ease.OutExpo)
            .Key(21, Two(Cut(), 0.58f, 0.92f, -8f), Ease.Linear)
            .Key(38, Two(Cut(), 0.54f, 0.84f, -13f))
            .Return(50, 61, 70)
            .Travel(8, 15, 0.14f)
            .Hit(16, 21, Odachi, 10, HitLevel.Mid, new Vector2(3.4f, 0.4f), stun: 28, hitstop: 11, shake: 0.30f, knockdown: true, heavy: true, radius: 0.09f, postureMul: 1.5f)
            .Vector(StrikeVector.Mid).Segment(0f, 1f)
            .Foot(2)
            .Gust(16, new Vector2(9f, -3f), 0.20f).Fx(3, 3, FxKind.Glint).Fx(14, 22, FxKind.TrailBlade).Sword();

        // ================================================================ his kit
        /// <summary>Registers everything he has beside his normal moves, and the strings his rung plays (<see cref="ActThreeSubBossLadder.Soma"/>): each phase only among its own.</summary>
        public static void Register()
        {
            SomaCues.Register();

            Art(Plumb(), 29, 5.6, 1.0f, 2.5f, 0.5f);
            Art(Neck(), 24, 5.0, 1.1f, 2.6f, 0.5f);
            Art(Point(), 21, 5.2, 1.8f, 3.1f, 0.5f);
            Art(Leaving(), 28, 6.0, 0.7f, 2.1f, 0.45f);
            Art(Breath(), 67, 12.0, 1.2f, 3.0f, 0.5f).weight = 1.5f;
            // For his style alone (SomaStyle): neither of them is a blow, so nothing else may put them on.
            var lie = Reg(Nothing, Lie(), 3.4, 1.2f, 3.4f, 1f, (_, _) => false);
            var shut = Reg(EyesShut, Listens(), 1.9, 0f, 2.4f, 1f, (_, _) => false);
            lie.reactive = shut.reactive = true;

            RegisterBreaths();
            SomaInside.Register();
            SomaLastStair.Register();

            // One Cut: he links nothing. A cut, the way home, and he stands there again.
            var rung = ActThreeSubBossLadder.Soma;
            foreach (var cut in new[] { PlumbLine, Reed, Threshold, StepNotTaken, HeldBreath }) rung.Chain(cut);
            StringsOfBreaths(rung);
            SomaInside.Strings(rung);
        }
    }
}
