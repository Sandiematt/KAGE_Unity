using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Kage;
using Kage.CombatLab;
using Kage.Rules;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Android;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEngine;
using UnityEngine.AddressableAssets.Android;
using Object = UnityEngine.Object;

namespace KageEditor
{
    /// <summary>
    /// Keeps the Addressables groups in step with the files (ADR-0017). Nobody drags an asset into a group: a set saved under Content/Sprites is sorted by what
    /// it is, and what several sets share is found by their references.
    /// <list type="bullet">
    /// <item><b>CoreUI</b> and <b>KageCore</b> ship with the game: the menus, Kage's own set, his empty-handed one, the old drawings two sets borrow
    /// (<see cref="SpriteLent"/>) and the Idle previews.</item>
    /// <item><b>Weapon_(id)</b>, <b>Boss_(id)</b> and <b>Stage_(chapter)</b> are fetched when they are needed.</item>
    /// </list>
    /// It runs before every content build and whenever a set comes or goes, and can be run by hand: KAGE/Content/Sync Groups, or
    /// -executeMethod KageEditor.ContentGroups.SyncAndQuit.
    /// </summary>
    public static class ContentGroups
    {
        public const string CoreUi = "CoreUI", KageCore = "KageCore", Weapon = "Weapon_", Boss = "Boss_", Stage = "Stage_";
        const string IndexPath = "Assets/Kage/Content/CoreIndex.asset";

        public static bool ShipsWithTheGame(string group) => group is CoreUi or KageCore;

        [MenuItem("KAGE/Content/Sync Groups")]
        public static void Sync() => Debug.Log(Run());

        public static void SyncAndQuit() => EditorJob.Run("ContentGroups", Run);

        static string Run()
        {
            var settings = ContentProfiles.Settings();
            var places = Places();
            WriteIndex();

            var wanted = new Dictionary<string, Place> { [IndexPath] = new Place(CoreUi, CoreContent.Address, null) };
            foreach (var (path, group) in places) wanted[path] = new Place(group, AddressOf(path), ShipsWithTheGame(group) ? LabelOf(path) : null);
            foreach (var (path, place) in Shared(places)) wanted[path] = place;
            foreach (var (path, place) in Companions()) wanted[path] = place;

            foreach (var pair in wanted.OrderBy(p => p.Key, StringComparer.Ordinal))
            {
                string guid = AssetDatabase.AssetPathToGUID(pair.Key);
                var group = Group(settings, pair.Value.group);
                var entry = settings.FindAssetEntry(guid);
                if (entry == null || entry.parentGroup != group) entry = settings.CreateOrMoveEntry(guid, group, false, false);
                if (entry.address != pair.Value.address) entry.SetAddress(pair.Value.address, false);
                foreach (string label in entry.labels.Where(l => l != pair.Value.label).ToList()) entry.SetLabel(label, false, false, false);
                if (pair.Value.label != null && !entry.labels.Contains(pair.Value.label)) entry.SetLabel(pair.Value.label, true, true, false);
            }

            foreach (var group in settings.groups.Where(g => g != null && Managed(g.Name)).ToList())
            {
                foreach (var entry in group.entries.ToList())
                    if (!wanted.ContainsKey(entry.AssetPath)) settings.RemoveAssetEntry(entry.guid, false);
                if (group.entries.Count == 0) settings.RemoveGroup(group);
            }
            foreach (string label in settings.GetLabels().Where(l => (l.StartsWith("set ") || l.StartsWith("idle ") || l.StartsWith("shared ")) && wanted.Values.All(p => p.label != l)).ToList())
                settings.RemoveLabel(label, false);
            settings.DefaultGroup = Group(settings, CoreUi);
            settings.SetDirty(AddressableAssetSettings.ModificationEvent.BatchModification, null, true, true);
            AssetDatabase.SaveAssets();
            return string.Join("\n", settings.groups.Where(g => g != null && Managed(g.Name)).OrderBy(g => g.Name, StringComparer.Ordinal)
                .Select(g => $"{g.Name}: {string.Join(", ", g.entries.Where(e => e.address.StartsWith(SpriteRoster.Folder) || e.address == CoreContent.Address).Select(e => e.address).OrderBy(a => a, StringComparer.Ordinal))}" +
                    (g.entries.Count(e => e.address.StartsWith(SpriteFighterSet.PreviewAddress)) is var idles and > 0 ? $", {idles} Idle previews" : "") +
                    (g.entries.Count(e => e.address.StartsWith("Assets/")) is var shared and > 0 ? $", {shared} files that several use" : ""))
                .Prepend("Addressables groups"));
        }

        readonly struct Place
        {
            public readonly string group, address, label;
            public Place(string group, string address, string label) { this.group = group; this.address = address; this.label = label; }
        }

