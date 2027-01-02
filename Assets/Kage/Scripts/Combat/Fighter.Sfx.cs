using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Which sound a blow, a guard or a step makes (KageAudio.Bank.cs). A fist, a kick and a pommel each have their own; a blade
    /// sounds like the weapon holding it (Mumei's plain steel, Kagetsu's hot edge, Shizuka's scabbard draw, Tsubame's twin flicks, Mizuchi's
    /// shaft, Yamigama's chain, Onikiri's iron slab, Iwakudaki's maul, the heavy tachi); the weapon's trait adds its own (the spear's tip
    /// and its dull inner shaft, the chain's hook and reap, the cleaver's guard crush). Presentation only: nothing here touches the fight.
    /// Every key falls back to the synthesised sound the call played before, so a build without the clips sounds as it did.
    /// </summary>
    public partial class Fighter
    {
        enum StrikeKind { Blade, Fist, Kick, Hilt }

        double _lastDeflect = -1;
        int _deflectStep;

        // Local to this defender. The simulation never reads the audio clock.
        bool PlayDeflect(Vector2 at, bool perfect, HitWindow window)
        {
            double now = AudioSettings.dspTime;
            double gap = now - _lastDeflect;
            _deflectStep = gap > 0 && gap <= .62 ? Mathf.Min(5, _deflectStep + 1) : 0;
            _lastDeflect = now;
            float pitch = Mathf.Pow(2f, .75f * _deflectStep / 12f);
            string key = ParryKey(perfect);
            if (!perfect && key == "def_parry_kage" && window?.heavy == true)
                CombatAudio.PlayAt(at, "kind_perfectchime", intensity: .36f, pitch: .85f * pitch);
            return CombatAudio.PlayAt(at, key, pitch: pitch);
        }

        void PlayFoeDeflect(Vector2 at)
        {
            var audio = CombatAudio;
            if (audio == null) return;
            if (TakashiAbilities.IsTakashi(this))
            {
                bool blade = TakashiAbilities.PhaseOf(this) is TakashiAbilities.MastersFlow or TakashiAbilities.InfiniteSilence;
                if (audio.PlayAt(at, blade ? "boss_takashi_deflect_steel" : "boss_takashi_deflect_palm")) return;
            }
            audio.PlayAt(at, "def_parry_foe", SfxKind.FoeParry);
        }

        void PlayFootstep(B foot)
        {
            bool run = state == FState.Run;
            bool heavy = Style?.heavyStep == true;
            var step = FeelT.Footstep(run, heavy);
            if (heavy && run) GameFeel.Shake(.025f);
            CombatAudio?.PlayAt(Pos, step.key, SfxKind.Land, step.volume,
                (heavy ? 1f : 1.18f) + (foot == B.FootF ? .035f : 0f));
            Vector2 at = new(rig.World(foot, Vector2.zero).x, rig.groundY);
            if (!OwnsSteps) Vfx.I?.Dust(at, step.dust, -_gaitDir * facing);      // his weapon may draw them (WeaponFx.OwnSteps)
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
                if (CharacterId is OrderMute.Id or OrderMirror.Id) return "tsubame"; // short steel
                if (CharacterId == OrderStalker.Id) return "yamaneko";      // claws
                if (CharacterId == OrderPowder.Id) return "fists";
                if (CharacterId == OrderLamp.Id) return move?.id == OrderLampMoves.Sweep ? "shiranui" : "mizuchi";      // fire on the long round, else a shaft
                if (CharacterId == OrderBreaker.Id) return "kurokiba";       // the same bearded iron, foe or not
                if (CharacterId == OrderHalberdier.Id && move?.id is "halberd.sweep" or "halberd.chop" or "halberd.rise")
                    return "onikiri"; // the bearded edge sounds heavier than the point
                if (WeaponId is "kannuki" or "hibari" or "tetsugan" or "yamaneko" or "shiranui" or "kurokiba" or "nisshoku" or "ryujin" or "tenkai") return WeaponId;
                string like = Style?.soundsLike ?? WeaponId;
                switch (like)
                {
                    case "nichirin": case "mumei": case "kagetsu": case "shizuka": case "tsubame": case "mizuchi": case "yamigama": case "onikiri": case "iwakudaki": case "fists":
                        return like;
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

        void PlayDodgeSfx(MoveDef m)
        {
            if (moves == null) return;
            if (m == moves.roll) CombatAudio?.PlayAt(Pos, "move_shadow_slide", SfxKind.Whoosh);
            else if (m == moves.backflip) CombatAudio?.PlayAt(Pos, "move_backstep", SfxKind.Whoosh);
        }

        // Follow the fractional move clock. Never schedule past a cancel or across hit-stop.
        public static int SwingFrame(HitWindow w, float rate) =>
            Mathf.Max(0, w.from - Mathf.RoundToInt((w.heavy || w.launch || w.knockdown ? 4 : 2) * rate));

        void PlaySwingSfx(HitWindow w, float rate)
        {
            if (!PresentsCombat || !Passed(SwingFrame(w, rate)) || CombatAudio == null) return;
            string key = SwingKey(w);
            if (key != null) CombatAudio.PlayAt(Pos, key, w.sword ? SfxKind.SwordWhoosh : SfxKind.Whoosh);
        }

        /// <summary>One air pass per window. Null when a move already has its own pass.</summary>
        public string SwingKey(HitWindow w)
        {
            bool heavy = w.heavy || w.launch || w.knockdown;
            string weapon = !w.sword && !RareIron(w) ? "fists" : moves is BokkenMoves ? "bokken" : SoundWeapon;
            if (move?.id == "kannuki.kick" && SoundWeapon == "kannuki") return "swing_kannuki_release";
            if (move?.id == "hibari.turn" && weapon == "hibari") return "swing_hibari_turn";
            if (move?.id == "yamaneko.pounce" && weapon == "yamaneko") return "swing_yamaneko_pounce";
            if (move?.id == YamanekoMoves.ChaseId && weapon == "yamaneko") return "swing_yamaneko_chase";
            if (move?.id == "shiranui.quick" && weapon == "shiranui") return "swing_shiranui_quick";
            if (move?.id == KurokibaMoves.HookId && weapon == "kurokiba") return w == move.hits[KurokibaMoves.HookWindow] ? "swing_kurokiba_haul" : "swing_kurokiba_reach";
            if (LegendSwing(weapon, heavy) is { } legend) return legend;
            if (CharacterId == CorruptedRem.Id && RemCues.OwnsSwing(move, w)) return null;
            if (CharacterId == Raikon.Id && weapon == "tachi")
            {
                if (RaikonAscendant.OwnsSwing(move, w)) return null;
                if (RaikonStorm.PowerOf(this) >= 1 && !RaikonAscendant.BladeHidden(this)) return "boss_raikon_swing";
            }
            return weapon switch
            {
                "fists" => heavy ? "swing_fist_heavy" : "swing_fist_light",
                "kannuki" => heavy ? "swing_kannuki_heavy" : "swing_kannuki_light",
                "hibari" => heavy ? "swing_hibari_heavy" : "swing_hibari_light",
                "tetsugan" => heavy ? "swing_tetsugan_heavy" : "swing_tetsugan_light",
                "yamaneko" => heavy ? "swing_yamaneko_heavy" : "swing_yamaneko_light",
                "shiranui" => heavy ? "swing_shiranui_heavy" : "swing_shiranui_light",
                "kurokiba" => heavy ? "swing_kurokiba_heavy" : "swing_kurokiba_light",
                "bokken" => heavy ? "swing_wood_heavy" : "swing_wood_light",
                "yamigama" => heavy ? "swing_chain_heavy" : "swing_chain_light",
                "iwakudaki" => heavy ? "swing_maul_heavy" : "swing_maul_light",
                "mizuchi" or "nichirin" => heavy ? "swing_spear_heavy" : "swing_spear_light",
                "tsubame" => heavy ? "swing_twin_heavy" : "swing_twin_light",
                "shizuka" => heavy ? "swing_draw_heavy" : "swing_draw_light",
                "onikiri" or "tachi" => heavy ? "swing_cleaver_heavy" : "swing_cleaver_light",
                _ => heavy ? "swing_blade_heavy" : "swing_blade_light",
            };
        }

        public static float ComboLift(int hits) => Mathf.Clamp(hits - 1, 0, 6) / 6f;

        /// <summary>A blow landing (Fighter.HitDetection.cs PresentHit): the strike's impact, the weapon trait's, and the counter and crit layers.</summary>
        void PlayHitSfx(in HitInfo info, bool strong, bool counter, Fighter victim)
        {
            var audio = CombatAudio;
            if (audio == null) return;
            if (victim != null) victim._lastDeflect = -1;
            var w = info.w;
            var fallback = w.sword ? SfxKind.Slash : strong ? SfxKind.HitHeavy : SfxKind.Hit;
            string key;
            var kind = w.sword ? StrikeKind.Blade : KindOf(info.strikePoint);
            if (!w.sword && kind == StrikeKind.Blade) kind = StrikeKind.Fist;     // a bladeless window that names no body point
            if (RareIron(w)) kind = StrikeKind.Blade;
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
                    key = SunBlade ? "wpn_nichirin_hit_heavy" : "wpn_iwakudaki_ground_slam";
                pitch = final ? (SunBlade ? 0.86f : 0.82f) : w.heavy ? 0.92f : 1f;
            }
            if (SoundWeapon == "tsubame" && Style != null && Style.HasMomentum && Style.tempoMax > 0f)
                pitch = 1f + 0.12f * Mathf.Clamp01(Momentum / Style.tempoMax);         // the storm builds: each cut a little higher
            bool plated = victim != null && victim._absorbedHit;
            float lift = ComboLift(comboCount);
            // His move already carries the dry steel or knuckle on its contact frame.
            float hitGain = plated ? .38f : Mathf.Lerp(.88f, 1f, lift);
            if (TakashiAbilities.IsTakashi(this) && TakashiAbilities.PhaseOf(this) <= TakashiAbilities.MastersFlow)
                hitGain *= .74f;
            audio.PlayAt(info.contact, key, fallback, hitGain,
                pitch * (1f + .075f * lift));
            if (plated) audio.PlayAt(info.contact, "def_armour_hit");
            else if (counter) audio.PlayAt(info.contact, victim != null && victim.isPlayer ? "off_punished" : "off_counter_hit");
            else if (info.crit) audio.PlayAt(info.contact, "off_crit_accent");
            else if (comboCount == 3 || comboCount == 6)
                audio.PlayAt(info.contact, "off_combo_edge", intensity: lift, pitch: 1f + lift * .14f);
            if (strong && !plated && victim != null && victim.state == FState.Hitstun && !victim.GuardBroken)
                audio.PlayAt(info.contact, "body_stagger");
            PlayEpicHitCue(info, plated);
        }

        string BladeHitKey(bool strong)
        {
            switch (SoundWeapon)
            {
                case "kagetsu": return strong ? "wpn_kagetsu_hit_heavy" : "wpn_kagetsu_hit_light";
                case "kannuki": return strong ? "wpn_kannuki_hit_heavy" : "wpn_kannuki_hit_light";
                case "hibari": return strong ? "wpn_hibari_hit_heavy" : "wpn_hibari_hit_light";
                case "tetsugan": return strong ? "wpn_tetsugan_hit_heavy" : "wpn_tetsugan_hit_light";
                case "yamaneko": return strong ? "wpn_yamaneko_hit_heavy" : "wpn_yamaneko_hit_light";
                case "shiranui": return strong ? "wpn_shiranui_hit_heavy" : "wpn_shiranui_hit_light";
                case "kurokiba":
                    if (KurokibaMoves.Blunt(move?.id)) return "wpn_kurokiba_knock";      // the poll and the haft: iron and wood, no edge
                    return strong ? "wpn_kurokiba_hit_heavy" : "wpn_kurokiba_hit_light";
                case "nisshoku": case "ryujin": case "tenkai": return LegendHit(SoundWeapon, move?.id, strong);
                case "shizuka": return strong ? "wpn_shizuka_hit_heavy" : "wpn_shizuka_hit_light";
                case "tsubame": return strong ? "wpn_tsubame_hit_heavy" : "wpn_tsubame_hit_light";
                case "nichirin": return strong ? "wpn_nichirin_hit_heavy" : "wpn_nichirin_hit_light";
                case "mizuchi":
                    if (_styleCall == StyleCall.Tip) return "wpn_mizuchi_hit_tip";
                    if (_styleCall == StyleCall.Inner) return "wpn_mizuchi_hit_inner";
                    return "wpn_mizuchi_hit_normal";
                case "yamigama":
                    if (_styleCall == StyleCall.Reap) return "wpn_yamigama_hit_reap";
                    return "wpn_yamigama_hit_hook";
                case "onikiri": return strong ? "wpn_onikiri_hit_heavy" : "wpn_onikiri_hit_light";
                case "iwakudaki": return "wpn_iwakudaki_hit_blunt";
                case "tachi": return strong ? "wpn_tachi_hit_heavy" : "wpn_tachi_hit_light";
                default: return strong ? "wpn_mumei_hit_heavy" : "wpn_mumei_hit_light";
            }
        }

        /// <summary>A beat of a rage art: its recorded sound, or the plain one that stands in where the bank has none by that name.</summary>
        internal void ArtSfx(string key, SfxKind otherwise, float intensity = 1f, float pitch = 1f)
        {
            if (PresentsCombat) CombatAudio?.Play(key, otherwise, intensity, pitch);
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
        void PlayBlockSfx(in HitInfo info, Vector2 contact, Fighter guard)
        {
            var audio = CombatAudio;
            if (audio == null) return;
            if (guard != null) guard._lastDeflect = -1;
            bool blunt = !info.w.sword || SoundWeapon == "iwakudaki";
            if (guard != null && guard.GuardBroken) return; // shatter replaces the bind
            string guardKey = info.w.sword || RareIron(info.w) ? RareGuardKey : null;
            audio.PlayAt(contact, guardKey ?? (blunt ? "def_block_blunt" : "def_block_blade"), SfxKind.Block);
            if (guard != null && guard.LastDamageTaken > 0f)
                audio.PlayAt(contact, "def_chip");
        }
    }
}
