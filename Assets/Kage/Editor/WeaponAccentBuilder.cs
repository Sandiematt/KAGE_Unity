using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Kage;

namespace KageEditor
{
    /// <summary>
    /// Imports the compiled Effekseer accents of Kage's weapons (Art/WeaponFx, built from vfx/src/VFX_Kage_*.py) and writes the bank the game plays
    /// them from, by file name. Safe to run again: it holds what lies in the folder, no more. In batch mode: -executeMethod KageEditor.WeaponAccentBuilder.Build
    /// <see cref="Pictures"/> photographs each of them: -executeMethod KageEditor.WeaponAccentBuilder.Pictures -accentOut folder [-accents a,b]. It ends Unity itself.
    /// </summary>
    public static class WeaponAccentBuilder
    {
        const string Folder = "Assets/Kage/Art/WeaponFx", Bank = "Assets/Kage/Resources/WeaponAccents.asset";

        [MenuItem("Kage/Weapons/Rebuild Effekseer accents")]
        public static void Build()
        {
            AssetDatabase.Refresh();
            // An effect takes its textures by path as it is imported, so they come first.
            foreach (var path in Files("*.png")) Texture(path);
            var effects = new List<Object>();
            foreach (var path in Files("*.efkefc"))
            {
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
                var effect = AssetDatabase.LoadMainAssetAtPath(Path.ChangeExtension(path, ".asset"));
                var lacks = WeaponAccents.Lacks(effect).ToList();
                if (lacks.Count > 0) Debug.LogError($"[WeaponAccents] {path} lacks {string.Join(", ", lacks)}: left out of the bank");
                else effects.Add(effect);
            }
            // The compiled .asset of an effect that is no longer there would stay in the project for good.
            foreach (var path in Files("*.asset"))
                if (!File.Exists(Path.ChangeExtension(path, ".efkefc"))) AssetDatabase.DeleteAsset(path);

            var bank = AssetDatabase.LoadAssetAtPath<WeaponAccents>(Bank);
            if (bank == null)
            {
                bank = ScriptableObject.CreateInstance<WeaponAccents>();
                AssetDatabase.CreateAsset(bank, Bank);
            }
            int count = bank.Fill(effects);
            EditorUtility.SetDirty(bank);
            AssetDatabase.SaveAssets();
            Debug.Log($"[WeaponAccents] {count} accents in {Bank}: {string.Join(", ", effects.Select(e => e.name))}");
        }

        static IEnumerable<string> Files(string pattern) => !Directory.Exists(Folder) ? new string[0]
            : Directory.GetFiles(Folder, pattern, SearchOption.AllDirectories).Select(p => p.Replace('\\', '/')).OrderBy(p => p, System.StringComparer.Ordinal).ToArray();

        /// <summary>A plain picture, not the sprite this 2D project makes of every new one. Effekseer sets the wrapping itself as it draws.</summary>
        static void Texture(string path)
        {
            if (AssetImporter.GetAtPath(path) is not TextureImporter t) return;
            if (t.textureType == TextureImporterType.Default && !t.mipmapEnabled && t.alphaIsTransparency && t.npotScale == TextureImporterNPOTScale.None) return;
            t.textureType = TextureImporterType.Default;
            t.sRGBTexture = true;
            t.alphaIsTransparency = true;
            t.mipmapEnabled = false;
            t.npotScale = TextureImporterNPOTScale.None;
            t.filterMode = FilterMode.Bilinear;
            t.SaveAndReimport();
        }

        // =====================================================================================
        //  PICTURES: Kage's review renders are taken in edit mode, where no accent plays
        // =====================================================================================
        static readonly float[] Frames = { 1, 2, 4, 6, 9, 12, 16, 21, 27, 36 };
        const int Cell = 320;
        const float Span = 4.6f;          // units of the world a cell shows

        public static void Pictures()
        {
            string dir = null, only = null;
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-accentOut") dir = args[i + 1];
                if (args[i] == "-accents") only = args[i + 1];
            }
            int code = 0;
            try { Photograph(dir ?? "D:/kage_renders/60-accents", only?.Split(',')); }
            catch (System.Exception e) { Debug.LogException(e); code = 1; }
            if (Application.isBatchMode) EditorApplication.Exit(code);
        }

        /// <summary>One sheet an accent: its frames from left to right, over a night stage and over a bright one, beside a grey figure as tall as Kage.</summary>
        static void Photograph(string dir, string[] only)
        {
            Directory.CreateDirectory(dir);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cam = new GameObject("Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            cam.transform.position = new Vector3(0f, 0f, -10f);
            cam.orthographic = true;
            cam.orthographicSize = Span * .5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            var urp = cam.GetUniversalAdditionalCameraData();
            if (urp != null) urp.renderPostProcessing = false;
            var white = Texture2D.whiteTexture;
            var figure = new GameObject("Figure").AddComponent<SpriteRenderer>();
            figure.sprite = Sprite.Create(white, new Rect(0, 0, white.width, white.height), new Vector2(.5f, .5f), white.width);
            figure.color = new Color(.42f, .42f, .45f);
            figure.transform.position = new Vector3(-1.5f, -.4f, 0f);
            figure.transform.localScale = new Vector3(.5f, 2f, 1f);

            var rt = new RenderTexture(Cell, Cell, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            rt.Create();
            cam.targetTexture = rt;
            var grounds = new[] { new Color(.09f, .1f, .15f), new Color(.72f, .7f, .66f) };
            try
            {
                foreach (var path in Files("*.efkefc"))
                {
                    string name = Path.GetFileNameWithoutExtension(path);
                    if (only != null && !only.Contains(name)) continue;
                    var effect = AssetDatabase.LoadMainAssetAtPath(Path.ChangeExtension(path, ".asset"));
                    var lacks = WeaponAccents.Lacks(effect).ToList();
                    if (lacks.Count > 0) { Debug.LogError($"[WeaponAccents] no picture of {name}: it lacks {string.Join(", ", lacks)}"); continue; }
                    // the first time an effect is drawn its textures may still be on their way
                    using (var warm = new WeaponAccentStill(effect, Vector2.zero)) { warm.Show(3f); cam.Render(); cam.Render(); }
                    var sheet = new Texture2D(Cell * Frames.Length, Cell * grounds.Length, TextureFormat.RGB24, false);
                    var was = RenderTexture.active;
                    for (int g = 0; g < grounds.Length; g++)
                    {
                        cam.backgroundColor = grounds[g];
                        for (int i = 0; i < Frames.Length; i++)
                        {
                            using var still = new WeaponAccentStill(effect, Vector2.zero);
                            still.Show(Frames[i]);
                            cam.Render();
                            RenderTexture.active = rt;
                            sheet.ReadPixels(new Rect(0, 0, Cell, Cell), i * Cell, (grounds.Length - 1 - g) * Cell);
                        }
                    }
                    RenderTexture.active = was;
                    sheet.Apply();
                    string file = Path.Combine(dir, name + ".png").Replace('\\', '/');
                    File.WriteAllBytes(file, sheet.EncodeToPNG());
                    Object.DestroyImmediate(sheet);
                    Debug.Log($"[WeaponAccents] {file}: frames {string.Join(" ", Frames)}, {Span} units wide");
                }
            }
            finally
            {
                WeaponAccentStill.Close();
                cam.targetTexture = null;
                rt.Release();
                Object.DestroyImmediate(rt);
            }
        }
    }
}
