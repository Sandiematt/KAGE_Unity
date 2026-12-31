using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Kage.Rules;

namespace Kage.Tests
{
    // Act II is unlocked before the player's eyes once in a save (ActTwoUnlock): when it is due, that every way into the act comes to it exactly once, and the times of the ceremony and of the
    // change between the acts. On plain saves and the FlowController: no scene, no UI.
    public class ActTwoUnlockTests
    {
        const string Spar = "interlude.spar", First = "act2.stretch1";

        List<string> persisted;

        FlowController Flow(SaveData save)
        {
            persisted = new List<string>();
            return new FlowController(save, s => persisted.Add(SaveSerializer.Serialize(s)));
        }

        /// <summary>A save with every stage before <paramref name="stage"/> cleared.</summary>
        static SaveData Before(string stage)
        {
            var save = GameRules.DefaultSave(false);
            foreach (var s in GameRules.Stages)
            {
                if (s.Id == stage) return save;
                save.cleared[s.Id] = true;
            }
            Assert.Fail("no stage " + stage);
            return null;
        }

        static FightResult Win() { return new FightResult { win = true, hpLeft = 0.8, time = 40, maxCombo = 4 }; }

        /// <summary>What the map does each time it is built with the flow as it is: true when the unlock plays.</summary>
        static bool MapIsBuilt(FlowController f) { return f.Screen == FlowScreen.Campaign && f.TakeActUnlock() == ActUnlock.ActTwo; }

        // ---- the rule ----

        [Test]
        public void Not_due_while_the_act_is_locked()
        {
            Assert.IsFalse(ActUnlock.Due(GameRules.DefaultSave(false), ActUnlock.ActTwo));
            Assert.IsFalse(ActUnlock.Due(Before(Spar), ActUnlock.ActTwo), "the brothers' spar comes first");
            Assert.IsFalse(ActUnlock.Due(null, ActUnlock.ActTwo));
        }

        [Test]
        public void Due_once_the_interlude_is_cleared_and_never_after_it_was_shown()
        {
            var save = Before(First);
            Assert.IsTrue(ActUnlock.Due(save, ActUnlock.ActTwo));
            Assert.IsTrue(ActUnlock.Remember(save, ActUnlock.ActTwo));
            Assert.IsFalse(ActUnlock.Due(save, ActUnlock.ActTwo));
            Assert.IsFalse(ActUnlock.Remember(save, ActUnlock.ActTwo), "it is remembered already");
        }

        [Test]
        public void Only_a_stage_of_the_act_brings_him_to_it()
        {
            var save = Before(First);
            Assert.AreEqual(ActUnlock.ActTwo, ActUnlock.DueAt(save, First));
            Assert.AreEqual(ActUnlock.ActTwo, ActUnlock.DueAt(save, "act2.boss"), "the act's locked stages can be looked at");
            Assert.IsNull(ActUnlock.DueAt(save, Spar));
            Assert.IsNull(ActUnlock.DueAt(save, null));
            Assert.IsNull(ActUnlock.DueAt(save, "act9.nope"));
        }

        [Test]
        public void An_old_save_that_has_played_the_act_does_not_get_it()
        {
            var won = Before("act2.sub1");
            Assert.IsFalse(ActUnlock.Due(won, ActUnlock.ActTwo), "a stage of the act is cleared");

            var earlier = Before(First);
            earlier.defeated[First] = 1;
            Assert.IsFalse(ActUnlock.Due(earlier, ActUnlock.ActTwo), "it was won in an earlier cycle");

            var seen = Before(First);
            GameRules.MarkSceneSeen(seen, First + ".before");
            Assert.IsFalse(ActUnlock.Due(seen, ActUnlock.ActTwo), "he has been in its first stage");
        }

        [Test]
        public void A_dev_save_sees_it_once_even_after_fights_in_the_act()
        {
            var save = GameRules.DefaultSave(true);
            save.cleared["act2.boss"] = true;
            save.defeated["act2.boss"] = 20;
            Assert.IsTrue(ActUnlock.Due(save, ActUnlock.ActTwo));
            ActUnlock.Remember(save, ActUnlock.ActTwo);
            Assert.IsFalse(ActUnlock.Due(save, ActUnlock.ActTwo));
        }

        [Test]
        public void It_is_remembered_in_the_save_file()
        {
            var save = Before(First);
            ActUnlock.Remember(save, ActUnlock.ActTwo);
            var back = GameRules.OpenSave(SaveSerializer.Serialize(save)).Save;
            Assert.IsFalse(ActUnlock.Due(back, ActUnlock.ActTwo));
        }

        // ---- every way into the act ----

        [Test]
        public void From_the_results_of_the_spar_the_map_unlocks_it_once()
        {
            var f = Flow(Before(Spar));
            f.OpenCampaign();
            f.SelectStage(Spar);
            Assert.IsFalse(MapIsBuilt(f));
            f.BeginLoadout();
            if (f.Screen == FlowScreen.Loadout) f.StartStage();
            f.FinishStage(Win());
            Assert.IsNull(f.TakeActUnlock(), "the results are no map");
            f.ContinueFromResults();
            Assert.AreEqual(First, f.SelectedStage);
            int before = persisted.Count;
            Assert.IsTrue(MapIsBuilt(f));
            Assert.AreEqual(before + 1, persisted.Count, "written at once");
            StringAssert.Contains(ActUnlock.ActTwo.Flag, persisted.Last());
            Assert.IsFalse(MapIsBuilt(f), "a second build of the map does not play it");
        }

