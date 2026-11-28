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
    /// Edit-mode renders of a story scene's dialogue box for owner review (SAN-135): the Prologue's opening with Kage's portrait (a line
    /// revealing, a line out with its continue marker, the video placeholder card) and a two-speaker exchange (Kuroe lit on the right, Kage
    /// dimmed on the left). It builds a scene of its own (the Prologue road, Kage standing at its start, the fight HUD with the dialogue
    /// box) and renders the camera to PNGs. Edit mode only: it refuses to run while the Editor plays.
    /// <code>unity run &lt;project&gt; -- -executeMethod KageEditor.StoryReviewRender.CommandLine -storyOut &lt;dir&gt;</code>
    /// </summary>
    public static class StoryReviewRender
    {
        const int W = 1920, H = 1080;

        public static void CommandLine()
        {
            string dir = null;
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-storyOut") dir = args[i + 1];
            try
            {
                Debug.Log("StoryReviewRender: " + Render(dir ?? Path.Combine(Application.dataPath, "../Temp/StoryReview")));
                if (Application.isBatchMode) EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogError("StoryReviewRender failed: " + e);
                if (Application.isBatchMode) EditorApplication.Exit(1);
            }
        }

        [MenuItem("KAGE/Review/Render Story Dialogue Box")]
        static void Menu() => Debug.Log(Render(Path.Combine(Application.dataPath, "../Temp/StoryReview")));

        /// <summary>Renders the review images into <paramref name="outDir"/> and returns what it wrote.</summary>
        public static string Render(string outDir)
        {
            if (Application.isPlaying) throw new InvalidOperationException("StoryReviewRender runs in edit mode only; leave Play mode first.");
            Directory.CreateDirectory(outDir);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            float captureWas = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 30f;      // the HUD's clock in edit mode (Hud.UiDeltaTime)
            var written = new List<string>();
            try
            {
                var save = GameRules.DefaultSave(false);
                var script = StoryScripts.Main;
                // the portraits first: the studio is a fight of its own, built before anything else is in the scene
                var portraits = new StoryPortraits(script, id => id == KageCharacter.Id ? KageCharacter.Def(save) : null);
                portraits.Get("kage");
                portraits.Get("hollow");
                var sample = SampleScript(script);
                var samplePortraits = new StoryPortraits(sample, id => id == KageCharacter.Id ? KageCharacter.Def(save) : null);
                samplePortraits.Get("kage");
                samplePortraits.Get("kuroe");
                samplePortraits.Get("survivor");

                var cam = BuildCamera();
                var world = new GameObject("ReviewWorld");
                var fight = new FightBuilder(world.transform, 5, manualClock: false);
                var data = StretchData.FromId("prologue.1");
                var rig = cam.GetComponent<CameraRig>();
                StretchRoad scenery = null;
                try { scenery = StretchRoad.Build(world.transform, data, fight.Context.Bounds, rig); }
                catch (Exception e) { Debug.LogWarning("StoryReviewRender: no road scenery in edit mode (" + e.Message + ")"); fight.AddGround(); }
                var kage = fight.Spawn(KageCharacter.Def(save), 0, HeldInput.Instance);
                var ctx = fight.Build();
                float x = (float)data.Start + 1.2f;
                kage.ResetForRound(x, 1f);
                // the framing a story scene's frame cue gives (FightStager): Kage above the dialogue box
                cam.orthographicSize = FightStager.FrameHalfHeight(0f, 1f);
                cam.transform.position = new Vector3(x + 0.9f, FightStager.FrameCentreY(cam.orthographicSize), -10f);

                var hudGo = new GameObject("HUD", typeof(RectTransform));
                var hud = hudGo.AddComponent<Hud>();
                hud.Build(cam);
                // the game draws the HUD as an overlay canvas, which no camera renders into a texture: here the canvas is drawn by the
                // stage's camera, sorted after everything in the stage, as the screen would show it
                var canvas = hudGo.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = 1f;
                canvas.sortingOrder = 32000;
                // the review shows the dialogue box over the stage: the fight panels and the dev arena's text stay off
                foreach (Transform child in hudGo.transform) child.gameObject.SetActive(false);

                // ---- the Prologue's opening ----
                var d = new StoryDirector(ctx, script, "prologue.1", stager: null);
                d.TitleCardDone();
                d.Update(1.2f);
                written.Add(Shot(cam, hud, d.View(InputDeviceKind.Keyboard), portraits, outDir, "san135_video_card.png"));
                d.Advance();                                    // past the video card
                d.Update(0.35f);                                // "Rem! Rem, where are you?!" revealing
                written.Add(Shot(cam, hud, d.View(InputDeviceKind.Keyboard), portraits, outDir, "san135_dialogue_kage_reveal.png"));
                d.Advance(); d.Advance();                       // line out, next
                d.Advance(); d.Advance();
                d.Advance();                                    // the third line, out in full with the continue marker
                written.Add(Shot(cam, hud, d.View(InputDeviceKind.Keyboard), portraits, outDir, "san135_dialogue_kage.png"));
                written.Add(Shot(cam, hud, d.View(InputDeviceKind.Gamepad), portraits, outDir, "san135_dialogue_kage_gamepad.png"));

                // ---- a two-speaker exchange (the approved Kuroe lines, as a later ticket will stage them) ----
                var d2 = new StoryDirector(ctx, sample, "act1.sub1");
                d2.TitleCardDone();
                d2.Advance();
                written.Add(Shot(cam, hud, d2.View(InputDeviceKind.Keyboard), samplePortraits, outDir, "san135_dialogue_kuroe_speaks.png"));
                d2.Advance(); d2.Advance();
                written.Add(Shot(cam, hud, d2.View(InputDeviceKind.Keyboard), samplePortraits, outDir, "san135_dialogue_kage_answers.png"));
                var d3 = new StoryDirector(ctx, sample, "act1.stretch1");
                d3.TitleCardDone();
                d3.Advance();
                written.Add(Shot(cam, hud, d3.View(InputDeviceKind.Keyboard), samplePortraits, outDir, "san135_dialogue_survivor_speaks.png"));
                // ---- the Hollow meeting (SAN-139): the Hollow whispers in Kage's voice ----
                var d4 = new StoryDirector(ctx, script, "prologue.1", id => id == "prologue.1.before");
                d4.TitleCardDone();
                if (!d4.TryEncounterScene(StoryHook.EncounterStart, 1)) throw new InvalidOperationException("the Hollow meeting scene did not start");
                d4.Update(1f);
                written.Add(Shot(cam, hud, d4.View(InputDeviceKind.Keyboard), portraits, outDir, "san139_hollow_meeting_kage.png"));
                d4.Advance();                                   // Kage's line is out: the Hollow's
                d4.Update(0.9f);
                written.Add(Shot(cam, hud, d4.View(InputDeviceKind.Keyboard), portraits, outDir, "san139_hollow_whisper.png"));
                d4.Advance(); d4.Update(1f);                    // Kage's answer
                d4.Advance(); d4.Update(0.9f);                  // the Hollow again
                written.Add(Shot(cam, hud, d4.View(InputDeviceKind.Keyboard), portraits, outDir, "san139_hollow_whisper_where_am_i.png"));
                // ---- the clues (SAN-143): each Prologue document and Kage's lines after it, the recording speaker's portrait, the props on the road ----
                var documents = Path.Combine(outDir, "story-documents");
                Directory.CreateDirectory(documents);
                var d5 = new StoryDirector(ctx, script, "prologue.1", id => id == "prologue.1.before");
                d5.TitleCardDone();
                var recordingClue = data.Clues[0];
                if (!d5.TryRoadScene(recordingClue.X + 0.1, false)) throw new InvalidOperationException("the recording's scene did not start");
                d5.Update(1.6f);                                // the line typing out
                written.Add(Shot(cam, hud, d5.View(InputDeviceKind.Keyboard), portraits, documents, "clue_recording_typing.png"));
                d5.Advance(); d5.Update(0.1f);                  // finished
                written.Add(Shot(cam, hud, d5.View(InputDeviceKind.Keyboard), portraits, documents, "clue_recording.png"));
                d5.Advance(); d5.Update(1f);                    // Kage's line after it
                written.Add(Shot(cam, hud, d5.View(InputDeviceKind.Keyboard), portraits, documents, "clue_recording_kage.png"));
                d5.Skip();
                if (!d5.TryRoadScene(data.Clues[1].X + 0.1, false)) throw new InvalidOperationException("the photograph's scene did not start");
                d5.Update(0.5f);
                written.Add(Shot(cam, hud, d5.View(InputDeviceKind.Keyboard), portraits, documents, "clue_photograph.png"));
                d5.Advance(); d5.Update(1f);
                written.Add(Shot(cam, hud, d5.View(InputDeviceKind.Keyboard), portraits, documents, "clue_photograph_kage.png"));
                d5.Skip();
                if (!d5.TryRoadScene(data.Clues[2].X + 0.1, false)) throw new InvalidOperationException("the note's scene did not start");
                d5.Update(2.0f);                                // the handwriting appearing
                written.Add(Shot(cam, hud, d5.View(InputDeviceKind.Keyboard), portraits, documents, "clue_note_writing.png"));
                d5.Advance(); d5.Update(0.5f);                  // the whole letter, the seal pressed
                written.Add(Shot(cam, hud, d5.View(InputDeviceKind.Keyboard), portraits, documents, "clue_note.png"));
                d5.Advance(); d5.Update(1f);
                written.Add(Shot(cam, hud, d5.View(InputDeviceKind.Keyboard), portraits, documents, "clue_note_kage.png"));

                // ---- the Act I archive clues (SAN-150): the pillar's two cuts tracing in, the burnt report, Takashi's gold recording ----
                var archive = StretchData.FromId("act1.stretch4");
                var d6 = new StoryDirector(ctx, script, "act1.stretch4", id => id == "act1.stretch4.before" || id.Contains(".radio_"));
                d6.TitleCardDone();
                if (!d6.TryRoadScene(archive.Clues[0].X + 0.1, false)) throw new InvalidOperationException("the sword marks' scene did not start");
                // the HUD's document clock counts its own frames (1/30 s each) since the document opened, so these shots are cumulative
                written.Add(Shot(cam, hud, d6.View(InputDeviceKind.Keyboard), portraits, documents, "clue_marks_first_cut.png", frames: 22));       // 0.73 s: the first cut half in
                written.Add(Shot(cam, hud, d6.View(InputDeviceKind.Keyboard), portraits, documents, "clue_marks_second_cut.png", frames: 33));      // 1.83 s: the second cut half in
                written.Add(Shot(cam, hud, d6.View(InputDeviceKind.Keyboard), portraits, documents, "clue_marks.png", frames: 70));                // 4.2 s: both cuts in
                d6.Advance(); d6.Update(1f);
                written.Add(Shot(cam, hud, d6.View(InputDeviceKind.Keyboard), portraits, documents, "clue_marks_kage.png"));
                d6.Update(9f);                                  // the whole of the screenplay's line
                written.Add(Shot(cam, hud, d6.View(InputDeviceKind.Keyboard), portraits, documents, "clue_marks_kage_full.png"));
                d6.Skip();
                if (!d6.TryRoadScene(archive.Clues[1].X + 0.1, false)) throw new InvalidOperationException("the report's scene did not start");
                d6.Update(0.3f);                                // the first fragments coming up
                written.Add(Shot(cam, hud, d6.View(InputDeviceKind.Keyboard), portraits, documents, "clue_report_reading.png"));
                d6.Advance(); d6.Update(0.1f);                  // every fragment readable
                written.Add(Shot(cam, hud, d6.View(InputDeviceKind.Keyboard), portraits, documents, "clue_report.png", frames: 24));
                d6.Advance(); d6.Update(1f);
                written.Add(Shot(cam, hud, d6.View(InputDeviceKind.Keyboard), portraits, documents, "clue_report_kage.png"));
                d6.Skip();
                if (!d6.TryRoadScene(archive.Clues[2].X + 0.1, false)) throw new InvalidOperationException("Takashi's recording's scene did not start");
                d6.Update(2.4f);                                // the evacuation order typing out
                written.Add(Shot(cam, hud, d6.View(InputDeviceKind.Keyboard), portraits, documents, "clue_takashi_recording_typing.png"));
                d6.Advance(); d6.Update(0.1f);                  // finished
                written.Add(Shot(cam, hud, d6.View(InputDeviceKind.Keyboard), portraits, documents, "clue_takashi_recording.png"));
                d6.Advance(); d6.Update(1f);
                written.Add(Shot(cam, hud, d6.View(InputDeviceKind.Keyboard), portraits, documents, "clue_takashi_recording_kage.png"));

                // a recording speaker has its machine and waveform in place of a portrait
                var dRec = new StoryDirector(ctx, sample, "act1.stretch2");
                dRec.TitleCardDone();
                dRec.Update(1f);
                written.Add(Shot(cam, hud, dRec.View(InputDeviceKind.Keyboard), samplePortraits, documents, "clue_recording_speaker_portrait.png"));

                // the clue props on the road, with the prompt over the one Kage is walking up to
                kage.ResetForRound(2.9f, 1f);
                cam.orthographicSize = 3.3f;
                cam.transform.position = new Vector3(6.2f, 2.3f, -10f);
                written.Add(Shot(cam, hud, null, portraits, documents, "clue_props_on_the_road.png", () =>
                {
                    if (scenery != null) foreach (var p in scenery.Clues) p.Tick(0.1f);
                    hud.SetClueHint(data.Clues[0].Label, new Vector2((float)data.Clues[0].X, 1.5f));
                }));
                written.Add(Shot(cam, hud, null, portraits, documents, "clue_props_opened_recording.png", () =>
                {
                    if (scenery != null) foreach (var p in scenery.Clues) { if (p.Clue.Id == "recording") p.SetOpened(true); p.Tick(0.2f); }
                    hud.SetClueHint(null, Vector2.zero);
                }));
                portraits.Dispose();
                samplePortraits.Dispose();
                written.AddRange(RenderFightLines(outDir, save, script));
            }
            finally
            {
                Time.captureDeltaTime = captureWas;
            }
            return string.Join("\n", written);
        }

        /// <summary>
        /// Raikon's fight lines (SAN-140) on the Gate Bridge with the fight HUD up (Kage's panel, the boss bar with its card): the start line said
        /// by the boss fight session as the fight begins, popping in and then held over his head, and the long phase 2 line.
        /// </summary>
        static IEnumerable<string> RenderFightLines(string outDir, SaveData save, StoryScript script)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Time.captureDeltaTime = 1f / 30f;      // the HUD's clock in edit mode (Hud.UiDeltaTime); a new scene sets it back to 0
            var written = new List<string>();
            var portraits = new StoryPortraits(script, id => id == KageCharacter.Id ? KageCharacter.Def(save) : null);
            portraits.Get("raikon");
            var cam = BuildCamera();
            var rig = cam.GetComponent<CameraRig>();
            var world = new GameObject("FightLineReview");
            var fight = new FightBuilder(world.transform, 7, manualClock: false);
            var arena = new GameObject("Stage");
            arena.transform.SetParent(world.transform, false);
            if (!BossArena.TryBuildForStage(arena.transform, rig, "act1.boss")) fight.AddGround();
            var kage = fight.Spawn(KageCharacter.Def(save), 0, HeldInput.Instance);
            var raikon = fight.Spawn(CharacterCatalog.Get(Raikon.Id), 1, HeldInput.Instance);
            var ctx = fight.Build();
            kage.ResetForRound(-1.6f, 1f);
            raikon.ResetForRound(1.6f, -1f);
            foreach (var f in new[] { kage, raikon }) { f.rig.Apply(PoseLib.Stance()); f.rig.Secondary(1f / 60f, Vector2.zero); }
            foreach (var fx in world.GetComponentsInChildren<WeatherFx>()) for (int i = 0; i < 60; i++) fx.Tick(1f / 60f);
            // the boss fight's framing: both fighters, the bridge under them
            rig.useOverride = true;
            rig.overrideCenter = new Vector2(0f, 2.3f);
            rig.overrideSize = 3.7f;
            rig.Snap();

            var hudGo = new GameObject("HUD", typeof(RectTransform));
            var hud = hudGo.AddComponent<Hud>();
            hud.Build(cam);
            var canvas = hudGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 1f;
            canvas.sortingOrder = 32000;
            foreach (var name in new[] { "Hint", "Round", "Mode", "Training" })
            {
                var t = hudGo.transform.Find(name);
                if (t != null) t.gameObject.SetActive(false);
            }
            hud.DevText = false;
            hud.Bind(kage);
            hud.SetNames("KAGE  影", "RAIKON");
            hud.SetFormat(FightFormat.Boss);
            hud.BindBoss(raikon, BossCatalog.Get(Raikon.Id), ctx.Events);
            hud.BindEvents(ctx.Events);
            hud.SetFightLineSpeakers(portraits, script);

            for (int i = 0; i < 6; i++) { Canvas.ForceUpdateCanvases(); hud.Tick(kage, raikon, 0f, 1, false); }     // the HUD settles to the frame's size
            var lines = new FightLines(ctx, raikon, script);
            ctx.Begin();                                        // the fight begins: "Nobody passes this gate! NOBODY!"
            if (!hud.FightLine.Visible) throw new InvalidOperationException("the start line opened no popup");
            written.Add(HudShot(cam, hud, kage, raikon, 2, outDir, "san140_fight_line_pop_in.png"));
            written.Add(HudShot(cam, hud, kage, raikon, 20, outDir, "san140_fight_line_start.png"));
            var phase2 = script.FightLinesOf(Raikon.Id).Find(l => l.trigger == FightLineTrigger.Phase);
            ctx.Events.Publish(CombatEvent.FightLineSaid(ctx.Clock.Frame, raikon, phase2.speaker, phase2.text, phase2.voice, 5));
            written.Add(HudShot(cam, hud, kage, raikon, 20, outDir, "san140_fight_line_phase2.png"));
            lines.Dispose();
            portraits.Dispose();
            return written;
        }

        /// <summary>Steps the fight HUD <paramref name="ticks"/> times (its edit-mode clock is the capture step) and renders the camera to a PNG.</summary>
        static string HudShot(Camera cam, Hud hud, Fighter kage, Fighter raikon, int ticks, string dir, string name)
        {
            var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            rt.Create();
            cam.targetTexture = rt;
            cam.aspect = W / (float)H;
            for (int i = 0; i < ticks; i++) { Canvas.ForceUpdateCanvases(); hud.Tick(kage, raikon, 0f, 1, false); }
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

        static StoryScript SampleScript(StoryScript main)
        {
            var s = StoryScript.Parse(@"{ ""scenes"": [ { ""id"": ""review.kuroe"", ""stage"": ""act1.sub1"", ""hook"": ""before"", ""steps"": [
                { ""kind"": ""line"", ""speaker"": ""kuroe"", ""direction"": ""Kuroe brushes red ink over names on a notice board. She doesn't turn around."",
                  ""text"": ""If you're here to report a neighbour, the line starts tomorrow."" },
                { ""kind"": ""line"", ""speaker"": ""kage"", ""text"": ""I'm not reporting anyone. I'm looking for someone."" }
            ] },
            { ""id"": ""review.recording"", ""stage"": ""act1.stretch2"", ""hook"": ""before"", ""steps"": [
                { ""kind"": ""line"", ""speaker"": ""broken_recording"", ""text"": ""...Find the Witness... Don't trust the memories they give you..."" }
            ] },
            { ""id"": ""review.survivor"", ""stage"": ""act1.stretch1"", ""hook"": ""before"", ""steps"": [
                { ""kind"": ""line"", ""speaker"": ""survivor"", ""direction"": ""Taps his temple, almost smiling."",
                  ""text"": ""Oh, they took plenty. My name, my family, whatever I did in the war... all gone. I wake up, I keep this fire going, I sleep. It's a quiet life."" }
            ] } ] }");
            s.speakers = main.speakers;
            return s;
        }

        static Camera BuildCamera()
        {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Palette.Background;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 100f;
            var data = cam.GetUniversalAdditionalCameraData();
            if (data != null) { data.renderPostProcessing = false; data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; }
            var rig = go.AddComponent<CameraRig>();
            rig.cam = cam;
            return cam;
        }

        static string Shot(Camera cam, Hud hud, DialogueBoxView? view, StoryPortraits portraits, string dir, string name, Action each = null, int frames = 20)
        {
            var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            rt.Create();
            cam.targetTexture = rt;
            cam.aspect = W / (float)H;
            for (int i = 0; i < frames; i++) { hud.SetDialogue(view, portraits); each?.Invoke(); }     // the box settles in (its fade and the portraits' light)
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
