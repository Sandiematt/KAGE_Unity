using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Kage.Tests
{
    /// <summary>Run through Tools/kage_unity.py with -executeMethod Kage.Tests.TakashiStageReview.Render -quit.</summary>
    public static class TakashiStageReview
    {
        /// <summary>-out writes them somewhere else, to lie beside older ones.</summary>
        static string Dir { get { var a = System.Environment.GetCommandLineArgs(); int i = System.Array.IndexOf(a, "-out"); return i >= 0 && i + 1 < a.Length ? a[i + 1] : "Screenshots/review/act3-takashi"; } }
        const int W = 1600, H = 900;

        static void Save(string name, Texture2D picture)
        {
            File.WriteAllBytes(Path.Combine(Dir, name + ".png"), picture.EncodeToPNG());
            Object.DestroyImmediate(picture);
        }

        public static void Render()
        {
            Directory.CreateDirectory(Dir);
            using var s = new ActTwoGalleryStage("act3.boss");
            var f = s.Enter(Takashi.Id);
            s.Effects = true;
            s.Place(4.2f, phase: 3);
            s.Look(new Vector2(0, 1.45f), 2.45f);
            s.Rig.Snap();
            Debug.Log($"Takashi stage review, sprites {f.Sprites != null}, stance {f.Phases?.Worn}");
            TakashiDomain.Close(f, true);
            TakashiDomain.Open(f);
            var scene = f.transform.parent.Find("Art scene takashi.silence");
            var runner = scene.GetComponents<MonoBehaviour>().First(m => m.GetType().Name == "Runner");
            var Tick = (System.Action<float>)runner.GetType().GetMethod("Tick").CreateDelegate(typeof(System.Action<float>), runner);
            void Cost(string name)
            {
                var meshes = scene.GetComponentsInChildren<MeshFilter>().Where(m => m.GetComponent<Renderer>().enabled).ToArray();
                Debug.Log($"Silence {name}: {meshes.Length} draws, {meshes.Sum(m => m.sharedMesh.vertexCount)} vertices");
            }

            var strip = new Texture2D(2560, 360, TextureFormat.RGB24, false);
            int n = 0;
            foreach (float dt in new[] { .13f, .16f, .21f, .19f })
            {
                Tick(dt);
                var tile = s.Shoot(640, 360);
                strip.SetPixels32(640 * n++, 0, 640, 360, tile.GetPixels32());
                Object.DestroyImmediate(tile);
                Cost("opening");
            }
            strip.Apply();
            Save("stage-opening", strip);
            TakashiDomain.SilenceRing(f, .65f);
            Tick(1.1f);
            TakashiDomain.Ripple(f, f.Pos.x, 1);
            TakashiDomain.Ripple(f, s.Hero.Pos.x, .8f);
            Tick(.36f);
            Cost("void");
            Save("stage-void", s.Shoot(W, H));
            for (int i = 0; i < 5; i++) Tick(1f / 60);
            long bytes = System.GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 20; i++) Tick(1f / 60);
            Debug.Log($"Silence 20 steady ticks allocated {System.GC.GetAllocatedBytesForCurrentThread() - bytes} bytes");
            TakashiDomain.Monochrome(f, true);
            Tick(.18f);
            Save("stage-monochrome", s.Shoot(W, H));
            TakashiDomain.Monochrome(f, false);
            TakashiDomain.Crack(f);
            Tick(.25f);
            Cost("crack");
            Save("stage-crack", s.Shoot(W, H));
            Tick(3f);
            using (var hud = new KageGalleryHud(s.Fight, () => s.Hero, () => f, s.Shoot, s.Rig.cam, W, H))
            {
                Texture2D Show(string method, int frames, params object[] args)
                {
                    Object.DestroyImmediate(hud.Over(s.Shoot(W, H)));
                    typeof(Hud).GetMethod(method, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(hud.Hud, args);
                    for (int i = 0; i < frames; i++) hud.Tick();
                    var picture = hud.Over(s.Shoot(W, H));
                    for (int i = frames; i < 86; i++) hud.Tick();
                    return picture;
                }
                void Pair(string name, Texture2D first, Texture2D last)
                {
                    var both = new Texture2D(W, H * 2, TextureFormat.RGB24, false);
                    both.SetPixels32(0, H, W, H, first.GetPixels32());
                    both.SetPixels32(0, 0, W, H, last.GetPixels32());
                    both.Apply();
                    Object.DestroyImmediate(first);
                    Object.DestroyImmediate(last);
                    Save("screen-" + name, both);
                }
                Pair("invocation", Show("DomainInvocation", 15, 1.1f), Show("DomainInvocation", 39, 1.1f));
                Pair("rage", Show("TakashiRageWarning", 13, .5f), Show("TakashiRageWord", 17, "ECLIPSE"));
                Save("screen-erased", Show("EraseScreen", 27, s.Hero.Pos + Vector2.up * 1.2f, 1f));
                Object.DestroyImmediate(Show("SilenceBreaks", 12, f.Pos));
                Object.DestroyImmediate(Show("NegativeFrames", 2, 3));
            }
            TakashiDomain.Close(f, true);
            Look(s, 0, "martial", TakashiAbilities.GateKicker, 1.61f, 18);
            Look(s, 1, "flow", TakashiAbilities.RisingCut, 3.25f, 24);
            Look(s, 3, "domain", TakashiAbilities.RisingSun, 3.25f, 24);
            foreach (var note in ActTwoGalleryStage.Notes) Debug.LogWarning(note);
        }

        static void Look(ActTwoGalleryStage s, int phase, string name, string move, float apart, int frame)
        {
            var f = s.Foe;
            s.Place(apart, phase: phase);
            s.Look(new Vector2(0, 1.35f), 1.81f);
            s.Rig.Snap();
            if (phase == 3) TakashiDomain.Open(f, true);
            f.StartMove(AbilityCatalog.Get(move).move);
            for (int i = 0; i < 60 && f.MoveTime < frame; i++) s.Step();
            for (int i = 0; i < (phase == 0 ? 4 : 1); i++) s.Step();
            Debug.Log($"Takashi {name} {f.move?.id} {f.MoveTime} frame");
            Save("look-" + name, s.Shoot(W, H));
            TakashiDomain.Close(f, true);
        }
    }
}
