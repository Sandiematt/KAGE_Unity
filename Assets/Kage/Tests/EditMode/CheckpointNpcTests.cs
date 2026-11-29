using System.Linq;
using Kage.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// Optional checkpoint NPCs across Act I roads: townsfolk the Order's footmen cut down, lying wounded by the road outside every encounter.
    /// Talking to them is strictly optional (never triggered by walking past), every checkpoint NPC warns Kage about the Order Footmen ahead,
    /// and nobody Kage talks to (the Survivor included) is in the picture once a fight starts.
    /// </summary>
    public class CheckpointNpcTests
    {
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

        static StoryScript Script => StoryScripts.Main;

        [Test]
        public void Every_act_one_road_has_optional_checkpoint_npcs_outside_encounters_warning_about_footmen()
        {
            foreach (var stageId in new[] { "act1.stretch1", "act1.stretch2", "act1.stretch3", "act1.stretch4" })
            {
                var opts = Script.OptionalScenes(stageId);
                Assert.IsNotEmpty(opts, $"{stageId}: has at least one optional checkpoint NPC");
                var road = StretchData.FromId(stageId);
                foreach (var sc in opts)
                {
                    Assert.AreEqual(StoryHook.Optional, sc.hook, sc.id);
                    Assert.IsNotNull(CheckpointNpc.TryDef(sc.npc), $"{sc.id}: '{sc.npc}' has a non-fighter NPC definition");
                    Assert.That(sc.at, Is.InRange(road.Start, road.Length - StretchData.EndReach), sc.id + " is on the road");
                    foreach (var e in road.Encounters)
                        Assert.IsFalse(sc.at >= e.X && sc.at <= e.Gate, $"{sc.id} at {sc.at:0.0} lies outside encounter {e.X:0.0}..{e.Gate:0.0}");
                    var npcLines = sc.steps.Where(st => st.kind == StoryStepKind.Line && st.speaker == sc.npc).ToList();
                    Assert.IsNotEmpty(npcLines, sc.id + ": NPC speaks");
                    Assert.IsTrue(npcLines.Any(l => l.text.ToLowerInvariant().Contains("footm")), $"{sc.id}: warns about the Order Footmen");
                }
            }
        }

        [Test]
        public void Every_checkpoint_npc_lies_wounded_on_the_ground_and_nobody_kneels_or_sits()
        {
            foreach (var stageId in new[] { "act1.stretch1", "act1.stretch2", "act1.stretch3", "act1.stretch4" })
                foreach (var sc in Script.OptionalScenes(stageId))
                    Assert.That(SurvivorPoses.Parse(sc.pose), Is.EqualTo(ActorPose.LieDown).Or.EqualTo(ActorPose.Prone), sc.id + " lies on the ground");
            Assert.AreEqual(ActorPose.LieDown, SurvivorPoses.Parse("crouch"), "an old kneeling pose name lies down instead");
            Assert.AreEqual(ActorPose.LieDown, SurvivorPoses.Parse("rest"));
            Assert.AreEqual(ActorPose.Prone, SurvivorPoses.Parse("prone"));
        }

        [Test]
        public void Every_checkpoint_npc_is_drawn_bloodied()
        {
            foreach (var spec in CheckpointNpc.All)
            {
                var def = CheckpointNpc.TryDef(spec.Id);
                var rig = CharacterCatalog.PartSet(def.partSet).Build(def);
                Assert.IsTrue(rig.parts.Any(p => p.name == "Wound_Chest"), spec.Id + ": a cut across the chest");
                Assert.IsTrue(rig.parts.Any(p => p.name == "Wound_Head"), spec.Id + ": a gash at the brow");
            }
        }

        [Test]
        public void When_a_gate_closes_everyone_kage_talks_to_is_gone_and_only_those_ahead_of_it_come_back()
        {
            _root = new GameObject("CheckpointBystanders");
            var road = StretchData.FromId("act1.stretch1");
            var by = new RoadBystanders();
            var survivor = SurvivorStaging.SetUp("act1.stretch1", _root.transform, null, _ => false, by);
            var npcs = CheckpointNpcStaging.SetUp("act1.stretch1", Script, _root.transform, null, by);
            Assert.IsNotNull(survivor);
            Assert.AreEqual(1 + npcs.Count, by.Count, "the Survivor and every checkpoint NPC are registered");
            var fire = _root.GetComponentInChildren<Campfire>();
            var props = Enumerable.Range(0, _root.transform.childCount).Select(i => _root.transform.GetChild(i).gameObject)
                .Where(g => g.name.StartsWith("CheckpointProp_")).ToList();
            Assert.AreEqual(npcs.Count, props.Count, "each NPC has his blood and belongings staged");
            Assert.IsTrue(by.Present("survivor"));

            // the first footmen arrive: nobody stays in the picture, fire and blood included
            float gate1 = (float)road.Encounters[0].Gate;
            by.OnGate(gate1, true);
            Assert.IsFalse(survivor.gameObject.activeSelf, "the Survivor is gone when the fight starts");
            Assert.IsFalse(fire.gameObject.activeSelf, "and his fire with him");
            foreach (var a in npcs) Assert.IsFalse(a.gameObject.activeSelf, a.Def.id + " is gone during the fight");
            foreach (var p in props) Assert.IsFalse(p.activeSelf, p.name);
            foreach (var sc in Script.OptionalScenes("act1.stretch1")) Assert.IsFalse(by.Present(sc.npc));

            // the gate opens: those on the fight's ground stay gone, those further on are back where they were
            by.OnGate(gate1, false);
            Assert.IsFalse(survivor.gameObject.activeSelf, "the Survivor doesn't come back");
            Assert.IsFalse(fire.gameObject.activeSelf);
            foreach (var sc in Script.OptionalScenes("act1.stretch1"))
            {
                var a = npcs.Single(n => n.Def.id == sc.npc);
                bool ahead = sc.at > gate1 + RoadBystanders.GateReach;
                Assert.AreEqual(ahead, a.gameObject.activeSelf, sc.id + (ahead ? " waits further on" : " is gone for good"));
                Assert.AreEqual(ahead, by.Present(sc.npc), sc.id + ": offered to talk only while there");
            }
            Assert.IsTrue(Script.OptionalScenes("act1.stretch1").Any(sc => sc.at > gate1 + RoadBystanders.GateReach), "road 1 has someone past its first gate");
        }

        [Test]
        public void Walking_past_an_optional_npc_never_auto_triggers_their_dialogue_until_player_interacts()
        {
            _root = new GameObject("CheckpointOptional");
            var b = new FightBuilder(_root.transform, 7711, manualClock: true);
            b.AddGround();
            var kage = b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, new StandStill());
            var foe = b.Spawn(CharacterCatalog.Get(OrderFootman.Id), 1, new AIInputSource());
            var ctx = b.Build();
            ctx.Begin();
            kage.ResetForRound(1.4f, 1f); kage.BeginFight();
            foe.ResetForRound(20f, -1f); foe.BeginFight();
            var stager = new FightStager(ctx, kage);
            var npcs = CheckpointNpcStaging.SetUp("act1.stretch2", Script, _root.transform, stager);
            Assert.GreaterOrEqual(npcs.Count, 2, "Checkpoint Row stages multiple resting NPCs");
            foreach (var actor in npcs)
            {
                Assert.That(actor.State, Is.EqualTo(ActorPose.LieDown).Or.EqualTo(ActorPose.Prone), "lies wounded on the ground");
                CollectionAssert.DoesNotContain(ctx.Fighters.Select(f => f.gameObject), actor.gameObject, "never a combatant");
            }

            var d = new StoryDirector(ctx, Script, "act1.stretch2", id => id.Contains(".radio_"), null, stager);
            d.TitleCardDone();
            var first = Script.OptionalScenes("act1.stretch2")[0];

            // Walking right onto the NPC never forces dialogue
            Assert.IsFalse(d.TryRoadScene(first.at + 0.1, false), "optional scene never auto-triggers on walk");
            Assert.IsFalse(d.SceneRunning);

            // In range outside encounter: prompt appears; during encounter: hidden
            Assert.IsNull(d.NearestOptionalScene(first.at, inEncounter: true), "never offered during an encounter");
            var near = d.NearestOptionalScene(first.at + 0.3, inEncounter: false);
            Assert.AreSame(first, near, "offered when Kage is near");

            // Player chooses to talk
            Assert.IsTrue(d.TryOptionalScene(near));
            Assert.IsTrue(d.SceneRunning);
            Assert.IsInstanceOf<HeldInput>(kage.input);
            d.Skip();
            Assert.IsFalse(d.SceneRunning);
            Assert.AreEqual(StoryDirector.Beat.Play, d.Now);
            Assert.IsNull(d.NearestOptionalScene(first.at, inEncounter: false), "does not re-prompt once spoken to on this visit");
        }
    }
}
