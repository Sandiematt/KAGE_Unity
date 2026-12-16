using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Kage.Tests
{
    [Explicit("Capture the ambient fall and the start of Petal Rain in the same court with graphics enabled.")]
    public class AkariCourtReview
    {
        [UnityTest]
        public IEnumerator Render()
        {
            string dir = Path.Combine(Application.dataPath, "../Logs/akari-court");
            Directory.CreateDirectory(dir);
            const int w = 1280, h = 720;
            float step = Time.captureDeltaTime;
            var previous = RenderTexture.active;
            var rt = new RenderTexture(w,h,24) { antiAliasing = 4 };
            var shot = new Texture2D(w,h,TextureFormat.RGB24,false);
            var world = new GameObject("AkariCourtReview");
            try
            {
                Time.captureDeltaTime = 1f/60;
                rt.Create();
                var rig = new GameObject("Review").AddComponent<CameraRig>();
                rig.transform.SetParent(world.transform);
                var cam = rig.cam = rig.gameObject.AddComponent<Camera>();
                cam.orthographic = true;
                cam.enabled = false;
                cam.targetTexture = rt;
                cam.aspect = w/(float)h;
                world.AddComponent<Vfx>();
                Assert.IsTrue(BossArena.TryBuild(world.transform,rig,Akari.Id));
                using var fight = new HeadlessFight(2718,Foe.Scripted,-1.68f,1.42f,foeDef:CharacterCatalog.Get(Akari.Id));
                fight.Ctx.SimulateVisuals = true;
                fight.RoninInput.Add(1200);
                AkariAura.Attach(fight.Ronin,0);
                rig.Snap();
                bool rain = false;
                for (int i=0; i<600; i++)
                {
                    if (i==380)
                    {
                        AkariAura.Attach(fight.Ronin,3);
                        fight.Ronin.health = fight.Ronin.maxHealth*.14f;
                    }
                    fight.Run(1);
                    yield return null;
                    rain |= fight.Ronin.move == AkariFight.Requiem;
                    if (i%2 != 0) continue;
                    cam.Render();
                    RenderTexture.active = rt;
                    shot.ReadPixels(new Rect(0,0,w,h),0,0);
                    RenderTexture.active = previous;
                    File.WriteAllBytes(Path.Combine(dir,$"{i/2:D3}.png"),shot.EncodeToPNG());
                }
                Assert.IsTrue(rain);
            }
            finally
            {
                Time.captureDeltaTime = step;
                RenderTexture.active = previous;
                Object.DestroyImmediate(world);
                rt.Release();
                Object.DestroyImmediate(rt);
                Object.DestroyImmediate(shot);
            }
        }
    }
}
