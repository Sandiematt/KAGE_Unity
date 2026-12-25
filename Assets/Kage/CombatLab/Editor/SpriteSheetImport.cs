using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using KageEditor;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace Kage.CombatLab.Editor
{
    /// <summary>
    /// Slices the sheets that Tools/kage_combat/pack.py writes, by the manifest beside them, and builds the
    /// <see cref="SpriteFighterSet"/> assets of the combat sandbox and of the game.
    /// </summary>
    public sealed class SpriteSheetImport : AssetPostprocessor
    {
        public const string KageSheets = "Assets/Kage/Art/Sprites/KageCombat/", Roster = "Assets/Kage/Art/Sprites/Roster/";
        /// <summary>Kage with empty hands: the clips his own sheets lack (<see cref="SpriteRoster.KageBare"/>).</summary>
        public const string KageBareSheets = "Assets/Kage/Art/Sprites/KageBare/";
        const string Art = "Assets/Kage/Art/Sprites/";

        const string Game = "Assets/Kage/Resources/" + SpriteRoster.Folder;

        /// <summary>The sheets of Kage with his other weapons, "kage_onikiri" in KageOnikiri/, and the set each belongs to. Only the ones there are.</summary>
        public static IEnumerable<(string folder, string id)> KageWeaponSheets => SpriteRoster.KageSets
            .Select(id => (folder: WeaponFolder(id), id)).Where(s => Directory.Exists(s.folder) && Manifest(s.folder) != null);

        static string WeaponFolder(string id) => Art + string.Concat(id.Split('_').Select(w => char.ToUpperInvariant(w[0]) + w[1..])) + "/";

        static bool IsSheet(string path) => path.StartsWith(KageSheets) || path.StartsWith(KageBareSheets) || path.StartsWith(Roster) ||
            SpriteRoster.KageSets.Any(id => path.StartsWith(WeaponFolder(id)));

        void OnPreprocessTexture()
        {
            if (!IsSheet(assetPath)) return;
            var importer = (TextureImporter)assetImporter;
            string id = Path.GetFileNameWithoutExtension(assetPath);
            importer.maxTextureSize = 8192; // pack.py keeps every sheet inside this.
            importer.textureCompression = TextureImporterCompression.CompressedHQ; // BC7 on desktop
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.sRGBTexture = true;
            importer.textureType = TextureImporterType.Sprite;
            importer.alphaIsTransparency = true;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            // A sheet the manifest does not list keeps the slices it has.
            var clip = Library(Path.GetDirectoryName(assetPath))?.clips.FirstOrDefault(c => c.id == id);
            if (clip?.images == null || clip.images.Length == 0) return;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spritePixelsPerUnit = 100f * clip.cellHeight / 512; // Every cell size covers the same 5.12 units.
            settings.spriteGenerateFallbackPhysicsShape = false;
            importer.SetTextureSettings(settings);

            var factory = new SpriteDataProviderFactories();
            factory.Init();
            var data = factory.GetSpriteEditorDataProviderFromObject(importer);
            data.InitSpriteEditorDataProvider();
            var old = data.GetSpriteRects().ToDictionary(r => r.name);
            var slices = new SpriteRect[clip.images.Length];
            for (int i = 0; i < slices.Length; i++)
            {
                string name = $"{id}_{i:D2}";
                var image = clip.images[i];
                slices[i] = new SpriteRect {
                    name = name, spriteID = old.TryGetValue(name, out var r) ? r.spriteID : GUID.Generate(),
                    rect = Area(image), alignment = SpriteAlignment.Custom, pivot = new Vector2(image.anchor[0], image.anchor[1])
                };
            }
            data.SetSpriteRects(slices);
            data.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(
                slices.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
            data.Apply();
        }

        static Rect Area(SpriteDrawing image) => new(image.rect[0], image.rect[1], image.rect[2], image.rect[3]);

        static string Manifest(string folder) => Directory.GetFiles(folder, "*_anims.json").FirstOrDefault()?.Replace('\\', '/');

        static SpriteManifest Library(string folder)
        {
            string path = Manifest(folder);
            return path == null ? null : JsonUtility.FromJson<SpriteManifest>(File.ReadAllText(path));
        }

        /// <summary>
        /// Builds the game's set of Kage and of every fighter in the roster whose manifest names a character: from then on he is a sprite fighter
        /// (<see cref="SpriteRoster"/>). Safe to run again. In batch mode: -executeMethod Kage.CombatLab.Editor.SpriteSheetImport.BuildRoster
        /// </summary>
        [MenuItem("Kage/Sprites/Build Roster")]
        public static void BuildRoster()
        {
            foreach (string folder in Directory.GetDirectories(Roster).Append(KageSheets))
            {
                string at = folder.Replace('\\', '/').TrimEnd('/') + "/", id = Library(at)?.character;
                if (string.IsNullOrEmpty(id)) continue;
                if (CharacterCatalog.Get(id) == null) throw new InvalidDataException($"{at} is drawn after {id}, which is not a character");
                var set = Build(at, Game + id + ".asset");
                Debug.Log($"Sprite set {id}: {set.Clips.Count} clips, {set.sprites.Length} sprites");
            }
            // His second set is no character of its own: after his, whose sheets it borrows.
            var bare = Build(KageBareSheets, Game + SpriteRoster.KageBare + ".asset");
            Debug.Log($"Sprite set {SpriteRoster.KageBare}: {bare.Clips.Count} clips, {bare.sprites.Length} sprites");
            foreach (var (folder, id) in KageWeaponSheets)
            {
                var set = Build(folder, Game + id + ".asset");
                Debug.Log($"Sprite set {id}: {set.Clips.Count} clips, {set.sprites.Length} sprites");
            }
        }

        /// <summary>
        /// Builds the game's sets of these folders of the roster alone, and leaves every other asset as it is:
        /// -executeMethod Kage.CombatLab.Editor.SpriteSheetImport.BuildSome -sets Tsugumi,HollowWard. It ends Unity itself, with 1 when a set could not be
        /// built. The others named are built all the same.
        /// </summary>
        public static void BuildSome() => EditorJob.Run("SpriteSheetImport.BuildSome", () =>
        {
            var names = EditorJob.Names("-sets") ?? throw new ArgumentException("Name the sets to build: -sets Tsugumi,HollowWard");
            var built = new List<string>();
            var faults = new List<string>();
            foreach (string name in names.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                try { built.Add(BuildOne(name)); }
                catch (Exception e) { faults.Add($"{name}: {e.Message}"); Debug.LogException(e); }
                EditorUtility.UnloadUnusedAssetsImmediate();        // a sub-boss's sheets take half a gigabyte
            }
            string report = built.Count > 0 ? string.Join("\n", built) : "no set was built";
            return faults.Count == 0 ? report : throw new InvalidDataException($"NOT BUILT, their assets are as they were:\n{string.Join("\n", faults)}\nBuilt: {report}");
        });

        /// <summary>The set of one folder of the roster, by the folder's name. Says what is in it.</summary>
        static string BuildOne(string name)
        {
            string folder = Directory.GetDirectories(Roster).FirstOrDefault(d => string.Equals(Path.GetFileName(d), name, StringComparison.OrdinalIgnoreCase))?.Replace('\\', '/');
            if (folder == null) throw new DirectoryNotFoundException($"there is no {Roster}{name}: export his sheets first (pack.py --export)");
            var library = Library(folder + "/") ?? throw new FileNotFoundException($"no *_anims.json in {folder}");
            string id = library.character;
            if (string.IsNullOrEmpty(id) || CharacterCatalog.Get(id) == null) throw new InvalidDataException($"{folder} is drawn after \"{id}\", which is not a character");
            var twice = library.clips.GroupBy(c => c.id).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
            if (twice.Count > 0) throw new InvalidDataException($"{folder} has {string.Join(", ", twice)} more than once");
            string path = Game + id + ".asset";
            var set = Build(folder + "/", path);
            var lacks = SpriteClips.Missing(set.Library);
            return $"{path}: {set.Clips.Count} clips, {set.sprites.Length} sprites{(lacks.Count > 0 ? ", INCOMPLETE without " + string.Join(", ", lacks) : "")}";
        }

        /// <summary>Imports one folder's sheets if they need it and writes them into the set asset at path.</summary>
        public static SpriteFighterSet Build(string folder, string path)
        {
            string manifest = Manifest(folder) ?? throw new FileNotFoundException("No *_anims.json in " + folder);
            AssetDatabase.ImportAsset(manifest);
            var library = Library(folder);
            var own = library.clips;
            // Clips of another set come with that set's own slices: the sheets are not copied.
            string from = string.IsNullOrEmpty(library.lender) ? null : Art + library.lender + "/";
            var lent = from == null ? new SpriteClip[0] : SpriteClips.Borrowed(library, Library(from));
            library.clips = own.Concat(lent).ToArray();
            // Every fighter keeps the clip contract, Kage too.
            if (SpriteClips.Problems(library) is { Count: > 0 } broken)
                throw new InvalidDataException($"{folder} breaks the clip contract: {string.Join(", ", broken)}");
            if (SpriteClips.Missing(library) is { Count: > 0 } missing)
                Debug.Log($"INCOMPLETE sprite set {library.id}: no {string.Join(", ", missing)} yet. Death stands in.");
            var sprites = own.SelectMany(c => Slices(folder, c)).Concat(lent.SelectMany(c => Slices(from, c))).ToArray();
            var timing = AssetDatabase.LoadAssetAtPath<TextAsset>(manifest);
            if (!timing) throw new InvalidDataException($"{manifest} was not imported");
            var set = AssetDatabase.LoadAssetAtPath<SpriteFighterSet>(path);
            bool isNew = !set;
            if (isNew) set = ScriptableObject.CreateInstance<SpriteFighterSet>();
            set.timing = timing;
            set.lender = from == null ? null : AssetDatabase.LoadAssetAtPath<TextAsset>(Manifest(from));
            set.sprites = sprites;
            set.Forget();
            if (isNew)      // only now that it is whole: the game takes any set it finds
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                AssetDatabase.CreateAsset(set, path);
            }
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssetIfDirty(set);
            return set;
        }

        static Sprite[] Slices(string folder, SpriteClip clip)
        {
            string path = folder + (string.IsNullOrEmpty(clip.fileName) ? clip.id + ".png" : clip.fileName);
            var found = Load(path);
            // A sheet imported before its manifest changed is imported once more.
            if (AssetImporter.GetAtPath(path) is TextureImporter importer &&
                (importer.textureCompression != TextureImporterCompression.CompressedHQ || Wrong(found, clip) != null))
            {
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                found = Load(path);
            }
            if (Wrong(found, clip) is string problem) throw new InvalidDataException(path + ": " + problem);
            return Enumerable.Range(0, clip.images.Length).Select(i => found[$"{clip.id}_{i:D2}"]).ToArray();
        }

        static Dictionary<string, Sprite> Load(string path) =>
            AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToDictionary(s => s.name);

        static string Wrong(Dictionary<string, Sprite> found, SpriteClip clip)
        {
            for (int i = 0; i < clip.images.Length; i++)
            {
                string name = $"{clip.id}_{i:D2}";
                if (!found.TryGetValue(name, out var sprite)) return "missing slice " + name;
                if (sprite.rect != Area(clip.images[i])) return $"{name} covers {sprite.rect}, the manifest says {Area(clip.images[i])}";
            }
            return null;
        }
    }
}
