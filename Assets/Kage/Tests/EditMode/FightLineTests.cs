using System.Collections.Generic;
using System.Linq;
using Kage.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// Fight lines (SAN-140, SAN-133 user stories 23-30): the story script's lines per foe (rules: script integrity), and the boss fight
    /// session saying them (<see cref="FightLines"/>) in a headless Raikon fight on the fight builder and a manual clock: the start line on the
    /// first frame, a signature move's line when it starts and not again inside its gap, the phase 2 line at the phase change, and a fight
    /// that runs exactly as it would with nobody speaking.
    /// </summary>
    public class FightLineTests
    {
        static string Start => Main.FightLinesOf("raikon").Single(l => l.trigger == FightLineTrigger.Start).text;
        static string ThunderSwing => Main.FightLinesOf("raikon").Single(l => l.ability == RaikonAscendant.RaijinArcId).text;
        static string StormBreak => Main.FightLinesOf("raikon").Single(l => l.ability == RaikonAscendant.TsubaPressId).text;
        static string Redline => Main.FightLinesOf("raikon").Single(l => l.move == RaikonAscendant.IronGuardSlash.id).text;
        static string Phase2 => Main.FightLinesOf("raikon").Single(l => l.trigger == FightLineTrigger.Phase && l.phase == 1).text;

        static StoryScript Main
        {
            get { StoryScripts.Reload(); return StoryScripts.Main; }
        }

        // ================================================================ rules: the script

        [Test]
        public void Raikons_fight_lines_cover_start_signature_moves_and_all_phase_transitions()
        {
            var lines = Main.FightLinesOf("raikon");
            Assert.GreaterOrEqual(lines.Count, 8);
            Assert.IsTrue(lines.Any(l => l.trigger == FightLineTrigger.Start));
            Assert.IsTrue(lines.Any(l => l.ability == RaikonAscendant.RaijinArcId));
            Assert.IsTrue(lines.Any(l => l.ability == RaikonAscendant.TsubaPressId));
            Assert.IsTrue(lines.Any(l => l.move == RaikonAscendant.IronGuardSlash.id));
            Assert.IsTrue(lines.Any(l => l.trigger == FightLineTrigger.Phase && l.phase == 1), "phase 2 line");
            Assert.IsTrue(lines.Any(l => l.trigger == FightLineTrigger.Phase && l.phase == 2), "phase 3 line");
            Assert.IsTrue(lines.Any(l => l.trigger == FightLineTrigger.Phase && l.phase == 3), "phase 4 overload line");
            foreach (var l in lines) Assert.IsNull(l.voice, "the voice clip's place is kept, empty until voice exists");
        }

        [Test]
        public void Every_fight_line_trigger_names_a_real_ability_move_or_phase_of_its_foe()
        {
            var p = Main.FightLineProblems(FightLines.FoeOf);
            Assert.IsEmpty(p, string.Join("\n", p));
            Assert.IsNotEmpty(Main.fightLines, "the script has fight lines");
        }

        [Test]
        public void A_trigger_its_foe_cannot_fire_is_reported()
        {
            var s = StoryScript.Parse(@"{ ""fightLines"": [
                { ""speaker"": ""raikon"", ""trigger"": ""ability"", ""ability"": ""thunderClap"", ""text"": ""a"" },
                { ""speaker"": ""raikon"", ""trigger"": ""ability"", ""ability"": ""thunderSwing"", ""text"": ""b"" },
                { ""speaker"": ""raikon"", ""trigger"": ""move"", ""move"": ""raikon.noSuchMove"", ""text"": ""c"" },
                { ""speaker"": ""raikon"", ""trigger"": ""phase"", ""phase"": 9, ""text"": ""d"" },
                { ""speaker"": ""rem"", ""trigger"": ""start"", ""text"": ""e"" },
                { ""speaker"": ""kuroe"", ""trigger"": ""phase"", ""phase"": 1, ""text"": ""f"" }
            ] }");
            var p = s.FightLineProblems(FightLines.FoeOf);
            string all = string.Join("\n", p);
            Assert.IsTrue(p.Any(l => l.Contains("no ability 'thunderClap'")), all);
            Assert.IsTrue(p.Any(l => l.Contains("never said") && l.Contains("thunderSwing")), "a slot no phase enables: " + all);
            Assert.IsTrue(p.Any(l => l.Contains("no move 'raikon.noSuchMove'")), all);
            Assert.IsTrue(p.Any(l => l.Contains("no phase 9")), all);
            Assert.IsTrue(p.Any(l => l.Contains("'rem' is no foe")), all);
            Assert.AreEqual(5, p.Count, "Kuroe's second phase is real: " + all);
        }

        [Test]
        public void A_fight_line_keeps_a_place_for_its_voice_clip()
        {
            var s = StoryScript.Parse(@"{ ""fightLines"": [ { ""speaker"": ""raikon"", ""trigger"": ""start"", ""text"": ""x"", ""voice"": ""vo_raikon_start"" } ] }");
            Assert.AreEqual("vo_raikon_start", s.fightLines[0].voice);
        }

        // ================================================================ headless: the boss fight session

        sealed class StandStill : IInputSource
        {
            public void Sample() { }
            public FrameInput Poll(Fighter self) => default;
        }

        /// <summary>Presses an ability slot until the fighter starts a move; otherwise stands still.</summary>
        sealed class Press : IInputSource
        {
            public int slot;
            public void Sample() { }
            public FrameInput Poll(Fighter self)
            {
                var o = default(FrameInput);
                if (slot > 0) o.ability = slot;
                return o;
            }
        }

        GameObject _root;
        SimulationMode2D _simMode;
        float _timeScale;

        [SetUp]
        public void SetUp() { _simMode = Physics2D.simulationMode; _timeScale = Time.timeScale; CharacterCatalog.Get(Raikon.Id); }

        [TearDown]
        public void TearDown()
        {
            if (_root != null) Object.DestroyImmediate(_root);
            _root = null;
            GameFeel.ManualClock = null;
            Physics2D.simulationMode = _simMode;
            Time.timeScale = _timeScale;
        }

        sealed class Rig
        {
            public FightLoop loop;
            public FightContext ctx;
            public Fighter kage, raikon;
            public Press raikonIn;
            public FightLines lines;
            public CombatEventLog log;
            public IEnumerable<CombatEvent> Said => log.All.Where(e => e.Type == CombatEventType.FightLineSaid);
        }

        /// <summary>Kage and Raikon facing each other; the fight lines (when <paramref name="speak"/>) listen before the fight begins.</summary>
        Rig Fight(bool speak = true, string name = "FightLines")
        {
            if (_root != null) Object.DestroyImmediate(_root);
            _root = new GameObject(name);
            var b = new FightBuilder(_root.transform, 4242, manualClock: true);
            b.AddGround();
            var r = new Rig { raikonIn = new Press() };
            r.kage = b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, new StandStill());
            r.raikon = b.Spawn(CharacterCatalog.Get(Raikon.Id), 1, r.raikonIn);
            r.ctx = b.Build();
            r.loop = b.Loop;
            r.log = new CombatEventLog(r.ctx.Events);
            if (speak) r.lines = new FightLines(r.ctx, r.raikon, Main);
            r.ctx.Begin();
            r.kage.ResetForRound(-3f, 1f); r.kage.BeginFight();
            r.raikon.ResetForRound(3f, -1f); r.raikon.BeginFight();
            r.loop.StepHeadless();
            return r;
        }

        static int Slot(Fighter f, string abilityId) => f.AbilityIds.ToList().IndexOf(abilityId) + 1;

        static void Step(Rig r, int frames = 1)
        {
            for (int i = 0; i < frames; i++) { r.loop.StepHeadless(); r.kage.health = r.kage.maxHealth; }
        }

        /// <summary>Holds the ability's slot until Raikon starts a move (capped), then lets go. True when a move started.</summary>
        static bool UseAbility(Rig r, string abilityId)
        {
            int slot = Slot(r.raikon, abilityId);
            Assert.Greater(slot, 0, abilityId);
            int before = r.log.All.Count;
            r.raikonIn.slot = slot;
            for (int i = 0; i < 400 && r.log.All.Skip(before).All(e => e.Type != CombatEventType.MoveStarted || e.Source != r.raikon); i++) Step(r);
            r.raikonIn.slot = 0;
            return r.log.All.Skip(before).Any(e => e.Type == CombatEventType.MoveStarted && e.Source == r.raikon);
        }

        /// <summary>Raikon down to just under his phase 2 threshold; the phase opens and its entry move plays out.</summary>
        static void OpenPhase2(Rig r)
        {
            r.raikon.health = r.raikon.maxHealth * (RaikonAscendant.Phase2At - 0.01f);
            Step(r);
            Assert.AreEqual(1, r.raikon.Phases.Index);
            for (int i = 0; i < 60 && r.raikon.move != RaikonAscendant.StormKindling; i++) Step(r);
            Assert.AreEqual(RaikonAscendant.StormKindling, r.raikon.move, "the phase opens with its entry move");
            for (int i = 0; i < 300 && r.raikon.Busy; i++) Step(r);
            Step(r, 2);
        }

        [Test]
        public void The_fight_start_line_is_said_on_the_first_frame()
        {
            var r = Fight();
            var said = r.Said.ToArray();
            Assert.AreEqual(1, said.Length, "only the start line so far");
            Assert.AreEqual(Start, said[0].Name);
            Assert.AreEqual("raikon", said[0].SourceId, "the speaker");
            Assert.AreSame(r.raikon, said[0].Source, "the fighter it shows over");
            Assert.AreEqual(0, said[0].Frame, "the fight's first frame");
            Assert.IsNull(said[0].MoveId, "no voice clip yet");
            Step(r, 120);
            Assert.AreEqual(1, r.Said.Count(), "the start line is said once");
        }

        [Test]
        public void The_phase_2_line_is_said_at_the_phase_change()
        {
            var r = Fight();
            Step(r, 30);
            Assert.AreEqual(1, r.Said.Count(), "the first phase has no line of its own");
            r.raikon.health = r.raikon.maxHealth * (RaikonAscendant.Phase2At - 0.01f);
            Step(r);
            var phase = r.log.All.Last(e => e.Type == CombatEventType.BossPhaseChanged);
            Assert.AreEqual(1, phase.Index);
            var line = r.Said.Last();
            Assert.AreEqual(Phase2, line.Name);
            Assert.AreEqual(phase.Frame, line.Frame, "said as the phase opens");
        }

        [Test]
        public void A_signature_move_says_its_line_when_it_starts_and_the_repeat_gap_holds()
        {
            var r = Fight();
            OpenPhase2(r);
            double gap = Main.FightLinesOf("raikon").Single(l => l.ability == RaikonAscendant.RaijinArcId).minGap;

            Assert.IsTrue(UseAbility(r, RaikonAscendant.RaijinArcId));
            var started = r.log.All.Last(e => e.Type == CombatEventType.MoveStarted && e.Source == r.raikon);
            var said = r.Said.Last();
            Assert.AreEqual(ThunderSwing, said.Name, "Raijin Arc is the screenplay's Thunder Swing");
            Assert.AreEqual(started.Frame, said.Frame, "said as the move starts");
            int firstAt = said.Frame;

            // again as soon as it is off cooldown, inside the gap: no line
            for (int i = 0; i < 2000 && !r.raikon.AbilityReady(Slot(r.raikon, RaikonAscendant.RaijinArcId)); i++) Step(r);
            for (int i = 0; i < 300 && r.raikon.Busy; i++) Step(r);
            Assert.Less(r.ctx.Clock.Frame - firstAt, gap * 60, "the second use comes inside the gap");
            Assert.IsTrue(UseAbility(r, RaikonAscendant.RaijinArcId));
            Assert.AreEqual(1, r.Said.Count(e => e.Name == ThunderSwing), "not said again inside its gap");

            // once the gap has passed, the next use says it again
            while (r.ctx.Clock.Frame - firstAt < gap * 60 + 1) Step(r);
            for (int i = 0; i < 2000 && (r.raikon.Busy || !r.raikon.AbilityReady(Slot(r.raikon, RaikonAscendant.RaijinArcId))); i++) Step(r);
            Assert.IsTrue(UseAbility(r, RaikonAscendant.RaijinArcId));
            Assert.AreEqual(2, r.Said.Count(e => e.Name == ThunderSwing), "said again after its gap");
        }

        [Test]
        public void An_ability_line_is_said_for_the_version_of_the_move_his_phase_plays()
        {
            var r = Fight();
            OpenPhase2(r);
            Assert.IsTrue(UseAbility(r, RaikonAscendant.TsubaPressId));
            Assert.AreEqual(RaikonAscendant.TsubaPressStorm, r.raikon.move, "phase 2 plays the storm version");
            Assert.AreEqual(StormBreak, r.Said.Last().Name, "Tsuba Press is the screenplay's Storm Break");
        }

        [Test]
        public void A_named_move_says_its_line_when_it_starts()
        {
            var r = Fight();
            Step(r, 10);
            r.raikon.StartMove(RaikonAscendant.IronGuardSlash);      // the Iron Guard Counter's answer: the screenplay's Redline Counter
            var started = r.log.All.Last(e => e.Type == CombatEventType.MoveStarted);
            Assert.AreEqual(Redline, r.Said.Last().Name);
            Assert.AreEqual(started.Frame, r.Said.Last().Frame);
        }

        [Test]
        public void A_sub_boss_says_her_lines_through_the_same_session()
        {
            // Kuroe (SAN-142): only data was added for her; the start, her Censure's answer and her phase 2
            if (_root != null) Object.DestroyImmediate(_root);
            _root = new GameObject("KuroeLines");
            var b = new FightBuilder(_root.transform, 4242, manualClock: true);
            b.AddGround();
            var kage = b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, new StandStill());
            var kuroe = b.Spawn(CharacterCatalog.Get(Kuroe.Id), 1, new StandStill());
            var ctx = b.Build();
            var log = new CombatEventLog(ctx.Events);
            using var lines = new FightLines(ctx, kuroe, Main);
            ctx.Begin();
            kage.ResetForRound(-2f, 1f); kage.BeginFight();
            kuroe.ResetForRound(2f, -1f); kuroe.BeginFight();
            b.Loop.StepHeadless();
            string[] Said() => log.All.Where(e => e.Type == CombatEventType.FightLineSaid).Select(e => e.Name).ToArray();
            var kuroeLines = Main.FightLinesOf("kuroe");
            CollectionAssert.AreEqual(new[] { kuroeLines.Single(l => l.trigger == FightLineTrigger.Start).text }, Said());

            kuroe.StartMove(AbilityCatalog.Get(KuroeAbilities.CensureId).move.counterAnswer);
            Assert.AreEqual(kuroeLines.Single(l => l.trigger == FightLineTrigger.Move).text, Said().Last(), "her Censure strikes back");
            for (int i = 0; i < 200 && kuroe.Busy; i++) { b.Loop.StepHeadless(); kage.health = kage.maxHealth; }

            kuroe.health = kuroe.maxHealth * (BossCatalog.Get(kuroe.Character.bossId).phases[1].at - 0.01f);
            b.Loop.StepHeadless();
            Assert.AreEqual(1, kuroe.Phases.Index);
            Assert.AreEqual(kuroeLines.Single(l => l.trigger == FightLineTrigger.Phase && l.phase == 1).text, Said().Last());
            Assert.IsTrue(log.All.Where(e => e.Type == CombatEventType.FightLineSaid).All(e => e.SourceId == "kuroe" && e.Source == kuroe));
            log.Dispose();
        }

        [Test]
        public void Fight_lines_change_neither_the_fight_clock_nor_hitstop_nor_the_world_time_scale()
        {
            // the same fight twice, with and without the lines: frame for frame the clock, hitstop, the world's scale, Unity's time scale and
            // every other event are the same
            var quiet = Record(speak: false);
            var spoken = Record(speak: true);
            Assert.Greater(spoken.said, 2, "lines were said in the spoken fight");
            Assert.AreEqual(0, quiet.said);
            CollectionAssert.AreEqual(quiet.frames, spoken.frames);
            CollectionAssert.AreEqual(quiet.events, spoken.events);
        }

        (List<string> frames, List<string> events, int said) Record(bool speak)
        {
            var r = Fight(speak, speak ? "Spoken" : "Quiet");
            var frames = new List<string>();
            void Note() => frames.Add($"{r.ctx.Clock.Frame} hs={r.ctx.Clock.InHitstop} world={r.ctx.Clock.WorldScale:0.###} runs={r.ctx.Clock.WorldRuns} ts={Time.timeScale:0.###} gf={GameFeel.InHitstop} raikon={r.raikon.Pos.x:0.###},{r.raikon.health:0.#}");
            Note();
            r.raikon.health = r.raikon.maxHealth * (RaikonAscendant.Phase2At - 0.01f);
            for (int i = 0; i < 160; i++) { Step(r); Note(); }
            r.raikonIn.slot = Slot(r.raikon, RaikonAscendant.RaijinArcId);
            for (int i = 0; i < 120; i++) { Step(r); Note(); }
            r.raikonIn.slot = 0;
            var events = r.log.All.Where(e => e.Type != CombatEventType.FightLineSaid).Select(e => e.ToLine()).ToList();
            int said = r.log.Count(CombatEventType.FightLineSaid);
            r.lines?.Dispose();
            r.log.Dispose();
            return (frames, events, said);
        }
    }
}
