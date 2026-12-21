using System.Collections.Generic;
using UnityEngine;
using static Kage.PoseLib;

namespace Kage
{
    /// <summary>
    /// The Order Shieldbearer (id "order_shieldbearer", JS ENEMIES entry, SAN-98): a spear-and-shield Order sentinel. JS stats come
    /// from the generated tables (220 health, defence 0.12, damage 1, speed 1, the defensive AI profile, build scale 1.06). He fights
    /// with the spear family's move set (<c>sentinel_spear</c>, JS base Mizuchi) plus his signature <see cref="BashId"/> shield ram. His shield is
    /// part of his look (<see cref="OrderShieldbearerPartSet"/>) and of his data: <see cref="CharacterFlags.FrontalArmour"/>, so light
    /// hits from the front land their damage without a flinch, while a hit from behind, a heavy hit or any hit after a guard-break
    /// flinches him (<c>Fighter.Armour.cs</c>, ADR-0004). The JS foe has no such flag; the shield is its tip ("the shield turns every
    /// cut") made a rule.
    /// </summary>
    public static class OrderShieldbearer
    {
        public const string Id = "order_shieldbearer";
        public const string BashId = "shieldbearerBash";

        static readonly HitPoint[] ShieldArm = { HitPoint.Fist };

        static Pose P() => new Pose();

        static Pose SpearGuard() =>
            P().Hip(0.02f, -0.12f, -4f).Chest(-10f).Head(8f).Feet(0.34f, -0.32f)
                .HandF(0.32f, 1.00f).Blade(18f).Grip();

        public static CharacterDef Def()
        {
            var d = CharacterDef.FromJs(Id);
            d.partSet = Id;
            d.colors = new FighterColors(OrderPalette.Eye, Color.white, OrderPalette.SilverDark);
            d.family = WeaponFamilies.Spear;
            d.flags |= CharacterFlags.FrontalArmour;
            d.mass = 1.25f;             // armoured, with a plank shield on one arm: a little harder to shove than Kage
            d.abilities = new List<string> { BashId };
            RegisterAbilities();
            return d;
        }

        /// <summary>
        /// Shield Bash: braces behind the plank shield on the near forearm and rams forward to shove a crowding Kage back
        /// to spear spacing. Armoured during the brace; punishable on whiff or dodge.
        /// </summary>
        public static void RegisterAbilities()
        {
            var bash = new MoveDef("shieldbearer.bash", "Shield Bash", 46)
                .Key(7, P().Hip(-0.06f, -0.18f, 6f).Chest(4f).Head(-2f).Feet(0.26f, -0.34f).HandN(0.10f, 1.06f, 24f).HandF(0.16f, 0.96f).Blade(36f), Ease.OutQuad)
                .Key(14, P().Hip(-0.08f, -0.20f, 8f).Chest(6f).Head(-4f).Feet(0.24f, -0.36f).HandN(0.08f, 1.08f, 28f).HandF(0.14f, 0.94f).Blade(42f))
                .Key(19, P().Hip(0.14f, -0.16f, -12f).Chest(-24f).Head(12f).Feet(0.42f, -0.28f).HandN(0.60f, 1.12f, 6f).HandF(0.20f, 0.92f).Blade(24f), Ease.OutExpo)
                .Key(26, P().Hip(0.14f, -0.16f, -12f).Chest(-24f).Head(12f).Feet(0.42f, -0.28f).HandN(0.58f, 1.10f, 6f).HandF(0.20f, 0.92f).Blade(24f))
                .Key(46, SpearGuard(), Ease.InOutQuad)
                .Move(13, 21, 3.8f)
                .Hit(18, 24, ShieldArm, 9, HitLevel.Mid, new Vector2(4.6f, 0.8f), stun: 22, hitstop: 8, shake: 0.24f, heavy: true, radius: 0.16f, postureMul: 2.0f)
                .Vector(StrikeVector.Mid)
                .Armour(4, 22)
                .Fx(8, 8, FxKind.Glint).Fx(14, 14, FxKind.Dust).Fx(17, 25, FxKind.TrailFist);

            AbilityCatalog.Register(new AbilityDef
            {
                id = BashId,
                move = bash,
                cooldownFrames = 210,
                range = new Vector2(0f, 1.35f),
                chance = 0.5f,
            });
        }
    }
}
