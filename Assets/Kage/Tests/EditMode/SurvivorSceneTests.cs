using System.Collections.Generic;
using System.Linq;
using Kage.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// The Survivor's Outer Districts scene (SAN-141): the screenplay's Act I Scene 1 at the start of road 1, every line verbatim with the
    /// approved inserts. He sits by his fire until it plays, gets up, kicks the fire out, walks back off the road and is gone; skipping leaves
    /// the same end state; on a revisit he is by his fire again and his scene plays again (SAN-141 rework); no fighter ever targets him.
    /// </summary>
    public class SurvivorSceneTests
    {
        const float Dt = 1f / 60f;
        GameObject _root;
        SimulationMode2D _simMode;

        sealed class StandStill : IInputSource
        {
            public void Sample() { }
            public FrameInput Poll(Fighter self) => default;
        }

        [SetUp]
        public void SetUp() { _simMode = Physics2D.simulationMode; StoryScripts.Reload(); }

        [TearDown]
        public void TearDown()
        {
            if (_root != null) Object.DestroyImmediate(_root);
            _root = null;
            GameFeel.ManualClock = null;
            Physics2D.simulationMode = _simMode;
        }

        static StoryScene Scene() => StoryScripts.Main.scenes.Single(s => s.id == SurvivorStaging.RoadOneScene);

        // ---------------------------------------------------------------- the script

        [Test]
        public void It_plays_at_the_road_start_before_the_first_encounter()
        {
            var sc = Scene();
            Assert.AreEqual("act1.stretch1", sc.stage);
            Assert.AreEqual(StoryHook.Road, sc.hook);
            var road = StretchData.FromId("act1.stretch1");
            Assert.Greater(sc.at, road.Start, "Kage walks up to him");
            Assert.Less(sc.at, road.Encounters[0].X, "before the first encounter");
            Assert.Less(sc.at, SurvivorStaging.RoadOneFireX, "Kage reaches the scene before he reaches the fire");
        }

        [Test]
        public void He_hands_over_the_comms_device_and_does_not_follow_kage()
        {
            var lines = Scene().steps.Where(s => s.kind == StoryStepKind.Line).ToList();
            Assert.GreaterOrEqual(lines.Count, 18, "a full back-and-forth conversation");
            var speakers = lines.Select(s => s.speaker).Distinct().ToList();
            CollectionAssert.AreEquivalent(new[] { "kage", "survivor" }, speakers);
            Assert.IsTrue(lines.Any(l => l.speaker == "survivor" && l.text.Contains("Echo System")), "tells Kage about the Echo System");
            Assert.IsTrue(lines.Any(l => l.speaker == "survivor" && l.text.Contains("Raikon")), "warns about General Raikon");
            Assert.IsTrue(lines.Any(l => l.speaker == "survivor" && l.direction != null && l.direction.ToLowerInvariant().Contains("earpiece")), "hands Kage the communication device");
            Assert.IsFalse(lines.Any(l => l.speaker == "survivor" && l.text.ToLowerInvariant().Contains("coming with you")), "he does NOT follow Kage");
            Assert.IsFalse(Scene().steps.Any(s => s.kind == StoryStepKind.Cue && s.cue == StagingCueKind.Leave && s.who == "survivor"), "he stays behind by his fire");
        }

        // ---------------------------------------------------------------- staged in a fight

        (FightContext ctx, FightBuilder b, FightStager stager, StoryActor actor, Campfire fire) Stage(bool seen = false, System.Func<string, bool> done = null)
        {
            _root = new GameObject("RoadOne");
            var b = new FightBuilder(_root.transform, 2211, manualClock: true);
            b.AddGround();
            var kage = b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, new StandStill());
            var foe = b.Spawn(CharacterCatalog.Get(OrderFootman.Id), 1, new AIInputSource());
            var ctx = b.Build();
            ctx.Begin();
            kage.ResetForRound(1.8f, 1f); kage.BeginFight();
            foe.ResetForRound(9f, -1f); foe.BeginFight();
            var stager = new FightStager(ctx, kage);
            var actor = SurvivorStaging.SetUp("act1.stretch1", _root.transform, stager, done ?? (_ => seen));
            return (ctx, b, stager, actor, _root.GetComponentInChildren<Campfire>());
        }

        [Test]
        public void Before_his_scene_he_sits_by_his_burning_fire()
        {
            var (_, _, stager, actor, fire) = Stage();
            Assert.IsNotNull(actor);
            Assert.AreEqual(ActorPose.Sit, actor.State);
            Assert.AreEqual(-1f, actor.Facing, "facing his fire and the way Kage comes");
            Assert.IsNotNull(fire);
            Assert.AreEqual(Campfire.FireState.Burning, fire.Fire);
            Assert.AreSame(actor, stager.ActorFor("survivor"));
            Assert.AreEqual(SurvivorStaging.RoadOneFireX, fire.transform.position.x, 1e-4f);
        }

        [Test]
        public void Played_through_he_stays_seated_by_his_fire_and_no_fighter_targets_him()
        {
            var (ctx, b, stager, actor, fire) = Stage();
            var seen = new List<string>();
            var d = new StoryDirector(ctx, StoryScripts.Main, "act1.stretch1", _ => false, seen.Add, stager);
            stager.OnProp = (prop, state, instant) => { foreach (var p in _root.GetComponentsInChildren<StageProp>(true)) if (p.Id == prop) p.SetState(state, instant); };
            d.TitleCardDone();
            Assert.IsTrue(d.TryRoadScene(Scene().at + 0.1, false), "Kage reaches him");
            for (int i = 0; i < 60 * 240 && d.SceneRunning; i++)
            {
                if (i % 30 == 0) d.Advance();
                d.Update(Dt);
                stager.Tick(Dt);
                if (actor.gameObject.activeSelf) actor.Tick(Dt);
                fire.Tick(Dt);
                b.Loop.StepHeadless();
                foreach (var f in ctx.Fighters) CollectionAssert.DoesNotContain(f.Targets.Select(t => t.gameObject).ToList(), actor.gameObject);
            }
            Assert.IsFalse(d.SceneRunning, "the scene ends");
            Assert.AreEqual(Campfire.FireState.Burning, fire.Fire, "he stays by his lit fire instead of following Kage");
            Assert.IsTrue(actor.gameObject.activeSelf, "he stays put by his fire");
            Assert.AreEqual(ActorPose.Sit, actor.State);
            CollectionAssert.Contains(seen, SurvivorStaging.RoadOneScene);
        }

        [Test]
        public void Skipped_he_stays_by_his_fire_and_the_scene_ends()
        {
            var (ctx, _, stager, actor, fire) = Stage();
            var d = new StoryDirector(ctx, StoryScripts.Main, "act1.stretch1", _ => false, null, stager);
            stager.OnProp = (prop, state, instant) => { foreach (var p in _root.GetComponentsInChildren<StageProp>(true)) if (p.Id == prop) p.SetState(state, instant); };
            d.TitleCardDone();
            Assert.IsTrue(d.TryRoadScene(Scene().at + 0.1, false));
            d.Skip();
            Assert.IsFalse(d.SceneRunning);
            Assert.AreEqual(Campfire.FireState.Burning, fire.Fire);
            Assert.IsTrue(actor.gameObject.activeSelf);
        }

        [Test]
        public void On_a_revisit_he_is_by_his_fire_again_and_his_dialogue_plays_again()
        {
            var save = GameRules.DefaultSave(false);
            GameRules.MarkSceneSeen(save, SurvivorStaging.RoadOneScene);
            System.Func<string, bool> done = id => !GameRules.ScenePlays(save, id);      // as the stage world asks
            var (ctx, _, stager, actor, fire) = Stage(done: done);
            Assert.IsNotNull(actor, "he is back on the road");
            Assert.AreEqual(ActorPose.Sit, actor.State);
            Assert.AreEqual(Campfire.FireState.Burning, fire.Fire, "his fire lit again");
            var d = new StoryDirector(ctx, StoryScripts.Main, "act1.stretch1", done, null, stager);
            d.TitleCardDone();
            Assert.IsTrue(d.TryRoadScene(Scene().at + 0.1, false), "his dialogue plays again");
            Assert.IsTrue(d.SceneRunning);
            d.Skip();
            Assert.IsFalse(d.SceneRunning, "and it can be skipped");
        }

        [Test]
        public void Told_his_scene_is_done_neither_he_nor_his_fire_is_staged()
        {
            var (_, _, stager, actor, fire) = Stage(seen: true);
            Assert.IsNull(actor);
            Assert.IsNull(fire);
            Assert.IsNull(stager.ActorFor("survivor"));
        }

        [Test]
        public void His_fire_is_only_on_road_one()
        {
            _root = new GameObject("Elsewhere");
            // (he comes to the Gate Bridge too, for his goodbye: SAN-152, ActOneEndingTests)
            foreach (var id in new[] { "prologue.1", "act1.sub1", "act1.stretch2" })
                Assert.IsNull(SurvivorStaging.SetUp(id, _root.transform, null, _ => false), id);
            Assert.IsNull(_root.GetComponentInChildren<Campfire>());
        }
    }
}
