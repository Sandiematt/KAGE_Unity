using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    // Screen changes that build or put away a 3D world play under a held ink stroke with a loading mark (FlowLoads, ScreenWipe.BeginHold)
    // instead of freezing on the old screen; the menus' shapes keep their triangles between redraws.
    public class FlowLoadsTests
    {
        static FlowWorlds None() { return new FlowWorlds(); }

        // ---- which changes load ----

        [Test]
        public void Menus_with_no_world_change_at_once()
        {
            Assert.IsFalse(FlowLoads.NeedsWorldWork(FlowScreen.Title, None()));
            Assert.IsFalse(FlowLoads.NeedsWorldWork(FlowScreen.Campaign, None()));
            Assert.IsFalse(FlowLoads.NeedsWorldWork(FlowScreen.Settings, None()));
        }

        [Test]
        public void The_loadout_loads_its_tableau_unless_the_one_built_still_fits()
        {
            Assert.IsTrue(FlowLoads.NeedsWorldWork(FlowScreen.Loadout, new FlowWorlds { HasStageId = true }));
            Assert.IsTrue(FlowLoads.NeedsWorldWork(FlowScreen.Loadout, new FlowWorlds { Stage = true, HasStageId = true }), "a world for another stage or loadout");
            Assert.IsFalse(FlowLoads.NeedsWorldWork(FlowScreen.Loadout, new FlowWorlds { Stage = true, FitsTableau = true, HasStageId = true }));
        }

        [Test]
        public void Fight_from_the_loadout_begins_the_tableau_and_a_retry_loads()
        {
            var tableau = new FlowWorlds { Stage = true, FitsTableau = true, HasStageId = true };
            Assert.IsFalse(FlowLoads.NeedsWorldWork(FlowScreen.Stage, tableau), "the loadout's tableau just begins");
            var paused = new FlowWorlds { Stage = true, IsThisAttempt = true, HasStageId = true };
            Assert.IsFalse(FlowLoads.NeedsWorldWork(FlowScreen.Stage, paused), "pause and resume keep the fight");
            var retry = new FlowWorlds { Stage = true, HasStageId = true };
            Assert.IsTrue(FlowLoads.NeedsWorldWork(FlowScreen.Stage, retry), "a retry builds the fight again");
        }

        [Test]
        public void Leaving_a_stage_for_the_menus_loads_while_its_world_is_put_away()
        {
            var fight = new FlowWorlds { Stage = true, IsThisAttempt = true, HasStageId = true };
            Assert.IsTrue(FlowLoads.NeedsWorldWork(FlowScreen.Campaign, fight));
            Assert.IsTrue(FlowLoads.NeedsWorldWork(FlowScreen.Title, fight));
        }

        [Test]
        public void Results_keep_the_fight_and_stand_it_up_again_after_the_armory()
        {
            Assert.IsFalse(FlowLoads.NeedsWorldWork(FlowScreen.Results, new FlowWorlds { Stage = true, IsThisAttempt = true, HasStageId = true }));
            Assert.IsTrue(FlowLoads.NeedsWorldWork(FlowScreen.Results, new FlowWorlds { Armory = true, HasStageId = true }));
        }

        [Test]
        public void The_armory_loads_its_studio_and_puts_it_away_on_the_way_out()
        {
            Assert.IsTrue(FlowLoads.NeedsWorldWork(FlowScreen.Armory, None()));
            Assert.IsTrue(FlowLoads.NeedsWorldWork(FlowScreen.Armory, new FlowWorlds { Stage = true, FitsTableau = true, HasStageId = true }));
            Assert.IsFalse(FlowLoads.NeedsWorldWork(FlowScreen.Armory, new FlowWorlds { Armory = true }), "a redraw of the open Armory");
            Assert.IsTrue(FlowLoads.NeedsWorldWork(FlowScreen.Title, new FlowWorlds { Armory = true }));
        }

        // ---- the held stroke ----

        GameObject root;

        [SetUp]
        public void SetUp()
        {
            UiClock.Reset();
            UiClock.ForceReduced = false;
            UiClock.Freeze(10f);
        }

        [TearDown]
        public void TearDown()
        {
            if (root != null) Object.DestroyImmediate(root);
            UiClock.Reset();
        }

        ScreenWipe NewWipe()
        {
            root = new GameObject("Canvas", typeof(RectTransform));
            root.AddComponent<Canvas>();
            ((RectTransform)root.transform).sizeDelta = new Vector2(1600, 900);
            return ScreenWipe.Create((RectTransform)root.transform);
        }

        [Test]
        public void A_held_stroke_covers_after_its_slide_and_waits_for_release()
        {
            var w = NewWipe();
            w.BeginHold();
            Assert.IsTrue(w.Holding);
            Assert.IsFalse(w.Covered, "the old screen shows while the stroke slides in");
            Assert.IsTrue(w.transform.Find("Loading").gameObject.activeSelf, "the loading mark rides on a held stroke");
            UiClock.Advance(UiWipe.SlideSeconds);
            Assert.IsTrue(w.Covered);
            UiClock.Advance(5f);
            Assert.IsTrue(w.Covered, "a long load keeps the screen covered");
            Assert.IsTrue(w.Running);
            w.Release();
            Assert.IsFalse(w.Holding);
            Assert.IsTrue(w.Running, "it slides off from where it waits");
        }

        [Test]
        public void A_plain_wipe_carries_no_loading_mark()
        {
            var w = NewWipe();
            w.BeginHold();
            w.Release();
            w.Begin(null);
            Assert.IsFalse(w.transform.Find("Loading").gameObject.activeSelf);
            Assert.IsFalse(w.Holding);
        }

        [Test]
        public void With_motion_off_a_held_stroke_covers_at_once_and_goes_at_once()
        {
            UiClock.ForceReduced = true;
            var w = NewWipe();
            w.BeginHold();
            Assert.IsTrue(w.Covered);
            w.Release();
            Assert.IsFalse(w.Running);
        }

        // ---- the loading card ----

        [Test]
        public void The_card_for_raikons_fight_names_the_act_the_place_and_the_foe()
        {
            var card = FlowLoadCards.For(FlowScreen.Loadout, "act1.boss");
            Assert.AreEqual("Act I  ·  The Gate Bridge", card.Kicker);
            Assert.AreEqual("Raikon", card.Title);
            Assert.AreEqual("the Lightning Ascendant", card.Sub);
            Assert.AreEqual(card.Title, FlowLoadCards.For(FlowScreen.Stage, "act1.boss").Title, "a retry says the same");
        }

        [Test]
        public void The_card_for_a_road_names_the_stage_and_the_chapter()
        {
            var card = FlowLoadCards.For(FlowScreen.Loadout, "prologue.1");
            Assert.AreEqual("Prologue  ·  Hoshimura", card.Kicker);
            Assert.AreEqual("The Ruined Village", card.Title);
            Assert.AreEqual("The Man With No Past", card.Sub);
            Assert.AreEqual("The Armory", FlowLoadCards.For(FlowScreen.Armory, "act1.boss").Title, "the Armory names itself, whatever stage is in play");
        }

        [Test]
        public void The_steps_name_what_is_being_built()
        {
            Assert.AreEqual("Raising the Gate Bridge", FlowLoadCards.Step(1, "act1.boss"));
            Assert.AreEqual("Kage steps in", FlowLoadCards.Step(3, "act1.boss"));
            Assert.AreEqual("Raikon approaches", FlowLoadCards.Step(4, "act1.boss"), "the long step: his traced rig");
            Assert.AreEqual("The road ahead", FlowLoadCards.Step(4, "prologue.1"));
            Assert.AreEqual("Drawing steel", FlowLoadCards.Step(5, "act1.boss"));
        }

        [Test]
        public void A_stepped_build_ends_its_steps_in_order_at_the_whole()
        {
            var s = StageWorld.StepShares;
            for (int i = 1; i < s.Length; i++) Assert.Greater(s[i], s[i - 1]);
            Assert.AreEqual(1f, s[s.Length - 1]);
        }

        [Test]
        public void The_bar_eases_up_to_its_share_and_never_goes_back()
        {
            var w = NewWipe();
            w.BeginHold("Act I", "Raikon", "the Lightning Ascendant");
            Assert.AreEqual("RAIKON", w.transform.Find("Loading").GetComponentsInChildren<UnityEngine.UI.Text>()[2].text, "the title in large type");
            Assert.AreEqual(0f, w.ShownProgress);
            w.SetProgress(0.5f, "Raikon approaches");
            Assert.AreEqual("RAIKON APPROACHES", w.StepText);
            Assert.IsFalse(w.ProgressSettled, "it eases, it does not jump");
            Step(w, 0.05f);
            Assert.Greater(w.ShownProgress, 0f);
            Assert.Less(w.ShownProgress, 0.5f);
            for (int i = 0; i < 30; i++) Step(w, 0.05f);
            Assert.IsTrue(w.ProgressSettled);
            Assert.AreEqual(0.5f, w.ShownProgress, 1e-4f);
            w.SetProgress(0.2f);
            Step(w, 0.05f);
            Assert.AreEqual(0.5f, w.ShownProgress, 1e-4f, "a smaller share never takes the bar back");
            Assert.AreEqual("RAIKON APPROACHES", w.StepText, "no step given keeps the last");
        }

        [Test]
        public void A_long_frame_moves_the_bar_but_does_not_skip_it_to_the_end()
        {
            var w = NewWipe();
            w.BeginHold();
            w.SetProgress(1f);
            Step(w, 2f);                // a frame that took two seconds (a world built in it)
            Assert.Greater(w.ShownProgress, 0.3f);
            Assert.IsFalse(w.ProgressSettled, "the last of it still eases in");
        }

        [Test]
        public void With_motion_off_the_bar_is_at_its_share_at_once()
        {
            UiClock.ForceReduced = true;
            var w = NewWipe();
            w.BeginHold();
            w.SetProgress(0.7f);
            Assert.AreEqual(0.7f, w.ShownProgress, 1e-4f);
            Assert.IsTrue(w.ProgressSettled);
        }

        /// <summary>One frame of the held stroke, <paramref name="dt"/> seconds after the last (edit mode runs no Update).</summary>
        static void Step(ScreenWipe w, float dt)
        {
            UiClock.Advance(dt);
            typeof(ScreenWipe).GetMethod("Update", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(w, null);
        }

        // ---- shapes ----

        [Test]
        public void A_concave_outline_triangulates_into_n_minus_two_triangles()
        {
            // an L: six corners, one of them reflex
            var pts = new[] { new Vector2(0, 0), new Vector2(40, 0), new Vector2(40, 10), new Vector2(10, 10), new Vector2(10, 40), new Vector2(0, 40) };
            var tris = ShapeGraphic.Triangulate(pts);
            Assert.AreEqual((pts.Length - 2) * 3, tris.Length);
            float area = 0f;
            for (int i = 0; i < tris.Length; i += 3)
            {
                Vector2 a = pts[tris[i]], b = pts[tris[i + 1]], c = pts[tris[i + 2]];
                area += Mathf.Abs((b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x)) * 0.5f;
            }
            Assert.AreEqual(40 * 10 + 10 * 30, area, 0.01f, "the triangles cover the L exactly");
        }
    }
}
