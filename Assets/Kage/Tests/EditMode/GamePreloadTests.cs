using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Kage.CombatLab;
using Kage.Rules;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.TestTools;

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

        void StartEffects()
        {
            // edit mode runs no Awake: the worlds read the effects through Vfx.I
            vfx = new GameObject("VFX");
            typeof(Vfx).GetMethod("Awake", Private).Invoke(vfx.AddComponent<Vfx>(), null);
        }

        [Test]
        public void The_load_runs_every_step_and_leaves_nothing_behind()
        {
            StartEffects();
            var steps = GamePreload.Plan(root.transform, GameRules.DefaultSave(false));
            float last = 0f;
            var clock = System.Diagnostics.Stopwatch.StartNew();
            int n = 0;
            var load = GamePreload.Run(steps);
            while (load.MoveNext())                         // a step that throws logs an exception, which fails the test
            {
                TestContext.WriteLine($"{steps[n++].Name}: {clock.Elapsed.TotalMilliseconds:0} ms");
                clock.Restart();
                foreach (var fighter in root.GetComponentsInChildren<Fighter>(true))
                {
                    Assert.IsFalse(fighter.ctx.SpriteFighters, steps[n - 1].Name);
                    Assert.IsNull(fighter.ctx.StageSprites, steps[n - 1].Name);
                }
                Assert.Greater(load.Current, last);
                last = load.Current;
            }
            Assert.AreEqual(1f, last, 1e-3f);
            Assert.AreEqual(steps.Count, n);
            Assert.AreEqual(0, root.transform.childCount, "what was built is put away");
        }

        // Unity's unused-asset walk sees static fields and scene components, but not locals on the stack.
        static SpriteFighterSet[] allSets;
        static StageSprites measured;

        [UnityTest, Explicit("Run with a graphics device to write Logs/sprite-memory.txt")]
        public System.Collections.IEnumerator Act_I_sprite_memory_and_stage_build_times()
        {
            StartEffects();
            var save = GameRules.DefaultSave(false);
            var warm = GamePreload.Run(GamePreload.Plan(root.transform, save));
            while (warm.MoveNext()) { }
            var stages = GameRules.Chapter("act1").Stages;
            string dir = Path.Combine(Application.dataPath, "../Logs");
            Directory.CreateDirectory(dir);
            using var report = new StreamWriter(Path.Combine(dir, "sprite-memory.txt"));
            report.WriteLine($"Unity {Application.unityVersion} | {SystemInfo.graphicsDeviceName} | fresh save, warm splash caches");
            report.WriteLine("Before simulates the old splash with all sets held and lookup at spawn. After uses the stage's async reads.");
            report.WriteLine("Graphics = Editor graphics driver allocation. Sheets = estimated runtime size of unique resident set textures.");
            report.WriteLine("Prepare = reads and unused asset collection outside the build. Build = median of three StageWorld.Create calls.");
            report.WriteLine("Stage\tMode\tGraphics MiB\tSheets MiB\tPrepare ms\tBuild ms\tResident sets");
            try
            {
                allSets = Resources.LoadAll<SpriteFighterSet>("Sprites");
                foreach (var set in allSets) _ = set.Clips;
                foreach (var stage in stages) Measure(report, stage.Id, save, "before", 0);
                allSets = null;
                measured = new StageSprites();
                UnityEditor.EditorUtility.UnloadUnusedAssetsImmediate();
                foreach (var stage in stages)
                {
                    var clock = System.Diagnostics.Stopwatch.StartNew();
                    var reads = measured.Prefetch(stage.Id);
                    while (reads.MoveNext()) yield return null;
                    if (measured.Prepare(stage.Id))
                    {
                        var unload = Resources.UnloadUnusedAssets();
                        while (!unload.isDone) yield return null;
                    }
                    Measure(report, stage.Id, save, "after", clock.Elapsed.TotalMilliseconds);
                }
            }
            finally
            {
                measured = null;
                allSets = null;
                UnityEditor.EditorUtility.UnloadUnusedAssetsImmediate();
            }
        }

        void Measure(StreamWriter report, string id, SaveData save, string mode, double prepare)
        {
            var times = new double[3];
            for (int i = 0; i < times.Length; i++)
            {
                var clock = System.Diagnostics.Stopwatch.StartNew();
                var world = StageWorld.Create(root.transform, id, save, measured);
                times[i] = clock.Elapsed.TotalMilliseconds;
                try
                {
                    if (i != times.Length - 1) continue;
                    System.Array.Sort(times);
                    const double mib = 1024 * 1024;
                    double graphics = Profiler.GetAllocatedMemoryForGraphicsDriver() / mib;
                    var sets = Resources.FindObjectsOfTypeAll<SpriteFighterSet>().Where(s => s.sprites != null).OrderBy(s => s.name).ToArray();
                    var textures = sets.SelectMany(s => s.sprites).Where(s => s != null).Select(s => s.texture).Distinct();
                    double sheets = textures.Sum(t => Profiler.GetRuntimeMemorySizeLong(t)) / mib;
                    string names = string.Join(", ", sets.Select(s => s.name));
                    report.WriteLine(System.FormattableString.Invariant($"{id}\t{mode}\t{graphics:F2}\t{sheets:F2}\t{prepare:F1}\t{times[1]:F1}\t{names}"));
                }
                finally { Object.DestroyImmediate(world.gameObject); }
            }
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
