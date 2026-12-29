using System.Collections.Generic;
using UnityEngine;
using static Kage.PoseLib;

namespace Kage
{
    /// <summary>
    /// The Order Chainthrower (id "order_chainthrower", JS ENEMIES entry): a chain-sickle soldier who keeps his distance and lashes.
    /// JS stats come from the generated tables (150 health, defence 0.04, damage 0.85, the ranged AI profile, build scale 0.98).
    /// The chain family gives him his weapon and stance; his moves are <see cref="OrderChainthrowerMoves"/>, plus his signature
    /// <see cref="SnareId"/> low ankle cast. He is drawn from sprites; <see cref="OrderChainthrowerPartSet"/> is his portrait's rig.
    /// </summary>
    public static class OrderChainthrower
    {
        public const string Id = "order_chainthrower";
        public const string SnareId = "chainthrowerSnare";
        /// <summary>His shove kick (OrderChainthrowerMoves.shove) as what gets him his chain's length back (<see cref="PushAway"/>).</summary>
        public const string ShoveId = "chainthrower.shove";
        /// <summary>
        /// Metres he strikes from (docs/foe-move-sets.md). His lash reaches further, but the AI keeps stepping back to this distance, so the
        /// longer it is, the more ground he gives to a Kage who walks at him (OrderChainthrowerMoveTests).
        /// </summary>
        public const float FightRange = 1.5f;

        static readonly HitPoint[] Blade = { HitPoint.Blade };

        static Pose P() => new Pose();

        static Pose Ready() =>
            P().Hip(0.03f, -0.11f, -5f).Chest(-12f).Head(10f).Feet(0.33f, -0.30f)
                .HandF(0.30f, 0.98f).Blade(-6f).HandN(0.20f, 0.90f, -10f);

        // Crouched, the chain hand flung out just above the deck.
        static Pose Slung() =>
            P().Hip(0.08f, -0.40f, -8f).Chest(-30f).Head(16f).FootN(0.36f, 0.13f).FootF(-0.30f, 0.15f, -28f)
                .HandN(0.50f, 0.36f, 0f).HandF(0.16f, 0.64f).Blade(-34f);

        public static CharacterDef Def()
        {
            var d = CharacterDef.FromJs(Id);
            d.partSet = Id;
            d.colors = new FighterColors(OrderPalette.Eye, Color.white, OrderPalette.SilverDark);
            d.family = "chain";
            d.moveSet = family => new OrderChainthrowerMoves(family);
            d.fightRange = FightRange;
            d.attackRate = 0.8f;        // beside others every touch of his holds Kage for them, so he lets some chances go
            d.abilities = new List<string> { SnareId, ShoveId };
            RegisterAbilities();
            CloseString.Add(d, OrderChainthrowerMoves.ReapAndBoot, 2.6);
            CloseString.Add(d, OrderChainthrowerMoves.UpAndOver, 3.4);
            return d;
        }

        /// <summary>
        /// Snare Cast: a readable overhead chain twirl followed by a long low cast along the floor that hooks Kage's ankles
        /// and drags him inward. Jump over or block low to punish the retraction.
        /// </summary>
        public static void RegisterAbilities()
        {
            // Measured from chainthrower.snare: the wheel over his head, then the sickle low along the deck. Its frames are
            // the ones it always had, and the drawing is timed to them.
            var snare = new MoveDef("chainthrower.snare", "Snare Cast", 52)
                .Key(7, P().Hip(-0.04f, -0.10f, 6f).Chest(10f).Head(-4f).Feet(0.26f, -0.30f).HandN(-0.06f, 1.62f, 20f).HandF(0.28f, 0.94f).Blade(22f), Ease.OutQuad)
                .Key(18, P().Hip(-0.06f, -0.14f, 4f).Chest(-4f).Head(4f).Feet(0.24f, -0.32f).HandN(-0.10f, 1.60f, 18f).HandF(0.24f, 0.90f).Blade(8f), Ease.InOutQuad)
                .Key(22, Slung(), Ease.OutExpo)
                .Key(29, Slung())
                .Key(40, P().Hip(0.02f, -0.30f, -4f).Chest(-18f).Head(12f).Feet(0.32f, -0.28f).HandN(0.0f, 0.70f, -10f).HandF(0.28f, 0.80f).Blade(16f), Ease.InOutQuad)
                .Key(52, Ready(), Ease.InOutQuad)
                .Chain(6, 0.48f, 128f, bow: 0.24f, spinDeg: 180f, e: Ease.OutQuad)
                .Chain(17, 0.56f, 100f, bow: 0.22f, spinDeg: 540f, e: Ease.Linear)
                .Chain(22, 1.71f, -10f, bow: 0f, spinDeg: 0f, e: Ease.OutExpo)
                .Chain(28, 1.71f, -10f, bow: 0f, spinDeg: 0f)
                .Chain(40, 0.30f, -14f, bow: 0.14f, spinDeg: 0f, e: Ease.InQuad)
                .Chain(46, 0f, 0f, bow: 0f, spinDeg: 0f, e: Ease.OutQuad)
                .Hit(22, 28, Blade, 8, HitLevel.Low, new Vector2(-3.8f, 0.6f), stun: 22, hitstop: 7, shake: 0.18f, radius: 0.10f)
                .ChainWhip(0.55f).Vector(StrikeVector.Low)
                .Gust(22, new Vector2(10.0f, -2.5f), 0.16f)
                .Fx(10, 10, FxKind.Glint).Fx(20, 29, FxKind.TrailBlade).Fx(22, 22, FxKind.Dust).Sword();

            AbilityCatalog.Register(new AbilityDef
            {
                id = SnareId,
                move = snare,
                cooldownFrames = 320,
                range = new Vector2(1.5f, 3.0f),
                chance = 0.5f,
                // not at a Kage another foe has just hit: he could do nothing about it
                when = (self, opp) => opp == null || opp.state is not (FState.Hitstun or FState.Blockstun or FState.Launched or FState.Thrown),
            });
            PushAway.Reg(ShoveId, null, 1.2f);
        }
    }
}
