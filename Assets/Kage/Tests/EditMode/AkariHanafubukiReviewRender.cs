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
    /// Review sheets of Akari's hanafubuki pass (docs/akari-fans-combat.md, "Hanafubuki pass"): one sheet per phase, one row per move, one column
    /// per sampled frame round the move's first and heaviest windows; and a gameplay-zoom frame per phase on the City of Echoes street. Each row is a
    /// fresh headless fight (Kage stands and takes the blows, Akari plays the forced move); her cues are drawn into a scratch <see cref="Vfx"/>
    /// ticked by hand (<see cref="EffectCues.Play"/> draws nothing in edit mode), her aura is stepped by hand, and contacts call her look. Screen
    /// flashes, shakes and impact frames are camera post effects and do not show. Explicit: it writes PNGs and rows.txt to <c>KAGE_REVIEW_DIR</c>,
    /// else the project's Temp/akari-hanafubuki.
    /// </summary>
    [Explicit("renders Akari's hanafubuki review sheets")]
    public class AkariHanafubukiReviewRender
    {
        const int TileW = 420, TileH = 270;
        const BindingFlags Any = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        static readonly Color Street = new(0.235f, 0.2f, 0.31f, 1f), Pavement = new(0.13f, 0.115f, 0.165f, 1f);

        sealed class Row
        {
            public string name;
            public int phase;
            public System.Func<MoveDef> move;
            /// <summary>Frames to sample; null picks them round the move's first and heaviest windows.</summary>
            public int[] frames;
            public float gap = 1.7f, size = 2.2f, camY = 1.6f;
        }

        static string Dir()
        {
            string dir = System.Environment.GetEnvironmentVariable("KAGE_REVIEW_DIR");
            if (string.IsNullOrEmpty(dir)) dir = Path.Combine(Application.dataPath, "..", "Temp", "akari-hanafubuki");
            Directory.CreateDirectory(dir);
            return dir;
        }

        [Test]
        public void Render_the_hanafubuki_sheets()
        {
            Assert.IsFalse(Application.isPlaying, "edit mode only");
            string dir = Dir();
            CharacterCatalog.Get(Akari.Id);
            AkariFight.Register();
            var log = new StringBuilder();
            for (int p = 0; p < 4; p++)
            {
                var rows = new List<Row>
                {
                    new() { name = "Blossom Cut (fan1)", phase = p, move = () => AkariFight.Fan1 },
                    new() { name = "Twin Blossom", phase = p, move = () => AkariFight.TwinFang },
                };
                if (p == 0) rows.Add(new Row { name = "Fan 4 (heavy)", phase = p, move = () => AkariFight.Fan4 });
                if (p == 1) rows.Add(new Row { name = "Crimson Petal shift", phase = p, move = () => AkariFight.ShiftII, frames = new[] { 2, 10, 20, 30, 44, 60 }, size = 2.6f, camY = 1.9f });
                if (p == 1) rows.Add(new Row { name = "Falling Petal", phase = p, move = () => AkariFight.AerialDive, frames = new[] { 55, 75, 80, 84, 90, 100 }, gap = 2.2f, size = 2.5f, camY = 1.9f });
                if (p >= 2) rows.Add(new Row { name = "Thousand Cuts", phase = p, move = () => AkariFight.ThousandCuts, gap = 1.6f });
                if (p >= 2) rows.Add(new Row { name = "Demon Reel", phase = p, move = () => AkariFight.DemonReel, size = 2.5f });
                if (p == 3) rows.Add(new Row { name = "Night Parade", phase = p, move = () => AkariFight.NightParade, size = 2.6f, gap = 2.2f });
                Sheet(dir, $"{p + 1}_{AkariFight.PhaseNames[p].Replace(' ', '_').ToLowerInvariant()}", log, rows.ToArray());
            }
            File.WriteAllText(Path.Combine(dir, "rows.txt"), log.ToString());
            Debug.Log("[akari hanafubuki] wrote sheets to " + dir);
        }

        [Test]
        public void Render_gameplay_frames()
        {
            Assert.IsFalse(Application.isPlaying, "edit mode only");
            string dir = Dir();
            CharacterCatalog.Get(Akari.Id);
            AkariFight.Register();
            var log = new StringBuilder();
            for (int p = 0; p < 4; p++)
            {
                var shots = new List<(int row, int col, Texture2D tex)>();
                try
                {
                    var row = new Row { name = "gameplay", phase = p, move = () => p >= 2 ? AkariFight.DemonReel : AkariFight.TwinFang, gap = 1.9f, size = 2.25f, camY = 1.55f };
                    log.AppendLine($"phase {p + 1}: {RenderRow(row, p, shots, city: true, wide: true)}");
                    foreach (var shot in shots)
                        File.WriteAllBytes(Path.Combine(dir, $"gameplay_{p + 1}_{shot.col}.png"), shot.tex.EncodeToPNG());
                }
                finally
                {
                    foreach (var shot in shots) Object.DestroyImmediate(shot.tex);
                }
            }
            File.WriteAllText(Path.Combine(dir, "gameplay.txt"), log.ToString());
        }

        /// <summary>Frames round the move's first window and its heaviest (the first heavy or knockdown window, else the last).</summary>
        static int[] AutoFrames(MoveDef m)
        {
            if (m == null || m.hits.Count == 0) return new[] { 0, 10, 20, 30, 40, 50 };
            HitWindow first = m.hits[0], big = null;
            foreach (var w in m.hits)
            {
                if (w.from < first.from) first = w;
                if (w.heavy || w.knockdown) { if (big == null || w.from < big.from) big = w; }
            }
            if (big == null) foreach (var w in m.hits) if (big == null || w.from > big.from) big = w;
            var f = new List<int> { Mathf.Max(0, first.from - 5), first.from + 1, first.from + 5, first.from + 12 };
            if (big != first) { f.Add(big.from + 1); f.Add(big.from + 5); }
            f.Add(big.from + 14);
            f.Add(big.from + 30);
            f.Sort();
            for (int i = f.Count - 1; i > 0; i--) if (f[i] <= f[i - 1]) f.RemoveAt(i);
            return f.ToArray();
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
                    rows[r].frames ??= AutoFrames(rows[r].move?.Invoke());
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

        /// <summary>One row: a fresh fight, the move forced on her, a tile for each sampled frame. Returns the cues her move played.</summary>
        static string RenderRow(Row row, int rowIndex, List<(int row, int col, Texture2D tex)> tiles, bool city = false, bool wide = false)
        {
            var root = new GameObject("AkariHanafubukiReview");
            var simMode = Physics2D.simulationMode;
            CueObserver obs = null;
            RenderTexture rt = null;
            var seen = new List<string>();
            try
            {
                var b = new FightBuilder(root.transform, 7150 + rowIndex, manualClock: true);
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
                // the manual fight resolves contact but skips its presentation
                akari.onHit += (attacker, victim, hit, result) =>
                {
                    Vector2 dir = hit.swingDir.sqrMagnitude > 1e-8f ? hit.swingDir.normalized : Vector2.right * attacker.facing;
                    if (result == HitResult.Hit) attacker.Look?.Hit(attacker, hit.contact, dir, hit.w, hit.crit);
                    else if (result == HitResult.Blocked) attacker.Look?.Block(attacker, hit.contact, dir, hit.w);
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

                var street = new Ribbon("Pavement", root.transform, MeshKit.Alpha, -1250);
                street.Begin();
                street.Add(new Vector2(-30f, 0f), new Vector2(-30f, -6f), Pavement, Pavement);
                street.Add(new Vector2(30f, 0f), new Vector2(30f, -6f), Pavement, Pavement);
                street.End();

                var camGo = new GameObject("ReviewCamera");
                camGo.transform.SetParent(root.transform, false);
                var cam = camGo.AddComponent<Camera>();
                cam.orthographic = true;
                int width = wide ? 1280 : TileW, height = wide ? 720 : TileH;
                cam.aspect = width / (float)height;
                cam.orthographicSize = row.size;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Street;
                rt = new RenderTexture(width, height, 24) { antiAliasing = 4 };
                cam.targetTexture = rt;
                CameraRig cameraRig = null;
                if (city)
                {
                    street.renderer.enabled = false;
                    cameraRig = camGo.AddComponent<CameraRig>();
                    cameraRig.cam = cam;
                    CityOfEchoesBackdrop.Build(root.transform, cameraRig, -8f, 8f, null);
                    cameraRig.useOverride = true;
                    cameraRig.overrideCenter = new Vector2(0f, row.camY);
                    cameraRig.overrideSize = row.size;
                    cameraRig.Snap();
                }

                // a second of standing first: the aura and the blizzard settle in
                for (int i = 0; i < 70; i++) Frame(b, kage, akari, v, aura);
                var m = row.move?.Invoke();
                if (m != null) akari.QueueForcedMove(m);
                int[] frames = row.frames ?? AutoFrames(m);
                int last = frames[frames.Length - 1];
                for (int frame = 0; frame <= last; frame++)
                {
                    Frame(b, kage, akari, v, aura);
                    int col = System.Array.IndexOf(frames, frame);
                    if (col < 0) continue;
                    float mid = (kage.Pos.x + akari.Pos.x) * 0.5f;
                    if (!city) cam.transform.position = new Vector3(mid, row.camY, -10f);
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
                GameFeel.trauma = GameFeel.punch = GameFeel.flashAmount = GameFeel.aberration = 0f;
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

        /// <summary>One frame of <see cref="Vfx"/> by hand (its Update needs Play mode): every live effect's clock and Tick, the expired destroyed, the particles simulated.</summary>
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
