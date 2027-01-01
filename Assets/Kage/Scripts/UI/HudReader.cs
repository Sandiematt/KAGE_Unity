using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Reads the fight's public state into the plain values the HUD's view model works on (SAN-108): the one place the HUD touches a
    /// <see cref="Fighter"/> or a <see cref="StretchSession"/>, and only through their public fields and properties. Nothing here writes.
    /// </summary>
    public static class HudReader
    {
        /// <summary>Boss ids with a painted card in the JS game (<c>src/img/boss_*.webp</c>, converted to <c>Content/CoreUI/UI/Img</c>).</summary>
        static readonly HashSet<string> PaintedCards = new() { "raikon", "akari", "takashi", "witness" };

        /// <summary>A fighter's panel values. <paramref name="name"/> replaces the character's display name when not empty (the group fight's "× 4").</summary>
        public static HudFighterState Fighter(Fighter f, string name = null, int level = 0)
        {
            if (f == null) return default;
            var def = f.Character;
            return new HudFighterState
            {
                Id = f.FighterId,
                Name = !string.IsNullOrEmpty(name) ? name : def != null ? def.displayName : f.fighterName,
                Title = def != null ? def.title : null,
                Level = level,
                Health = f.health,
                MaxHealth = f.maxHealth,
                HealthScale = HealthScale,
                Rage = f.meter,
                HasKunai = f.Has(CharacterFlags.CanThrowKunai),
                Kunai = f.KunaiCount,
                Posture = f.PostureFill,
                GuardBroken = f.GuardBroken,
                InTimingWindow = f.isPlayer && (f.InParryWindow || f.InPerfectDodgeWindow),
                Combo = f.comboCount,
                RoundsWon = f.roundsWon,
            };
        }

        /// <summary>Game health per JS hit point (<c>health.json</c>, ADR-0010): the bars show JS hit points.</summary>
        public static float HealthScale
        {
            get
            {
                float s = (float)Tuning.Get<HealthTuning>().healthScale;
                return s > 0f ? s : 1f;
            }
        }

        /// <summary>The road a stretch is on.</summary>
        public static HudRoadState Road(StretchSession s)
        {
            if (s == null) return default;
            var at = new float[s.Data.Encounters.Length];
            float len = Mathf.Max(0.01f, s.Length);
            for (int i = 0; i < at.Length; i++) at[i] = Mathf.Clamp01((float)s.Data.Encounters[i].X / len);
            return new HudRoadState
            {
                Active = true,
                Progress = s.Progress,
                EncounterAt = at,
                EncountersCleared = s.EncountersCleared,
                EncounterCount = s.EncounterCount,
                InEncounter = s.GateClosed,
                Wave = s.WaveNumber,
                WaveCount = s.WaveCount,
                FoesLeft = s.FoesLeft,
                GateHeal = s.GateHeal > 0f ? Mathf.Max(1, Mathf.RoundToInt(s.GateHeal / HealthScale)) : 0,
                GateHealAge = s.GateHealAge / 60f,
                Finished = s.Cleared || s.Failed,
            };
        }

        /// <summary>The foes' small bars over their heads (JS <c>drawMiniBar</c>): every live foe of a stretch.</summary>
        public static void MiniBars(StretchSession s, List<HudMiniBar> into)
        {
            into.Clear();
            if (s == null) return;
            foreach (var f in s.Foes)
            {
                if (f == null || !f.gameObject.activeInHierarchy || f.state == FState.KO || f.maxHealth <= 0f) continue;
                float scale = f.Character != null ? f.Character.bodyScale : 1f;
                into.Add(new HudMiniBar { World = f.Pos + Vector2.up * (2.15f * scale), Ratio = Mathf.Clamp01(f.health / f.maxHealth) });
            }
        }

        /// <summary>
        /// A sub-boss or a boss is open to Kage's rage art now, and he could start it (<see cref="Hud"/>'s mark over its head, at <paramref name="at"/>). Never for
        /// a foe that takes the art wherever it stands: RAGE READY says enough.
        /// </summary>
        public static bool RageArtOpening(Fighter kage, out Vector2 at)
        {
            at = default;
            if (kage == null || !kage.HasRageArt || kage.meter < 100f || kage.health <= 0f || !kage.Grounded || kage.state is FState.Hitstun or
                FState.Launched or FState.Down or FState.Thrown or FState.KO or FState.Ultimate or FState.Intro or FState.Victory) return false;
            var foe = kage.opponent;
            if (foe == null || !foe.isActiveAndEnabled || foe.health <= 0f || foe.Pinned || foe.state == FState.KO) return false;
            if (foe.Tier is not (CombatTier.Sub or CombatTier.Boss) || foe.WouldTurnAside(kage)) return false;
            at = foe.Pos + Vector2.up * (2.2f * (foe.Character != null ? foe.Character.bodyScale : 1f));
            return true;
        }

        /// <summary>Kage is under Akari's Tenfold Judgment: its name stands on the screen.</summary>
        public static bool UnderRequiem(Fighter kage) =>
            // by Unity's own null: a road takes a beaten foe away between two steps of the fight, and he may still have it for his opponent on that frame
            kage != null && kage.health > 0f && kage.opponent != null && kage.opponent.isActiveAndEnabled && kage.opponent.CastingRequiem;

        /// <summary>
        /// The point over <paramref name="speaker"/>'s head that a fight line's popup points at (SAN-140): above the head bone;
        /// off for no fighter or one that is gone.
        /// </summary>
        public static HudSpeakerAnchor FightLineAnchor(Fighter speaker)
        {
            if (speaker == null || !speaker.isActiveAndEnabled) return default;
            float scale = speaker.Character != null ? speaker.Character.bodyScale : 1f;
            var head = speaker.rig != null ? speaker.rig.Bone(B.Head) : null;
            Vector2 top = head != null ? (Vector2)head.position + Vector2.up * (0.62f * scale) : speaker.Pos + Vector2.up * (2.45f * scale);
            return new HudSpeakerAnchor { On = true, World = top };
        }

        /// <summary>The boss bar's boss.</summary>
        public static HudBossInfo Boss(Fighter boss, BossDef def)
        {
            var info = new HudBossInfo { Id = boss != null ? boss.FighterId : def.id, Name = def.name, Title = def.title };
            info.PhaseNames = new string[def.Count];
            var marks = new List<float>();
            var stands = new List<float>();
            for (int i = 0; i < def.Count; i++)
            {
                info.PhaseNames[i] = def.phases[i].name ?? "";
                bool goesOn = i > 0 && def.phases[i].sameBar;
                if (goesOn && info.OnBar == null)
                {
                    info.OnBar = new int[def.Count];
                    for (int j = 1, shown = 0; j < def.Count; j++) info.OnBar[j] = def.phases[j].sameBar ? shown : ++shown;
                }
                if (i > 0 && !goesOn) marks.Add(def.phases[i].at);
                if (def.phases[i].lastStand != null) stands.Add(def.phases[i].lastStandAt);
            }
            info.Marks = marks.ToArray();
            info.LastStands = stands.ToArray();
            string art = !string.IsNullOrEmpty(def.artCard) ? def.artCard : PaintedCards.Contains(def.id) ? "boss_" + def.id : null;
            info.ArtId = art;
            var js = Rules.JsTables.Enemy(def.id);
            if (js != null && !string.IsNullOrEmpty(js.Accent) && ColorUtility.TryParseHtmlString(js.Accent, out var c)) info.Accent = c;
            return info;
        }
    }
}
