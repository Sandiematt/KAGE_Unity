using System.IO;
using UnityEditor;
using UnityEngine;

namespace Kage.CombatLab.Editor
{
    /// <summary>Import rules for the sandbox's stage art. SpriteSheetImport slices the fighters.</summary>
    public sealed class CombatImport : AssetPostprocessor
    {
        const string Art = "Assets/Kage/CombatLab/Art/";

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Art)) return;
            var importer = (TextureImporter)assetImporter;
            string id = Path.GetFileNameWithoutExtension(assetPath);
            bool mask = id == "Crescent" || id == "Bristles";
            importer.maxTextureSize = 8192;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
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
            importer.spriteImportMode = SpriteImportMode.Single;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spritePixelsPerUnit = id switch { "Arena" => 300, "Dummy" or "Shadow" => 400, _ => 100 };
            settings.spriteGenerateFallbackPhysicsShape = false;
            if (id == "Dummy") settings.spriteAlignment = (int)SpriteAlignment.BottomCenter;
            importer.SetTextureSettings(settings);
        }
    }
}
