using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Kage.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// Pictures of Kage's ink (SAN-180) on a road of the campaign, through the campaign's own camera and post effects: each kind of stroke at three
    /// moments, a landed and a guarded blow, a parry, and some of them facing left. Written to <c>KAGE_REVIEW_DIR</c>, else the project's
    /// Logs/sprites/ink. PrototypeInkRender takes the same moments in the Prototype.
    /// </summary>
    [Explicit("Renders Kage's strokes and impacts. Requires a graphics device.")]
    public class KageInkReviewRender
    {
        const int W = 960, H = 540;
        const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        GameObject _root;
        Camera _cam;
        bool _ownCamera;
        CameraRig _rig;
        RenderTexture _rt, _active;
        SimulationMode2D _mode;
        Vfx _vfx, _before;
        FightLoop _loop;
        Fighter _kage, _foe;
        float _x;
        string _dir;

        [SetUp]
        public void SetUp()
        {
            (_mode, _active, _before) = (Physics2D.simulationMode, RenderTexture.active, Vfx.I);
            _dir = System.Environment.GetEnvironmentVariable("KAGE_REVIEW_DIR");
            if (string.IsNullOrEmpty(_dir)) _dir = Path.Combine(Application.dataPath, "..", "Logs", "sprites", "ink");
            Directory.CreateDirectory(_dir);
            typeof(KageInk).GetMethod("Register", Any).Invoke(null, null);
            typeof(Fighter).GetMethod("RegisterParryCue", Any).Invoke(null, null);
            EffectCues.Played += Present;
        }

        [TearDown]
        public void TearDown()
        {
            EffectCues.Played -= Present;
            Clear();
            Vfx.I = _before;
            RenderTexture.active = _active;
            GameFeel.ManualClock = null;
            Physics2D.simulationMode = _mode;
        }

        void Clear()
        {
            if (_cam != null) _cam.targetTexture = null;
            if (_cam != null && _ownCamera) Object.DestroyImmediate(_cam.gameObject);
            if (_root != null) Object.DestroyImmediate(_root);
            if (_rt == null) return;
            RenderTexture.active = null;
            _rt.Release();
            Object.DestroyImmediate(_rt);
        }

        static void Present(string cue, Vector2 at, in CueArgs args)
        {
            var players = (Dictionary<string, CuePlayer>)typeof(EffectCues).GetField("Players", Any).GetValue(null);
            if (players.TryGetValue(cue, out var player)) player(at, args);
        }

        void Stage(string weapon, string foe = OrderIronclad.Id)
        {
            Clear();
            _root = new GameObject("Ink review");
            _ownCamera = Camera.main == null;
            // the campaign's camera, bloom, vignette and colour, without its stage
            var world = _root.AddComponent<StageWorld>();
            typeof(StageWorld).GetMethod("BuildCamera", Any).Invoke(world, null);
            typeof(StageWorld).GetMethod("BuildVolume", Any).Invoke(world, null);
            _rig = world.Cam;
            _cam = _rig.cam;
            _rt = new RenderTexture(W, H, 24) { antiAliasing = 4 };
            _cam.targetTexture = _rt;
            _cam.aspect = W / (float)H;
            var layer = new GameObject("VFX");
            layer.transform.SetParent(_root.transform, false);
            _vfx = layer.AddComponent<Vfx>();
            typeof(Vfx).GetMethod("Awake", Any).Invoke(_vfx, null);

            var stage = new GameObject("Stage").transform;
            stage.SetParent(_root.transform, false);
            var fight = new FightBuilder(stage, 180, manualClock: true);
            fight.Context.SpriteFighters = fight.Context.SimulateVisuals = true;
            var road = StretchData.FromStage("act1.stretch4");
            StretchRoad.Build(stage, road, fight.Context.Bounds, _rig);
            _x = (float)road.Encounters[0].X;
            fight.Context.Bounds.Set(_x - 7f, _x + 7f);
            var def = CharacterCatalog.Get(KageCharacter.Id);
            def.weaponId = weapon;
            def.family = WeaponFamilies.FamilyIdOf(weapon);
            _kage = fight.Spawn(def, 0, new ScriptedInput());
            _foe = fight.Spawn(CharacterCatalog.Get(foe), 1, new ScriptedInput());
            fight.Build().Begin();
            _loop = fight.Loop;
        }

        void Place(float apart, float facing, bool guard = false)
        {
            _kage.ResetForRound(_x - facing * apart / 2, facing);
            _foe.ResetForRound(_x + facing * apart / 2, -facing);
            _kage.input = new ScriptedInput();
            _foe.input = guard ? new ScriptedInput().Add(600, buttons: "G") : new ScriptedInput();
            _kage.BeginFight();
            _foe.BeginFight();
            Step(24);
        }

        /// <summary>One frame of the fight and of the game's other effects.</summary>
        void Step(int frames)
        {
            for (int i = 0; i < frames; i++)
            {
                _loop.StepHeadless();
                foreach (var batch in (IList)typeof(Vfx).GetField("_dynBatchList", Any).GetValue(_vfx))
                {
                    var items = (IList)batch.GetType().GetField("items", Any).GetValue(batch);
                    foreach (var fx in items) fx.GetType().GetField("t", Any).SetValue(fx, (float)fx.GetType().GetField("t", Any).GetValue(fx) + 1f / 60f);
                }
                typeof(Vfx).GetMethod("FlushDynBatches", Any).Invoke(_vfx, null);
                var live = (IList)typeof(Vfx).GetField("_live", Any).GetValue(_vfx);
                for (int k = live.Count - 1; k >= 0; k--)
                {
                    var fx = live[k];
                    float t = (float)fx.GetType().GetField("t", Any).GetValue(fx) + 1f / 60f, life = (float)fx.GetType().GetField("life", Any).GetValue(fx);
                    fx.GetType().GetField("t", Any).SetValue(fx, t);
                    if (t < life) { fx.GetType().GetMethod("Tick", Any).Invoke(fx, new object[] { t / life }); continue; }
                    fx.GetType().GetMethod("Kill", Any).Invoke(fx, null);
                    live.RemoveAt(k);
                }
            }
        }

        void Take(string name)
        {
            _rig.useOverride = true;
            _rig.overrideSize = 2.15f;               // the Prototype's 3.37 at Kage's size in the game
            _rig.overrideCenter = new Vector2(_x, 1.45f);
            _rig.Snap();
            _cam.Render();
            RenderTexture.active = _rt;
            var shot = new Texture2D(W, H, TextureFormat.RGB24, false);
            shot.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            File.WriteAllBytes(Path.Combine(_dir, name + ".png"), shot.EncodeToPNG());
            Object.DestroyImmediate(shot);
        }

        /// <summary>A move at the moments PrototypeInkRender takes: 1, 4 and 12 frames after its stroke <paramref name="nth"/> starts, or after it meets the foe.</summary>
        void Move(string name, string id, float apart = 3f, float facing = 1f, bool guard = false, int nth = 1)
        {
            Place(apart, facing, guard);
            var move = id == _kage.Style?.riposte?.id ? _kage.Style.riposte : _kage.moves.All.First(m => m.id == id);
            if (move.airborne) _kage.rb.position = _kage.transform.position = new Vector2(_kage.Pos.x, .9f);
            int strokes = 0;
            CueObserver count = (string cue, Vector2 at, in CueArgs a) => { if (cue == (guard ? KageInk.GuardCue : apart < 3f ? KageInk.HitCue : KageInk.StrokeCue)) strokes++; };
            EffectCues.Played += count;
            _kage.StartMove(move);
            for (int i = 0; i < 90 && strokes < nth; i++) Step(1);
            EffectCues.Played -= count;
            Assert.AreEqual(nth, strokes, name);
            Step(1); Take(name + "-1");
            Step(3); Take(name + "-2");
            Step(8); Take(name + "-3");
        }

        [Test]
        public void Render()
        {
            Stage("mumei");
            Move("light", "iai");
            Move("light2", "crescent");
            Move("rising", "risingMoon");
            Move("heavy", "cleave");
            Move("thrust", "counterSlash");
            Move("slide", "shadowStep");
            Move("low", "lowReap");
            Move("air", "airSlash");
            Move("flurry", "crownWheel", nth: 2);
            Move("kick", "kick1");
            Move("kick2", "kick2");
            Move("palm", "jab");
            Move("burst", "cross");
            Move("light-left", "iai", facing: -1f);
            Move("heavy-left", "cleave", facing: -1f);
            Move("thrust-left", "counterSlash", facing: -1f);
            Move("hit-light", "iai", 1.5f);
            Move("hit-heavy", "cleave", 1.5f);
            Move("hit-thrust", "counterSlash", 1.5f);
            Move("hit-palm", "jab", .9f);
            Move("hit-kick", "kick1", 1f);
            Move("hit-light-left", "iai", 1.5f, -1f);
            Move("guard-light", "iai", 1.2f, guard: true);
            Move("guard-heavy", "cleave", 1.2f, guard: true);
            Move("guard-light-left", "iai", 1.2f, -1f, true);
            foreach (float facing in new[] { 1f, -1f })
            {
                Place(1.6f, facing);
                _kage.input = new ScriptedInput().Add(90, buttons: "G");
                Step(3);
                _kage.ReceiveHit(new HitInfo
                {
                    attacker = _foe, w = new HitWindow { dmg = 5, level = HitLevel.Mid, stun = 20, kb = new Vector2(1f, 0f), sword = true, heavy = true }, dmg = 5,
                    kb = new Vector2(-facing, 0f), contact = _kage.Pos + new Vector2(facing * .3f, 1.1f), moveId = "test", window = -1,
                });
                string name = facing > 0f ? "parry" : "parry-left";
                Step(1); Take(name + "-1");
                Step(3); Take(name + "-2");
                Step(8); Take(name + "-3");
            }
            Stage("shizuka");
            Move("spin", "shizuka.noto");
            Move("spin-left", "shizuka.noto", facing: -1f);
        }

        /// <summary>His approved katana to compare with, then his weapons with a set of their own.</summary>
        static IEnumerable<string> KageWeapons() => new[] { "mumei", "kagetsu", "shizuka" }.Concat(SpriteRoster.KageWeapons.Where(w => SpriteRoster.Get(w.Value) != null).Select(w => w.Key));

        /// <summary>
        /// The stroke each of his blows leaves, four frames after it starts, when it is painted whole, then some that land (SAN-197). One sheet a weapon,
        /// kage_onikiri-ink.png, with the order of its pictures in the log.
        /// </summary>
        [TestCaseSource(nameof(KageWeapons))]
        public void RenderWeapon(string weapon)
        {
            const int columns = 4;
            Stage(weapon);
            var shots = new List<Texture2D>();
            var names = new List<string>();
            void Do(MoveDef move, float apart)
            {
                Place(apart, 1f);
                if (move.airborne) _kage.rb.position = _kage.transform.position = new Vector2(_kage.Pos.x, .9f);
                int strokes = 0;
                CueObserver count = (string cue, Vector2 at, in CueArgs a) => { if (cue == KageInk.StrokeCue) strokes++; };
                EffectCues.Played += count;
                _kage.StartMove(move);
                for (int i = 0; i < move.total && strokes == 0; i++) Step(1);
                EffectCues.Played -= count;
                Step(4);
                names.Add($"{shots.Count + 1}: {move.id}{(apart < 3f ? " landing" : "")} ({_kage.Sprites.Clip.id}, {strokes} strokes)");
                shots.Add(Shot());
            }
            var blows = SpriteFighterTests.MovesOf(_kage).Where(m => m.hits.Count > 0 && !m.isThrow).ToList();
            foreach (var move in blows) Do(move, 4f);
            foreach (var move in blows.Where(m => !m.airborne).Take(4)) Do(move, 1.4f);
            int rows = (shots.Count + columns - 1) / columns;
            var sheet = new Texture2D(columns * W / 2, rows * H / 2, TextureFormat.RGB24, false);
            for (int i = 0; i < shots.Count; i++)
            {
                var pixels = shots[i].GetPixels32(1);        // the half size
                sheet.SetPixels32(i % columns * W / 2, (rows - 1 - i / columns) * H / 2, W / 2, H / 2, pixels);
                Object.DestroyImmediate(shots[i]);
            }
            string id = SpriteRoster.KageKatanas.TryGetValue(weapon, out var set) ? set : SpriteRoster.KageWeapons[weapon];
            File.WriteAllBytes(Path.Combine(_dir, id + "-ink.png"), sheet.EncodeToPNG());
            Object.DestroyImmediate(sheet);
            Debug.Log($"[Ink sheet] {id}\n" + string.Join("\n", names));
            CollectionAssert.IsEmpty(names.Where(n => n.Contains(" 0 strokes")), "blows that leave no stroke");
        }

        [TestCase("mumei", false)]
        [TestCase("mumei", true)]
        [TestCase("yamigama", false)]
        public void RenderFall(string weapon, bool launched)
        {
            Stage(weapon);
            Place(3f, 1f);
            if (launched)
            {
                var hit = new HitWindow { dmg = 1, level = HitLevel.Mid, stun = 20, kb = new Vector2(2f, 2.5f), launch = true, heavy = true };
                _kage.ReceiveHit(new HitInfo { attacker = _foe, w = hit, dmg = 1, kb = new Vector2(-2f, 2.5f),
                    contact = _kage.Pos + Vector2.up, moveId = "test", window = -1 });
            }
            else _kage.input = new ScriptedInput().Add(60, dy: 1);
            for (int i = 0; i < 60; i += 2)
            {
                Step(2);
                Take($"{weapon}-{(launched ? "launch" : "jump")}-{i:D2}");
            }
        }

        /// <summary>
        /// A finisher with the ink it leaves: the leg combo's strokes run from his hip to the boot, and so do the two kicks round the yari
        /// (finisher-ink-&lt;weapon&gt;-&lt;foe&gt;.png, a picture every few frames).
        /// </summary>
        [TestCase("kagetsu", OrderIronclad.Id, 5)]
        [TestCase("vanguard_yari", global::Kage.Garan.Id, 11)]
        public void RenderFinisher(string weapon, string foe, int every)
        {
            Finishers.InHeadless = true;
            var shots = new List<Texture2D>();
            try
            {
                Stage(weapon, foe);
                Place(1.7f, 1f);
                _foe.health = 1f;
                var boot = new HitWindow { from = 0, to = 2, dmg = 20, level = HitLevel.Mid, kb = new Vector2(1.5f, 0f), points = new[] { HitPoint.FootN } };
                _foe.ReceiveHit(new HitInfo { attacker = _kage, w = boot, dmg = 20, kb = new Vector2(1.5f, 0f), contact = _foe.Pos + Vector2.up, moveId = "kick1", window = 0 });
                var finisher = _kage.Finisher;
                for (int i = 0; i < 10 && _kage.move != finisher.move; i++) Step(1);
                for (int frame = 0; frame < finisher.move.total; frame++)
                {
                    if (frame % every == 0) shots.Add(Shot());
                    Step(1);
                }
                const int columns = 6;
                int rows = (shots.Count + columns - 1) / columns;
                var sheet = new Texture2D(columns * W / 2, rows * H / 2, TextureFormat.RGB24, false);
                for (int i = 0; i < shots.Count; i++) sheet.SetPixels32(i % columns * W / 2, (rows - 1 - i / columns) * H / 2, W / 2, H / 2, shots[i].GetPixels32(1));
                File.WriteAllBytes(Path.Combine(_dir, $"finisher-ink-{weapon}-{foe}.png"), sheet.EncodeToPNG());
                Object.DestroyImmediate(sheet);
            }
            finally
            {
                Finishers.InHeadless = false;
                foreach (var s in shots) Object.DestroyImmediate(s);
            }
        }

        [TestCase("kagetsu", "kagetsu.iaiCounter")]
        [TestCase("kagetsu", "kick1")]
        [TestCase("shizuka", "shizuka.noto")]
        [TestCase("shizuka", "shizuka.iaiCounter")]
        [TestCase("tsubame", "twin.crossSlash")]
        [TestCase("yamigama", "chain.pull")]
        [TestCase("yamigama", "chain.cyclone")]
        public void RenderSweep(string weapon, string id)
        {
            Stage(weapon);
            Place(4f, 1f);
            var move = SpriteFighterTests.MovesOf(_kage).First(m => m.id == id);
            _kage.StartMove(move);
            for (int i = 0; i < move.total && _kage.move == move; i++)
            {
                Step(1);
                if (_kage.move == move) Take($"{id}-{_kage.moveFrame:D2}");
            }
        }


        Texture2D Shot()
        {
            _rig.useOverride = true;
            _rig.overrideSize = 2.15f;
            _rig.overrideCenter = new Vector2(_x, 1.45f);
            _rig.Snap();
            _cam.Render();
            RenderTexture.active = _rt;
            var shot = new Texture2D(W, H, TextureFormat.RGB24, true);
            shot.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            shot.Apply(true);
            return shot;
        }
    }
}
