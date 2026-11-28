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
        public void Raikons_challenge_opens_with_the_video_card_and_plays_the_screenplay_verbatim()
        {
            var sc = SceneOf(GameRules.Stage("act1.boss").SceneBefore);
            Assert.AreEqual(StoryHook.Before, sc.hook);
            Assert.AreEqual(StoryStepKind.Video, sc.steps[0].kind, "the video placeholder first");
            StringAssert.StartsWith("Kage steps out of the archive onto a wide stone bridge", sc.steps[0].caption);
            Assert.IsTrue(sc.steps.TakeWhile(st => st.kind != StoryStepKind.Line).Any(st => st.cue == StagingCueKind.Prop && st.prop == "strike" && st.state == "center"),
                "red lightning strikes the middle of the bridge before a word is said");
            var t = Texts(sc);
            Assert.AreEqual(9, t.Length);
            Assert.AreEqual("STOP RIGHT THERE! Not another step toward this gate!", t[0]);
            Assert.AreEqual("Raikon. Step aside. I have no fight with you.", t[1]);
            Assert.AreEqual("SHUT YOUR MOUTH! Do not speak that traitor's name in front of me! Because of Rem, everything I fought for turned to ash! Because of you two brothers, my life was thrown away! Lord Takashi gave me one command—to crush anyone who comes near this gate—and I will tear you apart with my own hands!", t[6]);
            Assert.AreEqual("If you won't open the gate, I'll cut my way through.", t[7]);
            Assert.AreEqual("COME ON THEN, LITTLE LORD! Let's see if your sword remembers how to bleed!", t[8]);
            var lines = sc.steps.Where(st => st.kind == StoryStepKind.Line).ToList();
            CollectionAssert.AreEqual(new[] { "raikon", "kage", "raikon", "kage", "raikon", "kage", "raikon", "kage", "raikon" }, lines.Select(l => l.speaker));
            StringAssert.StartsWith("Slams his heavy blade into the stone", lines[4].direction);
            StringAssert.StartsWith("Draws Kagetsu", lines[7].direction);
            StringAssert.StartsWith("Roars as red lightning wraps", lines[8].direction);
        }

        [Test]
        public void After_the_fight_raikon_tells_the_truth_verbatim_then_the_survivor_says_goodbye()
        {
            var sc = SceneOf(GameRules.Stage("act1.boss").SceneAfter);
            Assert.AreEqual(StagingCueKind.Kneel, sc.steps[0].cue, "Raikon on one knee as it opens");
            Assert.AreEqual("raikon", sc.steps[0].who);
            var t = Texts(sc);
            Assert.AreEqual("It's over, Raikon. The fight is done. Tell me the truth about what happened ten years ago.", t[0]);
            Assert.AreEqual("Dead? That stubborn brat? No... Rem didn't die ten years ago.", t[3]);
            Assert.AreEqual("Take it. That access token will open the gate to the City of Echoes. An old operative named Akari hides in that city—she knows what your brother was planning. Go find her, and tell Lord Takashi that my watch is finally over!", t[8]);
            Assert.AreEqual("You're still alive, Rem. Hold on a little longer. I'm coming for you.", t[9]);
            var order = sc.steps.Select((st, i) => (st, i)).ToList();
            int Find(System.Func<StoryStep, bool> f) => order.First(p => f(p.st)).i;
            int thrown = Find(st => st.prop == "token" && st.state == "thrown");
            int bolt = Find(st => st.prop == "strike" && st.state == "foe");
            int gone = Find(st => st.cue == StagingCueKind.Leave && st.who == "raikon");
            int taken = Find(st => st.prop == "token" && st.state == "taken");
            int open = Find(st => st.prop == "gate" && st.state == "open");
            int alive = Find(st => st.text != null && st.text.StartsWith("You're still alive"));
            int walksUp = Find(st => st.cue == StagingCueKind.Enter && st.who == "survivor");
            int leaves = Find(st => st.cue == StagingCueKind.Leave && st.who == "survivor");
            Assert.That(new[] { thrown, bolt, gone, taken, open, alive, walksUp, leaves }, Is.Ordered, "token down, the bolt, he's gone, the token picked up, the gates open, Kage's last line, the goodbye");
            var goodbye = sc.steps.Skip(walksUp).Where(st => st.kind == StoryStepKind.Line).ToList();
            Assert.IsTrue(goodbye.Any(l => l.speaker == "survivor" && l.text.Contains("City of Echoes")), "the city is further than he can go");
            Assert.IsTrue(goodbye.Any(l => l.speaker == "survivor" && l.text.Contains("Bring your brother home")));
            Assert.IsTrue(goodbye.Any(l => l.speaker == "survivor" && l.text.Contains("my Lord")));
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
        public void He_is_never_on_the_play_space_of_a_fight()
        {
            _root = new GameObject("Elsewhere");
            foreach (var id in new[] { "act1.stretch2", "act1.stretch3", "act1.stretch4", "act1.sub1", "act1.sub2", "act1.sub3", "act1.sub4" })
                Assert.IsNull(SurvivorStaging.SetUp(id, _root.transform, null, _ => false), id + ": only his voice");
            var bridge = SurvivorStaging.SetUp("act1.boss", _root.transform, null, _ => false);
            Assert.IsNotNull(bridge, "he comes to the bridge for his goodbye");
            Assert.IsFalse(bridge.gameObject.activeSelf, "out of sight through the fight");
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
            Assert.IsFalse(x.survivor.gameObject.activeSelf, "not on the bridge for the fight");
            Assert.AreEqual(GateBridgeGates.Closed, x.gates.State);
        }

        [Test]
        public void After_his_final_knock_out_he_kneels_vanishes_in_a_bolt_the_gates_open_and_the_survivor_says_goodbye()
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
            bool tokenDown = false, survivorUp = false;
            Run(d, x, 60 * 400, () =>
            {
                tokenDown |= x.token.State == AccessToken.Thrown;
                survivorUp |= x.survivor.gameObject.activeSelf;
            });
            Assert.IsFalse(d.SceneRunning);
            Assert.IsTrue(tokenDown, "the token at Kage's feet");
            Assert.AreEqual(AccessToken.Taken, x.token.State, "picked up");
            Assert.IsFalse(x.raikon.gameObject.activeSelf, "Raikon gone in the storm");
            Assert.GreaterOrEqual(x.strike.Strikes, 1, "struck by red lightning");
            for (int i = 0; i < 60 * 4; i++) x.gates.Tick(Dt);
            Assert.AreEqual(GateBridgeGates.Open, x.gates.State, "the iron gates open");
            Assert.AreEqual(1f, x.gates.Openness);
            Assert.IsTrue(survivorUp, "the Survivor came up the bridge");
            Assert.IsFalse(x.survivor.gameObject.activeSelf, "and has walked back into the rain");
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
            Assert.IsFalse(x.survivor.gameObject.activeSelf, "the Survivor gone");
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
            Assert.IsFalse(x.survivor.gameObject.activeSelf);
        }
    }
}
