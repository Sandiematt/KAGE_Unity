using System.Collections.Generic;
using System.Linq;
using Kage.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// The nine weapons of the second phase (docs/act3-design.md) in the shared registries, and the hooks their styles can set
    /// (docs/weapon-styles.md "Hooks of the second phase"): each hook in a headless fight, on a style made for the test.
    /// </summary>
    public class SecondPhaseWeaponTests
    {
        static readonly (string id, string family, string tier, int price)[] Nine =
        {
            ("kannuki", "twin", "rare", 1200), ("hibari", "katana", "rare", 1500), ("tetsugan", "cleaver", "rare", 1800),
            ("yamaneko", "twin", "epic", 2600), ("shiranui", "spear", "epic", 3000), ("kurokiba", "cleaver", "epic", 3400),
            ("nisshoku", "twin", "legendary", 6000), ("ryujin", "spear", "legendary", 7000), ("tenkai", "tachi", "legendary", 8500),
        };

        static IEnumerable<string> Ids => Nine.Select(w => w.id);
        static IEnumerable<string> FirstPhase => WeaponStyles.All.Select(s => s.weaponId).Where(id => GameRules.PhaseOf(id) == WeaponPhase.First);

        readonly List<GameObject> _roots = new();
        SimulationMode2D _mode;

        [SetUp]
        public void SetUp() => _mode = Physics2D.simulationMode;

        [TearDown]
        public void TearDown()
        {
            foreach (var go in _roots) if (go != null) Object.DestroyImmediate(go);
            _roots.Clear();
            Tuning.ClearOverrides();
            GameFeel.ManualClock = null;
            GameFeel.trauma = GameFeel.punch = 0f;
            Physics2D.simulationMode = _mode;
        }

        // ---------------------------------------------------------------- the registries

        [Test]
        public void Each_is_a_row_with_its_family_tier_and_price_and_no_lock()
        {
            CollectionAssert.AreEqual(GameRules.SecondPhaseWeapons, Ids);
            CollectionAssert.AreEqual(GameRules.SecondPhaseWeapons, JsTables.SecondPhaseRows.Select(w => w.Id));
            foreach (var (id, family, tier, price) in Nine)
            {
                var item = GameRules.Item(GearKind.Weapons, id);
                Assert.AreEqual((tier, price, false), (item.Tier, item.Price, item.Exclusive), id);
                Assert.AreEqual(family, WeaponFamilies.FamilyIdOf(id), id);
                Assert.IsNotEmpty(item.Weapon.Desc, id);
                Assert.IsNotEmpty(item.Weapon.Lore, id);
                var x = WeaponStats.Combat(id, 1);
                Assert.AreEqual((1f, 1f, 1f), (x.dmg, x.speed, x.reach), id + ": its moves say what it deals");
            }
        }

        [TestCaseSource(nameof(Ids))]
        public void Each_has_a_style_effects_and_a_rage_art_of_its_own_and_no_finisher(string id)
        {
            Assert.AreEqual(id, WeaponStyles.Of(id)?.weaponId);
            Assert.IsNotNull(WeaponFx.For(null, id));
            Assert.AreEqual(id, RageArt.For(id)?.WeaponId);
            Assert.AreEqual(FinisherWeapon.Bare, Finishers.WeaponOf(id, WeaponFamilies.FamilyIdOf(id)));
            Assert.IsFalse(Finishers.LeavesWeapon(id));
        }

        /// <summary>A stand-in that names a clip the set does not have shows nothing: he would stand as the blow before left him.</summary>
        [TestCaseSource(nameof(Ids))]
        public void Its_rage_art_is_cut_out_of_clips_that_its_set_has(string id)
        {
            var any = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var (loop, kage, _, press) = Fight(WeaponStyles.Of("mumei"), -.85f, .85f);
            kage.EquipWeapon(id);
            kage.meter = 100f;
            press.Add(1, buttons: "R").Add(2000);
            Run(loop, 2);
            Assert.IsNotNull(kage.Art, id);
            var clips = SpriteRoster.Get(SpriteRoster.KageSet(id)).Clips;
            Assert.IsFalse(clips.ContainsKey(kage.Art.Clip), "it has no clip of its own, so the stand-ins show it");
            var cuts = (List<(int from, int frames, string clip, float first, float last)>)typeof(RageArt).GetField("_standIns", any).GetValue(kage.Art);
            Assert.IsNotEmpty(cuts);
            int from = 0;
            foreach (var cut in cuts)
            {
                Assert.IsTrue(clips.TryGetValue(cut.clip, out var clip), cut.clip);
                Assert.That(cut.first, Is.InRange(0f, clip.frameCount), cut.clip);
                Assert.That(cut.last, Is.InRange(0f, clip.frameCount), cut.clip);
                Assert.That(cut.from, Is.InRange(from, kage.Art.Total), cut.clip + ": in the order of their frames");
                from = cut.from;
            }
        }

        [TestCaseSource(nameof(Ids))]
        public void Each_is_drawn_by_a_set_that_exists(string id) =>
            Assert.IsNotNull(SpriteRoster.Get(SpriteRoster.KageSet(id)), SpriteRoster.KageSet(id));

        [Test]
        public void The_weapons_of_the_first_phase_set_no_hook()
        {
            foreach (string id in FirstPhase)
            {
                var s = WeaponStyles.Of(id);
                Assert.IsNull(s.grip, id);
                Assert.AreEqual((0f, 0f, 0), (s.bladeLength, s.rearTo, s.lastMomentFrames), id);
                foreach (var hook in new object[] { s.soundsLike, s.cancels, s.braces, s.chargeMoves, s.chargeSpends, s.placeMarks, s.placeAnswers, s.catchMoves, s.pulls, s.airStrikeAfter })
                    Assert.IsNull(hook, id);
            }
        }

        // ---------------------------------------------------------------- the hooks

        (FightLoop loop, Fighter kage, Fighter foe, ScriptedInput press) Fight(WeaponStyle style, float kageX, float foeX)
        {
            var root = new GameObject("SecondPhase");
            _roots.Add(root);
            var b = new FightBuilder(root.transform, 312, manualClock: true);
            b.AddGround();
            var press = new ScriptedInput();
            var def = CharacterCatalog.Get(KageCharacter.Id).Clone();
            def.weaponId = "mumei";
            var kage = b.Spawn(def, 0, press);
            var foe = b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 1, new ScriptedInput());
            b.Build().Begin();
            float way = Mathf.Sign(foeX - kageX);
            kage.ResetForRound(kageX, way); kage.BeginFight();
            foe.ResetForRound(foeX, -way); foe.BeginFight();
            b.Loop.StepHeadless();
            typeof(Fighter).GetProperty(nameof(Fighter.Style)).SetValue(kage, style);
            return (b.Loop, kage, foe, press);
        }

        static void Run(FightLoop loop, int frames) { for (int i = 0; i < frames; i++) loop.StepHeadless(); }

        /// <summary>A blow that lands on whoever stands near, on frame 5.</summary>
        static MoveDef Blow(string id, Vector2 kb, int total = 30) => new MoveDef(id, id, total)
            .Key(0, PoseLib.Stance()).Key(total, PoseLib.Stance())
            .Hit(5, 6, new[] { HitPoint.Fist }, 3, HitLevel.Mid, kb, stun: 24, hitstop: 0, radius: 0.9f);

        [Test]
        public void A_charge_is_stored_by_one_blow_and_spent_by_another_and_a_clean_hit_clears_it()
        {
            var (loop, kage, foe, _) = Fight(new WeaponStyle
            {
                weaponId = "test", chargeMoves = new[] { "moon" }, chargeSpends = new[] { new ChargeSpend { moveId = "sun", launch = new Vector2(1f, 6f), bounce = true } },
            }, -0.4f, 0.4f);
            kage.StartMove(Blow("moon", Vector2.zero));
            Run(loop, 10);
            Assert.AreEqual(1, kage.StyleCharge, "the moon stores one");
            var sun = Blow("sun", Vector2.zero);
            kage.StartMove(sun);
            Run(loop, 8);
            Assert.AreEqual(0, kage.StyleCharge, "the sun spends it");
            Assert.AreEqual(FState.Launched, foe.state, "and throws the foe up");
            Assert.IsFalse(sun.hits[0].launch, "the move itself is as it was");

            foe.ResetForRound(0.4f, -1f); foe.BeginFight();
            kage.StartMove(Blow("moon", Vector2.zero));
            Run(loop, 10);
            Assert.AreEqual(1, kage.StyleCharge);
            foe.ResetForRound(0.4f, -1f); foe.BeginFight();
            foe.StartMove(Blow("foe", Vector2.zero));
            Run(loop, 40);
            Assert.AreEqual(0, kage.StyleCharge, "a clean hit taken clears it");
        }

        [Test]
        public void A_hook_pulls_a_step_in_and_never_through_him()
        {
            var pull = new WeaponStyle { weaponId = "test", pulls = new[] { new HookPull { moveId = "hook", window = -1, metres = 3f, frames = 10 } } };
            var (loop, kage, foe, _) = Fight(pull, -0.6f, 0.6f);
            kage.StartMove(Blow("hook", new Vector2(4f, 0f)));
            Run(loop, 25);
            float apart = foe.Pos.x - kage.Pos.x;
            Assert.Less(apart, 1.1f, "he is drawn in");
            Assert.GreaterOrEqual(apart, Fighter.PushWidth - 0.02f, "as far as a body's width");
        }

        [Test]
        public void A_place_is_answered_once_by_a_step_that_stops_at_the_foe()
        {
            var step = new MoveDef("step", "step", 30).Key(0, PoseLib.Stance()).Key(30, PoseLib.Stance());
            var (loop, kage, foe, press) = Fight(new WeaponStyle
            {
                weaponId = "test", placeMarks = new[] { new PlaceMark { moveId = "breach" } },
                placeAnswers = new[] { new PlaceAnswer { forward = 1, move = step, stepFrom = 1, stepTo = 8 } },
            }, -0.6f, 0.6f);
            kage.StartMove(Blow("breach", new Vector2(0.5f, 0f), 12));
            Run(loop, 14);
            Assert.Greater(kage.StylePlaceLeft, 0, "the blow left its place");
            press.Add(1, fwd: 1, buttons: "S").Add(200);
            for (int i = 0; i < 10 && kage.move != step; i++) loop.StepHeadless();
            Assert.AreSame(step, kage.move, "Forward + Weapon answers it");
            Assert.AreEqual(0, kage.StylePlaceLeft, "and uses it up");
            Run(loop, 14);
            Assert.GreaterOrEqual(foe.Pos.x - kage.Pos.x, Fighter.PushWidth - 0.02f, "he stops short of the foe");
        }

        [Test]
        public void A_rush_onto_the_brace_is_shoved_and_a_foe_that_stands_is_not()
        {
            var shove = Blow("shove", new Vector2(4f, 0f));
            var brace = new MoveDef("brace", "brace", 60).Key(0, PoseLib.Stance()).Key(60, PoseLib.Stance());
            var (loop, kage, foe, _) = Fight(new WeaponStyle
            {
                weaponId = "test", braces = new[] { new RushBrace { moveId = "brace", from = 1, to = 50, reach = 1.5f, shove = shove } },
            }, -0.6f, 0.6f);
            kage.StartMove(brace);
            Run(loop, 10);
            Assert.AreSame(brace, kage.move, "nobody comes");
            var rush = new MoveDef("rush", "rush", 60).Key(0, PoseLib.Stance()).Key(60, PoseLib.Stance()).Move(1, 40, 4f)
                .Hit(45, 46, new[] { HitPoint.Fist }, 3, HitLevel.Mid, Vector2.zero);
            foe.StartMove(rush);
            Run(loop, 5);
            Assert.AreSame(shove, kage.move, "he runs onto it");
        }

        [Test]
        public void The_second_edge_can_be_the_far_end_of_the_shaft()
        {
            var (_, kage, _, _) = Fight(new WeaponStyle { weaponId = "test", rearFrom = 0.2f, rearTo = 0.8f }, -3f, 3f);
            Assert.AreEqual(B.Sword, kage.NearBladeBone);
            Assert.AreEqual(0.6f, (kage.NearBladeTipLocal - kage.NearBladeBaseLocal).magnitude, 1e-3f);
            Assert.Less(Vector2.Dot(kage.NearBladeTipLocal - kage.NearBladeBaseLocal, kage.BladeDirLocal), 0f, "it points away from the front edge");
        }
    }
}
