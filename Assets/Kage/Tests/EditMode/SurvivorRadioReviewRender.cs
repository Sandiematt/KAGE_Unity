using System;
using System.IO;
using System.Linq;
using Kage.Rules;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Kage.Tests
{
    /// <summary>
    /// The owner's review of the Survivor's radio (SAN-136 rework): the road built as the game builds it, the real script's scene played through
    /// the story director, the HUD's dialogue box with the portraits. Shots: on road 1 he hands Kage the radio; on road 2 his call before Garan,
    /// Kage alone on the road and the Survivor's voice in the radio style. Explicit; edit mode only; renders into <c>KAGE_REVIEW_DIR</c> (else the
    /// project's Temp folder) without touching the open scene (everything it makes, it destroys).
    /// </summary>
    [Explicit("renders review images")]
    public class SurvivorRadioReviewRender
    {
        const int W = 1920, H = 1080;

        [TestCase("act1.stretch1", "act1.stretch1.survivor", 22, "san136_survivor_gives_the_radio.png")]
        [TestCase("act1.stretch2", "act1.stretch2.radio_garan", 1, "san136_radio_before_garan.png")]
        [TestCase("act1.stretch4", "act1.stretch4.radio_ironclad", 1, "san136_radio_ironclad.png")]
        public void Render_a_radio_shot(string stage, string sceneId, int lineNo, string file)
        {
            Assert.IsFalse(Application.isPlaying, "edit mode only");
            StoryScripts.Reload();
            string dir = Environment.GetEnvironmentVariable("KAGE_REVIEW_DIR");
            if (string.IsNullOrEmpty(dir)) dir = Path.Combine(Application.dataPath, "..", "Temp");
            Directory.CreateDirectory(dir);
            var root = new GameObject("RadioReview");
            float captureWas = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 30f;      // the HUD's fades step as in a frame of play
            StoryPortraits portraits = null;
            RenderTexture rt = null;
            Texture2D tex = null;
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
                var fight = new FightBuilder(world.transform, 5, manualClock: false);
                StretchRoad.Build(world.transform, StretchData.FromId(stage), fight.Context.Bounds, rig);
                var kage = fight.Spawn(KageCharacter.Def(save), 0, HeldInput.Instance);
                var ctx = fight.Build();
                var scene = script.scenes.Single(s => s.id == sceneId);
                kage.ResetForRound((float)scene.at, 1f);
                kage.rig.Apply(PoseLib.Ref());
                kage.rig.Secondary(1f / 60f, Vector2.zero);
                var stager = new FightStager(ctx, kage, rig);
                var actor = SurvivorStaging.SetUp(stage, world.transform, stager, _ => false);
                stager.OnProp = (prop, state, instant) => { foreach (var p in world.GetComponentsInChildren<StageProp>(true)) if (p.Id == prop) p.SetState(state, instant); };
                var fire = world.GetComponentInChildren<Campfire>();
                foreach (var fx in world.GetComponentsInChildren<WeatherFx>()) for (int i = 0; i < 90; i++) fx.Tick(1f / 60f);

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

                // every road scene before this one has been seen, so this one is the next to play
                var d = new StoryDirector(ctx, script, stage, id => id != sceneId, null, stager);
                d.TitleCardDone();
                Assert.IsTrue(d.TryRoadScene(scene.at + 0.05, false), sceneId + " starts");
                void Run(float seconds)
                {
                    for (float t = 0f; t < seconds; t += 1f / 60f)
                    {
                        d.Update(1f / 60f);
                        stager.Tick(1f / 60f);
                        if (actor != null && actor.gameObject.activeSelf) actor.Tick(1f / 60f);
                        if (fire != null) fire.Tick(1f / 60f);
                    }
                }
                int count = 0;
                string last = null;
                void Count()
                {
                    var v = d.View(InputDeviceKind.Keyboard);
                    if (v.HasValue && v.Value.kind == DialogueKind.Line && v.Value.text != last) { count++; last = v.Value.text; }
                }
                Run(0.5f);
                Count();
                for (int guard = 0; guard < 800 && count < lineNo; guard++)
                {
                    var v = d.View(InputDeviceKind.Keyboard);
                    if (v.HasValue && v.Value.kind == DialogueKind.Line) d.Advance();
                    Run(0.25f);
                    Count();
                }
                Run(1.2f);
                var shown = d.View(InputDeviceKind.Keyboard);
                if (shown.HasValue && shown.Value.kind == DialogueKind.Line && !shown.Value.lineDone) { d.Advance(); Run(0.3f); }
                if (!scene.steps.Any(st => st.kind == StoryStepKind.Cue && st.cue == StagingCueKind.Frame))
                {
                    // a radio call frames nobody: the camera stays on Kage, lifted clear of the dialogue box
                    rig.useOverride = true;
                    rig.overrideCenter = new Vector2(kage.transform.position.x + 0.8f, 1.15f);
                    rig.overrideSize = 2.4f;
                }
                rig.Snap();

                rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
                rt.Create();
                cam.targetTexture = rt;
                cam.aspect = W / (float)H;
                for (int i = 0; i < 20; i++) hud.SetDialogue(d.View(InputDeviceKind.Keyboard), portraits);
                Canvas.ForceUpdateCanvases();
                cam.Render();
                var prev = RenderTexture.active;
                RenderTexture.active = rt;
                tex = new Texture2D(W, H, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
                tex.Apply();
                RenderTexture.active = prev;
                cam.targetTexture = null;
                File.WriteAllBytes(Path.Combine(dir, file), tex.EncodeToPNG());
            }
            finally
            {
                portraits?.Dispose();
                if (tex != null) Object.DestroyImmediate(tex);
                if (rt != null) { rt.Release(); Object.DestroyImmediate(rt); }
                Object.DestroyImmediate(root);
                GameFeel.ManualClock = null;
                Time.captureDeltaTime = captureWas;
            }
        }
    }
}
