using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    // Screen changes that build or put away a 3D world play under a held ink stroke (FlowLoads, ScreenWipe.BeginHold)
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
        public void The_loading_bar_eases_up_to_what_it_is_told_and_never_goes_back()
        {
            NewWipe();
            var screen = LoadingScreen.Create((RectTransform)root.transform);
            Assert.IsFalse(screen.Visible);
            Assert.IsTrue(screen.Full, "one that is not up holds nobody up");
            screen.Show("Act I", "The Gate Bridge");
            Assert.IsTrue(screen.Visible);
            Assert.IsFalse(screen.Full);
            var bar = screen.GetComponentInChildren<LoadingBar>(true);
            screen.Set(0.7f);
            bar.Tick(2f);
            Assert.That(bar.Shown, Is.InRange(0.05f, 0.5f), "a long frame does not make it leap");
            for (int i = 0; i < 120; i++) bar.Tick(1f / 60f);
            Assert.AreEqual(0.7f, bar.Shown, 1e-3f);
            screen.Set(0.3f);
            bar.Tick(1f / 60f);
            Assert.AreEqual(0.7f, bar.Shown, 1e-3f);
            screen.Set(1f);
            for (int i = 0; i < 60; i++) bar.Tick(1f / 60f);
            Assert.IsTrue(screen.Full);
            screen.Show("Kage", "Armory");
            Assert.AreEqual(0f, bar.Shown, "the next load starts empty");
        }

        [Test]
        public void The_camera_stands_a_little_further_back_and_loses_nothing_of_the_view()
        {
            foreach (var (y, size) in new[] { (1.44f, 2.25f), (2.69f, 4.2f), (1.05f, 1.5f), (3.45f, 4.35f), (3f, 2f), (-0.25f, 2.75f) })
            {
                var (center, back) = CameraRig.Back(new Vector2(1f, y), size);
                Assert.AreEqual(size * CameraRig.PullBack, back, 1e-4f);
                Assert.LessOrEqual(center.y - back, y - size + 1e-4f, "the foot of the picture");
                Assert.GreaterOrEqual(center.y + back, y + size - 1e-4f, "its top");
                if (Mathf.Abs(y) <= size) Assert.AreEqual(-y / size, -center.y / back, 1e-4f, "the floor stays at its height");
            }
        }

        [Test]
        public void A_held_stroke_covers_after_its_slide_and_waits_for_release()
        {
            var w = NewWipe();
            w.BeginHold();
            Assert.IsTrue(w.Holding);
            Assert.IsFalse(w.Covered, "the old screen shows while the stroke slides in");
            Assert.IsEmpty(w.GetComponentsInChildren<UnityEngine.UI.Text>(true), "the stroke is bare ink: the loading bar is a screen of its own over it");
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
        public void With_motion_off_a_held_stroke_covers_at_once_and_goes_at_once()
        {
            UiClock.ForceReduced = true;
            var w = NewWipe();
            w.BeginHold();
            Assert.IsTrue(w.Covered);
            w.Release();
            Assert.IsFalse(w.Running);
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
