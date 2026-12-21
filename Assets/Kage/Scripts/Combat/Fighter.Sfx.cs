using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Which sound a blow, a guard or a step makes (a swing makes none) (KageAudio.Bank.cs). A fist, a kick and a pommel each have their own; a blade
    /// sounds like the weapon holding it (Mumei's plain steel, Kagetsu's hot edge, Shizuka's scabbard draw, Tsubame's twin flicks, Mizuchi's
    /// shaft, Yamigama's chain, Onikiri's iron slab, Iwakudaki's maul, the heavy tachi); the weapon's trait adds its own (the spear's tip
    /// and its dull inner shaft, the chain's hook and reap, the cleaver's guard crush). Presentation only: nothing here touches the fight.
    /// Every key falls back to the synthesised sound the call played before, so a build without the clips sounds as it did.
    /// </summary>
    public partial class Fighter
    {
        enum StrikeKind { Blade, Fist, Kick, Hilt }

        void PlayFootstep(B foot)
        {
            bool run = state == FState.Run;
            bool heavy = Style?.heavyStep == true;
            var step = FeelT.Footstep(run, heavy);
            if (heavy && run) GameFeel.Shake(.025f);
            CombatAudio?.Play(step.key, SfxKind.Land, step.volume,
                (heavy ? 1f : 1.18f) + (foot == B.FootF ? .035f : 0f));
            Vector2 at = new(rig.World(foot, Vector2.zero).x, rig.groundY);
            Vfx.I?.Dust(at, step.dust, -_gaitDir * facing);
        }

        static StrikeKind KindOf(HitPoint p) => p switch
        {
            HitPoint.Blade or HitPoint.BladeN => StrikeKind.Blade,
            HitPoint.Fist or HitPoint.FistF => StrikeKind.Fist,
            HitPoint.Hilt => StrikeKind.Hilt,
            _ => StrikeKind.Kick,
        };

        /// <summary>The weapon the sound is chosen by: the equipped one, or the family's reference when the id is unknown.</summary>
        string SoundWeapon
        {
            get
            {
                if (SwordBroken) return "fists";
                switch (WeaponId)
                {
                    case "mumei": case "kagetsu": case "shizuka": case "tsubame": case "mizuchi": case "yamigama": case "onikiri": case "iwakudaki": case "fists":
                        return WeaponId;
                }
                switch (Family?.id)
                {
                    case WeaponFamilies.Tachi: return "tachi";
                    case WeaponFamilies.Twin: return "tsubame";
                    case WeaponFamilies.Spear: return "mizuchi";
                    case WeaponFamilies.Chain: return "yamigama";
                    case WeaponFamilies.Cleaver: return "onikiri";
                    case WeaponFamilies.Fists: return "fists";
                    default: return "mumei";
                }
            }
        }

        /// <summary>
        /// A move starting (Fighter.Attack.cs): attacks make no sound of their own (no weapon swings: the hit, the clash and the guard carry
        /// the blow). Only the dodging moves sound, the roll's low pass-through slide and the backflip's flat slide back.
        /// </summary>
        void PlaySwingSfx(MoveDef m)
        {
            var audio = CombatAudio;
            if (audio == null || moves == null) return;
            if (m == moves.roll) audio.Play("move_shadow_slide", SfxKind.Whoosh);
            else if (m == moves.backflip) audio.Play("move_backstep", SfxKind.Whoosh);
        }

        /// <summary>
        /// A hit window opening (Fighter.Attack.cs): Raikon's swings and attacks crackle with his thunder swing, one per cut, so a three-cut
        /// Kesa-Giri or a Blink Flurry sounds every slash. Every other fighter's attacks stay silent until they land.
        /// </summary>
        void PlayStrikeOnsetSfx(HitWindow w)
        {
            if (Character == null || Character.id != Raikon.Id) return;
            CombatAudio?.Play("boss_raikon_swing");
        }

        /// <summary>A blow landing (Fighter.HitDetection.cs PresentHit): the strike's impact, the weapon trait's, and the counter and crit layers.</summary>
        void PlayHitSfx(in HitInfo info, bool strong, bool counter)
        {
            var audio = CombatAudio;
            if (audio == null) return;
            var w = info.w;
            var fallback = w.sword ? SfxKind.Slash : strong ? SfxKind.HitHeavy : SfxKind.Hit;
            string key;
            var kind = w.sword ? StrikeKind.Blade : KindOf(info.strikePoint);
            if (!w.sword && kind == StrikeKind.Blade) kind = StrikeKind.Fist;     // a bladeless window that names no body point
            switch (kind)
            {
                case StrikeKind.Fist: key = strong ? "unarmed_punch_heavy" : "unarmed_punch_hit"; break;
                case StrikeKind.Kick: key = strong ? "unarmed_kick_heavy" : "unarmed_kick_hit"; break;
                case StrikeKind.Hilt: key = "unarmed_hilt_hit"; break;
                default: key = BladeHitKey(strong); break;
            }
            float pitch = 1f;
            if (LegendaryArmed && w.sword)
            {
                bool final = FinishingWindow(w);
                if (final || info.crit)
                    key = ReaperBlade ? "art_requiem_clone_cut" : "wpn_iwakudaki_ground_slam";
                pitch = final ? (ReaperBlade ? 0.86f : 0.82f) : w.heavy ? 0.92f : 1f;
            }
            if (SoundWeapon == "tsubame" && Style != null && Style.HasMomentum && Style.tempoMax > 0f)
                pitch = 1f + 0.12f * Mathf.Clamp01(Momentum / Style.tempoMax);         // the storm builds: each cut a little higher
            audio.Play(key, fallback, 1f, pitch);
            if (counter) audio.Play("off_counter_hit");
            else if (info.crit) audio.Play("off_crit_accent");
        }

        string BladeHitKey(bool strong)
        {
            switch (SoundWeapon)
            {
                case "kagetsu": return strong ? "wpn_kagetsu_hit_heavy" : "wpn_kagetsu_hit_light";
                case "shizuka": return strong ? "wpn_kagetsu_hit_heavy" : "wpn_kagetsu_hit_light";
                case "tsubame": return strong ? "wpn_tsubame_hit_heavy" : "wpn_tsubame_hit_light";
                case "mizuchi":
                    if (_styleCall == StyleCall.Tip) return "wpn_mizuchi_hit_tip";
                    if (_styleCall == StyleCall.Inner) return "wpn_mizuchi_hit_inner";
                    return "wpn_mizuchi_hit_normal";
                case "yamigama":
                    if (_styleCall == StyleCall.Reap) return "wpn_yamigama_hit_reap";
                    return "wpn_yamigama_hit_hook";
                case "onikiri": return strong ? "wpn_onikiri_hit_heavy" : "wpn_onikiri_hit_light";
                case "iwakudaki": return "wpn_iwakudaki_hit_blunt";
                case "tachi": return strong ? "wpn_tachi_hit_heavy" : "wpn_mumei_hit_heavy";
                default: return strong ? "wpn_mumei_hit_heavy" : "wpn_mumei_hit_light";
            }
        }

        /// <summary>A rage art beat (RageArts/*.cs): its recorded sound, or the synthesised one it always played.</summary>
        internal void ArtSfx(string key, SfxKind fallback) => CombatAudio?.Play(key, fallback);

        /// <summary>
        /// A rage art's rumble, asked on every few frames of a build-up: the clip (about a second long) plays once a second.
        /// </summary>
        internal void ArtRumbleSfx(string key, int frame, SfxKind fallback)
        {
            if (frame % 60 == 0) CombatAudio?.Play(key, fallback);
        }

        /// <summary>A sound only the synthesised set has, kept for a beat the recorded clips already cover (a key's clip stands in for it).</summary>
        internal void ArtSynthOnly(string coveredBy, SfxKind k)
        {
            var audio = CombatAudio;
            if (audio != null && !audio.Has(coveredBy)) audio.Play(k);
        }

        /// <summary>The weapon's riposte out of a guard or a parry (Fighter.Style.cs TryRiposte): Kagetsu's and Shizuka's iai draws, the spear's tide turn, the hammer's anvil.</summary>
        string RiposteSfxKey => SoundWeapon switch
        {
            "kagetsu" => "wpn_kagetsu_iai_counter",
            "shizuka" => "wpn_shizuka_iai_counter",
            "mizuchi" => "wpn_mizuchi_counter_riposte",
            "iwakudaki" => "wpn_iwakudaki_counter_anvil",
            _ => "def_counter_catch",
        };

        /// <summary>A blow this fighter threw was guarded (Fighter.HitDetection.cs): steel on steel, or a blunt weight on a braced guard.</summary>
        void PlayBlockSfx(in HitInfo info)
        {
            var audio = CombatAudio;
            if (audio == null) return;
            bool blunt = !info.w.sword || SoundWeapon == "iwakudaki";
            audio.Play(blunt ? "def_block_blunt" : "def_block_blade", SfxKind.Block);
        }
    }
}
