using UnityEditor;
using UnityEngine;
using Kage;

namespace KageEditor
{
    /// <summary>
    /// Imports the two pictures Akari's effects are painted with (Art/Akari/Aura, drawn by Tools/kage_combat/akari_aura_atlas.py) and puts them where the game finds them. Safe to run again.
    /// In batch mode: -executeMethod KageEditor.AkariEffectBuilder.Build -quit
    /// </summary>
    public static class AkariEffectBuilder
    {
        const string Folder = "Assets/Kage/Art/Akari/Aura/", Bank = "Assets/Kage/Resources/AkariAttackEffects.asset";

        [MenuItem("Kage/Akari/Import flames and ring engraving")]
        public static void Build()
        {
            AssetDatabase.Refresh();
            var bank = AssetDatabase.LoadAssetAtPath<AkariAttackEffects>(Bank);
            bank.flames = Picture("Akari_Flames.png", TextureWrapMode.Repeat, 0f);
            bank.ringRelief = Picture("Akari_RingRelief.png", TextureWrapMode.Clamp, -0.5f);
            EditorUtility.SetDirty(bank);
            AssetDatabase.SaveAssets();
        }

        /// <summary>A picture of numbers and not of colours: linear, whole, with smaller copies for a small screen. Both go round to the right and left.</summary>
        static Texture2D Picture(string file, TextureWrapMode up, float sharper)
        {
            if (AssetImporter.GetAtPath(Folder + file) is TextureImporter t)
            {
                (t.textureType, t.sRGBTexture, t.mipmapEnabled, t.alphaSource) = (TextureImporterType.Default, false, true, TextureImporterAlphaSource.None);
                (t.wrapModeU, t.wrapModeV, t.filterMode, t.mipMapBias, t.anisoLevel) = (TextureWrapMode.Repeat, up, FilterMode.Trilinear, sharper, 4);
                (t.maxTextureSize, t.textureCompression) = (512, TextureImporterCompression.Uncompressed);
                t.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + file);
        }
    }
}
