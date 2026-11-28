using System.Linq;
using Kage.Rules;
using NUnit.Framework;

namespace Kage.Tests
{
    /// <summary>
    /// The screenplay's layer over the campaign (SAN-134, ADR-0011): every Prologue and Act I stage has a location, the chapters carry the
    /// screenplay's titles and the stages its names, and a sub-boss stage is named after its foe. The generated JS rows stay as exported.
    /// </summary>
    public class ScreenplayTests
    {
        [TestCase("prologue.1", Location.Hoshimura)]
        [TestCase("act1.stretch1", Location.OuterDistricts)]
        [TestCase("act1.sub1", Location.OuterDistricts)]
        [TestCase("act1.stretch2", Location.CheckpointRow)]
        [TestCase("act1.sub2", Location.CheckpointRow)]
        [TestCase("act1.stretch3", Location.ArchiveOutskirts)]
        [TestCase("act1.sub3", Location.ArchiveOutskirts)]
        [TestCase("act1.stretch4", Location.MilitaryArchive)]
        [TestCase("act1.sub4", Location.MilitaryArchive)]
        [TestCase("act1.boss", Location.GateBridge)]
        public void Every_stage_is_set_in_its_screenplay_location(string stage, Location location)
        {
            Assert.AreEqual(location, GameRules.LocationOf(stage));
        }

        [Test]
        public void Every_campaign_stage_has_a_location()
        {
            foreach (var st in GameRules.Stages)
                Assert.IsTrue(Screenplay.TryLocationOf(st.Id, out _), st.Id);
        }

        [Test]
        public void A_stage_the_screenplay_does_not_place_has_no_location()
        {
            Assert.IsFalse(Screenplay.TryLocationOf("act9.nothing", out _));
            Assert.Throws<System.ArgumentException>(() => GameRules.LocationOf("act9.nothing"));
        }

        [Test]
        public void The_chapters_carry_the_screenplay_titles()
        {
            Assert.AreEqual("Prologue", GameRules.Chapter("prologue").Name);
            Assert.AreEqual("The Man With No Past", GameRules.Chapter("prologue").Title);
            Assert.AreEqual("Act I", GameRules.Chapter("act1").Name);
            Assert.AreEqual("The Missing Brother", GameRules.Chapter("act1").Title);
        }

        [TestCase("prologue.1", "The Ruined Village")]
        [TestCase("act1.stretch1", "The Outer Districts")]
        [TestCase("act1.sub1", "Kuroe, the Ink Censor")]
        [TestCase("act1.stretch2", "Checkpoint Row")]
        [TestCase("act1.sub2", "Garan, the Stormbroken")]
        [TestCase("act1.stretch3", "The Burned Registry")]
        [TestCase("act1.sub3", "Hisame, the Rain Courier")]
        [TestCase("act1.stretch4", "The Ruined Military Archive")]
        [TestCase("act1.sub4", "Shiden, the Last Lieutenant")]
        [TestCase("act1.boss", "Raikon — The Gate Bridge")]
        public void Every_stage_carries_its_screenplay_name(string stage, string name)
        {
            Assert.AreEqual(name, GameRules.Stage(stage).Name);
        }

        [Test]
        public void No_stage_anywhere_is_called_a_numbered_sub_boss()
        {
            foreach (var st in GameRules.Stages) StringAssert.DoesNotStartWith("Sub-boss", st.Name, st.Id);
            foreach (var ch in GameRules.Chapters)
                foreach (var st in ch.Stages) StringAssert.DoesNotStartWith("Sub-boss", st.Name, st.Id);
        }

        [Test]
        public void A_chapter_lists_the_same_renamed_stages_as_the_stage_lookup()
        {
            foreach (var ch in GameRules.Chapters)
                foreach (var st in ch.Stages) Assert.AreSame(GameRules.Stage(st.Id), st, st.Id);
            CollectionAssert.AreEqual(GameRules.Stages.Select(s => s.Id), JsTables.Stages.Select(s => s.Id), "same stages, same order");
        }

        [Test]
        public void The_generated_rows_are_left_as_exported()
        {
            Assert.AreEqual("Sub-boss I", JsTables.Stage("act1.sub1").Name, "ADR-0010: the layer copies, it never writes the generated table");
            Assert.AreEqual("Hoshimura", JsTables.Chapter("prologue").Title);
        }

        [Test]
        public void The_stretch_road_shows_the_screenplay_name_on_its_title_card()
        {
            Assert.AreEqual("The Outer Districts", StretchData.FromStage("act1.stretch1").Name);
            Assert.AreEqual("Act I", StretchData.FromStage("act1.stretch1").ChapterName);
        }
    }
}
