using System.Collections.Generic;
using UnityEngine;
using static Kage.OrderShieldbearerMoves;

namespace Kage
{
    /// <summary>
    /// The Order Shieldbearer (id "order_shieldbearer", JS ENEMIES entry, SAN-98): a spear-and-shield Order sentinel. JS stats come
    /// from the generated tables (220 health, defence 0.12, damage 1, speed 1, the defensive AI profile, build scale 1.06). He fights
    /// with his own spear drill (<c>sentinel_spear</c>, JS base Mizuchi) plus his signature <see cref="BashId"/> shield ram. His shield is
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

        public static CharacterDef Def()
        {
            var d = CharacterDef.FromJs(Id);
            d.partSet = Id;
            d.colors = new FighterColors(OrderPalette.Eye, Color.white, OrderPalette.SilverDark);
            d.family = WeaponFamilies.Spear;
            d.moveSet = family => new OrderShieldbearerMoves(family);
            d.flags |= CharacterFlags.FrontalArmour;
            d.mass = 1.25f;             // armoured, with a plank shield on one arm: a little harder to shove than Kage
            d.abilities = new List<string> { BashId };
            RegisterAbilities();
            CloseString.Add(d, OrderShieldbearerMoves.RimAndShin, 2.6);
            CloseString.Add(d, OrderShieldbearerMoves.TwiceTheBoard, 3.8);
            return d;
        }

        /// <summary>
        /// Shield Bash: braces behind the plank shield on the near forearm and rams forward to shove a crowding Kage back
        /// to spear spacing. Only the shield protects him. A rear hit interrupts even the brace.
        /// </summary>
        public static void RegisterAbilities()
        {
            // and a Kage who crowds the shield is shoved off it (PushAway)
            PushAway.Mark(AbilityCatalog.Register(new AbilityDef
            {
                id = BashId,
                move = Bash(),
                cooldownFrames = 300,
                range = new Vector2(0f, 1.35f),
                chance = 0.45f,
            }));
        }

        internal static MoveDef Bash() => new MoveDef("shieldbearer.bash", "Shield Bash", 46)
                .Key(7, Ready().Hip(-.06f, -.18f, 6f).Chest(4f).HandN(.22f, 1.06f).HandF(-.12f, .86f).Blade(121f), Ease.OutQuad)
                .Key(14, Ready().Hip(-.08f, -.20f, 8f).Chest(6f).HandN(.20f, 1.08f).HandF(-.14f, .86f).Blade(121f))
                .Key(18, Ram().Blade(112f), Ease.OutExpo).Key(24, Ram().Blade(108f))
                .Key(46, Ready(), Ease.InOutQuad)
                .Travel(15, 18, .12f).Travel(29, 37, -.10f)
                .Hit(18, 24, ShieldArm, 6, HitLevel.Mid, new Vector2(4.6f, 0.8f), stun: 22, hitstop: 8, shake: 0.24f, heavy: true, radius: 0.16f, postureMul: 2.0f)
                .Vector(StrikeVector.Mid)
                .Fx(8, 8, FxKind.Glint).Fx(14, 14, FxKind.Dust).Fx(17, 25, FxKind.TrailFist);
    }
}
