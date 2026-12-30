using System.Collections.Generic;
using System.Text;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Kage.Tests
{
    /// <summary>
    /// The foe style layer and the Act II reader (SAN-155, ADR-0012), at the deterministic fight: Kage on scripted input against a foe on its
    /// real AI with a small test style registered for its character id, on a manual clock (<see cref="FightBuilder"/>, <see cref="FightLoop.StepHeadless"/>).
    /// What is asserted is what the fight shows: the moves the foe starts, the events (a parry, a hit), positions, and the reader's public counts.
    /// </summary>
    public class FoeStyleTests
    {
        const string Foe = "order_footman";

        GameObject _root;
        Scene _world;
        SimulationMode2D _simMode;
        readonly List<string> _registered = new();

        [SetUp]
        public void SetUp() { _simMode = Physics2D.simulationMode; }

        [TearDown]
        public void TearDown()
        {
            foreach (var id in _registered) FoeStyles.Unregister(id);
            _registered.Clear();
            EndFight();
            GameFeel.ManualClock = null;
            Physics2D.simulationMode = _simMode;
        }

        // ================================================================ test styles

        /// <summary>A style made of the rules and read the test gives it.</summary>
        sealed class TestStyle : FoeStyle
        {
            public System.Func<StyleView, MoveDef, BlowRead> read;
            public TestStyle Add(string name, StyleResponse response, System.Action<StyleRule> situation)
            {
                situation(Rule(name, response));
                return this;
            }
            public override BlowRead ReadBlow(StyleView v, MoveDef blow) => read != null ? read(v, blow) : BlowRead.Pass;
        }

        void Register(string characterId, System.Func<FoeStyle> make)
        {
            FoeStyles.Register(characterId, make);
            _registered.Add(characterId);
        }

        // ================================================================ the fight

        sealed class Duel
        {
            public FightLoop loop;
            public FightContext ctx;
            public Fighter kage, foe;
            public AIInputSource ai;
            public readonly List<CombatEvent> events = new();
        }

        void EndFight()
        {
            if (_root != null) Object.DestroyImmediate(_root);
            _root = null;
            if (_world.IsValid()) EditorSceneManager.ClosePreviewScene(_world);
            _world = default;
        }

        Duel Fight(string foeId, ScriptedInput kageIn, float kageX = -1f, float foeX = 1f, int seed = 155)
        {
            EndFight();
            _root = new GameObject("FoeStyle");
            // a physics world of its own: the shared one keeps state from earlier fights, and the last digits of a position then differ from run to run
            _world = EditorSceneManager.NewPreviewScene();
            SceneManager.MoveGameObjectToScene(_root, _world);
            var b = new FightBuilder(_root.transform, seed, manualClock: true);
            b.Context.UseOwnScene(_world);
            b.AddGround();
            var ai = new AIInputSource();
            var kage = b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, kageIn);
            var foe = b.Spawn(CharacterCatalog.Get(foeId), 1, ai);
            var ctx = b.Build();
            var d = new Duel { loop = b.Loop, ctx = ctx, kage = kage, foe = foe, ai = ai };
            ctx.Events.Published += e => d.events.Add(e);
            ctx.Begin();
            float toFoe = Mathf.Sign(foeX - kageX);
            kage.ResetForRound(kageX, toFoe); kage.BeginFight();
            foe.ResetForRound(foeX, -toFoe); foe.BeginFight();
            return d;
        }

        /// <summary>Steps the fight until <paramref name="done"/> or <paramref name="max"/> steps (hit-stop steps included).</summary>
        static void Run(Duel d, int max, System.Func<bool> done = null)
        {
            for (int i = 0; i < max; i++)
            {
                if (done != null && done()) return;
                d.loop.StepHeadless();
            }
        }

        /// <summary>A Kage who walks, attacks, guards, jumps and waits: ordinary mixed play, repeated.</summary>
        static ScriptedInput MixedPlay(int rounds = 12)
        {
            var s = new ScriptedInput();
            for (int i = 0; i < rounds; i++)
                s.Add(24, fwd: 1).Add(2, buttons: "P").Add(30).Add(2, buttons: "S").Add(40).Add(40, buttons: "G")
                 .Add(2, dy: -1, buttons: "K").Add(30).Add(14, fwd: -1).Add(2, dy: 1).Add(40);
            return s;
        }

        // ================================================================ rules

        [Test]
        public void A_rule_fires_in_its_situation_and_its_response_is_played()
        {
            const string rule = "a held guard: the low kick under it";
            Register(Foe, () => new TestStyle().Add(rule, StyleResponse.Move(Btn.K, dy: -1), r => r.Within(0f, 1.6f).KageGuarding()));

            var d = Fight(Foe, new ScriptedInput().Add(400, buttons: "G"), kageX: -0.55f, foeX: 0.55f);
            Assert.IsNotNull(d.ai.Style, "the footman's style is found by its character id");
            var lowKick = d.foe.moves.Select(Btn.K, 0, -1, false, d.foe);
            Assume.That(lowKick, Is.Not.Null);
            Run(d, 240, () => d.ai.StyleRulesFired > 0);
            Assert.AreEqual(rule, d.ai.LastStyleRule, "the rule fired at a decision point with Kage's guard up");
            Assert.IsTrue(d.kage.IsGuarding);
            Run(d, 30, () => d.foe.move == lowKick);
            Assert.AreSame(lowKick, d.foe.move, "and the foe plays its response at once");
        }

        [Test]
        public void A_rule_whose_situation_does_not_hold_never_fires()
        {
            Register(Foe, () => new TestStyle().Add("a held guard: the low kick under it", StyleResponse.Move(Btn.K, dy: -1), r => r.Within(0f, 1.6f).KageGuarding()));

            var d = Fight(Foe, new ScriptedInput().Add(400), kageX: -0.55f, foeX: 0.55f);   // Kage stands, no guard
            Run(d, 240);
            Assert.Greater(d.ai.StyleDecisionsAsked, 0, "the style was asked at the foe's decision points");
            Assert.AreEqual(0, d.ai.StyleRulesFired, "but its rule never fired");
        }

        [Test]
        public void A_rule_can_answer_with_an_ability()
        {
            Register(Kuroe.Id, () => new TestStyle().Add("Censure, always", StyleResponse.Ability("censure"), r => r.Within(0f, 99f)));
            var d = Fight(Kuroe.Id, new ScriptedInput().Add(400), kageX: -1f, foeX: 1f);
            var censure = d.foe.AbilityMove("censure");
            Assume.That(censure, Is.Not.Null);
            Run(d, 120, () => d.foe.move == censure);
            Assert.AreSame(censure, d.foe.move, "the ability's move plays");
            Assert.AreEqual("Censure, always", d.ai.LastStyleRule);
        }

        [Test]
        public void A_strings_steps_play_in_order_each_once_the_fighter_can_take_it()
        {
            Register(Foe, () => new TestStyle().Add("out, then in with the weapon",
                StyleResponse.String(StyleStep.Walk(-1, 16), StyleStep.Wait(6), StyleStep.Press(Btn.S), StyleStep.Press(Btn.K, dy: -1)),
                r => r.Within(0f, 2f).Cooldown(9999)));
            var d = Fight(Foe, new ScriptedInput().Add(400), kageX: -0.6f, foeX: 0.6f);
            float x0 = d.foe.Pos.x;
            var weapon = d.foe.moves.Select(Btn.S, 0, 0, false, d.foe);
            var lowKick = d.foe.moves.Select(Btn.K, 0, -1, false, d.foe);
            Run(d, 120, () => d.foe.move == weapon);
            Assert.AreSame(weapon, d.foe.move, "the weapon comes after the walk");
            Assert.Greater(d.foe.Pos.x, x0 + 0.05f, "the foe stepped away from Kage first");
            Run(d, 120, () => d.foe.move == lowKick);
            Assert.AreSame(lowKick, d.foe.move, "then the low kick, once the weapon move let it");
            Assert.AreEqual(1, d.ai.StyleRulesFired, "one rule fired: the whole string was its response");
        }

        [Test]
        public void A_step_out_is_never_taken_into_a_wall_behind()
        {
            // with its back to the wall the step out can't start, so the next rule in order takes the decision point
            Register(Foe, () => new TestStyle()
                .Add("out", StyleResponse.StepOut(20), r => r.OwnCornered())
                .Add("in", StyleResponse.StepIn(4), r => r.OwnCornered()));
            var d = Fight(Foe, new ScriptedInput().Add(400), kageX: 6.4f, foeX: 7.6f);
            var fired = new HashSet<string>();
            int count = 0;
            Run(d, 300, () =>
            {
                if (d.ai.StyleRulesFired != count) { count = d.ai.StyleRulesFired; fired.Add(d.ai.LastStyleRule); }
                return false;
            });
            Assert.IsTrue(fired.Contains("in"), "the foe was cornered at a decision point and stepped in");
            Assert.IsFalse(fired.Contains("out"), "the step out never fired into the wall");
        }

        // ================================================================ no style, or a style that doesn't fire

        /// <summary>The fight, frame by frame: both fighters' position, state, move, health and posture, and every combat event.</summary>
        string Trace(string foeId, System.Func<FoeStyle> style, out AIInputSource ai, int steps = 1500)
        {
            FoeStyles.Unregister(foeId);
            if (style != null) Register(foeId, style);
            var d = Fight(foeId, MixedPlay(), kageX: -1.5f, foeX: 1.5f, seed: 1550);
            var sb = new StringBuilder();
            d.ctx.Events.Published += e => sb.Append(e.ToLine()).Append('\n');
            for (int i = 0; i < steps; i++)
            {
                d.loop.StepHeadless();
                foreach (var f in new[] { d.kage, d.foe })
                    sb.Append(f.Pos.x.ToString("F4")).Append(',').Append(f.Pos.y.ToString("F4")).Append(',').Append(f.state).Append(',')
                      .Append(f.move?.id).Append(',').Append(f.moveFrame).Append(',').Append(f.health.ToString("F3")).Append(',')
                      .Append(f.Posture.ToString("F3")).Append('|');
                sb.Append('\n');
            }
            ai = d.ai;
            FoeStyles.Unregister(foeId);
            return sb.ToString();
        }

        /// <summary>A style that is asked everything and does nothing: its rules never hold or never roll, its read always passes (after a roll).</summary>
        static FoeStyle Idle() => new TestStyle
        {
            read = (v, blow) => v.Chance(0.5f) ? BlowRead.Pass : BlowRead.Pass,
        }
            .Add("never rolls", StyleResponse.Move(Btn.S), r => r.Within(0f, 99f).Chance(0f))
            .Add("never holds", StyleResponse.Move(Btn.K), r => r.When(_ => false))
            .Add("never rolls, every frame", StyleResponse.Move(Btn.P), r => r.EveryFrame().Chance(0f));

        static int FirstDifference(string a, string b)
        {
            var la = a.Split('\n'); var lb = b.Split('\n');
            for (int i = 0; i < Mathf.Min(la.Length, lb.Length); i++) if (la[i] != lb[i]) return i;
            return la.Length == lb.Length ? -1 : Mathf.Min(la.Length, lb.Length);
        }

        [TestCase("order_footman")]
        [TestCase("hollow_shade")]
        [TestCase(Kuroe.Id)]
        public void Where_no_rule_fires_the_shared_AI_decides_frame_for_frame_as_with_no_style(string foeId)
        {
            // a sub-boss expects blows by himself only while no style reads them for him (AIInputSource.Deflect.cs), and this one says that it does: left out of the comparison
            var alike = JsonUtility.FromJson<BossTuning>(JsonUtility.ToJson(BossTuning.Current));
            alike.deflect = false;
            string plain, styled;
            AIInputSource ai;
            Tuning.Override(alike);
            try
            {
                plain = Trace(foeId, null, out _);
                styled = Trace(foeId, Idle, out ai);
            }
            finally { Tuning.ClearOverrides(); }
            Assert.Greater(ai.StyleDecisionsAsked, 10, "the style was asked at the decision points");
            Assert.Greater(ai.Reader.AttacksSeen, 5, "and its reader watched Kage's attacks");
            Assert.AreEqual(0, ai.StyleRulesFired);
            Assert.AreEqual(-1, FirstDifference(plain, styled), "the same fight, frame for frame (first differing line shown)");
        }

        // ================================================================ the reader

        Duel Watch(ScriptedInput kageIn)
        {
            Register(Foe, () => new TestStyle());
            var d = Fight(Foe, kageIn, kageX: -3f, foeX: 3f);
            d.ai.passive = true;          // the foe only watches: Kage's blows cut air at 6 m
            return d;
        }

        [Test]
        public void The_mash_count_climbs_for_a_masher_and_falls_away_once_he_stops()
        {
            var mash = new ScriptedInput();
            for (int i = 0; i < 60; i++) mash.Add(2, buttons: "P").Add(3);
            var d = Watch(mash);
            Run(d, ActTwoReader.WindowFrames + 30);
            int mashing = d.ai.Reader.Mash;
            Assert.GreaterOrEqual(mashing, ActTwoReader.Mashing, $"a Kage mashing Punch started {mashing} attacks in 4 s");
            Assert.IsTrue(d.ai.Reader.IsMashing);
            Run(d, ActTwoReader.WindowFrames + 60);
            Assert.AreEqual(0, d.ai.Reader.Mash, "4 s after the last press the window is empty again");
        }

        [Test]
        public void The_mash_count_stays_low_for_mixed_play()
        {
            var d = Watch(MixedPlay());
            int highest = 0;
            for (int i = 0; i < 900; i++)
            {
                d.loop.StepHeadless();
                highest = Mathf.Max(highest, d.ai.Reader.Mash);
            }
            Assert.Greater(d.ai.Reader.AttacksSeen, 8, "Kage attacked throughout");
            Assert.LessOrEqual(highest, ActTwoReader.NormalPlay, $"mixed play never passed {ActTwoReader.NormalPlay} attacks in 4 s (highest {highest})");
            Assert.IsFalse(d.ai.Reader.IsMashing);
        }

        [Test]
        public void The_reader_remembers_which_moves_Kage_repeats()
        {
            var s = new ScriptedInput();
            for (int i = 0; i < 3; i++) s.Add(2, buttons: "P").Add(40);
            s.Add(2, dy: -1, buttons: "K").Add(60);
            var d = Watch(s);
            var jab = d.kage.moves.Select(Btn.P, 0, 0, false, d.kage);
            var lowKick = d.kage.moves.Select(Btn.K, 0, -1, false, d.kage);
            Run(d, 220);
            Assert.AreEqual(4, d.ai.Reader.AttacksSeen);
            Assert.AreEqual(3, d.ai.Reader.TimesSeen(jab.id), "three jabs seen");
            Assert.AreEqual(1, d.ai.Reader.TimesSeen(lowKick.id), "one low kick");
            Assert.AreEqual(3, d.ai.Reader.Repeats(jab.id, 3), "the three attacks before his latest were all the jab");
            Assert.AreEqual(0, d.ai.Reader.Repeats(lowKick.id, 3), "the low kick is new");
            CollectionAssert.AreEqual(new[] { jab.id, jab.id, jab.id, lowKick.id }, d.ai.Reader.Recent);
        }

        // ================================================================ the timed answer

        Duel Blow(BlowRead read, string kageButtons, out MoveDef blow)
        {
            Register(Foe, () => new TestStyle { read = (v, m) => read });
            var d = Fight(Foe, new ScriptedInput().Add(3).Add(2, buttons: kageButtons).Add(200), kageX: -0.45f, foeX: 0.45f);
            d.ai.attackRate = 0f;         // the foe throws nothing of its own
            d.ai.parryRate = 0f;          // and its own AI never tries a parry
            d.ai.level = 0f;              // with the slowest reactions the stage allows
            blow = d.kage.moves.Select(kageButtons == "S" ? Btn.S : Btn.K, 0, 0, false, d.kage);
            return d;
        }

        [TestCase("S")]
        [TestCase("K")]
        public void The_timed_guard_parries_a_blow_the_style_decided_to_parry(string button)
        {
            var d = Blow(BlowRead.Parry, button, out var blow);
            float hp = d.foe.health;
            Run(d, 90);
            Assert.IsTrue(d.events.Exists(e => e.Type == CombatEventType.Parried && e.Source == d.kage && e.Target == d.foe),
                $"the foe parried Kage's {blow.id}");
            Assert.AreEqual(1, d.foe.ParriesMade);
            Assert.AreEqual(hp, d.foe.health, "and took nothing");
        }

        [Test]
        public void Without_the_styles_read_the_same_blow_is_not_parried()
        {
            var d = Blow(BlowRead.Pass, "S", out var blow);
            Run(d, 90);
            Assert.IsFalse(d.events.Exists(e => e.Type == CombatEventType.Parried && e.Target == d.foe), $"nothing parried Kage's {blow.id}");
        }

        [Test]
        public void A_dodge_read_steps_back_out_of_the_blow()
        {
            var d = Blow(BlowRead.Dodge, "S", out var blow);
            float hp = d.foe.health;
            Run(d, 90);
            Assert.IsFalse(d.events.Exists(e => e.Type == CombatEventType.Hit && e.Target == d.foe), $"Kage's {blow.id} never landed");
            Assert.AreEqual(hp, d.foe.health);
            Assert.Greater(d.foe.Pos.x, 0.7f, "the foe stepped back");
        }
    }
}
