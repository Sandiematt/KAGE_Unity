using UnityEngine;

namespace Kage
{
    public partial class Fighter
    {
        // Read the actual one-use window, including its expiry, consumption and round reset.
        internal int GateOpeningLeft => _lastMomentLeft;

        // The folded tonfa hit with the fists and Hibari's butt with the hilt. Their windows
        // intentionally remain body blows for combat, but what the listener hears is iron.
        bool RareIron(HitWindow w) => !SwordBroken && w.points is { Length: > 0 } && WeaponId switch
        {
            "kannuki" => w.points[0] is HitPoint.Fist or HitPoint.FistF,
            "hibari" => w.points[0] == HitPoint.Hilt,
            _ => false,
        };

        string RareGuardKey => SoundWeapon switch
        {
            "kannuki" => "def_block_kannuki",
            "hibari" => "def_block_hibari",
            "tetsugan" => "def_block_tetsugan",
            _ => null,
        };

        string ParryKey(bool perfect) => SoundWeapon switch
        {
            "kannuki" => "def_parry_kannuki",
            "hibari" => "def_parry_hibari",
            "tetsugan" => "def_parry_tetsugan",
            _ => perfect ? "def_parry_perfect" : "def_parry_kage",
        };

        void PlayRareTrait(string trait, Vector2 at)
        {
            if (!PresentsCombat || SwordBroken) return;
            if (trait == "opening" && WeaponId == "kannuki")
                CombatAudio?.PlayAt(at, "wpn_kannuki_open", SfxKind.Counter);
            if (trait == "brace" && WeaponId == "tetsugan")
                CombatAudio?.PlayAt(at, "wpn_tetsugan_brace", SfxKind.Thud);
        }
    }
}
