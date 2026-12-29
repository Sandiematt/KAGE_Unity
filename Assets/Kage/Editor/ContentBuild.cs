using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading.Tasks;
using Kage;
using UnityEditor;
using UnityEditor.AddressableAssets.Build;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace KageEditor
{
    /// <summary>
    /// Builds the content of the groups and the players that go with it (ADR-0017). Every player build makes its content first, whoever starts it: the groups are
    /// sorted, the platform's profile is chosen, and the build stops when something that ships with the player still holds a fighter's sheets.
    /// <code>
    /// Unity -batchmode -buildTarget WebGL   -executeMethod KageEditor.ContentBuild.BuildWebGL   -buildOut Builds/WebGL -cdnUrl https://cdn.example.com/kage
    /// Unity -batchmode -buildTarget Android -executeMethod KageEditor.ContentBuild.BuildAndroid -buildOut Builds/Android/KAGE.aab
    /// Unity -batchmode -buildTarget (any)   -executeMethod KageEditor.ContentBuild.Content
    /// Unity -batchmode                      -executeMethod KageEditor.ContentBuild.CheckReferences
    /// </code>
    /// </summary>
    public static class ContentBuild
    {
        const string Sheets = "Assets/Kage/Art/Sprites/", Moved = "Assets/Kage/Content/";
        /// <summary>The game starts with its own title. The arena is a sandbox for the desktop: it reads whole sets while the game stands still.</summary>
        static readonly string[] Scenes = { FlowSceneBuilder.ScenePath };

        [MenuItem("KAGE/Content/Build Content for this Platform")]
        public static void Content() => EditorJob.Run("ContentBuild", () =>
        {
            Prepare(EditorUserBuildSettings.activeBuildTarget);
            AddressableAssetSettings.BuildPlayerContent(out var result);
            if (!string.IsNullOrEmpty(result.Error)) throw new BuildFailedException(result.Error);
            return $"built in {result.Duration:0} s";
        });

        [MenuItem("KAGE/Content/Check for Sheets that Ship with the Player")]
        public static void CheckReferences() => EditorJob.Run("CheckReferences", () => { Check(); return "nothing in the player holds a fighter's sheets, a set or a file of CoreUI"; });

        [MenuItem("KAGE/Build WebGL Game")]
        public static void BuildWebGL() => EditorJob.Run("BuildWebGL", () =>
        {
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
            PlayerSettings.WebGL.dataCaching = true;
            return Player(BuildTarget.WebGL, BuildTargetGroup.WebGL, "Builds/WebGL");
        });

        [MenuItem("KAGE/Build Android App Bundle")]
        public static void BuildAndroid() => EditorJob.Run("BuildAndroid", () =>
        {
            // Both are what turns the groups into asset packs.
            EditorUserBuildSettings.buildAppBundle = true;
            PlayerSettings.Android.splitApplicationBinary = true;
            return Player(BuildTarget.Android, BuildTargetGroup.Android, "Builds/Android/KAGE.aab");
        });

        static string Player(BuildTarget target, BuildTargetGroup group, string path)
        {
            if (!BuildPipeline.IsBuildTargetSupported(group, target)) throw new BuildFailedException($"This Unity has no {target} Build Support. Add the module in Unity Hub.");
            if (EditorUserBuildSettings.activeBuildTarget != target) throw new BuildFailedException($"Switch to {target} first, or start Unity with -buildTarget {target}.");
            var args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-buildOut");
            if (at >= 0 && at + 1 < args.Length) path = args[at + 1];
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
            WeaponAccentBuilder.Build();
            AssetDatabase.SaveAssets();
            WindowsBuild.LeavesSentisOut = true;
            try
            {
                var done = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = Scenes, locationPathName = path, target = target, targetGroup = group }).summary;
                if (done.result != BuildResult.Succeeded) throw new BuildFailedException($"{done.result}, {done.totalErrors} errors");
                return $"{path}, {done.totalSize / 1048576} MB, {done.totalTime.TotalSeconds:0} s";
            }
            finally { WindowsBuild.LeavesSentisOut = false; }
        }

        static void Prepare(BuildTarget target)
        {
            ContentGroups.Sync();
            ContentProfiles.Select(target);
            Check();
        }

        /// <summary>
        /// Looks through everything that is put in the player itself, the scenes and all Resources folders, for a reference to what Addressables delivers. One is
        /// enough to pack the sheets into the player a second time, and to keep them in memory when their set has been let go.
        /// </summary>
        static void Check()
        {
            var roots = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).Concat(WindowsBuild.Scenes).Concat(Scenes)
                .Concat(AssetDatabase.GetAllAssetPaths().Where(p => p.StartsWith("Assets/") && p.Contains("/Resources/") && !AssetDatabase.IsValidFolder(p)))
                .Concat(PlayerSettings.GetPreloadedAssets().Where(a => a != null).Select(AssetDatabase.GetAssetPath))
                .Where(p => !string.IsNullOrEmpty(p)).Distinct().ToArray();
            bool Delivered(string path) => path.StartsWith(Sheets) || path.StartsWith(Moved);
            if (!AssetDatabase.GetDependencies(roots, true).Any(Delivered)) return;
            var faults = roots.Select(root => (root, held: AssetDatabase.GetDependencies(root, true).Where(Delivered).ToList())).Where(f => f.held.Count > 0)
                .Select(f => $"{f.root} holds {string.Join(", ", f.held.Take(4))}{(f.held.Count > 4 ? $" and {f.held.Count - 4} more" : "")}");
            throw new BuildFailedException("These ship with the player and hold what Addressables delivers:\n" + string.Join("\n", faults));
        }

        /// <summary>Readies the content of every player build. Before the Android package's own step (0) and the one that builds the groups (1).</summary>
        sealed class BeforeThePlayer : BuildPlayerProcessor
        {
            public override int callbackOrder => -1;
            public override void PrepareForBuild(BuildPlayerContext context) => Prepare(context.BuildPlayerOptions.target);
        }

        [InitializeOnLoadMethod]
        static void Listen()
        {
            BuildScript.buildCompleted -= Report;
            BuildScript.buildCompleted += Report;
        }

        static void Report(AddressableAssetBuildResult done)
        {
            if (!string.IsNullOrEmpty(done.Error) || done is not AddressablesPlayerBuildResult built) return;
            var sizes = new SortedDictionary<string, long>(StringComparer.Ordinal);
            var fetched = new List<string>();
            foreach (var bundle in built.AssetBundleBuildResults)
            {
                string group = bundle.SourceAssetGroup != null ? bundle.SourceAssetGroup.Name : ContentGroups.CoreUi;
                if (!File.Exists(bundle.FilePath)) continue;         // the Android builder has moved it by now
                sizes[group] = (sizes.TryGetValue(group, out long sum) ? sum : 0) + new FileInfo(bundle.FilePath).Length;
                if (!ContentGroups.ShipsWithTheGame(group)) fetched.Add(bundle.FilePath);
            }
            string Mb(long bytes) => $"{bytes / 1048576.0:0.0} MB";
            Debug.Log($"[Content] {built.AssetBundleBuildResults.Count} bundles\n" + string.Join("\n", sizes.Select(s => $"[Content] {s.Key}: {Mb(s.Value)}")) +
                $"\n[Content] with the game: {Mb(sizes.Where(s => ContentGroups.ShipsWithTheGame(s.Key)).Sum(s => s.Value))}, on demand: {Mb(sizes.Where(s => !ContentGroups.ShipsWithTheGame(s.Key)).Sum(s => s.Value))}");
            if (EditorUserBuildSettings.activeBuildTarget == BuildTarget.WebGL) Compress(fetched);
        }

        /// <summary>
        /// Writes the CDN's files once more, in Brotli, to ServerData/WebGL-br under the same names. Upload that folder and have the CDN send
        /// "Content-Encoding: br" with it. The browser unpacks them, and the game never knows.
        /// </summary>
        static void Compress(List<string> files)
        {
            if (files.Count == 0) return;
            string to = Path.GetDirectoryName(files[0]) + "-br";
            if (Directory.Exists(to)) Directory.Delete(to, true);
            Directory.CreateDirectory(to);
            long before = 0, after = 0;
            Parallel.ForEach(files, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount / 2) }, file =>
            {
                string target = Path.Combine(to, Path.GetFileName(file));
                using (var from = File.OpenRead(file))
                using (var into = File.Create(target))
                using (var brotli = new BrotliStream(into, System.IO.Compression.CompressionLevel.Optimal)) from.CopyTo(brotli, 1 << 20);
                System.Threading.Interlocked.Add(ref before, new FileInfo(file).Length);
                System.Threading.Interlocked.Add(ref after, new FileInfo(target).Length);
            });
            Debug.Log($"[Content] Brotli: {before / 1048576.0:0.0} MB are {after / 1048576.0:0.0} MB in {to}");
        }
    }
}
