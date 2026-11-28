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

        static readonly string[] Screenplay =
        {
            "Excuse me, old man. Tell me where I am.",
            "Keep your voice down, stranger. You are in the outer districts of Yomi—once the proudest region in all of Japan, before the Silent War tore it apart. Now, Lord Takashi and his Order of Silence rule everything from the high fortress.",
            "Lord Takashi... You said he rules Yomi?",
            "Of course he does. After the war, Lord Takashi built the Echo System—a great machine that controls people's memories. He told us that if he erased our painful memories of the war, there would never be another war again. Most people obeyed. The ones who didn't were silenced.",
            "I'm looking for someone. A young swordsman named Rem. He is Takashi's younger son. Have you seen him?",
            "Wait... That stance. That sword at your hip. Lord Takashi had two sons—Lord Kage, the older brother, and Lord Rem, the younger. Everyone in Yomi knew them. Wait... are you...?",
            "I don't care about titles. Just tell me what happened to Rem.",
            "You really don't remember, do you? Ten years ago, the Order announced that both of you were gone. They told the whole district that Rem turned traitor. They said Rem grew jealous of his family, attacked you from behind, wiped your memories clean, and died when the Memory Core exploded. Here in Yomi, the name 'Rem' means traitor.",
            "That's a lie. Rem was fiercely loyal. He would never betray me for power. Where did this happen?",
            "Beyond the old military archive at the edge of town. Look, if you really are Lord Kage, turn back now! Lord Takashi stationed his cruelest disciple at the archive gate—General Raikon. No one has gone through that gate in ten years!",
            "Then I'll make him move. Thank you, old man.",
        };

        static readonly string[] FirstInsert =
        {
            "Wait. You said the Order wipes people's memories. How do you still know all this?",
            "Oh, they took plenty. My name, my family, whatever I did in the war… all gone. I wake up, I keep this fire going, I sleep. It's a quiet life. Some days I think I'm better off not knowing.",
            "But your face… somehow they missed that. I couldn't tell you how, but I know you. My Lord.",
            "I'm sorry. I don't remember you.",
            "Don't be. That makes two of us, eh?",
        };

        static readonly string[] SecondInsert =
        {
            "Hold on. Hold on, I'm coming with you.",
            "You just told me you have a quiet life here.",
            "A quiet life I don't even remember choosing. Your face is the only thing they left me, my Lord. So I'll go. I'll stand with you. I know every back street from here to that archive. Let me guide you.",
            "…All right. But when the fighting starts, you stay behind me.",
            "Ha! That part I'll remember.",
        };

        static readonly string[] Radio =
        {
            "Here, take this. An old army set, from the war, I think. Don't ask me how I know how to work it. My hands remember, even if I don't.",
            "What do I need it for?",
            "These old legs won't keep up with you, my Lord. I'll keep the other one. Whatever's waiting up ahead, you'll hear it from me first.",
            "…Fine. Just don't talk my ear off.",
            "No promises.",
        };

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
        public void Every_screenplay_line_is_there_verbatim_in_order_with_the_inserts_in_their_places()
        {
            var lines = Scene().steps.Where(s => s.kind == StoryStepKind.Line).Select(s => s.text).ToList();
            var expected = new List<string>();
            expected.AddRange(Screenplay.Take(8));
            expected.AddRange(FirstInsert);
            expected.AddRange(Screenplay.Skip(8));
            expected.AddRange(SecondInsert);
            expected.AddRange(Radio);      // he gives Kage the radio (SAN-136 rework)
            CollectionAssert.AreEqual(expected, lines);
            var speakers = Scene().steps.Where(s => s.kind == StoryStepKind.Line).Select(s => s.speaker).Distinct().ToList();
            CollectionAssert.AreEquivalent(new[] { "kage", "survivor" }, speakers);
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
        public void Played_through_he_gets_up_kicks_the_fire_out_and_leaves_the_road()
        {
            var (ctx, b, stager, actor, fire) = Stage();
            var seen = new List<string>();
            var d = new StoryDirector(ctx, StoryScripts.Main, "act1.stretch1", _ => false, seen.Add, stager);
            stager.OnProp = (prop, state, instant) => { foreach (var p in _root.GetComponentsInChildren<StageProp>(true)) if (p.Id == prop) p.SetState(state, instant); };
            d.TitleCardDone();
            Assert.IsTrue(d.TryRoadScene(Scene().at + 0.1, false), "Kage reaches him");
            bool kicked = false;
            for (int i = 0; i < 60 * 240 && d.SceneRunning; i++)
            {
                if (i % 30 == 0) d.Advance();
                d.Update(Dt);
                stager.Tick(Dt);
                if (actor.gameObject.activeSelf) { actor.Tick(Dt); kicked |= actor.State == ActorPose.Kick; }
                fire.Tick(Dt);
                b.Loop.StepHeadless();
                foreach (var f in ctx.Fighters) CollectionAssert.DoesNotContain(f.Targets.Select(t => t.gameObject).ToList(), actor.gameObject);
            }
            Assert.IsFalse(d.SceneRunning, "the scene ends");
            Assert.IsTrue(kicked, "he kicks the dirt over his fire");
            Assert.AreNotEqual(Campfire.FireState.Burning, fire.Fire, "the fire is out");
            Assert.IsFalse(actor.gameObject.activeSelf, "he has stepped off the road");
            CollectionAssert.Contains(seen, SurvivorStaging.RoadOneScene);
        }

        [Test]
        public void Skipped_he_is_gone_and_the_fire_is_out_at_once()
        {
            var (ctx, _, stager, actor, fire) = Stage();
            var d = new StoryDirector(ctx, StoryScripts.Main, "act1.stretch1", _ => false, null, stager);
            stager.OnProp = (prop, state, instant) => { foreach (var p in _root.GetComponentsInChildren<StageProp>(true)) if (p.Id == prop) p.SetState(state, instant); };
            d.TitleCardDone();
            Assert.IsTrue(d.TryRoadScene(Scene().at + 0.1, false));
            d.Skip();
            Assert.IsFalse(d.SceneRunning);
            Assert.AreEqual(Campfire.FireState.Out, fire.Fire);
            Assert.IsFalse(actor.gameObject.activeSelf);
            Assert.AreEqual("out", stager.PropStates["fire"]);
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
