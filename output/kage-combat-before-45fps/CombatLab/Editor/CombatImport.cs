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
        internal const string Art = "Assets/Kage/CombatLab/Art/";

        void OnPreprocessTexture()
        {
            bool strip = assetPath.StartsWith(Strips);
            if (!strip && !assetPath.StartsWith(Art)) return;
            var importer = (TextureImporter)assetImporter;
            string id = Path.GetFileNameWithoutExtension(assetPath);
            bool mask = id == "Crescent" || id == "Bristles";
            // Nine 768px cells are 6912 wide, so the limit must never shrink a strip.
            importer.maxTextureSize = strip ? 16384 : 8192;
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
            // A strip is one row of square cells, so its height is the cell size.
            int width = 0, cell = 0;
            if (strip) importer.GetSourceTextureWidthAndHeight(out width, out cell);
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spritePixelsPerUnit = id switch
            {
                "Arena" => 300,
                "Dummy" or "Shadow" => 400,
                // Every cell size covers the same 5.12 world units.
                _ => strip ? 100f * cell / 512 : 100
            };
            settings.spriteGenerateFallbackPhysicsShape = false;
            if (id == "Dummy") settings.spriteAlignment = (int)SpriteAlignment.BottomCenter;
            importer.SetTextureSettings(settings);
            if (!strip) return;

            if (cell == 0 || width % cell != 0)
                throw new InvalidDataException(assetPath + " must be a horizontal strip of square cells.");
            var factory = new SpriteDataProviderFactories();
            factory.Init();
            var data = factory.GetSpriteEditorDataProviderFromObject(importer);
            data.InitSpriteEditorDataProvider();
            var old = data.GetSpriteRects().ToDictionary(r => r.name);
            var slices = new SpriteRect[width / cell];
            for (int i = 0; i < slices.Length; i++)
            {
                string name = $"{id}_{i:D2}";
                slices[i] = new SpriteRect {
                    name = name, spriteID = old.TryGetValue(name, out var r) ? r.spriteID : GUID.Generate(),
                    rect = new Rect(i * cell, 0, cell, cell),
                    alignment = SpriteAlignment.Custom, pivot = new Vector2(.5f, .15f)
                };
            }
            data.SetSpriteRects(slices);
            data.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(
                slices.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
            data.Apply();
        }
    }
}