        /// <summary>Pictures that belong to a boss and are no sprite set: Takashi's Susanoo, its atlas and the places of its joints (<see cref="TakashiSusanooView"/>). They come and go with his fight.</summary>
        static IEnumerable<(string path, Place place)> Companions()
        {
            const string susanoo = "Assets/Kage/Art/Sprites/Susanoo/takashi_susanoo";
            yield return (susanoo + ".png", new Place(Boss + Takashi.Id, "Susanoo/takashi", null));
            yield return (susanoo + ".json", new Place(Boss + Takashi.Id, "Susanoo/takashi.places", null));
        }

        static bool IsPreview(string path) => path.StartsWith(SpriteFighterSet.PreviewFolder);
        static string AddressOf(string path) => (IsPreview(path) ? SpriteFighterSet.PreviewAddress : SpriteRoster.Folder) + Path.GetFileNameWithoutExtension(path);
        static string LabelOf(string path) => (IsPreview(path) ? "idle " : "set ") + Path.GetFileNameWithoutExtension(path);

        static bool Managed(string group) => ShipsWithTheGame(group) || group.StartsWith(Weapon) || group.StartsWith(Boss) || group.StartsWith(Stage);

        /// <summary>Every sprite asset of the game and the group it goes in.</summary>
        public static Dictionary<string, string> Places() =>
            AssetDatabase.FindAssets("t:ScriptableObject", new[] { AddressableSprites.Folder.TrimEnd('/'), SpriteFighterSet.PreviewFolder.TrimEnd('/') }).Select(AssetDatabase.GUIDToAssetPath)
                .Where(path => AssetDatabase.GetMainAssetTypeAtPath(path) is { } type && (type == typeof(SpriteFighterSet) || type == typeof(SpriteLent)))
                .Distinct().OrderBy(path => path, StringComparer.Ordinal)
                .ToDictionary(path => path, path => IsPreview(path) ? KageCore : GroupOf(Path.GetFileNameWithoutExtension(path)));

        /// <summary>
        /// The group of a set: Kage's core, one of his weapons, a sub-boss or boss by name, or the chapter in which the player first meets the foe. One that
        /// no stage brings goes with the last chapter, so it is never lost.
        /// </summary>
        public static string GroupOf(string id)
        {
            if (id == KageCharacter.Id || id == SpriteRoster.KageBare || id == SpriteLent.Asset) return KageCore;
            if (id == SpriteRoster.KageClimb)      // with the first road that has a ledge
                return Stage + (GameRules.Stages.FirstOrDefault(s => StageSprites.HasLedges(s.Id)) ?? GameRules.Stages.Last(s => !s.ComingSoon)).Chapter;
            foreach (var pair in SpriteRoster.KageKatanas.Concat(SpriteRoster.KageWeapons))
                if (pair.Value == id) return Weapon + pair.Key;
            foreach (var stage in GameRules.Stages)
            {
                if (!StageSprites.FoeSetsOf(stage.Id).Contains(id)) continue;
                return stage.Kind is StageKind.SubBoss or StageKind.Boss ? Boss + id : Stage + stage.Chapter;
            }
            Debug.LogWarning($"No stage brings {id}: it goes in the last chapter's group.");
            return Stage + GameRules.Stages.Last(s => !s.ComingSoon).Chapter;
        }

        /// <summary>
        /// What more than one set refers to: Kage's sheets that his weapons borrow, and the manifests and joints that go with them. Left alone each bundle would
        /// get a copy. They get their own entries, with one label for all that the same sets use, so a bundle is let go when the last of just those sets is. A fighter's
        /// Idle goes with his preview.
        /// </summary>
        static IEnumerable<KeyValuePair<string, Place>> Shared(Dictionary<string, string> places)
        {
            var users = new SortedDictionary<string, List<string>>(StringComparer.Ordinal);
            foreach (string set in places.Keys)
                foreach (string file in AssetDatabase.GetDependencies(set, true))
                {
                    if (file == set || places.ContainsKey(file) || !file.StartsWith("Assets/") || file.EndsWith(".cs") || file.EndsWith(".shader")) continue;
                    if (!users.TryGetValue(file, out var by)) users[file] = by = new List<string>();
                    by.Add(set);
                }
            var labels = new Dictionary<string, string>();
            foreach (var pair in users)
            {
                if (pair.Value.Count < 2) continue;
                if (pair.Value.Where(IsPreview).ToList() is { Count: 1 } preview)
                {
                    yield return new KeyValuePair<string, Place>(pair.Key, new Place(KageCore, pair.Key, LabelOf(preview[0])));
                    continue;
                }
                string by = string.Join(" ", pair.Value.Select(Path.GetFileNameWithoutExtension));
                if (!labels.TryGetValue(by, out string label))
                    labels[by] = label = $"shared {(pair.Value.Count <= 2 ? by : $"{Path.GetFileNameWithoutExtension(pair.Value[0])} and {pair.Value.Count - 1} {Hash128.Compute(by).ToString()[..4]}")}";     // part of a file's name: no signs
                string home = pair.Value.Select(set => places[set]).FirstOrDefault(ShipsWithTheGame) ?? places[pair.Value[0]];
                yield return new KeyValuePair<string, Place>(pair.Key, new Place(home, pair.Key, label));
            }
        }

