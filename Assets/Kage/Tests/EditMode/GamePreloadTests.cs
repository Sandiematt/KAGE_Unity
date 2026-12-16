using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kage.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>The game's one load, behind the splash (GamePreload, SplashPanel.BeginLoad): what it covers, that it cleans up, and that the splash waits for it.</summary>
    public class GamePreloadTests
    {
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        GameObject root, vfx;

        [SetUp]
        public void SetUp()
        {
            UiClock.Reset();
            UiClock.ForceReduced = false;
            UiClock.Freeze(10f);
            root = new GameObject("PreloadTest", typeof(RectTransform));
        }

        [TearDown]
        public void TearDown()
        {
            if (root != null) Object.DestroyImmediate(root);
            if (vfx != null)
            {
                // edit mode runs no OnDestroy either: without it Vfx.I would point every later test at a destroyed object
                typeof(Vfx).GetMethod("OnDestroy", Private).Invoke(vfx.GetComponent<Vfx>(), null);
                Object.DestroyImmediate(vfx);
            }
            foreach (var cam in Object.FindObjectsByType<CameraRig>()) Object.DestroyImmediate(cam.gameObject);
            UiClock.Reset();
        }

        // ---- what is loaded ----

        [Test]
        public void The_plan_covers_every_stage_every_road_foe_and_everything_Kage_wears()
        {
            var names = new HashSet<string>(GamePreload.Plan(root.transform, GameRules.DefaultSave(false)).SelectMany(s => s.Name.Split(' ')));
            foreach (var st in GameRules.Stages)
            {
                if (st.ComingSoon) continue;
                Assert.IsTrue(names.Contains(st.Id), st.Id);
                if (st.Kind != StageKind.Stretch) continue;
                foreach (var e in StretchData.FromId(st.Id).Encounters)
                    foreach (var wave in e.Waves)
                        foreach (string foe in wave) Assert.IsTrue(names.Contains(foe), st.Id + " brings in " + foe);
            }
            foreach (var a in JsTables.Armors) Assert.IsTrue(names.Contains(a.Id), a.Id);
            foreach (string id in Hairstyles.Ids) Assert.IsTrue(names.Contains(id), id);
        }

        [Test]
        public void The_load_runs_every_step_and_leaves_nothing_behind()
        {
            // edit mode runs no Awake: the worlds read the effects through Vfx.I
            vfx = new GameObject("VFX");
            typeof(Vfx).GetMethod("Awake", Private).Invoke(vfx.AddComponent<Vfx>(), null);
            var steps = GamePreload.Plan(root.transform, GameRules.DefaultSave(false));
            float last = 0f;
            var clock = System.Diagnostics.Stopwatch.StartNew();
            int n = 0;
            var load = GamePreload.Run(steps);
            while (load.MoveNext())                         // a step that throws logs an exception, which fails the test
            {
                TestContext.WriteLine($"{steps[n++].Name}: {clock.Elapsed.TotalMilliseconds:0} ms");
                clock.Restart();
                Assert.Greater(load.Current, last);
                last = load.Current;
            }
            Assert.AreEqual(1f, last, 1e-3f);
            Assert.AreEqual(steps.Count, n);
            Assert.AreEqual(0, root.transform.childCount, "what was built is put away");
        }

        [Test]
        public void A_step_that_throws_is_logged_and_the_load_goes_on()
        {
            bool ran = false;
            var steps = new List<GamePreload.Step>
            {
                new("broken", 1f, () => throw new System.InvalidOperationException("no")),
                new("next", 1f, () => { ran = true; return null; }),
            };
            UnityEngine.TestTools.LogAssert.Expect(LogType.Exception, "InvalidOperationException: no");     // the step's name is in its stack trace
            var load = GamePreload.Run(steps);
            while (load.MoveNext()) { }
            Assert.IsTrue(ran);
        }

        // ---- the splash waits for it ----

        SplashPanel Splash()
        {
            root.AddComponent<Canvas>();
            ((RectTransform)root.transform).sizeDelta = new Vector2(1600, 900);
            var s = SplashPanel.Create((RectTransform)root.transform);
            s.BeginLoad();
            return s;
        }

        static float Alpha(SplashPanel s, string node) =>
            s.GetComponentsInChildren<CanvasGroup>(true).First(g => g.name == node).alpha;

        static void Step(SplashPanel s, float dt)
        {
            UiClock.Advance(dt);
            typeof(SplashPanel).GetMethod("Update", Private).Invoke(s, null);
        }

        [Test]
        public void The_splash_shows_the_bar_and_stays_until_the_game_is_loaded()
        {
            var s = Splash();
            Assert.IsFalse(s.Written, "the name is written first");
            Step(s, 4f);
            Assert.IsTrue(s.Written);
            s.SetLoad(0.5f);
            Step(s, 0.1f);
            Assert.AreEqual(1f, Alpha(s, "Load"), 1e-3f);
            Assert.AreEqual(0f, Alpha(s, "Prompt"), 1e-3f, "no prompt while a press would do nothing");
            s.Dismiss();
            Assert.IsTrue(s.Active, "the title can't open half loaded");

            s.SetLoad(1f);
            Step(s, 1f);
            Assert.AreEqual(1f, s.LoadShown, 1e-3f);
            Assert.AreEqual(0f, Alpha(s, "Load"), 1e-3f);
            Assert.Greater(Alpha(s, "Prompt"), 0.2f);
            s.Dismiss();
            Assert.IsFalse(s.Active);
        }

        [Test]
        public void With_motion_off_the_load_starts_at_once()
        {
            UiClock.ForceReduced = true;
            var s = Splash();
            Assert.IsTrue(s.Written);
            s.SetLoad(1f);
            Step(s, 0f);
            Assert.Greater(Alpha(s, "Prompt"), 0f);
            Assert.AreEqual(0f, Alpha(s, "Load"));
        }

        // ---- what makes the next build quick ----

        [Test]
        public void Every_sound_player_shares_one_set_of_synthesised_clips()
        {
            AudioClip[] Thunder()
            {
                var a = new GameObject("Audio").AddComponent<KageAudio>();
                a.transform.SetParent(root.transform);
                typeof(KageAudio).GetMethod("Awake", Private).Invoke(a, null);
                var clips = (Dictionary<SfxKind, AudioClip[]>)typeof(KageAudio).GetField("_clips", Private).GetValue(a);
                var r = clips[SfxKind.Thunder];
                Object.DestroyImmediate(a.gameObject);
                return r;
            }
            var first = Thunder();
            var second = Thunder();
            Assert.IsTrue(first[0] != null, "a world put away leaves them for the next");
            Assert.AreSame(first[0], second[0]);
        }
    }
}
