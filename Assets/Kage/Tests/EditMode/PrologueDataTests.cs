using System.Linq;
using NUnit.Framework;
using Kage.Rules;

namespace Kage.Tests
{
    /// <summary>
    /// The Prologue's road (SAN-96), now one road of the stage table (SAN-137): the JS steps and the tutorial Hollow's encounter, with the
    /// parry step, the Hollow Shade encounter and the practice partner hints as ordinary rows. Expected numbers are the JS stage data
    /// (10-data.js: the Empty Village, 4200 px, steps at 0, 520, 1000, 1420, 1780 px) and SAN-96's additions (parry 1600 px, the Shade at
    /// 3450 / 4050 px), divided by 115 px per metre (ADR-0010).
    /// </summary>
    public class PrologueDataTests
    {
        const double Px = 115.0;

        [Test]
        public void The_JS_prompts_sit_where_the_JS_data_puts_them()
        {
            var d = StretchData.FromStage("prologue.1");
            double[] px = { 0, 520, 1000, 1420, 1780 };
            string[] steps = { "move", "jump", "attack", "guard", "dodge" };
            foreach (var (step, at) in steps.Zip(px, (s, p) => (s, p)))
                Assert.AreEqual(at / Px, d.Prompts.Single(p => p.Step == step).At, 1e-4, step);
        }

        [Test]
        public void A_parry_step_sits_between_guard_and_dodge()
        {
            var d = StretchData.FromStage("prologue.1");
            CollectionAssert.AreEqual(new[] { "move", "jump", "attack", "guard", "parry", "dodge" }, d.Prompts.Select(p => p.Step).ToArray(),
                "move, jump, attack, guard, parry, dodge");
            var guard = d.Prompts.Single(p => p.Step == "guard");
            var parry = d.Prompts.Single(p => p.Step == "parry");
            var dodge = d.Prompts.Single(p => p.Step == "dodge");
            Assert.AreEqual(1600 / Px, parry.At, 1e-4);
            Assert.Greater(parry.At, guard.At);
            Assert.Less(parry.At, dodge.At);
            for (int i = 1; i < d.Prompts.Length; i++) Assert.Greater(d.Prompts[i].At, d.Prompts[i - 1].At, "in road order");
        }

        [Test]
        public void Guard_parry_and_dodge_are_practised_against_the_tutorial_Hollow_and_the_rest_need_no_partner()
        {
            var d = StretchData.FromStage("prologue.1");
            foreach (var p in d.Prompts)
            {
                bool practice = p.Step is "guard" or "parry" or "dodge";
                Assert.AreEqual(practice ? "hollow_tutorial" : null, p.Partner, p.Step);
            }
        }

        [Test]
        public void Every_prompt_has_a_verb_in_the_glossary_s_words_and_a_hint()
        {
            var d = StretchData.FromStage("prologue.1");
            CollectionAssert.AreEqual(new[] { "Move", "Jump", "Attack", "Guard", "Parry", "Dodge" }, d.Prompts.Select(p => p.Verb).ToArray());
            foreach (var p in d.Prompts) Assert.IsNotEmpty(p.Hint, p.Step);
            Assert.AreEqual("Press Guard just before the blow lands", d.Prompts.Single(p => p.Step == "parry").Hint);
        }

        [Test]
        public void The_tutorial_Hollow_encounter_then_the_Hollow_Shade_encounter()
        {
            var d = StretchData.FromStage("prologue.1");
            Assert.AreEqual(2, d.Encounters.Length);
            Assert.AreEqual(2600 / Px, d.Encounters[0].X, 1e-4);
            Assert.AreEqual(3200 / Px, d.Encounters[0].Gate, 1e-4);
            CollectionAssert.AreEqual(new[] { "hollow_tutorial" }, d.Encounters[0].Waves.Single());
            Assert.AreEqual(3450 / Px, d.Encounters[1].X, 1e-4);
            Assert.AreEqual(4050 / Px, d.Encounters[1].Gate, 1e-4);
            CollectionAssert.AreEqual(new[] { "hollow_shade" }, d.Encounters[1].Waves.Single());
            Assert.Greater(d.Encounters[1].X, d.Encounters[0].Gate, "the second encounter starts beyond the first gate");
            Assert.LessOrEqual(d.Encounters[1].Gate, d.Length - StretchData.EndReach, "the road still has its end beyond the last gate");
        }

        [Test]
        public void The_road_opens_and_closes_with_the_story_script_s_scenes()
        {
            var d = StretchData.FromStage("prologue.1");
            Assert.AreEqual("prologue.1.before", d.SceneBefore);
            Assert.AreEqual("prologue.1.after", d.SceneAfter);
        }

        [Test]
        public void The_road_is_the_JS_length_and_start_and_names_its_chapter()
        {
            var d = StretchData.FromStage("prologue.1");
            Assert.AreEqual(4200 / Px, d.Length, 1e-4);
            Assert.AreEqual(160 / Px, d.Start, 1e-4);
            Assert.AreEqual("The Ruined Village", d.Name, "the screenplay's name (SAN-134)");
            Assert.AreEqual("Prologue", d.ChapterName);
        }

        [Test]
        public void The_Act_I_stretches_and_the_dev_road_carry_no_prompts()
        {
            foreach (var id in new[] { "act1.stretch1", "act1.stretch2", "act1.stretch3", "act1.stretch4", StretchData.DevFootmenId })
                CollectionAssert.IsEmpty(StretchData.FromId(id).Prompts, id);
        }
    }
}
