using System.Collections.Generic;
using System.Linq;
using Kage.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// The Survivor's radio (SAN-136 rework): at the end of his Outer Districts scene he gives Kage an old army radio, and through Act I he
    /// speaks over it: before each new kind of foe on the road and before each sub-boss. His radio lines show in the dialogue box in the radio
    /// style with his portrait, though he isn't standing in the stage; they play on the road, never inside an encounter.
    /// </summary>
    public class SurvivorRadioTests
    {
        const string Radio = "survivor_radio";
        GameObject _root;

        [SetUp]
        public void SetUp() => StoryScripts.Reload();

        [TearDown]
        public void TearDown()
        {
            if (_root != null) Object.DestroyImmediate(_root);
            _root = null;
        }

        static StoryScript Script => StoryScripts.Main;

        /// <summary>His calls on the road (his comments in the sub-bosses' after-scenes, SAN-151, are checked with those scenes).</summary>
        static List<StoryScene> RadioScenes() =>
            Script.scenes.Where(s => s.hook == StoryHook.Road && s.steps.Any(st => st.kind == StoryStepKind.Line && st.speaker == Radio)).ToList();

        static List<CampaignStage> Act1 => GameRules.Stages.Where(s => s.Chapter == "act1").ToList();

        [Test]
        public void He_has_a_radio_voice_with_his_own_portrait()
        {
            var sp = Script.Speaker(Radio);
            Assert.IsNotNull(sp);
            Assert.AreEqual(SpeakerTextStyle.Radio, sp.style);
            Assert.AreEqual(PortraitKind.Rig, sp.portrait.kind);
            Assert.AreEqual(Survivor.Id, sp.portrait.character, "the same old man, heard over the wire");
            StringAssert.Contains("radio", sp.name.ToLowerInvariant());
            Assert.IsTrue(new StoryPortraits(Script).IsRadio(Radio));
            Assert.IsFalse(new StoryPortraits(Script).IsRadio("survivor"));
        }

        [Test]
        public void He_gives_kage_the_radio_and_stays_behind()
        {
            var steps = Script.scenes.Single(s => s.id == SurvivorStaging.RoadOneScene).steps;
            int gives = System.Array.FindIndex(steps, st => st.kind == StoryStepKind.Line && st.speaker == "survivor" && st.direction != null && st.direction.ToLowerInvariant().Contains("earpiece"));
            int leaves = System.Array.FindIndex(steps, st => st.kind == StoryStepKind.Cue && st.cue == StagingCueKind.Leave);
            Assert.Greater(gives, 0, "he hands over the communication device");
            Assert.AreEqual(-1, leaves, "he stays by his fire instead of following Kage");
        }

        [Test]
        public void He_warns_how_raikon_operates_each_act_one_district()
        {
            foreach (var stageId in new[] { "act1.stretch1", "act1.stretch2", "act1.stretch3", "act1.stretch4" })
            {
                var roadCalls = RadioScenes().Where(s => s.stage == stageId).ToList();
                Assert.IsTrue(roadCalls.Any(sc => sc.steps.Any(st => st.speaker == Radio && st.text.Contains("Raikon"))),
                    $"{stageId}: Survivor warns over radio how Raikon operates this area");
            }
        }

        [Test]
        public void Radio_lines_play_on_the_roads_of_act_one_after_he_hands_it_over_and_never_inside_an_encounter()
        {
            var scenes = RadioScenes();
            Assert.GreaterOrEqual(scenes.Count, 8);
            var roads = Act1.Where(s => s.Kind == StageKind.Stretch).Select(s => s.Id).ToList();
            var handover = Script.scenes.Single(s => s.id == SurvivorStaging.RoadOneScene);
            foreach (var sc in scenes)
            {
                Assert.AreEqual(StoryHook.Road, sc.hook, sc.id);
                CollectionAssert.Contains(roads, sc.stage, sc.id + " is on an Act I road");
                Assert.IsTrue(sc.steps.Where(st => st.kind == StoryStepKind.Line).All(st => st.speaker == Radio || st.speaker == "kage"), sc.id + ": just the two of them, over the radio");
                Assert.IsFalse(sc.steps.Any(st => st.kind == StoryStepKind.Cue && st.cue == StagingCueKind.Frame), sc.id + ": nobody to frame; he isn't there");
                if (sc.stage == handover.stage) Assert.Greater(sc.at, handover.at, sc.id + " comes after he hands the radio over");
                var road = StretchData.FromId(sc.stage);
                Assert.That(sc.at, Is.InRange(road.Start, road.Length - StretchData.EndReach), sc.id + " is on the road");
                foreach (var e in road.Encounters)
                    Assert.IsFalse(sc.at >= e.X && sc.at <= e.Gate, $"{sc.id} at {sc.at} plays outside the encounter at {e.X:0.0}..{e.Gate:0.0}");
            }
        }

        [Test]
        public void He_warns_kage_before_each_sub_boss()
        {
            var act = Act1;
            foreach (var sub in act.Where(s => s.Kind == StageKind.SubBoss))
            {
                var road = act[act.IndexOf(sub) - 1];
                Assert.AreEqual(StageKind.Stretch, road.Kind, sub.Id + " comes at the end of a road");
                var data = StretchData.FromId(road.Id);
                double lastGate = data.Encounters.Max(e => e.Gate);
                var warn = RadioScenes().Where(s => s.stage == road.Id && s.at > lastGate).ToList();
                Assert.AreEqual(1, warn.Count, $"one radio call on {road.Id} after its last fight, before {sub.Foe}");
                Assert.IsTrue(warn[0].steps.Any(st => st.speaker == Radio && st.text.Contains(sub.Foe)), $"{warn[0].id} names {sub.Foe}");
            }
        }

        [Test]
        public void He_warns_kage_before_each_new_kind_of_foe_on_the_road()
        {
            var known = new HashSet<string>();
            foreach (var st in GameRules.Stages)
            {
                var data = StretchData.FromId(st.Id);
                if (data == null) continue;
                double from = data.Start;
                foreach (var e in data.Encounters)
                {
                    var fresh = e.Waves.SelectMany(w => w).Where(id => !known.Contains(id)).Distinct().ToList();
                    if (st.Chapter == "act1" && fresh.Count > 0)
                        Assert.IsTrue(RadioScenes().Any(s => s.stage == st.Id && s.at > from && s.at < e.X),
                            $"{st.Id}: a radio call between {from:0.0} and {e.X:0.0} before the first {string.Join(", ", fresh)}");
                    foreach (var id in fresh) known.Add(id);
                    from = e.Gate;
                }
            }
        }

        [Test]
        public void A_radio_line_shows_in_the_radio_style_with_his_portrait_though_he_is_not_there()
        {
            _root = new GameObject("RoadOneRadio");
            var b = new FightBuilder(_root.transform, 2212, manualClock: true);
            b.AddGround();
            var kage = b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, HeldInput.Instance);
            var ctx = b.Build();
            ctx.Begin();
            var stager = new FightStager(ctx, kage);
            var call = RadioScenes().Where(s => s.stage == "act1.stretch1").OrderBy(s => s.at).First();
            var d = new StoryDirector(ctx, Script, "act1.stretch1", id => id == SurvivorStaging.RoadOneScene, null, stager);
            d.TitleCardDone();
            Assert.IsTrue(d.TryRoadScene(call.at + 0.1, false), "his first call comes as Kage walks on");
            Assert.IsNull(stager.ActorFor("survivor"), "nobody is standing there");
            var v = d.View(InputDeviceKind.Keyboard);
            Assert.IsTrue(v.HasValue);
            Assert.AreEqual(DialogueKind.Line, v.Value.kind);
            Assert.AreEqual(Radio, v.Value.speakerId);
            Assert.AreEqual(SpeakerTextStyle.Radio, v.Value.style);
            Assert.AreEqual(Radio, v.Value.rightSpeaker, "his portrait on the right");
            d.Skip();
            Assert.IsFalse(d.SceneRunning, "a call can be skipped like any scene");
        }
    }
}
