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
            "ryujin" => w.points[0] == HitPoint.Fist,           // the gold butt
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
            "nisshoku" => "def_block_nisshoku",
            "ryujin" => "def_block_ryujin",
            "tenkai" => "def_block_tenkai",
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
            "nisshoku" => "def_parry_nisshoku",
            "ryujin" => "def_parry_ryujin",
            "tenkai" => "def_parry_tenkai",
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
            string legend = (WeaponId, trait) switch
            {
                ("nisshoku", "charge") => "wpn_nisshoku_store",
                ("nisshoku", "spend") => "wpn_nisshoku_spend",
                ("nisshoku", "chargeLost") => "wpn_nisshoku_lost",
                ("ryujin", "catch") => "wpn_ryujin_catch",
                ("tenkai", "place") => "wpn_tenkai_rift_open",
                ("tenkai", "placeCut") => "wpn_tenkai_close",
                _ => null,
            };
            if (legend != null) CombatAudio?.PlayAt(at, legend, SfxKind.Counter);
        }

        /// <summary>The air of the legendary three: the moon, the sun and both together each have a pass, and so have the blows the other two are built round. Null for every other weapon.</summary>
        string LegendSwing(string weapon, bool heavy) => weapon switch
        {
            "nisshoku" => move?.id is "nisshoku.eclipse" or "nisshoku.dive" or "nisshoku.pin" ? "swing_nisshoku_eclipse"
                : System.Array.IndexOf(NisshokuMoves.Moon, move?.id) >= 0 ? "swing_nisshoku_moon" : "swing_nisshoku_sun",
            "ryujin" => move?.id == "ryujin.claim" ? "swing_ryujin_claim" : heavy ? "swing_ryujin_heavy" : "swing_ryujin_light",
            "tenkai" => move?.id == "tenkai.step" ? "swing_tenkai_step" : heavy ? "swing_tenkai_heavy" : "swing_tenkai_light",
            _ => null,
        };

        /// <summary>Their edges on a body.</summary>
        static string LegendHit(string weapon, string moveId, bool strong) => weapon switch
        {
            "nisshoku" => moveId is "nisshoku.eclipse" or "nisshoku.dive" or "nisshoku.pin" ? "wpn_nisshoku_hit_eclipse"
                : System.Array.IndexOf(NisshokuMoves.Moon, moveId) >= 0 ? "wpn_nisshoku_hit_moon" : "wpn_nisshoku_hit_sun",
            "ryujin" => moveId == "ryujin.claim" ? "wpn_ryujin_hit_claim" : moveId == "ryujin.butt" ? "wpn_ryujin_butt" : strong ? "wpn_ryujin_hit_heavy" : "wpn_ryujin_hit_light",
            _ => strong ? "wpn_tenkai_hit_heavy" : "wpn_tenkai_hit_light",
        };

        /// <summary>The Closing Cut has no blow of its own before the rift opens, so its air is played by the frame.</summary>
        internal void SwingAtRift()
        {
            if (PresentsCombat && !SwordBroken) CombatAudio?.PlayAt(Pos, "swing_tenkai_heavy", SfxKind.SwordWhoosh);
        }

        /// <summary>The rift has gone, by itself or behind him as he came through it.</summary>
        internal void RiftShuts(Vector2 at)
        {
            if (PresentsCombat) CombatAudio?.PlayAt(at, "wpn_tenkai_rift_shut", SfxKind.Thud);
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
