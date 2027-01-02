using System.Linq;
using NUnit.Framework;
using Kage.Rules;

namespace Kage.Tests
{
    // What the campaign map shows (SAN-67): chapters and stages with their locked / open / cleared state taken from the
    // save, and the stage card's words and reward. CampaignView is the pure view model under the map screen.
    public class CampaignViewTests
    {
        static CampaignView View(SaveData save, string chapter = "prologue", string selected = null)
        {
            return CampaignView.Build(save, chapter, selected);
        }

        [Test]
        public void The_map_covers_the_prologue_act_one_the_interlude_and_act_two_in_story_order()
        {
            var v = View(GameRules.DefaultSave(false));
            CollectionAssert.AreEqual(new[] { "prologue", "act1", "interlude", "act2", "interlude2", "act3", "act4", "witness" }, v.Chapters.Select(c => c.Id).ToArray());
            Assert.AreEqual("The Man With No Past", v.Chapters[0].Title, "the screenplay's title (SAN-134)");
            Assert.AreEqual("The Missing Brother", v.Chapters[1].Title);
            Assert.AreEqual("Brothers", v.Chapters[2].Title, "SAN-158");
            Assert.AreEqual("The City of Echoes", v.Chapters[3].Title, "SAN-161");
        }

        // ---------------------------------------------------------------- the Interlude (SAN-158)

        static SaveData ActOneCleared()
        {
            var save = GameRules.DefaultSave(false);
            foreach (var st in GameRules.Stages) { GameRules.MarkStageCleared(save, st.Id); if (st.Id == "act1.boss") break; }
            return save;
        }

        [Test]
        public void The_interlude_is_one_large_slot_marked_with_the_younger_brother_glyph()
        {
            var v = View(ActOneCleared(), "interlude");
            Assert.AreEqual(1, v.Stages.Length);
            var slot = v.Stages[0];
            Assert.AreEqual("interlude.spar", slot.Id);
            Assert.AreEqual("spar", slot.Kind);
            Assert.AreEqual("弟", slot.Glyph);
            Assert.IsTrue(slot.Big, "drawn large, like a stretch (JS: stretch, spar and scene nodes are big)");
            Assert.AreEqual("The Spar", slot.Label);
            Assert.AreEqual(StageState.Open, slot.State);
            Assert.IsTrue(slot.IsNext);
            Assert.AreEqual("Memory spar · Next", slot.TypeLine);
        }

        [Test]
        public void The_interlude_slot_is_locked_until_raikon_falls()
        {
            var v = View(GameRules.DefaultSave(false), "interlude");
            Assert.AreEqual(StageState.Locked, v.Stages[0].State);
            Assert.AreEqual(ChapterState.Locked, v.Chapters[2].State);
            Assert.AreEqual(ChapterState.Open, View(ActOneCleared(), "interlude").Chapters[2].State);
        }

        [Test]
        public void The_spar_card_names_young_rem_and_pays_nothing()
        {
            var card = View(ActOneCleared(), "interlude").Card;
            Assert.AreEqual("interlude.spar", card.StageId);
            Assert.AreEqual("The Spar", card.Title);
            Assert.AreEqual("Interlude · Memory spar", card.KindLine);
            StringAssert.StartsWith("Rem, Young Rem.", card.Description);
            Assert.AreEqual("Spar", card.Action, "it goes into the fight, with no loadout");
            Assert.IsTrue(card.CanStart);
            Assert.AreEqual(0, card.Coins);
            Assert.AreEqual(0, card.Gems);
            Assert.IsEmpty(card.Spoils);
            Assert.IsNull(card.BossArt);
        }

        [Test]
        public void Every_other_slot_keeps_its_glyph()
        {
            var v = View(GameRules.DefaultSave(true), "act1");
            Assert.AreEqual("I", v.Stages[0].Glyph, "a stretch shows its numeral");
            Assert.AreEqual("鬼", v.Stages[1].Glyph, "a sub-boss its oni");
            Assert.AreEqual("戦", v.Stages[8].Glyph, "the boss its crossed swords");
            Assert.IsTrue(v.Stages[0].Big);
            Assert.IsFalse(v.Stages[1].Big);
            Assert.IsFalse(v.Stages[8].Big);
        }

        [Test]
        public void A_fresh_save_has_only_the_first_stage_open()
        {
            var save = GameRules.DefaultSave(false);
            Assert.AreEqual(StageState.Open, View(save, "prologue").Stages[0].State);
            var act1 = View(save, "act1");
            foreach (var st in act1.Stages) Assert.AreEqual(StageState.Locked, st.State, st.Id);
            Assert.AreEqual(ChapterState.Open, View(save).Chapters[0].State);
            Assert.AreEqual(ChapterState.Locked, View(save).Chapters[1].State);
        }

