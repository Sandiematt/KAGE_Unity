using System;
using Kage.Rules;

namespace Kage
{
    public enum ChapterState { Locked, Open, Cleared }

    public enum StageState { Locked, Open, Cleared, ComingSoon }

    public sealed class ChapterView
    {
        public string Id, Name, Title, Place;
        public ChapterState State;
        public int Done, Total;
        public bool Selected, Preview;
    }

    public sealed class StageView
    {
        public string Id, Name, Kind;
        /// <summary>1-based position among the stages of its kind in the chapter (the numeral on a stretch node).</summary>
        public int Number;
        public StageState State;
        /// <summary>The story frontier: the first stage not yet cleared.</summary>
        public bool IsNext;
        public bool Selected;
        /// <summary>The map label. The fortress keeps the foes' full titles for their cards.</summary>
        public string Label;
        /// <summary>The small line under the label ("Stretch", "Main boss", "Stretch · Next"), or empty.</summary>
        public string TypeLine;
        /// <summary>What the slot's diamond shows (JS renderCampaign): a stretch its numeral, a sub-boss 鬼, the boss 戦, the spar 弟 (SAN-158).</summary>
        public string Glyph;
        /// <summary>Drawn large and never with a lock (JS: stretch and spar nodes are big).</summary>
        public bool Big;
        /// <summary>True when the stage is a "Coming soon" preview slot (Akari in Act II, SAN-161): never playable, reachable or clearable.</summary>
        public bool ComingSoon;
        /// <summary>Painted boss card texture key drawn on the map for a Coming soon boss slot ("boss_akari"), or null.</summary>
        public string CardArt;
        /// <summary>The boss's kanji for her/his record ("霧" for Akari), or empty.</summary>
        public string Kanji;
        /// <summary>The foe's name and title on a boss/sub-boss/spar slot, or empty.</summary>
        public string FoeName, FoeTitle;
    }

    /// <summary>The stage card on the right of the map: what the selected stage is, what it pays and whether it can be started.</summary>
    public sealed class StageCard
    {
        public string StageId, Title, KindLine, Description, Action;
        public bool CanStart, Cleared, Locked, ComingSoon;
        public int Coins, Gems, RecommendedPower;
        /// <summary>1 to 3 lit threat pips, and the word beside them.</summary>
        public int Threat;
        public string ThreatLabel;
        /// <summary>The act boss whose art card shows under the stage card ("raikon", "akari"), or null.</summary>
        public string BossArt;
        /// <summary>The painted boss card texture key ("boss_akari", "boss_raikon") when available, or null.</summary>
        public string BossCardArt;
        /// <summary>The boss's kanji for her/his record ("霧" for Akari), or empty.</summary>
        public string Kanji;
        /// <summary>A sub-boss stage's foe (its character id, "kuroe"), shown in the card's portrait; null for other stages.</summary>
        public string PortraitFoe;
        /// <summary>The foe's name, title and taunt for the portrait's nameplate and the card's quote (empty when it has none).</summary>
        public string FoeName, FoeTitle, Taunt;
        /// <summary>The gear the stage gives on its first clear, in the order the rules grant it.</summary>
        public StageSpoil[] Spoils = new StageSpoil[0];
    }

    /// <summary>One item a stage gives when it is cleared, and whether the player has it already.</summary>
    public sealed class StageSpoil
    {
        public GearKind Kind;
        public string Id, Name;
        public bool Owned;
    }

    /// <summary>
    /// What the campaign map shows, worked out from the save (JS renderCampaign): the chapters with their state, the stages
    /// of the open chapter with locked / open / cleared, the story frontier and the card of the selected stage. Plain data;
    /// the map screen only draws it.
    /// </summary>
    public sealed class CampaignView
    {
        public ChapterView[] Chapters;
        public ChapterView Chapter;
        public StageView[] Stages;
        public StageCard Card;

        static readonly string[] Roman = { "I", "II", "III", "IV", "V", "VI", "VII", "VIII", "IX", "X" };
        static readonly string[] ThreatLabels = { "Calm", "Tense", "Fierce", "Brutal", "Mythic" };

        public static string RomanOf(int n) { return n >= 1 && n <= Roman.Length ? Roman[n - 1] : n.ToString(); }

        public static string KindName(string kind)
        {
            switch (kind)
            {
                case "stretch": return "Stretch";
                case "subboss": return "Sub-boss";
                case "boss": return "Main boss";
                case "spar": return "Memory spar";
                default: return kind;
            }
        }

