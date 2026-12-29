using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.Rendering;
using UnityEngine;

namespace KageEditor
{
    /// <summary>
    /// Makes the playable Windows game: KAGE/Build Windows Game, or without a window
    /// Unity.exe -batchmode -nographics -projectPath . -executeMethod KageEditor.WindowsBuild.Build -buildOut D:/KAGE_Build/KAGE.exe
    /// (-nographics: a build needs no graphics card, and one that is busy with something else has ended Unity in the middle of it).
    /// The campaign comes first, so the game starts with its own title and menus. The arena is in it for the sandbox.
    /// </summary>
    public static class WindowsBuild
    {
        /// <summary>True while this class makes its build. Sentis comes with Unity's assistant, the game never calls it, and its shaders took longer than all others.</summary>
        internal static bool LeavesSentisOut;

        internal static readonly string[] Scenes = { "Assets/Scenes/KageCampaign.unity", "Assets/Scenes/KageArena.unity" };

        [MenuItem("KAGE/Build Windows Game")]
        public static void Build()
        {
            var args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-buildOut");
            string path = at >= 0 && at + 1 < args.Length ? args[at + 1] : "Builds/Windows/KAGE.exe";
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
            // The bank of the weapons' Effekseer accents names what lies in Art/WeaponFx now. Without it they stay silent, and nothing says so.
            WeaponAccentBuilder.Build();
            AssetDatabase.SaveAssets();

            LeavesSentisOut = true;
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = Scenes,
                locationPathName = path,
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.CompressWithLz4,
            });

            LeavesSentisOut = false;
            var done = report.summary;
            Debug.Log($"[Windows build] {done.result}: {path}, {done.totalSize / 1048576} MB, {done.totalTime.TotalSeconds:0} s, {done.totalErrors} errors, {done.totalWarnings} warnings");
            foreach (var step in report.steps)
                foreach (var message in step.messages)
                    if (message.type == LogType.Error || message.type == LogType.Exception)
                        Debug.Log($"[Windows build] {step.name}: {message.content}");
            if (Application.isBatchMode) EditorApplication.Exit(done.result == BuildResult.Succeeded ? 0 : 1);
        }
    }

    /// <summary>Takes the shaders of a package the game doesn't use out of the build above.</summary>
    class WithoutSentis : IPreprocessShaders, IPreprocessComputeShaders
    {
        public int callbackOrder => -100;

        public void OnProcessShader(Shader shader, ShaderSnippetData snippet, IList<ShaderCompilerData> variants)
        {
            if (WindowsBuild.LeavesSentisOut && shader.name.StartsWith("Hidden/Sentis", StringComparison.Ordinal)) variants.Clear();
        }

        public void OnProcessComputeShader(ComputeShader shader, string kernel, IList<ShaderCompilerData> variants)
        {
            if (WindowsBuild.LeavesSentisOut && AssetDatabase.GetAssetPath(shader).Contains("com.unity.ai.inference")) variants.Clear();
        }
    }
}