        [Test]
        public void Clearing_a_stage_opens_the_next_one_in_order()
        {
            var save = GameRules.DefaultSave(false);
            GameRules.MarkStageCleared(save, "prologue.1");
            var prologue = View(save, "prologue");
            Assert.AreEqual(StageState.Cleared, prologue.Stages[0].State);
            Assert.AreEqual(ChapterState.Cleared, prologue.Chapters[0].State);
            var act1 = View(save, "act1");
            Assert.AreEqual(StageState.Open, act1.Stages[0].State);
            Assert.AreEqual(StageState.Locked, act1.Stages[1].State, "the second stage waits for the first");
            Assert.AreEqual(ChapterState.Open, act1.Chapters[1].State);
        }

        [Test]
        public void The_next_stage_is_marked_as_the_story_frontier()
        {
            var save = GameRules.DefaultSave(false);
            GameRules.MarkStageCleared(save, "prologue.1");
            GameRules.MarkStageCleared(save, "act1.stretch1");
            var act1 = View(save, "act1");
            Assert.IsTrue(act1.Stages.Single(s => s.Id == "act1.sub1").IsNext);
            Assert.AreEqual(1, act1.Stages.Count(s => s.IsNext));
        }

        [Test]
        public void Dev_mode_shows_every_stage_unlocked()
        {
            var save = GameRules.SetDevMode(GameRules.DefaultSave(false), true);
            foreach (var chId in new[] { "prologue", "act1" })
            {
                var v = View(save, chId);
                foreach (var st in v.Stages) Assert.AreEqual(StageState.Open, st.State, st.Id);
            }
            Assert.IsTrue(View(save).Chapters.All(c => c.Preview == (c.State == ChapterState.Locked)));
        }

        [Test]
        public void Chapter_progress_counts_cleared_stages()
        {
            var save = GameRules.DefaultSave(false);
            GameRules.MarkStageCleared(save, "prologue.1");
            GameRules.MarkStageCleared(save, "act1.stretch1");
            GameRules.MarkStageCleared(save, "act1.sub1");
            var v = View(save, "act1");
            Assert.AreEqual(2, v.Chapters[1].Done);
            Assert.AreEqual(9, v.Chapters[1].Total);
            Assert.AreEqual(9, v.Chapters[3].Total, "four roads, four sub-bosses and Akari");
            Assert.AreEqual(1, v.Chapters[0].Done);
            Assert.AreEqual(1, v.Chapters[2].Total, "the Interlude is its one spar (SAN-158)");
            Assert.AreEqual(0, v.Chapters[2].Done);
        }

        [Test]
        public void Act_one_lists_four_stretches_four_sub_bosses_and_the_boss()
        {
            var v = View(GameRules.DefaultSave(false), "act1");
            Assert.AreEqual(9, v.Stages.Length);
            Assert.AreEqual(4, v.Stages.Count(s => s.Kind == "stretch"));
            Assert.AreEqual(4, v.Stages.Count(s => s.Kind == "subboss"));
            Assert.AreEqual("boss", v.Stages.Last().Kind);
            Assert.AreEqual("act1.boss", v.Stages.Last().Id);
        }

        [Test]
        public void A_stage_card_says_what_the_stage_is_and_what_it_pays()
        {
            var save = GameRules.DefaultSave(false);
            var card = View(save, "prologue", "prologue.1").Card;
            Assert.AreEqual("prologue.1", card.StageId);
            Assert.AreEqual("The Ruined Village", card.Title);
            Assert.AreEqual("Prologue · Stretch", card.KindLine);
            Assert.AreEqual("Fight", card.Action);
            Assert.IsTrue(card.CanStart);
            Assert.AreEqual(GameRules.StageRewardPreview(save, "prologue.1").Coins, card.Coins);
            StringAssert.Contains("2 encounters", card.Description, "the Prologue road has the tutorial Hollow and the Hollow Shade (SAN-96)");
        }

        [Test]
        public void A_locked_stage_card_cannot_be_started()
        {
            var card = View(GameRules.DefaultSave(false), "act1", "act1.stretch2").Card;
            Assert.AreEqual("Locked", card.Action);
            Assert.IsFalse(card.CanStart);
        }

        [Test]
        public void A_cleared_stage_card_offers_a_replay()
        {
            var save = GameRules.DefaultSave(false);
            GameRules.MarkStageCleared(save, "prologue.1");
            var card = View(save, "prologue", "prologue.1").Card;
            Assert.AreEqual("Replay", card.Action);
            Assert.IsTrue(card.CanStart);
            Assert.IsTrue(card.Cleared);
        }

