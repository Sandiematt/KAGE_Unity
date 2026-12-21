using System.Collections.Generic;
using UnityEngine;
using static Kage.PoseLib;

namespace Kage
{
    /// <summary>
    /// The Order Chainthrower (id "order_chainthrower", JS ENEMIES entry): a chain-sickle soldier who keeps mid range and lashes.
    /// JS stats come from the generated tables (150 health, defence 0.04, damage 0.85, the ranged AI profile, build scale 0.98).
    /// He fights with the chain family's move set (<c>chain_hook</c>, JS base Yamigama) at full move rate plus his signature
    /// <see cref="SnareId"/> low ankle cast. His look is <see cref="OrderChainthrowerPartSet"/> in the shared <see cref="OrderPalette"/>.
    /// </summary>
    public static class OrderChainthrower
    {
        public const string Id = "order_chainthrower";
        public const string SnareId = "chainthrowerSnare";

        static readonly HitPoint[] Blade = { HitPoint.Blade };

        static Pose P() => new Pose();

        static Pose ChainGuard() =>
            P().Hip(0.03f, -0.11f, -5f).Chest(-14f).Head(10f).Feet(0.33f, -0.30f)
                .HandF(0.34f, 0.98f).Blade(32f).HandN(0.02f, 0.94f, -10f);

        public static CharacterDef Def()
        {
            var d = CharacterDef.FromJs(Id);
            d.partSet = Id;
            d.colors = new FighterColors(OrderPalette.Eye, Color.white, OrderPalette.SilverDark);
            d.family = "chain";
            d.abilities = new List<string> { SnareId };
            RegisterAbilities();
            return d;
        }

        /// <summary>
        /// Snare Cast: a readable overhead chain twirl followed by a long low cast along the floor that hooks Kage's ankles
        /// and drags him inward. Jump over or block low to punish the 24-frame retraction.
        /// </summary>
        public static void RegisterAbilities()
        {
            var snare = new MoveDef("chainthrower.snare", "Snare Cast", 52)
                .Key(7, P().Hip(-0.04f, -0.10f, 6f).Chest(10f).Head(-4f).Feet(0.26f, -0.30f).HandN(-0.06f, 1.46f, 20f).HandF(0.28f, 0.94f).Blade(22f), Ease.OutQuad)
                .Key(16, P().Hip(-0.06f, -0.22f, 4f).Chest(-4f).Head(4f).Feet(0.24f, -0.32f).HandN(-0.14f, 1.38f, 18f).HandF(0.24f, 0.84f).Blade(8f), Ease.InOutQuad)
                .Key(22, P().Hip(0.08f, -0.38f, -8f).Chest(-30f).Head(16f).FootN(0.36f, 0.13f).FootF(-0.30f, 0.15f, -28f).HandN(0.46f, 0.44f, 0f).HandF(0.16f, 0.64f).Blade(-34f), Ease.OutExpo)
                .Key(29, P().Hip(0.08f, -0.38f, -8f).Chest(-30f).Head(16f).FootN(0.36f, 0.13f).FootF(-0.30f, 0.15f, -28f).HandN(0.44f, 0.44f, 0f).HandF(0.16f, 0.64f).Blade(-34f))
                .Key(40, P().Hip(0.02f, -0.20f, -4f).Chest(-16f).Head(10f).Feet(0.32f, -0.28f).HandN(-0.04f, 0.82f, -10f).HandF(0.28f, 0.88f).Blade(16f), Ease.InOutQuad)
                .Key(52, ChainGuard(), Ease.InOutQuad)
                .Chain(6, 0.48f, 128f, bow: 0.24f, spinDeg: 180f, e: Ease.OutQuad)
                .Chain(15, 0.56f, 136f, bow: 0.22f, spinDeg: 360f, e: Ease.OutQuad)
                .Chain(22, 1.75f, -6f, bow: 0f, spinDeg: 0f, e: Ease.OutExpo)
                .Chain(28, 1.75f, -2f, bow: 0f, spinDeg: 0f)
                .Chain(38, 0.30f, -14f, bow: 0.14f, spinDeg: 0f, e: Ease.InQuad)
                .Chain(44, 0f, 0f, bow: 0f, spinDeg: 0f, e: Ease.OutQuad)
                .Hit(22, 28, Blade, 8, HitLevel.Low, new Vector2(-3.8f, 0.6f), stun: 22, hitstop: 7, shake: 0.18f, radius: 0.10f)
                .ChainWhip(0.55f).Vector(StrikeVector.Low)
                .Gust(22, new Vector2(10.0f, -2.5f), 0.16f)
                .Fx(10, 10, FxKind.Glint).Fx(20, 29, FxKind.TrailBlade).Fx(22, 22, FxKind.Dust).Sword();

            AbilityCatalog.Register(new AbilityDef
            {
                id = SnareId,
                move = snare,
                cooldownFrames = 240,
                range = new Vector2(1.5f, 3.0f),
                chance = 0.5f,
            });
        }
    }
}
