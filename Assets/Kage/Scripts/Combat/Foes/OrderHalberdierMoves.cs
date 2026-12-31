using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>Leave the haft inside the head harmless. The only blow that works inside it uses the other end.</summary>
    public sealed class OrderHalberdierMoves : FoeMoves
    {
        public const string Butt = "halberd.butt", Inside = "halberd.inside";
        readonly MoveDef thrust, sweep, chop, rise, butt, inside;
        static readonly HitPoint[] Edge = { HitPoint.Blade };
        static readonly HitPoint[] Shoe = { HitPoint.Hilt, HitPoint.FistF, HitPoint.Ring };        // and the arm behind the shoe

        static Pose Guard() => new Pose().Hip(0, -.12f, -4).Chest(-10).Feet(.345f, -.345f)
            .HandF(.25f, 1).Blade(23).Grip();

        static Pose Reach(float x, float y, float angle) =>
            new Pose().Hip(.1f, -.12f, -10).Chest(-20).Head(14).Feet(.345f, -.345f)
                .HandF(x, y).Blade(angle).Grip();

        static Pose Check() => new Pose().Hip(.2f, -.15f, -14).Chest(-22).Head(16).Feet(.345f, -.345f)
            .HandF(.77f, .95f).HandN(.31f, .93f).Blade(180);

        public OrderHalberdierMoves(MoveSet family) : base(family)
        {
            thrust = new MoveDef("halberd.thrust", "Long Measure", 52)
                .Key(9, Guard().HandF(-.15f, 1).Blade(3))
                .Key(16, Guard().HandF(-.21f, .98f).Blade(0))
                .Key(20, Reach(.42f, 1, 0), Ease.OutExpo).Key(25, Reach(.42f, 1, 0))
                .Key(52, Guard(), Ease.InOutQuad)
                .Hit(20, 25, Edge, 10, HitLevel.Mid, new Vector2(3.4f, .25f), stun: 21, hitstop: 6, radius: .085f)
                .Vector(StrikeVector.Thrust).Segment(.60f, 1)
                .Fx(10, 10, FxKind.Glint).Fx(17, 25, FxKind.TrailBlade).Sword();

            sweep = new MoveDef("halberd.sweep", "Clear the Road", 60)
                .Key(12, Guard().HandF(-.2f, 1.02f).Blade(153))
                .Key(20, Guard().HandF(-.15f, 1).Blade(128))
                .Key(24, Reach(.23f, .97f, 0), Ease.InCubic)
                .Key(27, Reach(.28f, .97f, 0), Ease.Linear)
                .Key(30, Reach(.22f, .97f, 0), Ease.Linear)
                .Key(41, Guard().HandF(.05f, .88f).Blade(8)).Key(60, Guard(), Ease.InOutQuad)
                .Hit(24, 30, Edge, 11, HitLevel.Mid, new Vector2(4.3f, .4f), stun: 24, hitstop: 8, heavy: true, radius: .13f)
                .Vector(StrikeVector.Mid).Segment(.47f, 1)
                .Fx(13, 13, FxKind.Glint).Fx(20, 31, FxKind.TrailBlade).Sword();

            chop = new MoveDef("halberd.chop", "Split the Stone", 68)
                .Key(14, Guard().HandF(.1f, 1.61f).Blade(125))
                .Key(23, Guard().HandF(.03f, 1.69f).Blade(134))
                .Key(28, Reach(.30f, 1.10f, 9), Ease.InCubic)
                .Key(31, Reach(.30f, 1.06f, 1), Ease.Linear)
                .Key(34, Reach(.30f, 1, -6), Ease.Linear)
                .Key(42, Reach(.20f, .86f, -19)).Key(68, Guard(), Ease.InOutQuad)
                .Hit(28, 34, Edge, 15, HitLevel.Overhead, new Vector2(3.1f, 1), stun: 30, hitstop: 10, shake: .26f,
                    knockdown: true, heavy: true, radius: .14f, postureMul: 1.65f)
                .Vector(StrikeVector.HighOverhead).Segment(.55f, 1)
                .Fx(16, 16, FxKind.Glint).Fx(24, 36, FxKind.TrailBlade).Cue(41, OrderHalberdierLook.Deck).Sword();

            // The height of this segment also tells the ledge AI where to stand below Kage.
            rise = new MoveDef("halberd.rise", "Hook the Step", 56)
                .Key(10, Guard().Hip(-.03f, -.25f).HandF(-.08f, .73f).Blade(-12))
                .Key(16, Guard().Hip(-.06f, -.28f).HandF(-.12f, .65f).Blade(-10))
                .Key(20, Reach(.2f, 1.1f, 49), Ease.InCubic)
                .Key(24, Reach(.2f, 1.17f, 56), Ease.Linear)
                .Key(27, Reach(.2f, 1.2f, 61), Ease.Linear)
                .Key(35, Guard().HandF(.13f, 1.38f).Blade(78)).Key(56, Guard(), Ease.InOutQuad)
                .Hit(20, 27, Edge, 12, HitLevel.Mid, new Vector2(3.2f, 5.4f), stun: 28, hitstop: 8,
                    shake: .19f, launch: true, heavy: true, radius: .14f)
                .Vector(StrikeVector.Upward).Segment(.50f, 1)
                .Fx(11, 11, FxKind.Glint).Fx(16, 28, FxKind.TrailBlade).Sword();

            butt = new MoveDef(Butt, "Ferrule", 40)
                .Key(10, Guard().HandF(.14f, .91f).HandN(-.2f, .91f).Blade(180))
                .Key(16, Check(), Ease.OutExpo).Key(21, Check()).Key(40, Guard(), Ease.InOutQuad)
                .Hit(16, 21, Shoe, 7, HitLevel.Mid, new Vector2(3.6f, .25f), stun: 16, hitstop: 5, radius: .135f)
                .Vector(StrikeVector.Thrust).Fx(13, 21, FxKind.TrailFist);
            inside = CloseString.Make(Inside, "Double Knock", 64, new(butt, 16, 5), new(butt, 40, 8));
        }

        public override MoveDef Select(Btn b, int fwd, int dy, bool air, Fighter self) => air ? null : b switch
        {
            Btn.S when dy > 0 => rise,
            Btn.S => fwd > 0 ? thrust : chop,
            Btn.P => sweep,
            Btn.K => butt,
            _ => null,
        };

        public override IEnumerable<MoveDef> Own => new[] { thrust, sweep, chop, rise, butt };
        public override MoveDef Ability(string id) => CloseString.Find(id, inside, butt);

        internal override AttackPattern[] Book(AiTuning t) => new[]
        {
            new AttackPattern("point", new AiTuning.PatternBand(5, 3.05f, 82) { near = 1.76f }, new PatternStep(Btn.S, 1)),
            new AttackPattern("sweep", new AiTuning.PatternBand(3, 2.83f, 90) { near = 1.22f }, new PatternStep(Btn.P)),
            new AttackPattern("chop", new AiTuning.PatternBand(2, 2.82f, 128) { near = 1.5f }, new PatternStep(Btn.S)),
            new AttackPattern("split guard", new AiTuning.PatternBand(4, 2.8f, 108) { near = 1.5f }, new PatternStep(Btn.S, gate: PatternGate.Guarding)),
            new AttackPattern("anti-air", t.antiAir, new PatternStep(Btn.S, vertical: 1, gate: PatternGate.Airborne)),
            new AttackPattern("ferrule", new AiTuning.PatternBand(3, 1.16f, 98), new PatternStep(Btn.K)),
        };
    }
}
