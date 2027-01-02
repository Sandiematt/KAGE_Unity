using System.Collections.Generic;
using System.IO;
using Kage.CombatLab;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// Proof sheets of Kage's weapon finishers (Finishers.cs) in a fight: the spear's, the hammer's and the chain's on a sub-boss in its own arena,
    /// a picture every sixteen frames from the first blow to the end, drawn from his sprite set and from his skeleton. The camera is held wide
    /// enough for the flight. Written to <c>KAGE_REVIEW_DIR</c>, else the project's Logs/sprites (finisher-&lt;weapon&gt;-&lt;foe&gt;-&lt;sprites|rig&gt;.png).
    /// </summary>
    [Explicit("Renders the finishers' proof sheets. Requires a graphics device.")]
    public class FinisherReviewRender
    {
        const int W = 640, H = 400, Columns = 6, Every = 16;

        RenderTexture _rt;
        Camera _cam;
        CameraRig _rig;
        GameObject _root;
        SimulationMode2D _mode;
        RenderTexture _active;
        readonly List<Texture2D> _shots = new();

        [SetUp]
        public void SetUp()
        {
            _mode = Physics2D.simulationMode;
            _active = RenderTexture.active;
            Finishers.InHeadless = true;
        }

        [TearDown]
        public void TearDown()
        {
            Finishers.InHeadless = false;
            foreach (var t in _shots) Object.DestroyImmediate(t);
            _shots.Clear();
            if (_root != null) Object.DestroyImmediate(_root);
            RenderTexture.active = null;
            if (_rt != null) { _rt.Release(); Object.DestroyImmediate(_rt); }
            RenderTexture.active = _active;
            GameFeel.ManualClock = null;
            Physics2D.simulationMode = _mode;
        }

        static string Dir()
        {
            string dir = System.Environment.GetEnvironmentVariable("KAGE_REVIEW_DIR");
            if (string.IsNullOrEmpty(dir)) dir = Path.Combine(Application.dataPath, "..", "Logs", "sprites");
            Directory.CreateDirectory(dir);
            return dir;
        }

        [TestCase("mizuchi", global::Kage.Kuroe.Id, true)]
        [TestCase("mizuchi", global::Kage.Kuroe.Id, false)]
        [TestCase("vanguard_yari", global::Kage.Garan.Id, true)]
        [TestCase("vanguard_yari", global::Kage.Garan.Id, false)]
        [TestCase("nichirin", global::Kage.Garan.Id, true)]
        [TestCase("iwakudaki", global::Kage.Garan.Id, true)]
        [TestCase("iwakudaki", global::Kage.Garan.Id, false)]
        [TestCase("yamigama", global::Kage.Hisame.Id, true)]
        [TestCase("yamigama", global::Kage.Hisame.Id, false)]
        [TestCase("mumei", global::Kage.Garan.Id, true)]
        [TestCase("kagetsu", global::Kage.Shiden.Id, true)]
        [TestCase("mumei", global::Kage.Kuroe.Id, false)]
        public void Render(string weapon, string foeId, bool sprites) => Render(weapon, foeId, sprites, HitPoint.Fist, Every, 1.75f);

        /// <summary>Four seeds for the four mixed finishes, including the sub-bosses that share them.</summary>
        [TestCase("kagetsu", "order_ironclad", true, 171)]
        [TestCase("mumei", "hollow_shade", true, 172)]
        [TestCase("tsubame", global::Kage.Shiden.Id, true, 173)]
        [TestCase("onikiri", global::Kage.Garan.Id, true, 174)]
        [TestCase("mumei", "order_ironclad", false, 171)]
        public void RenderMixed(string weapon, string foeId, bool sprites, int seed) =>
            Render(weapon, foeId, sprites, HitPoint.FootN, 10, 1.5f, seed: seed);

        /// <summary>The same pictures without the test runner, of every mixed finisher that comes up against a mini-boss: py Tools/kage_unity.py finish -executeMethod Kage.Tests.FinisherReviewRender.Mixed -quit</summary>
        public static void Mixed()
        {
            foreach (int seed in new[] { 1, 2, 3, 4, 5, 6 })
            {
                var r = new FinisherReviewRender();
                r.SetUp();
                try { r.Render("mumei", OrderIronclad.Id, true, HitPoint.FootN, 10, 1.5f, seed: seed); }
                catch (System.Exception e) { Debug.LogError("Mixed finisher " + seed + ": " + e); }
                finally { r.TearDown(); }
            }
        }

        /// <summary>The last blow of the finishers that leave the weapon in the foe, the blood, and Kage without it, every six frames (finisher-left-&lt;weapon&gt;-...png).</summary>
        [TestCase("mizuchi", global::Kage.Kuroe.Id, true)]
        [TestCase("vanguard_yari", global::Kage.Garan.Id, true)]
        [TestCase("nichirin", global::Kage.Garan.Id, true)]
        [TestCase("mizuchi", global::Kage.Kuroe.Id, false)]
        [TestCase("nichirin", global::Kage.Kuroe.Id, true)]
        [TestCase("nichirin", global::Kage.Hisame.Id, true)]
        [TestCase("nichirin", global::Kage.Shiden.Id, true)]
        [TestCase("mizuchi", global::Kage.Garan.Id, true)]
        [TestCase("mumei", global::Kage.Garan.Id, true)]
        public void RenderLeft(string weapon, string foeId, bool sprites) => Render(weapon, foeId, sprites, HitPoint.Fist, 6, 1.3f, after: true);

        void Render(string weapon, string foeId, bool sprites, HitPoint with, int every, float up, bool after = false, int seed = 171)
        {
            _root = new GameObject("Finisher review");
            var world = new GameObject("Stage").transform;
            world.SetParent(_root.transform, false);
            _rt = new RenderTexture(W, H, 24) { antiAliasing = 4 };
            var eye = new GameObject("Eye");
            eye.transform.SetParent(_root.transform, false);
            _rig = eye.AddComponent<CameraRig>();
            _cam = _rig.cam = eye.AddComponent<Camera>();
            _cam.orthographic = true;
            _cam.targetTexture = _rt;
            _cam.aspect = W / (float)H;
            var fight = new FightBuilder(world, seed, manualClock: true);
            fight.Context.SpriteFighters = sprites;
            fight.Context.SimulateVisuals = true;
            if (!BossArena.TryBuild(world, _rig, foeId)) fight.AddGround();
            var def = CharacterCatalog.Get(KageCharacter.Id);
            def.weaponId = weapon;
            def.family = WeaponFamilies.FamilyIdOf(weapon);
            var kage = fight.Spawn(def, 0, new ScriptedInput());
            var foe = fight.Spawn(CharacterCatalog.Get(foeId), 1, new ScriptedInput());
            fight.Build().Begin();
            var loop = fight.Loop;
            kage.ResetForRound(-1.1f, 1f);
            foe.ResetForRound(.6f, -1f);
            kage.BeginFight();
            foe.BeginFight();
            loop.StepHeadless();

            foe.health = 1f;
            foe.ReceiveHit(new HitInfo
            {
                attacker = kage, dmg = 20, kb = new Vector2(1.5f, 0f), contact = foe.Pos + Vector2.up * 1.1f, moveId = "jab", window = 0,
                w = new HitWindow { from = 0, to = 2, dmg = 20, level = HitLevel.Mid, kb = new Vector2(1.5f, 0f), points = new[] { with } },
            });
            var finisher = kage.Finisher;
            Assert.IsNotNull(finisher, "a finisher holds the foe");
            for (int i = 0; i < 10 && kage.move != finisher.move; i++) loop.StepHeadless();
            float x = (kage.Pos.x + foe.Pos.x) * .5f;
            string name = $"finisher-{(after ? "left-" : "")}{(with == HitPoint.FootN ? finisher.id + "-" : "")}{weapon}-{foeId}-{(sprites ? "sprites" : "rig")}";
            for (int frame = 0; frame <= finisher.move.total + (after ? 90 : 8) && _shots.Count < 30; frame++)
            {
                if (after ? frame >= finisher.knockOut - 4 && (frame - finisher.knockOut) % every == 0 : frame % every == 0 || System.Array.IndexOf(finisher.blows, frame) >= 0 || frame == finisher.knockOut)
                {
                    _shots.Add(Shot(new Vector2(x, up)));
                    Debug.Log($"[Finisher sheet] {name} {_shots.Count}: frame {frame} kage ({kage.Pos.x - x:F2}, {kage.Pos.y:F2}) {kage.Sprites?.Clip.id} " +
                              $"{kage.Sprites?.Exposure:F1}, foe {foe.state} {foe.HeldAs}{(foe.Impaled ? " impaled" : "")} {foe.Sprites?.Clip.id}");
                }
                loop.StepHeadless();
            }
            Sheet(Path.Combine(Dir(), name + ".png"));
            Assert.AreEqual(FState.KO, foe.state);
        }

        Texture2D Shot(Vector2 centre)
        {
            _rig.useOverride = true;
            _rig.overrideSize = 2.55f;
            _rig.overrideCenter = centre;
            _rig.Snap();
            _cam.Render();
            RenderTexture.active = _rt;
            var shot = new Texture2D(W, H, TextureFormat.RGB24, false);
            shot.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            shot.Apply();
            return shot;
        }

        void Sheet(string path)
        {
            int rows = (_shots.Count + Columns - 1) / Columns;
            var sheet = new Texture2D(Columns * W, rows * H, TextureFormat.RGB24, false);
            for (int i = 0; i < _shots.Count; i++) sheet.SetPixels(i % Columns * W, (rows - 1 - i / Columns) * H, W, H, _shots[i].GetPixels());
            sheet.Apply();
            File.WriteAllBytes(path, sheet.EncodeToPNG());
            Object.DestroyImmediate(sheet);
        }
    }
}
