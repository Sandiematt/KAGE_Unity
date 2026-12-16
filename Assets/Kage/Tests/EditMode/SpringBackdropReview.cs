using System.IO;
using Kage.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    [Explicit("Renders Act II's four roads and four courts at gameplay zoom. Requires a graphics device.")]
    public class SpringBackdropReview
    {
        [Test]
        public void Render()
        {
            string dir = Path.Combine(Application.dataPath, "../Screenshots/act2-spring");
            Directory.CreateDirectory(dir);
            const int w = 1280, h = 720;
            var sheet = new Texture2D(w, h*2, TextureFormat.RGB24, false);
            var rt = new RenderTexture(w, h, 24) { antiAliasing = 4 };
            var shot = new Texture2D(w,h,TextureFormat.RGB24,true);
            var prev = RenderTexture.active;
            var simulation = Physics2D.simulationMode;
            float step = Time.fixedDeltaTime;
            try
            {
                rt.Create();
                for (int i=0; i<8; i++)
                {
                    bool road = i%2==0;
                    string id = (road ? "act2.stretch" : "act2.sub") + (1+i/2);
                    var root = new GameObject(id);
                    try
                    {
                        var rig = root.AddComponent<CameraRig>();
                        var cam = rig.cam = root.AddComponent<Camera>();
                        cam.orthographic = true;
                        cam.targetTexture = rt;
                        cam.aspect = w/(float)h;
                        var world = new GameObject("Stage").transform;
                        // Separate the camera from its parallax groups.
                        try
                        {
                            var fight = new FightBuilder(world, 9, manualClock:false);
                            float x = 0;
                            if (road)
                            {
                                var data = StretchData.FromStage(id);
                                StretchRoad.Build(world,data,fight.Context.Bounds,rig);
                                x = (float)data.Encounters[0].X;
                            }
                            else Assert.IsTrue(BossArena.TryBuildForStage(world,rig,id));
                            var player = fight.Spawn(KageCharacter.Def(),0,x-1.25f,1,HeldInput.Instance);
                            var foe = fight.Spawn(CharacterCatalog.Get(GameRules.Stage(id).Enemy),1,x+1.25f,-1,HeldInput.Instance);
                            fight.Build();
                            for (int frame=0; frame<15; frame++)
                            {
                                player.PoseOutput(1,1f/60,frame/60f);
                                foe.PoseOutput(1,1f/60,frame/60f);
                            }
                            rig.useOverride = true;
                            rig.overrideSize = 2.25f;
                            rig.overrideCenter = new Vector2(x,1.44f);
                            rig.Snap();
                            cam.Render();
                            RenderTexture.active = rt;
                            shot.ReadPixels(new Rect(0,0,w,h),0,0);
                            shot.Apply();
                            File.WriteAllBytes(Path.Combine(dir,id+".png"),shot.EncodeToPNG());
                            sheet.SetPixels(road ? 0 : w/2,(3-i/2)*h/2,w/2,h/2,shot.GetPixels(1));
                        }
                        finally { Object.DestroyImmediate(world.gameObject); }
                    }
                    finally { Object.DestroyImmediate(root); }
                }
                sheet.Apply();
                File.WriteAllBytes(Path.Combine(dir,"overview.png"),sheet.EncodeToPNG());
            }
            finally
            {
                Physics2D.simulationMode = simulation;
                Time.fixedDeltaTime = step;
                RenderTexture.active = prev;
                rt.Release();
                Object.DestroyImmediate(rt);
                Object.DestroyImmediate(shot);
                Object.DestroyImmediate(sheet);
            }
        }
    }
}