        static AddressableAssetGroup Group(AddressableAssetSettings settings, string name)
        {
            var group = settings.FindGroup(name);
            if (group == null) group = settings.CreateGroup(name, false, false, false, null, typeof(BundledAssetGroupSchema), typeof(ContentUpdateGroupSchema), typeof(PlayAssetDeliverySchema));
            bool ships = ShipsWithTheGame(name);
            var bundles = group.GetSchema<BundledAssetGroupSchema>() ?? group.AddSchema<BundledAssetGroupSchema>();
            bundles.UseDefaultSchemaSettings = false;
            bundles.BuildPath.SetVariableByName(settings, ships ? AddressableAssetSettings.kLocalBuildPath : AddressableAssetSettings.kRemoteBuildPath);
            bundles.LoadPath.SetVariableByName(settings, ships ? AddressableAssetSettings.kLocalLoadPath : AddressableAssetSettings.kRemoteLoadPath);
            // The core is parted by who uses what, and the foes of a chapter one by one, so a road brings its own alone. A weapon or a boss is one file.
            bundles.BundleMode = name == KageCore ? BundledAssetGroupSchema.BundlePackingMode.PackTogetherByLabel
                : name.StartsWith(Stage) ? BundledAssetGroupSchema.BundlePackingMode.PackSeparately : BundledAssetGroupSchema.BundlePackingMode.PackTogether;
            // LZ4 everywhere: the browser can't unpack LZMA, and with the others a sheet is read from the file without unpacking the whole of it.
            bundles.Compression = BundledAssetGroupSchema.BundleCompressionMode.LZ4;
            bundles.BundleNaming = BundledAssetGroupSchema.BundleNamingStyle.AppendHash;        // a CDN may keep each file for good
            bundles.UseAssetBundleCache = true;
            bundles.UseAssetBundleCrc = !ships;
            bundles.UseAssetBundleCrcForCachedBundles = false;
            bundles.RetryCount = ships ? 0 : 3;
            bundles.Timeout = ships ? 0 : 20;           // seconds without a byte
            bundles.IncludeGUIDInCatalog = false;
            bundles.IncludeLabelsInCatalog = false;
            var pad = group.GetSchema<PlayAssetDeliverySchema>() ?? group.AddSchema<PlayAssetDeliverySchema>();
            pad.AssetPackDeliveryType = ships ? DeliveryType.InstallTime : DeliveryType.OnDemand;
            return group;
        }

        /// <summary>Lists every file under Content/CoreUI for the player (<see cref="CoreIndex"/>).</summary>
        static void WriteIndex()
        {
            var files = Directory.GetFiles(CoreContent.Root, "*", SearchOption.AllDirectories).Where(f => !f.EndsWith(".meta")).Select(f => f.Replace('\\', '/'))
                .OrderBy(f => f, StringComparer.Ordinal).ToArray();
            var index = AssetDatabase.LoadAssetAtPath<CoreIndex>(IndexPath);
            bool isNew = !index;
            if (isNew) index = ScriptableObject.CreateInstance<CoreIndex>();
            var paths = files.Select(f => Path.ChangeExtension(f[CoreContent.Root.Length..], null)).ToArray();
            var twice = paths.GroupBy(p => p).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
            if (twice.Count > 0) throw new InvalidDataException($"Two files answer to one path under {CoreContent.Root}: {string.Join(", ", twice)}");
            var assets = files.Select(AssetDatabase.LoadMainAssetAtPath).ToArray();
            if (!isNew && index.paths.SequenceEqual(paths) && index.assets.SequenceEqual(assets)) return;
            (index.paths, index.assets) = (paths, assets);
            if (isNew) AssetDatabase.CreateAsset(index, IndexPath);
            EditorUtility.SetDirty(index);
            AssetDatabase.SaveAssetIfDirty(index);
        }

        /// <summary>A set that comes or goes is sorted at once, so Play mode finds it.</summary>
        sealed class Watch : AssetPostprocessor
        {
            static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
            {
                if (Application.isBatchMode) return;            // a job there syncs when it is done
                bool Ours(string path) => (path.StartsWith(AddressableSprites.Folder) || IsPreview(path)) && path.EndsWith(".asset");
                var known = AddressableAssetSettingsDefaultObject.Settings;
                if (known == null) return;
                bool news = imported.Any(p => Ours(p) && known.FindAssetEntry(AssetDatabase.AssetPathToGUID(p)) == null) || deleted.Any(Ours) || moved.Any(Ours) || movedFrom.Any(Ours);
                if (news) EditorApplication.delayCall += () => { if (!EditorApplication.isPlayingOrWillChangePlaymode) Sync(); };
            }
        }
    }
}
