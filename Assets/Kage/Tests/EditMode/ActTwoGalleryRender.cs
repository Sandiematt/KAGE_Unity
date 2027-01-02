using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using Kage.CombatLab;
using Kage.Rules;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Kage.Tests
{
    /// <summary>
    /// The pictures of Act II's foes (and Act I's four sub-bosses) for review: everyone beside Kage, their sheets, their blows, moments of their fights,
    /// their changes of phase, filmstrips of their effects and Act II's road waves. It draws and writes files, and judges nothing. It lies in the test
    /// assembly because the picture helpers of Act I do, and the test runner knows nothing of it. Unity runs it from the command line, in batch mode with
    /// a graphics card:
    /// <code>Unity -batchmode -projectPath . -executeMethod Kage.Tests.ActTwoGalleryRender.CommandLine -quit -who tsugumi -what strips</code>
    /// <code>Unity -batchmode -projectPath . -executeMethod Kage.Tests.ActTwoGalleryRender.CommandLine -quit -who kuroe -what strips,shots,phases</code>
    /// <list type="bullet">
    /// <item><c>-who</c> akari, tsugumi, sayo, utsushi, kasane, ward, mimic, shade, flicker, husk, Act I's kuroe, garan, hisame, shiden, Act III's guard, several with commas,
    /// or all (all — or leaving <c>-who</c> out — still means Act II's ten only).</item>
    /// <item><c>-what</c> lineup, sheet, blows, fight, phases, strips, shots, roads, wave, several with commas (needed). <c>index</c> takes none: it writes README.md anew
    /// from the pictures that lie in the folder, such as after they were made smaller. Every other run writes that page as well.</item>
    /// <item><c>-out</c> the folder, else Screenshots/review/act1-sprites when photographing Act I's sub-bosses alone, or Screenshots/review/act2-sprites.</item>
    /// <item><c>-moves</c> for strips and blows: these moves alone, by id or name. <c>-part</c> 2/3: the second third of them.</item>
    /// <item><c>-shots</c> single moments at 1920 x 1080: a move and its own frame, tsugumi.lunge@25, and with colons how it is staged: tsugumiFan@51:right:close.
    /// <c>ward.shut@9:caught</c> is nine frames after the stance caught a light blow of Kage's, <c>mimic.borrowed@69:miss</c> has Kage so far off that what is thrown
    /// passes and ends by itself, <c>guard</c> has him guard, and <c>phase2</c> shows a boss in his second phase, <c>phase3</c> Akari in her third. <c>parry@3</c> and <c>block@3</c> are Kage's
    /// light blow three frames after the foe parried it or took it on his guard (<see cref="ActTwoGalleryPictures.Shots"/>).</item>
    /// <item><c>-still</c>: the camera doesn't shake. It shakes by the clock on the wall, so without this two runs can't be compared pixel by pixel.</item>
    /// <item><c>-rows</c> guard,miss: strips get a row for the move guarded and one for the move missing. A move that throws has the second one anyway.</item>
    /// <item><c>-wave</c> for wave: who is in it, such as ward,ward,ward,ward. Left out, it is the act's last wave of four. Three moments at 1920 x 1080, everybody fighting.</item>
    /// <item><c>-backdrop</c> dark or bright: a plain ground instead of the stage. <c>-clips</c> for sheet: these clips, every drawing. <c>-roads</c> 1,3.</item>
    /// </list>
    /// It leaves with exit code 1 when a picture could not be taken, and says which and why at the end of the log. The others are written all the same.
    /// Sets that were built a moment ago are photographed in the same start of Unity with <c>-executeMethod Kage.CombatLab.Editor.SpriteSheetImport.BuildSome ... -then
    /// Kage.Tests.ActTwoGalleryRender.CommandLine -who ...</c>.
    /// </summary>
    public static class ActTwoGalleryRender
    {
        const string Tag = "[Act2 gallery] ";
        static readonly string[] Kinds = { "lineup", "sheet", "blows", "fight", "phases", "strips", "shots", "roads", "wave", "index" };

        /// <summary>Act II's ten, Act I's four sub-bosses and Raikon, and Act III's as they are made, with the stage each is photographed on: a sub-boss in his arena, a mini-boss on the first road that sends him.</summary>
        static readonly (string id, string stage)[] Cast =
        {
            (Akari.Id, "act2.boss"),
            (Tsugumi.Id, "act2.sub1"), (Sayo.Id, "act2.sub2"), (Utsushi.Id, "act2.sub3"), (Kasane.Id, "act2.sub4"),
            (HollowWard.Id, "act2.stretch2"), (HollowMimic.Id, "act2.stretch2"),
            (HollowShade.Id, "act2.stretch1"), (HollowFlicker.Id, "act2.stretch1"), (HollowHusk.Id, "act2.stretch3"),
            (Kuroe.Id, "act1.sub1"), (Garan.Id, "act1.sub2"), (Hisame.Id, "act1.sub3"), (Shiden.Id, "act1.sub4"), (Raikon.Id, "act1.boss"),
            (OrderGuard.Id, "act3.stretch1"), (OrderHalberdier.Id, "act3.stretch3"), (OrderMute.Id, "act3.stretch8"), (OrderMirror.Id, "act3.stretch1"), (OrderBreaker.Id, "act3.stretch4"), (OrderStalker.Id, "act3.stretch2"), (OrderPowder.Id, "act3.stretch4"), (OrderDancer.Id, "act3.stretch5"), (OrderLamp.Id, "act3.stretch4"), (Gonryu.Id, "act3.sub1"), (Shizune.Id, "act3.sub2"), (Moro.Id, "act3.sub3"), (Nagi.Id, "act3.sub4"), (Soma.Id, "act3.sub5"),
        };

        static bool IsActOne(string stage) => stage.StartsWith("act1.", StringComparison.Ordinal);
        static (string id, string stage)[] ActTwoCast => Cast.Where(c => c.stage.StartsWith("act2.", StringComparison.Ordinal)).ToArray();
        static (string id, string stage)[] ActOneCast => Cast.Where(c => IsActOne(c.stage)).ToArray();

        static readonly List<string> Written = new(), Failed = new();
        /// <summary>Kage is in every picture, so his sheets stay while the others come and go.</summary>
        static Object _kage;

        public static void CommandLine()
        {
            Written.Clear();
            Failed.Clear();
            ActTwoGalleryStage.Notes.Clear();
            var clock = System.Diagnostics.Stopwatch.StartNew();
            float captureBefore = Time.captureDeltaTime;
            bool asyncBefore = ShaderUtil.allowAsyncCompilation;
            try
            {
                if (Application.isPlaying) throw new InvalidOperationException("it works in edit mode only; leave Play mode first");
                if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) throw new InvalidOperationException("it needs a graphics card: start Unity without -nographics");
                if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                ShaderUtil.allowAsyncCompilation = false;       // else the first pictures show stand-ins
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                Time.captureDeltaTime = ActTwoGalleryStage.Dt;
                // after a build in the same Unity a set may still know the clips it had before
                foreach (var set in Resources.FindObjectsOfTypeAll<SpriteFighterSet>()) if (set != null && set.Whole == set) set.Forget();
                LetGo();
                Draw(new Arguments(Environment.GetCommandLineArgs()));
            }
            catch (Exception e)
            {
                Failed.Add(e.Message);
                Debug.LogError(Tag + e);
            }
            finally
            {
                _kage = null;
                ActTwoGalleryText.Release();
                Time.captureDeltaTime = captureBefore;
                ShaderUtil.allowAsyncCompilation = asyncBefore;
            }
            var report = new StringBuilder($"{Tag}{Written.Count} pictures in {clock.Elapsed.TotalSeconds:0} s\n");
            foreach (string file in Written) report.Append("  ").Append(file.Replace('\\', '/')).Append('\n');
            foreach (string note in ActTwoGalleryStage.Notes) report.Append("  note: ").Append(note).Append('\n');
            foreach (string failure in Failed) report.Append("  NOT TAKEN: ").Append(failure).Append('\n');
            if (Failed.Count > 0) Debug.LogError(report);
            else Debug.Log(report);
            if (Application.isBatchMode) EditorApplication.Exit(Failed.Count > 0 ? 1 : 0);
        }

        sealed class Arguments
        {
            readonly string[] _all;
            public readonly List<(string id, string stage)> who = new();
            public readonly string[] what;
            public readonly int[] roads;
            /// <summary>Character ids for the wave; empty for the act's fullest.</summary>
            public readonly string[] wave;
            public readonly bool actOne;
            public readonly ActTwoGalleryPictures.Options options;

            public Arguments(string[] all)
            {
                _all = all;
                what = List("-what");
                if (what.Length == 0) throw new ArgumentException("say what to draw: -what " + string.Join(",", Kinds));
                foreach (string kind in what) if (!Kinds.Contains(kind)) throw new ArgumentException($"-what {kind}: it is one of {string.Join(", ", Kinds)}");
                foreach (string name in List("-who"))
                {
                    var found = name == "all" ? ActTwoCast : Cast.Where(c => c.id == name || c.id == "hollow_" + name || c.id == "order_" + name).ToArray();
                    if (found.Length == 0) throw new ArgumentException($"-who {name}: it is one of {string.Join(", ", Cast.Select(c => c.id))} or all");
                    who.AddRange(found.Where(c => !who.Contains(c)));
                }
                if (who.Count == 0) who.AddRange(ActTwoCast);
                roads = List("-roads").Select(r => int.TryParse(r, out int n) && n is >= 1 and <= 4 ? n : throw new ArgumentException($"-roads {r}: it is 1 to 4")).ToArray();
                if (roads.Length == 0) roads = new[] { 1, 2, 3, 4 };
                wave = List("-wave").Select(name => new[] { name, "hollow_" + name, "order_" + name }.FirstOrDefault(id => CharacterCatalog.Get(id) != null) ?? throw new ArgumentException($"-wave {name}: no such character")).ToArray();
                if (wave.Contains(Akari.Id)) throw new ArgumentException("-wave: Akari fights alone");
                var share = (One("-part") ?? "1/1").Split('/');
                if (share.Length != 2 || !int.TryParse(share[0], out int part) || !int.TryParse(share[1], out int parts) || part < 1 || part > parts)
                    throw new ArgumentException("-part is a share such as 2/3");
                string backdrop = One("-backdrop") ?? "stage";
                if (backdrop is not ("stage" or "dark" or "bright")) throw new ArgumentException("-backdrop is stage, dark or bright");
                actOne = who.Count > 0 && who.All(c => IsActOne(c.stage)) && !what.Contains("roads") && !what.Contains("wave");
                options = new ActTwoGalleryPictures.Options
                {
                    folder = Path.GetFullPath(One("-out") ?? Path.Combine(Application.dataPath, "..", "Screenshots", "review", actOne ? "act1-sprites" : "act2-sprites")),
                    backdrop = backdrop, moves = List("-moves"), shots = List("-shots"), clips = List("-clips"), rows = List("-rows"), part = part, parts = parts,
                    several = who.Count > 1,
                };
                if (what.Contains("shots") && options.shots.Length == 0) throw new ArgumentException("name the moments: -shots tsugumi.lunge@25,tsugumiFan@51:right");
            }

            string One(string name)
            {
                int at = Array.IndexOf(_all, name);
                return at >= 0 && at + 1 < _all.Length ? _all[at + 1].Trim() : null;
            }

            // Everything up to the next option, parted by commas or spaces: PowerShell makes "a,b" into two arguments.
            string[] List(string name)
            {
                int at = Array.IndexOf(_all, name);
                return at < 0 ? Array.Empty<string>() : _all.Skip(at + 1).TakeWhile(a => !a.StartsWith("-", StringComparison.Ordinal)).SelectMany(a => a.Split(',', ' ')).Where(a => a != "").ToArray();
            }
        }

        static void Draw(Arguments a)
        {
            Directory.CreateDirectory(a.options.folder);
            _kage = SpriteRoster.Get(KageCharacter.Id);
            if (a.what.Contains("lineup")) Try("the lineup", () => Lineup(a));
            var kinds = a.what.Where(k => k is not ("lineup" or "roads" or "wave" or "index")).ToList();
            if (kinds.Count > 0)
                foreach (var (id, stage) in a.who)
                {
                    Try(id, () =>
                    {
                        using var pictures = new ActTwoGalleryPictures(id, stage, a.options);
                        try
                        {
                            foreach (string kind in kinds)
                            {
                                var clock = System.Diagnostics.Stopwatch.StartNew();
                                Try($"{id}, {kind}", () =>
                                {
                                    switch (kind)
                                    {
                                        case "sheet": pictures.Sheets(); break;
                                        case "blows": pictures.Blows(); break;
                                        case "fight": pictures.Fight(); break;
                                        case "phases": pictures.PhaseChanges(); break;
                                        case "strips": pictures.Strips(); break;
                                        case "shots": pictures.Shots(); break;
                                    }
                                });
                                Debug.Log($"{Tag}{id} {kind}: {clock.Elapsed.TotalSeconds:0.0} s");
                            }
                        }
                        finally { Written.AddRange(pictures.Written); Failed.AddRange(pictures.Failed); }
                    });
                    LetGo();
                }
            if (a.what.Contains("roads")) foreach (int road in a.roads) { Try("road " + road, () => Road(road, a.options)); LetGo(); }
            if (a.what.Contains("wave")) { Try("the wave", () => Crowd(a.wave, a.options)); LetGo(); }
            Index(a.options.folder, a.actOne);
        }

        static void Try(string what, Action draw)
        {
            try { draw(); }
            catch (Exception e)
            {
                Failed.Add($"{what}: {e.Message}");
                Debug.LogError($"{Tag}{what}: {e}");
            }
        }

        /// <summary>The sheets of the last one leave the memory before the next one's are read: there may be a gigabyte of them.</summary>
        static void LetGo()
        {
            (typeof(StageSprites).GetField("Drawings", BindingFlags.Static | BindingFlags.NonPublic)?.GetValue(null) as IList)?.Clear();     // who was drawn is gone
            GC.Collect();
            EditorUtility.UnloadUnusedAssetsImmediate(true);
        }

        // ------------------------------------------------------------------------------------------------ everybody

        /// <summary>Everyone beside Kage, each on a stage of his own part of the act, all at one scale; a second picture has the second stances.</summary>
        static void Lineup(Arguments a)
        {
            const int W = 640, H = 480;
            const float Size = 1.62f, Middle = 1.3f, Apart = 1.9f;         // Act I's gallery
            string prefix = a.actOne ? "Act1" : "Act2";
            using var sheet = new ActTwoGallerySheet(a.actOne ? 2 : 3, W, H, a.actOne ? "Act I: the sub-bosses beside Kage, at one scale" : "Act II, the City of Echoes: everyone beside Kage, at one scale");
            using var second = new ActTwoGallerySheet(2, W, H, a.actOne ? "Act I: the sub-bosses in their second phase, at the same scale" : "Act II: the sub-bosses in their second phase, at the same scale");
            foreach (var (id, where) in a.who)
            {
                Try(id, () =>
                {
                    using var stage = new ActTwoGalleryStage(where, a.options.backdrop);
                    var foe = stage.Enter(id);
                    stage.Effects = false;
                    stage.Plain = true;
                    for (int phase = 0; phase < (foe.Phases?.Count ?? 1); phase++)
                    {
                        stage.Place(Apart, -1f, phase, settle: 30);
                        stage.Look(new Vector2(stage.X, Middle), Size);
                        string name = foe.Character.displayName + (foe.Sprites == null ? " (no sprite set yet)" : "");
                        if (phase == 0) sheet.Add(stage.Shoot(W, H), name);
                        else second.Add(stage.Shoot(W, H), $"{name}: {foe.Phases.Current.name}");
                    }
                });
                LetGo();
            }
            Written.AddRange(sheet.Save(Path.Combine(a.options.folder, prefix + "-gallery.png")));
            Written.AddRange(second.Save(Path.Combine(a.options.folder, prefix + "-gallery-phase2.png")));
        }

        // ------------------------------------------------------------------------------------------------ the roads

        /// <summary>
        /// One moment of each wave of a road: Kage cuts the nearest foe as another strikes at him, and the rest close in or hold their guard. Nobody decides
        /// anything: who does what is set, and changes from wave to wave.
        /// </summary>
        static void Road(int road, ActTwoGalleryPictures.Options options)
        {
            const int W = 960, H = 540;
            string id = "act2.stretch" + road;
            using var stage = new ActTwoGalleryStage(id, options.backdrop);
            var data = stage.Road;
            using var sheet = new ActTwoGallerySheet(2, W, H, $"Road {road}, {data.Name}: a moment of each wave");
            int number = 0;
            for (int e = 0; e < data.Encounters.Length; e++)
            {
                stage.Ground((float)data.ArenaLeft(e), (float)data.Encounters[e].Gate);
                stage.Scenery.SetGate(e, true);
                for (int w = 0; w < data.Encounters[e].Waves.Length; w++)
                {
                    var ids = data.Encounters[e].Waves[w];
                    int wave = ++number;
                    Try($"road {road}, wave {wave}", () => Wave(stage, ids, wave, false, Then + 2, i => { if (i == Then + 2) { Everybody(stage, W, H); sheet.Add(stage.Shoot(W, H), $"gate {e + 1}, wave {w + 1}: {string.Join(", ", ids)}"); } }));
                    stage.Empty();
                }
                stage.Scenery.SetGate(e, false);
            }
            Written.AddRange(sheet.Save(Path.Combine(options.folder, $"Act2-road{road}.png")));
        }

        /// <summary>
        /// A wave of the act at full size, in three moments: the last wave of four that the roads send, or whoever is asked for. All of them fight, each blow a little
        /// after the last, so the most effects that a wave can have are on the screen.
        /// </summary>
        static void Crowd(string[] ids, ActTwoGalleryPictures.Options options)
        {
            const int W = 1920, H = 1080;
            var waves = Enumerable.Range(1, 4).Select(n => "act2.stretch" + n)
                .SelectMany(road => StretchData.FromStage(road).Encounters.SelectMany((e, i) => e.Waves.Select(w => (road, gate: i, ids: w)))).ToList();
            var (where, gate, sent) = waves.OrderBy(w => w.ids.Length).Last();
            if (ids.Length == 0) ids = sent;
            using var stage = new ActTwoGalleryStage(where, options.backdrop);
            stage.Ground((float)stage.Road.ArenaLeft(gate), (float)stage.Road.Encounters[gate].Gate);
            stage.Scenery.SetGate(gate, true);
            string name = string.Join("-", ids);
            int number = 0;
            Wave(stage, ids, 1, true, Then + 26, i =>
            {
                if (i != Then - 8 && i != Then + 2 && i != Then + 14) return;
                Everybody(stage, W, H);
                var shot = stage.Shoot(W, H);
                string file = Path.Combine(options.folder, $"Act2-wave-{name}-{++number}.png");
                File.WriteAllBytes(file, shot.EncodeToPNG());
                Object.DestroyImmediate(shot);
                Written.Add(file);
                var (effects, particles) = stage.Alive;
                Debug.Log($"{Tag}wave {name}, picture {number}, frame {i + 1}: {effects} effects, {particles} particles; {string.Join(", ", stage.Foes.Select(f => $"{f.FighterId} {(f.IsAttacking ? $"{f.move.id} {f.moveFrame}" : f.state.ToString())}"))}");
            });
        }

        /// <summary>The frame Kage's cut meets the first foe of a wave.</summary>
        const int Then = 34;

        /// <summary>
        /// Stages a wave and calls <paramref name="each"/> after each of its first frames, up to <paramref name="last"/>. With <paramref name="all"/> everybody strikes,
        /// else two do, the third comes nearer and the fourth guards.
        /// </summary>
        static void Wave(ActTwoGalleryStage stage, string[] ids, int wave, bool all, int last, Action<int> each)
        {
            // ahead of him and behind him in turn, as StretchSession brings them
            var places = new[] { 1.35f, -1.7f, 2.9f, -3.2f, 4.2f };
            float middle = stage.X;
            var hero = stage.Hero;
            foreach (string id in ids) stage.Enter(id);
            stage.Stand(hero, middle, 1f, new ScriptedInput());
            var acts = new List<(int at, Fighter who, MoveDef move)>();
            for (int i = 0; i < stage.Foes.Count; i++)
            {
                var foe = stage.Foes[i];
                float x = places[Mathf.Min(i, places.Length - 1)];
                stage.Stand(foe, middle + x, -Mathf.Sign(x), stage.Still(foe, buttons: i == 3 && !all ? "G" : "", fwd: i == 2 && !all ? 1 : 0));
                var blows = foe.moves.All.Concat(foe.AbilityIds.Select(foe.AbilityMove))
                    .Where(m => m != null && m.hits.Count > 0 && !m.isThrow && !m.airborne && m.hits[0].from is >= 8 and < 30).Distinct().ToList();
                if (i > 1 && !all || blows.Count == 0) continue;
                var move = blows[(wave * 3 + i * (all ? 2 : 1)) % blows.Count];
                int from = move.hits[0].from;
                // the first is caught in his windup, the second is a moment before his blow, and the others follow
                acts.Add((i == 0 ? Then - from * 2 / 3 : i == 1 ? Then - from + 2 : Then - from + 8 * (i - 1), foe, move));
            }
            var cuts = hero.moves.All.Where(m => m.hits.Count > 0 && !m.isThrow && !m.airborne && m.hits[0].sword && m.hits[0].from < Then).ToList();
            var cut = cuts[wave % cuts.Count];
            acts.Add((Then - cut.hits[0].from, hero, cut));
            for (int i = 0; i < 12; i++) stage.Step();          // they settle on their feet
            stage.Clear();
            for (int i = 0; i <= last; i++)
            {
                foreach (var (at, who, move) in acts) if (Mathf.Max(0, at) == i && who.state is FState.Idle or FState.Walk or FState.Run or FState.Crouch) who.StartMove(move);
                stage.Step();
                each(i);
            }
        }

        /// <summary>The framing of a group fight (CameraRig), with everybody in it.</summary>
        static void Everybody(ActTwoGalleryStage stage, int width, int height)
        {
            var all = stage.Foes.Append(stage.Hero).Select(f => f.Pos.x).ToList();
            float left = all.Min(), right = all.Max(), size = Mathf.Clamp((right - left + 2.8f) * height / (2f * width), stage.Rig.minSize, stage.Rig.groupMaxSize);
            stage.Look(new Vector2(stage.Rig.ClampX((left + right) / 2f, size * width / height), size * .64f), size);
        }

        // ------------------------------------------------------------------------------------------------ the page

        /// <summary>
        /// README.md: every picture that lies in the folder, a part for each character of the act (and Act II's roads). A picture that lies there as PNG and as JPEG is named once, by the newer file.
        /// </summary>
        static void Index(string folder, bool actOne)
        {
            string Bare(string file) => Path.GetFileNameWithoutExtension(file);
            var all = Directory.GetFiles(folder, "*.*", SearchOption.AllDirectories).Where(f => Path.GetExtension(f) is ".png" or ".jpg")
                .GroupBy(f => Path.ChangeExtension(f, null)).OrderBy(same => same.Key, StringComparer.Ordinal).Select(same => same.OrderByDescending(File.GetLastWriteTimeUtc).First())
                .Select(f => Path.GetRelativePath(folder, f).Replace('\\', '/')).ToList();
            string Picture(string name, string text) => all.FirstOrDefault(f => f == name + ".png" || f == name + ".jpg") is { } file ? $"![{text}]({file})\n\n" : "";
            string Line(string what, IEnumerable<string> files, string prefix, string alone = "")
            {
                var links = files.Select(f => $"[{(Bare(f) == prefix ? alone : Bare(f).Substring(Bare(f).StartsWith(prefix + "-", StringComparison.Ordinal) ? prefix.Length + 1 : 0))}]({f})").ToList();
                return links.Count == 0 ? "" : $"- {what}: {string.Join(", ", links)}\n";
            }
            var s = new StringBuilder();
            string gallery = actOne ? "Act1-gallery" : "Act2-gallery";
            s.Append(actOne ? "# Act I: the pictures\n\n" : "# Act II: the pictures\n\n");
            s.Append("Written by `ActTwoGalleryRender` (no test: a class that draws). Its summary lists what it can be asked for. Unity's arguments for one character:\n\n");
            s.Append(actOne
                ? "```\n-batchmode -projectPath . -executeMethod Kage.Tests.ActTwoGalleryRender.CommandLine -quit -who kuroe -what sheet,blows,fight,phases,strips\n```\n\n"
                : "```\n-batchmode -projectPath . -executeMethod Kage.Tests.ActTwoGalleryRender.CommandLine -quit -who tsugumi -what sheet,blows,fight,phases,strips\n```\n\n");
            s.Append(Picture(gallery, "Everyone beside Kage, at one scale")).Append(Picture(gallery + "-phase2", "The sub-bosses in their second phase"));
            s.Append("- **blows**: every blow in the game. The red cross is where the hit lands, the blue one is where the drawing strikes. **contact** shows the same on the drawings alone, with the gap in metres.\n");
            s.Append("- **clips** and **states**: every clip, and standing, walking, guarding, reeling and falling on a stage.\n");
            s.Append("- A **filmstrip** shows a move at the fight's distance, then close, then broken off by a blow.\n");
            var entries = actOne
                ? ActOneCast
                : ActTwoCast.Concat(ActOneCast.Where(c =>
                {
                    string w = ActTwoGalleryPictures.FileName(c.id);
                    return all.Any(f => Bare(f) == w || Bare(f).StartsWith(w + "-", StringComparison.Ordinal) || f.StartsWith($"strips/{w}/", StringComparison.Ordinal));
                })).ToArray();
            foreach (var (id, _) in entries)
            {
                string who = ActTwoGalleryPictures.FileName(id), name = CharacterCatalog.Get(id).displayName;
                var own = all.Where(f => Bare(f) == who || Bare(f).StartsWith(who + "-", StringComparison.Ordinal)).ToList();
                s.Append($"\n## {name}\n\n").Append(Picture(who + "-fight", name + " against Kage"));
                s.Append(Line("Sheets", own.Where(f => !f.Contains('/')), who, "the whole set"));
                s.Append(Line("Moments of the fight, full size", own.Where(f => f.StartsWith("fight/", StringComparison.Ordinal)), who));
                s.Append(Line("Single moments", own.Where(f => f.StartsWith("shots/", StringComparison.Ordinal)), who));
                s.Append(Line("Filmstrips", all.Where(f => f.StartsWith($"strips/{who}/", StringComparison.Ordinal)), who));
            }
            if (!actOne)
            {
                s.Append("\n## The four roads\n\n");
                for (int road = 1; road <= 4; road++) s.Append(Line(GameRules.Stage("act2.stretch" + road).Name, all.Where(f => Bare(f) == "Act2-road" + road), "Act2-road" + road, "a moment of each wave"));
                s.Append(Line("Four foes at once", all.Where(f => Bare(f).StartsWith("Act2-wave-", StringComparison.Ordinal)), "Act2-wave"));
            }
            File.WriteAllText(Path.Combine(folder, "README.md"), s.ToString());
        }
    }
}