        /// <summary>
        /// Builds the view of <paramref name="chapterId"/> (falls back to the first chapter). With no stage selected the card
        /// shows the first open stage of the chapter, or its first stage when nothing is open.
        /// </summary>
        public static CampaignView Build(SaveData save, string chapterId, string selectedStageId)
        {
            var chapters = GameRules.Chapters;
            var open = GameRules.Chapter(chapterId) ?? chapters[0];
            string next = GameRules.NextStage(save);

            var v = new CampaignView { Chapters = new ChapterView[chapters.Length] };
            for (int i = 0; i < chapters.Length; i++)
            {
                var c = chapters[i];
                var p = GameRules.ChapterProgress(save, c.Id);
                v.Chapters[i] = new ChapterView
                {
                    Id = c.Id, Name = c.Name, Title = c.Title, Place = c.Place,
                    Done = p.Done, Total = p.Total,
                    Selected = c.Id == open.Id, Preview = c.Stages[0].ComingSoon,
                    State = GameRules.IsChapterComplete(save, c.Id) ? ChapterState.Cleared
                        : GameRules.IsChapterUnlocked(save, c.Id) ? ChapterState.Open : ChapterState.Locked,
                };
                if (c.Id == open.Id) v.Chapter = v.Chapters[i];
            }

            CampaignStage selected = GameRules.Stage(selectedStageId);
            if (selected == null || selected.Chapter != open.Id)
            {
                selected = null;
                foreach (var st in open.Stages)
                    if (GameRules.IsStageUnlocked(save, st.Id) && !GameRules.IsStageComplete(save, st.Id)) { selected = st; break; }
                if (selected == null) selected = open.Stages[0];
            }

            v.Stages = new StageView[open.Stages.Length];
            bool compact = open.Id is "act3" or "act4" or "witness";
            var counts = new System.Collections.Generic.Dictionary<string, int>();
            for (int i = 0; i < open.Stages.Length; i++)
            {
                var st = open.Stages[i];
                int n;
                counts.TryGetValue(st.Kind, out n);
                counts[st.Kind] = ++n;
                var state = st.ComingSoon ? StageState.ComingSoon
                    : GameRules.IsStageComplete(save, st.Id) ? StageState.Cleared
                    : GameRules.IsStageUnlocked(save, st.Id) ? StageState.Open : StageState.Locked;
                bool isNext = !st.ComingSoon && st.Id == next;
                bool big = st.Kind == StageKind.Stretch || st.Kind == StageKind.Spar;
                string typeLine = st.ComingSoon ? "" : isNext ? KindName(st.Kind) + " · Next" : st.Kind == "boss" ? "Main boss" : big ? KindName(st.Kind) : "";
                if (compact && st.Kind == StageKind.SubBoss && !isNext) typeLine = KindName(st.Kind);
                string cardArt = st.ComingSoon && st.Kind == StageKind.Boss ? PaintedCard(open) : null;
                v.Stages[i] = new StageView
                {
                    Id = st.Id, Name = st.Name, Kind = st.Kind, Number = n, State = state, IsNext = isNext,
                    Selected = st.Id == selected.Id,
                    Label = compact ? st.Foe ?? st.Name : st.Name,
                    TypeLine = typeLine,
                    Big = big,
                    ComingSoon = st.ComingSoon,
                    CardArt = cardArt,
                    Kanji = st.Kanji ?? "",
                    FoeName = st.Foe ?? "",
                    FoeTitle = st.FoeTitle ?? "",
                    Glyph = st.Kind == StageKind.Boss ? ((compact || string.IsNullOrEmpty(open.BossArt)) && !string.IsNullOrEmpty(st.Kanji) ? st.Kanji : "戦")
                        : st.Kind == StageKind.SubBoss ? st.Kanji ?? "鬼" : st.Kind == StageKind.Spar ? "弟" : RomanOf(n),
                };
            }

            v.Card = BuildCard(save, open, selected, v.Stages);
            return v;
        }

        // Only chapters with a painted record supply a key. The fortress has no such asset.
        static string PaintedCard(CampaignChapter ch) => string.IsNullOrEmpty(ch.BossArt) ? null : "boss_" + ch.BossArt;

