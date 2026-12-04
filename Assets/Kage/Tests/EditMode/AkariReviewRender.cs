using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Kage.Tests
{
    [Explicit("Writes Akari portrait, motion strips and web comparison to KAGE_REVIEW_DIR")]
    public class AkariReviewRender
    {
        [Test]
        public void RenderTheMemoryBlade()
        {
            string dir = Environment.GetEnvironmentVariable("KAGE_REVIEW_DIR") ??
                Path.Combine(Application.dataPath,"../Temp/akari-review");
            Directory.CreateDirectory(dir);
            var root = new GameObject("Akari review");
            var previousMode = Physics2D.simulationMode;
            var previousRT = RenderTexture.active;
            var previousClock = GameFeel.ManualClock;
            var images = new List<Texture2D>();
            try
            {
                var fight = new FightBuilder(root.transform,4242,manualClock:true);
                fight.AddGround();
                var input = new ScriptedInput();
                var akari = fight.Spawn(CharacterCatalog.Get(Akari.Id),1,input);
                var kage = fight.Spawn(CharacterCatalog.Get(KageCharacter.Id),0,new ScriptedInput());
                // Moving the opponent across the camera to trigger facing also brought
                // the tip of Kage's sword into the right edge. Isolate the subject at capture.
                const int subjectLayer = 30;
                foreach (var renderer in akari.rig.Renderers) renderer.gameObject.layer = subjectLayer;
                var context = fight.Build(); context.Begin();
                akari.ResetForRound(4,-1); akari.BeginFight();
                kage.ResetForRound(-7,1); kage.BeginFight();
                var cameraObject = new GameObject("Review camera");
                cameraObject.transform.SetParent(root.transform,false);
                var camera = cameraObject.AddComponent<Camera>();
                camera.cullingMask = 1 << subjectLayer;
                camera.orthographic = true;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color32(70,104,70,255);

                void Step(int frames) { for (int i=0; i<frames; i++) fight.Loop.StepHeadless(); }
                Texture2D Capture(int w,int h,Vector2 centre,float halfHeight)
                {
                    var rt = RenderTexture.GetTemporary(w,h,24);
                    try
                    {
                        camera.targetTexture = rt;
                        camera.aspect = w/(float)h;
                        camera.orthographicSize = halfHeight;
                        camera.transform.position = new Vector3(centre.x,centre.y,-10);
                        camera.Render();
                        RenderTexture.active = rt;
                        var tex = new Texture2D(w,h,TextureFormat.RGB24,false);
                        images.Add(tex);
                        tex.ReadPixels(new Rect(0,0,w,h),0,0);
                        tex.Apply();
                        return tex;
                    }
                    finally
                    {
                        camera.targetTexture = null;
                        RenderTexture.active = previousRT;
                        RenderTexture.ReleaseTemporary(rt);
                    }
                }
                void Save(string name,Texture2D tex) => File.WriteAllBytes(Path.Combine(dir,name+".png"),tex.EncodeToPNG());
                void Strip(string name,int[] offsets,Action<int> before = null)
                {
                    const int w=600,h=440;
                    var sheet = new Texture2D(w*offsets.Length,h,TextureFormat.RGB24,false); images.Add(sheet);
                    int col=0;
                    for (int frame=0; frame<=offsets[^1]; frame++)
                    {
                        before?.Invoke(frame);
                        if (frame==offsets[col])
                        {
                            // Fix the ground line across each strip. Leave headroom as
                            // the trailing scythe returns to its upright carry after a dash.
                            float y = name == "jump" ? 1.95f : name == "dash" ? 1.65f : 1.46f;
                            float halfHeight = name == "jump" ? 2.25f : 1.85f;
                            var tex = Capture(w,h,new Vector2(akari.Pos.x,y),halfHeight);
                            sheet.SetPixels32(col*w,0,w,h,tex.GetPixels32());
                            if (++col==offsets.Length) break;
                        }
                        Step(1);
                    }
                    sheet.Apply(); Save(name,sheet);
                }

                Step(35);
                Strip("idle",new[]{0,12,24,36,48,60});
                var face = akari.rig.Renderers;
                foreach (var r in face) if (r.name=="head")
                    Save("portrait",Capture(1024,1024,(Vector2)r.bounds.center+new Vector2(-.06f,-.18f),.58f));
                // Match the original pixel scale and sole line so stance height can be compared directly.
                var original = new Texture2D(2,2); images.Add(original);
                string reference = Path.Combine(Application.dataPath,"../Tools/akari_art/original/game_reassembled.png");
                Assert.True(original.LoadImage(File.ReadAllBytes(reference)));
                Bounds bounds = default;
                bool first=true;
                foreach (var r in akari.rig.Renderers)
                    if (r.enabled) { if (first) { bounds=r.bounds; first=false; } else bounds.Encapsulate(r.bounds); }
                float metresPerPixel = SvgRigData.Load(AkariPartSet.Resource).fitK
                    * Mathf.Abs(akari.rig.transform.lossyScale.y) / KageModel.RefScale;
                float comparisonHalfHeight = original.height * .5f * metresPerPixel;
                // Sole of the back boot in the reassembled 1198 x 1313 reference.
                float centreY = akari.Pos.y + 1272f * metresPerPixel - comparisonHalfHeight;
                var posed = Capture(original.width, original.height, new Vector2(bounds.center.x, centreY), comparisonHalfHeight);
                var pair = new Texture2D(original.width*2,original.height,TextureFormat.RGB24,false); images.Add(pair);
                pair.SetPixels32(0,0,original.width,original.height,original.GetPixels32());
                pair.SetPixels32(original.width,0,original.width,original.height,posed.GetPixels32());
                pair.Apply(); Save("web-and-unity",pair);

                input.Add(60,fwd:1);
                Step(32); Assert.AreEqual(FState.Run,akari.state);
                Strip("run",new[]{0,4,8,12,18,26});
                Step(35);
                input.Add(12,dy:1);
                bool rose=false, apex=false, landed=false;
                Strip("jump",new[]{0,5,11,17,23,30,37,44},frame=>{
                    rose |= akari.state==FState.Air && akari.rb.linearVelocity.y>1;
                    apex |= rose && akari.state==FState.Air && akari.rb.linearVelocity.y<=1;
                    landed |= apex && akari.Grounded;
                });
                Assert.True(rose && apex && landed,"jump passed rise, apex and landing");
                Step(18); input.Add(1,buttons:"S");
                Step(1); Assert.True(akari.IsAttacking);
                int hit = akari.move.hits[0].from;
                Strip("attack",new[]{0,Math.Max(1,hit-3),hit,hit+2,hit+6,hit+14});
                Step(50);
                input.Add(1,fwd:1,dash:true); Step(1); Assert.AreEqual(FState.Dash,akari.state);
                Strip("dash",new[]{0,3,6,10,14,21});
                Step(18);
                float initial = akari.facing;
                Strip("turn",new[]{0,2,4,7,13,24},frame=>{
                    if (frame==2) kage.ResetForRound(akari.Pos.x-3f*initial,initial);
                });
                Assert.AreEqual(-initial,akari.facing);
            }
            finally
            {
                RenderTexture.active = previousRT;
                foreach (var image in images) Object.DestroyImmediate(image);
                Object.DestroyImmediate(root);
                Physics2D.simulationMode = previousMode;
                GameFeel.ManualClock = previousClock;
            }
        }
    }
}
