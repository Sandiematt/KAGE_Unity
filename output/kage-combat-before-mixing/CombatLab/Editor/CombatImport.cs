using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace Kage.CombatLab.Editor
{
    public sealed class CombatImport : AssetPostprocessor
    {
        internal const string Strips = "Assets/Kage/Art/Sprites/KageCombat/";
        /// <summary>Everyone else: one folder per fighter, each with its own *_anims.json.</summary>
        internal const string Roster = "Assets/Kage/Art/Sprites/Roster/";
        internal const string Art = "Assets/Kage/CombatLab/Art/";

        void OnPreprocessTexture()
        {
            bool strip = assetPath.StartsWith(Strips) || assetPath.StartsWith(Roster);
            if (!strip && !assetPath.StartsWith(Art)) return;
            var importer = (TextureImporter)assetImporter;
            string id = Path.GetFileNameWithoutExtension(assetPath);
            bool mask = id == "Crescent" || id == "Bristles";
            importer.maxTextureSize = 8192; // pack.py keeps every sheet inside this.
            // BC7 on desktop. Uncompressed, the combat strips would take hundreds of MB.
            importer.textureCompression = strip ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Uncompressed;
            // The stage and post shrink about two times on screen. Mips keep their ink edges smooth.
            bool scenery = id == "Arena" || id == "Dummy";
            importer.mipmapEnabled = scenery;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = scenery ? FilterMode.Trilinear : FilterMode.Bilinear;
            importer.sRGBTexture = !mask;
            if (mask)
            {
                importer.textureType = TextureImporterType.Default;
                return;
            }
            importer.textureType = TextureImporterType.Sprite;
            importer.alphaIsTransparency = true;
            importer.spriteImportMode = strip ? SpriteImportMode.Multiple : SpriteImportMode.Single;
            // A sheet the timing file does not list keeps the slices it has.
            var clip = strip ? Clip(assetPath, id) : null;
            if (strip && clip == null) return;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spritePixelsPerUnit = id switch
            {
                "Arena" => 300,
                "Dummy" or "Shadow" => 400,
                // Every cell size covers the same 5.12 world units.
                _ => strip ? 100f * clip.cellHeight / 512 : 100
            };
            settings.spriteGenerateFallbackPhysicsShape = false;
            if (id == "Dummy") settings.spriteAlignment = (int)SpriteAlignment.BottomCenter;
            importer.SetTextureSettings(settings);
            if (!strip) return;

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
                    rect = Area(image),
                    alignment = SpriteAlignment.Custom, pivot = new Vector2(image.anchor[0], image.anchor[1])
                };
            }
            data.SetSpriteRects(slices);
            data.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(
                slices.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
            data.Apply();
        }

        internal static Rect Area(Drawing image) => new(image.rect[0], image.rect[1], image.rect[2], image.rect[3]);

        static CombatClip Clip(string sheet, string id)
        {
            string path = Directory.GetFiles(Path.GetDirectoryName(sheet), "*_anims.json").FirstOrDefault();
            if (path == null) return null;
            var clip = JsonUtility.FromJson<CombatLibrary>(File.ReadAllText(path)).clips.FirstOrDefault(c => c.id == id);
            return clip?.images?.Length > 0 ? clip : null;
        }
    }
}
