using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The sentinel keeps his left hand on the tate. FrontalArmour alone protects him,
    /// including during recovery. No cancel or turn covers his back.
    /// </summary>
    public sealed class OrderShieldbearerMoves : FoeMoves
    {
        public readonly MoveDef thrust, low, cut, rise, shove, guard;

        /// <summary>Chest to chest (<see cref="CloseString"/>): the rim of the shield in his face and the point under it; or the shield twice and the crescent over the top.</summary>
        public readonly MoveDef rimAndShin, twiceTheBoard;
        public const string RimAndShin = "shieldbearer.rimAndShin", TwiceTheBoard = "shieldbearer.twiceTheBoard";

        static readonly HitPoint[] Point = { HitPoint.Blade };
        static readonly HitPoint[] Shield = { HitPoint.Fist };

        internal static Pose Ready() => new Pose().Hip(.02f, -.12f, -4f).Chest(-10f).Head(8f).Feet(.34f, -.32f)
            .HandN(.45f, .96f).HandF(.04f, .92f).Blade(11f);

        // HandN's fist is the striking boss, about 20 cm ahead of the drawn grip.
        internal static Pose Ram() => new Pose().Hip(.25f, -.28f, -14f).Chest(-25f).Head(15f).Feet(.48f, -.26f)
            .HandN(.80f, .84f).HandF(-.1f, .72f);

        static Pose Level() => new Pose().Hip(.10f, -.18f, -10f).Chest(-22f).Head(12f).Feet(.42f, -.28f)
            .HandN(.45f, .87f).HandF(.15f, .93f).Blade(5f);
        static Pose Shin() => new Pose().Hip(.10f, -.26f, -10f).Chest(-20f).Head(13f).Feet(.44f, -.30f)
            .HandN(.49f, .78f).HandF(.28f, .72f).Blade(-14f);
        static Pose Chop() => new Pose().Hip(.10f, -.15f, -9f).Chest(-20f).Head(12f).Feet(.38f, -.28f)
            .HandN(.39f, .90f).HandF(.07f, .89f).Blade(3f);
        static Pose Lift() => new Pose().Hip(.10f, -.12f, -9f).Chest(-18f).Head(8f).Feet(.36f, -.26f)
            .HandN(.42f, .90f).HandF(.065f, .97f).Blade(26f);

        public OrderShieldbearerMoves(MoveSet family) : base(family)
        {
            // The step carries him through the point, then he draws back with the trailing foot.
            thrust = new MoveDef("shieldbearer.thrust", "Sentinel Thrust", 40)
                .Key(6, Ready().HandF(-.12f, 1.04f).Blade(0f), Ease.OutQuad)
                .Key(12, Ready().HandF(-.15f, 1.04f).Blade(0f))
                .Key(16, Level(), Ease.OutExpo).Key(21, Level())
                .Key(40, Ready(), Ease.InOutQuad)
                .Travel(1, 8, .33f).Travel(13, 16, .46f).Travel(17, 20, .08f).Travel(29, 37, -.75f)
                .Hit(16, 21, Point, 6, HitLevel.Mid, new Vector2(2.4f, .2f), stun: 20, hitstop: 6, shake: .14f, radius: .08f)
                .Vector(StrikeVector.Thrust).Segment(.28f, 1f).Fx(15, 22, FxKind.TrailBlade).Sword();

            low = new MoveDef("shieldbearer.low", "Shin Thrust", 38)
                .Key(7, Ready().Hip(-.04f, -.26f, -5f).Chest(-18f).HandF(.04f, .75f).Blade(-15f), Ease.OutQuad)
                .Key(12, Ready().Hip(-.06f, -.27f, -5f).Chest(-18f).HandF(.02f, .75f).Blade(-15f))
                .Key(16, Shin(), Ease.OutExpo).Key(20, Shin())
                .Key(38, Ready(), Ease.InOutQuad)
                .Travel(5, 9, .18f).Travel(13, 16, .29f).Travel(28, 36, -.46f)
                .Hit(16, 20, Point, 4, HitLevel.Low, new Vector2(1f, .1f), stun: 18, hitstop: 4, shake: .09f, otg: true, radius: .08f)
                .Vector(StrikeVector.Thrust).Segment(.28f, 1f).Fx(15, 21, FxKind.TrailBlade).Sword();

            cut = new MoveDef("shieldbearer.cut", "Crescent Cut", 48)
                .Key(8, Ready().HandF(-.12f, 1.23f).Blade(155f), Ease.OutQuad)
                .Key(16, Ready().HandF(-.15f, 1.24f).Blade(155f))
                .Key(20, Chop(), Ease.InCubic).Key(23, Chop())
                .Key(26, Chop().Hip(.10f, -.18f, -10f).Chest(-24f).HandF(.07f, .82f).Blade(-13f), Ease.InCubic)
                .Key(48, Ready(), Ease.InOutQuad)
                .Travel(17, 20, .07f).Travel(36, 43, -.05f)
                .Hit(20, 26, Point, 7, HitLevel.Overhead, new Vector2(3.4f, 1.4f), stun: 26, hitstop: 8, shake: .24f, knockdown: true, heavy: true, radius: .09f, postureMul: 1.5f)
                .Vector(StrikeVector.HighOverhead).Segment(.28f, 1f)
                .Fx(9, 9, FxKind.Glint).Fx(19, 27, FxKind.TrailBlade).Sword();

            rise = new MoveDef("shieldbearer.rise", "Sky Hook", 44)
                .Key(6, Ready().Hip(-.05f, -.23f, -5f).HandF(-.18f, .76f).Blade(-161f), Ease.OutQuad)
                .Key(12, Ready().Hip(-.07f, -.24f, -5f).HandF(-.20f, .75f).Blade(-161f))
                .Key(16, Lift(), Ease.OutExpo).Key(19, Lift())
                .Key(22, Lift().Hip(.10f, -.09f, -5f).Chest(-8f).HandF(.12f, 1.06f).Blade(52f), Ease.InCubic)
                .Key(44, Ready(), Ease.InOutQuad)
                .Travel(13, 16, .40f).Travel(17, 20, .13f).Travel(25, 28, .22f).Travel(31, 39, -.70f)
                .Hit(16, 22, Point, 9, HitLevel.Mid, new Vector2(.5f, 7.2f), stun: 30, hitstop: 7, shake: .20f, launch: true, heavy: true, radius: .09f)
                .Vector(StrikeVector.Upward).Segment(.24f, 1f).Fx(15, 23, FxKind.TrailBlade).Sword();

            shove = new MoveDef("shieldbearer.shove", "Shield Check", 36)
                .Key(7, Ready().HandN(.26f, .93f).HandF(-.30f, .76f).Blade(37f))
                .Key(12, Ready().HandN(.24f, .93f).HandF(-.31f, .76f).Blade(37f))
                .Key(16, Ram().HandF(-.30f, .76f).Blade(35f), Ease.OutExpo).Key(20, Ram().HandF(-.31f, .74f).Blade(34f))
                .Key(36, Ready(), Ease.InOutQuad)
                .Travel(13, 16, .08f).Travel(25, 32, -.08f)
                .Hit(16, 20, Shield, 5, HitLevel.Mid, new Vector2(4f, .6f), stun: 20, hitstop: 6, shake: .15f, radius: .14f)
                .Vector(StrikeVector.Mid).Fx(15, 21, FxKind.TrailFist);

            guard = new MoveDef("shieldbearer.guard", "Tate Guard", 36)
                .Key(9, Ready().HandN(.47f, 1.06f).Blade(47f))
                .Key(24, Ready().HandN(.47f, 1.06f).Blade(47f))
                .Key(36, Ready(), Ease.InOutQuad).Fx(6, 6, FxKind.Glint);
            guard.counterFrom = 9;
            guard.counterTo = 24;
            guard.counterFrontOnly = guard.counterLightOnly = true;
            guard.counterAnswer = thrust;

            rimAndShin = CloseString.Make(RimAndShin, "Rim and Shin", 62, new(shove, 16, 3, .08f), new(low, 37, 5, .16f));
            twiceTheBoard = CloseString.Make(TwiceTheBoard, "Twice the Board", 96, new(shove, 16, 3, .08f), new(OrderShieldbearer.Bash(), 37, 3, .14f), new(cut, 64, 7, .08f));
        }

        public override MoveDef Ability(string abilityId) => CloseString.Find(abilityId, rimAndShin, twiceTheBoard);

        public override MoveDef Select(Btn b, int fwd, int dy, bool air, Fighter self)
        {
            if (air) return null;
            switch (b)
            {
                case Btn.P: return dy < 0 ? low : fwd > 0 ? shove : thrust;
                case Btn.K: return low;
                case Btn.S:
                    if (dy > 0) return rise;
                    if (dy < 0) return low;
                    return fwd > 0 ? thrust : fwd < 0 ? guard : cut;
                default: return null;
            }
        }

        public override IEnumerable<MoveDef> Own => new[] { thrust, low, cut, rise, shove, guard };

        internal override AttackPattern[] Book(AiTuning t) => new[]
        {
            new AttackPattern("point", new AiTuning.PatternBand(3f, 1.85f, 95), new PatternStep(Btn.P)),
            new AttackPattern("shin", new AiTuning.PatternBand(3f, 1.7f, 70), new PatternStep(Btn.K)),
            new AttackPattern("crescent", new AiTuning.PatternBand(3f, 1.55f, 85), new PatternStep(Btn.S)),
            new AttackPattern("brace", new AiTuning.PatternBand(2f, 1.45f, 120), new PatternStep(Btn.S, -1)),
            new AttackPattern("check", new AiTuning.PatternBand(6f, 1.1f, 90), new PatternStep(Btn.P, 1, gate: PatternGate.Guarding)),
            // inside the spear's point he puts the shield in Kage's chest and makes room for it again
            new AttackPattern("make room", new AiTuning.PatternBand(1.5f, 1.2f, 120), new PatternStep(Btn.P, 1), new PatternStep(Btn.P, wait: t.resetWait)),
            new AttackPattern("anti-air", t.antiAir, new PatternStep(Btn.S, vertical: 1, gate: PatternGate.Airborne)),
            new AttackPattern("punish", t.opening, new PatternStep(Btn.S, gate: PatternGate.Recovering)),
            new AttackPattern("punish low", t.opening, new PatternStep(Btn.K, gate: PatternGate.Recovering)),
            new AttackPattern("wake", t.wake, new PatternStep(Btn.K, gate: PatternGate.Down)),
            new AttackPattern("wake thrust", t.wake, new PatternStep(Btn.P, gate: PatternGate.Down)),
        };
    }
}
