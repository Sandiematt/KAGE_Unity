using System.IO;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Kage.Tests
{
    /// <summary>Explicit EditMode portrait of Sayo and her Quiet Kodachi at game scale (SAN-164).</summary>
    [Explicit("writes the kodachi review PNG")]
    public class SayoReviewRender
    {
        sealed class StandStill : IInputSource
        {
            public void Sample() { }
            public FrameInput Poll(Fighter self) => default;
        }

        [Test]
        public void Render_Sayo_and_the_Quiet_Kodachi()
        {
            Assert.IsFalse(Application.isPlaying);
            const string dir = @"C:/Users/sande/AppData/Local/Temp/claude/f8b07b415375f86b/15300ac1-6453-4649-8437-ffb8a937b267/scratchpad/san164/render";
            Directory.CreateDirectory(dir);

            const int Width = 1000, Height = 800;
            var root = new GameObject("Sayo review");
            var previous = RenderTexture.active;
            var simMode = Physics2D.simulationMode;
            RenderTexture rt = null;
            Texture2D tex = null;
            try
            {
                var b = new FightBuilder(root.transform, 164, manualClock: true);
                b.AddGround();
                var sayo = b.Spawn(CharacterCatalog.Get(Sayo.Id), 1, new StandStill());
                b.Build().Begin();
                sayo.ResetForRound(0f, -1f);
                sayo.BeginFight();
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
                string path = Path.Combine(dir, "sayo.png");
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Debug.Log("[Sayo review] wrote " + path);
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
