using System.Linq;
using System.Reflection;
using Kage.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// The end of Act I (SAN-152) and the Survivor's guidance through it (SAN-151). On the Gate Bridge: the video card, a red bolt on the middle
    /// of the bridge, Raikon's challenge verbatim; after his final knock-out he kneels, tells Kage the truth verbatim, throws down the access
    /// token, a red bolt takes him, Kage picks the token up, the iron gates open, and the Survivor walks up to say goodbye and walks back into
    /// the rain. Skipping leaves the same end; a loss plays none of it. On the way there the Survivor speaks over his radio after each
    /// sub-boss and at the start of road 4; he is never on the play space during a fight.
    /// </summary>
    public class ActOneEndingTests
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

        static StoryScript Script => StoryScripts.Main;
        static StoryScene SceneOf(string id) => Script.scenes.Single(s => s.id == id);
        static string[] Texts(StoryScene s, string speaker = null) =>
            s.steps.Where(st => st.kind == StoryStepKind.Line && (speaker == null || st.speaker == speaker)).Select(st => st.text).ToArray();

        // ---------------------------------------------------------------- the script

        [Test]
        public void Raikons_challenge_opens_with_the_video_card_and_has_all_phase_dialogues()
        {
            var sc = SceneOf(GameRules.Stage("act1.boss").SceneBefore);
            Assert.AreEqual(StoryHook.Before, sc.hook);
            Assert.AreEqual(StoryStepKind.Video, sc.steps[0].kind, "the video placeholder first");
            StringAssert.Contains("bridge", sc.steps[0].caption);
            Assert.IsTrue(sc.steps.TakeWhile(st => st.kind != StoryStepKind.Line).Any(st => st.cue == StagingCueKind.Prop && st.prop == "strike" && st.state == "center"),
                "red lightning strikes the middle of the bridge before a word is said");
            var lines = sc.steps.Where(st => st.kind == StoryStepKind.Line).ToList();
            Assert.AreEqual(9, lines.Count);
            CollectionAssert.AreEqual(new[] { "raikon", "kage", "raikon", "kage", "raikon", "kage", "raikon", "kage", "raikon" }, lines.Select(l => l.speaker));
            Assert.IsTrue(sc.steps.Any(st => st.prop == "raikon" && st.state == "sparks"));
            Assert.IsTrue(sc.steps.Any(st => st.prop == "raikon" && st.state == "wrap"));

            // Every phase transition after Phase 1 has its own terrifying Raikon dialogue scene
            for (int ph = 1; ph <= 3; ph++)
            {
                var psc = Script.PhaseScene("act1.boss", ph);
                Assert.IsNotNull(psc, $"Raikon phase {ph} dialogue scene exists");
                Assert.AreEqual(StoryHook.Phase, psc.hook);
                var pLines = psc.steps.Where(st => st.kind == StoryStepKind.Line).ToList();
                Assert.IsTrue(pLines.Any(l => l.speaker == "raikon"), $"phase {ph}: Raikon speaks");
                Assert.IsTrue(pLines.Any(l => l.speaker == "kage"), $"phase {ph}: Kage responds");
            }
        }

        [Test]
        public void After_the_fight_raikon_tells_the_truth_then_the_survivor_says_goodbye_over_radio()
        {
            var sc = SceneOf(GameRules.Stage("act1.boss").SceneAfter);
            Assert.AreEqual(StagingCueKind.Kneel, sc.steps[0].cue, "Raikon on one knee as it opens");
            Assert.AreEqual("raikon", sc.steps[0].who);
            var t = Texts(sc);
            Assert.IsTrue(t.Any(l => l.Contains("Rem didn't die")), "Raikon reveals Rem survived");
            Assert.IsTrue(t.Any(l => l.Contains("City of Echoes") && l.Contains("Akari")), "Raikon reveals City of Echoes and Akari");
            Assert.IsTrue(t.Any(l => l.Contains("still alive, Rem")), "Kage's vow");
            var order = sc.steps.Select((st, i) => (st, i)).ToList();
            int Find(System.Func<StoryStep, bool> f) => order.First(p => f(p.st)).i;
            int thrown = Find(st => st.prop == "token" && st.state == "thrown");
            int bolt = Find(st => st.prop == "strike" && st.state == "foe");
            int gone = Find(st => st.cue == StagingCueKind.Leave && st.who == "raikon");
            int taken = Find(st => st.prop == "token" && st.state == "taken");
            int open = Find(st => st.prop == "gate" && st.state == "open");
            int alive = Find(st => st.text != null && st.text.Contains("still alive, Rem"));
            int firstRadio = Find(st => st.kind == StoryStepKind.Line && st.speaker == "survivor_radio");
            Assert.That(new[] { thrown, bolt, gone, taken, open, alive, firstRadio }, Is.Ordered, "token down, bolt, Raikon gone, token taken, gates open, Kage's vow, Survivor radio goodbye");
            Assert.IsFalse(sc.steps.Any(st => st.who == "survivor"), "the Survivor never physically followed Kage onto the bridge");
            var goodbye = sc.steps.Skip(firstRadio).Where(st => st.kind == StoryStepKind.Line).ToList();
            Assert.IsTrue(goodbye.Any(l => l.speaker == "survivor_radio" && l.text.Contains("City of Echoes")), "past radio range");
            Assert.IsTrue(goodbye.Any(l => l.speaker == "survivor_radio" && l.text.Contains("Bring your brother home")));
        }

        [Test]
        public void The_survivor_speaks_over_his_radio_after_every_sub_boss_and_at_the_start_of_road_four()
        {
            foreach (var (stage, foe) in new[] { ("act1.sub1", "kuroe"), ("act1.sub2", "garan"), ("act1.sub3", "hisame"), ("act1.sub4", "shiden") })
            {
                var sc = SceneOf(GameRules.Stage(stage).SceneAfter);
                Assert.AreEqual(StoryHook.After, sc.hook, stage);
                Assert.IsTrue(sc.steps.Any(st => st.cue == StagingCueKind.Kneel && st.who == foe), stage + ": the beaten sub-boss kneels");
                var lines = sc.steps.Where(st => st.kind == StoryStepKind.Line).ToList();
                int lastFoe = lines.FindLastIndex(l => l.speaker == foe);
                int firstRadio = lines.FindIndex(l => l.speaker == "survivor_radio");
                Assert.GreaterOrEqual(firstRadio, 0, stage + ": his comment");
                Assert.Greater(firstRadio, lastFoe, stage + ": after the sub-boss has said its piece");
                Assert.IsFalse(sc.steps.Any(st => st.who == "survivor"), stage + ": over the radio, not standing there");
            }
            var road4 = StretchData.FromId("act1.stretch4");
            var opener = Script.scenes.Where(s => s.stage == "act1.stretch4" && s.hook == StoryHook.Road && s.at < road4.Encounters[0].X).ToList();
            Assert.AreEqual(1, opener.Count, "a call as Kage walks into the archive");
            Assert.IsTrue(opener[0].steps.Any(st => st.speaker == "survivor_radio"));
        }

        [Test]
        public void He_is_never_on_the_play_space_of_any_later_stage()
        {
            _root = new GameObject("Elsewhere");
            foreach (var id in new[] { "act1.stretch2", "act1.stretch3", "act1.stretch4", "act1.sub1", "act1.sub2", "act1.sub3", "act1.sub4", "act1.boss" })
                Assert.IsNull(SurvivorStaging.SetUp(id, _root.transform, null, _ => false), id + ": only his voice over the radio");
        }

        // ---------------------------------------------------------------- staged on the Gate Bridge

        sealed class Bridge
        {
            public FightContext ctx;
            public FightBuilder b;
            public Fighter kage, raikon;
            public FightStager stager;
            public StoryActor survivor;
            public GateBridgeGates gates;
            public BridgeStrike strike;
            public AccessToken token;
        }

        Bridge Build()
        {
            _root = new GameObject("GateBridge");
            var cam = new GameObject("Cam").AddComponent<CameraRig>();
            cam.transform.SetParent(_root.transform, false);
            Assert.IsTrue(BossArena.TryBuildForStage(_root.transform, cam, "act1.boss"));
            var x = new Bridge { b = new FightBuilder(_root.transform, 5151, manualClock: true) };
            x.b.AddGround();
            x.kage = x.b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, new StandStill());
            x.raikon = x.b.Spawn(CharacterCatalog.Get(Raikon.Id), 1, new StandStill());
            x.ctx = x.b.Build();
            x.ctx.Begin();
            x.kage.ResetForRound(-1.25f, 1f); x.kage.BeginFight();
            x.raikon.ResetForRound(1.25f, -1f); x.raikon.BeginFight();
            x.b.Loop.StepHeadless();
            x.stager = new FightStager(x.ctx, x.kage);
            x.stager.CastCharacters(Script);
            x.survivor = SurvivorStaging.SetUp("act1.boss", _root.transform, x.stager, _ => false);
            // as the stage world wires them
            x.stager.OnProp = (prop, state, instant) =>
            {
                if (GateBridgeStaging.OnProp(_root.transform, prop, state, instant, x.kage, x.raikon)) return;
                foreach (var p in _root.GetComponentsInChildren<StageProp>(true)) if (p.Id == prop) p.SetState(state, instant);
            };
            x.stager.OnPose = (f, pose, instant) => { if (pose == StagingCueKind.Kneel) f.StoryKneel(x.kage, instant); else if (pose == StagingCueKind.Stand) f.ClearStoryPose(); };
            x.gates = _root.GetComponentInChildren<GateBridgeGates>(true);
            x.strike = _root.GetComponentInChildren<BridgeStrike>(true);
            x.token = _root.GetComponentInChildren<AccessToken>(true);
            Assert.IsNotNull(x.strike);
            Assert.IsNotNull(x.token);
            return x;
        }

        void Run(StoryDirector d, Bridge x, int frames, System.Action each = null)
        {
            for (int i = 0; i < frames && d.SceneRunning; i++)
            {
                if (i % 20 == 0) d.Advance();
                d.Update(Dt);
                x.stager.Tick(Dt);
                if (x.survivor != null && x.survivor.gameObject.activeSelf) x.survivor.Tick(Dt);
                x.gates.Tick(Dt);
                x.strike.Tick(Dt);
                if (x.raikon.gameObject.activeSelf) x.b.Loop.StepHeadless();
                each?.Invoke();
            }
        }

        static void KnockOut(Fighter f)
        {
            f.health = 0f;
            typeof(Fighter).GetMethod("KnockOut", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(f, new object[] { new HitInfo { kb = new Vector2(2f, 3f) } });
        }

        [Test]
        public void His_challenge_opens_with_a_bolt_on_the_middle_of_the_bridge_and_the_survivor_is_not_there()
        {
            var x = Build();
            var d = new StoryDirector(x.ctx, Script, "act1.boss", _ => false, null, x.stager);
            d.TitleCardDone();
            Assert.AreEqual(StoryDirector.Beat.BeforeScene, d.Now);
            bool struck = false;
            Run(d, x, 60 * 200, () => struck |= x.strike.Strikes > 0 && Mathf.Abs(x.strike.LastX) < 0.01f);
            Assert.IsTrue(struck, "the bolt on the middle of the bridge");
            Assert.AreEqual(StoryDirector.Beat.Play, d.Now, "then the fight");
            Assert.IsNull(x.survivor, "the Survivor stays back in the Outer Districts");
            Assert.AreEqual(GateBridgeGates.Closed, x.gates.State);
        }

        [Test]
        public void Raikons_phase_scenes_pause_the_fight_immediately_then_play_vfx_after_dialogue()
        {
            var x = Build();
            var d = new StoryDirector(x.ctx, Script, "act1.boss", id => id == "act1.boss.before", null, x.stager);
            x.raikon.Phases.OnPhaseDeferred = ph => d.TryPhaseScene(ph);
            d.TitleCardDone();
            Assert.AreEqual(StoryDirector.Beat.Play, d.Now);

            var phases = new[]
            {
                (phase: 1, threshold: RaikonAscendant.Phase2At, move: RaikonAscendant.StormKindling),
                (phase: 2, threshold: RaikonAscendant.Phase3At, move: RaikonAscendant.Ascension),
                (phase: 3, threshold: RaikonAscendant.OverloadAt, move: RaikonAscendant.FinalOverload),
            };

            foreach (var (ph, threshold, expectedMove) in phases)
            {
                int stormBefore = RaikonStorm.PowerOf(x.raikon);
                x.raikon.health = x.raikon.maxHealth * (threshold - 0.01f);
                x.b.Loop.StepHeadless();

                // 1. Immediately paused on the exact phase-crossing frame; dialogue open; VFX and entry move deferred
                Assert.IsTrue(x.ctx.FightPaused, $"phase {ph}: fight pauses immediately");
                Assert.IsTrue(d.SceneRunning, $"phase {ph}: dialogue starts immediately");
                Assert.AreEqual(StoryDirector.Beat.PhaseScene, d.Now);
                Assert.IsTrue(x.raikon.Phases.HasDeferredEntry, $"phase {ph}: VFX and entry move wait for dialogue");
                Assert.IsNull(x.raikon.ForcedMove, $"phase {ph}: forced phase-entry move does not start during dialogue");
                Assert.AreEqual(stormBefore, RaikonStorm.PowerOf(x.raikon), $"phase {ph}: storm VFX does not escalate during dialogue");

                // 2. Fight stays completely frozen while dialogue runs (clock frame does not advance, no moves start)
                int frozenFrame = x.ctx.Clock.Frame;
                Vector2 kagePos = x.kage.Pos, raikonPos = x.raikon.Pos;
                for (int i = 0; i < 60; i++)
                {
                    d.Update(Dt);
                    Assert.IsFalse(x.b.Loop.StepHeadless(), $"phase {ph}: fight loop stays frozen while dialogue runs");
                }
                Assert.AreEqual(frozenFrame, x.ctx.Clock.Frame, $"phase {ph}: fight clock does not advance during dialogue");
                Assert.AreEqual(kagePos, x.kage.Pos, $"phase {ph}: Kage stays frozen");
                Assert.AreEqual(raikonPos, x.raikon.Pos, $"phase {ph}: Raikon stays frozen");

                // 3. Dialogue finishes -> fight unpauses -> deferred VFX & entry move trigger right away
                Run(d, x, 60 * 120);
                Assert.IsFalse(d.SceneRunning);
                Assert.IsFalse(x.ctx.FightPaused, $"phase {ph}: fight unpauses after dialogue");
                Assert.AreEqual(StoryDirector.Beat.Play, d.Now);
                x.raikon.Phases.PlayDeferredEntry();
                Assert.IsFalse(x.raikon.Phases.HasDeferredEntry);
                Assert.AreEqual(ph, RaikonStorm.PowerOf(x.raikon), $"phase {ph}: storm VFX escalates right after dialogue");
                Assert.AreSame(expectedMove, x.raikon.ForcedMove, $"phase {ph}: phase-entry VFX move queues right after dialogue");

                // Advance until the phase-entry move starts and finishes before testing the next phase
                for (int i = 0; i < 15 && x.raikon.move != expectedMove; i++) x.b.Loop.StepHeadless();
                Assert.AreSame(expectedMove, x.raikon.move, $"phase {ph}: {expectedMove.id} plays immediately after dialogue");
                for (int i = 0; i < 300 && x.raikon.Busy; i++) { x.b.Loop.StepHeadless(); x.kage.health = x.kage.maxHealth; }
            }
        }

        [Test]
        public void After_his_final_knock_out_he_kneels_vanishes_in_a_bolt_the_gates_open_and_the_survivor_signs_off_on_radio()
        {
            var x = Build();
            var d = new StoryDirector(x.ctx, Script, "act1.boss", id => id == "act1.boss.before", null, x.stager);
            d.TitleCardDone();
            KnockOut(x.raikon);
            for (int i = 0; i < 90; i++) x.b.Loop.StepHeadless();
            d.PlayDone(true);
            Assert.AreEqual(StoryDirector.Beat.AfterScene, d.Now);
            Run(d, x, 2);
            Assert.IsTrue(x.raikon.Kneeling, "on one knee as the scene opens");
            bool tokenDown = false, radioHeard = false;
            Run(d, x, 60 * 400, () =>
            {
                tokenDown |= x.token.State == AccessToken.Thrown;
                var v = d.View(InputDeviceKind.Keyboard);
                if (v.HasValue && v.Value.kind == DialogueKind.Line && v.Value.speakerId == "survivor_radio") radioHeard = true;
            });
            Assert.IsFalse(d.SceneRunning);
            Assert.IsTrue(tokenDown, "the token at Kage's feet");
            Assert.AreEqual(AccessToken.Taken, x.token.State, "picked up");
            Assert.IsFalse(x.raikon.gameObject.activeSelf, "Raikon gone in the storm");
            Assert.GreaterOrEqual(x.strike.Strikes, 1, "struck by red lightning");
            for (int i = 0; i < 60 * 4; i++) x.gates.Tick(Dt);
            Assert.AreEqual(GateBridgeGates.Open, x.gates.State, "the iron gates open");
            Assert.AreEqual(1f, x.gates.Openness);
            Assert.IsTrue(radioHeard, "the Survivor says goodbye over the radio");
            Assert.AreEqual(StoryDirector.Beat.Results, d.Now);
        }

        [Test]
        public void Skipping_his_after_scene_leaves_the_same_end()
        {
            var x = Build();
            var d = new StoryDirector(x.ctx, Script, "act1.boss", id => id == "act1.boss.before", null, x.stager);
            d.TitleCardDone();
            KnockOut(x.raikon);
            for (int i = 0; i < 30; i++) x.b.Loop.StepHeadless();
            d.PlayDone(true);
            d.Skip();
            Assert.AreEqual(GateBridgeGates.Open, x.gates.State);
            Assert.AreEqual(1f, x.gates.Openness, "open at once");
            Assert.IsFalse(x.raikon.gameObject.activeSelf, "Raikon gone");
            Assert.AreEqual(AccessToken.Taken, x.token.State);
            Assert.AreEqual(StoryDirector.Beat.Results, d.Now);
        }

        [Test]
        public void A_loss_plays_none_of_it()
        {
            var x = Build();
            var d = new StoryDirector(x.ctx, Script, "act1.boss", id => id == "act1.boss.before", null, x.stager);
            d.TitleCardDone();
            KnockOut(x.kage);
            d.PlayDone(false);
            Assert.AreEqual(StoryDirector.Beat.Results, d.Now);
            Assert.IsFalse(d.SceneRunning);
            Assert.AreEqual(GateBridgeGates.Closed, x.gates.State, "the gates stay shut");
        }
    }
}
