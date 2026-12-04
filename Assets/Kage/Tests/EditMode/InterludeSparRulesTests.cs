using System.Linq;
using Kage.Rules;
using NUnit.Framework;

namespace Kage.Tests
{
    /// <summary>
    /// The Interlude (SAN-158) through the campaign rules: one spar stage after Raikon, opened by his clear (and by an old save that finished
    /// Act I), and the spar's outcome rules: interrupted at 30% health for either brother or at the 45 s clock, no winner, the stage cleared
    /// with no win recorded and nothing paid. Expected values are the JS game's (10-data.js SPAR and the interlude chapter, 15-logic.js
    /// completeStage, fightFormat, sparOutcome).
    /// </summary>
    public class InterludeSparRulesTests
    {
        static SaveData Fresh() => GameRules.DefaultSave(false);

        static void ClearActOne(SaveData save)
        {
            foreach (var st in GameRules.Stages)
            {
                GameRules.MarkStageCleared(save, st.Id);
                if (st.Id == "act1.boss") break;
            }
        }

        static FightResult Result(bool win, double hpLeft = 0.3) => new FightResult { win = win, hpLeft = hpLeft, time = 30 };

        // ---------------------------------------------------------------- the stage table

        [Test]
        public void The_Interlude_comes_after_Act_I_with_the_spar_against_Young_Rem()
        {
            CollectionAssert.AreEqual(new[] { "prologue", "act1", "interlude" }, GameRules.Chapters.Select(c => c.Id).Take(3).ToArray());
            var ch = GameRules.Chapter("interlude");
            Assert.AreEqual("Interlude", ch.Name);
            Assert.AreEqual("Brothers", ch.Title);
            Assert.AreEqual("A memory of the training yard", ch.Place);
            Assert.AreEqual(1, ch.Diff);
            Assert.AreEqual(1, ch.Stages.Length);
            var st = ch.Stages[0];
            Assert.AreEqual("interlude.spar", st.Id);
            Assert.AreEqual(StageKind.Spar, st.Kind);
            Assert.AreEqual("spar", st.Kind);
            Assert.AreEqual("The Spar", st.Name);
            Assert.AreEqual("young_rem", st.Enemy);
            Assert.AreEqual("Rem", st.Foe);
            Assert.AreEqual("Young Rem", st.FoeTitle);
            Assert.AreEqual(Location.TrainingYard, st.Location);
            Assert.IsNull(st.Reward, "the spar gives no gear");
            Assert.IsNull(st.Road);
        }

        [Test]
        public void The_spar_is_played_in_its_own_world_kind_against_Young_Rem()
        {
            Assert.AreEqual(StageWorldKind.Spar, GameRules.WorldKindOf("interlude.spar"));
            CollectionAssert.AreEqual(new[] { "young_rem" }, GameRules.StageFoeIds("interlude.spar"));
            Assert.AreEqual(Location.TrainingYard, GameRules.LocationOf("interlude.spar"));
            Assert.AreEqual("The Training Yard", Screenplay.NameOf(Location.TrainingYard));
        }

        // ---------------------------------------------------------------- unlocking

        [Test]
        public void The_spar_opens_when_Raikon_is_cleared_and_not_before()
        {
            var s = Fresh();
            foreach (var st in GameRules.Stages) { if (st.Id == "act1.boss") break; GameRules.MarkStageCleared(s, st.Id); }
            Assert.IsFalse(GameRules.IsStageUnlocked(s, "interlude.spar"), "Raikon still stands");
            Assert.IsFalse(GameRules.IsChapterUnlocked(s, "interlude"));
            var clear = GameRules.MarkStageCleared(s, "act1.boss");
            Assert.AreEqual("interlude.spar", clear.Next, "the story frontier moves on to the spar");
            Assert.IsTrue(clear.Unlocks.Any(u => u.Kind == "chapter" && u.Id == "interlude"), "the clear opens the Interlude");
            Assert.IsTrue(GameRules.IsStageUnlocked(s, "interlude.spar"));
            Assert.IsTrue(GameRules.IsChapterUnlocked(s, "interlude"));
        }

