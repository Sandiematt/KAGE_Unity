using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// The owner's review image of the Survivor (SAN-136): at game scale over a plain background, sitting by his burning fire, standing, mid
    /// walk, kicking, and beside his fire once it is out, with Kage beside him for size. Explicit: run it on purpose (writes a PNG to
    /// <c>KAGE_REVIEW_DIR</c>, else the project's Temp folder). It renders in edit mode, never in Play mode.
    /// </summary>
    [Explicit("renders a review image")]
    public class SurvivorReviewRender
    {
        [Test]
        public void Render_the_survivor_review_sheet()
        {
            Assert.IsFalse(Application.isPlaying, "edit mode only");
            var root = new GameObject("SurvivorReview");
            try
            {
                var back = MeshKit.MakeRenderer("Back", root.transform, MeshKit.Quad(30f, 14f, KMath.Hex("#5B5F66")), MeshKit.Alpha, -3000);
                back.transform.position = new Vector3(0f, 2f, 0f);
                var floor = MeshKit.MakeRenderer("Floor", root.transform, MeshKit.Quad(30f, 2f, KMath.Hex("#34363A")), MeshKit.Alpha, -2900);
                floor.transform.position = new Vector3(0f, -1f, 0f);

                // 1: by his burning fire, sitting on the log
                var fire = Campfire.Build(root.transform, -4.4f, 0f, 0.75f);
                var sit = StoryActor.Spawn(root.transform, Survivor.Def(), SurvivorPoses.SitX(fire.SeatX, -1f), 0f, -1f, ActorPose.Sit);
                // 2: standing   3: mid walk   4: the kick
                var stand = StoryActor.Spawn(root.transform, Survivor.Def(), -1.7f, 0f, -1f);
                var walk = StoryActor.Spawn(root.transform, Survivor.Def(), -0.2f, 0f, 1f);
                walk.WalkTo(3f);
                var kick = StoryActor.Spawn(root.transform, Survivor.Def(), 1.5f, 0f, -1f, ActorPose.Kick);
                // 5: Kage for scale, beside the fire once it is out
                var kageRig = new GameObject("Kage").AddComponent<FighterRig>();
                kageRig.transform.SetParent(root.transform, false);
                var kd = CharacterCatalog.Get(KageCharacter.Id);
                kageRig.Build(CharacterCatalog.PartSet(kd.partSet).Build(kd), 900);
                kageRig.transform.position = new Vector3(3.2f, 0f, 0f);
                kageRig.Apply(PoseLib.Ref());
                var outFire = Campfire.Build(root.transform, 4.6f, 0f, -0.7f);
                outFire.SetOut();

                for (int i = 0; i < 50; i++)
                {
                    float dt = 1f / 60f;
                    fire.Tick(dt); sit.Tick(dt); stand.Tick(dt); kick.Tick(dt);
                    if (i < 22) walk.Tick(dt);
                    kageRig.Secondary(dt, Vector2.zero);
                }

                var camGo = new GameObject("ReviewCamera");
                camGo.transform.SetParent(root.transform, false);
                var cam = camGo.AddComponent<Camera>();
                cam.orthographic = true;
                cam.orthographicSize = 1.6f;
                cam.transform.position = new Vector3(0.1f, 0.95f, -10f);
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Color.black;
                const int w = 2400, h = 640;
                cam.aspect = w / (float)h;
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
                string path = Path.Combine(dir, "san136_survivor.png");
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Debug.Log("[SAN-136] wrote " + path);
                cam.targetTexture = null;
                Object.DestroyImmediate(rt);
                Object.DestroyImmediate(tex);
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
