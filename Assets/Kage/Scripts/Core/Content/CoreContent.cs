using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using Object = UnityEngine.Object;

namespace Kage
{
    /// <summary>
    /// The CoreUI group (ADR-0017): the fonts, the menu pictures, the menu sounds and theme, and the mix. It ships with the game and stays in memory for the
    /// whole run. <see cref="GameFlow"/> waits for it before it draws its first screen, and from then on everything in it is there at once.
    /// </summary>
    public static class CoreContent
    {
        /// <summary>The folder its files lie in. A file is asked for by its path below it, without the ending.</summary>
        public const string Root = "Assets/Kage/Content/CoreUI/";
        /// <summary>The address of the <see cref="CoreIndex"/>.</summary>
        public const string Address = "CoreUI";

        static AsyncOperationHandle<CoreIndex> _reading;
        static Dictionary<string, Object> _assets;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatic()
        {
            _reading = default;
            _assets = null;
        }

        /// <summary>
        /// Starts to read the group, and reads it to the end where the platform can wait for a file. True once it is in: on the desktop always, on Android and
        /// WebGL some frames later. Ask again until then.
        /// </summary>
        public static bool Ready()
        {
#if UNITY_EDITOR
            return true;        // read from the project, file by file (Load)
#else
            if (_assets != null) return true;
            if (!_reading.IsValid()) _reading = Addressables.LoadAssetAsync<CoreIndex>(Address);
            if (!_reading.IsDone && AddressableSprites.CanWait) _reading.WaitForCompletion();
            if (!_reading.IsDone || _reading.Status != AsyncOperationStatus.Succeeded) return false;
            _assets = _reading.Result.ByPath();
            return true;
#endif
        }

        /// <summary>It could not be read: the download broke off, or the browser refused it. <see cref="Retry"/> asks once more.</summary>
        public static bool Failed => _reading.IsValid() && _reading.IsDone && _reading.Status == AsyncOperationStatus.Failed;

        /// <summary>The share that is in, 0 to 1.</summary>
        public static float Progress => _assets != null ? 1f : _reading.IsValid() ? _reading.PercentComplete : 0f;

        public static void Retry()
        {
            if (!Failed) return;
            Addressables.Release(_reading);
            _reading = default;
        }

        /// <summary>A file of the group by its path below <see cref="Root"/>, or null when there is none.</summary>
        public static T Load<T>(string path) where T : Object
        {
#if UNITY_EDITOR
            foreach (string ending in Endings)
                if (UnityEditor.AssetDatabase.LoadAssetAtPath<T>(Root + path + ending) is { } asset && asset) return asset;
            return null;
#else
            if (Ready()) return _assets.TryGetValue(path, out var asset) ? asset as T : null;
            Debug.LogError($"{path} was asked for before the CoreUI group was read.");
            return null;
#endif
        }

        /// <summary>Every file of a kind below a folder of the group ("UI/Img").</summary>
        public static IEnumerable<T> LoadAll<T>(string folder) where T : Object
        {
#if UNITY_EDITOR
            if (!UnityEditor.AssetDatabase.IsValidFolder(Root + folder)) yield break;
            foreach (string guid in UnityEditor.AssetDatabase.FindAssets("t:" + typeof(T).Name, new[] { Root + folder }))
                if (UnityEditor.AssetDatabase.LoadAssetAtPath<T>(UnityEditor.AssetDatabase.GUIDToAssetPath(guid)) is { } asset && asset) yield return asset;
#else
            if (!Ready()) yield break;
            foreach (var pair in _assets)
                if (pair.Key.StartsWith(folder + "/", StringComparison.Ordinal) && pair.Value is T asset) yield return asset;
#endif
        }

#if UNITY_EDITOR
        static readonly string[] Endings = { ".png", ".ttf", ".wav", ".ogg", ".asset" };
#endif
    }
}
