using System.Collections.Generic;
using System.IO;
using System.Linq;
using Kage;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace KageEditor
{
    /// <summary>
    /// Slices the sheets that Tools/kage_combat/pack.py writes, by the manifest beside them, and builds the
    /// <see cref="SpriteFighterSet"/> assets. A fighter in Sprites/Roster whose manifest names a character goes into
    /// the game: his set lands in Resources/Sprites under that character's id.
    /// </summary>
    public sealed class SpriteSheetImport : AssetPostprocessor
    {
        public const string Kage = "Assets/Kage/Art/Sprites/KageCombat/", Roster = "Assets/Kage/Art/Sprites/Roster/";
        const string Game = "Assets/Kage/Resources/Sprites/";

        static bool IsSheet(string path) => path.StartsWith(Kage) || path.StartsWith(Roster);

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

        [MenuItem("Kage/Sprites/Build Roster")]
        static void Menu() => Debug.Log(BuildRoster());

        /// <summary>Builds the set of every roster fighter that belongs to a character. Safe to run again.</summary>
        public static string BuildRoster()
        {
            var lines = new List<string>();
            foreach (string folder in Directory.GetDirectories(Roster))
            {
                string at = folder.Replace('\\', '/') + "/";
                var library = Library(at);
                if (library == null || string.IsNullOrEmpty(library.character)) continue;
                var broken = SpriteClips.Problems(library);
                if (CharacterCatalog.Get(library.character) == null) broken.Add("no character " + library.character);
                if (broken.Count > 0) throw new InvalidDataException($"{at} can't go into the game: {string.Join(", ", broken)}");
                var set = Build(at, Game + library.character + ".asset");
                lines.Add($"{library.character}: {library.clips.Length} clips, {set.sprites.Length} sprites");
            }
            return "Sprite roster built. " + string.Join("; ", lines);
        }

        /// <summary>Imports one folder's sheets if they need it and writes them into the set asset at path.</summary>
        public static SpriteFighterSet Build(string folder, string path)
        {
            string manifest = Manifest(folder) ?? throw new FileNotFoundException("No *_anims.json in " + folder);
            AssetDatabase.ImportAsset(manifest);
            var clips = Library(folder).clips;
            var sprites = clips.SelectMany(c => Slices(folder, c)).ToArray();
            var set = AssetDatabase.LoadAssetAtPath<SpriteFighterSet>(path);
            if (!set)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                set = ScriptableObject.CreateInstance<SpriteFighterSet>();
                AssetDatabase.CreateAsset(set, path);
            }
            set.timing = AssetDatabase.LoadAssetAtPath<TextAsset>(manifest);
            set.sprites = sprites;
            set.Forget();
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
