using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kage.CombatLab;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace Kage.Tests
{
    /// <summary>
    /// Kage's ink (SAN-180), in fights built from the character catalog by id: which strokes and impacts play, when, and where they are drawn.
    /// Nothing is presented in edit mode, so the tests that look at the drawing hand each cue to its registered player, as the game does.
    /// </summary>
    public class KageInkTests
    {
        const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic;
        const string Stroke = "VFX_Kage_InkStroke", Hit = "VFX_Kage_InkHit", Guard = "VFX_Kage_InkGuard", Parry = "VFX_Kage_Parry";
        static readonly string[] Katanas = { "mumei", "kagetsu", "shizuka", "shinsen", "mugen_no_ha" };

        GameObject _root, _layer;
        SimulationMode2D _mode;
        Vfx _vfx;
        CueObserver _watch;
        readonly List<(string cue, Vector2 at, Fighter owner, int frame)> _played = new();

        [SetUp]
        public void SetUp()
        {
            _mode = Physics2D.simulationMode;
            _vfx = Vfx.I;
            _played.Clear();
            _watch = (string cue, Vector2 at, in CueArgs a) => _played.Add((cue, at, a.owner, a.owner != null ? a.owner.moveFrame : -1));
            EffectCues.Played += _watch;
        }

        [TearDown]
        public void TearDown()
        {
            EffectCues.Played -= _watch;
            EffectCues.Played -= Present;
            if (_root != null) Object.DestroyImmediate(_root);
            if (_layer != null) Object.DestroyImmediate(_layer);
            Vfx.I = _vfx;
            GameFeel.ManualClock = null;
            Physics2D.simulationMode = _mode;
        }

        static CharacterDef With(string weapon)
        {
            var def = CharacterCatalog.Get(KageCharacter.Id);
            def.weaponId = weapon;
            def.family = WeaponFamilies.FamilyIdOf(weapon);
            return def;
        }

        /// <summary>Kage against a Footman who stands still.</summary>
        (FightLoop loop, Fighter kage, Fighter foe) Fight(string weapon = "mumei", float distance = 8f, float facing = 1f)
        {
            if (_root != null) Object.DestroyImmediate(_root);
            _root = new GameObject("Kage ink");
            var b = new FightBuilder(_root.transform, 180, manualClock: true);
            b.Context.SpriteFighters = true;
            b.AddGround();
            var kage = b.Spawn(With(weapon), 0, new ScriptedInput());
            var foe = b.Spawn(CharacterCatalog.Get("order_footman"), 1, new ScriptedInput());
            b.Build().Begin();
            Place(kage, foe, distance, facing);
            b.Loop.StepHeadless();
            return (b.Loop, kage, foe);
        }

        static void Place(Fighter kage, Fighter foe, float distance, float facing = 1f)
        {
            kage.ResetForRound(-facing * distance / 2, facing);
            foe.ResetForRound(facing * distance / 2, -facing);
            kage.BeginFight();
            foe.BeginFight();
        }

        static void Step(FightLoop loop, int frames) { for (int i = 0; i < frames; i++) loop.StepHeadless(); }

        static void StepUntil(FightLoop loop, System.Func<bool> done, string what, int most = 200)
        {
            for (int i = 0; i < most; i++)
            {
                if (done()) return;
                loop.StepHeadless();
            }
            Assert.Fail("never came: " + what);
        }

        static List<MoveDef> MovesOf(Fighter kage)
        {
            var moves = kage.moves.All.ToList();
            if (kage.Style?.riposte != null) moves.Add(kage.Style.riposte);
            return moves.Distinct().ToList();
        }

        static void Start(Fighter kage, Fighter foe, MoveDef move, float distance = 8f, float facing = 1f)
        {
            Place(kage, foe, distance, facing);
            if (move.airborne) kage.rb.position = kage.transform.position = new Vector2(kage.Pos.x, 3f);
            kage.StartMove(move);
        }

        List<(string cue, Vector2 at, Fighter owner, int frame)> Of(string cue) => _played.Where(p => p.cue == cue).ToList();

        // ---------------------------------------------------------------------------------------------- strokes
        /// <summary>The moves that strike nothing with the drawing they show; Crown Wheel, whose clip strikes three times; and Tsuki, two stabs. Every other move paints one stroke.</summary>
        static int StrokesOf(string move) => move switch
        {
            "counterStance" or "roll" or "backflip" or "getUp" or "getUpFront" or "throw" or "throwWhiff" or "kunai" => 0,
            "crownWheel" => 3, "shizuka.tsuki" => 2,
            _ => 1,
        };

        [TestCaseSource(nameof(Katanas))]
        public void EachStrikeOfHisDrawing_PaintsOneStroke_InsideTheHitWindow(string weapon)
        {
            var (loop, kage, foe) = Fight(weapon);
            foreach (var move in MovesOf(kage))
            {
                Start(kage, foe, move);
                _played.Clear();
                for (int i = 0; i < move.total && kage.move == move; i++) loop.StepHeadless();
                var strokes = Of(Stroke);
                Assert.AreEqual(StrokesOf(move.id), strokes.Count, move.id);
                Assert.IsTrue(strokes.All(s => s.owner == kage), move.id);
                if (move.hits.Count == 0) continue;
                foreach (var s in strokes)
                    Assert.IsTrue(move.hits.Any(h => s.frame >= h.from && s.frame <= h.to), $"{move.id}: a stroke on frame {s.frame}, outside its windows");
            }
        }

        // ---------------------------------------------------------------------------------------------- the drawing
        static Dictionary<string, CuePlayer> Players => (Dictionary<string, CuePlayer>)typeof(EffectCues).GetField("Players", Hidden).GetValue(null);

        static void Present(string cue, Vector2 at, in CueArgs args) { if (Players.TryGetValue(cue, out var player)) player(at, args); }

        /// <summary>From here on each cue is drawn, over an effects layer as the game has one.</summary>
        void Draw()
        {
            typeof(Fighter).Assembly.GetType("Kage.KageInk").GetMethod("Register", Hidden).Invoke(null, null);
            typeof(Fighter).GetMethod("RegisterParryCue", Hidden).Invoke(null, null);
            _layer = new GameObject("Vfx");
            var v = _layer.AddComponent<Vfx>();
            typeof(Vfx).GetMethod("Awake", Hidden).Invoke(v, null);
            EffectCues.Played += Present;
        }

        IEnumerable<MeshRenderer> Painted => _root.GetComponentsInChildren<MeshRenderer>().Where(r => r.enabled && r.name.StartsWith("Bloom core"));

        /// <summary>Metres from a point to the ribbon: its vertices come in pairs, one on each edge.</summary>
        static float Nearest(MeshRenderer stroke, Vector2 to)
        {
            var edges = stroke.GetComponent<MeshFilter>().sharedMesh.vertices.Select(v => (Vector2)stroke.transform.TransformPoint(v)).ToArray();
            float near = float.MaxValue;
            for (int i = 0; i + 1 < edges.Length; i += 2)
            {
                Vector2 across = edges[i + 1] - edges[i];
                float along = Mathf.Clamp01(Vector2.Dot(to - edges[i], across) / Mathf.Max(1e-6f, across.sqrMagnitude));
                near = Mathf.Min(near, Vector2.Distance(edges[i] + across * along, to));
            }
            return near;
        }

        [Test]
        public void AStroke_LiesOnTheDrawnBlade_InBothFacings([Values(1f, -1f)] float facing)
        {
            var (loop, kage, foe) = Fight("mumei", facing: facing);
            Draw();
            foreach (var move in MovesOf(kage).Where(m => StrokesOf(m.id) > 0))
            {
                Start(kage, foe, move, facing: facing);
                _played.Clear();
                StepUntil(loop, () => Of(Stroke).Count > 0, move.id + " strikes");
                for (int i = 0; i < 2; i++, Step(loop, 1))
                {
                    var stroke = Painted.Single();
                    // where the drawing strikes: the point of the blade, or the hand or foot
                    Vector2 point = kage.Sprites.Clip.Unarmed ? kage.Sprites.Contact : kage.Sprites.Weapon(1f);
                    Assert.Less(Nearest(stroke, point), .2f, $"{move.id} {i} frames in, {kage.Sprites.Clip.id}");
                    // no larger than his reach about him, and ahead of him where he strikes
                    var bounds = stroke.bounds;
                    Assert.Less(bounds.size.x, 3.2f, move.id);
                    Assert.Greater((bounds.center.x + facing * bounds.extents.x - kage.Pos.x) * facing, .5f, move.id + " in front of him");
                }
                Step(loop, 60);
                CollectionAssert.IsEmpty(Painted, move.id + ": burnt out");
            }
        }

        static IEnumerable<string> OtherWeapons() => SpriteRoster.KageWeapons.Where(w => SpriteRoster.Get(w.Value) != null).Select(w => w.Key);

        /// <summary>The thickest cut and the thickest thrust he paints with a weapon, in metres from edge to edge.</summary>
        Dictionary<string, float> Thickest(string weapon)
        {
            var (loop, kage, foe) = Fight(weapon);
            var thickest = new Dictionary<string, float> { ["slash"] = 0f, ["thrust"] = 0f };
            foreach (var move in MovesOf(kage))
            {
                Start(kage, foe, move);
                _played.Clear();
                for (int i = 0; i < move.total && kage.move == move && Of(Stroke).Count == 0; i++) loop.StepHeadless();
                string type = kage.Sprites.Clip.attackType;
                if (Of(Stroke).Count > 0 && thickest.ContainsKey(type))
                {
                    var edges = Painted.Last().GetComponent<MeshFilter>().sharedMesh.vertices;
                    for (int i = 0; i + 1 < edges.Length; i += 2)
                        thickest[type] = Mathf.Max(thickest[type], Painted.Last().transform.TransformVector(edges[i + 1] - edges[i]).magnitude);
                }
                Step(loop, 60);
            }
            return thickest;
        }

        /// <summary>A longer weapon paints a longer stroke, not a thicker one: a spear's thrust once hid him (SAN-197).</summary>
        [TestCaseSource(nameof(OtherWeapons))]
        public void HisOtherWeapons_PaintNoThickerThanHisKatana(string weapon)
        {
            Draw();
            var katana = Thickest("mumei");
            Assert.That(katana.Values, Has.All.GreaterThan(.1f), "the katana paints both");
            foreach (var (type, width) in Thickest(weapon)) Assert.LessOrEqual(width, katana[type] * 1.1f, type);
        }

        [Test]
        public void AThrust_StaysOnThePoint_UntilTheSwordRecoils()
        {
            var (loop, kage, foe) = Fight("mumei");
            Draw();
            Start(kage, foe, ((KatanaMoves)kage.moves).counterSlash);
            StepUntil(loop, () => Of(Stroke).Count > 0, "the thrust");
            int strike = kage.Sprites.Clip.strikes[0];
            for (int i = 0; i < 12 && kage.Sprites.Exposure < strike + 2; i++, Step(loop, 1))
                Assert.Less(Nearest(Painted.Single(), kage.Sprites.Weapon(1f)), .1f, $"{i} frames in");
            // the sword recoils up past his face; the stroke stays where it pierced
            float height = Painted.Single().transform.position.y;
            StepUntil(loop, () => kage.Sprites.Weapon(1f).y > height + .3f || !Painted.Any(), "the recoil", 30);
            Assert.AreEqual(height, Painted.Single().transform.position.y, .02f);
        }

        // ---------------------------------------------------------------------------------------------- impacts
        static HitWindow Cut(bool breaks = false) => new() { dmg = 5, level = HitLevel.Mid, stun = 20, kb = new Vector2(1f, 0f), sword = true, breaksWeapon = breaks };

        static HitResult Strike(Fighter from, Fighter to, HitWindow w) => to.ReceiveHit(new HitInfo
        {
            attacker = from, w = w, dmg = w.dmg, kb = new Vector2(w.kb.x * from.facing, w.kb.y), contact = to.Pos + Vector2.up, moveId = "test", window = -1,
        });

        [Test]
        public void ABlowThatLands_AndOneGuarded_ShowTheInksImpact_AtTheContact([Values(1f, -1f)] float facing)
        {
            var (loop, kage, foe) = Fight("mumei", facing: facing);
            var contacts = new List<CombatEvent>();
            loop.Context.Events.Published += (e => { if (e.Source == kage && e.Type is CombatEventType.Hit or CombatEventType.Blocked) contacts.Add(e); });
            foreach (var (id, apart) in new[] { ("iai", 1.3f), ("cleave", 1.3f), ("crownWheel", 1.3f), ("shadowStep", 1.3f), ("jab", .8f), ("kick1", .9f) })
                foreach (bool guarded in new[] { false, true })
                {
                    var move = kage.moves.All.First(m => m.id == id);
                    Place(kage, foe, apart, facing);
                    foe.input = guarded ? new ScriptedInput().Add(300, buttons: "G") : new ScriptedInput();
                    Step(loop, 20);             // past the press's parry window
                    kage.StartMove(move);
                    _played.Clear();
                    contacts.Clear();
                    for (int i = 0; i < 120 && (kage.move == move || i < 2); i++) loop.StepHeadless();
                    string what = $"{id}, guarded {guarded}";
                    Assert.IsNotEmpty(contacts, what + ": it reaches him");
                    CollectionAssert.AreEqual(contacts.Select(c => c.Type == CombatEventType.Blocked ? Guard : Hit),
                        _played.Where(p => p.cue is Hit or Guard).Select(p => p.cue), what);
                    if (!guarded || id == "iai") Assert.AreEqual(guarded ? Guard : Hit, _played.First(p => p.cue is Hit or Guard).cue, what);
                    foreach (var (p, c) in _played.Where(p => p.cue is Hit or Guard).Zip(contacts, (p, c) => (p, c)))
                        Assert.Less(Vector2.Distance(p.at, c.Contact), .6f, what);
                    Assert.Less(_played.FindIndex(p => p.cue == Stroke), _played.FindIndex(p => p.cue is Hit or Guard), what + ": the stroke is there first");
                }
        }

        /// <summary>Everything the generic effects leave on the layer.</summary>
        int Generic()
        {
            var v = _layer.GetComponent<Vfx>();
            int n = ((System.Collections.ICollection)typeof(Vfx).GetField("_live", Hidden).GetValue(v)).Count;
            foreach (var batch in (System.Collections.IEnumerable)typeof(Vfx).GetField("_dynBatchList", Hidden).GetValue(v))
                n += ((System.Collections.ICollection)batch.GetType().GetField("items").GetValue(batch)).Count;
            return n + _layer.GetComponentsInChildren<ParticleSystem>(true).Sum(p => p.particleCount);
        }

        static bool Shown(GameObject root, string layer) =>
            root.GetComponentsInChildren<MeshRenderer>().Any(r => r.name == layer && r.enabled && r.GetComponent<MeshFilter>().sharedMesh.vertexCount > 0);

        [Test]
        public void HisParry_ShowsTheInksFlare_AndWithAnotherWeaponTheOldOne()
        {
            foreach (string weapon in new[] { "mumei", "mizuchi" })
            {
                var (loop, kage, foe) = Fight(weapon, 1.5f);
                if (_layer == null) Draw();
                int before = Generic();
                kage.input = new ScriptedInput().Add(90, buttons: "G");
                Step(loop, 3);
                _played.Clear();
                Assert.AreEqual(HitResult.Parried, Strike(foe, kage, Cut()));
                Assert.AreEqual(1, Of(Parry).Count);
                Step(loop, 1);
                bool ink = weapon == "mumei";
                Assert.AreEqual(ink, Shown(_root, "Sparks and flare"), weapon);
                Assert.AreEqual(!ink, Generic() > before, weapon + ": the old streaks, star and sparks");
            }
        }

        /// <summary>The generic line some cuts draw across his chest lies nowhere near the drawn blade.</summary>
        [Test]
        public void ACutWithAStroke_HasNoGenericLineBesideIt([Values("mumei", "onikiri", "fists")] string weapon)
        {
            var (loop, kage, foe) = Fight(weapon);
            Draw();
            Start(kage, foe, new MoveDef("test", "Test", 20).Hit(4, 8, new[] { HitPoint.Blade }, 1, HitLevel.Mid, Vector2.right).Fx(5, 5, FxKind.SlashLine).Sword());
            int before = Generic();
            Step(loop, 6);
            Assert.AreEqual(weapon == "fists", Generic() > before);
        }

        // ---------------------------------------------------------------------------------------------- who has it
        [TestCase("mizuchi")]
        [TestCase("onikiri")]
        [TestCase("tsubame")]
        [TestCase("yamigama")]
        [TestCase("iwakudaki")]
        [TestCase("nichirin")]
        [TestCase("raiko_no_tachi")]
        [TestCase("fists")]
        public void AnyOtherWeapon_PaintsItsStrokes_AndKeepsItsOwnImpacts(string weapon)
        {
            var (loop, kage, foe) = Fight(weapon, 1.4f);
            foreach (var move in MovesOf(kage).Where(m => m.hits.Count > 0))
            {
                Start(kage, foe, move, 1.4f);
                Step(loop, move.total);
            }
            Assert.AreEqual(weapon != "fists", Of(Stroke).Count > 0, "strokes");
            CollectionAssert.IsEmpty(_played.Where(p => p.cue is Hit or Guard));
        }

        [Test]
        public void AFoesBlows_AndABrokenSword_PaintNothing()
        {
            var (loop, kage, foe) = Fight("kagetsu", 1.4f);
            foe.StartMove(kage.moves.All.First(m => m.id == "iai"));       // Kage's own cut, from a foe
            Step(loop, 40);
            kage.input = new ScriptedInput().Add(60, buttons: "G");
            Step(loop, 30);
            Strike(foe, kage, Cut(breaks: true));
            Assert.IsTrue(kage.SwordBroken);
            kage.input = new ScriptedInput();
            Start(kage, foe, kage.moves.All.First(m => m.id == "kick1"), 1.3f);
            Step(loop, 40);
            CollectionAssert.IsEmpty(_played.Where(p => p.cue.StartsWith("VFX_Kage_Ink")));
        }

        [Test]
        public void AKunai_AndACrescentsWave_KeepTheGenericBurst()
        {
            var (loop, kage, foe) = Fight("mumei", 3f);
            int landed = 0;
            loop.Context.Events.Published += (e => { if (e.Source == kage && e.Type == CombatEventType.Hit) landed++; });
            kage.input = new ScriptedInput().Add(3, dy: -1, buttons: "X");
            Step(loop, 60);
            Assert.AreEqual(1, landed, "the kunai");
            Assert.IsEmpty(Of(Stroke));
            Start(kage, foe, ((KatanaMoves)kage.moves).crescent, 3f);
            Step(loop, 60);
            Assert.Greater(landed, 1, "the wave");
            Assert.AreEqual(1, Of(Stroke).Count, "the cut that sends it");
            Assert.IsEmpty(Of(Hit));
        }

        // ---------------------------------------------------------------------------------------------- the fight
        [Test]
        public void TheFight_IsTheSame_WithTheInkDrawnOrNot()
        {
            List<string> Play(bool drawn)
            {
                var (loop, kage, foe) = Fight("kagetsu", 1.5f);
                if (drawn) Draw();
                var log = new List<string>();
                kage.input = new ScriptedInput().Add(4, buttons: "S").Add(14).Add(4, buttons: "S").Add(30).Add(3, fwd: 1, buttons: "S").Add(40)
                    .Add(3, buttons: "K").Add(40).Add(3, dy: -1, buttons: "S").Add(60);
                void Run(int frames)
                {
                    for (int i = 0; i < frames; i++)
                    {
                        bool ran = loop.StepHeadless();
                        log.Add($"{ran} {kage.state} {kage.moveFrame} {kage.Pos} {kage.meter} {foe.state} {foe.health} {foe.Pos} {foe.Posture}");
                    }
                }
                Run(260);
                Place(kage, foe, 1.4f);
                foe.input = new ScriptedInput().Add(200, buttons: "G");
                kage.input = new ScriptedInput().Add(30).Add(4, buttons: "S").Add(60);
                Run(100);
                return log;
            }
            var without = Play(false);
            Assert.IsTrue(without.Any(l => l.StartsWith("False")), "hitstops held some frames");
            CollectionAssert.AreEqual(without, Play(true));
            Assert.IsNotEmpty(Of(Hit));
            Assert.IsNotEmpty(Of(Guard));
        }

        static float Age(MeshRenderer stroke)
        {
            var block = new MaterialPropertyBlock();
            stroke.GetPropertyBlock(block);
            return block.GetFloat("_Age");
        }

        [Test]
        public void AHitstop_HoldsTheWholeStroke_WhileTheImpactPlaysOn()
        {
            var (loop, kage, foe) = Fight("mumei", 1.3f);
            Draw();
            Start(kage, foe, ((KatanaMoves)kage.moves).cleave, 1.3f);
            StepUntil(loop, () => Of(Hit).Count > 0, "the hit");
            Assert.IsTrue(loop.Context.Clock.InHitstop);
            var stroke = Painted.Single();
            float age = Age(stroke);
            Assert.GreaterOrEqual(age, .05f, "painted end to end");
            var sparks = _root.GetComponentsInChildren<MeshRenderer>().Single(r => r.name == "Sparks and flare").GetComponent<MeshFilter>().sharedMesh;
            Step(loop, 1);
            float spread = sparks.bounds.size.magnitude;
            int held = 0;
            for (; loop.Context.Clock.InHitstop; held++)
            {
                loop.StepHeadless();
                Assert.AreEqual(age, Age(stroke), 1e-5f, "held");
            }
            Assert.Greater(held, 3);
            Assert.Greater(sparks.bounds.size.magnitude, spread * 1.2f, "the sparks fly");
            Step(loop, 2);
            Assert.Greater(Age(stroke), age, "and on it burns");
        }

        // ---------------------------------------------------------------------------------------------- cleaning up
        [Test]
        public void ACutInterrupted_PaintsNoMore_AndBurnsOut()
        {
            var (loop, kage, foe) = Fight("mumei", 3f);
            Draw();
            Start(kage, foe, ((KatanaMoves)kage.moves).crownWheel, 3f);
            StepUntil(loop, () => Of(Stroke).Count == 1, "the first sweep");
            Step(loop, 1);
            Strike(foe, kage, Cut());
            Assert.AreEqual(FState.Hitstun, kage.state);
            Vector3 at = Painted.Single().transform.position;
            Step(loop, 2);
            Assert.AreEqual(at, Painted.Single().transform.position, "it stays where it was painted");
            Step(loop, 40);
            CollectionAssert.IsEmpty(Painted);
            Assert.AreEqual(1, Of(Stroke).Count, "the second beat never came");
        }

        [Test]
        public void ANewRound_AnotherWeapon_AndTheEndOfTheStage_TakeItAwayAtOnce()
        {
            var (loop, kage, foe) = Fight("mumei", 1.3f);
            Draw();
            void Paint()
            {
                Start(kage, foe, ((KatanaMoves)kage.moves).iai, 1.3f);
                _played.Clear();
                StepUntil(loop, () => Of(Hit).Count > 0, "a hit");
                Step(loop, 1);
                Assert.IsNotEmpty(Painted);
                Assert.IsTrue(Shown(_root, "Sparks and flare"));
            }
            Paint();
            kage.ResetForRound(-2f, 1f);
            CollectionAssert.IsEmpty(Painted, "a new round");
            Assert.IsFalse(Shown(_root, "Sparks and flare"));
            Paint();
            kage.EquipWeapon("mizuchi");
            CollectionAssert.IsEmpty(Painted, "a spear in hand");
            Assert.IsFalse(Shown(_root, "Sparks and flare"));
            kage.EquipWeapon("shinsen");
            Paint();
            int meshes = Resources.FindObjectsOfTypeAll<InkImpact>().Length;
            Assert.AreEqual(1, meshes, "one at a time");
            Object.DestroyImmediate(_root);
            Assert.IsEmpty(Resources.FindObjectsOfTypeAll<InkImpact>(), "nothing is left outside the stage");
        }

        [Test]
        public void DrawingIt_AllocatesNothingEachFrame()
        {
            var (loop, kage, foe) = Fight("mumei", 1.3f);
            Draw();
            Start(kage, foe, ((KatanaMoves)kage.moves).lowReap, 1.3f);
            StepUntil(loop, () => Of(Hit).Count > 0, "a hit");
            Step(loop, 2);
            var ink = _root.GetComponentInChildren<InkImpact>();
            void Frame() => ink.Advance(1f / 240f, 1f / 240f);
            Frame();
            Assert.IsTrue(ink.StrokeVisible);
            Assert.That(Frame, Is.Not.AllocatingGCMemory());
            Assert.IsTrue(ink.StrokeVisible);
        }

        [Test]
        public void ThePaint_IsInResources_AndReadBehindTheSplash()
        {
            foreach (string name in new[] { "Ink", "Radiance" })
            {
                var paint = Resources.Load<Material>("Kage/Ink/" + name);
                Assert.IsNotNull(paint, name);
                Assert.IsTrue(paint.shader.isSupported, name);
                CollectionAssert.Contains(Resources.LoadAll<Shader>("Kage"), paint.shader, "the splash compiles the shaders of this folder");
            }
            Assert.IsNotNull(Resources.Load<Texture2D>("Kage/Ink/Bristles"));
        }
    }
}
