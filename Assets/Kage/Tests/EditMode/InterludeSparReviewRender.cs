using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// The owner's review sheet of the Interlude spar (SAN-158): the training yard built as the spar's arena builds it, with young Kage and
    /// Young Rem spawned as the fight spawns them (part sets, build scale and the bokken), wide, then close in stance, then close mid-cut.
    /// The last shot also carries an approximation of the memory tint (<see cref="StageWorld.MemoryTint"/>: saturation -55, the warm colour
    /// filter, -0.1 exposure), done on the CPU because this render has no post-processing. Explicit: run it on purpose (writes
    /// <c>san158_interlude_spar.png</c> to <c>KAGE_REVIEW_DIR</c>, else the project's Temp folder). Edit mode only.
    /// </summary>
    [Explicit("renders a review image")]
    public class InterludeSparReviewRender
    {
        const int W = 1600, H = 900;

        [Test]
        public void Render_the_interlude_spar_sheet()
        {
            Assert.IsFalse(Application.isPlaying, "edit mode only");
            var root = new GameObject("InterludeSparReview");
            var simMode = Physics2D.simulationMode;
            var shots = new (float x, float y, float size, bool cut, bool tint)[]
            {
                (0f, 2.2f, 4.2f, false, false),
                (0f, 0.95f, 1.25f, false, false),
                (0f, 0.95f, 1.25f, true, true),
            };
            var sheet = new Texture2D(W, H * shots.Length, TextureFormat.RGB24, false);
            RenderTexture rt = null;
            try
            {
                var camGo = new GameObject("Cam");
                camGo.transform.SetParent(root.transform, false);
                var camera = camGo.AddComponent<Camera>();
                camera.orthographic = true;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Color.magenta;
                camera.aspect = W / (float)H;
                var rig = camGo.AddComponent<CameraRig>();
                rig.cam = camera;
                Assert.IsTrue(BossArena.TryBuildForStage(root.transform, rig, "interlude.spar"), "the spar has an arena");
                foreach (var fx in root.GetComponentsInChildren<WeatherFx>()) for (int i = 0; i < 120; i++) fx.Tick(1f / 60f);

                var b = new FightBuilder(root.transform, 158, manualClock: true);
                var kageIn = new ScriptedInput();
                var remIn = new ScriptedInput();
                var kage = b.Spawn(YoungKage.Def(), 0, kageIn);
                var rem = b.Spawn(CharacterCatalog.Get(YoungRem.Id), 1, remIn);
                var ctx = b.Build();
                ctx.Begin();
                kage.ResetForRound(-0.75f, 1f); kage.BeginFight();
                rem.ResetForRound(0.75f, -1f); rem.BeginFight();
                for (int i = 0; i < 30; i++) b.Loop.StepHeadless();

                rt = new RenderTexture(W, H, 24);
                camera.targetTexture = rt;
                for (int s = 0; s < shots.Length; s++)
                {
                    var (x, y, size, cut, tint) = shots[s];
                    if (cut)
                    {
                        // a bokken cut each (the Weapon button), from out of reach so neither lands; Rem's faster rate puts him further on
                        kage.ResetForRound(-1.3f, 1f); kage.BeginFight();
                        rem.ResetForRound(1.3f, -1f); rem.BeginFight();
                        for (int i = 0; i < 20; i++) b.Loop.StepHeadless();
                        kageIn.Add(4, buttons: "S");
                        remIn.Add(4, buttons: "S");
                        for (int i = 0; i < 10; i++) b.Loop.StepHeadless();
                    }
                    rig.useOverride = true;
                    rig.overrideCenter = new Vector2(x, y);
                    rig.overrideSize = size;
                    rig.Snap();
                    camera.Render();
                    RenderTexture.active = rt;
                    var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
                    tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
                    tex.Apply();
                    RenderTexture.active = null;
                    var px = tex.GetPixels();
                    if (tint) for (int i = 0; i < px.Length; i++) px[i] = Memory(px[i]);
                    sheet.SetPixels(0, H * (shots.Length - 1 - s), W, H, px);
                    Object.DestroyImmediate(tex);
                }
                camera.targetTexture = null;
                sheet.Apply();
                string dir = System.Environment.GetEnvironmentVariable("KAGE_REVIEW_DIR");
                if (string.IsNullOrEmpty(dir)) dir = Path.Combine(Application.dataPath, "..", "Temp");
                Directory.CreateDirectory(dir);
                string path = Path.Combine(dir, "san158_interlude_spar.png");
                File.WriteAllBytes(path, sheet.EncodeToPNG());
                Debug.Log("[interlude spar] wrote " + path);
            }
            finally
            {
                if (rt != null) Object.DestroyImmediate(rt);
                Object.DestroyImmediate(sheet);
                Object.DestroyImmediate(root);
                GameFeel.ManualClock = null;
                Physics2D.simulationMode = simMode;
            }
        }

        /// <summary>The memory tint, roughly: 55% of the colour drained toward its luminance, the warm filter, a tenth of a stop darker.</summary>
        static Color Memory(Color c)
        {
            float l = c.r * 0.2126f + c.g * 0.7152f + c.b * 0.0722f;
            var d = Color.Lerp(c, new Color(l, l, l), 0.55f);
            float e = Mathf.Pow(2f, -0.1f);
            return new Color(d.r * e, d.g * 0.9f * e, d.b * 0.76f * e);
        }
    }
}
