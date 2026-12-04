using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Kage.Tests
{
    /// <summary>Explicit EditMode portraits of Tsugumi at game scale (SAN-163): standing with her paired Courier Kunai, and mid-fan.</summary>
    [Explicit("writes the courier review PNG")]
    public class TsugumiReviewRender
    {
        sealed class StandStill : IInputSource
        {
            public void Sample() { }
            public FrameInput Poll(Fighter self) => default;
        }

        /// <summary>Presses one ability slot until its move starts, then stands.</summary>
        sealed class PressOnce : IInputSource
        {
            public string ability;
            bool _done;
            public void Sample() { }
            public FrameInput Poll(Fighter self)
            {
                _done |= self.IsAttacking;
                return _done ? default : new FrameInput { ability = AIInputSource.SlotOf(self, ability) };
            }
        }

        [Test]
        public void Render_Tsugumi_and_the_Courier_Kunai() =>
            Render("tsugumi.png", new StandStill(), 18, new Vector3(-0.10f, 1.04f, -10f), 1.18f);

        /// <summary>The fan mid-throw: the high knife in flight and the middle one leaving her hand, both blades in frame.</summary>
        [Test]
        public void Render_Courier_Fan_in_flight() =>
            Render("tsugumi_fan.png", new PressOnce { ability = TsugumiAbilities.FanId }, 32, new Vector3(-1.0f, 1.1f, -10f), 1.5f);

        static void Render(string file, IInputSource input, int frames, Vector3 cameraAt, float size)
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
                // Kage stands off camera so she has a target to throw at
                var kage = b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, new StandStill());
                var tsugumi = b.Spawn(CharacterCatalog.Get(Tsugumi.Id), 1, input);
                b.Build().Begin();
                kage.ResetForRound(-6.5f, 1f);
                kage.BeginFight();
                tsugumi.ResetForRound(0f, -1f);
                tsugumi.BeginFight();
                for (int i = 0; i < frames; i++) b.Loop.StepHeadless();

                var cameraObject = new GameObject("Review camera");
                cameraObject.transform.SetParent(root.transform, false);
                cameraObject.transform.position = cameraAt;
                var camera = cameraObject.AddComponent<Camera>();
                camera.orthographic = true;
                camera.orthographicSize = size;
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
                string path = Path.Combine(dir, file);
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
