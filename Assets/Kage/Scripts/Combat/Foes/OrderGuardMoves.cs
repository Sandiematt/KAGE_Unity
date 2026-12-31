using System.Collections.Generic;
using UnityEngine;
using static Kage.PoseLib;

namespace Kage
{
    /// <summary>Fortress sabre drill. The near hand stays free, including on the point and the return cut.</summary>
    public sealed class OrderGuardMoves : FoeMoves
    {
        public const string Inside = "guard.inside";
        readonly MoveDef cross, lunge, low, boot, brace, inside;
        static readonly HitPoint[] Blade = { HitPoint.Blade };
        static readonly HitPoint[] Sole = { HitPoint.FootN, HitPoint.ShinN, HitPoint.KneeN };

        static Pose Cut() => new Pose().Hip(.13f, -.13f, -12f).Chest(-18f).Head(14f).Feet(.4f, -.3f)
            .HandN(.18f, 1f).HandF(.63f, 1.02f).Blade(4f);
        static Pose ReturnCut() => new Pose().Hip(.16f, -.17f, -12f).Chest(-19f).Head(14f).Feet(.42f, -.29f)
            .HandN(-.12f, .97f).HandF(.61f, .86f).Blade(12f);
        static Pose Point() => new Pose().Hip(.2f, -.18f, -14f).Chest(-22f).Head(15f).Feet(.46f, -.31f)
            .HandN(.04f, .95f).HandF(.65f, .95f).Blade(0f);
        static Pose Reap() => new Pose().Hip(.14f, -.36f, -15f).Chest(-27f).Head(19f).Feet(.49f, -.34f)
            .HandN(-.1f, .54f).HandF(.60f, .70f).Blade(-14f);
        static Pose SoleOut() => new Pose().Hip(.40f, .10f, 8f).Chest(15f).Head(-16f).FootN(.90f, 1.18f, 63f)
            .FootF(.12f, .13f).HandN(.39f, 1.16f).HandF(-.13f, .85f).Blade(191f);
        static Pose Braced() => new Pose().Hip(-.05f, -.15f, 3f).Chest(-12f).Head(5f).Feet(.35f, -.33f)
            .HandN(.42f, 1.14f).HandF(.32f, .98f).Blade(75f);

