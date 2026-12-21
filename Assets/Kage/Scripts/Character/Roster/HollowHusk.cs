using System.Collections.Generic;
using UnityEngine;
using static Kage.PoseLib;

namespace Kage
{
    /// <summary>
    /// The Hollow Husk (id "hollow_husk", JS ENEMIES entry, SAN-112): the heavy Hollow, a fists brute in the last wave of Stretch IV. JS
    /// stats come from the generated tables (270 health, defence 0.1, damage 1.15, speed 0.88, the heavy AI profile, build scale 1.16).
    /// It fights with the fists family's move set (<c>iron_fists</c>, the heavy fists, ADR-0006) plus its signature <see cref="SlamId"/>
    /// overhead ground smash. The <see cref="CharacterFlags.Armour"/> flag and a mass of 2.5 are Unity values from the spec (the JS Husk is only "slow and hard to
    /// stagger"): light hits land without a flinch or a push, heavy hits and a guard-break stagger it, and the same blow moves it less than
    /// half as far as a Footman. Its look is <see cref="HollowHuskPartSet"/>, cut from the owner's SVG in the shared <see cref="HollowArt"/> tones.
    /// </summary>
    public static class HollowHusk
    {
        public const string Id = "hollow_husk";
        public const string SlamId = "huskSlam";

        static readonly HitPoint[] BothFists = { HitPoint.Fist, HitPoint.FistF };

        static Pose P() => new Pose();

        static Pose Guard() => FistGuard(Stance());

        public static CharacterDef Def()
        {
            var d = CharacterDef.FromJs(Id);
            d.partSet = Id;
            d.colors = new FighterColors(HollowPalette.Glow, HollowPalette.Eye, HollowPalette.VioletDeep);
            d.family = WeaponFamilies.Fists;
            d.flags |= CharacterFlags.Armour;
            d.mass = 2.5f;
            d.abilities = new List<string> { SlamId };
            RegisterAbilities();
            return d;
        }

        /// <summary>
        /// Hollow Slam: hoists both iron fists overhead with a glint tell and drives them down in an armoured overhead smash,
        /// leaving a 27-frame punish window when dodged or parried.
        /// </summary>
        public static void RegisterAbilities()
        {
            var slam = new MoveDef("husk.slam", "Hollow Slam", 60)
                .Key(8, P().Hip(-0.04f, -0.14f, 6f).Chest(14f).Head(-6f).Feet(0.30f, -0.32f).HandN(0.14f, 1.56f, 45f).HandF(0.06f, 1.50f, 45f), Ease.OutQuad)
                .Key(18, P().Hip(-0.08f, -0.06f, 10f).Chest(22f).Head(-10f).Feet(0.28f, -0.32f).HandN(0.06f, 1.86f, 65f).HandF(-0.02f, 1.80f, 65f), Ease.InOutQuad)
                .Key(24, P().Hip(-0.06f, -0.08f, 8f).Chest(20f).Head(-8f).Feet(0.30f, -0.32f).HandN(0.08f, 1.82f, 60f).HandF(0.00f, 1.76f, 60f))
                .Key(29, P().Hip(0.12f, -0.44f, -10f).Chest(-42f).Head(20f).FootN(0.40f, 0.13f).FootF(-0.28f, 0.15f, -26f).HandN(0.72f, 0.24f, -40f).HandF(0.62f, 0.22f, -40f), Ease.InCubic)
                .Key(37, P().Hip(0.12f, -0.44f, -10f).Chest(-42f).Head(20f).FootN(0.40f, 0.13f).FootF(-0.28f, 0.15f, -26f).HandN(0.70f, 0.22f, -40f).HandF(0.60f, 0.20f, -40f))
                .Key(48, P().Hip(0.04f, -0.24f, -4f).Chest(-20f).Head(10f).Feet(0.34f, -0.30f).HandN(0.38f, 0.86f, 10f).HandF(0.28f, 0.82f, 10f), Ease.InOutQuad)
                .Key(60, Guard(), Ease.InOutQuad)
                .Move(20, 28, 2.2f)
                .Hit(28, 33, BothFists, 14, HitLevel.Overhead, new Vector2(2.2f, -2.6f), stun: 28, hitstop: 10, shake: 0.38f, knockdown: true, otg: true, heavy: true, radius: 0.16f, postureMul: 1.8f)
                .Vector(StrikeVector.HighOverhead)
                .Armour(6, 30)
                .Fx(12, 12, FxKind.Glint).Fx(24, 33, FxKind.TrailFist).Fx(29, 29, FxKind.Shockwave).Fx(29, 29, FxKind.Dust);

            AbilityCatalog.Register(new AbilityDef
            {
                id = SlamId,
                move = slam,
                cooldownFrames = 240,
                range = new Vector2(0f, 1.5f),
                chance = 0.45f,
            });
        }
    }
}
