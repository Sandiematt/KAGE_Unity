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
    /// The owner's review of SAN-142: the kneel of Kuroe, Garan, Hisame, Shiden and Raikon side by side at game scale over a plain background;
    /// Kuroe's before-scene (at her notice board, her back to Kage, then turned to him) and her after-scene (on one knee a step from Kage),
    /// played through the real script, director and stager, with the HUD's dialogue box. Explicit; edit mode only; renders into
    /// <c>KAGE_REVIEW_DIR</c> (else the project's Temp folder) and destroys everything it makes.
    /// </summary>
    [Explicit("renders review images")]
    public class SubBossSceneReviewRender
    {
        const float Dt = 1f / 60f;

        sealed class StandStill : IInputSource
        {
            public void Sample() { }
            public FrameInput Poll(Fighter self) => default;
        }

        static string Dir()
        {
            string dir = Environment.GetEnvironmentVariable("KAGE_REVIEW_DIR");
            if (string.IsNullOrEmpty(dir)) dir = Path.Combine(Application.dataPath, "..", "Temp");
            Directory.CreateDirectory(dir);
            return dir;
        }

        static Camera MakeCamera(Transform parent, Color bg, out CameraRig rig)
        {
            var go = new GameObject("Cam");
            go.transform.SetParent(parent, false);
            var cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = bg;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 100f;
            rig = go.AddComponent<CameraRig>();
            rig.cam = cam;
            return cam;
        }

        static void Write(Camera cam, int w, int h, string path, Action beforeRender = null)
        {
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            rt.Create();
            cam.targetTexture = rt;
            cam.aspect = w / (float)h;
            beforeRender?.Invoke();
            cam.Render();
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            cam.targetTexture = null;
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            rt.Release();
            Object.DestroyImmediate(rt);
        }

        static void KnockOut(Fighter f)
        {
            f.health = 0f;
            typeof(Fighter).GetMethod("KnockOut", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(f, new object[] { new HitInfo { kb = new Vector2(2.5f, 3f) } });
        }

        [Test]
        public void Render_the_kneel_strip()
        {
            Assert.IsFalse(Application.isPlaying, "edit mode only");
            var root = new GameObject("KneelStrip");
            try
            {
                var cam = MakeCamera(root.transform, new Color(0.62f, 0.62f, 0.64f), out var rig);
                var b = new FightBuilder(root.transform, 9, manualClock: true);
                b.AddGround();
                string[] ids = { Kuroe.Id, Garan.Id, Hisame.Id, Shiden.Id, Raikon.Id };
                var foes = new Fighter[ids.Length];
                for (int i = 0; i < ids.Length; i++) foes[i] = b.Spawn(CharacterCatalog.Get(ids[i]), 1, new StandStill());
                var ctx = b.Build();
                ctx.Bounds.Set(-12f, 12f);
                ctx.Begin();
                for (int i = 0; i < ids.Length; i++)
                {
                    foes[i].ResetForRound(-5.2f + i * 2.6f, -1f);
                    foes[i].StoryKneel(null, true);
                }
                for (int i = 0; i < 30; i++) b.Loop.StepHeadless();
                rig.useOverride = true;
                rig.overrideCenter = new Vector2(0f, 1.05f);
                rig.overrideSize = 1.75f;
                rig.Snap();
                Write(cam, 2400, 700, Path.Combine(Dir(), "san142_kneel_strip.png"));
            }
            finally
            {
                Object.DestroyImmediate(root);
                GameFeel.ManualClock = null;
            }
        }

        [TestCase(1, false, "san142_kuroe_at_her_board.png")]
        [TestCase(5, false, "san142_kuroe_turns.png")]
        [TestCase(1, true, "san142_kuroe_kneels.png")]
        [TestCase(5, true, "san142_kuroe_points_to_garan.png")]
        public void Render_a_kuroe_scene_shot(int lineNo, bool after, string file)
        {
            Assert.IsFalse(Application.isPlaying, "edit mode only");
            StoryScripts.Reload();
            const int W = 1920, H = 1080;
            var root = new GameObject("KuroeScene");
            float captureWas = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 30f;
            StoryPortraits portraits = null;
            try
            {
                var save = GameRules.DefaultSave(false);
                var script = StoryScripts.Main;
                portraits = new StoryPortraits(script, id => id == KageCharacter.Id ? KageCharacter.Def(save) : null);
                var cam = MakeCamera(root.transform, Color.black, out var rig);
                var world = new GameObject("World");
                world.transform.SetParent(root.transform, false);
                Assert.IsTrue(BossArena.TryBuildForStage(world.transform, rig, "act1.sub1"));
                var b = new FightBuilder(world.transform, 4242, manualClock: true);
                b.AddGround();
                var kage = b.Spawn(KageCharacter.Def(save), 0, new StandStill());
                var kuroe = b.Spawn(CharacterCatalog.Get(Kuroe.Id), 1, new StandStill());
                var ctx = b.Build();
                ctx.Begin();
                kage.ResetForRound(-1.25f, 1f); kage.BeginFight();
                kuroe.ResetForRound(1.25f, -1f); kuroe.BeginFight();
                b.Loop.StepHeadless();
                var stager = new FightStager(ctx, kage, rig);
                stager.CastCharacters(script);
                stager.OnProp = (prop, state, instant) => { foreach (var p in world.GetComponentsInChildren<StageProp>(true)) if (p.Id == prop) p.SetState(state, instant); };
                stager.OnPose = (f, pose, instant) => { if (pose == StagingCueKind.Kneel) f.StoryKneel(kage, instant); else if (pose == StagingCueKind.Stand) f.ClearStoryPose(); };
                var board = world.GetComponentInChildren<NoticeBoardInk>(true);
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

                var d = new StoryDirector(ctx, script, "act1.sub1", id => after && id == "act1.sub1.before", null, stager);
                d.TitleCardDone();
                if (after)
                {
                    kage.ResetForRound(0.2f, 1f);
                    KnockOut(kuroe);
                    for (int i = 0; i < 120; i++) b.Loop.StepHeadless();
                    d.PlayDone(true);
                }
                Assert.IsTrue(d.SceneRunning);
                void Run(float seconds)
                {
                    for (float t = 0f; t < seconds; t += Dt)
                    {
                        d.Update(Dt);
                        board?.Tick(Dt);
                        b.Loop.StepHeadless();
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
                for (int guard = 0; guard < 800 && count < lineNo; guard++)
                {
                    var v = d.View(InputDeviceKind.Keyboard);
                    if (v.HasValue && v.Value.kind == DialogueKind.Line) d.Advance();
                    Run(0.25f);
                    Count();
                }
                Run(after ? 1.2f : 0.7f);
                var shown = d.View(InputDeviceKind.Keyboard);
                if (shown.HasValue && shown.Value.kind == DialogueKind.Line && !shown.Value.lineDone) { d.Advance(); Run(0.2f); }
                rig.Snap();
                Write(cam, W, H, Path.Combine(Dir(), file), () =>
                {
                    for (int i = 0; i < 20; i++) hud.SetDialogue(d.View(InputDeviceKind.Keyboard), portraits);
                    Canvas.ForceUpdateCanvases();
                });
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
