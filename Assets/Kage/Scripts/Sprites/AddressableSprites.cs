using System.Collections.Generic;
using Kage.CombatLab;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.AddressableAssets.ResourceLocators;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace Kage
{
    /// <summary>
    /// Where the sprite sets come from (ADR-0017): Unity Addressables, one address each ("Sprites/kage"). On the desktop they lie beside the game, on Android
    /// in asset packs of the Play Store, for the browser on a CDN, so a set can be a download away and the download can fail. <see cref="SpriteLoad"/> is one
    /// request. Outside Play mode the project's own assets are read.
    /// </summary>
    public static class AddressableSprites
    {
        /// <summary>The folder of the set assets. One saved here gets its group with KAGE/Content/Sync Groups.</summary>
        public const string Folder = "Assets/Kage/Content/Sprites/";

        /// <summary>
        /// True where a caller may stop the game until a file is in. A browser has one thread, which the download needs too, and a pack of the Play Store can't
        /// be waited for: there a set is asked for ahead of time, or its fighter is drawn by his parts.
        /// </summary>
        public static bool CanWait =>
#if UNITY_EDITOR || UNITY_STANDALONE
            true;
#else
            false;
#endif

        /// <summary>
        /// True where a set comes with its sheets, read on another thread. The Editor reads the project's own assets: there a sheet is read when it is first asked for, on the main thread, tens of
        /// milliseconds each. So nothing may be read ahead there while a screen is in use.
        /// </summary>
        public static bool SheetsComeAlong => !Application.isEditor;

        public static string Address(string id) => SpriteRoster.Folder + id;

        static AsyncOperationHandle<IResourceLocator> _catalog;
        // Sets that nobody's StageSprites holds: a duel in the arena, a portrait without a stage.
        static readonly Dictionary<string, SpriteLoad> Loose = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatic()
        {
            _catalog = default;
            Loose.Clear();
        }

        /// <summary>The list of what there is has been read.</summary>
        internal static bool CatalogRead(bool wait = false)
        {
            if (!_catalog.IsValid()) _catalog = Addressables.InitializeAsync(false);
            if (!_catalog.IsDone && wait && CanWait) _catalog.WaitForCompletion();
            return _catalog.IsDone;
        }

        /// <summary>A set that was never built is no failure: its fighter has a part set.</summary>
        internal static bool Exists(string address)
        {
            foreach (var catalog in Addressables.ResourceLocators)
                if (catalog.Locate(address, typeof(SpriteFighterSet), out _)) return true;
            return false;
        }

        /// <summary>
        /// A set for a caller without a <see cref="StageSprites"/>. Null when there is none, and where the game can't wait, until it is in: ask again.
        /// It is kept until <see cref="ReleaseLoose"/>.
        /// </summary>
        internal static SpriteFighterSet Get(string id)
        {
#if UNITY_EDITOR
            if (!Application.isPlaying) return UnityEditor.AssetDatabase.LoadAssetAtPath<SpriteFighterSet>(Folder + id + ".asset");
#endif
            if (!Loose.TryGetValue(id, out var load)) Loose[id] = load = new SpriteLoad(id);
            load.Wait();
            return load.IsDone ? load.Asset : null;
        }

        /// <summary>Adds the sets <see cref="Get"/> holds.</summary>
        internal static void AddLoose(HashSet<SpriteFighterSet> held)
        {
            foreach (var load in Loose.Values) if (load.Asset != null) held.Add(load.Asset);
        }

        /// <summary>Lets go of what <see cref="Get"/> read, each set once its last drawing is gone. The arena calls it when it is put away.</summary>
        internal static void ReleaseLoose()
        {
            var holds = new List<SpriteLoad>(Loose.Values);
            Loose.Clear();
            foreach (var hold in holds) StageSprites.Retire(hold);
        }
    }

    /// <summary>
    /// One request for a sprite set, and the hold on it: an Addressables handle that asks again when a download fails. Every holder has its own, and Addressables
    /// counts them, so the sheets of Kage's that another set borrows stay as long as either is held.
    /// </summary>
    internal sealed class SpriteLoad
    {
        /// <summary>Times it is asked for before the player hears of it, and the pauses in between. After that it goes on asking, slower.</summary>
        const int QuietTries = 3;
        const double FirstPause = 0.5, LongPause = 8;

        readonly string _address;
        AsyncOperationHandle<SpriteFighterSet> _handle;
        bool _in, _absent, _released;
        int _failures;
        double _again;

        /// <param name="preview">The set's Idle alone, for a menu (<see cref="SpriteFighterSet.idleOnly"/>).</param>
        public SpriteLoad(string id, bool preview = false)
        {
            _address = preview ? SpriteFighterSet.PreviewAddress + id : AddressableSprites.Address(id);
            Step();
        }

        static double Now => Time.realtimeSinceStartupAsDouble;

        void Step(bool wait = false)
        {
            if (_in || _absent || _released) return;
            if (!_handle.IsValid())
            {
                if (Now < _again || !AddressableSprites.CatalogRead(wait)) return;
                if (!AddressableSprites.Exists(_address)) { _absent = true; return; }
                _handle = Addressables.LoadAssetAsync<SpriteFighterSet>(_address);
            }
            if (!_handle.IsDone && wait && AddressableSprites.CanWait) _handle.WaitForCompletion();
            if (!_handle.IsDone) return;
            if (_handle.Status == AsyncOperationStatus.Succeeded && _handle.Result != null) { _in = true; _failures = 0; return; }
            Addressables.Release(_handle);
            _handle = default;
            _failures++;
            _again = Now + (_failures < QuietTries ? FirstPause * _failures : LongPause);
        }

        /// <summary>There is an answer: the set, or that there is none. A failed download is no answer.</summary>
        public bool IsDone { get { Step(); return _in || _absent; } }

        /// <summary>It failed again and again. It still asks every few seconds, and <see cref="Retry"/> asks at once.</summary>
        public bool Failed => !_in && !_absent && _failures >= QuietTries;

        /// <summary>The set. Null until it is in, and when there is none.</summary>
        public SpriteFighterSet Asset => _in ? _handle.Result : null;

        /// <summary>The share that is in, 0 to 1.</summary>
        public float Progress => _in || _absent ? 1f : _handle.IsValid() ? _handle.PercentComplete : 0f;

        /// <summary>What it has to fetch from the store or the CDN, bytes, and how much of it has come. Nothing for what is on the disk already.</summary>
        public (long have, long all) Download
        {
            get
            {
                if (_in || !_handle.IsValid()) return (0, 0);
                var status = _handle.GetDownloadStatus();
                return (status.DownloadedBytes, status.TotalBytes);
            }
        }

        public void Retry()
        {
            if (!Failed) return;
            _failures = 0;
            _again = 0;
            Step();
        }

        /// <summary>Stops the game until there is an answer or it failed, where that can be done (<see cref="AddressableSprites.CanWait"/>).</summary>
        public void Wait() => Step(wait: true);

        /// <summary>Gives the hold back. The last one to do so for a sheet frees it.</summary>
        public void Release()
        {
            if (_released) return;
            _released = true;
            if (_handle.IsValid()) Addressables.Release(_handle);
            _handle = default;
            _in = false;
        }
    }
}
