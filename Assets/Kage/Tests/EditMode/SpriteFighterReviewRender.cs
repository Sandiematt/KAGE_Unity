using System.Collections.Generic;
using System.IO;
using System.Linq;
using Kage.CombatLab;
using Kage.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// Proof sheets of the sprite fighters (SAN-170): each one faces Kage on a road of the campaign and is drawn standing, walking, guarding,
    /// striking, struck, launched, lying, rising, knocked out and kneeling, at the fight camera's scale. A second sheet shows every blow on
    /// the frame its drawn weapon is furthest out, with a red cross where its hit point gets to. Kage has sheets of his own, facing a Footman, with one
    /// picture against Raikon and one with a spear, which shows his part set. Written to <c>KAGE_REVIEW_DIR</c>, else the project's Logs/sprites.
    /// </summary>
    [Explicit("Renders the sprite fighters' proof sheets. Requires a graphics device.")]
    public class SpriteFighterReviewRender
    {
        const int W = 960, H = 540, Columns = 3;
        const float Apart = 2.2f;

        static IEnumerable<string> Characters() => Resources.LoadAll<SpriteFighterSet>("Sprites").Select(s => s.name).Where(id => !SpriteRoster.IsKages(id));

        /// <summary>His weapons with a set of their own: the two katanas of another design, and those that are no katanas.</summary>
        static IEnumerable<string> KageWeapons() => new[] { "kagetsu", "shizuka" }.Concat(SpriteRoster.KageWeapons.Keys).Where(w => SpriteRoster.Get(SetOf(w)) != null);

        static string SetOf(string weapon) => SpriteRoster.KageKatanas.TryGetValue(weapon, out string set) ? set : SpriteRoster.KageWeapons[weapon];

        RenderTexture _rt;
        Camera _cam;
        CameraRig _rig;
        FightLoop _loop;
        Fighter _kage, _foe;
        float _x;
        int _phase;             // the boss phase every picture begins in

        readonly List<Texture2D> _shots = new();
        GameObject _root;
        SimulationMode2D _mode;
        RenderTexture _active;

        [SetUp]
        public void SetUp() { _phase = 0; _mode = Physics2D.simulationMode; _active = RenderTexture.active; }

        [TearDown]
        public void TearDown()
        {
            Clear();
            RenderTexture.active = _active;
            GameFeel.ManualClock = null;
            Physics2D.simulationMode = _mode;
        }

        void Clear()
        {
            foreach (var t in _shots) Object.DestroyImmediate(t);
            _shots.Clear();
            if (_root != null) Object.DestroyImmediate(_root);
            if (_rt == null) return;
            RenderTexture.active = null;
            _rt.Release();
            Object.DestroyImmediate(_rt);
        }

        static string Dir()
        {
            string dir = System.Environment.GetEnvironmentVariable("KAGE_REVIEW_DIR");
            if (string.IsNullOrEmpty(dir)) dir = Path.Combine(Application.dataPath, "..", "Logs", "sprites");
            Directory.CreateDirectory(dir);
            return dir;
        }

        /// <summary>The two in the arena of the foe's own stage when he is a boss or a sub-boss, else on a road of the campaign.</summary>
        void Stage(CharacterDef kage, CharacterDef foe)
        {
            Clear();
            _root = new GameObject("Sprite review");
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
            var fight = new FightBuilder(world, 170, manualClock: true);
            fight.Context.SpriteFighters = fight.Context.SimulateVisuals = true;
            if (BossArena.StageFor(foe.id) != null)
            {
                Assert.IsTrue(BossArena.TryBuild(world, _rig, foe.id));
                _x = 0f;
            }
            else
            {
                var road = StretchData.FromStage("act1.stretch4");
                StretchRoad.Build(world, road, fight.Context.Bounds, _rig);
                _x = (float)road.Encounters[0].X;
                fight.Context.Bounds.Set(_x - 7f, _x + 7f);
            }
            _kage = fight.Spawn(kage, 0, new ScriptedInput());
            _foe = fight.Spawn(foe, 1, new ScriptedInput());
            fight.Build().Begin();
            _loop = fight.Loop;
        }

        [TestCaseSource(nameof(Characters))]
        public void Render(string id)
        {
            States(id, id);
            var moves = SpriteFighterTests.MovesOf(_foe);
            Blows(_foe, moves, id);
            // and what lays a hazard, throws a projectile or waits
            Sheets(_foe, moves.Where(m => m.hazard != null || m.extraHazards.Count > 0 || m.HasProjectile ||
                m.hits.Count == 0 && _foe.Character.abilities.Any(a => _foe.AbilityMove(a) == m)).ToList(), id);
        }

        /// <summary>A boss's states in a later phase, with the stance his set has for it (&lt;id&gt;-phase3-states.png): Raikon in the storm.</summary>
        [TestCase(Raikon.Id, 3)]
        public void RenderPhase(string id, int phase)
        {
            _phase = phase - 1;
            States(id, $"{id}-phase{phase}");
        }

        /// <summary>The sheet of what he does besides his blows: standing, walking, struck, launched, knocked out, kneeling.</summary>
        void States(string who, string id)
        {
            Stage(CharacterCatalog.Get(KageCharacter.Id), CharacterCatalog.Get(who));

            Place(); Step(20); Take(id, "1-idle");
            Place(); _foe.input = new ScriptedInput().Add(60, fwd: 1); Step(24); Take(id, "2-walk");
            Place(); _foe.input = new ScriptedInput().Add(60, buttons: "G"); Step(40); Take(id, "3-guard");
            // a foe with no ability of his own shows the first blow of his set
            var all = SpriteFighterTests.MovesOf(_foe);
            // the phase's own kit first; Raikon's first four abilities are retired, and no phase enables them
            var before = _phase > 0 ? _foe.Phases.Boss.phases[_phase - 1].abilities : new string[0];
            var kit = _phase > 0 || who == Raikon.Id ? _foe.Phases.Boss.phases[_phase].abilities.Except(before) : _foe.Character.abilities;
            var ability = kit.Select(_foe.AbilityMove).Concat(all).First(m => m != null && m.hits.Count > 0);
            Place(1.7f); _foe.StartMove(ability); Step(ability.hits[0].from - 8); Take(id, "4-windup");
            Step(8); Take(id, "5-strike");
            Place(); Hit(_kage, _foe, new HitWindow { dmg = 1, level = HitLevel.Mid, stun = 24, kb = new Vector2(1.5f, 0f), heavy = true }); Step(6); Take(id, "6-hit");
            Hit(_kage, _foe, new HitWindow { dmg = 1, level = HitLevel.Mid, stun = 20, kb = new Vector2(2f, 5.5f), launch = true, heavy = true });
            Step(3); Until(() => _foe.rb.linearVelocity.y <= 0f); Debug.Log($"[Launch] {_foe.state}, feet {_foe.Pos.y:F2} m up"); Take(id, "7-launched");
            Until(() => _foe.state == FState.Down); Step(25); Take(id, "8-down");
            Until(() => _foe.move == _foe.moves.getUp); Step(_foe.moves.getUp.total / 2); Take(id, "9-getup");
            Place(); _foe.health = 1f; Hit(_kage, _foe, new HitWindow { dmg = 9, level = HitLevel.Mid, stun = 20, kb = new Vector2(2f, 2f), heavy = true });
            for (int i = 0; i < 200 && _foe.Sprites.Exposure < 10.5f; i++) _loop.StepHeadless();
            Take(id, "10-ko-falling");
            Step(200); Debug.Log($"[Knock-out] lies {_foe.Sprites.X - _x - Apart / 2:F2} m from where he stood"); Take(id, "11-ko");
            _foe.StoryKneel(_kage, true); Step(60); Take(id, "12-kneel");
            // an afterimage as Vfx.Ghost paints it, a hit's flash half gone, and a body half dissolved
            Place(); Step(10);
            var ghost = _foe.rig.Snapshot(Color.white, _foe.rig.baseOrder - 40, silhouette: true);
            ghost.transform.position += Vector3.right * .5f;
            foreach (var r in ghost.GetComponentsInChildren<MeshRenderer>())
            {
                var block = new MaterialPropertyBlock();
                r.GetPropertyBlock(block);
                block.SetVector(MeshKit.PropColor, new Vector4(1f, 1f, 1f, .55f));
                block.SetColor(MeshKit.PropFlashColor, _foe.fxMain);
                block.SetFloat(MeshKit.PropFlash, 1f);
                r.SetPropertyBlock(block);
            }
            Take(id, "13-afterimage");
            Object.DestroyImmediate(ghost);
            _foe.rig.Flash(Color.white, .95f, 14f); Step(1); Take(id, "14-flash");
            Step(30); _foe.rig.SetAlpha(.4f); Step(1); Take(id, "15-fading");
            _foe.rig.SetAlpha(1f);
            // as a story scene may stand him: his back to Kage
            Place(); _foe.StoryFacing = true; _foe.SetFacing(1f, true); Step(20); Take(id, "16-back-turned");
            _foe.StoryFacing = false;
            Sheet(_shots, Path.Combine(Dir(), id + "-states.png"));
        }

        static CharacterDef With(string weapon)
        {
            var def = CharacterCatalog.Get(KageCharacter.Id);
            def.weaponId = weapon;
            def.family = WeaponFamilies.FamilyIdOf(weapon);
            return def;
        }

        /// <summary>Kage with a weapon that has a set of its own: his states, and every blow of his moves with it (kage_onikiri-states.png, -blows.png).</summary>
        [TestCaseSource(nameof(KageWeapons))]
        public void RenderKageWeapon(string weapon)
        {
            string id = SetOf(weapon);
            Stage(With(weapon), CharacterCatalog.Get("order_footman"));
            void Do(string name, int frames, ScriptedInput input, float apart = Apart) { Place(apart); _kage.input = input; Step(frames); Take(id, name); }
            Do("01-idle", 20, new ScriptedInput());
            Do("02-walk", 12, new ScriptedInput().Add(60, fwd: 1), 3.4f);
            Do("03-run", 40, new ScriptedInput().Add(60, fwd: 1), 5f);
            Do("04-jump-rising", 6, new ScriptedInput().Add(60, dy: 1));
            Do("05-crouch", 20, new ScriptedInput().Add(60, dy: -1));
            Do("06-guard", 20, new ScriptedInput().Add(60, buttons: "G"));
            Do("07-back-step", 8, new ScriptedInput().Add(60, tapBack: true));
            // with his hands free: a katana is in its scabbard then, and it is still this one
            Do("07-kick", 9, new ScriptedInput().Add(60, buttons: "K"), 1.6f);
            Do("07-roll", 9, new ScriptedInput().Add(60, tapFwd: true), 3f);
            Place(); Hit(_foe, _kage, new HitWindow { dmg = 1, level = HitLevel.Mid, stun = 24, kb = new Vector2(1.5f, 0f), heavy = true }); Step(6); Take(id, "08-hit");
            Place(); Hit(_foe, _kage, new HitWindow { dmg = 1, level = HitLevel.Mid, stun = 20, kb = new Vector2(2f, 5.5f), launch = true, heavy = true });
            Step(4); Take(id, "09-launched"); Until(() => _kage.state == FState.Down); Step(25); Take(id, "10-down");
            Until(() => _kage.move == _kage.moves.getUp || _kage.move == _kage.moves.getUpFront); Step(12); Take(id, "11-getup");
            Place(); _kage.health = 1f; Hit(_foe, _kage, new HitWindow { dmg = 9, level = HitLevel.Mid, stun = 20, kb = new Vector2(2f, 2f), heavy = true }); Step(200);
            Take(id, "20-ko");
            Sheet(_shots, Path.Combine(Dir(), id + "-states.png"));

            Clear();
            Stage(With(weapon), CharacterCatalog.Get("order_footman"));
            Blows(_kage, SpriteFighterTests.MovesOf(_kage), id);
        }

        /// <summary>
        /// His falls, a picture every third frame from the blow until he is up: launched, juggled, thrown, struck from behind; and knocked out on his
        /// feet and in the air, every seventh frame with the camera on him (kage-fall-&lt;route&gt;.png). The deck is the bottom edge of the ground under him.
        /// </summary>
        [TestCase("launch")]
        [TestCase("juggle")]
        [TestCase("thrown")]
        [TestCase("behind")]
        [TestCase("ko-in-the-air")]
        [TestCase("ko")]
        public void RenderKageFall(string route)
        {
            Stage(With("mumei"), CharacterCatalog.Get("order_footman"));
            Place(route == "thrown" ? .8f : 2f);
            Step(10);
            var blow = new HitWindow { dmg = 1, level = HitLevel.Mid, stun = 20, kb = new Vector2(2f, 5.5f), launch = true, heavy = true };
            var second = new HitWindow { dmg = 1, level = HitLevel.Mid, stun = 20, kb = new Vector2(1.5f, 4f), launch = true, heavy = true };
            if (route == "thrown") _foe.StartMove(_foe.moves.throwGrab);
            else if (route == "ko") { _kage.health = 1f; Hit(_foe, _kage, blow); }
            else if (route == "behind")
            {
                _kage.ResetForRound(_x - 1f, -1f);
                _kage.BeginFight();
                // his back to it in the first picture: a step of the fight would turn him round
                typeof(Fighter).GetMethod("DrawSprites", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(_kage, new object[] { 0f, 0f });
                Take(null, route);
                Hit(_foe, _kage, blow);
            }
            else Hit(_foe, _kage, blow);
            int every = route.StartsWith("ko") ? 7 : 3;
            for (int frame = 0; frame < 36 * every && _shots.Count < 36; frame++)
            {
                if (route == "juggle" && frame is 16 or 34) Hit(_foe, _kage, second);
                if (route == "ko-in-the-air" && frame == 9) { _kage.health = 1f; Hit(_foe, _kage, second); }
                if (frame % every == 0) Take(null, route);
                if (_kage.state == FState.Idle && frame > 30) break;
                Step(1);
            }
            Sheet(_shots, Path.Combine(Dir(), $"kage-fall-{route}.png"), 6);
        }

        /// <summary>A foe launched, and knocked out on his feet, a picture every few frames (foe-fall-&lt;id&gt;.png).</summary>
        [TestCase("kuroe"), TestCase("garan"), TestCase("hisame"), TestCase("shiden"), TestCase("raikon"), TestCase("order_ironclad"), TestCase("hollow_husk")]
        public void RenderFoeFall(string id)
        {
            Stage(With("mumei"), CharacterCatalog.Get(id));
            foreach (bool out_ in new[] { false, true })
            {
                Place(2f);
                Step(10);
                if (out_) _foe.health = 1f;
                Hit(_kage, _foe, new HitWindow { dmg = 1, level = HitLevel.Mid, stun = 20, kb = new Vector2(2f, out_ ? 2.5f : 5.5f), launch = true, heavy = true });
                int every = out_ ? 7 : 5, until = _shots.Count + 18;
                for (int frame = 0; _shots.Count < until; frame++)
                {
                    if (frame % every == 0) Take(null, out_ ? "ko" : "launch");
                    Step(1);
                }
            }
            Sheet(_shots, Path.Combine(Dir(), $"foe-fall-{id}.png"), 6);
        }

        [Test]
        public void RenderKage()
        {
            const string id = "kage";
            var foe = CharacterCatalog.Get("order_footman");
            Stage(With("mumei"), foe);
            void Do(string name, int frames, ScriptedInput input, float apart = Apart) { Place(apart); _kage.input = input; Step(frames); Take(id, name); }
            Do("01-idle", 20, new ScriptedInput());
            Do("02-walk", 12, new ScriptedInput().Add(60, fwd: 1), 3.4f);
            Do("03-run", 40, new ScriptedInput().Add(60, fwd: 1), 5f);
            Do("04-jump-rising", 6, new ScriptedInput().Add(60, dy: 1));
            Step(16); Take(id, "05-jump-top");
            Until(() => _kage.state == FState.Land); Step(1); Take(id, "06-landing");
            Do("07-crouch", 20, new ScriptedInput().Add(60, dy: -1));
            Do("08-guard", 20, new ScriptedInput().Add(60, buttons: "G"));
            foreach (int f in new[] { 4, 9, 14, 22 }) Do($"09-dodge-{f:D2}", f, new ScriptedInput().Add(60, tapFwd: true), 3f);
            Do("10-back-step", 8, new ScriptedInput().Add(60, tapBack: true));
            Place(.8f); _kage.StartMove(_kage.moves.throwGrab); Step(20); Take(id, "11-throw");
            Do("12-kunai", 9, new ScriptedInput().Add(60, dy: -1, buttons: "X"));
            Place(); Hit(_foe, _kage, new HitWindow { dmg = 1, level = HitLevel.Mid, stun = 24, kb = new Vector2(1.5f, 0f), heavy = true }); Step(6); Take(id, "13-hit");
            Place(.8f); _foe.StartMove(_foe.moves.throwGrab); Until(() => _kage.state == FState.Thrown); Step(12); Take(id, "14-thrown");
            Place(); Hit(_foe, _kage, new HitWindow { dmg = 1, level = HitLevel.Mid, stun = 20, kb = new Vector2(2f, 5.5f), launch = true, heavy = true });
            Step(4); Take(id, "15-launched-rising"); Until(() => _kage.rb.linearVelocity.y <= 0f); Take(id, "16-launched-top");
            Until(() => _kage.state == FState.Down); Step(25); Take(id, "17-down");
            Until(() => _kage.move == _kage.moves.getUp || _kage.move == _kage.moves.getUpFront); Step(8); Take(id, "18-getup-early"); Step(10); Take(id, "19-getup-late");
            Place(); _kage.health = 1f; Hit(_foe, _kage, new HitWindow { dmg = 9, level = HitLevel.Mid, stun = 20, kb = new Vector2(2f, 2f), heavy = true }); Step(200);
            Debug.Log($"[Knock-out] lies {_kage.Sprites.X - _x + Apart / 2:F2} m from where he stood"); Take(id, "20-ko");
            Sheet(_shots, Path.Combine(Dir(), "kage-states.png"));

            Clear();
            Stage(With("kagetsu"), foe);
            Blows(_kage, _kage.moves.All.Append(_kage.Style.riposte), "kage");
            Stage(With("shizuka"), foe);
            Blows(_kage, _kage.moves.All.Where(m => m.id.StartsWith("shizuka.")), "kage-shizuka");

            Stage(With("mumei"), CharacterCatalog.Get(Raikon.Id));
            Place(2.6f); Step(10); _kage.StartMove(((KatanaMoves)_kage.moves).iai); Step(9); Take(id, "vs-raikon");
            var geared = With("mizuchi");
            geared.armor = "mugen_yoroi";
            Stage(geared, foe);
            Place(3f); Step(30); Take(id, "with-a-spear");
            geared = With("shizuka");
            geared.armor = "mugen_yoroi";
            geared.hairstyle = "ash_dragon";
            Stage(geared, foe);
            Place(3f); Step(30); Take(id, "with-a-katana-in-legendary-gear");
        }

        /// <summary>A sheet of every blow of a fighter's moves, each on the frame the drawn weapon is furthest out, with a cross where its hit point gets to.</summary>
        void Blows(Fighter f, IEnumerable<MoveDef> moves, string name)
        {
            foreach (var t in _shots) Object.DestroyImmediate(t);
            _shots.Clear();
            var cross = new GameObject("Hit point").transform;
            cross.SetParent(_root.transform, false);
            MeshKit.MakeRenderer("A", cross, MeshKit.PolyShared(Bar(.12f, .015f), Color.red, "A"), MeshKit.Alpha, 9000);
            MeshKit.MakeRenderer("B", cross, MeshKit.PolyShared(Bar(.015f, .12f), Color.red, "B"), MeshKit.Alpha, 9000);
            foreach (var move in moves.Where(m => m != null).Distinct())
                foreach (var w in move.hits)
                {
                    // once through to find how far the skeleton's hit point gets and when the drawn weapon is furthest out, once more to there
                    float far = float.MinValue, drawn = float.MinValue;
                    Vector2 lands = default;
                    int at = -1;
                    Begin(f, move);
                    for (int i = 1; i <= move.total; i++)
                    {
                        _loop.StepHeadless();
                        if (f.move != move) break;
                        if (f.moveFrame < w.from || f.moveFrame > w.to) continue;
                        Vector2 tip = SpriteFighterTests.Tip(f, w) - f.Pos;
                        if (tip.x * f.facing > far) { far = tip.x * f.facing; lands = tip; }
                        float reach = (f.Sprites.Contact.x - f.Pos.x) * f.facing;
                        if (reach > drawn) { drawn = reach; at = f.moveFrame; }
                    }
                    if (at < 0) continue;
                    // by the move's own frame: a blow that lands holds the fight still for a moment
                    Begin(f, move);
                    Until(() => f.move != move || f.moveFrame >= at);
                    cross.position = f.Pos + lands;
                    _shots.Add(Shot(null, move.id));
                    Debug.Log($"[Blow sheet] {name} {_shots.Count}: {move.id} frame {f.moveFrame}, {f.Sprites.Clip.id} {f.Sprites.Exposure:F1}");
                }
            Sheet(_shots, Path.Combine(Dir(), name + "-blows.png"));
            Object.DestroyImmediate(cross.gameObject);
        }

        /// <summary>
        /// What a move does without the weapon: just after it lays or throws each thing, and as each hazard bursts, with a red frame round the ground a
        /// hazard strikes. A move that only waits is shown at a fifth, two fifths and three fifths of its length.
        /// </summary>
        void Sheets(Fighter f, List<MoveDef> moves, string name)
        {
            if (moves.Count == 0) return;
            foreach (var t in _shots) Object.DestroyImmediate(t);
            _shots.Clear();
            foreach (var move in moves)
            {
                foreach (var h in f.ctx.Hazards.ToArray()) h.Kill();
                Begin(f, move);
                var seen = new HashSet<Object>(f.ctx.Projectiles.Concat<Object>(f.ctx.Hazards));
                var struck = new HashSet<Hazard>();
                var due = new HashSet<int>();
                if (move.hazard == null && move.extraHazards.Count == 0 && !move.HasProjectile) due.UnionWith(new[] { 1, 2, 3 }.Select(i => move.total * i / 5));
                for (int i = 1; i <= move.total + 40; i++)
                {
                    _loop.StepHeadless();
                    var hazards = f.ctx.Hazards.Where(h => h.Owner == f).ToList();
                    foreach (Object made in hazards.Concat<Object>(f.ctx.Projectiles.Where(p => p.Owner == f))) if (seen.Add(made)) due.Add(i + 3);
                    if (hazards.Count(h => h.Struck && struck.Add(h)) > 0) due.Add(i);
                    if (!due.Contains(i)) continue;
                    var marks = hazards.Where(h => h != null).Select(h => Frame(h.Centre, h.Def.size, h.Struck ? Color.red : new Color(1f, .6f, .1f))).ToList();
                    _shots.Add(Shot(null, move.id));
                    foreach (var mark in marks) Object.DestroyImmediate(mark);
                    Debug.Log($"[Cast sheet] {name} {_shots.Count}: {move.id} step {i}, {f.Sprites.Clip.id} {f.Sprites.Exposure:F1}");
                }
            }
            Sheet(_shots, Path.Combine(Dir(), name + "-casts.png"));
        }

        GameObject Frame(Vector2 centre, Vector2 size, Color colour)
        {
            var frame = new GameObject("Hazard");
            frame.transform.SetParent(_root.transform, false);
            frame.transform.position = centre;
            foreach (var (x, y, w, h) in new[] { (0f, .5f, .5f, 0f), (0f, -.5f, .5f, 0f), (.5f, 0f, 0f, .5f), (-.5f, 0f, 0f, .5f) })
            {
                var at = new Vector2(x * size.x, y * size.y);
                MeshKit.MakeRenderer("Edge", frame.transform, MeshKit.PolyShared(Bar(w * size.x + .015f, h * size.y + .015f).Select(p => p + at).ToArray(), colour, "Edge"), MeshKit.Alpha, 9000);
            }
            return frame;
        }

        void Begin(Fighter f, MoveDef move)
        {
            Place(3f);
            if (move.airborne) f.rb.position = f.transform.position = new Vector2(f.Pos.x, 1.1f);
            f.StartMove(move);
        }

        void Take(string id, string name) => _shots.Add(Shot(id, name));

        /// <summary>
        /// Every boss's shove (<see cref="PushAway"/>) against a Kage who crowds him, from the telegraph to where it leaves them, to &lt;id&gt;-shove.png: the stance,
        /// the windup, the blow, Kage thrown back, and both standing again. Those with no sprite set are drawn by their part sets.
        /// </summary>
        [TestCaseSource(typeof(BossSpamReport), nameof(BossSpamReport.Bosses))]
        [TestCase(OrderIronclad.Id), TestCase(OrderShieldbearer.Id), TestCase(OrderChainthrower.Id)]
        public void RenderShove(string id)
        {
            Stage(CharacterCatalog.Get(KageCharacter.Id), CharacterCatalog.Get(id));
            for (int phase = 0; phase < Mathf.Min(2, _foe.Phases?.Count ?? 1); phase++)
            {
                Place(1f);
                _foe.Phases?.JumpTo(phase);
                var move = _foe.AbilityIds.Where(_foe.AbilityEnabled).Where(a => AbilityCatalog.Get(a).pushAway).Select(_foe.AbilityMove).First();
                if (phase > 0 && _foe.CharacterId != Garan.Id) break;       // only his is another one with the cleaver out
                Step(6);
                _foe.StartMove(move);
                int first = move.hits[^1].from;
                foreach (int at in new[] { 2, first / 2, first - 2, first + 2, first + 5, first + 12, first + 22, move.total - 1, move.total + 14 })
                {
                    for (int guard = 0; guard < 200 && _foe.move == move && _foe.IsAttacking && _foe.moveFrame < at; guard++) _loop.StepHeadless();
                    if (at >= move.total) Step(14);
                    Take(null, id);
                }
            }
            Sheet(_shots, Path.Combine(Dir(), id + "-shove.png"));
        }

        /// <summary>
        /// A sub-boss's close-range attacks (<see cref="CloseQuarters"/>) on a Kage who stands against him, to &lt;id&gt;-inside.png: a row or two for each, the windup and
        /// the blow of every one of them, then where it leaves the two.
        /// </summary>
        [TestCaseSource(typeof(CloseQuartersTests), nameof(CloseQuartersTests.SubBosses))]
        public void RenderInside(string id)
        {
            Stage(CharacterCatalog.Get(KageCharacter.Id), CharacterCatalog.Get(id));
            var done = new HashSet<string>();
            for (int phase = 0; phase < _foe.Phases.Count; phase++)
            {
                _foe.Phases.JumpTo(phase);
                foreach (var ability in _foe.AbilityIds.Where(_foe.AbilityEnabled).Where(a => AbilityCatalog.Get(a).inside).Where(done.Add).ToList())
                {
                    Place(1f);
                    _foe.Phases.JumpTo(phase);
                    var move = _foe.AbilityMove(ability);
                    Step(6);
                    _foe.StartMove(move);
                    var at = new List<int> { 3 };
                    foreach (var w in move.hits) at.AddRange(new[] { w.from - 3, w.from + 1, w.to + 1 });
                    at.AddRange(new[] { (move.hits[^1].to + move.total) / 2, move.total + 10 });
                    while (at.Count % Columns != 0) at.Add(at[^1] + 6);
                    foreach (int frame in at)
                    {
                        for (int guard = 0; guard < 200 && _foe.move == move && _foe.IsAttacking && _foe.moveFrame < frame; guard++) _loop.StepHeadless();
                        if (frame >= move.total) Step(8);
                        _x = (_kage.Pos.x + _foe.Pos.x) / 2f;
                        Take(null, id);
                    }
                }
            }
            Sheet(_shots, Path.Combine(Dir(), id + "-inside.png"));
        }

        /// <summary>Consecutive drawn frames of a real fight against a Kage who keeps pressing, every second one, to &lt;id&gt;-fight.png. Set KAGE_FROM to begin elsewhere.</summary>
        [TestCaseSource(nameof(Characters))]
        public void RenderFight(string id)
        {
            Stage(CharacterCatalog.Get(KageCharacter.Id), CharacterCatalog.Get(id));
            Place();
            _kage.input = new BossSpamReport.Spammer("PPKS");
            _foe.input = new AIInputSource { level = .6f };
            Step(int.TryParse(System.Environment.GetEnvironmentVariable("KAGE_FROM"), out int from) ? from : 120);
            for (int i = 0; i < 48; i++)
            {
                Step(2);
                _kage.health = _kage.maxHealth; _foe.health = _foe.maxHealth;
                _x = (_kage.Pos.x + _foe.Pos.x) / 2f;
                Take(null, id);
            }
            Sheet(_shots, Path.Combine(Dir(), id + "-fight.png"));
        }

        static Vector2[] Bar(float x, float y) => new[] { new Vector2(-x, -y), new Vector2(x, -y), new Vector2(x, y), new Vector2(-x, y) };

        void Place(float apart = Apart)
        {
            _kage.ResetForRound(_x - apart / 2, 1f);
            _foe.ResetForRound(_x + apart / 2, -1f);
            _kage.input = new ScriptedInput();
            _foe.input = new ScriptedInput();
            _kage.BeginFight();
            _foe.BeginFight();
            if (_phase > 0) _foe.Phases.JumpTo(_phase);
        }

        static void Hit(Fighter from, Fighter to, HitWindow w) => to.ReceiveHit(new HitInfo
        {
            attacker = from, w = w, dmg = w.dmg, kb = new Vector2(w.kb.x * from.facing, w.kb.y), contact = to.Pos + Vector2.up, moveId = "test", window = -1,
        });

        void Step(int frames) { for (int i = 0; i < frames; i++) _loop.StepHeadless(); }

        void Until(System.Func<bool> done) { for (int i = 0; i < 400 && !done(); i++) _loop.StepHeadless(); }

        Texture2D Shot(string id, string name)
        {
            _rig.useOverride = true;
            _rig.overrideSize = 1.9f;
            _rig.overrideCenter = new Vector2(name == "11-ko" ? _foe.Sprites.X : name is "20-ko" or "ko" or "ko-in-the-air" ? _kage.Sprites.X : _x, 1.35f);
            _rig.Snap();
            _cam.Render();
            RenderTexture.active = _rt;
            var shot = new Texture2D(W, H, TextureFormat.RGB24, false);
            shot.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            shot.Apply();
            if (id != null) File.WriteAllBytes(Path.Combine(Dir(), $"{id}-{name}.png"), shot.EncodeToPNG());
            return shot;
        }

        static void Sheet(List<Texture2D> shots, string path, int columns = Columns)
        {
            columns = Mathf.Max(columns, (shots.Count + 29) / 30);      // a texture ends at 16384 pixels, thirty rows: Raikon has the most moves
            int rows = (shots.Count + columns - 1) / columns;
            var sheet = new Texture2D(columns * W, rows * H, TextureFormat.RGB24, false);
            for (int i = 0; i < shots.Count; i++) sheet.SetPixels(i % columns * W, (rows - 1 - i / columns) * H, W, H, shots[i].GetPixels());
            sheet.Apply();
            File.WriteAllBytes(path, sheet.EncodeToPNG());
            Object.DestroyImmediate(sheet);
        }
    }
}
