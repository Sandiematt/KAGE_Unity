using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kage.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// A sub-boss stage plays before-scene → fight → after-scene (SAN-142), built with Kuroe: she stands at her notice board inking out a name with
    /// her back to the road, Kage walks up, she turns; after the final knock-out she is staged on one knee a step from Kage, facing him, and the
    /// after-scene plays; a loss doesn't play it. Every line is the owner's approved text, verbatim; her three fight lines are in the script.
    /// The kneel exists for Kuroe, Garan, Hisame, Shiden and Raikon.
    /// </summary>
    public class SubBossSceneTests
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

        static StoryScene SceneOf(string id) => StoryScripts.Main.scenes.Single(s => s.id == id);
        static List<(string speaker, string text)> Lines(StoryScene s) =>
            s.steps.Where(st => st.kind == StoryStepKind.Line).Select(st => (st.speaker, st.text)).ToList();

        // ---------------------------------------------------------------- the approved text

        static readonly (string, string)[] Before =
        {
            ("kuroe", "If you're here to report a neighbour, the line starts tomorrow."),
            ("kage", "I'm not reporting anyone. I'm looking for someone."),
            ("kuroe", "Everyone is. Most stop looking once I've finished the wall."),
            ("kage", "His name is Rem."),
            ("kuroe", "…Now there's a name I haven't painted in a while."),
            ("kage", "You knew him?"),
            ("kuroe", "I knew the word. Ten years ago I wrote it on every wall from here to the river. In red. Red's for traitors."),
            ("kage", "He wasn't a traitor."),
            ("kuroe", "Maybe not. Nobody tells me what's true, stranger. They tell me what to write. People read it enough times and it becomes true. That's how the Order keeps the peace."),
            ("kage", "That isn't peace. Just tell me where this road goes."),
            ("kuroe", "Past the checkpoints. Past the archive. All the way to General Raikon's gate. Nobody walks it. Least of all a man whose name I crossed out myself."),
            ("kage", "…Mine too?"),
            ("kuroe", "Lie down and stay unwritten. It's kinder that way."),
            ("kage", "Not today."),
        };

        static readonly (string, string)[] After =
        {
            ("kuroe", "Huh. The ink really won't take you."),
            ("kage", "Rem. Please. Anything."),
            ("kuroe", "…I'd tell you if I knew. Honestly. They handed me that story already finished. Whatever really happened, it's behind Raikon's gate, and he's kept it shut for ten years."),
            ("kage", "Then I'm going through it."),
            ("kuroe", "Then go by Checkpoint Row. Garan's hiding out there. He ran from Raikon once, so he knows that road better than anyone."),
            ("kuroe", "And if he asks… tell him the Censor never painted his name. He'll understand."),
        };

        [Test]
        public void Kuroes_stage_has_her_before_and_after_scenes_word_for_word()
        {
            var st = GameRules.Stage("act1.sub1");
            var before = SceneOf(st.SceneBefore);
            var after = SceneOf(st.SceneAfter);
            Assert.AreEqual(StoryHook.Before, before.hook);
            Assert.AreEqual(StoryHook.After, after.hook);
            CollectionAssert.AreEqual(Before, Lines(before));
            CollectionAssert.AreEqual(After, Lines(after).TakeWhile(l => l.speaker != "survivor_radio").ToList(), "her lines, before the Survivor's comment over the radio (SAN-151)");
            var problems = StoryScripts.Main.Problems();
            Assert.IsEmpty(problems, string.Join("; ", problems));
        }

        [Test]
        public void Her_three_fight_lines_are_in_the_script_on_their_triggers()
        {
            var lines = StoryScripts.Main.fightLines.Where(l => l.speaker == "kuroe").ToList();
            Assert.AreEqual(3, lines.Count);
            Assert.AreEqual("Every name ends in ink.", lines.Single(l => l.trigger == FightLineTrigger.Start).text);
            var censure = lines.Single(l => l.trigger == FightLineTrigger.Move);
            Assert.AreEqual("Struck out!", censure.text);
            KuroeAbilities.Register();
            var punish = AbilityCatalog.Get(KuroeAbilities.CensureId)?.move?.counterAnswer;
            Assert.IsNotNull(punish, "Censure answers its catch");
            Assert.AreEqual(punish.id, censure.move, "the line fires when Censure strikes back");
            var phase2 = lines.Single(l => l.trigger == FightLineTrigger.Phase);
            Assert.AreEqual(1, phase2.phase, "phase 2 (0 is the first)");
            Assert.AreEqual("Then I'll write you out in full!", phase2.text);
        }

        // ---------------------------------------------------------------- staged in her arena

        (FightContext ctx, FightBuilder b, Fighter kage, Fighter kuroe, FightStager stager) Arena()
        {
            _root = new GameObject("KuroeArena");
            var cam = new GameObject("Cam").AddComponent<CameraRig>();
            cam.transform.SetParent(_root.transform, false);
            Assert.IsTrue(BossArena.TryBuildForStage(_root.transform, cam, "act1.sub1"));
            var b = new FightBuilder(_root.transform, 4242, manualClock: true);
            b.AddGround();
            var kage = b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, new StandStill());
            var kuroe = b.Spawn(CharacterCatalog.Get(Kuroe.Id), 1, new StandStill());
            var ctx = b.Build();
            ctx.Begin();
            kage.ResetForRound(-1.25f, 1f); kage.BeginFight();
            kuroe.ResetForRound(1.25f, -1f); kuroe.BeginFight();
            b.Loop.StepHeadless();
            var stager = new FightStager(ctx, kage);
            stager.CastCharacters(StoryScripts.Main);
            // as the stage world wires it
            stager.OnProp = (prop, state, instant) => { foreach (var p in _root.GetComponentsInChildren<StageProp>(true)) if (p.Id == prop) p.SetState(state, instant); };
            stager.OnPose = (f, pose, instant) => { if (pose == StagingCueKind.Kneel) f.StoryKneel(kage, instant); else if (pose == StagingCueKind.Stand) f.ClearStoryPose(); };
            return (ctx, b, kage, kuroe, stager);
        }

        void Run(StoryDirector d, FightBuilder b, NoticeBoardInk board, int frames, bool advance = true)
        {
            for (int i = 0; i < frames && d.SceneRunning; i++)
            {
                if (advance && i % 20 == 0) d.Advance();
                d.Update(Dt);
                board?.Tick(Dt);
                b.Loop.StepHeadless();
            }
        }

        [Test]
        public void Before_the_fight_she_is_at_her_notice_board_inking_a_name_then_turns_to_kage()
        {
            var (ctx, b, kage, kuroe, stager) = Arena();
            var board = _root.GetComponentInChildren<NoticeBoardInk>(true);
            Assert.IsNotNull(board, "her notice board is a stage prop in her arena");
            Assert.AreEqual(NoticeBoardInk.Clean, board.State);
            var d = new StoryDirector(ctx, StoryScripts.Main, "act1.sub1", _ => false, null, stager);
            d.TitleCardDone();
            Assert.AreEqual(StoryDirector.Beat.BeforeScene, d.Now);
            Run(d, b, board, 2, advance: false);
            Assert.AreEqual(-1f, kuroe.facing, "her back to the road, facing her board");
            Assert.Less(kuroe.Pos.x, kage.Pos.x);
            Assert.Less(Mathf.Abs(kuroe.Pos.x - (OuterDistrictsBackdrop.KuroeBoardX + 1.25f)), 1.2f, "at the board");
            Assert.AreEqual(-1f, kage.facing, "Kage has walked up behind her");
            for (int i = 0; i < 200; i++) board.Tick(Dt);
            Assert.AreEqual(NoticeBoardInk.Inked, board.State, "the name struck out in red");
            Run(d, b, board, 60 * 120);
            Assert.IsFalse(d.SceneRunning);
            Assert.AreEqual(1f, kuroe.facing, "she turned round to him");
            Assert.AreEqual(StoryDirector.Beat.Play, d.Now, "then the fight");
        }

        static void KnockOut(Fighter f)
        {
            var ko = typeof(Fighter).GetMethod("KnockOut", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(ko);
            f.health = 0f;
            ko.Invoke(f, new object[] { new HitInfo { kb = new Vector2(2.5f, 3f) } });
        }

        [Test]
        public void After_the_final_knock_out_she_kneels_a_step_from_kage_and_the_after_scene_plays()
        {
            var (ctx, b, kage, kuroe, stager) = Arena();
            var d = new StoryDirector(ctx, StoryScripts.Main, "act1.sub1", id => id == "act1.sub1.before", null, stager);
            d.TitleCardDone();
            Assert.AreEqual(StoryDirector.Beat.Play, d.Now);
            KnockOut(kuroe);
            for (int i = 0; i < 90; i++) b.Loop.StepHeadless();      // she goes down and the knock-out plays out
            Assert.AreEqual(FState.KO, kuroe.state);
            Assert.IsNotNull(kuroe.FallBody(B.Hips), "lying as a ragdoll");
            d.PlayDone(true);
            Assert.AreEqual(StoryDirector.Beat.AfterScene, d.Now);
            Run(d, b, null, 1, advance: false);
            Assert.IsTrue(kuroe.Kneeling, "staged on one knee as the after-scene starts");
            Assert.IsNull(kuroe.FallBody(B.Hips), "up out of the ragdoll");
            Assert.AreEqual(FState.KO, kuroe.state, "still beaten: nobody fights her");
            Assert.AreEqual(Fighter.KneelDistance, Mathf.Abs(kuroe.Pos.x - kage.Pos.x), 0.05f, "a step from Kage, who stands over her");
            Assert.AreEqual(Mathf.Sign(kage.Pos.x - kuroe.Pos.x), kuroe.facing, "facing him");
            for (int i = 0; i < 60; i++) b.Loop.StepHeadless();
            var hips = kuroe.rig.Bone(B.Hips).position.y;
            var head = kuroe.rig.Bone(B.Head).position.y;
            Assert.That(hips, Is.InRange(0.25f, 0.75f), "hips low: down on one knee, not standing, not lying");
            Assert.Greater(head, hips + 0.4f, "upright enough to talk");
            Run(d, b, null, 60 * 90);
            Assert.AreEqual(StoryDirector.Beat.Results, d.Now);
        }

        [Test]
        public void Skipping_the_after_scene_leaves_her_kneeling_at_once()
        {
            var (ctx, b, kage, kuroe, stager) = Arena();
            var d = new StoryDirector(ctx, StoryScripts.Main, "act1.sub1", id => id == "act1.sub1.before", null, stager);
            d.TitleCardDone();
            KnockOut(kuroe);
            for (int i = 0; i < 30; i++) b.Loop.StepHeadless();
            d.PlayDone(true);
            d.Skip();
            Assert.IsTrue(kuroe.Kneeling);
            Assert.AreEqual(StoryDirector.Beat.Results, d.Now);
        }

        [Test]
        public void A_loss_shows_the_results_without_her_after_scene()
        {
            var (ctx, b, kage, kuroe, stager) = Arena();
            var d = new StoryDirector(ctx, StoryScripts.Main, "act1.sub1", id => id == "act1.sub1.before", null, stager);
            d.TitleCardDone();
            KnockOut(kage);
            d.PlayDone(false);
            Assert.AreEqual(StoryDirector.Beat.Results, d.Now);
            Assert.IsFalse(d.SceneRunning);
            Assert.IsFalse(kuroe.Kneeling);
        }

        [Test]
        public void A_new_round_lets_a_kneeling_fighter_go()
        {
            var (_, b, kage, kuroe, _) = Arena();
            KnockOut(kuroe);
            kuroe.StoryKneel(kage, true);
            Assert.IsTrue(kuroe.Kneeling);
            kuroe.ResetForRound(1.25f, -1f);
            Assert.IsFalse(kuroe.Kneeling);
            Assert.IsNull(kuroe.StoryPose);
        }

        [TestCase(Kuroe.Id)]
        [TestCase(Garan.Id)]
        [TestCase(Hisame.Id)]
        [TestCase(Shiden.Id)]
        [TestCase(Raikon.Id)]
        public void Every_sub_boss_and_raikon_kneels_on_one_knee(string id)
        {
            _root = new GameObject("Kneel_" + id);
            var b = new FightBuilder(_root.transform, 77, manualClock: true);
            b.AddGround();
            var kage = b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, new StandStill());
            var foe = b.Spawn(CharacterCatalog.Get(id), 1, new StandStill());
            var ctx = b.Build();
            ctx.Begin();
            kage.ResetForRound(-1.25f, 1f);
            foe.ResetForRound(1.25f, -1f);
            b.Loop.StepHeadless();
            KnockOut(foe);
            for (int i = 0; i < 40; i++) b.Loop.StepHeadless();
            foe.StoryKneel(kage, true);
            b.Loop.StepHeadless();
            Assert.IsTrue(foe.Kneeling, id);
            float scale = Mathf.Max(0.8f, foe.Character.bodyScale);
            float hips = foe.rig.Bone(B.Hips).position.y / scale, head = foe.rig.Bone(B.Head).position.y / scale;
            Assert.That(hips, Is.InRange(0.25f, 0.75f), id + ": hips low on one knee");
            Assert.Greater(head, hips + 0.4f, id + ": head up, able to talk");
            float footN = foe.rig.Bone(B.FootN).position.y, footF = foe.rig.Bone(B.FootF).position.y;
            Assert.Less(Mathf.Min(footN, footF), 0.3f, id + ": feet on the ground");
        }
    }
}
