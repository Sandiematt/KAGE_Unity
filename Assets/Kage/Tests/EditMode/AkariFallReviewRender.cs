using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// Review sheet of Akari's falls: one row per blow (a launch, a knockdown, a sweep, a knock-out), one column every few frames from the blow
    /// through the flight, the landing, the lie and the get-up, her real PSB painting on a plain street with a floor line. Kage's own fall from the
    /// launch is the last row, for comparison. Each frame's state, the painted body's lowest point over the floor and her hips' and chest's turn go
    /// to falls.txt. Explicit: it writes to <c>KAGE_REVIEW_DIR</c>, else the project's Temp/akari-falls.
    /// </summary>
    [Explicit("renders Akari's fall review sheet")]
    public class AkariFallReviewRender
    {
        const int TileW = 300, TileH = 240, Every = 5, Columns = 24;
        static readonly Color Street = new(0.235f, 0.2f, 0.31f, 1f), Pavement = new(0.13f, 0.115f, 0.165f, 1f);
        static readonly string[] Body = { "Torso_Full", "Head", "Leg_Near_Upper", "Leg_Near_Lower", "Boot_Near", "Leg_Far_Upper", "Leg_Far_Lower", "Boot_Far" };

        sealed class Case
        {
            public string name;
            public HitWindow w;
            public bool ko, kage;
        }

        [Test]
        public void Render_her_falls()
        {
            string dir = System.Environment.GetEnvironmentVariable("KAGE_REVIEW_DIR");
            if (string.IsNullOrEmpty(dir)) dir = Path.Combine(Application.dataPath, "..", "Temp", "akari-falls");
            Directory.CreateDirectory(dir);
            CharacterCatalog.Get(Akari.Id);
            AkariFight.Register();
            var cases = new[]
            {
                new Case { name = "launch", w = new HitWindow { dmg = 1, level = HitLevel.Mid, stun = 20, kb = new Vector2(2.5f, 5.5f), launch = true } },
                new Case { name = "knockdown", w = new HitWindow { dmg = 1, level = HitLevel.Mid, stun = 20, kb = new Vector2(3.2f, 2.2f), knockdown = true, heavy = true } },
                new Case { name = "sweep", w = new HitWindow { dmg = 1, level = HitLevel.Low, stun = 20, kb = new Vector2(2.6f, 0.3f), knockdown = true } },
                new Case { name = "knock-out", w = new HitWindow { dmg = 30, level = HitLevel.Mid, stun = 12, kb = new Vector2(2.6f, 2.2f) }, ko = true },
                new Case { name = "Kage launched (reference)", w = new HitWindow { dmg = 1, level = HitLevel.Mid, stun = 20, kb = new Vector2(2.5f, 5.5f), launch = true }, kage = true },
            };
            var log = new StringBuilder();
            var tiles = new List<(int row, int col, Texture2D tex)>();
            try
            {
                for (int r = 0; r < cases.Length; r++) RenderRow(cases[r], r, tiles, log);
                var sheet = new Texture2D(Columns * TileW, cases.Length * TileH, TextureFormat.RGB24, false);
                var fill = Enumerable.Repeat(Color.black, Columns * TileW * cases.Length * TileH).ToArray();
                sheet.SetPixels(fill);
                foreach (var (row, col, tex) in tiles) sheet.SetPixels(col * TileW, (cases.Length - 1 - row) * TileH, TileW, TileH, tex.GetPixels());
                sheet.Apply();
                File.WriteAllBytes(Path.Combine(dir, "falls.png"), sheet.EncodeToPNG());
                Object.DestroyImmediate(sheet);
            }
            finally
            {
                foreach (var t in tiles) Object.DestroyImmediate(t.tex);
            }
            File.WriteAllText(Path.Combine(dir, "falls.txt"), log.ToString());
        }

        static float Bottom(MeshRenderer r) => r.bounds.min.y;

        static void RenderRow(Case c, int row, List<(int row, int col, Texture2D tex)> tiles, StringBuilder log)
        {
            var root = new GameObject("Akari fall review");
            var previousMode = Physics2D.simulationMode;
            var previousClock = GameFeel.ManualClock;
            RenderTexture rt = null;
            try
            {
                var fight = new FightBuilder(root.transform, 4242 + row, manualClock: true);
                fight.AddGround();
                var akari = fight.Spawn(CharacterCatalog.Get(Akari.Id), 1, new ScriptedInput());
                var kage = fight.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, new ScriptedInput());
                var context = fight.Build(); context.SimulateVisuals = true; context.Begin();
                akari.ResetForRound(1.2f, -1); akari.BeginFight();
                kage.ResetForRound(-1.2f, 1); kage.BeginFight();
                void Step(int frames) { for (int i = 0; i < frames; i++) fight.Loop.StepHeadless(); }
                Step(30);

                Fighter victim = c.kage ? kage : akari, attacker = c.kage ? akari : kage;
                if (c.ko) victim.health = 1f;
                victim.ReceiveHit(new HitInfo { attacker = attacker, w = c.w, dmg = c.w.dmg,
                    kb = new Vector2(c.w.kb.x * Mathf.Sign(victim.Pos.x - attacker.Pos.x), c.w.kb.y), contact = victim.Pos + Vector2.up, moveId = "test", window = -1 });
                log.AppendLine($"{c.name}: after the blow {victim.state}");

                var street = new Ribbon("Pavement", root.transform, MeshKit.Alpha, -1250);
                street.Begin();
                street.Add(new Vector2(-30f, 0f), new Vector2(-30f, -6f), Pavement, Pavement);
                street.Add(new Vector2(30f, 0f), new Vector2(30f, -6f), Pavement, Pavement);
                street.End();
                var camGo = new GameObject("ReviewCamera");
                camGo.transform.SetParent(root.transform, false);
                var cam = camGo.AddComponent<Camera>();
                cam.orthographic = true;
                cam.aspect = TileW / (float)TileH;
                cam.orthographicSize = 1.5f;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Street;
                rt = new RenderTexture(TileW, TileH, 24) { antiAliasing = 4 };
                cam.targetTexture = rt;

                var rs = victim.rig.Renderers.GroupBy(r => r.name).ToDictionary(g => g.Key, g => g.First());
                for (int frame = 0; frame < Columns * Every; frame++)
                {
                    Step(1);
                    if (!c.ko) victim.health = Mathf.Max(victim.health, victim.maxHealth * 0.5f);
                    if (frame % Every != 0) continue;
                    float ground = victim.rig.groundY;
                    string low = "";
                    if (!c.kage)
                    {
                        var lows = Body.Where(rs.ContainsKey).Select(n => (n, h: Bottom(rs[n]) - ground)).OrderBy(t => t.h).ToArray();
                        low = string.Join(" ", lows.Take(3).Select(t => $"{t.n}:{t.h:F3}")) + $"  torso {Bottom(rs["Torso_Full"]) - ground:F3}";
                        if (victim.rig.Painting is AkariPsbMotion paint)
                        {
                            Transform ph = paint.PaintNode("Hips"), pc = paint.PaintNode("Chest"), pd = paint.PaintNode("Head");
                            low += $"  paint hips {ph.position.y - ground:F2}@{ph.eulerAngles.z:F0} chest {pc.position.y - ground:F2}@{pc.eulerAngles.z:F0} head {pd.position.y - ground:F2}@{pd.eulerAngles.z:F0}"
                                + $" head bounds {rs["Head"].bounds.min.y - ground:F2}..{rs["Head"].bounds.max.y - ground:F2} x {rs["Head"].bounds.min.x - victim.Pos.x:F2}..{rs["Head"].bounds.max.x - victim.Pos.x:F2}"
                                + $" torso x {rs["Torso_Full"].bounds.min.x - victim.Pos.x:F2}..{rs["Torso_Full"].bounds.max.x - victim.Pos.x:F2}";
                        }
                    }
                    float hipsTurn = victim.rig.Bone(B.Hips).eulerAngles.z, chestTurn = victim.rig.Bone(B.Chest).eulerAngles.z;
                    log.AppendLine($"  f{frame,3} {victim.state,-9} hips y {victim.rig.Bone(B.Hips).position.y - ground:F3} hips {hipsTurn:F0} chest-hips {Mathf.DeltaAngle(hipsTurn, chestTurn):F0} ragdoll {(victim.FallBody(B.Hips) != null ? "y" : "n")}  lowest {low}");
                    cam.transform.position = new Vector3(victim.Pos.x, 1.05f, -10f);
                    cam.Render();
                    RenderTexture.active = rt;
                    var tex = new Texture2D(TileW, TileH, TextureFormat.RGB24, false);
                    tex.ReadPixels(new Rect(0, 0, TileW, TileH), 0, 0);
                    tex.Apply();
                    RenderTexture.active = null;
                    tiles.Add((row, frame / Every, tex));
                }
                cam.targetTexture = null;
            }
            finally
            {
                if (rt != null) Object.DestroyImmediate(rt);
                Object.DestroyImmediate(root);
                Physics2D.simulationMode = previousMode;
                GameFeel.ManualClock = previousClock;
            }
        }
    }
}
