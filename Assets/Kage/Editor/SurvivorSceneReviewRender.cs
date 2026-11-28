using System;
using System.Collections.Generic;
using System.IO;
using Kage;
using Kage.Rules;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace KageEditor
{
    /// <summary>
    /// Edit-mode renders of the Survivor's Outer Districts scene for owner review (SAN-141): road 1 built as the game builds it (the Outer
    /// Districts), Kage at the road start, the Survivor staged by his fire (<see cref="SurvivorStaging"/>), the real script's scene played
    /// through the story director and stager, framed as its frame cue frames it, with the dialogue box and both portraits. Shots: the Survivor
    /// on his log telling Kage about the Echo System; the Survivor's "My Lord"; Kage's reply; the fire kicked out as he gets up. Edit mode only.
    /// <code>unity run &lt;project&gt; -- -executeMethod KageEditor.SurvivorSceneReviewRender.CommandLine -storyOut &lt;dir&gt;</code>
    /// </summary>
    public static class SurvivorSceneReviewRender
    {
        const int W = 1920, H = 1080;

        public static void CommandLine()
        {
            string dir = null;
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-storyOut") dir = args[i + 1];
            try
            {
                Debug.Log("SurvivorSceneReviewRender: " + Render(dir ?? Path.Combine(Application.dataPath, "../Temp/StoryReview")));
                if (Application.isBatchMode) EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogError("SurvivorSceneReviewRender failed: " + e);
                if (Application.isBatchMode) EditorApplication.Exit(1);
            }
        }

        [MenuItem("KAGE/Review/Render the Survivor's Scene")]
        static void Menu() => Debug.Log(Render(Path.Combine(Application.dataPath, "../Temp/StoryReview")));

        public static string Render(string outDir)
        {
            if (Application.isPlaying) throw new InvalidOperationException("SurvivorSceneReviewRender runs in edit mode only; leave Play mode first.");
            Directory.CreateDirectory(outDir);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            float captureWas = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 30f;
            var written = new List<string>();
            try
            {
                var save = GameRules.DefaultSave(false);
                var script = StoryScripts.Main;
                var portraits = new StoryPortraits(script, id => id == KageCharacter.Id ? KageCharacter.Def(save) : null);
                portraits.Get("kage");
                portraits.Get("survivor");

                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                var cam = go.AddComponent<Camera>();
                cam.orthographic = true;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Color.black;
                cam.nearClipPlane = 0.1f;
                cam.farClipPlane = 100f;
                var urp = cam.GetUniversalAdditionalCameraData();
                if (urp != null) { urp.renderPostProcessing = false; urp.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; }
                var rig = go.AddComponent<CameraRig>();
                rig.cam = cam;

                var world = new GameObject("ReviewWorld");
                var fight = new FightBuilder(world.transform, 5, manualClock: false);
                StretchRoad.Build(world.transform, StretchData.FromId("act1.stretch1"), fight.Context.Bounds, rig);
                var kage = fight.Spawn(KageCharacter.Def(save), 0, HeldInput.Instance);
                var ctx = fight.Build();
                var scene = Array.Find(script.scenes, s => s.id == SurvivorStaging.RoadOneScene) ?? throw new InvalidOperationException("no Survivor scene in the script");
                kage.ResetForRound((float)scene.at, 1f);
                kage.rig.Apply(PoseLib.Ref());
                kage.rig.Secondary(1f / 60f, Vector2.zero);
                var stager = new FightStager(ctx, kage, rig);
                var actor = SurvivorStaging.SetUp("act1.stretch1", world.transform, stager, _ => false);
                stager.OnProp = (prop, state, instant) => { foreach (var p in world.GetComponentsInChildren<StageProp>(true)) if (p.Id == prop) p.SetState(state, instant); };
                var fire = world.GetComponentInChildren<Campfire>();
                foreach (var fx in world.GetComponentsInChildren<WeatherFx>()) for (int i = 0; i < 90; i++) fx.Tick(1f / 60f);

                var hudGo = new GameObject("HUD", typeof(RectTransform));
                var hud = hudGo.AddComponent<Hud>();
                hud.Build(cam);
                var canvas = hudGo.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = 1f;
                canvas.sortingOrder = 32000;
                foreach (Transform child in hudGo.transform) child.gameObject.SetActive(false);

                var d = new StoryDirector(ctx, script, "act1.stretch1", _ => false, null, stager);
                d.TitleCardDone();
                if (!d.TryRoadScene(scene.at + 0.05, false)) throw new InvalidOperationException("the Survivor's scene did not start");

                void Run(float seconds)
                {
                    for (float t = 0f; t < seconds; t += 1f / 60f)
                    {
                        d.Update(1f / 60f);
                        stager.Tick(1f / 60f);
                        if (actor.gameObject.activeSelf) actor.Tick(1f / 60f);
                        fire.Tick(1f / 60f);
                    }
                }
                // to the nth line of the scene, out in full
                int lineNo = 0;
                string lastText = null;
                void Count()
                {
                    var v = d.View(InputDeviceKind.Keyboard);
                    if (v.HasValue && v.Value.kind == DialogueKind.Line && v.Value.text != lastText) { lineNo++; lastText = v.Value.text; }
                }
                void ToLine(int n)
                {
                    Count();
                    for (int guard = 0; guard < 600 && lineNo < n; guard++)
                    {
                        var v = d.View(InputDeviceKind.Keyboard);
                        if (v.HasValue && v.Value.kind == DialogueKind.Line) d.Advance();       // finish the reveal, or move on
                        Run(0.25f);                                                             // a cue's staging plays out
                        Count();
                    }
                    Run(1.2f);
                    var done = d.View(InputDeviceKind.Keyboard);
                    if (done.HasValue && done.Value.kind == DialogueKind.Line && !done.Value.lineDone) { d.Advance(); Run(0.3f); }     // the line out in full
                }
                string Shot(string name)
                {
                    rig.Snap();
                    return Render1(cam, hud, d.View(InputDeviceKind.Keyboard), portraits, outDir, name);
                }

                Run(0.5f);
                ToLine(4);                  // "Of course he does. After the war, Lord Takashi built the Echo System..."
                written.Add(Shot("san141_survivor_echo_system.png"));
                ToLine(11);                 // "But your face... I know you. My Lord."
                written.Add(Shot("san141_survivor_my_lord.png"));
                ToLine(12);                 // "I'm sorry. I don't remember you."
                written.Add(Shot("san141_kage_does_not_remember.png"));
                ToLine(17);                 // "Hold on. Hold on, I'm coming with you." — up, the fire kicked out
                Run(0.4f);
                written.Add(Shot("san141_survivor_kicks_out_the_fire.png"));
                portraits.Dispose();
            }
            finally
            {
                Time.captureDeltaTime = captureWas;
            }
            return string.Join("\n", written);
        }

        static string Render1(Camera cam, Hud hud, DialogueBoxView? view, StoryPortraits portraits, string dir, string name)
        {
            var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            rt.Create();
            cam.targetTexture = rt;
            cam.aspect = W / (float)H;
            for (int i = 0; i < 20; i++) hud.SetDialogue(view, portraits);
            Canvas.ForceUpdateCanvases();
            cam.Render();
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            cam.targetTexture = null;
            string path = Path.Combine(dir, name);
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            rt.Release();
            UnityEngine.Object.DestroyImmediate(rt);
            return path;
        }
    }
}
