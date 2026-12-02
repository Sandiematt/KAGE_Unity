using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// Review sheets of Raikon's close-quarters set (docs/raikon-ascendant-vfx.md, "Close-quarters set"). In a headless fight Kage stands 1 m off and
    /// guards, and Raikon plays Kesa-Giri, Pommel Check → Front Kick and Tsuba Press (→ Overhead Cleave) in each phase. Each blow's close cue is played into
    /// a scratch <see cref="Vfx"/> that is ticked by hand, because <see cref="EffectCues.Play"/> draws nothing in edit mode. Each sheet has one row per blow
    /// and one column per frame after the blow's first active frame (<see cref="Offsets"/>). His trail, RaikonStorm's arcs and the aura need Play mode
    /// and are not drawn: the sheets show the new set alone, on his real poses. Explicit: run it on purpose; it writes PNGs to <c>KAGE_REVIEW_DIR</c>,
    /// else the project's Temp/raikon-close. Edit mode only.
    /// </summary>
    [Explicit("renders review sheets")]
    public class RaikonCloseQuartersReviewRender
    {
        static readonly int[] Offsets = { 0, 2, 4, 7, 10, 14, 19, 25 };
        const int TileW = 360, TileH = 300;
        const BindingFlags Any = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

        [Test]
        public void Render_the_close_quarters_sheets()
        {
            Assert.IsFalse(Application.isPlaying, "edit mode only");
            string dir = System.Environment.GetEnvironmentVariable("KAGE_REVIEW_DIR");
            if (string.IsNullOrEmpty(dir)) dir = Path.Combine(Application.dataPath, "..", "Temp", "raikon-close");
            Directory.CreateDirectory(dir);
            CharacterCatalog.Get(Raikon.Id);
            Color dark = new(0.06f, 0.05f, 0.07f, 1f), bright = new(0.62f, 0.62f, 0.66f, 1f);
            for (int phase = 0; phase < 3; phase++)
            {
                int p = phase;
                Sheet(Path.Combine(dir, $"p{phase + 1}_kesa.png"), phase, () => p >= 1 ? RaikonAscendant.KesaGiriStorm : RaikonAscendant.KesaGiri, dark);
                Sheet(Path.Combine(dir, $"p{phase + 1}_pommel_kick.png"), phase, () => RaikonAscendant.PommelKick, dark);
                Sheet(Path.Combine(dir, $"p{phase + 1}_tsuba.png"), phase, () => p >= 1 ? RaikonAscendant.TsubaPressStorm : RaikonAscendant.TsubaPress, dark);
            }
            Sheet(Path.Combine(dir, "p1_kesa_bright.png"), 0, () => RaikonAscendant.KesaGiri, bright);
            Debug.Log("[raikon close] wrote sheets to " + dir);
        }

        static void Sheet(string path, int phase, System.Func<MoveDef> pick, Color bg)
        {
            var root = new GameObject("RaikonCloseReview");
            var simMode = Physics2D.simulationMode;
            CueObserver obs = null;
            var tiles = new List<(int row, int col, Texture2D tex)>();
            RenderTexture rt = null;
            try
            {
                var b = new FightBuilder(root.transform, 4242, manualClock: true);
                b.AddGround();
                var kageIn = new ScriptedInput();
                kageIn.Add(600, buttons: "G");
                var kage = b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, kageIn);
                var raikon = b.Spawn(CharacterCatalog.Get(Raikon.Id), 1, new ScriptedInput());
                var ctx = b.Build();
                ctx.Begin();
                kage.ResetForRound(-0.5f, 1f); kage.BeginFight();
                raikon.ResetForRound(0.5f, -1f); raikon.BeginFight();
                b.Loop.StepHeadless();
                raikon.Phases.JumpTo(phase);

                var vgo = new GameObject("ReviewVfx");
                vgo.transform.SetParent(root.transform, false);
                var v = vgo.AddComponent<Vfx>();
                typeof(Vfx).GetMethod("Awake", Any).Invoke(v, null);
                Vfx.I = v;

                var onsets = new List<int>();
                int frame = 0;
                obs = (string id, Vector2 pos, in CueArgs a) =>
                {
                    if (a.owner != raikon) return;
                    if (id == RaikonAscendant.CloseCutCue) RaikonAscendant.PlayCloseCut(pos, a);
                    else if (id == RaikonAscendant.CloseKickCue) RaikonAscendant.PlayCloseKick(pos, a);
                    else if (id == RaikonAscendant.CloseRamCue) RaikonAscendant.PlayCloseRam(pos, a);
                    else return;
                    onsets.Add(frame);
                };
                EffectCues.Played += obs;

                var camGo = new GameObject("ReviewCamera");
                camGo.transform.SetParent(root.transform, false);
                var cam = camGo.AddComponent<Camera>();
                cam.orthographic = true;
                cam.aspect = TileW / (float)TileH;
                cam.orthographicSize = 1.35f;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = bg;
                rt = new RenderTexture(TileW, TileH, 24);
                cam.targetTexture = rt;

                var m = pick();
                raikon.QueueForcedMove(m);
                for (frame = 0; frame < 200; frame++)
                {
                    b.Loop.StepHeadless();
                    kage.health = kage.maxHealth; raikon.health = raikon.maxHealth;
                    Tick(v, 1f / 60f);
                    for (int row = 0; row < onsets.Count; row++)
                    {
                        int col = System.Array.IndexOf(Offsets, frame - onsets[row]);
                        if (col < 0) continue;
                        float mid = (kage.Pos.x + raikon.Pos.x) * 0.5f;
                        cam.transform.position = new Vector3(mid, 1.15f, -10f);
                        cam.Render();
                        RenderTexture.active = rt;
                        var tex = new Texture2D(TileW, TileH, TextureFormat.RGB24, false);
                        tex.ReadPixels(new Rect(0, 0, TileW, TileH), 0, 0);
                        tex.Apply();
                        RenderTexture.active = null;
                        tiles.Add((row, col, tex));
                    }
                    if (!raikon.IsAttacking && onsets.Count > 0 && frame - onsets[^1] > Offsets[^1]) break;
                }
                Assert.IsNotEmpty(onsets, "a close cue played");

                int rows = onsets.Count, cols = Offsets.Length;
                var sheet = new Texture2D(cols * TileW, rows * TileH, TextureFormat.RGB24, false);
                var fill = new Color[cols * TileW * rows * TileH];
                for (int i = 0; i < fill.Length; i++) fill[i] = Color.black;
                sheet.SetPixels(fill);
                foreach (var (row, col, tex) in tiles) sheet.SetPixels(col * TileW, (rows - 1 - row) * TileH, TileW, TileH, tex.GetPixels());
                sheet.Apply();
                File.WriteAllBytes(path, sheet.EncodeToPNG());
                Object.DestroyImmediate(sheet);
                cam.targetTexture = null;
            }
            finally
            {
                if (obs != null) EffectCues.Played -= obs;
                foreach (var t in tiles) Object.DestroyImmediate(t.tex);
                if (rt != null) Object.DestroyImmediate(rt);
                Object.DestroyImmediate(root);
                Vfx.I = null;
                GameFeel.ManualClock = null;
                Physics2D.simulationMode = simMode;
            }
        }

        /// <summary>One frame of <see cref="Vfx"/> by hand (its Update needs Play mode): every live effect's clock and Tick, the expired destroyed at once, the particles simulated.</summary>
        static void Tick(Vfx v, float dt)
        {
            var live = (IList)typeof(Vfx).GetField("_live", Any).GetValue(v);
            var fxType = typeof(Vfx).GetNestedType("Fx", BindingFlags.NonPublic);
            FieldInfo tF = fxType.GetField("t"), lifeF = fxType.GetField("life"), goF = fxType.GetField("go");
            for (int i = live.Count - 1; i >= 0; i--)
            {
                if (i >= live.Count) continue;
                var fx = live[i];
                float t = (float)tF.GetValue(fx) + dt, life = (float)lifeF.GetValue(fx);
                tF.SetValue(fx, t);
                if (t >= life)
                {
                    var go = (GameObject)goF.GetValue(fx);
                    live.RemoveAt(i);
                    if (go != null) Object.DestroyImmediate(go);
                    else fx.GetType().GetMethod("Kill", Any).Invoke(fx, null);       // a delayed call (Vfx.After) runs when it expires
                    continue;
                }
                fx.GetType().GetMethod("Tick", Any).Invoke(fx, new object[] { t / life });
            }
            foreach (var ps in v.GetComponentsInChildren<ParticleSystem>()) ps.Simulate(dt, false, false, false);
        }
    }
}