        static StageCard BuildCard(SaveData save, CampaignChapter ch, CampaignStage sel, StageView[] stages)
        {
            bool unlocked = GameRules.IsStageUnlocked(save, sel.Id), done = GameRules.IsStageComplete(save, sel.Id);
            var foe = JsTables.Enemy(sel.Enemy);
            int number = 0;
            foreach (var s in stages) if (s.Id == sel.Id) number = s.Number;
            bool numbered = sel.Kind == "stretch" && ch.Stages.Length > 1;      // a sub-boss is named, not numbered (SAN-134)

            string desc;
            if (sel.Kind == "stretch" && sel.Road != null)
            {
                int e = sel.Road.Encounters.Length;
                desc = e == 0 ? "Walk to the fortress toll." : e + (e == 1 ? " encounter holds the road." : " encounters hold the road.");
            }
            else
            {
                string name = sel.Foe ?? (foe != null ? foe.Name : sel.Name);
                string title = sel.FoeTitle ?? (foe != null ? foe.Title : null);
                desc = name + (string.IsNullOrEmpty(title) ? "" : ", " + title) + ".";
                if (foe != null && !string.IsNullOrEmpty(foe.Taunt)) desc += " “" + foe.Taunt + "”";
            }

            if (sel.Chapter == "act4" && sel.Road != null)
            {
                int waves = 0;
                bool climbs = false;
                foreach (var fight in sel.Road.Encounters)
                {
                    waves += fight.Waves.Length;
                    climbs |= fight.Arena.Ledges.Length > 0;
                }
                desc = (climbs ? "Climbing road" : "Open road") + " · " + sel.Road.Encounters.Length + " encounters · " + waves + " waves";
                if (foe != null) desc += "\n" + foe.Name + " — " + foe.Title;
            }

            bool sub = sel.Kind == StageKind.SubBoss;
            bool boss = sel.Kind == StageKind.Boss;
            bool comingSoon = sel.ComingSoon;
            double lit = ch.Diff + (boss || (foe != null && foe.Type == "boss") ? 1 : foe != null && foe.Type == "sub" ? 0.5 : 0);
            int dl = (int)Math.Max(0, Math.Min(4, lit));
            var reward = GameRules.StageRewardPreview(save, sel.Id);
            string bossArt = boss && !string.IsNullOrEmpty(ch.BossArt) ? ch.BossArt : null;
            bool stands = sub || boss && bossArt == null && !comingSoon;        // bosses without reveal art use the sub-boss portrait
            return new StageCard
            {
                StageId = sel.Id,
                Title = sel.Name,
                KindLine = ch.Name + " · " + KindName(sel.Kind) + (numbered ? " " + RomanOf(number) : ""),
                Description = desc,
                // the spar's button goes straight into the fight, where the others open the loadout, and says so
                Action = comingSoon ? "Coming soon" : !unlocked ? "Locked" : done ? "Replay" : sel.Kind == StageKind.Spar ? "Spar" : "Fight",
                CanStart = !comingSoon && unlocked,
                Locked = comingSoon || !unlocked,
                Cleared = done,
                ComingSoon = comingSoon,
                RecommendedPower = sel.RecommendedPower,
                Coins = reward.Coins,
                Gems = reward.Gems,
                Threat = Math.Min(3, Math.Max(1, dl)),
                ThreatLabel = ThreatLabels[dl],
                BossArt = bossArt,
                BossCardArt = boss ? PaintedCard(ch) : null,
                Kanji = sel.Kanji ?? "",
                PortraitFoe = stands ? sel.Enemy : null,
                FoeName = sub || boss ? (sel.Foe ?? (foe != null ? foe.Name : sel.Name)) : "",
                FoeTitle = sub || boss ? (sel.FoeTitle ?? (foe != null ? foe.Title : null)) ?? "" : "",
                Taunt = stands && foe != null && !string.IsNullOrEmpty(foe.Taunt) ? foe.Taunt : "",
                Spoils = SpoilsOf(save, sel),
            };
        }

        /// <summary>What the stage's first clear grants (GameRules.GrantStageReward): withheld items and New Game+ drops outside it are left out.</summary>
        static StageSpoil[] SpoilsOf(SaveData save, CampaignStage st)
        {
            var list = new System.Collections.Generic.List<StageSpoil>();
            if (st.Reward == null) return list.ToArray();
            void Add(GearKind kind, string[] ids)
            {
                if (ids == null) return;
                foreach (var id in ids)
                {
                    var it = GameRules.Item(kind, id);
                    if (it == null || GameRules.IsWithheld(kind, id) || (it.NgOnly && save.ng <= 0)) continue;
                    list.Add(new StageSpoil { Kind = kind, Id = id, Name = it.Name, Owned = GameRules.Owns(save, kind, id) });
                }
            }
            Add(GearKind.Weapons, st.Reward.Weapons);
            Add(GearKind.Armors, st.Reward.Armors);
            return list.ToArray();
        }
    }
}
