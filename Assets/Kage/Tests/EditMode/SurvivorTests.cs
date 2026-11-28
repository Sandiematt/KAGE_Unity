using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// The Survivor (SAN-136): a speaker, not a fighter. His character data refuses a fight, he stands in a stage as a story actor that no
    /// fighter can target or hit, his poses play cleanly (sitting to standing goes through the rise, a walk arrives and stands), and his fire
    /// burns and can be put out.
    /// </summary>
    public class SurvivorTests
    {
        GameObject _root;
        SimulationMode2D _simMode;

        sealed class StandStill : IInputSource
        {
            public void Sample() { }
            public FrameInput Poll(Fighter self) => default;
        }

        [SetUp]
        public void SetUp() { _simMode = Physics2D.simulationMode; }

        [TearDown]
        public void TearDown()
        {
            if (_root != null) Object.DestroyImmediate(_root);
            _root = null;
            GameFeel.ManualClock = null;
            Physics2D.simulationMode = _simMode;
        }

        GameObject Root(string name)
        {
            if (_root != null) Object.DestroyImmediate(_root);
            return _root = new GameObject(name);
        }

        static void Run(StoryActor a, float seconds)
        {
            for (float t = 0f; t < seconds; t += 1f / 60f) a.Tick(1f / 60f);
        }

        // ---------------------------------------------------------------- character data

        [Test]
        public void His_character_data_marks_a_speaker_with_nothing_to_strike()
        {
            var d = Survivor.Def();
            Assert.AreEqual(Survivor.Id, d.id);
            Assert.AreNotEqual(CharacterFlags.None, d.flags & CharacterFlags.NonFighter);
            Assert.IsEmpty(d.hurt, "no hurt circles");
            Assert.IsFalse(d.IsPlayer);
            Assert.IsNotNull(CharacterCatalog.PartSet(Survivor.Id), "his look is registered");
            CollectionAssert.DoesNotContain(CharacterCatalog.Ids.ToList(), Survivor.Id, "he is not in the fight catalog: no foe list or dev arena sees him");
        }

        [Test]
        public void A_fight_refuses_to_spawn_him()
        {
            var b = new FightBuilder(Root("SurvivorFight").transform, 7, manualClock: true);
            Assert.Throws<System.ArgumentException>(() => b.Spawn(Survivor.Def(), 1, new StandStill()));
        }

        [Test]
        public void A_fighter_cannot_be_stood_up_as_a_story_actor()
        {
            Assert.Throws<System.ArgumentException>(() => StoryActor.Spawn(Root("Actor").transform, CharacterCatalog.Get(OrderFootman.Id), 0f, 0f, 1f));
        }

        // ---------------------------------------------------------------- never a target, never hit

        [Test]
        public void Fighters_beside_him_never_target_or_hit_him()
        {
            var root = Root("SurvivorBesideAFight");
            var b = new FightBuilder(root.transform, 1337, manualClock: true);
            b.AddGround();
            var kageIn = new ScriptedInput();
            for (int i = 0; i < 12; i++) kageIn.Add(20, 1, 0, "P");          // walks in, swinging, through the space he stands in
            var kage = b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, kageIn);
            var foe = b.Spawn(CharacterCatalog.Get(OrderFootman.Id), 1, new AIInputSource());
            var ctx = b.Build();
            ctx.Begin();
            kage.ResetForRound(-1.2f, 1f); kage.BeginFight();
            foe.ResetForRound(1.2f, -1f); foe.BeginFight();
            var actor = StoryActor.Spawn(root.transform, Survivor.Def(), 0f, 0f, 1f);

            for (int i = 0; i < 360; i++)
            {
                b.Loop.StepHeadless();
                actor.Tick(1f / 60f);
                foreach (var f in ctx.Fighters)
                {
                    Assert.AreNotSame(actor.gameObject, f.gameObject);
                    CollectionAssert.DoesNotContain(f.Targets.Select(t => t.gameObject).ToList(), actor.gameObject);
                }
            }
            Assert.IsNull(actor.GetComponent<Fighter>(), "he is no fighter");
            Assert.IsEmpty(actor.GetComponentsInChildren<Collider2D>(true), "nothing of his can be struck or pushed");
            Assert.AreEqual(2, ctx.Fighters.Count, "the fight counts only its fighters");
            Assert.AreEqual(0f, actor.X, 1e-4f, "the fight never moved him");
        }

        // ---------------------------------------------------------------- poses

        [TestCase(ActorPose.Stand)]
        [TestCase(ActorPose.Sit)]
        [TestCase(ActorPose.Rise)]
        [TestCase(ActorPose.Kick)]
        [TestCase(ActorPose.Walk)]
        public void Every_pose_resolves_on_his_rig_with_feet_on_the_ground(ActorPose pose)
        {
            var a = StoryActor.Spawn(Root("Pose").transform, Survivor.Def(), 0f, 0f, 1f, pose);
            a.Tick(1f / 60f);
            foreach (float ang in a.Current.a) Assert.IsFalse(float.IsNaN(ang) || float.IsInfinity(ang), pose + ": a bone angle is not a number");
            float footN = a.Rig.Bone(B.FootN).position.y, footF = a.Rig.Bone(B.FootF).position.y;
            Assert.That(footN, Is.InRange(-0.05f, pose == ActorPose.Kick ? 0.35f : 0.25f), pose + ": near foot");
            Assert.That(footF, Is.InRange(-0.05f, 0.25f), pose + ": far foot");
            float head = a.Rig.Bone(B.Head).position.y;
            Assert.That(head, Is.InRange(0.8f, 2.0f), pose + ": head height");
        }

        [Test]
        public void Sitting_puts_his_hips_down_on_the_log_and_standing_lifts_them()
        {
            var a = StoryActor.Spawn(Root("Sit").transform, Survivor.Def(), 0f, 0f, 1f, ActorPose.Sit);
            a.Tick(1f / 60f);
            float sitting = a.Rig.Bone(B.Hips).position.y;
            a.Place(0f, 1f, ActorPose.Stand);
            a.Tick(1f / 60f);
            float standing = a.Rig.Bone(B.Hips).position.y;
            Assert.Greater(standing - sitting, 0.12f, "he sits lower than he stands");
            Assert.That(sitting, Is.InRange(SurvivorPoses.SeatHeight - 0.05f, SurvivorPoses.SeatHeight + 0.3f), "his hips sit on the log");
        }

        [Test]
        public void Getting_up_goes_through_the_rise_and_ends_standing()
        {
            var a = StoryActor.Spawn(Root("GetUp").transform, Survivor.Def(), 0f, 0f, 1f, ActorPose.Sit);
            a.Play(ActorPose.Stand);
            bool rose = false;
            for (int i = 0; i < 180 && a.Busy; i++) { a.Tick(1f / 60f); rose |= a.State == ActorPose.Rise; }
            Assert.IsTrue(rose, "he rises before he stands");
            Assert.IsFalse(a.Busy);
            Assert.AreEqual(ActorPose.Stand, a.State);
        }

        [Test]
        public void A_walk_turns_him_arrives_and_stands()
        {
            var a = StoryActor.Spawn(Root("Walk").transform, Survivor.Def(), 0f, 0f, 1f);
            a.WalkTo(-1.5f);
            Assert.AreEqual(-1f, a.Facing, "he turns to the way he walks");
            bool walked = false;
            for (int i = 0; i < 600 && a.Busy; i++) { a.Tick(1f / 60f); walked |= a.State == ActorPose.Walk; }
            Assert.IsTrue(walked);
            Assert.IsFalse(a.Busy);
            Assert.AreEqual(-1.5f, a.X, 1e-4f);
            Assert.AreEqual(ActorPose.Stand, a.State);
            Assert.AreEqual(-1f, a.Rig.facing, "the rig shows the turn");
        }

        [Test]
        public void Walking_from_his_seat_gets_up_first()
        {
            var a = StoryActor.Spawn(Root("WalkFromSeat").transform, Survivor.Def(), 0f, 0f, 1f, ActorPose.Sit);
            a.WalkTo(1f);
            a.Tick(1f / 60f);
            Assert.AreEqual(0f, a.X, 1e-4f, "he does not slide off the log: he stands before he walks");
            Run(a, 10f);
            Assert.AreEqual(1f, a.X, 1e-4f);
            Assert.AreEqual(ActorPose.Stand, a.State);
        }

        [Test]
        public void The_kick_then_standing_again_blends()
        {
            var a = StoryActor.Spawn(Root("Kick").transform, Survivor.Def(), 0f, 0f, 1f);
            a.Play(ActorPose.Kick);
            Run(a, 0.6f);
            Assert.AreEqual(ActorPose.Kick, a.State);
            a.Play(ActorPose.Stand);
            Run(a, 0.6f);
            Assert.AreEqual(ActorPose.Stand, a.State);
        }

        // ---------------------------------------------------------------- his fire

        [Test]
        public void His_fire_burns_with_rising_embers()
        {
            var f = Campfire.Build(Root("Fire").transform, 0f, 0f);
            for (int i = 0; i < 60; i++) f.Tick(1f / 60f);
            Assert.AreEqual(Campfire.FireState.Burning, f.State);
            Assert.AreEqual(1f, f.Strength);
            Assert.Greater(f.EmberCount, 0, "embers in the air");
        }

        [Test]
        public void Putting_the_fire_out_dies_away_with_smoke_and_stops_the_embers()
        {
            var f = Campfire.Build(Root("FireOut").transform, 0f, 0f);
            for (int i = 0; i < 60; i++) f.Tick(1f / 60f);
            f.PutOut();
            Assert.AreEqual(Campfire.FireState.Dying, f.State);
            Assert.Greater(f.SmokeCount, 0, "a puff of smoke");
            for (float t = 0f; t < Campfire.DieSeconds + 0.05f; t += 1f / 60f) f.Tick(1f / 60f);
            Assert.AreEqual(Campfire.FireState.Out, f.State);
            Assert.AreEqual(0f, f.Strength);
            for (int i = 0; i < 180; i++) f.Tick(1f / 60f);
            Assert.AreEqual(0, f.EmberCount, "no embers once it is out");
            f.PutOut();
            Assert.AreEqual(Campfire.FireState.Out, f.State, "putting out a dead fire does nothing");
        }

        [Test]
        public void Skipping_to_the_end_leaves_the_fire_out_with_no_smoke()
        {
            var f = Campfire.Build(Root("FireSkip").transform, 0f, 0f);
            f.SetOut();
            Assert.AreEqual(Campfire.FireState.Out, f.State);
            Assert.AreEqual(0, f.SmokeCount);
            Assert.AreEqual(0, f.EmberCount);
        }
    }
}
