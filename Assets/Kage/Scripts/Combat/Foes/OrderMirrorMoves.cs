using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>The mirror goes down when he commits his sword. Only the flash precedes a step.</summary>
    public sealed class OrderMirrorMoves : FoeMoves
    {
        public const string Inside = "mirror.inside", Dash = "mirror.dash", Bash = "mirror.bash";
        readonly MoveDef pair, bash, low, dash, spin, inside;
        static readonly HitPoint[] Edge = { HitPoint.Blade };
        static readonly HitPoint[] Rim = { HitPoint.Fist, HitPoint.Ring };        // and the arm behind the rim

        static Pose Ready() => new Pose().Hip(0, -.08f, -6).Chest(-7).Feet(.365f, -.365f)
            .HandN(.46f, 1.16f).HandF(.06f, .87f).Blade(-57);
        static Pose Cut(float x, float y, float aim) => Ready().Hip(.14f, -.12f, -12).Chest(-17)
            .HandN(.13f, 1f).HandF(x, y).Blade(aim);
        static Pose Knock() => Ready().Hip(.23f, -.14f, -15).Chest(-25).Head(17)
            .HandN(.82f, 1.1f).HandF(-.07f, .81f).Blade(-73);
        static Pose Under(float y, float aim) => Ready().Hip(.19f, -.39f, -16).Chest(-24).Head(20)
            .HandN(.38f, .97f).HandF(.66f, y).Blade(aim);
        static Pose Point() => Ready().Hip(.17f, -.18f, -14).Chest(-20).Head(15)
            .HandN(.05f, .93f).HandF(.74f, 1.03f).Blade(0);
        static Pose Wheel(float y, float aim) => Ready().Hip(.16f, -.12f, -12).Chest(-19).Head(14)
            .HandN(-.08f, 1f).HandF(.73f, y).Blade(aim);

        public OrderMirrorMoves(MoveSet family) : base(family)
        {
            pair = new MoveDef("mirror.pair", "Both Ways", 76).Move(0, 1, 0f)
                .Key(16, Ready().HandF(.14f, 1.42f).Blade(93))
                .Key(20, Cut(.67f, 1.13f, 10), Ease.InCubic).Key(23, Cut(.67f, 1.11f, 3), Ease.Linear)
                .Key(25, Cut(.67f, 1.09f, -2), Ease.Linear)
                .Key(36, Ready().HandF(.04f, .77f).Blade(-66)).Key(40, Ready().HandF(.20f, .79f).Blade(-48))
                .Key(44, Cut(.68f, .95f, 10), Ease.InCubic).Key(47, Cut(.68f, .97f, 16), Ease.Linear)
                .Key(49, Cut(.68f, .99f, 20), Ease.Linear).Key(56, Ready().HandF(.38f, 1.24f).Blade(70))
                .Key(76, Ready(), Ease.InOutQuad)
                .Hit(20, 25, Edge, 5, HitLevel.Mid, new Vector2(.65f, .1f), stun: 13, radius: .08f)
                .Vector(StrikeVector.Mid)
                .Hit(44, 49, Edge, 6, HitLevel.Mid, new Vector2(2, .24f), stun: 16, radius: .08f)
                .Vector(StrikeVector.Upward)
                .Fx(8, 8, FxKind.Glint).Fx(16, 25, FxKind.TrailBlade)
                .Fx(32, 32, FxKind.Glint).Fx(40, 49, FxKind.TrailBlade).Sword();

            bash = new MoveDef(Bash, "Bronze Knock", 44).Move(0, 1, 0f)
                .Key(12, Ready().HandN(.24f, 1.14f).HandF(-.21f, .84f).Blade(-86))
                .Key(16, Knock(), Ease.InCubic).Key(21, Knock()).Key(44, Ready(), Ease.InOutQuad)
                .Hit(16, 21, Rim, 7, HitLevel.Mid, new Vector2(2.8f, .24f), stun: 16, radius: .14f)
                .Vector(StrikeVector.Thrust).Fx(4, 4, FxKind.Glint).Fx(13, 21, FxKind.TrailFist);

            low = new MoveDef("mirror.low", "Under Glass", 56).Move(0, 1, 0f)
                .Key(16, Ready().Hip(-.03f, -.28f, -12).HandF(-.22f, .61f).Blade(-145))
                .Key(20, Ready().Hip(.06f, -.37f, -12).HandF(.14f, .54f).Blade(-81))
                .Key(24, Under(.54f, -12), Ease.InCubic).Key(27, Under(.53f, -15), Ease.Linear)
                .Key(29, Under(.52f, -17), Ease.Linear).Key(56, Ready(), Ease.InOutQuad)
                .Hit(24, 29, Edge, 7, HitLevel.Low, new Vector2(2, .18f), stun: 17, hitstop: 6, radius: .095f)
                .Vector(StrikeVector.Low).Fx(12, 12, FxKind.Glint).Fx(20, 29, FxKind.TrailBlade).Sword();

            dash = new MoveDef(Dash, "Last Light", 64).Move(0, 1, 0f)
                .Key(14, Ready().HandN(.61f, 1.24f).HandF(-.26f, 1f).Blade(3))
                .Key(20, Ready().Hip(-.06f, -.2f, -11).HandF(-.25f, 1f).Blade(1))
                .Key(28, Point(), Ease.InCubic).Key(33, Point()).Key(64, Ready(), Ease.InOutQuad)
                .Travel(19, 26, 1.04f)
                .Hit(28, 33, Edge, 9, HitLevel.Mid, new Vector2(3.1f, .28f), stun: 19, hitstop: 7)
                .Vector(StrikeVector.Thrust).Fx(11, 11, FxKind.Glint)
                .Fx(19, 26, FxKind.AfterImage).Fx(23, 33, FxKind.TrailBlade).Sword();

            spin = new MoveDef("mirror.spin", "Full Circle", 72).Move(0, 1, 0f)
                .Key(12, Ready().HandF(.23f, .91f).Blade(-112))
                .Key(20, Ready().HandN(-.25f, 1f).HandF(-.52f, 1.02f).Blade(-180))
                .Key(28, Ready().HandN(-.34f, 1f).HandF(.04f, 1.09f).Blade(-77))
                .Key(32, Wheel(1.11f, 3), Ease.InCubic).Key(35, Wheel(1.1f, 0), Ease.Linear)
                .Key(37, Wheel(1.09f, -2), Ease.Linear).Key(48, Ready().HandF(.29f, .98f).Blade(-68))
                .Key(72, Ready(), Ease.InOutQuad)
                .Hit(32, 37, Edge, 10, HitLevel.Mid, new Vector2(3.6f, .36f), stun: 21, hitstop: 8, heavy: true)
                .Vector(StrikeVector.Mid).Fx(20, 20, FxKind.Glint).Fx(24, 39, FxKind.TrailBlade).Sword();

            inside = CloseString.Make(Inside, "Knock Twice", 64, new(bash, 16, 4), new(bash, 40, 6))
                .Move(0, 1, 0f).Fx(4, 4, FxKind.Glint);
        }

        public override MoveDef Select(Btn b, int fwd, int dy, bool air, Fighter self) => air ? null : b switch
        {
            Btn.S when dy < 0 => low,
            Btn.S => fwd > 0 ? dash : pair,
            Btn.P => spin,
            Btn.K => bash,
            _ => null,
        };
        public override IEnumerable<MoveDef> Own => new[] { pair, bash, low, dash, spin };
        public override MoveDef Ability(string id) => CloseString.Find(id, inside, bash);
        internal override AttackPattern[] Book(AiTuning t) => new[]
        {
            new AttackPattern("both ways", new AiTuning.PatternBand(5, 1.54f, 88), new PatternStep(Btn.S)),
            new AttackPattern("bronze knock", new AiTuning.PatternBand(3, 1.03f, 86), new PatternStep(Btn.K)),
            new AttackPattern("under glass", new AiTuning.PatternBand(3, 1.52f, 95), new PatternStep(Btn.S, vertical: -1)),
            new AttackPattern("last light", new AiTuning.PatternBand(4, 2.62f, 150) { near = 1.78f }, new PatternStep(Btn.S, 1)),
            new AttackPattern("full circle", new AiTuning.PatternBand(2, 1.62f, 132), new PatternStep(Btn.P)),
        };
    }
}
