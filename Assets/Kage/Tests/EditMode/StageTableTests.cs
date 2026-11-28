using System.Linq;
using Kage.Rules;
using NUnit.Framework;

namespace Kage.Tests
{
    /// <summary>
    /// What the Unity stage table (SAN-137, ADR-0011) holds beyond today's values: the clues where the screenplay puts them, each stage's
    /// story scene ids lined up with the story script, and no campaign table left in the JS export. Values that did not change are in
    /// <see cref="StageTableParityTests"/>; names, titles and locations in <see cref="ScreenplayTests"/>.
    /// </summary>
    public class StageTableTests
    {
        static bool InAnEncounter(StretchData d, double x) => d.Encounters.Any(e => x >= e.X && x <= e.Gate);

        [Test]
        public void The_Prologue_clues_are_the_recording_the_photograph_and_Takashi_s_torn_note()
        {
            var clues = StretchData.FromStage("prologue.1").Clues;
            CollectionAssert.AreEqual(new[] { "recording", "photograph", "note" }, clues.Select(c => c.Id));
            CollectionAssert.AreEqual(new[] { ClueKind.Recording, ClueKind.Photograph, ClueKind.Letter }, clues.Select(c => c.Kind));
            CollectionAssert.AreEqual(new[] { "A broken recording", "A scratched photograph", "Takashi's torn note" }, clues.Select(c => c.Label));
        }

        [Test]
        public void The_Prologue_clues_all_lie_in_the_first_ruined_house_before_the_tutorial_Hollow()
        {
            var d = StretchData.FromStage("prologue.1");
            double left = HoshimuraBackdrop.ClueHouseX, right = HoshimuraBackdrop.ClueHouseX + HoshimuraBackdrop.ClueHouseW;
            foreach (var c in d.Clues)
            {
                Assert.That(c.X, Is.InRange(left, right), c.Id + ": inside the clue house's span");
                Assert.Less(c.X, d.Encounters[0].X, c.Id + ": before the tutorial Hollow's encounter");
            }
            for (int i = 1; i < d.Clues.Length; i++) Assert.Greater(d.Clues[i].X, d.Clues[i - 1].X, "in road order");
        }

        [Test]
        public void The_Act_I_clues_are_the_sword_marks_the_burnt_report_and_Takashi_s_recording_on_the_archive_road()
        {
            var clues = StretchData.FromStage("act1.stretch4").Clues;
            CollectionAssert.AreEqual(new[] { "marks", "report", "recording" }, clues.Select(c => c.Id));
            CollectionAssert.AreEqual(new[] { ClueKind.SwordMarks, ClueKind.Report, ClueKind.Recording }, clues.Select(c => c.Kind));
            CollectionAssert.AreEqual(new[] { "Crossed sword marks", "A burnt mission report", "Takashi's recording" }, clues.Select(c => c.Label));
        }

        [Test]
        public void The_archive_clues_lie_on_the_road_outside_its_encounters()
        {
            var d = StretchData.FromStage("act1.stretch4");
            foreach (var c in d.Clues)
            {
                Assert.That(c.X, Is.InRange(d.Start, d.Length - StretchData.EndReach), c.Id + ": on the road, before its end");
                Assert.IsFalse(InAnEncounter(d, c.X), c.Id + ": outside every encounter");
            }
        }

        [TestCase("act1.stretch1")]
        [TestCase("act1.stretch2")]
        [TestCase("act1.stretch3")]
        public void The_first_three_Act_I_roads_have_no_clues(string stage)
        {
            CollectionAssert.IsEmpty(StretchData.FromStage(stage).Clues);
        }

        [Test]
        public void Clue_ids_are_unique_on_each_road()
        {
            foreach (var st in GameRules.Stages.Where(s => s.Road != null))
            {
                var ids = StretchData.FromStage(st.Id).Clues.Select(c => c.Id).ToArray();
                CollectionAssert.AllItemsAreUnique(ids, st.Id);
            }
        }

        [Test]
        public void A_stage_names_its_story_scenes_by_the_story_script_s_convention()
        {
            foreach (var st in GameRules.Stages)
            {
                if (st.SceneBefore != null) Assert.AreEqual(st.Id + ".before", st.SceneBefore, st.Id);
                if (st.SceneAfter != null) Assert.AreEqual(st.Id + ".after", st.SceneAfter, st.Id);
            }
            Assert.AreEqual("prologue.1.before", GameRules.Stage("prologue.1").SceneBefore, "the Prologue opening");
            foreach (var id in new[] { "act1.sub1", "act1.sub2", "act1.sub3", "act1.sub4", "act1.boss" })
            {
                Assert.IsNotNull(GameRules.Stage(id).SceneBefore, id + ": a conversation before the fight");
                Assert.IsNotNull(GameRules.Stage(id).SceneAfter, id + ": a conversation after the fight");
            }
        }

        [Test]
        public void Every_before_and_after_scene_of_the_story_script_is_the_one_its_stage_names()
        {
            StoryScripts.Reload();
            var script = StoryScripts.Main;
            foreach (var sc in script.scenes.Where(s => s.hook == StoryHook.Before || s.hook == StoryHook.After))
            {
                var st = GameRules.Stage(sc.stage);
                Assert.IsNotNull(st, sc.id);
                Assert.AreEqual(sc.hook == StoryHook.Before ? st.SceneBefore : st.SceneAfter, sc.id, $"{sc.id}: the {sc.hook} scene of {sc.stage}");
            }
            Assert.IsNotNull(script.Scene(GameRules.Stage("prologue.1").SceneBefore), "the Prologue opening the table names is in the script");
        }

        [Test]
        public void The_JS_export_no_longer_carries_a_campaign_table()
        {
            Assert.IsNull(typeof(JsTables).GetField("Chapters"), "the export writes no Chapters");
            Assert.IsNull(typeof(JsTables).GetMethod("Stage"), "and nothing looks a stage up in it");
            Assert.IsNull(typeof(JsTables).GetProperty("Stages"));
        }
    }
}
