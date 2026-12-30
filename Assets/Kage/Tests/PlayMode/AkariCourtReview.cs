using System.Collections;
using System.IO;
using Kage.Rules;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Kage.Tests
{
    [Explicit("Capture the court, the phase I pressure response or Tenfold Judgment with graphics enabled.")]
    public class AkariCourtReview
    {
        enum Scene { Court, Pressure, Showdown }

        [UnityTest]
        public IEnumerator Render() => Capture(Scene.Court);

        [UnityTest]
        public IEnumerator Showdown() => Capture(Scene.Showdown);

        [UnityTest]
        public IEnumerator Pressure() => Capture(Scene.Pressure);

        IEnumerator Capture(Scene scene)
        {
            string dir = Path.Combine(Application.dataPath, "../Logs/akari-" + scene.ToString().ToLowerInvariant());
            bool pressure = scene == Scene.Pressure;
            int frames = scene switch { Scene.Showdown => 30 + AkariFight.ShiftHannya.total + AkariFight.Requiem.total + AkariFight.TenfoldJudgment.total + AkariFight.RequiemSpent.total + 90, Scene.Pressure => 840, _ => 600 };
            int stride = scene == Scene.Showdown ? 1 : 2;
            int cast = scene switch { Scene.Showdown => 30, Scene.Court => 380, _ => -1 };
            Directory.CreateDirectory(dir);
            const int w = 1280, h = 720;
            float step = Time.captureDeltaTime;
            var previous = RenderTexture.active;
            var rt = new RenderTexture(w,h,24) { antiAliasing = 4 };
            var shot = new Texture2D(w,h,TextureFormat.RGB24,false);
            var world = new GameObject("AkariCourtReview");
            void Relay(string id, Vector2 pos, in CueArgs args) => AkariFightPlayTests.Draw(id, pos, args);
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
                if (scene != Scene.Court) EffectCues.Played += Relay;
                Assert.IsTrue(BossArena.TryBuild(world.transform,rig,Akari.Id));
                var def = CharacterCatalog.Get(Akari.Id);
                using var fight = pressure
                    ? new HeadlessFight(700, Foe.Ai, -.525f, .525f, foeDef: def)
                    : new HeadlessFight(2718, Foe.Scripted, -1.68f, 1.42f, foeDef: def);
                fight.Ctx.SimulateVisuals = true;
                fight.Ctx.Camera = rig;
                fight.RoninInput?.Add(frames);
                AkariAura.Attach(fight.Ronin,0);
                if (scene != Scene.Court)
                {
                    rig.targets.Add(fight.Kage.rig.Bone(B.Hips));
                    rig.targets.Add(fight.Ronin.rig.Bone(B.Hips));
                    if (pressure) fight.Ai.level = StageWorld.FoeLevel(StageWorldKind.Boss);
                    fight.Run(1);
                }
                rig.Snap();
                bool seen = false;
                for (int i=0; i<frames; i++)
                {
                    if (pressure && fight.KageInput.Done)
                    {
                        if (Mathf.Abs(fight.Kage.Pos.x - fight.Ronin.Pos.x) > 1.18f) fight.KageInput.Add(1, fwd: 1);
                        else fight.KageInput.Add(5, buttons: "S");
                    }
                    if (i == cast)
                    {
                        AkariAura.Attach(fight.Ronin,2);
                        fight.Ronin.health = fight.Ronin.maxHealth*.14f;
                    }
                    fight.Run(1);
                    yield return null;
                    if (scene == Scene.Showdown && fight.Ronin.move == AkariFight.TenfoldJudgment && fight.Ronin.moveFrame > 30)
                    {
                        Vector3 head = cam.WorldToViewportPoint(fight.Ronin.rig.Bone(B.Head).position);
                        Assert.That(head.y, Is.InRange(.05f, .94f), "she hangs in the picture and not over it");
                    }
                    seen |= fight.Ronin.move == (pressure ? AkariFight.WeaveSnap : AkariFight.Requiem);
                    if (i % stride != 0) continue;
                    cam.Render();
                    RenderTexture.active = rt;
                    shot.ReadPixels(new Rect(0,0,w,h),0,0);
                    RenderTexture.active = previous;
                    if (scene != Scene.Court) File.WriteAllBytes(Path.Combine(dir,$"{i/stride:D3}.jpg"),shot.EncodeToJPG(96));
                    else File.WriteAllBytes(Path.Combine(dir,$"{i/2:D3}.png"),shot.EncodeToPNG());
                }
                Assert.IsTrue(seen);
            }
            finally
            {
                EffectCues.Played -= Relay;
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
