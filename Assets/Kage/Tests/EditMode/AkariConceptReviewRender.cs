using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// Review sheets of Akari's concept pass (docs/akari-fans-combat.md, "Concept pass"): one sheet per concept image, one row per move, one column
    /// per sampled frame of that move. Each row is a fresh headless fight on a violet street (Kage stands and does nothing, Akari plays the forced
    /// move); her cues are drawn into a scratch <see cref="Vfx"/> ticked by hand (<see cref="EffectCues.Play"/> draws nothing in edit mode), her
    /// standing aura is stepped by hand, and the camera renders each sampled frame. Her fan trails need Play mode and are not drawn (the rim
    /// crescents are). Explicit: run it on purpose; it writes PNGs and rows.txt to <c>KAGE_REVIEW_DIR</c>, else the project's Temp/akari-concept.
    /// </summary>
    [Explicit("renders Akari's concept-pass review sheets")]
    public class AkariConceptReviewRender
    {
        const int TileW = 420, TileH = 300;
        const BindingFlags Any = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        static readonly Color Street = new(0.235f, 0.2f, 0.31f, 1f), Pavement = new(0.13f, 0.115f, 0.165f, 1f);

        sealed class Row
        {
            public string name;
            public int phase;
            public System.Func<MoveDef> move;
            public int[] frames;
            public float gap = 1.7f, size = 1.9f, camY = 1.55f;
            /// <summary>Frame her eye in close-up (size is then the half-height of the view round it).</summary>
            public bool eye;
        }

        [Test]
        public void Render_the_mask()
        {
            string dir = System.Environment.GetEnvironmentVariable("KAGE_REVIEW_DIR");
            if (string.IsNullOrEmpty(dir)) dir = Path.Combine(Application.dataPath, "..", "Temp", "akari-concept");
            Directory.CreateDirectory(dir);
            CharacterCatalog.Get(Akari.Id);
            AkariFight.Register();
            var log = new StringBuilder();
            var rows = new Row[4];
            for (int p = 0; p < rows.Length; p++)
                rows[p] = new Row { name = AkariFight.PhaseNames[p], phase = p, move = () => AkariFight.TwinFang,
                    frames = new[] { 0, 22, 26, 33, 44, 49, 60 }, size = 2.14f, camY = 1.82f };
            Sheet(dir, "mask", log, rows);
            Sheet(dir, "ritual", log, new[]
            {
                new Row { name = "Demon shift", phase = 2, move = () => AkariFight.ShiftIII,
                    frames = new[] { 8, 22, 32, 44, 60 }, size = 2.3f, camY = 2f },
                new Row { name = "Requiem", phase = 3, move = () => AkariFight.Requiem,
                    frames = new[] { 40, 90, 140, 300, 460 }, size = 2.8f, camY = 2.45f }
            });
            File.WriteAllText(Path.Combine(dir, "mask.txt"), log.ToString());
            var shots = new List<(int row, int col, Texture2D tex)>();
            try
            {
                RenderRow(new Row { phase = 2, gap = 2.5f, size = 2.18f, camY = 1.78f,
                    move = () => AkariFight.TwinFang, frames = new[] { 0, 22, 49 } }, 2, shots, city: true);
                foreach (var shot in shots)
                    File.WriteAllBytes(Path.Combine(dir, $"city_{shot.col}.png"), shot.tex.EncodeToPNG());
            }
            finally
            {
                foreach (var shot in shots) Object.DestroyImmediate(shot.tex);
            }
        }

        [Test]
        public void Render_attack_progression()
        {
            string dir = Path.Combine(Application.dataPath, "..", "Temp", "akari-concept");
            Directory.CreateDirectory(dir);
            CharacterCatalog.Get(Akari.Id);
            AkariFight.Register();
            var rows = new Row[4];
            for (int p = 0; p < rows.Length; p++)
                rows[p] = new Row { name = AkariFight.PhaseNames[p], phase = p, move = () => AkariFight.TwinFang,
                    frames = new[] { 22, 26, 29, 33, 41, 44 } };
            var log = new StringBuilder();
            Sheet(dir, "attack_progression", log, rows);
            Sheet(dir, "requiem_mirrors", log, new[] { new Row { name = "Requiem mirrors", phase = 3, move = () => AkariFight.Requiem,
                frames = new[] { 68, 81, 98, 111, 128, 141 }, size = 2.75f, camY = 1.8f } });
            File.WriteAllText(Path.Combine(dir, "attack_progression.txt"), log.ToString());
        }

        [Test]
        public void Render_the_concept_sheets()
        {
            Assert.IsFalse(Application.isPlaying, "edit mode only");
            string dir = System.Environment.GetEnvironmentVariable("KAGE_REVIEW_DIR");
            if (string.IsNullOrEmpty(dir)) dir = Path.Combine(Application.dataPath, "..", "Temp", "akari-concept");
            Directory.CreateDirectory(dir);
            CharacterCatalog.Get(Akari.Id);
            AkariFight.Register();
            var log = new StringBuilder();

            Sheet(dir, "1_silent_assassin", log, new[]
            {
                new Row { name = "idle aura", phase = 0, move = null, frames = new[] { 0, 20, 40 } },
                new Row { name = "Twin Blossom", phase = 0, move = () => AkariFight.TwinFang, frames = new[] { 14, 22, 26, 29, 33, 41, 44, 50 } },
                new Row { name = "Blossom Cut (fan1)", phase = 0, move = () => AkariFight.Fan1, frames = new[] { 0, 2, 3, 5, 7, 10, 13 } },
                new Row { name = "Smoke Step", phase = 0, move = () => AkariFight.SmokeStep[0], frames = new[] { 6, 20, 22, 24, 30, 36, 50, 53 }, gap = 2.6f },
                new Row { name = "Returning Bloom", phase = 0, move = () => AkariFight.ReturningBloom, frames = new[] { 28, 31, 36, 44, 56, 66, 74, 80 }, gap = 3.2f, size = 2.2f },
                new Row { name = "Poison Petals", phase = 0, move = () => AkariFight.PoisonKunai[0], frames = new[] { 20, 23, 27, 32, 40 }, gap = 3.2f },
                new Row { name = "Blink", phase = 0, move = () => AkariFight.Blink[0], frames = new[] { 10, 18, 22, 26, 30, 34, 40 }, gap = 2.4f },
            });
            Sheet(dir, "2_crimson_petal", log, new[]
            {
                new Row { name = "idle aura", phase = 1, move = null, frames = new[] { 0, 20, 40 }, size = 2.2f, camY = 1.7f },
                new Row { name = "Crimson Petal shift", phase = 1, move = () => AkariFight.ShiftII, frames = new[] { 2, 10, 20, 30, 40, 52, 66 }, size = 2.2f, camY = 1.9f },
                new Row { name = "Petal Storm", phase = 1, move = () => AkariFight.PetalStorm[1], frames = new[] { 20, 36, 60, 80, 86, 100, 120 }, gap = 2.4f, size = 2.4f, camY = 1.9f },
                new Row { name = "Petal Burst", phase = 1, move = () => AkariFight.PetalBurst[1], frames = new[] { 40, 90, 120, 160, 200, 260, 300, 330 }, gap = 2.4f, size = 2.4f, camY = 1.7f },
                new Row { name = "Falling Petal", phase = 1, move = () => AkariFight.AerialDive, frames = new[] { 30, 55, 68, 75, 80, 84, 92 }, gap = 2.2f, size = 2.3f, camY = 2f },
                new Row { name = "Withered Bloom", phase = 1, move = () => AkariFight.PoisonTrap, frames = new[] { 24, 30, 45, 60, 70, 90, 130 }, gap = 2.2f },
                new Row { name = "Lotus Prison", phase = 1, move = () => AkariFight.LotusBind, frames = new[] { 20, 30, 38, 44, 60, 100, 160 }, gap = 2.6f },
            });
            Sheet(dir, "3_demon_of_petals", log, new[]
            {
                new Row { name = "idle aura", phase = 2, move = null, frames = new[] { 0, 20, 40 }, size = 2.2f, camY = 1.7f },
                new Row { name = "angry eyes", phase = 2, move = () => AkariFight.PetalCross, frames = new[] { 0, 20, 34, 44, 50 }, size = 0.32f, eye = true },
                new Row { name = "Demon of Petals shift", phase = 2, move = () => AkariFight.ShiftIII, frames = new[] { 2, 12, 24, 36, 48, 60 }, size = 2.2f, camY = 1.9f },
                new Row { name = "Mirror of Petals", phase = 2, move = () => AkariFight.MirrorClones, frames = new[] { 31, 45, 70, 90, 100, 110, 130 }, gap = 2.6f, size = 2.4f },
                new Row { name = "Petal Cross", phase = 2, move = () => AkariFight.PetalCross, frames = new[] { 12, 30, 43, 46, 50, 54, 58, 66 }, gap = 2.6f },
                new Row { name = "Phantom Dash", phase = 2, move = () => AkariFight.PhantomDash, frames = new[] { 20, 30, 33, 36, 50, 63, 66 }, gap = 2.2f, size = 2.2f },
                new Row { name = "Thousand Cuts", phase = 2, move = () => AkariFight.ThousandCuts, frames = new[] { 20, 25, 30, 35, 40, 64, 67, 72 }, gap = 1.6f },
                new Row { name = "Petal Tornado", phase = 2, move = () => AkariFight.PetalTornado, frames = new[] { 20, 36, 50, 70, 100, 140 }, gap = 3.2f, size = 2.6f, camY = 2.2f },
            });
            Sheet(dir, "4_requiem", log, new[]
            {
                new Row { name = "idle aura", phase = 3, move = null, frames = new[] { 0, 20, 40 }, size = 2.4f, camY = 1.8f },
                new Row { name = "angry eyes + tear", phase = 3, move = () => AkariFight.Requiem, frames = new[] { 2, 40, 90, 130 }, size = 0.32f, eye = true },
                new Row { name = "Requiem tell + halo", phase = 3, move = () => AkariFight.Requiem, frames = new[] { 2, 16, 30, 46, 70, 100, 130 }, size = 2.5f, camY = 2.1f },
                new Row { name = "Requiem storm field", phase = 3, move = () => AkariFight.Requiem, frames = new[] { 200, 212, 230, 260, 300, 350 }, size = 3.2f, camY = 2.2f, gap = 2f },
                new Row { name = "Requiem end + punish window", phase = 3, move = () => AkariFight.Requiem, frames = new[] { 352, 360, 372, 390, 420, 440 }, size = 2.5f, camY = 2.1f },
            });
            File.WriteAllText(Path.Combine(dir, "rows.txt"), log.ToString());
            Debug.Log("[akari concept] wrote sheets to " + dir);
        }

        static void Sheet(string dir, string name, StringBuilder log, Row[] rows)
        {
            var tiles = new List<(int row, int col, Texture2D tex)>();
            int cols = 0;
            log.AppendLine(name + ".png");
            try
            {
                for (int r = 0; r < rows.Length; r++)
                {
                    cols = Mathf.Max(cols, rows[r].frames.Length);
                    string cues = RenderRow(rows[r], r, tiles);
                    log.AppendLine($"  row {r + 1}: {rows[r].name}  frames {string.Join(",", rows[r].frames)}  cues: {cues}");
                }
                var sheet = new Texture2D(cols * TileW, rows.Length * TileH, TextureFormat.RGB24, false);
                var fill = new Color[cols * TileW * rows.Length * TileH];
                for (int i = 0; i < fill.Length; i++) fill[i] = Color.black;
                sheet.SetPixels(fill);
                foreach (var (row, col, tex) in tiles) sheet.SetPixels(col * TileW, (rows.Length - 1 - row) * TileH, TileW, TileH, tex.GetPixels());
                sheet.Apply();
                File.WriteAllBytes(Path.Combine(dir, name + ".png"), sheet.EncodeToPNG());
                Object.DestroyImmediate(sheet);
            }
            finally
            {
                foreach (var t in tiles) Object.DestroyImmediate(t.tex);
            }
        }

        /// <summary>One row: a fresh fight, the move forced on her, a tile for each sampled frame. Returns the cues her move played (for rows.txt).</summary>
        static string RenderRow(Row row, int rowIndex, List<(int row, int col, Texture2D tex)> tiles, bool city = false)
        {
            var root = new GameObject("AkariConceptReview");
            var simMode = Physics2D.simulationMode;
            CueObserver obs = null;
            RenderTexture rt = null;
            var seen = new List<string>();
            try
            {
                var b = new FightBuilder(root.transform, 5150 + rowIndex, manualClock: true);
                b.AddGround();
                var kage = b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, new ScriptedInput());
                var akari = b.Spawn(CharacterCatalog.Get(Akari.Id), 1, new ScriptedInput());
                var ctx = b.Build();
                ctx.Begin();
                kage.ResetForRound(-row.gap * 0.5f, 1f); kage.BeginFight();
                akari.ResetForRound(row.gap * 0.5f, -1f); akari.BeginFight();
                b.Loop.StepHeadless();
                akari.Phases.JumpTo(row.phase);

                var vgo = new GameObject("ReviewVfx");
                vgo.transform.SetParent(root.transform, false);
                var v = vgo.AddComponent<Vfx>();
                typeof(Vfx).GetMethod("Awake", Any).Invoke(v, null);
                Vfx.I = v;
                var aura = AkariAura.Attach(akari, row.phase);
                // The manual fight resolves contact but skips its presentation.
                akari.onHit += (attacker, victim, hit, result) =>
                {
                    if (result != HitResult.Hit || hit.origin != HitOrigin.Melee) return;
                    Vector2 dir = hit.swingDir.sqrMagnitude > 1e-8f ? hit.swingDir.normalized : Vector2.right * attacker.facing;
                    attacker.Look?.Hit(attacker, hit.contact, dir, hit.w, hit.crit);
                };

                obs = (string id, Vector2 pos, in CueArgs a) =>
                {
                    var player = AkariFight.PlayerOf(id);
                    if (player == null) return;
                    player(pos, a);
                    string shortId = id.Replace("VFX_Akari_", "");
                    if (!seen.Contains(shortId)) seen.Add(shortId);
                };
                EffectCues.Played += obs;

                // the street: a violet backdrop and a darker pavement under the floor line
                var street = new Ribbon("Pavement", root.transform, MeshKit.Alpha, -1250);
                street.Begin();
                street.Add(new Vector2(-30f, 0f), new Vector2(-30f, -6f), Pavement, Pavement);
                street.Add(new Vector2(30f, 0f), new Vector2(30f, -6f), Pavement, Pavement);
                street.Break();
                Color curb = Color.Lerp(Pavement, Street, 0.7f);
                street.Add(new Vector2(-30f, 0.015f), new Vector2(-30f, -0.035f), curb, curb);
                street.Add(new Vector2(30f, 0.015f), new Vector2(30f, -0.035f), curb, curb);
                street.End();

                var camGo = new GameObject("ReviewCamera");
                camGo.transform.SetParent(root.transform, false);
                var cam = camGo.AddComponent<Camera>();
                cam.orthographic = true;
                int width = city ? 1440 : TileW, height = city ? 960 : TileH;
                cam.aspect = width / (float)height;
                cam.orthographicSize = row.size;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Street;
                rt = new RenderTexture(width, height, 24) { antiAliasing = 4 };
                cam.targetTexture = rt;
                if (city)
                {
                    street.renderer.enabled = false;
                    var cameraRig = camGo.AddComponent<CameraRig>();
                    cameraRig.cam = cam;
                    CityOfEchoesBackdrop.Build(root.transform, cameraRig, -8f, 8f, null);
                    cameraRig.useOverride = true;
                    cameraRig.overrideCenter = new Vector2(0f, row.camY);
                    cameraRig.overrideSize = row.size;
                    cameraRig.Snap();
                }

                // a second of standing first: the aura fades in and settles
                for (int i = 0; i < 50; i++) Frame(b, kage, akari, v, aura);
                var m = row.move?.Invoke();
                if (m != null) akari.QueueForcedMove(m);
                int last = row.frames[row.frames.Length - 1];
                for (int frame = 0; frame <= last; frame++)
                {
                    Frame(b, kage, akari, v, aura);
                    int col = System.Array.IndexOf(row.frames, frame);
                    if (col < 0) continue;
                    float mid = (kage.Pos.x + akari.Pos.x) * 0.5f;
                    if (!city) cam.transform.position = new Vector3(mid, row.camY, -10f);
                    if (row.eye)
                    {
                        Vector2 e = AkariAura.EyeAt(akari, out var at) ? at : akari.rig.World(B.Head, Vector2.zero);
                        cam.transform.position = new Vector3(e.x, e.y, -10f);
                    }
                    cam.Render();
                    RenderTexture.active = rt;
                    var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
                    tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                    tex.Apply();
                    RenderTexture.active = null;
                    tiles.Add((rowIndex, col, tex));
                }
                cam.targetTexture = null;
            }
            finally
            {
                if (obs != null) EffectCues.Played -= obs;
                if (rt != null) Object.DestroyImmediate(rt);
                Object.DestroyImmediate(root);
                Vfx.I = null;
                GameFeel.ManualClock = null;
                Physics2D.simulationMode = simMode;
            }
            return string.Join(" ", seen);
        }

        static void Frame(FightBuilder b, Fighter kage, Fighter akari, Vfx v, AkariAura aura)
        {
            b.Loop.StepHeadless();
            kage.health = kage.maxHealth;
            akari.health = Mathf.Max(akari.health, akari.maxHealth * 0.5f);
            Tick(v, 1f / 60f);
            if (aura != null) aura.Step(1f / 60f);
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
                    live.Remove(fx);
                    if (go != null) Object.DestroyImmediate(go);
                    else fx.GetType().GetMethod("Kill", Any).Invoke(fx, null);
                    continue;
                }
                fx.GetType().GetMethod("Tick", Any).Invoke(fx, new object[] { t / life });
            }
            foreach (var ps in v.GetComponentsInChildren<ParticleSystem>()) ps.Simulate(dt, false, false, false);
        }
    }
}
