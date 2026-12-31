using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Six blows with the whole of his weight behind each. The chop breaks guards and ledges, and stays in the floor when it meets neither:
    /// that is the time to strike him. Reach, travel and frames are those of the drawings (docs/act3-sprite-moves/order_breaker.md).
    /// </summary>
    public sealed class OrderBreakerMoves : FoeMoves
    {
        public const string Inside = "breaker.inside", KickId = "breaker.kick", Chop = "breaker.chop", Leap = "breaker.leap";
        /// <summary>The frames the edge is stuck in the boards after a chop that met nobody.</summary>
        public const int StuckFrom = 39, StuckTo = 72;

        readonly MoveDef chop, cut, high, low, leap, kick, cry, inside;
        static readonly HitPoint[] Edge = { HitPoint.Blade };
        static readonly HitPoint[] Boot = { HitPoint.FootN, HitPoint.ShinN };

        static Pose Guard() => new Pose().Hip(.03f, -.14f, -5).Chest(-14).Head(10).Feet(.36f, -.34f).HandF(.24f, .94f).Blade(52).Grip();

        /// <summary>His body over planted feet: hips at (x, y), chest bent by <paramref name="chest"/> (minus is forward), the axe hand and the line from it to the edge.</summary>
        static Pose At(float x, float y, float chest, float handX, float handY, float blade, float near = .4f, float far = -.3f) =>
            new Pose().Hip(x, y, chest * .4f).Chest(chest).Head(-chest * .5f).Feet(near, far).HandF(handX, handY).Blade(blade).Grip();

        /// <summary>Off the floor in the leap, legs tucked.</summary>
        static Pose Aloft(float up, float chest, float handX, float handY, float blade) =>
            new Pose().Hip(0, up, chest * .3f).Chest(chest).Head(-chest * .5f).LegN(35, -80).LegF(10, -85).HandF(handX, handY).Blade(blade).Grip();

        public OrderBreakerMoves(MoveSet family) : base(family)
        {
            chop = new MoveDef(Chop, "Fell the Post", 104)
                .Key(9, At(-.05f, -.12f, 4, -.5f, 1.1f, 168, .33f, -.44f))
                .Key(20, At(0, -.04f, 16, -.35f, 1.7f, 116, .05f, -.2f))
                .Key(28, At(.02f, -.05f, 14, -.2f, 1.78f, 98, .06f, -.12f))
                .Key(32, At(.04f, -.06f, -6, .18f, 1.8f, 57, .18f, -.1f), Ease.InCubic)
                .Key(35, At(.12f, -.12f, -26, .74f, 1.42f, -8, .44f, -.19f), Ease.Linear)
                .Key(38, At(.14f, -.2f, -40, .74f, .72f, -26, .44f, -.27f), Ease.Linear)
                .Key(StuckFrom + 4, At(.14f, -.24f, -44, .58f, .48f, -24, .4f, -.33f))
                .Key(StuckTo, At(.14f, -.2f, -40, .57f, .58f, -26, .38f, -.05f))
                .Key(104, Guard(), Ease.InOutQuad)
                .Armour(14, 32)
                .Hit(32, 38, Edge, 16, HitLevel.Overhead, new Vector2(2.6f, -2.6f), stun: 32, hitstop: 12, shake: .46f,
                    knockdown: true, heavy: true, radius: .15f, postureMul: 2.6f)
                .Vector(StrikeVector.HighOverhead).Segment(.45f, 1)
                .Fx(18, 18, FxKind.Glint).Fx(29, 39, FxKind.TrailBlade)
                .Cue(8, OrderBreakerLook.Creak).Cue(39, OrderBreakerLook.Split).Cue(StuckTo + 2, OrderBreakerLook.Wrench).Sword();
            // Where it met a body or a guard it never reaches the boards: he has it up again at once.
            chop.onContact = new MoveDef("breaker.wrench", "Fell the Post", 52)
                .Key(5, At(.14f, -.2f, -38, .72f, .7f, -24, .44f, -.27f), Ease.OutQuad)
                .Key(14, At(.14f, -.18f, -34, .6f, .66f, -20, .38f, -.05f))
                .Key(52, Guard(), Ease.InOutQuad).Sword();

            cut = new MoveDef("breaker.cut", "Level the Row", 62)
                .Key(8, At(-.02f, -.12f, 0, -.5f, .92f, 162))
                .Key(18, At(-.03f, -.12f, 4, -.58f, .98f, 158))
                .Key(22, At(.03f, -.12f, -8, .3f, .94f, -10), Ease.InCubic)
                .Key(24, At(.04f, -.12f, -10, .63f, .99f, -10), Ease.Linear)
                .Key(27, At(.04f, -.12f, -10, .6f, 1, -10), Ease.Linear)
                .Key(36, At(.05f, -.15f, -12, .1f, .98f, 60)).Key(62, Guard(), Ease.InOutQuad)
                .Hit(22, 27, Edge, 11, HitLevel.Mid, new Vector2(4.2f, .5f), stun: 25, hitstop: 8, shake: .22f, heavy: true, radius: .13f, postureMul: 1.35f)
                .Vector(StrikeVector.Mid).Segment(.42f, 1)
                .Fx(12, 12, FxKind.Glint).Fx(20, 28, FxKind.TrailBlade).Sword();

            // Over the head of a Kage who crouches.
            high = new MoveDef("breaker.high", "Turn the Beam", 72)
                .Key(9, At(0, -.1f, 6, -.3f, 1, 160, .1f, -.5f))
                .Key(22, At(0, -.1f, 6, -.3f, 1.25f, 150, .5f, -.3f))
                .Key(28, At(.06f, -.14f, -10, .54f, 1.31f, -7, .56f, -.3f), Ease.InCubic)
                .Key(33, At(.06f, -.14f, -12, .5f, 1.27f, -8, .53f, -.3f), Ease.Linear)
                .Key(44, At(.06f, -.16f, -14, .1f, 1, 80, .5f, -.36f)).Key(72, Guard(), Ease.InOutQuad)
                .Hit(28, 33, Edge, 12, HitLevel.High, new Vector2(4.8f, 1), stun: 27, hitstop: 9, shake: .28f, knockdown: true, heavy: true, radius: .14f, postureMul: 1.5f)
                .Vector(StrikeVector.Mid).Segment(.42f, 1)
                .Fx(10, 10, FxKind.Glint).Fx(24, 34, FxKind.TrailBlade).Sword();

            // Knee high. Jump it.
            low = new MoveDef("breaker.low", "Under the Beam", 70)
                .Key(9, At(-.02f, -.08f, 0, -.15f, 1.2f, 150, .1f, -.6f))
                .Key(20, At(0, -.04f, -8, .02f, 1.5f, 130, .1f, -.3f))
                .Key(27, At(.08f, -.2f, -34, .57f, .78f, -22, .47f, -.44f), Ease.InCubic)
                .Key(32, At(.08f, -.2f, -36, .57f, .77f, -22, .47f, -.43f), Ease.Linear)
                .Key(43, At(.08f, -.1f, -26, .02f, 1.1f, 70, .44f, -.35f)).Key(70, Guard(), Ease.InOutQuad)
                .Hit(27, 32, Edge, 9, HitLevel.Low, new Vector2(2.6f, 1.2f), stun: 26, hitstop: 8, shake: .24f, knockdown: true, heavy: true, radius: .12f, postureMul: 1.2f)
                .Vector(StrikeVector.Low).Segment(.45f, 1)
                .Fx(11, 11, FxKind.Glint).Fx(23, 33, FxKind.TrailBlade).Sword();

            leap = new MoveDef(Leap, "Bring the Roof", 96)
                .Key(9, At(.05f, -.3f, -14, .05f, .85f, 150, .55f, 0))
                .Key(17, Aloft(.75f, 16, -.45f, 2.35f, 114))
                .Key(26, Aloft(1.3f, 18, -.6f, 2.85f, 112), Ease.InOutQuad)
                .Key(37, Aloft(.7f, 14, -.45f, 2.35f, 106), Ease.InQuad)
                .Key(42, At(.02f, -.03f, -4, -.02f, 1.85f, 48, .1f, .02f), Ease.InCubic)
                .Key(44, At(.02f, -.2f, -34, .58f, 1.34f, -14, .06f, .05f), Ease.Linear)
                .Key(47, At(.02f, -.36f, -50, .63f, .5f, -20, .12f, .08f), Ease.Linear)
                .Key(66, At(.04f, -.3f, -46, .58f, .5f, -22, .22f, .2f)).Key(96, Guard(), Ease.InOutQuad)
                .Armour(10, 42).NoPush(14, 38)
                .Hit(42, 47, Edge, 17, HitLevel.Overhead, new Vector2(3.2f, -2.4f), stun: 32, hitstop: 12, shake: .5f,
                    knockdown: true, heavy: true, radius: .15f, postureMul: 2)
                .Vector(StrikeVector.HighOverhead).Segment(.45f, 1)
                .Fx(12, 12, FxKind.Glint).Fx(12, 12, FxKind.Dust).Fx(39, 48, FxKind.TrailBlade).Cue(48, OrderBreakerLook.Split).Sword();

            kick = new MoveDef(KickId, "Make Room", 44)
                .Key(9, new Pose().Hip(.05f, -.05f, 6).Chest(4).Head(-4).LegN(80, -100, 10).FootF(.28f, .13f).HandF(-.1f, .95f).Blade(-160))
                .Key(16, new Pose().Hip(.1f, .05f, 12).Chest(14).Head(-8).LegN(105, -4, 10).FootF(.1f, .13f).HandF(-.3f, .9f).Blade(-165), Ease.OutExpo)
                .Key(21, new Pose().Hip(.1f, .05f, 12).Chest(14).Head(-8).LegN(98, -4, 10).FootF(.1f, .13f).HandF(-.3f, .9f).Blade(-165))
                .Key(44, Guard(), Ease.InOutQuad)
                .Hit(16, 21, Boot, 9, HitLevel.Mid, new Vector2(4.4f, .5f), stun: 20, hitstop: 7, shake: .15f, radius: .11f, postureMul: 1.4f)
                .Vector(StrikeVector.Thrust).Fx(14, 21, FxKind.TrailFootN);

            // The cry is the warning of the leap, and nothing light stops either.
            cry = new MoveDef("breaker.cry", "Battle Cry", 38)
                .Key(8, At(-.03f, -.16f, -30, .1f, .85f, 150)).Key(15, At(.06f, -.1f, 26, -.35f, 1.1f, 160), Ease.OutQuad)
                .Key(30, At(.06f, -.1f, 28, -.35f, 1.1f, 160)).Key(38, Guard(), Ease.InOutQuad)
                .Armour(4, 38).Cue(13, OrderBreakerLook.Cry);
            cry.then = leap;

            inside = CloseString.Make(Inside, "Room to Swing", 90, new(kick, 16, 5), new(cut, 48, 10));
            Carry();
        }

        // His hips go where the take's go, or the foot he stands on would slide. From the travel of the drawn clips.
        void Carry()
        {
            //<TRAVEL
            chop.Travel(1, 3, -.03f).Travel(4, 5, .09f).Travel(6, 12, .04f).Travel(13, 16, .14f).Travel(17, 20, .08f).Travel(31, 35, .10f).Travel(36, 39, .15f).Travel(40, 52, .10f).Travel(53, 58, .02f).Travel(59, 63, -.03f).Travel(64, 71, -.13f).Travel(72, 81, -.11f).Travel(82, 84, -.10f).Travel(85, 88, -.08f).Travel(89, 90, -.10f).Travel(91, 104, -.14f);
            cut.Travel(1, 5, -.05f).Travel(6, 13, -.01f).Travel(14, 21, .08f).Travel(27, 31, .09f).Travel(32, 37, .02f).Travel(38, 42, -.04f).Travel(43, 44, -.09f).Travel(45, 62, -.06f);
            high.Travel(1, 8, .11f).Travel(9, 11, .17f).Travel(12, 16, .04f).Travel(17, 21, .16f).Travel(27, 30, .04f).Travel(31, 34, .09f).Travel(35, 38, .02f).Travel(41, 44, -.08f).Travel(45, 48, -.20f).Travel(49, 54, -.18f).Travel(55, 57, -.19f).Travel(58, 59, -.04f).Travel(60, 65, .11f).Travel(66, 72, .02f);
            low.Travel(1, 5, .04f).Travel(6, 8, .18f).Travel(9, 10, .06f).Travel(11, 12, .11f).Travel(13, 14, .02f).Travel(15, 21, -.06f).Travel(22, 24, .06f).Travel(27, 29, -.05f).Travel(30, 43, .07f).Travel(47, 48, -.10f).Travel(49, 55, -.14f).Travel(56, 59, -.19f).Travel(60, 70, .03f);
            leap.Travel(1, 9, .08f).Travel(10, 11, .21f).Travel(12, 45, 1.50f).Travel(46, 48, -.06f).Travel(49, 57, -.06f).Travel(58, 65, -.09f).Travel(66, 70, -.11f).Travel(71, 73, -.11f).Travel(74, 76, -.18f).Travel(77, 80, -.13f).Travel(81, 96, .04f);
            kick.Travel(4, 5, .03f).Travel(6, 8, .27f).Travel(9, 13, .11f).Travel(14, 16, .18f).Travel(21, 22, -.10f).Travel(23, 29, -.16f).Travel(30, 32, -.12f).Travel(33, 34, -.13f).Travel(35, 38, -.11f).Travel(39, 44, .04f);
            cry.Travel(1, 8, -.09f).Travel(9, 11, .06f).Travel(12, 14, .12f).Travel(15, 20, .05f).Travel(21, 26, -.03f).Travel(27, 31, -.07f).Travel(32, 34, .01f).Travel(35, 38, -.04f);
            inside.Travel(4, 5, .03f).Travel(6, 8, .27f).Travel(9, 13, .11f).Travel(14, 16, .18f).Travel(21, 22, -.10f).Travel(23, 24, -.06f).Travel(25, 26, -.10f).Travel(27, 30, -.25f).Travel(31, 33, -.12f).Travel(42, 47, .08f).Travel(53, 54, .05f).Travel(55, 62, .05f).Travel(63, 67, -.02f).Travel(68, 71, -.11f).Travel(72, 90, -.06f);
            chop.onContact.Travel(1, 6, .12f).Travel(7, 10, .04f).Travel(11, 12, .06f).Travel(18, 34, -.28f).Travel(35, 38, -.12f).Travel(39, 41, -.14f).Travel(42, 52, -.14f);
            //TRAVEL>
        }

        public override MoveDef Select(Btn b, int fwd, int dy, bool air, Fighter self) => air ? null : b switch
        {
            Btn.S when dy > 0 => high,
            Btn.S when dy < 0 => low,
            Btn.S => fwd > 0 ? leap : fwd < 0 ? cry : chop,       // the chop first: it is the blow his mind tries on a ledge
            Btn.P => cut,
            Btn.K => fwd > 0 ? high : kick,
            _ => null,
        };

        public override IEnumerable<MoveDef> Own => new[] { chop, cut, high, low, leap, kick, cry };
        public override MoveDef Ability(string id) => id == Inside ? inside : id == KickId ? kick : null;

        internal override AttackPattern[] Book(AiTuning t) => new[]
        {
            new AttackPattern("leap", new AiTuning.PatternBand(3, 4.1f, 170) { near = 2.5f }, new PatternStep(Btn.S, 1)),
            new AttackPattern("cry", new AiTuning.PatternBand(2, 4.4f, 420) { near = 2.8f }, new PatternStep(Btn.S, -1)),
            new AttackPattern("cut", new AiTuning.PatternBand(5, 2.2f, 80) { near = .9f }, new PatternStep(Btn.P)),
            new AttackPattern("chop", new AiTuning.PatternBand(3, 2.25f, 140) { near = 1 }, new PatternStep(Btn.S)),
            new AttackPattern("split guard", new AiTuning.PatternBand(4, 2.25f, 110) { near = .9f }, new PatternStep(Btn.S, gate: PatternGate.Guarding)),
            new AttackPattern("high", new AiTuning.PatternBand(2, 2, 130) { near = .8f }, new PatternStep(Btn.K, 1)),
            new AttackPattern("low", new AiTuning.PatternBand(3, 2.2f, 120) { near = .8f }, new PatternStep(Btn.S, vertical: -1)),
            new AttackPattern("anti-air", t.antiAir, new PatternStep(Btn.S, vertical: 1, gate: PatternGate.Airborne)),
            new AttackPattern("boot", new AiTuning.PatternBand(4, 1.1f, 90), new PatternStep(Btn.K)),
            new AttackPattern("wake", new AiTuning.PatternBand(2, 1.6f, 60), new PatternStep(Btn.K, gate: PatternGate.Down)),
        };
    }
}