        [Test]
        public void A_boss_stage_card_is_named_after_the_boss_and_shows_the_boss_art()
        {
            var save = GameRules.SetDevMode(GameRules.DefaultSave(false), true);
            var card = View(save, "act1", "act1.boss").Card;
            Assert.AreEqual("Raikon — The Gate Bridge", card.Title);
            Assert.AreEqual("Act I · Main boss", card.KindLine);
            Assert.AreEqual("raikon", card.BossArt);
            Assert.IsNull(View(save, "act1", "act1.sub1").Card.BossArt);
        }

        [TestCase("act1", "raikon")]
        [TestCase("act2", "akari")]
        [TestCase("act3", "takashi")]
        public void Boss_reveal_uses_the_campaign_art_in_CoreUI(string chapter, string boss)
        {
            var view = View(GameRules.DefaultSave(false), chapter, chapter + ".boss");
            Assert.AreEqual(boss, view.Card.BossArt);
            Assert.IsNull(view.Card.PortraitFoe);
            if (chapter == "act3") Assert.AreEqual("父", view.Stages.Single(s => s.Selected).Glyph);

            var key = "UI/Img/reveal_" + boss;
            var art = CoreContent.Load<UnityEngine.Texture2D>(key);
            Assert.IsNotNull(art);
            var index = UnityEditor.AssetDatabase.LoadAssetAtPath<CoreIndex>("Assets/Kage/Content/CoreIndex.asset");
            int slot = System.Array.IndexOf(index.paths, key);
            Assert.GreaterOrEqual(slot, 0);
            Assert.AreEqual(art, index.assets[slot]);
        }

        [Test]
        public void Tsugumis_campaign_card_names_her_and_has_no_gear_spoils()
        {
            var save = GameRules.SetDevMode(GameRules.DefaultSave(false), true);
            var card = View(save, "act2", "act2.sub1").Card;
            Assert.AreEqual("Tsugumi, the Memory Courier", card.Title);
            Assert.AreEqual("Tsugumi", card.FoeName);
            Assert.AreEqual("the Memory Courier", card.FoeTitle);
            Assert.AreEqual(Tsugumi.Id, card.PortraitFoe);
            Assert.IsTrue(card.CanStart);
            Assert.IsEmpty(card.Spoils);
        }

        [Test]
        public void Sayos_campaign_card_names_her_and_has_no_gear_spoils()
        {
            var save = GameRules.SetDevMode(GameRules.DefaultSave(false), true);
            var card = View(save, "act2", "act2.sub2").Card;
            Assert.AreEqual("Sayo, the Quiet Hand", card.Title);
            Assert.AreEqual("Sayo", card.FoeName);
            Assert.AreEqual("the Quiet Hand", card.FoeTitle);
            Assert.AreEqual(Sayo.Id, card.PortraitFoe);
            Assert.IsTrue(card.CanStart);
            Assert.IsEmpty(card.Spoils);
        }

        [Test]
        public void A_sub_boss_card_names_the_foe_and_its_title()
        {
            var save = GameRules.SetDevMode(GameRules.DefaultSave(false), true);
            var card = View(save, "act1", "act1.sub1").Card;
            Assert.AreEqual("Kuroe, the Ink Censor", card.Title, "a sub-boss stage is named after its foe, never 'Sub-boss I' (SAN-134)");
            Assert.AreEqual("Act I · Sub-boss", card.KindLine, "named, not numbered");
            StringAssert.Contains("Kuroe, the Ink Censor", card.Description);
        }

        [Test]
        public void A_sub_boss_card_carries_its_portrait_foe_and_the_gear_he_gives_up()
        {
            var save = GameRules.DefaultSave(false);
            var card = View(save, "act1", "act1.sub1").Card;
            Assert.AreEqual("kuroe", card.PortraitFoe);
            Assert.AreEqual("Kuroe", card.FoeName);
            Assert.AreEqual("the Ink Censor", card.FoeTitle);
            Assert.IsEmpty(card.Spoils);

            // only a sub-boss card is drawn with the foe himself
            Assert.IsNull(View(save, "act1", "act1.stretch1").Card.PortraitFoe);
            Assert.IsNull(View(save, "act1", "act1.boss").Card.PortraitFoe);
        }

        [Test]
        public void With_no_stage_selected_the_card_shows_the_first_open_stage_of_the_chapter()
        {
            var save = GameRules.DefaultSave(false);
            GameRules.MarkStageCleared(save, "prologue.1");
            var v = View(save, "act1");
            Assert.AreEqual("act1.stretch1", v.Card.StageId);
        }
    }
}