        [Test]
        public void An_old_save_that_finished_Act_I_opens_the_Interlude_on_load()
        {
            var old = Fresh();
            ClearActOne(old);
            string text = SaveSerializer.Serialize(old);
            var opened = GameRules.OpenSave(text).Save;
            GameRules.NormalizeSave(opened);
            Assert.IsTrue(GameRules.IsStageUnlocked(opened, "interlude.spar"));
            Assert.AreEqual("interlude.spar", GameRules.NextStage(opened));
        }

        [Test]
        public void Save_normalisation_keeps_the_spar_clear_through_a_round_trip()
        {
            var s = Fresh();
            ClearActOne(s);
            GameRules.CompleteStage(s, "interlude.spar", Result(false));
            var back = GameRules.NormalizeSave(GameRules.OpenSave(SaveSerializer.Serialize(s)).Save);
            Assert.IsTrue(GameRules.IsStageComplete(back, "interlude.spar"));
            Assert.IsTrue(GameRules.IsChapterComplete(back, "interlude"));
        }

        [Test]
        public void Dev_mode_opens_the_spar()
        {
            Assert.IsTrue(GameRules.IsStageUnlocked(GameRules.DefaultSave(true), "interlude.spar"));
        }

        // ---------------------------------------------------------------- the outcome

        [TestCase(0.31, 0.31, 10.0, false)]
        [TestCase(0.30, 0.80, 10.0, true)]       // Kage at the threshold
        [TestCase(0.80, 0.30, 10.0, true)]       // Rem at the threshold
        [TestCase(0.10, 0.90, 10.0, true)]
        [TestCase(0.90, 0.90, 44.9, false)]
        [TestCase(0.90, 0.90, 45.0, true)]       // the clock
        public void Takashi_interrupts_at_thirty_percent_for_either_brother_or_at_the_clock(double kageHp, double remHp, double time, bool interrupted)
        {
            Assert.AreEqual(interrupted, GameRules.SparInterrupted(kageHp, remHp, time));
        }

        [Test]
        public void The_spar_format_is_one_round_on_the_JS_clock_with_the_JS_threshold()
        {
            Assert.AreEqual(45.0, GameRules.SparTimer, 1e-9);
            Assert.AreEqual(0.3, GameRules.SparInterruptAt, 1e-9);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void An_interrupted_spar_clears_the_stage_records_no_win_and_pays_nothing(bool kageAhead)
        {
            var s = Fresh();
            ClearActOne(s);
            int coins = s.coins, gems = s.gems, xp = s.xp, wins = s.stats.wins, losses = s.stats.losses;
            var o = GameRules.CompleteStage(s, "interlude.spar", Result(kageAhead));
            Assert.IsTrue(o.Interrupted, "the outcome is 'interrupted'");
            Assert.IsTrue(o.Win, "an interrupted spar counts as clearing the stage");
            Assert.IsTrue(o.FirstClear);
            Assert.IsTrue(GameRules.IsStageComplete(s, "interlude.spar"));
            Assert.AreEqual(0, GameRules.DefeatedCount(s, "interlude.spar"), "nobody won: Young Rem is never recorded as beaten");
            Assert.AreEqual(wins, s.stats.wins, "no win");
            Assert.AreEqual(losses, s.stats.losses, "no loss");
            Assert.AreEqual(0, o.Coins); Assert.AreEqual(0, o.Gems); Assert.AreEqual(0, o.Xp);
            Assert.AreEqual(coins, s.coins); Assert.AreEqual(gems, s.gems); Assert.AreEqual(xp, s.xp);
            Assert.AreEqual("act2.stretch1", o.Next, "SAN-161: Act II opens after the Interlude");
        }

        [Test]
        public void The_spar_card_promises_no_coins_or_gems()
        {
            var s = Fresh();
            ClearActOne(s);
            var p = GameRules.StageRewardPreview(s, "interlude.spar");
            Assert.AreEqual(0, p.Coins);
            Assert.AreEqual(0, p.Gems);
        }
    }
}