        [Test]
        public void From_the_titles_campaign_button_the_map_unlocks_it_once()
        {
            var f = Flow(Before(First));
            f.OpenCampaign();
            Assert.IsTrue(MapIsBuilt(f));
            f.Back();
            f.OpenCampaign();
            Assert.IsFalse(MapIsBuilt(f));
        }

        [Test]
        public void Picking_the_act_on_the_map_unlocks_it_once()
        {
            var f = Flow(Before(First));
            f.OpenCampaign();
            f.SelectStage(Spar);
            Assert.IsFalse(MapIsBuilt(f));
            f.SelectStage(First);
            Assert.IsTrue(MapIsBuilt(f));
            f.SelectStage(Spar);
            f.SelectStage(First);
            Assert.IsFalse(MapIsBuilt(f));
        }

        [Test]
        public void The_titles_play_leads_over_the_map_the_first_time_and_to_the_loadout_after_that()
        {
            var f = Flow(Before(First));
            Assert.IsTrue(f.Continue());
            Assert.AreEqual(FlowScreen.Campaign, f.Screen);
            Assert.AreEqual(First, f.SelectedStage);
            Assert.IsNull(f.StageId);
            Assert.IsTrue(MapIsBuilt(f));
            f.Back();
            Assert.IsTrue(f.Continue());
            Assert.AreEqual(FlowScreen.Loadout, f.Screen);
            Assert.AreEqual(First, f.StageId);
        }

        [Test]
        public void An_old_save_in_the_act_goes_straight_to_its_loadout()
        {
            var f = Flow(Before("act2.sub1"));
            Assert.IsTrue(f.Continue());
            Assert.AreEqual(FlowScreen.Loadout, f.Screen);
            f.Back();
            Assert.IsFalse(MapIsBuilt(f));
        }

        // ---- the times ----

        [Test]
        public void The_ceremony_runs_in_order_and_ends_open()
        {
            Assert.Less(ActUnlock.WakeAt, ActUnlock.TurnAt);
            Assert.Less(ActUnlock.TurnAt, ActUnlock.SpillAt);
            Assert.Less(ActUnlock.SpillAt, ActUnlock.TitleAt);
            Assert.LessOrEqual(ActUnlock.SpillAt + ActUnlock.OpenFor, ActUnlock.LandAt, "the night is gone before the map comes alive");
            Assert.LessOrEqual(ActUnlock.LandAt + ActUnlock.TitleFlight, ActUnlock.End);
            Assert.That(ActUnlock.End, Is.InRange(4f, 6f));
            Assert.AreEqual(0f, ActUnlock.Opened(ActUnlock.TurnAt), 1e-4f);
            Assert.AreEqual(ActUnlock.Face, ActUnlock.Opened(ActUnlock.SpillAt), 1e-4f);
            Assert.AreEqual(1f, ActUnlock.Opened(ActUnlock.SpillAt + ActUnlock.OpenFor), 1e-4f);
            float last = 0f;
            for (float t = 0f; t < ActUnlock.End; t += .02f)
            {
                float now = ActUnlock.Opened(t);
                Assert.GreaterOrEqual(now, last - 1e-4f);
                last = now;
            }
        }

        [Test]
        public void The_flow_starts_in_the_middle_and_is_followed_to_every_corner()
        {
            Assert.AreEqual(new UnityEngine.Vector2(800f, 450f), ActOpening.Centre);
            Assert.Less(ActOpening.Radius(0f), -75f, "nothing of the ragged edge is seen before it starts");
            Assert.Greater(ActOpening.Radius(1f), new UnityEngine.Vector2(800f, 450f).magnitude + 75f, "it has passed the corners before the old map is put away");
            // the outer half of the way takes about as long as the inner one
            float Until(System.Func<float, float> openAt, float radius)
            {
                float t = 0f;
                while (ActOpening.Radius(openAt(t)) < radius && t < 10f) t += .01f;
                return t;
            }
            foreach (var openAt in new System.Func<float, float>[] { ActUnlock.Opened, t => MapChange.OpenAt(t, 0f, true) })
                Assert.Greater(Until(openAt, 900f) - Until(openAt, 450f), .5f);
        }

        [Test]
        public void A_slow_frame_holds_the_flow_and_does_not_jump_over_it()
        {
            try
            {
                UiClock.Freeze(10f);
                var time = new UiSteadyTime();
                Assert.AreEqual(0f, time.Step());
                UiClock.Advance(.02f);
                Assert.AreEqual(.02f, time.Step(), 1e-4f);
                UiClock.Advance(.8f);
                Assert.AreEqual(.02f + UiSteadyTime.MaxStep, time.Step(), 1e-4f);
            }
            finally { UiClock.Reset(); }
        }

        [Test]
        public void The_change_opens_and_closes_and_can_be_turned_round_anywhere()
        {
            Assert.Less(MapChange.CloseSeconds, MapChange.OpenSeconds, "back is a little quicker");
            foreach (bool opening in new[] { true, false })
                foreach (float from in new[] { 0f, .3f, .7f, 1f })
                {
                    Assert.AreEqual(from, MapChange.OpenAt(0f, from, opening), 1e-4f, "it goes on from where it was");
                    Assert.AreEqual(opening ? 1f : 0f, MapChange.OpenAt(MapChange.SecondsFrom(from, opening), from, opening), 1e-4f);
                    float last = from;
                    for (float t = 0f; t < 1f; t += .05f)
                    {
                        float now = MapChange.OpenAt(t, from, opening);
                        if (opening) Assert.GreaterOrEqual(now, last - 1e-4f); else Assert.LessOrEqual(now, last + 1e-4f);
                        last = now;
                    }
                }
        }
    }
}
