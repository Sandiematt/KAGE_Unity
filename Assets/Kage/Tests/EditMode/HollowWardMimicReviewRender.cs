using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// Review sheet of the Act II road Hollows (SAN-159): one row each for the Hollow Ward and the Hollow Mimic, and a Hollow Shade for scale.
    /// Columns: standing, mid-attack (the Ward's staff thrust, the Mimic's kunai throw), knocked out, and the ash dissolve at 30 %, 60 % and 90 %.
    /// <see cref="AshDissolve"/> is driven by hand (its Update needs Play mode) into a scratch <see cref="Vfx"/> that is ticked by hand too. The
    /// Shade has no ash flag, so its last three tiles show it lying whole. Explicit: run it on purpose; it writes <c>hollow_ward_mimic.png</c> to
    /// <c>KAGE_REVIEW_DIR</c>, else the project's Temp/hollow-ward-mimic. Edit mode only.
    /// </summary>
    [Explicit("renders a review sheet")]
    public class HollowWardMimicReviewRender
    {
        const int TileW = 360, TileH = 300, Cols = 6;
        const BindingFlags Any = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        static readonly float[] DissolveAt = { 0.3f, 0.6f, 0.9f };

        sealed class StandStill : IInputSource
        {
            public void Sample() { }
            public FrameInput Poll(Fighter self) => default;
        }

        [Test]
        public void Render_the_ward_and_mimic_sheet()
        {
            Assert.IsFalse(Application.isPlaying, "edit mode only");
            string dir = System.Environment.GetEnvironmentVariable("KAGE_REVIEW_DIR");
            if (string.IsNullOrEmpty(dir)) dir = Path.Combine(Application.dataPath, "..", "Temp", "hollow-ward-mimic");
            Directory.CreateDirectory(dir);

            var rows = new[]
            {
                Row("hollow_ward", new ScriptedInput().Add(30).Add(2, buttons: "S").Add(120), 8),
                Row("hollow_mimic", new ScriptedInput().Add(30).Add(2, dy: -1, buttons: "X").Add(120), 9),
                Row("hollow_shade", new ScriptedInput().Add(30).Add(2, buttons: "S").Add(120), 8),
            };
            var sheet = new Texture2D(Cols * TileW, rows.Length * TileH, TextureFormat.RGB24, false);
            for (int r = 0; r < rows.Length; r++)
                for (int c = 0; c < Cols; c++)
                    sheet.SetPixels(c * TileW, (rows.Length - 1 - r) * TileH, TileW, TileH, rows[r][c].GetPixels());
            sheet.Apply();
            string path = Path.Combine(dir, "hollow_ward_mimic.png");
            File.WriteAllBytes(path, sheet.EncodeToPNG());
            Object.DestroyImmediate(sheet);
            foreach (var row in rows) foreach (var t in row) Object.DestroyImmediate(t);
            Debug.Log("[ward/mimic review] wrote " + path);
        }

        /// <summary>The six tiles of one foe.</summary>
        static Texture2D[] Row(string id, ScriptedInput foeScript, int attackFrame)
        {
            var tiles = new List<Texture2D>();
            var root = new GameObject("WardMimicReview");
            var simMode = Physics2D.simulationMode;
            RenderTexture rt = null;
            try
            {
                var b = new FightBuilder(root.transform, 159, manualClock: true);
                b.AddGround();
                var kage = b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, new StandStill());
                var foe = b.Spawn(CharacterCatalog.Get(id), 1, foeScript);
                var ctx = b.Build();
                ctx.Begin();
                kage.ResetForRound(-5.5f, 1f); kage.BeginFight();
                foe.ResetForRound(0f, -1f); foe.BeginFight();
                b.Loop.StepHeadless();

                var vgo = new GameObject("ReviewVfx");
                vgo.transform.SetParent(root.transform, false);
                var v = vgo.AddComponent<Vfx>();
                typeof(Vfx).GetMethod("Awake", Any).Invoke(v, null);
                Vfx.I = v;

                var camGo = new GameObject("ReviewCamera");
                camGo.transform.SetParent(root.transform, false);
                var cam = camGo.AddComponent<Camera>();
                cam.orthographic = true;
                cam.aspect = TileW / (float)TileH;
                cam.orthographicSize = 1.35f;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.17f, 0.15f, 0.22f, 1f);
                rt = new RenderTexture(TileW, TileH, 24);
                cam.targetTexture = rt;

                Texture2D Shot()
                {
                    Vector2 hips = foe.rig.World(B.Hips, Vector2.zero);        // follows the body, so a knocked-out ragdoll stays in the tile
                    cam.transform.position = new Vector3(hips.x - 0.25f, Mathf.Max(0.95f, hips.y), -10f);
                    cam.Render();
                    RenderTexture.active = rt;
                    var tex = new Texture2D(TileW, TileH, TextureFormat.RGB24, false);
                    tex.ReadPixels(new Rect(0, 0, TileW, TileH), 0, 0);
                    tex.Apply();
                    RenderTexture.active = null;
                    return tex;
                }

                void Step(int n)
                {
                    for (int i = 0; i < n; i++)
                    {
                        b.Loop.StepHeadless();
                        kage.health = kage.maxHealth;
                        Tick(v, 1f / 60f);
                    }
                }

                Step(12);
                tiles.Add(Shot());                                          // standing
                int guard = 0;
                while (foe.state != FState.Attack && guard++ < 200) Step(1);
                while (foe.moveFrame < attackFrame && foe.state == FState.Attack && guard++ < 400) Step(1);
                tiles.Add(Shot());                                          // mid-attack
                while (foe.state == FState.Attack && guard++ < 600) Step(1);
                Step(20);

                // knocked out
                foe.health = 1f;
                var w = new HitWindow { dmg = 30, level = HitLevel.Mid, stun = 12, kb = new Vector2(0.6f, 0f) };
                foe.ReceiveHit(new HitInfo { attacker = kage, w = w, dmg = w.dmg, kb = new Vector2(w.kb.x * Mathf.Sign(foe.Pos.x - kage.Pos.x), w.kb.y), contact = foe.Pos + Vector2.up, moveId = "review", window = -1 });
                Assert.AreEqual(FState.KO, foe.state);
                var ash = foe.GetComponent<AshDissolve>();
                bool dissolves = foe.Has(CharacterFlags.AshDissolve);
                Assert.AreEqual(dissolves, ash != null, id + " dissolves only with the flag");
                Step(110);
                tiles.Add(Shot());                                          // lying whole

                foreach (float at in DissolveAt)
                {
                    int n = 0;
                    while (n++ < 400 && (ash == null || ash.Progress < at))
                    {
                        Step(1);
                        if (ash != null) ash.Tick(1f / 60f);
                        else if (n >= 30) break;
                    }
                    if (ash == null) Step(30);
                    tiles.Add(Shot());
                }
                cam.targetTexture = null;
            }
            finally
            {
                if (rt != null) Object.DestroyImmediate(rt);
                Object.DestroyImmediate(root);
                Vfx.I = null;
                GameFeel.ManualClock = null;
                Physics2D.simulationMode = simMode;
            }
            return tiles.ToArray();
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
                    else fx.GetType().GetMethod("Kill", Any).Invoke(fx, null);
                    continue;
                }
                fx.GetType().GetMethod("Tick", Any).Invoke(fx, new object[] { t / life });
            }
            foreach (var ps in v.GetComponentsInChildren<ParticleSystem>()) ps.Simulate(dt, false, false, false);
        }
    }
}
