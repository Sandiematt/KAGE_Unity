using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Kage.Tests
{
    /// <summary>Explicit EditMode portrait of Tsugumi and her paired Courier Kunai at game scale (SAN-163).</summary>
    [Explicit("writes the courier review PNG")]
    public class TsugumiReviewRender
    {
        sealed class StandStill : IInputSource
        {
            public void Sample() { }
            public FrameInput Poll(Fighter self) => default;
        }

        [Test]
        public void Render_Tsugumi_and_the_Courier_Kunai()
        {
            Assert.IsFalse(Application.isPlaying);
            string dir = Environment.GetEnvironmentVariable("KAGE_REVIEW_DIR");
            if (string.IsNullOrEmpty(dir)) dir = Path.Combine(Application.dataPath, "..", "Temp", "san163");
            Directory.CreateDirectory(dir);

            const int Width = 1000, Height = 800;
            var root = new GameObject("Tsugumi review");
            var previous = RenderTexture.active;
            var simMode = Physics2D.simulationMode;
            RenderTexture rt = null;
            Texture2D tex = null;
            try
            {
                var b = new FightBuilder(root.transform, 163, manualClock: true);
                b.AddGround();
                var tsugumi = b.Spawn(CharacterCatalog.Get(Tsugumi.Id), 1, new StandStill());
                b.Build().Begin();
                tsugumi.ResetForRound(0f, -1f);
                tsugumi.BeginFight();
                for (int i = 0; i < 18; i++) b.Loop.StepHeadless();

                var cameraObject = new GameObject("Review camera");
                cameraObject.transform.SetParent(root.transform, false);
                cameraObject.transform.position = new Vector3(-0.10f, 1.04f, -10f);
                var camera = cameraObject.AddComponent<Camera>();
                camera.orthographic = true;
                camera.orthographicSize = 1.18f;
                camera.aspect = Width / (float)Height;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.40f, 0.38f, 0.44f);

                rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
                camera.targetTexture = rt;
                camera.Render();
                RenderTexture.active = rt;
                tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0f, 0f, Width, Height), 0, 0);
                tex.Apply();
                string path = Path.Combine(dir, "tsugumi.png");
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Debug.Log("[Tsugumi review] wrote " + path);
            }
            finally
            {
                RenderTexture.active = previous;
                Object.DestroyImmediate(root);
                if (tex != null) Object.DestroyImmediate(tex);
                if (rt != null) Object.DestroyImmediate(rt);
                GameFeel.ManualClock = null;
                Physics2D.simulationMode = simMode;
            }
        }
    }
}
