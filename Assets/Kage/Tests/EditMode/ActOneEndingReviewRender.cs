using System;
using System.IO;
using System.Reflection;
using Kage.Rules;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Kage.Tests
{
    /// <summary>
    /// The owner's review of the end of Act I (SAN-152) and the Survivor's comments (SAN-151): a boss or sub-boss arena built as the game builds
    /// it, Kage and the foe, the Survivor staged, the real script played through the director and stager, with the HUD's dialogue box. Explicit;
    /// edit mode only; renders into <c>KAGE_REVIEW_DIR</c> (else the project's Temp folder) and destroys everything it makes.
    /// </summary>
    [Explicit("renders review images")]
    public class ActOneEndingReviewRender
    {
        const float Dt = 1f / 60f;

        sealed class StandStill : IInputSource
        {
            public void Sample() { }
            public FrameInput Poll(Fighter self) => default;
        }

        [TestCase("act1.boss", "raikon", false, 1, true, "san152_raikon_intro_strike.png")]
        [TestCase("act1.boss", "raikon", true, 1, false, "san152_raikon_kneels.png")]
        [TestCase("act1.boss", "raikon", true, 9, false, "san152_raikon_throws_the_token.png")]
        [TestCase("act1.boss", "raikon", true, 17, false, "san152_survivor_goodbye_at_the_open_gate.png")]
        [TestCase("act1.sub1", "kuroe", true, 7, false, "san151_survivor_after_kuroe.png")]
        public void Render_a_shot(string stage, string foeId, bool after, int lineNo, bool strike, string file)
        {
            Assert.IsFalse(Application.isPlaying, "edit mode only");
            StoryScripts.Reload();
            const int W = 1920, H = 1080;
            string dir = Environment.GetEnvironmentVariable("KAGE_REVIEW_DIR");
            if (string.IsNullOrEmpty(dir)) dir = Path.Combine(Application.dataPath, "..", "Temp");
            Directory.CreateDirectory(dir);
            var root = new GameObject("ActOneEndingReview");
            float captureWas = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 30f;
            StoryPortraits portraits = null;
            try
            {
                var save = GameRules.DefaultSave(false);
                var script = StoryScripts.Main;
                portraits = new StoryPortraits(script, id => id == KageCharacter.Id ? KageCharacter.Def(save) : null);
                var camGo = new GameObject("Cam");
                camGo.transform.SetParent(root.transform, false);
                var cam = camGo.AddComponent<Camera>();
                cam.orthographic = true;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Color.black;
                cam.nearClipPlane = 0.1f;
                cam.farClipPlane = 100f;
                var rig = camGo.AddComponent<CameraRig>();
                rig.cam = cam;

                var world = new GameObject("World");
                world.transform.SetParent(root.transform, false);
                Assert.IsTrue(BossArena.TryBuildForStage(world.transform, rig, stage));
                var b = new FightBuilder(world.transform, 6161, manualClock: true);
                b.AddGround();
                var kage = b.Spawn(KageCharacter.Def(save), 0, new StandStill());
                var foe = b.Spawn(CharacterCatalog.Get(foeId), 1, new StandStill());
                var ctx = b.Build();
                ctx.Begin();
                kage.ResetForRound(-1.25f, 1f); kage.BeginFight();
                foe.ResetForRound(1.25f, -1f); foe.BeginFight();
                b.Loop.StepHeadless();
                var stager = new FightStager(ctx, kage, rig);
                stager.CastCharacters(script);
                var survivor = SurvivorStaging.SetUp(stage, world.transform, stager, _ => false);
                stager.OnProp = (prop, state, instant) =>
                {
                    if (GateBridgeStaging.OnProp(world.transform, prop, state, instant, kage, foe)) return;
                    foreach (var p in world.GetComponentsInChildren<StageProp>(true)) if (p.Id == prop) p.SetState(state, instant);
                };
                stager.OnPose = (f, pose, instant) => { if (pose == StagingCueKind.Kneel) f.StoryKneel(kage, instant); else if (pose == StagingCueKind.Stand) f.ClearStoryPose(); };
                var gates = world.GetComponentInChildren<GateBridgeGates>(true);
                var bolt = world.GetComponentInChildren<BridgeStrike>(true);
                foreach (var fx in world.GetComponentsInChildren<WeatherFx>()) for (int i = 0; i < 90; i++) fx.Tick(Dt);

                var hudGo = new GameObject("HUD", typeof(RectTransform));
                hudGo.transform.SetParent(root.transform, false);
                var hud = hudGo.AddComponent<Hud>();
                hud.Build(cam);
                var canvas = hudGo.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = 1f;
                canvas.sortingOrder = 32000;
                foreach (Transform child in hudGo.transform) child.gameObject.SetActive(false);

                var d = new StoryDirector(ctx, script, stage, id => after && id == stage + ".before", null, stager);
                d.TitleCardDone();
                if (after)
                {
                    kage.ResetForRound(0.6f, 1f);
                    foe.health = 0f;
                    typeof(Fighter).GetMethod("KnockOut", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(foe, new object[] { new HitInfo { kb = new Vector2(2f, 3f) } });
                    for (int i = 0; i < 120; i++) b.Loop.StepHeadless();
                    d.PlayDone(true);
                }
                Assert.IsTrue(d.SceneRunning);
                void Run(float seconds)
                {
                    for (float t = 0f; t < seconds; t += Dt)
                    {
                        d.Update(Dt);
                        stager.Tick(Dt);
                        if (survivor != null && survivor.gameObject.activeSelf) survivor.Tick(Dt);
                        gates?.Tick(Dt);
                        bolt?.Tick(Dt);
                        if (foe.gameObject.activeSelf) b.Loop.StepHeadless();
                    }
                }
                int count = 0;
                string last = null;
                void Count()
                {
                    var v = d.View(InputDeviceKind.Keyboard);
                    if (v.HasValue && v.Value.kind == DialogueKind.Line && v.Value.text != last) { count++; last = v.Value.text; }
                }
                Run(0.3f);
                Count();
                for (int guard = 0; guard < 1600 && count < lineNo; guard++)
                {
                    var v = d.View(InputDeviceKind.Keyboard);
                    if (v.HasValue && v.Value.kind != DialogueKind.Staging) d.Advance();
                    Run(0.25f);
                    Count();
                }
                Run(1.0f);
                var shown = d.View(InputDeviceKind.Keyboard);
                if (shown.HasValue && shown.Value.kind == DialogueKind.Line && !shown.Value.lineDone) { d.Advance(); Run(0.2f); }
                if (strike && bolt != null) { bolt.StrikeAt(0f); bolt.Tick(0.02f); }
                rig.Snap();

                var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
                rt.Create();
                cam.targetTexture = rt;
                cam.aspect = W / (float)H;
                for (int i = 0; i < 20; i++) hud.SetDialogue(d.View(InputDeviceKind.Keyboard), portraits);
                Canvas.ForceUpdateCanvases();
                cam.Render();
                var prev = RenderTexture.active;
                RenderTexture.active = rt;
                var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
                tex.Apply();
                RenderTexture.active = prev;
                cam.targetTexture = null;
                File.WriteAllBytes(Path.Combine(dir, file), tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                rt.Release();
                Object.DestroyImmediate(rt);
            }
            finally
            {
                portraits?.Dispose();
                Object.DestroyImmediate(root);
                GameFeel.ManualClock = null;
                Time.captureDeltaTime = captureWas;
            }
        }
    }
}
