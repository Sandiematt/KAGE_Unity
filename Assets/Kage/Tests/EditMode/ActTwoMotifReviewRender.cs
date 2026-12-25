using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// Review sheets of the Act II sub-boss motifs and their signature pass (docs/act2-subbosses-vfx.md) on the real rigs and moves, cues drawn by
    /// <see cref="ActTwoMotifRun"/>. Each move gets a close sheet (orthographic size 1.3–1.7, following the boss) and a gameplay sheet (2.6, inside the
    /// fight camera's 2.25–3.6, at half 1080p), with what lands and the cut of the blade shown as in the game; contacts and phase entries get a close sheet
    /// each, triggered by hand. Each move tile is the first frame at or past the one asked for. There is no post-processing: in the game, bloom (threshold 0.92) turns anything over 1 into a white core with a warm
    /// halo, which these sheets show as flat white. Explicit: writes PNGs to <c>KAGE_REVIEW_DIR</c>, else the project's Temp/act2-motifs. Edit mode only.
    /// </summary>
    [Explicit("renders review sheets")]
    public class ActTwoMotifReviewRender
    {
        static readonly Color Stage = new(0.085f, 0.07f, 0.1f, 1f);

        static string Dir()
        {
            string dir = System.Environment.GetEnvironmentVariable("KAGE_REVIEW_DIR");
            if (string.IsNullOrEmpty(dir)) dir = Path.Combine(Application.dataPath, "..", "Temp", "act2-motifs");
            Directory.CreateDirectory(dir);
            foreach (var id in new[] { Tsugumi.Id, Sayo.Id, Utsushi.Id, Kasane.Id }) CharacterCatalog.Get(id);
            return dir;
        }

        [Test]
        public void Render_the_Act_II_motif_sheets()
        {
            Assert.IsFalse(Application.isPlaying, "edit mode only");
            string dir = Dir();

            // ------------------------------------------------------------------ Tsugumi
            var fan = AbilityCatalog.Get(TsugumiAbilities.FanId).move;
            int high = fan.projectileFrame, mid = fan.extraThrows[0].frame, low = fan.extraThrows[1].frame;
            Sheets(dir, "tsugumi_fan", Tsugumi.Id, 4.5f, fan, new[]
            {
                (fan, high - 12), (fan, high - 6), (fan, high - 1), (fan, high + 1), (fan, high + 5),
                (fan, mid - 1), (fan, mid + 2), (fan, low - 5), (fan, low - 1), (fan, low + 2),
            }, 0.6f, 1.2f);

            var step = AbilityCatalog.Get(TsugumiAbilities.StepId).move;
            int tell = step.motions[0].from - 1;
            Sheets(dir, "tsugumi_step", Tsugumi.Id, 2.2f, step, new[]
            {
                (step, 14), (step, tell - 3), (step, tell - 1), (step, tell + 1), (step, tell + 3),
                (step, tell + 6), (step, tell + 12), (step, tell + 24), (step, tell + 26), (step, tell + 30),
            }, 0f, 1.25f, 1.7f);

            var lunge = AbilityCatalog.Get(TsugumiAbilities.LungeId).move;
            int lcut = lunge.hits[0].from;
            Sheets(dir, "tsugumi_lunge", Tsugumi.Id, 4.5f, lunge, new[]
            {
                (lunge, 11), (lunge, 15), (lunge, 19), (lunge, lcut - 3), (lunge, lcut - 1),
                (lunge, lcut), (lunge, lcut + 2), (lunge, lcut + 5), (lunge, lcut + 10), (lunge, lcut + 18),
            }, 0.8f, 1.2f, 1.6f);

            // ------------------------------------------------------------------ Sayo
            var slow = AbilityCatalog.Get(SayoAbilities.Slow).move;
            var over = AbilityCatalog.Get(SayoAbilities.Overhead).move;
            int beat = slow.hits[0].from;
            Sheets(dir, "sayo_slow_hand", Sayo.Id, 1.0f, slow, new[]
            {
                (slow, 6), (slow, beat - 4), (slow, beat - 2), (slow, beat), (over, 1),
                (over, 3), (over, 6), (over, 10), (over, 17), (over, 22),
            }, 0f, 1.25f, 1.5f);

            var halfFang = AbilityCatalog.Get(SayoAbilities.Fang).move;
            int f1 = halfFang.hits[0].from, f2 = halfFang.hits[1].from;
            Sheets(dir, "sayo_half_fang", Sayo.Id, 1.3f, halfFang, new[]
            {
                (halfFang, f1 - 6), (halfFang, f1 - 3), (halfFang, f1 - 1), (halfFang, f1 + 1), (halfFang, f1 + 4),
                (halfFang, f2 - 3), (halfFang, f2 - 1), (halfFang, f2 + 1), (halfFang, f2 + 4), (halfFang, f2 + 9),
            }, 0.3f, 1.25f, 1.5f);

            var counter = AbilityCatalog.Get(SayoAbilities.Counter).move;
            Sheets(dir, "sayo_counter", Sayo.Id, 1.3f, counter, new[]
            {
                (counter, 2), (counter, 4), (counter, 6), (counter, 9), (counter, 14),
                (counter, 20), (counter, 26), (counter, 30), (counter, 32), (counter, 36),
            }, 0f, 1.25f, 1.6f);

            var answer = AbilityCatalog.Get(SayoAbilities.Answer).move;
            int acut = answer.hits[0].from;
            Sheets(dir, "sayo_kaeshi", Sayo.Id, 1.3f, answer, new[]
            {
                (answer, 1), (answer, acut - 4), (answer, acut), (answer, acut + 1), (answer, acut + 3),
                (answer, acut + 5), (answer, acut + 7), (answer, acut + 10), (answer, acut + 14), (answer, answer.total - 2),
            }, 0.4f, 1.25f, 1.7f);

            // ------------------------------------------------------------------ Utsushi
            var blink = AbilityCatalog.Get(UtsushiAbilities.Blink).move;
            int hop = blink.vanishTo + 1, bcut = blink.hits[0].from;
            Sheets(dir, "utsushi_blink", Utsushi.Id, 3.2f, blink, new[]
            {
                (blink, 3), (blink, hop - 5), (blink, hop - 3), (blink, hop - 1), (blink, hop + 2),
                (blink, hop + 6), (blink, hop + 12), (blink, bcut - 1), (blink, bcut + 2), (blink, bcut + 10),
            }, 0f, 1.25f, 1.7f);

            var sfang = AbilityCatalog.Get(UtsushiAbilities.Fang).move;
            int s1 = sfang.hits[0].from, s2 = sfang.hits[1].from;
            Sheets(dir, "utsushi_fang", Utsushi.Id, 1.6f, sfang, new[]
            {
                (sfang, 2), (sfang, 6), (sfang, s1 - 8), (sfang, s1 - 3), (sfang, s1 - 1),
                (sfang, s1 + 1), (sfang, s1 + 4), (sfang, s2), (sfang, s2 + 3), (sfang, s2 + 10),
            }, 0.2f, 1.35f, 1.7f);

            var copy = AbilityCatalog.Get(UtsushiAbilities.Copy)?.move;
            if (copy != null)
                ScriptSheet(Path.Combine(dir, "utsushi_copy_close.png"), Utsushi.Id, 2f, r => r.boss.QueueForcedMove(copy),
                    new[] { 1, 2, 3, 4, 5, 6, 7, 8, 10, 13 }, 1.6f, r => new Vector2((r.kage.Pos.x + r.boss.Pos.x) * 0.5f, 1.3f));

            // ------------------------------------------------------------------ Kasane
            foreach (var castId in new[] { KasaneAbilities.Flick, KasaneAbilities.Chain })
            {
                var cast = AbilityCatalog.Get(castId).move;
                var reap = cast.onContact;
                int r = cast.hits[0].from, cut = reap.hits[0].from;
                Sheets(dir, castId == KasaneAbilities.Chain ? "kasane_full_cast" : "kasane_flick", Kasane.Id, 2.3f, cast, new[]
                {
                    (cast, 6), (cast, (6 + r) / 2), (cast, r - 4), (cast, r - 2), (cast, r - 1),
                    (reap, 1), (reap, 6), (reap, cut - 4), (reap, cut), (reap, cut + 3),
                }, 0.5f, 1.6f, 1.65f);
            }

            var lfang = AbilityCatalog.Get(KasaneAbilities.Fang).move;
            int k1 = lfang.hits[0].from, k2 = lfang.hits[1].from;
            Sheets(dir, "kasane_fang", Kasane.Id, 1.6f, lfang, new[]
            {
                (lfang, k1 - 11), (lfang, k1 - 5), (lfang, k1), (lfang, k1 + 2), (lfang, k1 + 5),
                (lfang, k2), (lfang, k2 + 2), (lfang, k2 + 5), (lfang, k2 + 10), (lfang, k2 + 16),
            }, 0.4f, 1.4f, 1.7f);

            var lstep = AbilityCatalog.Get(KasaneAbilities.Step).move;
            int leaves = lstep.vaultFrom, returns = lstep.vaultTo, scut = lstep.hits[0].from;
            Sheets(dir, "kasane_step", Kasane.Id, 2.4f, lstep, new[]
            {
                (lstep, leaves - 2), (lstep, leaves + 1), (lstep, leaves + 5), (lstep, leaves + 10), (lstep, returns + 1),
                (lstep, returns + 5), (lstep, scut - 6), (lstep, scut), (lstep, scut + 3), (lstep, scut + 9),
            }, 0f, 1.4f, 1.8f);

            // ------------------------------------------------------------------ contacts and phase entries
            int[] contactFrames = { 1, 3, 6, 10, 16, 24, 34, 46, 60, 80 };
            int[] phaseFrames = { 1, 4, 8, 14, 20, 28, 38, 50, 64, 80 };
            System.Func<ActTwoMotifRun, Vector2> atKage = r => r.kage.rig.World(B.Chest, Vector2.zero) + Vector2.down * 0.3f;
            System.Func<ActTwoMotifRun, Vector2> atBoss = r => new Vector2(r.boss.Pos.x, 1.45f);
            ScriptSheet(Path.Combine(dir, "tsugumi_contact_close.png"), Tsugumi.Id, 1.5f,
                r => r.vfx.TsugumiNick(r.kage.rig.World(B.Chest, Vector2.zero), Vector2.left, true, r.kage.rig.groundY), contactFrames, 1.3f, atKage);
            ScriptSheet(Path.Combine(dir, "sayo_contact_close.png"), Sayo.Id, 1.5f,
                r => r.vfx.SayoNick(r.kage.rig.World(B.Chest, Vector2.zero), Vector2.left, true), contactFrames, 1.3f, atKage);
            ScriptSheet(Path.Combine(dir, "utsushi_contact_close.png"), Utsushi.Id, 1.5f,
                r => r.vfx.UtsushiNick(r.kage.rig.World(B.Chest, Vector2.zero), Vector2.left, true), contactFrames, 1.3f, atKage);
            ScriptSheet(Path.Combine(dir, "kasane_contact_close.png"), Kasane.Id, 1.5f, r =>
            {
                Vector2 p = r.kage.rig.World(B.Chest, Vector2.zero);
                r.vfx.KasaneIronHit(p, Vector2.left, true);
                r.vfx.KasaneCoinSpill(p, Vector2.left, 6, r.kage.rig.groundY);
            }, contactFrames, 1.3f, atKage);
            ScriptSheet(Path.Combine(dir, "tsugumi_phase_close.png"), Tsugumi.Id, 2.5f, r => r.vfx.TsugumiPhaseBurst(r.boss), phaseFrames, 1.7f, atBoss);
            ScriptSheet(Path.Combine(dir, "sayo_phase_close.png"), Sayo.Id, 2.5f, r => r.vfx.SayoPhaseBurst(r.boss), phaseFrames, 1.7f, atBoss);
            ScriptSheet(Path.Combine(dir, "utsushi_phase_close.png"), Utsushi.Id, 2.5f, r => r.vfx.UtsushiPhaseBurst(r.boss), phaseFrames, 1.7f, atBoss);
            ScriptSheet(Path.Combine(dir, "kasane_phase_close.png"), Kasane.Id, 2.5f, r => r.vfx.KasanePhaseBurst(r.boss), phaseFrames, 1.8f,
                r => new Vector2(r.boss.Pos.x, 1.9f));
            Debug.Log("[act2 motifs] wrote sheets to " + dir);
        }

        static void Sheets(string dir, string name, string bossId, float gap, MoveDef start, (MoveDef move, int frame)[] at, float aheadOfBoss,
            float closeY, float closeSize = 1.3f)
        {
            Sheet(Path.Combine(dir, name + "_close.png"), bossId, gap, start, at, closeSize, closeY, 480, 360, aheadOfBoss, true);
            Sheet(Path.Combine(dir, name + "_game.png"), bossId, gap, start, at, 2.6f, 1.75f, 960, 540, 0f, false);
        }

        static Camera MakeCamera(ActTwoMotifRun run, int w, int h, float ortho, out RenderTexture rt)
        {
            var camGo = new GameObject("ReviewCamera");
            camGo.transform.SetParent(run.root.transform, false);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.aspect = w / (float)h;
            cam.orthographicSize = ortho;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Stage;
            rt = new RenderTexture(w, h, 24) { antiAliasing = 4 };
            cam.targetTexture = rt;
            return cam;
        }

        static Texture2D Grab(Camera cam, RenderTexture rt, int w, int h)
        {
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            return tex;
        }

        static void Sheet(string path, string bossId, float gap, MoveDef start, (MoveDef move, int frame)[] at, float ortho, float camY, int w, int h, float ahead,
            bool followBoss)
        {
            var tiles = new Texture2D[at.Length];
            RenderTexture rt = null;
            using var run = new ActTwoMotifRun(bossId, gap, contacts: true);
            try
            {
                var cam = MakeCamera(run, w, h, ortho, out rt);
                run.boss.QueueForcedMove(start);
                for (int i = 0; i < 260; i++)
                {
                    run.Step();
                    for (int k = 0; k < at.Length; k++)
                    {
                        // the first frame at or past the one asked for: a sped-up move skips frames
                        if (tiles[k] != null || run.boss.move != at[k].move || run.boss.moveFrame < at[k].frame) continue;
                        float x = followBoss ? run.boss.Pos.x + run.boss.facing * ahead : (run.kage.Pos.x + run.boss.Pos.x) * 0.5f;
                        cam.transform.position = new Vector3(x, camY, -10f);
                        tiles[k] = Grab(cam, rt, w, h);
                    }
                    if (i > 5 && !run.boss.IsAttacking && run.context.Projectiles.Count == 0) break;
                }
                cam.targetTexture = null;
                Write(path, tiles, w, h);
                var missing = new List<string>();
                for (int k = 0; k < at.Length; k++) if (tiles[k] == null) missing.Add(at[k].move.id + "@" + at[k].frame);
                if (missing.Count > 0) Debug.LogWarning($"[act2 motifs] {Path.GetFileName(path)}: no tile for {string.Join(", ", missing)}");
            }
            finally
            {
                foreach (var t in tiles) if (t != null) Object.DestroyImmediate(t);
                if (rt != null) Object.DestroyImmediate(rt);
            }
        }

        /// <summary>A close sheet of effects started by <paramref name="trigger"/> on the first frame, tiled at the given frames after it.</summary>
        static void ScriptSheet(string path, string bossId, float gap, System.Action<ActTwoMotifRun> trigger, int[] frames, float ortho,
            System.Func<ActTwoMotifRun, Vector2> camAt)
        {
            const int w = 480, h = 360;
            var tiles = new Texture2D[frames.Length];
            RenderTexture rt = null;
            using var run = new ActTwoMotifRun(bossId, gap);
            try
            {
                var cam = MakeCamera(run, w, h, ortho, out rt);
                Vector2 c = camAt(run);
                trigger(run);
                int last = frames[^1];
                for (int i = 1; i <= last; i++)
                {
                    run.Step();
                    for (int k = 0; k < frames.Length; k++)
                    {
                        if (tiles[k] != null || i < frames[k]) continue;
                        cam.transform.position = new Vector3(c.x, c.y, -10f);
                        tiles[k] = Grab(cam, rt, w, h);
                    }
                }
                cam.targetTexture = null;
                Write(path, tiles, w, h);
            }
            finally
            {
                foreach (var t in tiles) if (t != null) Object.DestroyImmediate(t);
                if (rt != null) Object.DestroyImmediate(rt);
            }
        }

        static void Write(string path, Texture2D[] tiles, int w, int h)
        {
            const int cols = 5;
            int rows = (tiles.Length + cols - 1) / cols;
            var sheet = new Texture2D(cols * w, rows * h, TextureFormat.RGB24, false);
            var fill = new Color[cols * w * rows * h];
            for (int i = 0; i < fill.Length; i++) fill[i] = Color.black;
            sheet.SetPixels(fill);
            for (int k = 0; k < tiles.Length; k++)
            {
                if (tiles[k] == null) continue;
                int col = k % cols, row = k / cols;
                sheet.SetPixels(col * w, (rows - 1 - row) * h, w, h, tiles[k].GetPixels());
            }
            sheet.Apply();
            File.WriteAllBytes(path, sheet.EncodeToPNG());
            Object.DestroyImmediate(sheet);
        }
    }
}
