using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// Review sheets of the Act II sub-boss motifs (docs/act2-subbosses-vfx.md) on the real rigs and moves, cues drawn by
    /// <see cref="ActTwoMotifRun"/>: Courier's Fan, Slow Hand into the overhead, and Kasane's flick and full cast into the reap. Each motif gets a close
    /// sheet (orthographic size 1.3–1.6) and a gameplay sheet (2.6, inside the fight camera's 2.25–3.6, at half 1080p). Each tile is the first frame at or
    /// past the one asked for. Contacts, the aura and Play-mode-only layers are not drawn, and there is no post-processing: in the game, bloom (threshold
    /// 0.92) turns anything over 1 into a white core with a warm halo, which these sheets show as flat white. Explicit: writes PNGs to <c>KAGE_REVIEW_DIR</c>, else the project's Temp/act2-motifs. Edit mode only.
    /// </summary>
    [Explicit("renders review sheets")]
    public class ActTwoMotifReviewRender
    {
        [Test]
        public void Render_the_Act_II_motif_sheets()
        {
            Assert.IsFalse(Application.isPlaying, "edit mode only");
            string dir = System.Environment.GetEnvironmentVariable("KAGE_REVIEW_DIR");
            if (string.IsNullOrEmpty(dir)) dir = Path.Combine(Application.dataPath, "..", "Temp", "act2-motifs");
            Directory.CreateDirectory(dir);
            foreach (var id in new[] { Tsugumi.Id, Sayo.Id, Kasane.Id }) CharacterCatalog.Get(id);

            var fan = AbilityCatalog.Get(TsugumiAbilities.FanId).move;
            Sheets(dir, "tsugumi_fan", Tsugumi.Id, 4.5f, fan, new[]
            {
                (fan, 12), (fan, 18), (fan, 23), (fan, 25), (fan, 29),
                (fan, 33), (fan, 36), (fan, 46), (fan, 50), (fan, 53),
            }, 0.6f, 1.2f);

            var slow = AbilityCatalog.Get(SayoAbilities.Slow).move;
            var over = AbilityCatalog.Get(SayoAbilities.Overhead).move;
            int beat = slow.hits[0].from;
            Sheets(dir, "sayo_slow_hand", Sayo.Id, 1.0f, slow, new[]
            {
                (slow, 6), (slow, 20), (slow, beat - 5), (slow, beat - 2), (slow, beat),
                (over, 1), (over, 3), (over, 10), (over, 17), (over, 22),
            }, 0f, 1.25f);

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
            Debug.Log("[act2 motifs] wrote sheets to " + dir);
        }

        static void Sheets(string dir, string name, string bossId, float gap, MoveDef start, (MoveDef move, int frame)[] at, float aheadOfBoss,
            float closeY, float closeSize = 1.3f)
        {
            Sheet(Path.Combine(dir, name + "_close.png"), bossId, gap, start, at, closeSize, closeY, 480, 360, aheadOfBoss);
            Sheet(Path.Combine(dir, name + "_game.png"), bossId, gap, start, at, 2.6f, 1.75f, 960, 540, 0f);
        }

        static void Sheet(string path, string bossId, float gap, MoveDef start, (MoveDef move, int frame)[] at, float ortho, float camY, int w, int h, float ahead)
        {
            var tiles = new Texture2D[at.Length];
            RenderTexture rt = null;
            using var run = new ActTwoMotifRun(bossId, gap);
            try
            {
                var camGo = new GameObject("ReviewCamera");
                camGo.transform.SetParent(run.root.transform, false);
                var cam = camGo.AddComponent<Camera>();
                cam.orthographic = true;
                cam.aspect = w / (float)h;
                cam.orthographicSize = ortho;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.085f, 0.07f, 0.1f, 1f);
                rt = new RenderTexture(w, h, 24) { antiAliasing = 4 };
                cam.targetTexture = rt;

                run.boss.QueueForcedMove(start);
                for (int i = 0; i < 260; i++)
                {
                    run.Step();
                    for (int k = 0; k < at.Length; k++)
                    {
                        // the first frame at or past the one asked for: a sped-up move skips frames
                        if (tiles[k] != null || run.boss.move != at[k].move || run.boss.moveFrame < at[k].frame) continue;
                        float x = ahead > 0f ? run.boss.Pos.x + run.boss.facing * ahead : (run.kage.Pos.x + run.boss.Pos.x) * 0.5f;
                        cam.transform.position = new Vector3(x, camY, -10f);
                        cam.Render();
                        RenderTexture.active = rt;
                        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                        tex.Apply();
                        RenderTexture.active = null;
                        tiles[k] = tex;
                    }
                    if (i > 5 && !run.boss.IsAttacking && run.context.Projectiles.Count == 0) break;
                }

                const int cols = 5;
                int rows = (at.Length + cols - 1) / cols;
                var sheet = new Texture2D(cols * w, rows * h, TextureFormat.RGB24, false);
                var fill = new Color[cols * w * rows * h];
                for (int i = 0; i < fill.Length; i++) fill[i] = Color.black;
                sheet.SetPixels(fill);
                for (int k = 0; k < at.Length; k++)
                {
                    if (tiles[k] == null) continue;
                    int col = k % cols, row = k / cols;
                    sheet.SetPixels(col * w, (rows - 1 - row) * h, w, h, tiles[k].GetPixels());
                }
                sheet.Apply();
                File.WriteAllBytes(path, sheet.EncodeToPNG());
                Object.DestroyImmediate(sheet);
                cam.targetTexture = null;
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
    }
}
