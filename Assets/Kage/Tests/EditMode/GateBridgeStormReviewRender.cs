using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// The owner's review of the Gate Bridge storm in motion (SAN-148 rework): Raikon's arena built as the game builds it, Kage and Raikon facing off,
    /// two seconds of frames at 30 fps with the rain, the splashes and the storm stepped on their own clocks: a forked bolt early on, its flicker
    /// and return stroke, then sheet lightning in the clouds. Writes <c>san148_storm/frame_NN.png</c> into <c>KAGE_REVIEW_DIR</c> (else the
    /// project's Temp folder), to be put together into a GIF. Explicit; edit mode only.
    /// </summary>
    [Explicit("renders review images")]
    public class GateBridgeStormReviewRender
    {
        [Test]
        public void Render_the_storm_frames()
        {
            Assert.IsFalse(Application.isPlaying, "edit mode only");
            const int w = 960, h = 540, frames = 60;
            const float dt = 1f / 30f;
            string dir = System.Environment.GetEnvironmentVariable("KAGE_REVIEW_DIR");
            if (string.IsNullOrEmpty(dir)) dir = Path.Combine(Application.dataPath, "..", "Temp");
            dir = Path.Combine(dir, "san148_storm");
            Directory.CreateDirectory(dir);
            var root = new GameObject("StormReview");
            var rt = new RenderTexture(w, h, 24) { antiAliasing = 4 };
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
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
                Assert.IsTrue(BossArena.TryBuildForStage(root.transform, rig, "act1.boss"));

                FighterRig Stand(string id, float x, float facing, int order)
                {
                    var r = new GameObject(id).AddComponent<FighterRig>();
                    r.transform.SetParent(root.transform, false);
                    var d = CharacterCatalog.Get(id);
                    r.Build(CharacterCatalog.PartSet(d.partSet).Build(d), order);
                    r.transform.position = new Vector3(x, 0f, 0f);
                    r.facing = facing;
                    r.Apply(PoseLib.Stance());
                    r.Secondary(1f / 60f, Vector2.zero);
                    return r;
                }
                Stand(KageCharacter.Id, -0.4f, 1f, FightBuilder.PlayerSortOrder);
                Stand(Raikon.Id, 1.6f, -1f, FightBuilder.FoeSortOrder);

                var weather = root.GetComponentsInChildren<WeatherFx>();
                var splashes = root.GetComponentsInChildren<RainSplashFx>();
                var flashes = root.GetComponentsInChildren<FlashFx>();
                var thunder = root.GetComponentInChildren<ThunderFx>();
                foreach (var fx in weather) for (int i = 0; i < 60; i++) fx.Tick(1f / 60f);
                foreach (var sp in splashes) for (int i = 0; i < 60; i++) sp.Tick(1f / 60f);

                rig.useOverride = true;
                rig.overrideCenter = new Vector2(0.6f, 1.55f);
                rig.overrideSize = 2.6f;
                rig.Snap();
                camera.targetTexture = rt;
                for (int f = 0; f < frames; f++)
                {
                    if (f == 6) thunder.Strike(true, 0.2f, 1f);
                    if (f == 40) thunder.Strike(false, 0.8f, 0.75f);
                    foreach (var fx in weather) fx.Tick(dt);
                    foreach (var sp in splashes) sp.Tick(dt);
                    foreach (var ff in flashes) ff.Tick(dt);
                    thunder.Tick(dt);
                    camera.Render();
                    RenderTexture.active = rt;
                    tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                    tex.Apply();
                    RenderTexture.active = null;
                    File.WriteAllBytes(Path.Combine(dir, $"frame_{f:00}.png"), tex.EncodeToPNG());
                }
                camera.targetTexture = null;
            }
            finally
            {
                Object.DestroyImmediate(tex);
                rt.Release();
                Object.DestroyImmediate(rt);
                Object.DestroyImmediate(root);
            }
        }
    }
}
