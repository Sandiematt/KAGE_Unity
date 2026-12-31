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
    /// Pictures of Kage in the game for review: any weapon, armour and head, his moves, contacts, parries, finisher and rage art, the Armory and his HUD medal.
    /// It draws and writes files, and judges nothing. It lies in the test assembly because the picture helpers do (<see cref="ActTwoGalleryRender"/>, whose
    /// stepped fight it stands on), and the test runner knows nothing of it. Unity runs it from the command line, in batch mode with a graphics card, and it
    /// ends Unity itself, with 0, or with 1 when a picture could not be taken; the log says which and why, and the others are written all the same:
    /// <code>Unity -batchmode -projectPath . -executeMethod Kage.Tests.KageGallery.CommandLine -weapon onikiri -what strips,hits -out D:/pictures</code>
    /// <list type="bullet">
    /// <item><c>-what</c> one or more of (needed, but for -shots alone):
    /// <c>lineup</c>, every armour in Idle, Run, Block and a cut and every head close up, facing both ways (the first weapon only);
    /// <c>strips</c>, each move of the weapon in twelve frames;
    /// <c>hits</c>, the contacts, the weapon's traits, the parries, a dash and a landing;
    /// <c>finisher</c>; <c>art</c>, the rage art without and with a kill; <c>armory</c>; <c>hud</c>, the screen and his medal.</item>
    /// <item><c>-weapon</c> mumei when left out, several with commas, or all. <c>-armor</c> and <c>-hair</c> ids, raiko or raiko_yoroi, none, all, and for -hair also styles and
    /// helmets. A lineup, the Armory and the medals show all of them, or those named; every other picture shows him in the first one named.</item>
    /// <item><c>-moves</c> for strips: these moves alone, by id or name; all adds the kicks and blows of the hands he has with every weapon.</item>
    /// <item><c>-shots</c> "cleave@12 25 31" single frames: a move and its own frames, counting on after its end; or a scene of hits by its name (light, heavy, guarded, parry, perfect,
    /// dash, landing, a trait), finisher, art or artkill, and frames since it began. With colons how it is taken: cleave@12:left:close:guard:miss.</item>
    /// <item><c>-size</c> 1920x1080 is one picture; a sheet has them at a third of it. <c>-out</c> the folder, else Logs/kage-gallery.</item>
    /// <item><c>-stage</c> act1.stretch4 and <c>-foe</c> order_footman when left out; a sub-boss brings his own arena, and the finisher takes Garan. <c>-backdrop</c> dark or bright: a plain
    /// ground in place of the stage.</item>
    /// </list>
    /// </summary>
    public static class KageGallery
    {
        internal const string Tag = "[Kage gallery] ";
        static readonly string[] Kinds = { "lineup", "strips", "hits", "finisher", "art", "armory", "hud", "shots" };

        /// <summary>What the playable game shows of him.</summary>
        static readonly string[] Weapons = { "fists", "mumei", "kagetsu", "tsubame", "shizuka", "onikiri", "mizuchi", "nichirin", "yamigama", "iwakudaki",
            "kannuki", "hibari", "tetsugan", "yamaneko", "shiranui", "kurokiba", "nisshoku", "ryujin", "tenkai" };
        static readonly string[] Armors =
        {
            "tachibana_yoroi", "ronin_yoroi", "yami_yoroi", "shinsen_yoroi", "raiko_yoroi", "kagehira_yoroi", "yurei_yoroi", "mugen_yoroi",
            "ikazuchi_do", "shiden_yoroi",
        };

        public static void CommandLine()
        {
            var clock = System.Diagnostics.Stopwatch.StartNew();
            float captureBefore = Time.captureDeltaTime;
            bool asyncBefore = ShaderUtil.allowAsyncCompilation;
            var files = new KageGalleryFiles();
            ActTwoGalleryStage.Notes.Clear();
            try
            {
                if (Application.isPlaying) throw new InvalidOperationException("it works in edit mode only; leave Play mode first");
                if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) throw new InvalidOperationException("it needs a graphics card: start Unity without -nographics");
                if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                var options = Read(Environment.GetCommandLineArgs());
                files.Folder = options.folder;
                Directory.CreateDirectory(options.folder);
                ShaderUtil.allowAsyncCompilation = false;       // else the first pictures show stand-ins
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                Time.captureDeltaTime = ActTwoGalleryStage.Dt;
                // after a build in the same Unity a set may still know the clips it had before
                foreach (var set in Resources.FindObjectsOfTypeAll<SpriteFighterSet>()) if (set != null && set.Whole == set) set.Forget();
                LetGo();
                Draw(options, files);
            }
            catch (Exception e)
            {
                files.Failed.Add(e.Message);
                Debug.LogError(Tag + e);
            }
            finally
            {
                ActTwoGalleryText.Release();
                Time.captureDeltaTime = captureBefore;
                ShaderUtil.allowAsyncCompilation = asyncBefore;
            }
            // the stage under this one looks for an Update's own Tick, and the helmet's fire has it on the class (KageGalleryStage.Burn)
            ActTwoGalleryStage.Notes.RemoveWhere(note => note.StartsWith(nameof(LegendaryHelmetFire) + " moves only", StringComparison.Ordinal));
            var report = new StringBuilder($"{Tag}{files.Written.Count} pictures in {clock.Elapsed.TotalSeconds:0} s\n");
            foreach (string file in files.Written) report.Append("  ").Append(file.Replace('\\', '/')).Append('\n');
            foreach (string note in ActTwoGalleryStage.Notes) report.Append("  note: ").Append(note).Append('\n');
            foreach (string failure in files.Failed) report.Append("  NOT TAKEN: ").Append(failure).Append('\n');
            if (files.Failed.Count > 0) Debug.LogError(report);
            else Debug.Log(report);
            if (Application.isBatchMode) EditorApplication.Exit(files.Failed.Count > 0 ? 1 : 0);
        }

        static void Draw(KageGalleryOptions o, KageGalleryFiles files)
        {
            void Timed(string what, Action draw)
            {
                var clock = System.Diagnostics.Stopwatch.StartNew();
                files.Try(what, draw);
                Debug.Log($"{Tag}{what}: {clock.Elapsed.TotalSeconds:0.0} s");
            }
            if (o.what.Contains("lineup")) { Timed("the lineup", () => KageGalleryPictures.Lineup(o, files)); LetGo(); }
            if (o.what.Contains("armory")) { Timed("the Armory", () => KageGalleryArmory.Draw(o, files)); LetGo(); }
            foreach (string weapon in o.weapons)
            {
                // one stage and one fight for everything that a plain foe will do for
                if (o.what.Any(k => k is "strips" or "hits" or "hud" or "shots" or "art"))
                    files.Try(weapon, () =>
                    {
                        using var pictures = new KageGalleryPictures(weapon, o, files);
                        if (o.what.Contains("strips")) Timed($"{weapon}, strips", pictures.Strips);
                        if (o.what.Contains("hits")) Timed($"{weapon}, hits", pictures.Hits);
                        if (o.what.Contains("shots")) Timed($"{weapon}, shots", pictures.Shots);
                        if (o.what.Contains("hud")) Timed($"{weapon}, hud", () => pictures.Screen(weapon == o.weapons[0]));
                        if (o.what.Contains("art")) Timed($"{weapon}, art", pictures.Art);
                    });
                if (o.what.Contains("finisher")) Timed($"{weapon}, finisher", () => KageGalleryPictures.Finisher(weapon, o, files));
                LetGo();
            }
        }

        /// <summary>The sheets of the last weapon leave the memory before the next one's are read: there may be a gigabyte of them.</summary>
        internal static void LetGo()
        {
            (typeof(StageSprites).GetField("Drawings", BindingFlags.Static | BindingFlags.NonPublic)?.GetValue(null) as IList)?.Clear();     // who was drawn is gone
            GC.Collect();
            EditorUtility.UnloadUnusedAssetsImmediate(true);
        }

        // ------------------------------------------------------------------------------------------------ what is asked for

        static KageGalleryOptions Read(string[] all)
        {
            // Everything up to the next option, parted by commas or spaces: PowerShell makes "a,b" into two arguments.
            string[] List(string name)
            {
                int at = Array.IndexOf(all, name);
                return at < 0 ? Array.Empty<string>() : all.Skip(at + 1).TakeWhile(a => !a.StartsWith("-", StringComparison.Ordinal)).SelectMany(a => a.Split(',', ' ', ';')).Where(a => a != "").ToArray();
            }
            string One(string name)
            {
                int at = Array.IndexOf(all, name);
                return at >= 0 && at + 1 < all.Length ? all[at + 1].Trim() : null;
            }
            var o = new KageGalleryOptions { what = List("-what").ToList(), moves = List("-moves"), shots = Moments(List("-shots")) };
            if (o.shots.Count > 0 && !o.what.Contains("shots")) o.what.Add("shots");
            if (o.what.Count == 0) throw new ArgumentException("say what to draw: -what " + string.Join(",", Kinds));
            foreach (string kind in o.what) if (!Kinds.Contains(kind)) throw new ArgumentException($"-what {kind}: it is one of {string.Join(", ", Kinds)}");
            if (o.what.Contains("shots") && o.shots.Count == 0) throw new ArgumentException("name the moments: -shots \"cleave@12 25 31\"");

            o.weapons = List("-weapon").SelectMany(w => w == "all" ? Weapons : new[] { w }).Distinct().ToArray();
            if (o.weapons.Length == 0) o.weapons = new[] { "mumei" };
            foreach (string w in o.weapons)
                if (WeaponFamilies.FamilyIdOf(w) == null) throw new ArgumentException($"-weapon {w}: it is one of {string.Join(", ", Weapons)}");

            // null stands for no armour at all
            o.armorsNamed = List("-armor").SelectMany(a => a == "all" ? Armors : new[] { a == "none" ? null : Array.IndexOf(Armors, a + "_yoroi") >= 0 ? a + "_yoroi" : a }).Distinct().ToArray();
            foreach (string a in o.armorsNamed) if (a != null && JsTables.Armor(a) == null) throw new ArgumentException($"-armor {a}: it is none, all or one of {string.Join(", ", Armors)}");
            o.hairsNamed = List("-hair").SelectMany(h => h switch
            {
                "all" => Hairstyles.Ids,
                "styles" => Hairstyles.Ids.Where(id => Hairstyles.HelmetTier(id) == null),
                "helmets" => Hairstyles.Ids.Where(id => Hairstyles.HelmetTier(id) != null),
                _ => new[] { h },
            }).Distinct().ToArray();
            foreach (string h in o.hairsNamed) if (Hairstyles.Name(h) == null) throw new ArgumentException($"-hair {h}: it is all, styles, helmets or one of {string.Join(", ", Hairstyles.Ids)}");
            // the one of the two that is named alone is the one asked about
            o.armors = o.armorsNamed.Length > 0 ? o.armorsNamed : o.hairsNamed.Length > 0 ? Array.Empty<string>() : Armors;
            o.hairs = o.hairsNamed.Length > 0 ? o.hairsNamed : o.armorsNamed.Length > 0 ? Array.Empty<string>() : Hairstyles.Ids.ToArray();

            var size = (One("-size") ?? "1920x1080").Split('x');
            if (size.Length != 2 || !int.TryParse(size[0], out o.width) || !int.TryParse(size[1], out o.height) || o.width < 320 || o.height < 180 || o.width > 7680 || o.height > 4320)
                throw new ArgumentException("-size is a width and a height, such as 1920x1080");
            o.backdrop = One("-backdrop") ?? "stage";
            if (o.backdrop is not ("stage" or "dark" or "bright")) throw new ArgumentException("-backdrop is stage, dark or bright");
            o.foe = One("-foe");
            if (o.foe != null && CharacterCatalog.Get(o.foe) == null) throw new ArgumentException($"-foe {o.foe}: no such character");
            o.stage = One("-stage");
            if (o.stage != null && GameRules.Stage(o.stage) == null) throw new ArgumentException($"-stage {o.stage}: no such stage");
            o.folder = Path.GetFullPath(One("-out") ?? Path.Combine(Application.dataPath, "..", "Logs", "kage-gallery"));
            return o;
        }

        /// <summary>"cleave@12:left 25 31 parry@3" is two moments' worth: a name with an @ begins one, and the numbers after it are more frames of it.</summary>
        static List<KageGalleryMoment> Moments(string[] words)
        {
            var found = new List<KageGalleryMoment>();
            foreach (string word in words)
            {
                int at = word.IndexOf('@');
                var parts = word.Substring(at + 1).Split(':');
                if (at == 0 || !int.TryParse(parts[0], out int frame) || at < 0 && found.Count == 0)
                    throw new ArgumentException($"-shots {word}: it is a move, an @ and its frames, such as \"cleave@12 25 31\"");
                if (at > 0) found.Add(new KageGalleryMoment { name = word.Substring(0, at) });
                var moment = found[^1];
                moment.frames.Add(frame);
                foreach (string how in parts.Skip(1))
                {
                    if (how is not ("left" or "right" or "close" or "guard" or "miss")) throw new ArgumentException($"-shots {word}: \"{how}\" is not left, right, close, guard or miss");
                    moment.how.Add(how);
                }
            }
            return found;
        }
    }

    /// <summary>Frames asked for by name with -shots.</summary>
    internal sealed class KageGalleryMoment
    {
        public string name;
        public readonly List<int> frames = new();
        /// <summary>left, right, close, guard, miss.</summary>
        public readonly HashSet<string> how = new();
    }

    internal sealed class KageGalleryOptions
    {
        public List<string> what;
        public string[] weapons, moves;
        /// <summary>The pieces a picture of gear shows, and those that were named; null among the armours is none.</summary>
        public string[] armors, hairs, armorsNamed, hairsNamed;
        public List<KageGalleryMoment> shots;
        public string folder, backdrop, foe, stage;
        public int width, height;

        /// <summary>What he wears in every picture that is not about his gear.</summary>
        public string Armor => armorsNamed.Length > 0 ? armorsNamed[0] : null;
        public string Hair => hairsNamed.Length > 0 ? hairsNamed[0] : Hairstyles.Default;

        /// <summary>A sheet has the pictures this many times smaller, about 640 wide.</summary>
        public int Smaller => Mathf.Max(1, Mathf.RoundToInt(width / 640f));
        public int TileWidth => width / Smaller;
        public int TileHeight => height / Smaller;
    }

    /// <summary>Where the pictures go, which were written, and which could not be taken.</summary>
    internal sealed class KageGalleryFiles
    {
        public string Folder = ".";
        public readonly List<string> Written = new(), Failed = new();

        /// <summary>One picture that fails leaves the others.</summary>
        public bool Try(string what, Action draw)
        {
            try { draw(); return true; }
            catch (Exception e)
            {
                while (e is TargetInvocationException && e.InnerException != null) e = e.InnerException;
                Failed.Add($"{what}: {e.Message}");
                Debug.LogError($"{KageGallery.Tag}{what}: {e}");
                return false;
            }
        }

        string In(params string[] path)
        {
            string file = Path.Combine(path.Select(part => string.Concat(part.Select(c => char.IsLetterOrDigit(c) || c is '-' or '_' or '.' ? c : '-'))).Prepend(Folder).ToArray());
            Directory.CreateDirectory(Path.GetDirectoryName(file) ?? ".");
            return file;
        }

        /// <summary>Writes the picture and lets go of it.</summary>
        public void Save(Texture2D shot, params string[] path)
        {
            string file = In(path);
            File.WriteAllBytes(file, shot.EncodeToPNG());
            Object.DestroyImmediate(shot);
            Written.Add(file);
        }

        public void Save(ActTwoGallerySheet sheet, params string[] path) => Written.AddRange(sheet.Save(In(path)));

        /// <summary>The picture <paramref name="times"/> smaller each way, each pixel the mean of those it stands for.</summary>
        public static Texture2D Smaller(Texture2D shot, int times)
        {
            int w = shot.width / times, h = shot.height / times;
            var from = shot.GetPixels32();
            var to = new Color32[w * h];
            int all = times * times;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int r = 0, g = 0, b = 0;
                    for (int v = 0; v < times; v++)
                        for (int i = (y * times + v) * shot.width + x * times, end = i + times; i < end; i++) { r += from[i].r; g += from[i].g; b += from[i].b; }
                    to[y * w + x] = new Color32((byte)(r / all), (byte)(g / all), (byte)(b / all), 255);
                }
            var small = new Texture2D(w, h, TextureFormat.RGB24, false);
            small.SetPixels32(to);
            small.Apply(false);
            return small;
        }
    }
}
