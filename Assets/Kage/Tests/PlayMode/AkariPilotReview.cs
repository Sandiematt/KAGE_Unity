using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Kage.Tests
{
    [Explicit("Review the Akari mesh kit in the orthographic court with graphics enabled")]
    public class AkariPilotReview
    {
        [UnityTest]
        public IEnumerator Capture()
        {
            var dir = Path.Combine(Application.dataPath, "../Logs/akari-kit");
            Directory.CreateDirectory(dir);
            const int w = 1600, h = 900;
            var world = new GameObject("Akari pilot");
            var previous = RenderTexture.active;
            var target = new RenderTexture(w, h, 24) { antiAliasing = 4 };
            var shot = new Texture2D(w,h,TextureFormat.RGB24,false);
            float step = Time.captureDeltaTime;
            int frame = 0, wheel = -100, bloom = -100, safe = -100, sun = -100;
            Vector2 eye = default;
            float halfLane = 0;
            Vector2 centre = default;
            void Relay(string id, Vector2 at, in CueArgs args)
            {
                if (id == AkariFight.HellwheelCue) { wheel = frame; centre = at; }
                if (id == AkariFight.BloomFlightCue) bloom = frame;
                if (id == AkariFight.SafeMarkCue) { safe = frame; centre = at; halfLane = args.size.x * .5f; }
                if (id == AkariFight.BloodSunCue) { sun = frame; eye = at; }
                var play = AkariFight.PlayerOf(id);
                if (play != null) play(at, args);
            }
            try
            {
                Time.captureDeltaTime = 1f/60;
                target.Create();
                var rig = new GameObject("Review").AddComponent<CameraRig>();
                rig.transform.SetParent(world.transform);
                var cam = rig.cam = rig.gameObject.AddComponent<Camera>();
                cam.orthographic = true;
                cam.enabled = false;
                cam.targetTexture = target;
                cam.aspect = w/(float)h;
                var vfx = world.AddComponent<Vfx>();
                Assert.IsTrue(BossArena.TryBuild(world.transform,rig,Akari.Id));
                rig.useOverride = true;
                void Take(string name, float x, float y, float size)
                {
                    rig.overrideCenter = new Vector2(x,y);
                    rig.overrideSize = size;
                    rig.Snap();
                    cam.Render();
                    RenderTexture.active = target;
                    shot.ReadPixels(new Rect(0,0,w,h),0,0);
                    RenderTexture.active = previous;
                    File.WriteAllBytes(Path.Combine(dir, name + ".png"), shot.EncodeToPNG());
                }
                EffectCues.Played += Relay;
                using var fight = new HeadlessFight(2718,Foe.Scripted,-3.8f,1.3f,foeDef:CharacterCatalog.Get(Akari.Id));
                fight.Ctx.SimulateVisuals = true;
                var a = fight.Ronin;
                fight.RoninInput.Add(2000);
                AkariAura.Attach(a,0);
                a.state = FState.Intro;
                for (int settle = 0; settle < 90; settle++)
                {
                    a.rig.Apply(PoseLib.Stance());
                    a.rig.Secondary(1f / 60, Vector2.zero);
                }
                Take("salute", a.Pos.x, 1.28f, 1.78f);
                var shut = a.rig.Renderers.Single(r => r.name == "fanN_pivot");
                Take("tessen", shut.bounds.center.x, shut.bounds.center.y, .69f);
                Assert.AreSame(Resources.Load<AkariAttackEffects>("AkariAttackEffects").nearClosed, shut.sharedMaterial);
                a.BeginFight();
                void Shift(int phase)
                {
                    a.Phases.JumpTo(phase);
                    AkariAura.Attach(a, phase);
                    AkariAura.Shift(a, phase);
                }
                Vector2 mark = new(-1.32f, 1.24f);
                for (frame = 0; frame < 1540; frame++)
                {
                    if (frame == 15) AkariAttackEffects.Hellwheel(new Vector2(-1.45f,1.38f), -1f, 2);
                    if (frame == 82) a.QueueForcedMove(AkariFight.ReturningBloom);
                    if (frame is 136 or 164 or 192 or 220)
                        AkariAttackEffects.PhaseCut(mark, (frame - 136) / 28, .8f, 1);
                    if (frame == 255)
                    {
                        fight.Kage.ResetForRound(3.9f,-1f);
                        fight.Kage.BeginFight();
                    }
                    if (frame == 256) Shift(1);
                    if (frame == 305) Shift(2);
                    if (frame == 335)
                        vfx.AkariTornado(new Vector2(-1.8f, 0), new CueArgs { owner = a, seconds = 1.2f, size = new Vector2(1.6f, 3.1f) });
                    if (frame == 430) a.QueueForcedMove(AkariFight.DemonReel);
                    if (frame == 556) Shift(3);
                    if (frame == 585) a.QueueForcedMove(AkariFight.BloodSunRitual);
                    if (frame == 1060) a.QueueForcedMove(AkariFight.Requiem);
                    fight.Run(1);
                    fight.Kage.health = fight.Kage.maxHealth;
                    yield return null;
                    // Short continuous sequences for the review reel. Capture every second
                    // simulation frame so the timestamps stay tied to the 60 Hz fight.
                    if (frame < 42 && frame % 2 == 0)
                        Take($"open-{frame / 2:D3}", a.Pos.x, 1.45f, 1.93f);
                    if (frame >= 305 && frame < 405 && (frame - 305) % 2 == 0)
                        Take($"shift-{(frame - 305) / 2:D3}", -.18f, 1.84f, 2.39f);
                    if (frame - sun >= 0 && frame - sun < 82 && (frame - sun) % 2 == 0)
                        Take($"ritual-{(frame - sun) / 2:D3}", eye.x + 1.45f, 1.85f, 2.39f);
                    if (a.move == AkariFight.Requiem && a.moveFrame >= 100 && a.moveFrame < 184 && a.moveFrame % 2 == 0)
                        Take($"shower-{(a.moveFrame - 100) / 2:D3}", a.Pos.x, 1.85f, 2.39f);
                    if (frame is 19 or 25 or 34 or 40)
                        Take("detail-" + (frame-15), -1.45f,1.38f,1.23f);
                    if (frame is 65 or 92)
                        Take("stance-" + frame, a.Pos.x, 1.3f, 1.88f);
                    if (frame is 143 or 171 or 199 or 227)
                        Take("phase-cut-" + ((frame-143)/28 + 1), mark.x, mark.y, .98f);
                    if (frame is 294 or 332 or 422 or 579 or 652)
                        Take("stance-" + frame, a.Pos.x, 1.93f, 2.38f);
                    if (frame == 374) Take("vortex", -.2f, 1.82f, 2.3f);
                    if (frame - sun is 13 or 40)
                        Take("sun-" + (frame-sun), eye.x, eye.y - .75f, 2.42f);
                    if (a.move == AkariFight.Requiem && a.moveFrame is 122 or 310 or 470)
                        Take("rain-" + a.moveFrame, a.Pos.x, 2f, 2.55f);
                    if (frame == 65)
                    {
                        var fan = a.rig.Renderers.Single(r => r.name == "fanN_pivot");
                        Assert.That(fan.sharedMaterial.shader.name, Is.EqualTo("Kage/AkariToon3D"));
                        Take("hand",fan.bounds.center.x,fan.bounds.center.y,.64f);
                    }
                    if (frame - bloom is 4 or 8 or 12)
                        Take("flight-" + (frame-bloom), (fight.Kage.Pos.x+a.Pos.x)*.5f, 1.35f, 2.1f);
                    if (frame - wheel >= 0 && frame - wheel < 33)
                        Take("wheel-" + (frame-wheel), centre.x, 1.35f, 1.85f);
                    if (frame - safe is 36 or 68)
                        Take("floor-" + (frame-safe),centre.x,1.45f,2.58f);
                    if (frame - safe == 68)
                    {
                        var spikes = world.GetComponentsInChildren<MeshRenderer>().Where(r => r.name == "Akari_Vfx_SpikePillar").ToArray();
                        Assert.IsNotEmpty(spikes);
                        Take("floor-wide", 0, 1.75f, 4.65f);
                        Take("spike", spikes[0].bounds.center.x, 1.55f, 2.18f);
                        foreach (var spike in spikes)
                            Assert.That(Mathf.Abs(spike.bounds.center.x - centre.x) - spike.bounds.extents.x,
                                Is.GreaterThanOrEqualTo(halfLane), "a pillar crossed the safe lane");
                    }
                }
                Assert.That(bloom, Is.Positive);
                Assert.That(wheel, Is.Positive);
                Assert.That(safe, Is.Positive);
                Assert.That(sun, Is.Positive);
                Assert.IsNull(world.transform.Find("Akari_Hellwheel"));
                Assert.IsNull(world.transform.Find("Akari_BloomFlight"));
            }
            finally
            {
                EffectCues.Played -= Relay;
                Time.captureDeltaTime = step;
                RenderTexture.active = previous;
                Object.DestroyImmediate(world);
                target.Release();
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(shot);
            }
        }
    }
}
