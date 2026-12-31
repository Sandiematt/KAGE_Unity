using UnityEngine;

namespace Kage
{
    public partial class Fighter
    {
        // Read the actual one-use window, including its expiry, consumption and round reset.
        internal int GateOpeningLeft => _lastMomentLeft;
        internal bool AirStrikeReady => _airStrikes > 0;

        // The folded tonfa hit with the fists and Hibari's butt with the hilt. Their windows
        // intentionally remain body blows for combat, but what the listener hears is iron.
        bool RareIron(HitWindow w) => !SwordBroken && w.points is { Length: > 0 } && WeaponId switch
        {
            "kannuki" => w.points[0] is HitPoint.Fist or HitPoint.FistF,
            "hibari" => w.points[0] == HitPoint.Hilt,
            "kurokiba" => w.points[0] == HitPoint.FistF,        // the haft between his hands
            _ => false,
        };

        string RareGuardKey => SoundWeapon switch
        {
            "kannuki" => "def_block_kannuki",
            "hibari" => "def_block_hibari",
            "tetsugan" => "def_block_tetsugan",
            "yamaneko" => "def_block_yamaneko",
            "shiranui" => "def_block_shiranui",
            "kurokiba" => "def_block_kurokiba",
            _ => null,
        };

        string ParryKey(bool perfect) => SoundWeapon switch
        {
            "kannuki" => "def_parry_kannuki",
            "hibari" => "def_parry_hibari",
            "tetsugan" => "def_parry_tetsugan",
            "yamaneko" => "def_parry_yamaneko",
            "shiranui" => "def_parry_shiranui",
            "kurokiba" => "def_parry_kurokiba",
            _ => perfect ? "def_parry_perfect" : "def_parry_kage",
        };

        void PlayRareTrait(string trait, Vector2 at)
        {
            if (!PresentsCombat || SwordBroken) return;
            if (trait == "opening" && WeaponId == "kannuki")
                CombatAudio?.PlayAt(at, "wpn_kannuki_open", SfxKind.Counter);
            if (trait == "brace" && WeaponId == "tetsugan")
                CombatAudio?.PlayAt(at, "wpn_tetsugan_brace", SfxKind.Thud);
            if (trait == "pull" && WeaponId == "kurokiba")
                CombatAudio?.PlayAt(at, "wpn_kurokiba_catch", SfxKind.Counter);
        }

        void PlayEpicHitCue(in HitInfo info, bool plated)
        {
            if (!PresentsCombat || SwordBroken) return;
            if (!plated && SoundWeapon == "yamaneko" && info.moveId == YamanekoMoves.RiseId)
                CombatAudio?.PlayAt(info.contact, "wpn_yamaneko_chase_ready", SfxKind.Counter);
            if (SoundWeapon == "shiranui" && info.moveId == ShiranuiMoves.CutId)
                CombatAudio?.PlayAt(info.contact, "wpn_shiranui_ready", SfxKind.Counter);
        }
    }
}
