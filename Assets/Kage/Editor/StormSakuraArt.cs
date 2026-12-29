using UnityEditor;
using UnityEngine;

namespace KageEditor
{
    /// <summary>
    /// Import settings of the storm clouds and the cherry blossoms: KAGE/Import Storm Clouds and Cherry Blossoms, or Unity.exe -batchmode -projectPath . -executeMethod
    /// KageEditor.StormSakuraArt.Import -quit. Once after their pictures come into the project or are made again; the settings are then in their .meta files.
    /// <para>On purpose not an <see cref="AssetPostprocessor"/>: a new one that looks at textures makes Unity import every texture of the project again, all the fighters' sheets with them.</para>
    /// </summary>
    public static class StormSakuraArt
    {
        const string Storm = "Assets/Kage/Resources/Kage/Storm/", Sakura = "Assets/Kage/Content/CoreUI/UI/Sakura/";

        [MenuItem("KAGE/Import Storm Clouds and Cherry Blossoms")]
        public static void Import()
        {
            // the clouds' maps are numbers, not colours, and a compressed step in them would show as a ragged edge
            int done = Set(Storm + "storm_clouds.png", colours: false);
            foreach (string name in new[] { "sakura_branch", "sakura_blossom", "sakura_petal" }) done += Set(Sakura + name + ".png", colours: true);
            Debug.Log($"Storm clouds and cherry blossoms: {done} of 4 pictures imported.");
        }

        static int Set(string path, bool colours)
        {
            AssetDatabase.ImportAsset(path);
            if (AssetImporter.GetAtPath(path) is not TextureImporter t) { Debug.LogWarning(path + " is not there."); return 0; }
            t.textureType = TextureImporterType.Default;
            t.sRGBTexture = colours;
            t.alphaSource = TextureImporterAlphaSource.FromInput;
            t.alphaIsTransparency = colours;
            t.npotScale = TextureImporterNPOTScale.None;
            t.mipmapEnabled = true;                 // they are drawn at a half to a tenth of their size
            t.filterMode = FilterMode.Trilinear;
            t.wrapMode = TextureWrapMode.Clamp;
            t.maxTextureSize = 2048;
            t.textureCompression = TextureImporterCompression.Uncompressed;
            t.isReadable = false;
            t.SaveAndReimport();
            return 1;
        }
    }
}
