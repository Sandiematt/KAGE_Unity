using System.Collections.Generic;
using System.IO;
using Kage.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// The owner's review sheet of the City of Echoes backdrop and its road props (SAN-156): built at road scale with the Act II street prop
    /// layout (standard, alternate and unfinished echo houses, lantern posts, fixed-text hanging signs, and the bridge shrine) framed through
    /// the camera rig at three points (wide, game scale with Kage and a Hollow Shade, and wide on the unfinished ward), stacked into one PNG.
    /// Writes <c>san156_city_of_echoes.png</c> to <c>KAGE_REVIEW_DIR</c>, else the project's Temp folder. Explicit; edit mode only.
    /// </summary>
    [Explicit("renders review images")]
    public class CityOfEchoesReviewRender
    {
        [Test]
        public void Render_the_city_of_echoes_sheet()
        {
            Assert.IsFalse(Application.isPlaying, "edit mode only");
            const int w = 1600, h = 900;
            var shots = new (float x, float size, float kage, float foe)[]
            {
                // Shot 1 (wide): The Repeating Street — standard echo house, fixed sign, lantern post, gabled alt echo house.
                (7.8f, 4.2f, float.NaN, float.NaN),
                // Shot 2 (game scale): The Two-Ended Bridge — Kage and a Hollow Shade before the bridge sign, shrine, lantern post and house.
                (20.0f, 2.3f, 18.9f, 20.6f),
                // Shot 3 (wide): The Unfinished Ward — unfinished echo house, gabled unfinished echo house, ward sign, lantern post.
                (34.5f, 4.2f, float.NaN, float.NaN),
            };

            // Prop layout patterned after the Act II stretches in JS 10-data.js (px / 115 m), showing every prop kind and variant.
            var props = new List<CityOfEchoesProp>
            {
                // Stretch 1 stretch ("The Repeating Street")
                CityOfEchoesProp.House(3.2f),
                CityOfEchoesProp.Sign(5.6f, "TACHIBANA TEA HOUSE"),
                CityOfEchoesProp.LanternPost(9.3f),
                CityOfEchoesProp.House(12.2f, alt: true),
                CityOfEchoesProp.LanternPost(14.8f),

                // Stretch 3 stretch ("The Two-Ended Bridge")
                CityOfEchoesProp.House(17.5f, alt: true),
                CityOfEchoesProp.Sign(19.6f, "HASHI BRIDGE \u2192 HOSHIMURA"),
                CityOfEchoesProp.BridgeShrine(22.1f),
                CityOfEchoesProp.LanternPost(23.5f),
                CityOfEchoesProp.House(26.4f),

                // Stretch 4 stretch ("The Unfinished Ward")
                CityOfEchoesProp.House(30.4f, unfinished: true),
                CityOfEchoesProp.LanternPost(33.1f),
                CityOfEchoesProp.House(36.0f, alt: true, unfinished: true),
                CityOfEchoesProp.Sign(38.9f, "WARD 9 \u00b7 RESIDENTS ONLY"),
                CityOfEchoesProp.LanternPost(41.8f),
            };

            var sheetTex = new Texture2D(w, h * shots.Length, TextureFormat.RGB24, false);
            var root = new GameObject("CityOfEchoesReview");
            try
            {
                var camGo = new GameObject("Cam");
                camGo.transform.SetParent(root.transform, false);
                var camera = camGo.AddComponent<Camera>();
                camera.orthographic = true;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Color.magenta;
                camera.aspect = w / (float)h;
                var rig = camGo.AddComponent<CameraRig>();
                rig.cam = camera;

                CityOfEchoesBackdrop.Build(root.transform, rig, 0f, 46f, props);

                // Step ambient motion so flecks, swinging lanterns, ghost outlines, memory tiles and shrine light are live.
                foreach (var fx in root.GetComponentsInChildren<WeatherFx>())
                    for (int i = 0; i < 120; i++) fx.Tick(1f / 60f);
                foreach (var m in root.GetComponentsInChildren<SceneryMotion>())
                    for (int i = 0; i < 30; i++) m.Tick(1f / 60f);
                foreach (var p in root.GetComponentsInChildren<EchoPulseFx>())
                    for (int i = 0; i < 20; i++) p.Tick(1f / 60f);

                FighterRig kage = null, foe = null;
                var rt = new RenderTexture(w, h, 24) { antiAliasing = 4 };
                camera.targetTexture = rt;
                for (int s = 0; s < shots.Length; s++)
                {
                    var (x, size, kx, fx) = shots[s];
                    if (kage != null) Object.DestroyImmediate(kage.gameObject);
                    if (foe != null) Object.DestroyImmediate(foe.gameObject);
                    kage = foe = null;

                    if (!float.IsNaN(fx))
                    {
                        foe = new GameObject("Foe").AddComponent<FighterRig>();
                        foe.transform.SetParent(root.transform, false);
                        var fd = CharacterCatalog.Get(HollowShade.Id);
                        foe.Build(CharacterCatalog.PartSet(fd.partSet).Build(fd), FightBuilder.FoeSortOrder);
                        foe.transform.position = new Vector3(fx, 0f, 0f);
                        foe.facing = -1f;
                        foe.Apply(PoseLib.Stance());
                        foe.Secondary(1f / 60f, Vector2.zero);
                    }
                    if (!float.IsNaN(kx))
                    {
                        kage = new GameObject("Kage").AddComponent<FighterRig>();
                        kage.transform.SetParent(root.transform, false);
                        var kd = CharacterCatalog.Get(KageCharacter.Id);
                        kage.Build(CharacterCatalog.PartSet(kd.partSet).Build(kd), FightBuilder.PlayerSortOrder);
                        kage.transform.position = new Vector3(kx, 0f, 0f);
                        kage.Apply(PoseLib.Stance());
                        kage.Secondary(1f / 60f, Vector2.zero);
                    }

                    rig.useOverride = true;
                    rig.overrideCenter = new Vector2(x, 1.4f + (size - 2.3f) * 0.55f);
                    rig.overrideSize = size;
                    rig.Snap();
                    camera.Render();
                    RenderTexture.active = rt;
                    var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                    tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                    tex.Apply();
                    RenderTexture.active = null;
                    sheetTex.SetPixels(0, h * (shots.Length - 1 - s), w, h, tex.GetPixels());
                    Object.DestroyImmediate(tex);
                }

                camera.targetTexture = null;
                rt.Release();
                Object.DestroyImmediate(rt);
                sheetTex.Apply();

                string dir = System.Environment.GetEnvironmentVariable("KAGE_REVIEW_DIR");
                if (string.IsNullOrEmpty(dir)) dir = Path.Combine(Application.dataPath, "..", "Temp");
                Directory.CreateDirectory(dir);
                File.WriteAllBytes(Path.Combine(dir, "san156_city_of_echoes.png"), sheetTex.EncodeToPNG());
            }
            finally
            {
                Object.DestroyImmediate(sheetTex);
                Object.DestroyImmediate(root);
                GameFeel.ManualClock = null;
            }
        }
    }
}
