using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Kage.Tests
{
    /// <summary>Review the warden at rest, with the weight overhead and with the chain at full reach.</summary>
    [Explicit("writes Kasane's EditMode review renders")]
    public class KasaneReviewRender
    {
        const string DefaultDir = @"C:\Users\sande\AppData\Local\Temp\claude\f8b07b415375f86b\15300ac1-6453-4649-8437-ffb8a937b267\scratchpad\san166\render";

        [Test]
        public void Render_the_warden_and_the_Ledger_Kusari()
        {
            Assert.IsFalse(Application.isPlaying);
            string dir = Environment.GetEnvironmentVariable("KAGE_REVIEW_DIR");
            if (string.IsNullOrWhiteSpace(dir)) dir = DefaultDir;
            Directory.CreateDirectory(dir);
            var sim = Physics2D.simulationMode;
            var previous = RenderTexture.active;
            var root = new GameObject("Kasane review");
            var rt = new RenderTexture(1440, 900, 24) { antiAliasing = 4 };
            var image = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            try
            {
                var builder = new FightBuilder(root.transform, 166, manualClock: true);
                builder.AddGround();
                var input = new ScriptedInput();
                var warden = builder.Spawn(CharacterCatalog.Get(Kasane.Id), 1, input);
                var kage = builder.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, new ScriptedInput());
                var ctx = builder.Build();
                ctx.Begin();
                kage.ResetForRound(6f, -1f);
                warden.ResetForRound(0f, 1f);
                kage.BeginFight();
                warden.BeginFight();

                var cameraObject = new GameObject("Review camera");
                cameraObject.transform.SetParent(root.transform, false);
                var cam = cameraObject.AddComponent<Camera>();
                cam.orthographic = true;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.24f, 0.22f, 0.28f);
                cam.targetTexture = rt;
                cam.aspect = rt.width / (float)rt.height;
                var chain = ChainVisual.LineOf(warden.rig);
                Assert.IsNotNull(chain);

                void Capture(string file, float x, float size)
                {
                    chain.Refresh();
                    cam.orthographicSize = size;
                    cam.transform.position = new Vector3(x, 1.18f, -10f);
                    cam.Render();
                    RenderTexture.active = rt;
                    image.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                    image.Apply();
                    File.WriteAllBytes(Path.Combine(dir, file), image.EncodeToPNG());
                }

                void AdvanceTo(int frame)
                {
                    for (int i = 0; i < 90 && (warden.move?.id != KasaneAbilities.Chain || warden.moveFrame < frame); i++)
                        builder.Loop.StepHeadless();
                    Assert.AreEqual(KasaneAbilities.Chain, warden.move?.id);
                    Assert.GreaterOrEqual(warden.moveFrame, frame);
                }

                for (int i = 0; i < 15; i++) builder.Loop.StepHeadless();
                Capture("kasane_stance.png", 0f, 1.40f);
                input.Add(1, ability: AIInputSource.SlotOf(warden, KasaneAbilities.Chain));
                AdvanceTo(24);
                Capture("kasane_windup.png", 0f, 1.55f);
                AdvanceTo(32);
                Capture("kasane_cast.png", 1.45f, 1.65f);
                Assert.Greater(chain.HeadDistance, 1.5f, "the weight is out in the cast portrait");
            }
            finally
            {
                RenderTexture.active = previous;
                Object.DestroyImmediate(root);
                rt.Release();
                Object.DestroyImmediate(rt);
                Object.DestroyImmediate(image);
                GameFeel.ManualClock = null;
                Physics2D.simulationMode = sim;
            }
        }
    }
}
