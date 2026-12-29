using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The Order Ironclad (id "order_ironclad", JS ENEMIES entry, SAN-100): a heavily armoured Order raider with a two-handed war
    /// hammer. JS stats come from the generated tables (280 health, defence 0.14, damage 1.15, speed 0.9, the heavy AI profile, build scale
    /// 1.14). His weapon is still the cleaver family's <c>raider_cleaver</c>, which gives him his grip and stance, but he fights with moves of
    /// his own (<see cref="OrderIroncladMoves"/>) plus his signature <see cref="SunderId"/>.
    /// <see cref="CharacterFlags.Armour"/> and a mass of 2 are Unity additions (the JS foe has no
    /// <c>heavyArmor</c>; the spec asks for both): light hits land without a flinch or a push, heavy hits and a guard-break stagger it,
    /// and the same blow moves it half as far as Kage. Its look is <see cref="OrderIroncladPartSet"/>.
    /// </summary>
    public static class OrderIronclad
    {
        public const string Id = "order_ironclad";
        public const string SunderId = "ironcladSunder";
        /// <summary>His boot (OrderIroncladMoves.kick) as his shove (<see cref="PushAway"/>).</summary>
        public const string BootId = "ironclad.kick";

        public static CharacterDef Def()
        {
            var d = CharacterDef.FromJs(Id);
            d.partSet = Id;
            d.colors = new FighterColors(OrderPalette.Eye, Color.white, OrderPalette.SilverDark);
            d.family = WeaponFamilies.Cleaver;
            d.moveSet = family => new OrderIroncladMoves(family);
            d.flags |= CharacterFlags.Armour;
            d.oneButtonGuard = 0.6f;
            d.mass = 2f;
            d.abilities = new List<string> { SunderId, BootId };
            RegisterAbilities();
            CloseString.Add(d, OrderIroncladMoves.BootAndHaul, 3.0);
            CloseString.Add(d, OrderIroncladMoves.HaftAndHammer, 4.0);
            return d;
        }

        /// <summary>
        /// Ironclad Sunder: a braced, armoured two-handed overhead hammer blow with a clear glint tell and heavy posture damage,
        /// leaving a 25-frame punish window on whiff or parry (<see cref="OrderIroncladMoves.Sunder"/>).
        /// </summary>
        public static void RegisterAbilities()
        {
            AbilityCatalog.Register(new AbilityDef
            {
                id = SunderId,
                move = OrderIroncladMoves.Sunder(),
                cooldownFrames = 240,
                range = new Vector2(0.4f, 2.0f),
                chance = 0.45f,
            });
            PushAway.Reg(BootId, null, 1.2f);
        }
    }
}