        public OrderGuardMoves(MoveSet family) : base(family)
        {
            cross = new MoveDef("guard.cross", "Cross the Gate", 60)
                .Key(12, new Pose().Hip(-.05f, -.08f, 4f).Chest(7f).Feet(.34f, -.31f).HandN(.4f, 1.23f).HandF(.08f, 1.4f).Blade(124f), Ease.OutQuad)
                .Key(16, Cut(), Ease.InCubic)
                .Key(19, Cut().Hip(.13f, -.15f, -12f).HandF(.58f, .93f).Blade(-11f), Ease.Linear)
                .Key(20, Cut().Hip(.13f, -.15f, -12f).HandF(.46f, .88f).Blade(-18f))
                .Key(29, new Pose().Hip(.05f, -.15f, -6f).Chest(-15f).Feet(.31f, -.14f).HandN(-.13f, 1.14f).HandF(.08f, .82f).Blade(-166f), Ease.OutQuad)
                .Key(36, ReturnCut(), Ease.InCubic)
                .Key(40, ReturnCut().Hip(.16f, -.16f, -12f).HandF(.47f, .95f).Blade(20f), Ease.Linear)
                .Key(60, Stance(), Ease.InOutQuad)
                .Travel(2, 16, .58f).Travel(21, 36, .57f).Travel(41, 53, .19f)
                .Hit(16, 20, Blade, 5, HitLevel.Mid, new Vector2(.6f, .2f), stun: 13, hitstop: 5, shake: .10f, radius: .075f)
                .Vector(StrikeVector.Mid).Fx(15, 20, FxKind.TrailBlade)
                .Hit(36, 40, Blade, 8, HitLevel.Mid, new Vector2(2f, .3f), stun: 19, hitstop: 7, shake: .15f, radius: .08f)
                .Vector(StrikeVector.Mid).Fx(35, 40, FxKind.TrailBlade).Sword();

            lunge = new MoveDef("guard.lunge", "Step Through", 48)
                .Key(13, new Pose().Hip(-.1f, -.16f, 5f).Chest(5f).Feet(.32f, -.36f).HandN(.33f, 1.04f).HandF(-.17f, 1.1f).Blade(5f), Ease.OutQuad)
                .Key(20, Point(), Ease.OutExpo)
                .Key(25, Point().HandF(.66f, .85f).Blade(-4f), Ease.Linear)
                .Key(48, Stance(), Ease.InOutQuad)
                .Travel(4, 20, .45f).Travel(21, 31, .08f).Travel(34, 45, -.50f)
                .Hit(20, 25, Blade, 10, HitLevel.Mid, new Vector2(3f, .5f), stun: 24, hitstop: 9, heavy: true, shake: .24f, radius: .09f)
                .Vector(StrikeVector.Thrust).Fx(19, 25, FxKind.TrailBlade).Sword();

            low = new MoveDef("guard.low", "Cut the Cord", 44)
                .Key(12, new Pose().Hip(-.05f, -.34f, -7f).Chest(-16f).Feet(.4f, -.34f).HandN(.13f, .7f).HandF(-.17f, .69f).Blade(-169f), Ease.OutQuad)
                .Key(16, Reap(), Ease.InCubic)
                .Key(19, Reap().HandF(.47f, .64f).Blade(-22f), Ease.Linear)
                .Key(21, Reap().HandF(.26f, .65f).Blade(-20f), Ease.Linear)
                .Key(44, Stance(), Ease.InOutQuad)
                .Travel(12, 17, .24f).Travel(30, 41, -.38f)
                .Hit(16, 21, Blade, 7, HitLevel.Low, new Vector2(1.6f, .2f), stun: 18, hitstop: 6, shake: .13f, radius: .085f)
                .Vector(StrikeVector.Low).Fx(15, 21, FxKind.TrailBlade).Sword();

            boot = new MoveDef("guard.boot", "Gate Boot", 36)
                .Key(12, new Pose().Hip(.13f, -.04f, 5f).Chest(7f).LegN(115f, -128f, 15f).FootF(.01f, .13f).HandN(.26f, 1.11f).HandF(-.08f, .94f).Blade(174f))
                .Key(16, SoleOut(), Ease.OutExpo)
                .Key(20, SoleOut().FootN(.94f, 1.05f, 63f).Blade(193f), Ease.Linear)
                .Key(36, Stance(), Ease.InOutQuad)
                .Travel(3, 12, .29f).Travel(13, 17, .36f).Travel(22, 34, -.58f)
                .Hit(16, 20, Sole, 6, HitLevel.Mid, new Vector2(3.8f, .55f), stun: 19, hitstop: 6, shake: .15f, radius: .11f)
                .Vector(StrikeVector.Thrust).Fx(15, 20, FxKind.TrailFootN);

            brace = new MoveDef("guard.brace", "Catch the Weight", 36)
                .Key(10, Braced()).Key(22, Braced()).Key(36, Stance(), Ease.InOutQuad)
                .Fx(6, 6, FxKind.Glint).Sword();
            brace.counterFrom = 10;
            brace.counterTo = 22;
            brace.counterFrontOnly = true;
            brace.counterAnswer = boot; // The first catch ends the stance, including against a heavy.
            inside = CloseString.Make(Inside, "Heel and Edge", 64, new(boot, 16, 3, .55f), new(low, 36, 6, .13f));
        }

        public override MoveDef Select(Btn b, int fwd, int dy, bool air, Fighter self)
        {
            if (air) return null;
            return b switch
            {
                Btn.S => dy < 0 ? low : fwd > 0 ? lunge : fwd < 0 ? brace : cross,
                Btn.P => dy < 0 ? low : fwd > 0 ? boot : cross,
                Btn.K => boot,
                _ => null,
            };
        }

        public override IEnumerable<MoveDef> Own => new[] { cross, lunge, low, boot, brace };
        public override MoveDef Ability(string id) => id == Inside ? inside : null;

        internal override AttackPattern[] Book(AiTuning t) => new[]
        {
            new AttackPattern("cross", new AiTuning.PatternBand(4f, 1.65f, 75), new PatternStep(Btn.S)),
            new AttackPattern("step through", new AiTuning.PatternBand(3f, 1.93f, 85), new PatternStep(Btn.S, 1)),
            new AttackPattern("cord", t.low, new PatternStep(Btn.S, vertical: -1)),
            new AttackPattern("boot", new AiTuning.PatternBand(2f, 1.3f, 85), new PatternStep(Btn.K)),
            new AttackPattern("brace", new AiTuning.PatternBand(1.8f, 1.42f, 130), new PatternStep(Btn.S, -1)),
            new AttackPattern("punish", t.opening, new PatternStep(Btn.S, 1, gate: PatternGate.Recovering)),
            new AttackPattern("wake", t.wake, new PatternStep(Btn.K, gate: PatternGate.Down)),
        };
    }
}
