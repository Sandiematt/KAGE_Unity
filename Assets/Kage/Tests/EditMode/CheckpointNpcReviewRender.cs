using System.Collections.Generic;
using System.IO;
using Kage.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// The owner's review image of Act I's roadside survivors (the optional checkpoint NPCs): each one staged as its road stages it (pose, wounds
    /// and the ground beneath), at game scale over a plain background, with Kage at the end for size. Explicit: run it on purpose (writes a PNG
    /// to <c>KAGE_REVIEW_DIR</c>, else the project's Temp folder). It renders in edit mode, never in Play mode.
    /// </summary>
    [Explicit("renders a review image")]
    public class CheckpointNpcReviewRender
    {
        [Test]
        public void Render_the_checkpoint_npc_review_sheet()
        {
            Assert.IsFalse(Application.isPlaying, "edit mode only");
            StoryScripts.Reload();
            var root = new GameObject("CheckpointNpcReview");
            try
            {
                var back = MeshKit.MakeRenderer("Back", root.transform, MeshKit.Quad(40f, 14f, KMath.Hex("#5B5F66")), MeshKit.Alpha, -3000);
                back.transform.position = new Vector3(0f, 2f, 0f);
                var floor = MeshKit.MakeRenderer("Floor", root.transform, MeshKit.Quad(40f, 2f, KMath.Hex("#34363A")), MeshKit.Alpha, -2900);
                floor.transform.position = new Vector3(0f, -1f, 0f);

                var actors = new List<StoryActor>();
                const float gap = 2.9f;
                const float firstX = -9.4f;
                float x = firstX;
                foreach (var stageId in new[] { "act1.stretch1", "act1.stretch2", "act1.stretch3", "act1.stretch4" })
                {
                    foreach (var sc in StoryScripts.Main.OptionalScenes(stageId))
                    {
                        var at = new GameObject(sc.npc);
                        at.transform.SetParent(root.transform, false);
                        var one = new StoryScript { scenes = new[] { sc } };
                        actors.AddRange(CheckpointNpcStaging.SetUp(stageId, one, at.transform, null));
                        at.transform.position = new Vector3(x - (float)sc.at, 0f, 0f);      // staged at its road position: shift it to the sheet slot
                        x += gap;
                    }
                }
                var kageRig = new GameObject("Kage").AddComponent<FighterRig>();
                kageRig.transform.SetParent(root.transform, false);
                var kd = CharacterCatalog.Get(KageCharacter.Id);
                kageRig.Build(CharacterCatalog.PartSet(kd.partSet).Build(kd), 900);
                kageRig.transform.position = new Vector3(x, 0f, 0f);
                kageRig.Apply(PoseLib.Ref());

                for (int i = 0; i < 50; i++)
                {
                    float dt = 1f / 60f;
                    foreach (var a in actors) a.Tick(dt);
                    kageRig.Secondary(dt, Vector2.zero);
                }

                var camGo = new GameObject("ReviewCamera");
                camGo.transform.SetParent(root.transform, false);
                var cam = camGo.AddComponent<Camera>();
                cam.orthographic = true;
                const int w = 3600, h = 520;
                cam.aspect = w / (float)h;
                cam.orthographicSize = ((x - firstX) * 0.5f + 1.65f) / cam.aspect;
                cam.transform.position = new Vector3((firstX + x) * 0.5f, 0.95f, -10f);
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Color.black;
                var rt = new RenderTexture(w, h, 24);
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                tex.Apply();
                RenderTexture.active = null;
                string dir = System.Environment.GetEnvironmentVariable("KAGE_REVIEW_DIR");
                if (string.IsNullOrEmpty(dir)) dir = Path.Combine(Application.dataPath, "..", "Temp");
                Directory.CreateDirectory(dir);
                string path = Path.Combine(dir, "checkpoint_npcs.png");
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Debug.Log("[checkpoint npcs] wrote " + path);
                cam.targetTexture = null;
                Object.DestroyImmediate(rt);
                Object.DestroyImmediate(tex);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
    }
}
