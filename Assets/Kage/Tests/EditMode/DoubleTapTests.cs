using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Kage.Tests
{
    public class DoubleTapTests : InputTestFixture
    {
        GameObject root;
        SimulationMode2D simulation;
        Fighter player, foe;
        FightLoop loop;
        PlayerInputSource input;
        Keyboard keys;

        public override void Setup()
        {
            base.Setup();
            simulation = Physics2D.simulationMode;
            keys = InputSystem.AddDevice<Keyboard>();
            input = new PlayerInputSource();
            root = new GameObject("Double tap");
            var builder = new FightBuilder(root.transform, 678, manualClock: true);
            builder.AddGround();
            player = builder.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, input);
            foe = builder.Spawn(CharacterCatalog.Get("order_footman"), 1, new ScriptedInput());
            builder.Build().Begin();
            loop = builder.Loop;
            player.ResetForRound(-2f, 1f);
            foe.ResetForRound(2f, -1f);
            player.BeginFight();
            foe.BeginFight();
            loop.StepHeadless();
        }

        public override void TearDown()
        {
            if (root != null) Object.DestroyImmediate(root);
            GameFeel.ManualClock = null;
            Physics2D.simulationMode = simulation;
            Tuning.ClearOverrides();
            base.TearDown();
        }

        void Tap(bool right = true)
        {
            var key = right ? keys.dKey : keys.aKey;
            Press(key);
            input.Sample();
            Release(key);
            input.Sample();
        }

        [TestCase(15, true)]
        [TestCase(16, false)]
        public void Only_advancing_player_frames_age_a_tap(int gap, bool roll)
        {
            Tap();
            loop.StepHeadless();
            var clock = loop.Context.Clock;
            clock.Hitstop(30);
            for (int i = 0; i < 30; i++) Assert.IsFalse(loop.StepHeadless());
            clock.SlowMo(0.25f, 20);
            for (int i = 0; i < 20; i++) loop.StepHeadless(); // five input polls
            clock.SlowWorld(0f, 20, foe);
            for (int i = 0; i < 20; i++) loop.StepHeadless(); // foe alone
            for (int i = 6; i < gap; i++) loop.StepHeadless();
            Tap();
            loop.StepHeadless();
            Assert.AreEqual(roll, player.move == player.moves.roll && player.IsAttacking);
        }

        [TestCase(true, false)]
        [TestCase(false, true)]
        public void Player_exempt_from_world_slowdown_keeps_counting_input_frames(bool gameFrames, bool paired)
        {
            Tuning.Override(new LocomotionTuning { gameFrameTaps = gameFrames, doubleTapFrames = 2, legacyTapSeconds = 60f });
            loop.Context.Clock.SlowWorld(0f, 8, player);
            Tap();
            for (int i = 0; i < 3; i++) loop.StepHeadless();
            Tap();
            Assert.AreEqual(paired, input.Poll(player).tapRight2);
        }

        [Test]
        public void A_new_round_cannot_complete_an_old_tap()
        {
            Tap();
            loop.StepHeadless();
            player.ResetForRound(-2f, 1f);
            player.BeginFight();
            Tap();
            Assert.IsFalse(input.Poll(player).tapRight2);
        }

        [Test]
        public void Two_back_taps_between_polls_are_latched_once()
        {
            Tap(false);
            Tap(false);
            Assert.IsTrue(input.Poll(player).tapLeft2);
            Assert.IsFalse(input.Poll(player).tapLeft2);
        }

        [Test]
        public void Opposite_taps_do_not_pair()
        {
            Tap(false);
            Tap();
            var frame = input.Poll(player);
            Assert.IsFalse(frame.tapLeft2 || frame.tapRight2);
        }
    }
}
