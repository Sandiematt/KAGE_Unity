using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Kage.CombatLab.Editor
{
    /// <summary>
    /// Pictures of the Prototype's strokes and impacts from its own scene, stepped at exact frames without Play mode: to lay beside the game's
    /// (KageInkReviewRender), and to compare before and after a change to the code they share. Written to KAGE_REVIEW_DIR, else Logs/sprites/prototype-ink.
    /// </summary>
    [Explicit("Renders the Prototype's ink. Requires a graphics device.")]
    public sealed class PrototypeInkRender
    {
        const int W = 960, H = 540;
        const BindingFlags Any = BindingFlags.Instance | BindingFlags.NonPublic;

        static object Call(object on, string method, params object[] args) => on.GetType().GetMethod(method, Any).Invoke(on, args);
        static void Set(object on, string field, object value) => on.GetType().GetField(field, Any).SetValue(on, value);
        static object Get(object on, string field) => on.GetType().GetField(field, Any).GetValue(on);

        [Test]
        public void Render()
        {
            string dir = System.Environment.GetEnvironmentVariable("KAGE_REVIEW_DIR");
            if (string.IsNullOrEmpty(dir)) dir = Path.Combine(Application.dataPath, "..", "Logs", "sprites", "prototype-ink");
            Directory.CreateDirectory(dir);
            var active = RenderTexture.active;
            var rt = new RenderTexture(W, H, 24) { antiAliasing = 4 };
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Prototype.unity", OpenSceneMode.Additive);
            try
            {
                CombatArena arena = null;
                foreach (var root in scene.GetRootGameObjects()) if (!arena) arena = root.GetComponentInChildren<CombatArena>(true);
                var cam = arena.effects.view;
                Call(arena, "Awake");
                arena.effects.Aim(null);            // the white flash counts Unity's frames, which stand still here
                cam.targetTexture = rt;

                void Tick(int frames) { for (int i = 0; i < frames; i++) Call(arena, "Tick", 1f / 60, 0); }
                void Take(string name)
                {
                    cam.Render();
                    RenderTexture.active = rt;
                    var shot = new Texture2D(W, H, TextureFormat.RGB24, false);
                    shot.ReadPixels(new Rect(0, 0, W, H), 0, 0);
                    File.WriteAllBytes(Path.Combine(dir, name + ".png"), shot.EncodeToPNG());
                    Object.DestroyImmediate(shot);
                }

                foreach (string id in new[] { "LightCut1", "LightCut2", "LightCut3", "HeavyOverhead", "Thrust", "SlideSlash", "LowSweepSpin",
                             "SpinSlashHigh", "AirDiveSlash", "SwordFlurry", "HighKick", "FrontKick", "SpinKick", "PalmStrike1", "ShadowPalmBurst" })
                {
                    Call(arena, "Warp", -1.1f);
                    if (id == "AirDiveSlash") Set(arena, "y", 1.4f);
                    Call(arena, "Begin", id, 1);
                    int waited = 0;
                    while (!(bool)Get(arena, "live") && waited++ < 120) Tick(1);
                    Assert.IsTrue(arena.effects.StrokeVisible, id);
                    Tick(1); Take(id + "-1");
                    Tick(3); Take(id + "-2");
                    Tick(8); Take(id + "-3");
                }

                Call(arena, "Warp", -1.1f);
                Call(arena, "Receive", 0f, 6f);
                Tick(1); Take("Parry-1"); Tick(3); Take("Parry-2");
                Call(arena, "Warp", -1.1f);
                Set(arena, "guardHeld", true);
                Call(arena, "Begin", SpriteClips.Block, 1);
                Tick(20);
                Call(arena, "Receive", 9f, 6f);
                Tick(1); Take("Guard-1"); Tick(3); Take("Guard-2");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
                RenderTexture.active = active;
                rt.Release();
                Object.DestroyImmediate(rt);
            }
        }
    }
}
