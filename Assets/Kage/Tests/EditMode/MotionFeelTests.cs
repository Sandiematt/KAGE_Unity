using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    public class MotionFeelTests
    {
        GameObject root;
        Fighter hero, foe;
        FightLoop loop;
        ScriptedInput keys;
        SimulationMode2D simulation;
        float trauma;
        Pose Current => hero.rig.current;

        [SetUp]
        public void SaveSettings()
        {
            simulation = Physics2D.simulationMode;
            trauma = GameFeel.trauma;
        }

        [TearDown]
        public void TearDown()
        {
            if (root != null) Object.DestroyImmediate(root);
            Physics2D.simulationMode = simulation;
            GameFeel.ManualClock = null;
            GameFeel.trauma = trauma;
            Tuning.ClearOverrides();
        }

        void Fight(string weapon = "kagetsu", string character = KageCharacter.Id)
        {
            root = new GameObject("Motion feel");
            var b = new FightBuilder(root.transform, 1337, manualClock: true);
            b.AddGround();
            var player = CharacterCatalog.Get(character).Clone();
            if (weapon != null) player.weaponId = weapon;
            keys = new ScriptedInput();
            hero = b.Spawn(player, 0, -4f, 1f, keys);
            foe = b.Spawn(CharacterCatalog.Get("ronin"), 1, 4f, -1f, new ScriptedInput());
            b.Build().Begin();
            loop = b.Loop;
            hero.BeginFight();
            foe.BeginFight();
            Step(10);
        }

        void Step(int frames)
        {
            for (int i = 0; i < frames; i++)
            {
                int limit = 300;
                while (!loop.StepHeadless()) Assert.Greater(--limit, 0);
            }
        }

        [Test]
        public void File_enables_all_layers_and_matches_the_defaults()
        {
            var text = Resources.Load<TextAsset>("Tuning/motionFeel");
            Assert.IsNotNull(text);
            var settings = JsonUtility.FromJson<MotionFeelTuning>(text.text);
            Assert.AreEqual(JsonUtility.ToJson(new MotionFeelTuning()), JsonUtility.ToJson(settings));
            Assert.IsTrue(settings.kineticChain && settings.stagger && settings.blockBrace &&
                settings.dashPhases && settings.skidLean && settings.weaponCarry && settings.footsteps);
        }

        static MoveDef Swing() => new MoveDef("test", "test", 24)
            .Key(0, PoseLib.Stance().Hip(0f, -.1f).Chest(0f).Head(0f).HandF(.2f, 1f).Blade(0f))
            .Key(20, PoseLib.Stance().Hip(.1f, -.1f, 10f).Chest(10f).Head(10f).HandF(.4f, 1f).Blade(100f), Ease.Linear)
            .Hit(8, 9, new[] { HitPoint.Blade }, 8, HitLevel.Mid, Vector2.zero)
            .Hit(13, 13, new[] { HitPoint.Blade }, 8, HitLevel.Mid, Vector2.zero);

        void AssertAuthored(float alpha)
        {
            hero.PoseOutput(alpha, 0f, 0f);
            var expected = new Pose();
            hero.move.Evaluate(hero.def, hero.MoveTime + alpha * hero.PlaybackRate, PoseLib.Stance(), expected);
            expected.Resolve(hero.def);
            Assert.AreEqual(expected.hip, Current.hip);
            CollectionAssert.AreEqual(expected.a, Current.a);
            CollectionAssert.AreEqual(expected.target, Current.target);
            Assert.AreEqual(expected.swAbs, Current.swAbs);
        }

        [Test]
        public void Hips_lead_the_guard_then_the_blade_settles_outside_both_live_windows()
        {
            Fight();
            hero.StartMove(Swing());
            Step(4);
            float hips = Current.hip.x / .1f, chest = Current.a[(int)B.Chest] / 10f;
            float head = Current.a[(int)B.Head] / 10f, hand = (Current.target[(int)Limb.ArmF].x - .2f) / .2f;
            Assert.That(hips > chest && chest > head && head > hand && hand > Current.swAbs / 100f);
            Tuning.Override(new MotionFeelTuning { kineticChain = false });
            AssertAuthored(0f);
            Tuning.ClearOverrides();
            Step(4);
            AssertAuthored(0f);
            Step(1);
            AssertAuthored(.85f);
            Step(4);
            AssertAuthored(.5f);
            Step(5);
            Assert.Greater(Current.swAbs, 90f);
            Step(2);
            AssertAuthored(0f);
        }

        [Test]
        public void A_tick_that_passes_a_whole_window_and_an_air_move_stay_authored()
        {
            Fight();
            hero.MoveRate = 5f;
            hero.StartMove(Swing());
            Step(2);
            Assert.AreEqual(10, hero.moveFrame);
            AssertAuthored(.25f);
            hero.StartMove(Swing().Air(false));
            Step(1);
            AssertAuthored(0f);
        }

        HitInfo Blow(bool heavy = false) => new()
        {
            attacker = foe, w = new HitWindow { heavy = heavy, sword = true, dmg = 8, stun = 24, level = HitLevel.Mid },
            dmg = 8, zone = HitZone.Body, strikePoint = HitPoint.Blade, hasStrikeGeometry = true,
            strikeBase = hero.Pos + new Vector2(.95f, 1.2f), strikeTip = hero.Pos + new Vector2(.15f, 1.1f),
            contact = hero.Pos + new Vector2(.23f, 1.1f), swingDir = Vector2.left
        };

        [TestCase(HitZone.Head)]
        [TestCase(HitZone.Body)]
        [TestCase(HitZone.Legs)]
        public void Whiplash_gives_way_to_sway_then_a_braced_guard(HitZone zone)
        {
            Fight();
            var blow = Blow();
            blow.zone = zone;
            Assert.AreEqual(HitResult.Hit, hero.ReceiveHit(blow));
            Step(2);
            float snap = Current.a[(int)B.Chest];
            Step(6);
            float sway = Current.a[(int)B.Chest];
            Assert.Greater(Mathf.Abs(snap - sway), 3f);
            Step(4);
            Assert.Greater(Mathf.Abs(sway - Current.a[(int)B.Chest]), .4f);
            int limit = 30;
            while (hero.state == FState.Hitstun)
            {
                Step(1);
                Assert.Greater(--limit, 0);
            }
            Assert.AreEqual(FState.Idle, hero.state);
            Assert.That(Current.a[(int)B.Chest], Is.InRange(-15f, -8f));
            Assert.Greater(Current.target[(int)Limb.ArmF].y, .95f);
        }

        [Test]
        public void A_parried_attacker_locks_at_impact_then_sways_in_the_stagger()
        {
            Fight();
            keys.Add(1, buttons: "G");
            Step(1);
            Assert.AreEqual(HitResult.Parried, hero.ReceiveHit(Blow()));
            Assert.IsFalse(loop.StepHeadless());
            Assert.AreEqual(foe.ParryController.ImpactPose.hip, foe.rig.current.hip);
            Step(12);
            float x = foe.rig.current.hip.x;
            Step(5);
            Assert.AreEqual(FState.Hitstun, foe.state);
            Assert.AreNotEqual(x, foe.rig.current.hip.x);
        }

        [TestCase("kagetsu")]
        [TestCase("mizuchi")]
        [TestCase("tsubame")]
        public void Armed_blocks_match_contact_and_recoil_by_weight_without_a_parry(string weapon)
        {
            Fight(weapon);
            keys.Add(60, buttons: "G");
            Step(12);
            Vector2 published = default;
            hero.ctx.Events.Published += e => { if (e.Type == CombatEventType.Blocked) published = e.Contact; };
            float Yield(bool heavy)
            {
                HitInfo hit = Blow(heavy);
                Assert.AreEqual(HitResult.Blocked, hero.ReceiveHit(hit));
                foe.ResolveExternal(hero, hit, HitResult.Blocked);
                Assert.AreEqual(hit.contact, published, "the spark can move without changing replay contacts");
                var ctrl = hero.ParryController;
                Assert.AreEqual(DynamicParryController.Role.Defender, ctrl.Mode);
                Assert.IsTrue(ctrl.Solution.valid);
                Step(2);
                Assert.AreEqual(FState.Blockstun, hero.state);
                Assert.AreEqual(0, hero.ParriesMade);
                Assert.AreEqual(1f, ctrl.Weight, .001f);
                Assert.Greater(Current.a[(int)B.Chest], ctrl.TargetPose.a[(int)B.Chest]);
                return ctrl.TargetPose.target[(int)Limb.ArmF].x - Current.target[(int)Limb.ArmF].x;
            }
            float light = Yield(false);
            Assert.Greater(light, .01f);
            Step(14);
            Assert.Greater(Yield(true), light * 1.3f);
        }

        [TestCase("fists", true)]
        [TestCase("kagetsu", false)]
        public void Unarmed_or_disabled_guard_keeps_the_plain_block(string weapon, bool enabled)
        {
            Fight(weapon);
            Tuning.Override(new MotionFeelTuning { blockBrace = enabled });
            keys.Add(12, buttons: "G");
            Step(12);
            Assert.AreEqual(HitResult.Blocked, hero.ReceiveHit(Blow()));
            Assert.AreEqual(DynamicParryController.Role.None, hero.ParryController.Mode);
        }

        [TestCase(1, false)]
        [TestCase(-1, false)]
        [TestCase(1, true)]
        public void Dash_compresses_extends_and_plants_on_the_existing_clock(int dir, bool air)
        {
            Fight();
            if (air)
            {
                keys.Add(6, dy: 1);
                Step(6);
            }
            keys.Add(1, dir, dash: true);
            Step(1);
            Assert.AreEqual(FState.Dash, hero.state);
            var t = Tuning.Get<LocomotionTuning>();
            int total = air ? t.airDashFrames : dir > 0 ? t.dashFrames : t.backDashFrames;
            Step(2);
            float launch = Current.hip.y;
            Step(total / 2 - 2);
            float mid = Current.hip.y;
            Assert.Greater(mid, launch);
            Assert.Less(Current.a[(int)B.Hips] * dir, -10f);
            Step(total - 1 - total / 2);
            Assert.AreEqual(FState.Dash, hero.state);
            Assert.Less(Current.hip.y, mid);
            Assert.Greater(Current.a[(int)B.Hips] * dir, 0f);
            if (!air) Assert.AreEqual(.13f, Current.target[dir > 0 ? (int)Limb.LegN : (int)Limb.LegF].y, .001f);
            Step(1);
            Assert.AreNotEqual(FState.Dash, hero.state);
        }

        [TestCase("kagetsu", -60f)]
        [TestCase("iwakudaki", 124f)]
        [TestCase("mizuchi", 18f)]
        public void Skid_lean_eases_as_speed_drops_without_moving_the_planted_foot(string weapon, float carry)
        {
            Fight(weapon);
            keys.Add(50, 1);
            Step(55);
            Assert.AreEqual(FState.Skid, hero.state);
            Assert.AreEqual(carry, Current.swAbs, 2f);
            float lean = Current.a[(int)B.Chest];
            float speed = hero.LogicVelocity.x;
            Vector2 plant = Current.target[(int)Limb.LegN];
            Step(6);
            Assert.AreEqual(FState.Skid, hero.state);
            Assert.Less(hero.LogicVelocity.x, speed);
            Assert.Less(Current.a[(int)B.Chest], lean);
            Assert.AreEqual(plant, Current.target[(int)Limb.LegN]);
        }

        [TestCase("mizuchi", KageCharacter.Id, 18f)]
        [TestCase("yamigama", KageCharacter.Id, 32f)]
        [TestCase("iwakudaki", KageCharacter.Id, 124f)]
        [TestCase("onikiri", KageCharacter.Id, 52f)]
        [TestCase("tsubame", KageCharacter.Id, 34f)]
        [TestCase("raiko_no_tachi", KageCharacter.Id, 34f)]
        [TestCase("bokken", KageCharacter.Id, 42f)]
        [TestCase(null, Sayo.Id, -148f)]
        [TestCase(null, Kuroe.Id, 24f)]
        [TestCase(null, Garan.Id, 62f)]
        [TestCase(null, Hisame.Id, 8f)]
        [TestCase(null, Kasane.Id, 46f)]
        [TestCase(null, Shiden.Id, 40f)]
        [TestCase(null, Tsugumi.Id, 21f)]
        public void Walk_and_run_keep_the_stance_and_their_own_footwork(string weapon, string character, float blade)
        {
            Fight(weapon, character);
            keys.Add(75, 1);
            Step(12);
            AssertCarry(FState.Walk);
            Step(48);
            AssertCarry(FState.Run);

            void AssertCarry(FState state)
            {
                Assert.AreEqual(state, hero.state);
                Assert.AreEqual(blade, Current.swAbs, 6f);
                if (hero.Dual) Assert.IsTrue(Current.dual && !Current.grip);
                if (character == Hisame.Id) Assert.AreEqual(48f, Current.swNAbs, 4f);
                if (character == Tsugumi.Id) Assert.AreEqual(-26f, Current.swNAbs, 4f);
                if (weapon == "mizuchi") Assert.AreEqual(Pose.PolearmSpacing, Current.gripSpacing);
                if (weapon == "yamigama") Assert.IsFalse(Current.grip);
                var carry = Current.Clone();
                Tuning.Override(new MotionFeelTuning { weaponCarry = false });
                hero.PoseOutput(0f, 0f, 0f);
                Assert.AreEqual(carry.target[(int)Limb.LegN], Current.target[(int)Limb.LegN]);
                Assert.AreEqual(carry.target[(int)Limb.LegF], Current.target[(int)Limb.LegF]);
                Tuning.ClearOverrides();
            }
        }

        [Test]
        public void The_next_logic_step_reads_the_original_rig_even_after_a_heavy_run()
        {
            Fight("onikiri");
            GameFeel.trauma = 0f;
            keys.Add(90, 1);
            Step(60);
            Assert.AreEqual(FState.Run, hero.state);
            Assert.AreEqual(0f, GameFeel.trauma, "no heavy footfalls in a manual fight");
            Assert.AreEqual(52f, Current.swAbs, 4f);
            Tuning.Override(new MotionFeelTuning { weaponCarry = false });
            hero.PoseOutput(0f, 0f, 0f);
            var expected = Current.Clone();
            Tuning.ClearOverrides();
            hero.PoseOutput(0f, 0f, 0f);
            Assert.AreNotEqual(expected.swAbs, Current.swAbs);
            Assert.IsTrue(loop.Step());
            CollectionAssert.AreEqual(expected.a, Current.a);
            CollectionAssert.AreEqual(expected.target, Current.target);
        }

        [Test]
        public void Disabling_the_reaction_and_dash_layers_keeps_the_original_targets()
        {
            Fight();
            Tuning.Override(new MotionFeelTuning { stagger = false, dashPhases = false });
            keys.Add(1, 1, dash: true);
            Step(6);
            Assert.AreEqual(FState.Dash, hero.state);
            Assert.Less(Vector2.Distance(PoseLib.DashFwd().hip, Current.hip), 1e-6f);
            Step(14);
            hero.Stagger(24);
            Step(6);
            Assert.Less(Vector2.Distance(PoseLib.HurtBody().hip, Current.hip), 1e-6f);
            Step(6);
            Assert.Less(Vector2.Distance(PoseLib.HurtBody().hip, Current.hip), 1e-6f);
        }

        [Test]
        public void A_run_and_a_heavy_weapon_each_add_weight_to_a_footfall()
        {
            var t = Tuning.Get<MotionFeelTuning>();
            var walk = t.Footstep(false, false);
            var run = t.Footstep(true, false);
            var heavy = t.Footstep(true, true);
            Assert.AreEqual("move_walk_step", walk.key);
            Assert.AreEqual("move_run_step", run.key);
            Assert.AreEqual("move_heavy_step", heavy.key);
            Assert.IsTrue(walk.volume > 0 && walk.volume < run.volume && run.volume < heavy.volume);
            Assert.IsTrue(walk.dust > 0 && walk.dust < run.dust && run.dust < heavy.dust);
        }

        [Test]
        public void Gait_plants_once_each_half_cycle_including_exact_boundaries_and_wrap()
        {
            Assert.IsNull(PoseLib.GaitPlant(.3f, .45f));
            Assert.AreEqual(B.FootF, PoseLib.GaitPlant(.45f, .5f));
            Assert.IsNull(PoseLib.GaitPlant(.5f, .53f));
            Assert.AreEqual(B.FootN, PoseLib.GaitPlant(.97f, 0f));
            Assert.IsNull(PoseLib.GaitPlant(0f, 0f));
            Assert.IsNull(PoseLib.GaitPlant(0f, .02f));
            Assert.AreEqual(B.FootN, PoseLib.GaitPlant(.99f, .04f));
        }
    }
}
