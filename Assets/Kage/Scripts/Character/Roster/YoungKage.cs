using Kage.Rules;

namespace Kage
{
    /// <summary>
    /// Young Kage (id "young_kage", SAN-158): the player in the Interlude spar, a fixed character (JS <c>SPAR.kage</c>, Logic.youngKage). He
    /// ignores the player's loadout, gear, level and perks: 260 JS health, no defence, damage ×1, no perks, the bokken at level 1, a training
    /// gi and a headband (<see cref="YoungPartSet"/>), and a smaller build (JS build scale 0.86). He is the player (no AI profile) but has
    /// neither the rage art nor the kunai: a friendly bout with wooden swords.
    /// </summary>
    public static class YoungKage
    {
        public const string Id = "young_kage";

        public static CharacterDef Def()
        {
            var k = JsTables.Spar.Kage;
            return new CharacterDef
            {
                id = Id,
                displayName = "KAGE",
                title = "影",
                jsHealth = k.Hp,
                healthMul = HealthTuning.MulOf(Id),
                defense = 0f,
                damageMul = 1f,
                speedMul = 1f,
                perks = default,
                bodyScale = k.Build != null ? (float)k.Build.Scale : 1f,
                partSet = Id,
                hairstyle = Hairstyles.Default,
                armor = k.Armor,                     // "training": drawn by the part set, never by the armour layer
                colors = new FighterColors(Palette.Trim, UnityEngine.Color.white, Palette.TrimDeep),
                family = WeaponFamilies.FamilyIdOf(k.Weapon) ?? WeaponFamilies.Katana,
                weaponId = k.Weapon,
                weaponLevel = 1,
                aiProfile = null,
                flags = CharacterFlags.None,
            };
        }
    }
}
