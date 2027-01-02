using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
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
                        foreach (string foe in wave) Assert.IsTrue(names.Contains(HollowEchoes.Original(foe)), st.Id + " brings in " + foe);      // an echo has the rig of the one it repeats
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
            // Kage's armour and hair are put on his sprites between these two: the Armory's one set is the only one read
            int opens = steps.FindIndex(s => s.Name == "armory"), closes = steps.FindIndex(s => s.Name == "armory-away");
            var load = GamePreload.Run(steps);
            while (load.MoveNext())                         // a step that throws logs an exception, which fails the test
            {
                TestContext.WriteLine($"{steps[n++].Name}: {clock.Elapsed.TotalMilliseconds:0} ms");
                clock.Restart();
                bool dressing = n - 1 > opens && n - 1 < closes;
                foreach (var fighter in root.GetComponentsInChildren<Fighter>(true))
                {
                    Assert.AreEqual(dressing, fighter.ctx.SpriteFighters, steps[n - 1].Name);
                    if (dressing) Assert.IsTrue(fighter.Sprites == null || fighter.Sprites.Set.name == SpriteRoster.KageBare, steps[n - 1].Name);
                    else Assert.IsNull(fighter.ctx.StageSprites, steps[n - 1].Name);
                }
                Assert.Greater(load.Current, last);
                last = load.Current;
            }
            Assert.AreEqual(1f, last, 1e-3f);
            Assert.AreEqual(steps.Count, n);
            Assert.AreEqual(0, root.transform.childCount, "what was built is put away");
        }

        [UnityTest, Explicit("Run with a graphics device to write Logs/sprite-memory.txt")]
        public System.Collections.IEnumerator Act_I_sprite_memory_and_stage_build_times()
        {
            StartEffects();
            var save = GameRules.DefaultSave(false);
            var warm = GamePreload.Run(GamePreload.Plan(root.transform, save));
            while (warm.MoveNext()) { }
            var stages = GameRules.Chapter("act1").Stages;
            var roster = SpriteSheetMemory.Roster();
            Assert.IsNotEmpty(roster);
            foreach (var entry in roster) Assert.IsNotEmpty(entry.Value, entry.Key);
            string dir = Path.Combine(Application.dataPath, "../Logs");
            Directory.CreateDirectory(dir);
            using var report = new StreamWriter(Path.Combine(dir, "sprite-memory.txt"));
            report.WriteLine($"Unity {Application.unityVersion} | {SystemInfo.graphicsDeviceName} | fresh save, warm splash caches");
            report.WriteLine("Before simulates the old splash with all sets held and lookup at spawn. After uses the stage's async reads.");
            report.WriteLine("Sheets = estimated runtime size of resident sheet textures, counted once by asset path before building.");
            report.WriteLine("Read includes warming sheets and waiting for the Editor. Longest frame includes the wait until the next update.");
            report.WriteLine("Peak work = longest prefetch MoveNext. Release = stage handoff. Build = median of three StageWorld.Create calls.");
            report.WriteLine("Stage\tMode\tSheets\tSheets MiB\tRead ms\tLongest frame ms\tPeak work ms\tRelease ms\tBuild ms\tResident sheets by set");
            var measured = new StageSprites();
            try
            {
                // Accumulate the whole campaign before the first build, then release it through the same owner.
                foreach (var stage in GameRules.Stages)
                {
                    var reads = measured.Prefetch(stage.Id);
                    while (reads.MoveNext()) yield return null;
                }
                foreach (var stage in stages) Measure(report, stage.Id, save, roster, null, 0, 0, 0, 0);
                measured.Prepare(null);
                foreach (var stage in stages)
                {
                    var clock = System.Diagnostics.Stopwatch.StartNew();
                    double longest = 0, peak = 0;
                    var reads = measured.Prefetch(stage.Id);
                    while (true)
                    {
                        double start = clock.Elapsed.TotalMilliseconds;
                        bool more = reads.MoveNext();
                        peak = System.Math.Max(peak, clock.Elapsed.TotalMilliseconds - start);
                        if (more) yield return null;
                        longest = System.Math.Max(longest, clock.Elapsed.TotalMilliseconds - start);
                        if (!more) break;
                    }
                    double read = clock.Elapsed.TotalMilliseconds;
                    clock.Restart();
                    measured.Prepare(stage.Id);
                    Measure(report, stage.Id, save, roster, measured, read, longest, peak, clock.Elapsed.TotalMilliseconds);
                }
            }
            finally { measured.Prepare(null); }
        }

        void Measure(StreamWriter report, string id, SaveData save, Dictionary<string, HashSet<string>> roster,
            StageSprites measured, double read, double longest, double peak, double release)
        {
            string mode = measured == null ? "before" : "after";
            var loaded = SpriteSheetMemory.Resident(roster.Values.SelectMany(paths => paths));
            double sheets = loaded.Values.Sum(t => Profiler.GetRuntimeMemorySizeLong(t)) / (1024.0 * 1024);
            string names = string.Join(", ", roster.OrderBy(pair => pair.Key)
                .Select(pair => $"{pair.Key} {pair.Value.Count(loaded.ContainsKey)}/{pair.Value.Count}"));
            var times = new double[3];
            for (int i = 0; i < times.Length; i++)
            {
                var clock = System.Diagnostics.Stopwatch.StartNew();
                var world = StageWorld.Create(root.transform, id, save, measured);
                times[i] = clock.Elapsed.TotalMilliseconds;
                Object.DestroyImmediate(world.gameObject);
            }
            System.Array.Sort(times);
            report.WriteLine(System.FormattableString.Invariant($"{id}\t{mode}\t{loaded.Count}\t{sheets:F2}\t{read:F1}\t{longest:F1}\t{peak:F1}\t{release:F1}\t{times[1]:F1}\t{names}"));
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
        public void Every_sound_player_shares_the_imported_thunder_clips()
        {
            AudioClip[] Thunder()
            {
                var a = new GameObject("Audio").AddComponent<KageAudio>();
                a.transform.SetParent(root.transform);
                typeof(KageAudio).GetMethod("Awake", Private).Invoke(a, null);
                var clips = (Dictionary<string, AudioClip[]>)typeof(KageAudio).GetField("_bank", Private).GetValue(a);
                var r = clips["amb_thunder_distant"];
                Object.DestroyImmediate(a.gameObject);
                return r;
            }
            var first = Thunder();
            var second = Thunder();
            Assert.IsTrue(first[0] != null, "a world put away leaves them for the next");
            Assert.AreSame(first[0], second[0]);
        }

        [Test]
        public void Startup_sets_include_equipped_weapon_plain_katana_and_bare_without_duplicates()
        {
            var fresh = GameRules.DefaultSave(false);
            CollectionAssert.AreEqual(new[] { KageCharacter.Id, SpriteRoster.KageBare }, GamePreload.StartupSets(fresh));

            var kagetsu = GameRules.DefaultSave(false);
            kagetsu.equipped.weapon = "kagetsu";
            CollectionAssert.AreEqual(new[] { "kage_kagetsu", KageCharacter.Id, SpriteRoster.KageBare }, GamePreload.StartupSets(kagetsu));

            var fists = GameRules.DefaultSave(false);
            fists.equipped.weapon = "fists";
            CollectionAssert.AreEqual(new[] { SpriteRoster.KageBare, KageCharacter.Id }, GamePreload.StartupSets(fists));
        }

        [Test]
        public void Raikons_set_is_read_behind_the_splash_once_the_way_to_him_is_open()
        {
            try
            {
                PlatformQuality.Override = false;
                CollectionAssert.IsEmpty(GamePreload.AheadSets(GameRules.DefaultSave(false)), "a new game is far from him");
                CollectionAssert.AreEqual(new[] { Raikon.Id }, GamePreload.AheadSets(GameRules.DefaultSave(true)), "dev mode opens every stage");
                PlatformQuality.Override = true;
                CollectionAssert.IsEmpty(GamePreload.AheadSets(GameRules.DefaultSave(true)), "a phone has no room to keep him");
            }
            finally { PlatformQuality.Override = null; }
        }

        [Test]
        public void Session_preload_keeps_kage_bare_resident_in_the_shared_cache()
        {
            var loads = new List<string>();
            var session = new StageSprites(id =>
            {
                loads.Add(id);
                var set = ScriptableObject.CreateInstance<Kage.CombatLab.SpriteFighterSet>();
                set.name = id;
                var idle = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), Vector2.zero);
                idle.name = "Idle_00";
                set.sprites = new[] { idle };
                set.timing = new TextAsset(@"{""clips"":[{""id"":""Idle"",""frameCount"":1,""fps"":1,""loop"":true,""images"":[{}],""drawings"":[0]}]}");
                return set;
            }, budgetBytes: StageSprites.DefaultBudgetBytes);
            var steps = GamePreload.Plan(root.transform, GameRules.DefaultSave(false), panels: null, sessionSprites: session);
            var open = steps.Find(s => s.Name == "armory");
            var close = steps.Find(s => s.Name == "armory-away");
            open.Run();
            close.Run();
            Assert.IsNotNull(session.Peek(SpriteRoster.KageBare), "shared session cache keeps kage_bare after armory-away");
            CollectionAssert.AreEqual(new[] { SpriteRoster.KageBare }, loads);
            Object.DestroyImmediate(session.Peek(SpriteRoster.KageBare).timing);
            Object.DestroyImmediate(session.Peek(SpriteRoster.KageBare).sprites[0]);
            Object.DestroyImmediate(session.Peek(SpriteRoster.KageBare));
        }
    }
}
