using System.IO;
using Kage.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// The owner's review sheets of the location backgrounds (SAN-138 on): a stage's road built as the game builds it, framed through the camera
    /// rig (so parallax is live) at a few points, wide and at game scale with Kage standing on the road, and stacked into one PNG. Explicit: run
    /// it on purpose (writes to <c>KAGE_REVIEW_DIR</c>, else the project's Temp folder). Edit mode only.
    /// </summary>
    [Explicit("renders review images")]
    public class BackdropReviewRender
    {
        /// <summary>(stage, file name, foe standing beside Kage, shots as (camera x, orthographic size, Kage x or NaN)). A boss stage is its arena.</summary>
        static readonly (string stage, string file, string foe, (float x, float size, float kage)[] shots)[] Sheets =
        {
            ("prologue.1", "san138_hoshimura.png", null, new[] { (6.5f, 4.2f, float.NaN), (13f, 2.3f, 12.4f), (26f, 4.2f, float.NaN) }),
            ("act1.stretch1", "san144_outer_districts.png", OrderFootman.Id, new[] { (4f, 4.2f, float.NaN), (14f, 2.3f, 13.4f), (28f, 4.2f, float.NaN) }),
            ("act1.sub1", "san144_kuroe_arena.png", null, new[] { (0f, 4.2f, float.NaN), (-1.5f, 2.3f, -0.6f) }),
            ("act1.stretch2", "san145_checkpoint_row.png", OrderChainthrower.Id, new[] { (5f, 4.2f, float.NaN), (16f, 2.3f, 15.4f), (32f, 4.2f, float.NaN) }),
            ("act1.sub2", "san145_garan_arena.png", null, new[] { (0f, 4.2f, float.NaN), (1.5f, 2.3f, 0.8f) }),
            ("act1.stretch3", "san146_archive_outskirts.png", OrderShieldbearer.Id, new[] { (6f, 4.2f, float.NaN), (18f, 2.3f, 17.4f), (34f, 4.2f, float.NaN) }),
            ("act1.sub3", "san146_hisame_arena.png", null, new[] { (0f, 4.2f, float.NaN), (0.5f, 2.3f, -0.2f) }),
            ("act1.stretch4", "san147_military_archive.png", OrderIronclad.Id, new[] { (12f, 4.2f, float.NaN), (40.4f, 2.3f, 39.2f), (44f, 4.2f, float.NaN) }),
            ("act1.sub4", "san147_shiden_arena.png", null, new[] { (0f, 4.2f, float.NaN), (2.6f, 2.3f, 1.8f) }),
            ("act1.boss", "san148_gate_bridge.png", Raikon.Id, new[] { (0f, 4.2f, float.NaN), (3.6f, 2.3f, 2.6f), (4.2f, 4.2f, float.NaN) }),
        };

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        [TestCase(6)]
        [TestCase(7)]
        [TestCase(8)]
        [TestCase(9)]
        public void Render_a_location_sheet(int sheet)
        {
            Assert.IsFalse(Application.isPlaying, "edit mode only");
            var (stage, file, foeId, shots) = Sheets[sheet];
            const int w = 1600, h = 900;
            var sheetTex = new Texture2D(w, h * shots.Length, TextureFormat.RGB24, false);
            var root = new GameObject("BackdropReview");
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
                if (GameRules.Stage(stage).Kind == "stretch") StretchRoad.Build(root.transform, StretchData.FromId(stage), new StageBounds(), rig);
                else BossArena.TryBuildForStage(root.transform, rig, stage);
                var weather = root.GetComponentsInChildren<WeatherFx>();
                foreach (var fx in weather) for (int i = 0; i < 120; i++) fx.Tick(1f / 60f);
                var flashFx = root.GetComponentsInChildren<FlashFx>();
                var splashes = root.GetComponentsInChildren<RainSplashFx>();
                foreach (var sp in splashes) for (int i = 0; i < 60; i++) sp.Tick(1f / 60f);
                var thunder = root.GetComponentsInChildren<ThunderFx>();

                FighterRig kage = null, foe = null;
                var rt = new RenderTexture(w, h, 24);
                camera.targetTexture = rt;
                for (int s = 0; s < shots.Length; s++)
                {
                    var (x, size, kx) = shots[s];
                    if (kage != null) Object.DestroyImmediate(kage.gameObject);
                    if (foe != null) Object.DestroyImmediate(foe.gameObject);
                    kage = foe = null;
                    if (!float.IsNaN(kx) && foeId != null)
                    {
                        foe = new GameObject("Foe").AddComponent<FighterRig>();
                        foe.transform.SetParent(root.transform, false);
                        var fd = CharacterCatalog.Get(foeId);
                        foe.Build(CharacterCatalog.PartSet(fd.partSet).Build(fd), FightBuilder.FoeSortOrder);
                        foe.transform.position = new Vector3(kx + 1.6f, 0f, 0f);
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
                    // a flash at its peak in the middle shot, the sky quiet in the others; the last shot of a stage with gates opens them
                    foreach (var ff in flashFx)
                    {
                        if (s == 1) { ff.Trigger(1f); ff.Tick(0.05f); }
                        else for (int i = 0; i < 120 && ff.Level > 0.05f; i++) ff.Tick(1f / 60f);
                    }
                    // a stage with its own storm shows a bolt in every shot, somewhere new each time, the deck catching it
                    foreach (var th in thunder)
                    {
                        th.Strike(true, s == 0 ? 0.25f : s == 1 ? 0.82f : 0.3f, 1f);
                        th.Tick(0.02f);
                        foreach (var ff in flashFx) ff.Tick(0.02f);
                    }
                    foreach (var prop in root.GetComponentsInChildren<StageProp>(true)) prop.SetState(s == shots.Length - 1 ? "open" : "closed", true);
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
                Object.DestroyImmediate(rt);
                sheetTex.Apply();
                string dir = System.Environment.GetEnvironmentVariable("KAGE_REVIEW_DIR");
                if (string.IsNullOrEmpty(dir)) dir = Path.Combine(Application.dataPath, "..", "Temp");
                Directory.CreateDirectory(dir);
                File.WriteAllBytes(Path.Combine(dir, file), sheetTex.EncodeToPNG());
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
