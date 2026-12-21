using System.Collections.Generic;
using UnityEngine;
using static Kage.PoseLib;

namespace Kage
{
    /// <summary>
    /// The Order Ironclad (id "order_ironclad", JS ENEMIES entry, SAN-100): a heavily armoured Order raider with a cleaver. JS stats come
    /// from the generated tables (280 health, defence 0.14, damage 1.15, speed 0.9, the heavy AI profile, build scale 1.14). It fights
    /// with the cleaver family's move set (<c>raider_cleaver</c>) plus its signature <see cref="SunderId"/> overhead chop.
    /// <see cref="CharacterFlags.Armour"/> and a mass of 2 are Unity additions (the JS foe has no
    /// <c>heavyArmor</c>; the spec asks for both): light hits land without a flinch or a push, heavy hits and a guard-break stagger it,
    /// and the same blow moves it half as far as Kage. Its look is <see cref="OrderIroncladPartSet"/>.
    /// </summary>
    public static class OrderIronclad
    {
        public const string Id = "order_ironclad";
        public const string SunderId = "ironcladSunder";

        static readonly HitPoint[] Blade = { HitPoint.Blade };

        static Pose P() => new Pose();

        static Pose CleaverGuard() =>
            P().Hip(0.03f, -0.14f, -5f).Chest(-14f).Head(10f).Feet(0.36f, -0.34f)
                .HandF(0.24f, 0.94f).Blade(52f).Grip();

        public static CharacterDef Def()
        {
            var d = CharacterDef.FromJs(Id);
            d.partSet = Id;
            d.colors = new FighterColors(OrderPalette.Eye, Color.white, OrderPalette.SilverDark);
            d.family = WeaponFamilies.Cleaver;
            d.flags |= CharacterFlags.Armour;
            d.mass = 2f;
            d.abilities = new List<string> { SunderId };
            RegisterAbilities();
            return d;
        }

        /// <summary>
        /// Ironclad Sunder: a braced, armoured two-handed overhead cleaver chop with a clear glint tell and heavy posture damage,
        /// leaving a 25-frame punish window on whiff or parry.
        /// </summary>
        public static void RegisterAbilities()
        {
            var sunder = new MoveDef("ironclad.sunder", "Ironclad Sunder", 58)
                .Key(8, P().Hip(-0.04f, -0.12f, 6f).Chest(14f).Head(-6f).Feet(0.30f, -0.32f).HandF(0.02f, 1.54f).Blade(116f).Grip(), Ease.OutQuad)
                .Key(18, P().Hip(-0.08f, -0.04f, 10f).Chest(24f).Head(-12f).Feet(0.28f, -0.32f).HandF(-0.08f, 1.86f).Blade(134f).Grip(), Ease.InOutQuad)
                .Key(24, P().Hip(-0.06f, -0.06f, 8f).Chest(22f).Head(-10f).Feet(0.30f, -0.32f).HandF(-0.04f, 1.82f).Blade(130f).Grip())
                .Key(29, P().Hip(0.14f, -0.26f, -12f).Chest(-38f).Head(18f).FootN(0.42f, 0.13f).FootF(-0.28f, 0.15f, -25f).HandF(0.56f, 0.48f).Blade(-40f).Grip(), Ease.InCubic)
                .Key(36, P().Hip(0.14f, -0.28f, -12f).Chest(-40f).Head(18f).FootN(0.42f, 0.13f).FootF(-0.28f, 0.15f, -25f).HandF(0.54f, 0.44f).Blade(-44f).Grip())
                .Key(46, P().Hip(0.06f, -0.20f, -6f).Chest(-22f).Head(12f).Feet(0.36f, -0.32f).HandF(0.36f, 0.78f).Blade(12f).Grip(), Ease.InOutQuad)
                .Key(58, CleaverGuard(), Ease.InOutQuad)
                .Move(22, 29, 2.8f)
                .Hit(28, 33, Blade, 15, HitLevel.Overhead, new Vector2(2.4f, -2.4f), stun: 30, hitstop: 10, shake: 0.38f, knockdown: true, heavy: true, radius: 0.11f, postureMul: 2.2f)
                .Vector(StrikeVector.HighOverhead).Segment(0.05f, 1f)
                .Armour(6, 30)
                .Gust(28, new Vector2(10.5f, -7.5f), 0.18f)
                .Fx(14, 14, FxKind.Glint).Fx(26, 34, FxKind.TrailBlade).Fx(29, 29, FxKind.Shockwave).Fx(26, 26, FxKind.Dust).Sword();

            AbilityCatalog.Register(new AbilityDef
            {
                id = SunderId,
                move = sunder,
                cooldownFrames = 240,
                range = new Vector2(0.4f, 2.0f),
                chance = 0.45f,
            });
        }
    }
}
