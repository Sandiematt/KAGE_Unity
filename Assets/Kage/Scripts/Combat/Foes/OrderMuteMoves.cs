using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>The thrust rises from the hip. Its mirror meets it above Kage's belt.</summary>
    public sealed class OrderMuteMoves : FoeMoves
    {
        public const string Inside = "mute.inside", Cross = "mute.cross";
        public const string Vault = "mute.vault";
        readonly MoveDef cut, low, cross, inside, vault;
        static readonly HitPoint[] Edge = { HitPoint.Blade };

        static Pose Guard() => new Pose().Hip(0, -.06f, -5).Chest(-7).Feet(.305f, -.305f)
            .HandN(.37f, 1.3f).HandF(.13f, .93f).Blade(-51);
        static Pose Fall(float y, float angle) => new Pose().Hip(.14f, -.12f, -12).Chest(-17).Head(14)
            .Feet(.305f, -.305f).HandN(.09f, .98f).HandF(.67f, y).Blade(angle);
        static Pose Hem(float y, float angle) => new Pose().Hip(.19f, -.39f, -16).Chest(-24).Head(20)
            .Feet(.305f, -.305f).HandN(-.08f, .62f).HandF(.66f, y).Blade(angle);
        static Pose Rise(float y, float angle) => new Pose().Hip(.17f, -.18f, -10).Chest(-18).Head(14)
            .Feet(.305f, -.305f).HandN(.32f, 1.17f).HandF(.72f, y).Blade(angle);

        public OrderMuteMoves(MoveSet family) : base(family)
        {
            // Brake the approach on the first playback tick. The drawings plant both boots.
            cut = new MoveDef("mute.cut", "Short Measure", 40).Move(0, 1, 0f)
                .Key(12, Guard().HandF(.08f, 1.34f).Blade(89))
                .Key(16, Fall(1.15f, 9), Ease.InCubic).Key(19, Fall(1.11f, 0), Ease.Linear)
                .Key(21, Fall(1.07f, -6), Ease.Linear).Key(40, Guard(), Ease.InOutQuad)
                .Hit(16, 21, Edge, 6, HitLevel.Mid, new Vector2(1.5f, .16f), stun: 15, hitstop: 5, radius: .08f)
                .Vector(StrikeVector.Mid).Fx(4, 4, FxKind.Glint).Fx(12, 21, FxKind.TrailBlade).Sword();

            low = new MoveDef("mute.low", "Hem", 48).Move(0, 1, 0f)
                .Key(12, Guard().Hip(-.04f, -.25f, -10).HandF(-.19f, .66f).Blade(-155))
                .Key(16, Guard().Hip(.06f, -.37f, -12).HandF(.17f, .56f).Blade(-76))
                .Key(20, Hem(.54f, -12), Ease.InCubic).Key(23, Hem(.53f, -15), Ease.Linear)
                .Key(25, Hem(.52f, -17), Ease.Linear).Key(48, Guard(), Ease.InOutQuad)
                .Hit(20, 25, Edge, 8, HitLevel.Low, new Vector2(2.1f, .18f), stun: 17, hitstop: 6, radius: .095f)
                .Vector(StrikeVector.Low).Fx(8, 8, FxKind.Glint).Fx(16, 25, FxKind.TrailBlade).Sword();

            cross = new MoveDef(Cross, "Scissors", 56) { trueTime = true }.Move(0, 1, 0f)
                .Key(16, Guard().HandF(-.19f, .81f).Blade(-75))
                .Key(20, Guard().HandF(.11f, .79f).Blade(-37))
                .Key(24, Rise(.90f, 21), Ease.InCubic).Key(27, Rise(.92f, 27), Ease.Linear)
                .Key(29, Rise(.94f, 31), Ease.Linear).Key(36, Guard().HandF(.42f, 1.28f).Blade(69))
                .Key(56, Guard(), Ease.InOutQuad)
                .Hit(24, 29, Edge, 6, HitLevel.Mid, new Vector2(.8f, .32f), stun: 17, hitstop: 6, radius: .09f)
                .Vector(StrikeVector.Upward).Fx(12, 12, FxKind.Glint).Fx(20, 29, FxKind.TrailBlade).Sword();

            inside = CloseString.Make(Inside, "Two Stitches", 62, new(cut, 16, 4), new(low, 38, 6))
                .Move(0, 1, 0f).Fx(4, 4, FxKind.Glint);
            vault = new MoveDef(Vault, "Over the Wall", 28)
                .Key(4, Guard().Hip(0, -.23f))
                .Key(13, Guard().FootN(.32f, .62f).FootF(-.28f, .42f).HandF(-.17f, 1.36f).Blade(-159))
                .Key(23, Guard().Hip(0, -.19f)).Key(28, Guard())
                .Vault(4, 23, 1.14f, 2.04f, .85f, .22f).NoPush(4, 22).Sword();
        }

        public override MoveDef Select(Btn b, int fwd, int dy, bool air, Fighter self) => air ? null : b switch
        {
            Btn.X when self?.ctx?.Engagement.Crossing(self) == true => cross,
            Btn.X when AIInputSource.Of(self)?.Vaults == true => vault,
            Btn.K => low,
            Btn.S or Btn.P => dy < 0 ? low : cut,
            _ => null,
        };

        public override IEnumerable<MoveDef> Own => new[] { cut, low, cross, vault };
        public override MoveDef Ability(string id) => id == Inside ? inside : null;

        internal override AttackPattern[] Book(AiTuning t) => new[]
        {
            new AttackPattern("short measure", new AiTuning.PatternBand(5, 1.57f, 53), new PatternStep(Btn.S)),
            new AttackPattern("hem", new AiTuning.PatternBand(3, 1.55f, 82), new PatternStep(Btn.K)),
            new AttackPattern("under guard", new AiTuning.PatternBand(4, 1.54f, 95), new PatternStep(Btn.K, gate: PatternGate.Guarding)),
        };
    }
}
