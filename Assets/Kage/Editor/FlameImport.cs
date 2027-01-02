using UnityEditor;
using UnityEngine;

namespace KageEditor
{
    /// <summary>
    /// The fire's two flipbooks (Tools/flame_art/sheet.py) as 3D textures of one byte a texel, a slice for each frame: numbers, not colours, so linear and uncompressed, 4 MB and 1.1 MB on every platform. The loop
    /// runs on from its last slice into its first, the burst stops. Run it once after the files were made for the first time: KAGE/Import Flames, or -executeMethod KageEditor.FlameImport.Run. The settings are kept in
    /// their .meta files from then on. (No AssetPostprocessor: a new one makes Unity import every texture of the project again.)
    /// </summary>
    static class FlameImport
    {
        [MenuItem("KAGE/Import Flames")]
        public static void Run()
        {
            Set("Assets/Kage/Content/CoreUI/Fire/flames.png", 4, 8, TextureWrapMode.Repeat);
            Set("Assets/Kage/Content/CoreUI/Fire/flame_burst.png", 8, 4, TextureWrapMode.Clamp);
            ContentGroups.Sync();           // the index of the CoreUI group names them
        }

        static void Set(string path, int columns, int rows, TextureWrapMode through)
        {
            var t = (TextureImporter)AssetImporter.GetAtPath(path);
            var s = new TextureImporterSettings();
            t.ReadTextureSettings(s);
            s.textureType = TextureImporterType.SingleChannel;
            s.singleChannelComponent = TextureImporterSingleChannelComponent.Red;
            s.textureShape = TextureImporterShape.Texture3D;
            (s.flipbookColumns, s.flipbookRows) = (columns, rows);
            s.sRGBTexture = s.mipmapEnabled = s.readable = s.alphaIsTransparency = false;
            s.npotScale = TextureImporterNPOTScale.None;
            s.filterMode = FilterMode.Bilinear;
            s.wrapModeU = s.wrapModeV = TextureWrapMode.Clamp;
            s.wrapModeW = through;
            t.SetTextureSettings(s);
            t.maxTextureSize = 2048;
            t.textureCompression = TextureImporterCompression.Uncompressed;
            t.SaveAndReimport();
            var made = AssetDatabase.LoadAssetAtPath<Texture3D>(path);
            Debug.Log($"{path}: {(made != null ? $"{made.width} x {made.height} x {made.depth} {made.format}" : "not a 3D texture")}");
        }
    }
}
