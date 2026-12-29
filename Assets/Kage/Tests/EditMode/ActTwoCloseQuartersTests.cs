using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// What Act II's four sub-bosses do chest to chest since the owner's order of 2026-12-29 ("add more close-range combat mechanics to the sub-bosses, all ACT 1 and 2"): four
    /// attacks or more for each in every phase, by the rules of <see cref="CloseQuartersTests"/>; every one of them comes up; no hole of more than two seconds is left against a Kage who
    /// fights; and the second phase is the wilder one.
    /// </summary>
    public class ActTwoCloseQuartersTests
    {
        static readonly string[] SubBosses = FoePressureReport.ActTwo;
        /// <summary>Older ones with a last blow that is not heavy.</summary>
        static readonly string[] Lighter = { SayoAbilities.Pocket, SayoAbilities.GripStrike };

        GameObject _root;
        SimulationMode2D _mode;
        FightLoop _loop;
        Fighter _kage, _boss;

        [SetUp] public void SetUp() => _mode = Physics2D.simulationMode;

        [TearDown]
        public void TearDown()
        {
            if (_root != null) Object.DestroyImmediate(_root);
            GameFeel.ManualClock = null;
            Physics2D.simulationMode = _mode;
        }

        /// <summary>A fight in one phase, the move that opens it over.</summary>
        void Fight(string id, IInputSource kage, IInputSource boss, float apart, int phase = 0, int seed = 77)
        {
            if (_root != null) Object.DestroyImmediate(_root);
            _root = new GameObject("Act II close quarters");
            var b = new FightBuilder(_root.transform, seed, manualClock: true);
            b.AddGround();
            _kage = b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, kage);
            _boss = b.Spawn(CharacterCatalog.Get(id), 1, boss);
            b.Build().Begin();
            _loop = b.Loop;
            _kage.ResetForRound(-apart / 2f, 1f); _kage.BeginFight();
            _boss.ResetForRound(apart / 2f, -1f); _boss.BeginFight();
            _boss.Phases.JumpTo(phase);
            _loop.StepHeadless();
        }

        static IEnumerable<string> Kit(string id, int phase) =>
            BossCatalog.Get(CharacterCatalog.Get(id).bossId).phases[phase].abilities.Where(a => AbilityCatalog.Get(a)?.inside == true);

        static IEnumerable<MoveDef> MovesOf(string ability) => ability == UtsushiAbilities.Taken ? UtsushiInside.TakenHands : new[] { AbilityCatalog.Get(ability).move };

        [Test]
        public void EachPhase_HasFourOrMore_ThatCanBeReadAndStopped([ValueSource(nameof(SubBosses))] string id, [Values(0, 1)] int phase)
        {
            var kit = Kit(id, phase).ToList();
            Assert.GreaterOrEqual(kit.Count, 4, string.Join(", ", kit));
            float speed = BossCatalog.Get(CharacterCatalog.Get(id).bossId).phases[phase].moveRateMul;
            int need = BossTuning.Current.modes.First(m => m.id == "normal").reactionFloor;
            var levels = new HashSet<HitLevel>();
            foreach (string ability in kit)
            {
                Assert.LessOrEqual(AbilityCatalog.Get(ability).range.y, Tuning.Get<AiTuning>().insideReach, ability);
                foreach (var move in MovesOf(ability))
                {
                    Assert.AreEqual(-1, move.invulnFrom, move.id + ": it can be stopped by a blow");
                    int before = 0;
                    for (int i = 0; i < move.hits.Count; i++)
                    {
                        var w = move.hits[i];
                        string who = $"{move.id}, the blow on {w.from}";
                        Assert.GreaterOrEqual(w.from - before, i == 0 ? CloseQuarters.Windup : CloseQuarters.Beat, who);
                        Assert.GreaterOrEqual((w.from - before) / speed, need, who + ": time to see it");
                        Assert.IsFalse(w.unguardable || w.level == HitLevel.Unblockable, who + " can be guarded and parried");
                        Assert.IsFalse(w.knockdown || w.launch, who + " leaves him on his feet");
                        if (!Lighter.Contains(move.id)) Assert.AreEqual(i == move.hits.Count - 1, w.heavy, who + ": only the last is heavy");
                        levels.Add(w.level);
                        before = w.from;
                    }
                    Assert.GreaterOrEqual(move.total - Fighter.LastActiveFrame(move), CloseQuarters.Open, move.id + ": how long a miss leaves him open");
                    foreach (var cue in move.cues) Assert.IsTrue(EffectCues.IsRegistered(cue.cue), move.id + ": " + cue.cue);
                    Assert.IsNotEmpty(move.cues, move.id);
                    var clip = SpriteRoster.Get(id).ForMove(move.id);
                    Assert.IsNotNull(clip, move.id + " has no drawing");
                    if (!Lighter.Contains(move.id)) Assert.AreEqual(move.hits.Count, clip.strikes.Length, move.id + ": as many drawn strikes as blows");
                }
            }
            Assert.IsTrue(levels.Contains(HitLevel.Low) && levels.Contains(HitLevel.High) && levels.Contains(HitLevel.Mid), "high, middle and low: " + string.Join(", ", levels));
        }

        static IEnumerable<TestCaseData> Moves()
        {
            foreach (string id in SubBosses)
                for (int phase = 0; phase < 2; phase++)
                    foreach (string a in Kit(id, phase))
                        for (int i = 0; i < MovesOf(a).Count(); i++) yield return new TestCaseData(id, a, i, phase).SetName($"{{m}}({MovesOf(a).ElementAt(i).id})");
        }

        /// <summary>Every blow reaches a Kage who stands there, from as near as they can stand to the furthest it is begun from; and the right guard stops every one.</summary>
        [TestCaseSource(nameof(Moves))]
        public void EveryBlow_Lands_AndTheRightGuardStopsIt(string id, string ability, int which, int phase)
        {
            var move = MovesOf(ability).ElementAt(which);
            var report = new List<string>();
            foreach (float apart in new[] { .8f, 1f, CloseQuarters.Far })
                foreach (bool guards in new[] { false, true })
                {
                    var player = new Guard();
                    Fight(id, player, new ScriptedInput(), apart, phase);
                    for (int i = 0; i < 400 && _boss.Busy; i++) _loop.StepHeadless();        // the move his phase opens with
                    _kage.ResetForRound(-apart / 2f, 1f); _kage.BeginFight();
                    _boss.Warp(new Vector2(apart / 2f, _boss.Pos.y), _kage.Pos.x);
                    player.boss = guards ? _boss : null;
                    int landed = 0, stopped = 0;
                    _boss.ctx.Events.Published += e =>
                    {
                        if (e.Source != _boss || e.Target != _kage || e.MoveId != move.id) return;
                        if (e.Type == CombatEventType.Hit) landed++;
                        if (e.Type is CombatEventType.Blocked or CombatEventType.Parried) stopped++;
                    };
                    _boss.StartMove(move);
                    for (int i = 0; i < move.total * 2 && _boss.move == move; i++) { _loop.StepHeadless(); _kage.health = _kage.maxHealth; }
                    string where = $"{move.id} from {apart:0.0} m, {(guards ? "guarded" : "open")}";
                    report.Add($"{where}: {landed} land, {stopped} stopped, apart after {Mathf.Abs(_kage.Pos.x - _boss.Pos.x):0.00}");
                    if (guards) { Assert.AreEqual(0, landed, where + " gets past the right guard\n" + string.Join("\n", report)); Assert.Greater(stopped, 0, where); }
                    else Assert.AreEqual(move.hits.Count, landed, where + ": blows that land\n" + string.Join("\n", report));
                }
            Debug.Log("[Inside, Act II]\n" + string.Join("\n", report));
        }

        /// <summary>Holds the guard the coming blow asks for: low against a Low, standing against the rest. Never the parry: it is up from the start.</summary>
        sealed class Guard : IInputSource
        {
            public Fighter boss;
            public void Sample() { }
            public FrameInput Poll(Fighter self)
            {
                if (boss == null) return default;
                var next = boss.IsAttacking ? boss.move.hits.FirstOrDefault(w => w.to >= boss.moveFrame) : null;
                return new FrameInput { guard = true, dy = next?.level == HitLevel.Low ? -1 : 0 };
            }
        }

        static FoePressureReport.Tally Against(string id, int phase) =>
            FoePressureReport.Measure(new FoePressureReport.Case(id, .8f, phase), s => new BossSpamReport.Mixer(900 + s), 2.4f, 6, 20);

        /// <summary>
        /// Against a Kage who fights: before this the longest holes were 3.8 s (Kasane), 3.0 (Tsugumi), 2.8 (Utsushi) and 2.7 (Sayo). What is left over two seconds is his own work, a string
        /// that throws them and leaves them lying there, and it may last 3.2 s. Of their own time there is less than a second in any of them.
        /// </summary>
        [Test]
        public void NoHoleIsLeft_AgainstAKageWhoFights([ValueSource(nameof(SubBosses))] string id, [Values(0, 1)] int phase)
        {
            var t = Against(id, phase);
            Debug.Log($"[Act II pressure] {id}, phase {phase + 1}: {t}");
            Assert.LessOrEqual(t.GapP95, 2f, "seconds without an attack, 95% of the time\n" + t);
            string holes = string.Join("\n", t.holes);
            Assert.LessOrEqual(t.gap / 60f, 3.2f, "the longest of them\n" + t + "\n" + holes);
            foreach (string hole in t.holes) Assert.Less(FoePressureReport.Free(hole), 60, "frames in which they were free to strike and did not: " + hole);
        }

        [Test]
        public void TheSecondPhase_IsTheWilderOne([ValueSource(nameof(SubBosses))] string id)
        {
            var first = Against(id, 0);
            var second = Against(id, 1);
            // its strings are longer and heavier: a tenth more damage at the least, with about as many blows
            Assert.Greater(second.dealt / second.frames, 1.1f * first.dealt / first.frames, "damage a frame\n" + first + "\n" + second);
            Assert.Greater(second.blows / (float)second.frames, .85f * first.blows / first.frames, "blows a frame\n" + first + "\n" + second);
        }

        /// <summary>Kage stands against them and fights: each of the strings has its turn.</summary>
        [Test]
        public void EachOfThem_ComesUp([ValueSource(nameof(SubBosses))] string id, [Values(0, 1)] int phase)
        {
            var used = new HashSet<string>();
            for (int seed = 0; seed < 8; seed++)
            {
                Fight(id, new BossSpamReport.Mixer(400 + seed), new AIInputSource { level = .8f, difficulty = "normal" }, .95f, phase, 77 + seed);
                float hold = phase == 0 ? _boss.maxHealth : _boss.maxHealth * _boss.Phases.Current.at;
                for (int i = 0; i < 60 * 25; i++)
                {
                    _loop.StepHeadless();
                    _kage.health = _kage.maxHealth; _boss.health = hold;
                    if (_boss.InAttackMove) used.Add(_boss.move.id);
                }
            }
            CollectionAssert.IsEmpty(Kit(id, phase).Where(a => !MovesOf(a).Any(m => used.Contains(m.id))), "never came up; seen: " + string.Join(", ", used));
        }
    }
}
