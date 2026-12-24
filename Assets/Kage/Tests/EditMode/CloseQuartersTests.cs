using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// The close-range attacks of Act I's four sub-bosses (<see cref="CloseQuarters"/>; the owner's request, 2026-12-24): two or more for each in every phase, one of
    /// them a string, every blow with a windup that can be read and a guard that stops it, an opening after the last one, and an AI that fights with them
    /// when Kage stands against him.
    /// </summary>
    public class CloseQuartersTests
    {
        internal static readonly string[] SubBosses = FoePressureReport.ActOne;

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

        void Fight(string id, IInputSource kage, IInputSource boss, float apart, int phase = 0, int seed = 77)
        {
            if (_root != null) Object.DestroyImmediate(_root);
            _root = new GameObject("Close quarters");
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

        static IEnumerable<AbilityDef> Kit(Fighter boss) => boss.AbilityIds.Where(boss.AbilityEnabled).Select(AbilityCatalog.Get).Where(a => a != null && a.inside);

        [TestCaseSource(nameof(SubBosses))]
        public void EverySubBoss_HasAKitForChestToChest_ThatCanBeReadAndStopped(string id)
        {
            Fight(id, new ScriptedInput(), new ScriptedInput(), 3f);
            for (int phase = 0; phase < _boss.Phases.Count; phase++)
            {
                _boss.Phases.JumpTo(phase);
                var kit = Kit(_boss).ToList();
                Assert.GreaterOrEqual(kit.Count, 2, $"{id}, phase {phase + 1}");
                Assert.IsTrue(kit.Any(a => _boss.AbilityMove(a.id).hits.Count is >= 2 and <= 4), $"{id}, phase {phase + 1}: a string of two to four blows");
                float speed = _boss.PlaybackRate;
                foreach (var a in kit)
                {
                    var move = _boss.AbilityMove(a.id);
                    string who = $"{move.id} in phase {phase + 1}";
                    Assert.IsFalse(a.pushAway, who + " is an attack, not a shove");
                    Assert.LessOrEqual(a.range.x, 0f, who + " works at touching distance");
                    Assert.LessOrEqual(a.range.y, Tuning.Get<AiTuning>().insideReach, who);
                    Assert.AreEqual(-1, move.invulnFrom, who + ": he can be hit out of it");
                    int need = BossTuning.Current.modes.First(m => m.id == "normal").reactionFloor, last = -1, before = 0;
                    foreach (var w in move.hits)
                    {
                        float shown = (w.from - before) / speed;        // from the start, then from one blow to the next: the time to press the guard again
                        Assert.GreaterOrEqual(w.from - before, last < 0 ? CloseQuarters.Windup : CloseQuarters.Beat, $"{who}: frames before the blow on {w.from}");
                        before = w.from;
                        Assert.GreaterOrEqual(shown, need, $"{who}: time to see the blow on {w.from}");
                        Assert.IsFalse(w.unguardable || w.level == HitLevel.Unblockable, who + " can be guarded and parried");
                        Assert.IsFalse(w.knockdown || w.launch, who + " leaves him on his feet");
                        last = w.to;
                    }
                    Assert.GreaterOrEqual(move.total - last, CloseQuarters.Open, who + ": how long a miss leaves him open");
                }
            }
        }

        static IEnumerable<TestCaseData> Moves()
        {
            foreach (string id in SubBosses)
            {
                var b = BossCatalog.Get(CharacterCatalog.Get(id).bossId);
                for (int phase = 0; phase < b.phases.Count; phase++)
                    foreach (string a in b.phases[phase].abilities.Where(a => AbilityCatalog.Get(a)?.inside == true))
                        if (phase == 0 || !b.phases[0].abilities.Contains(a)) yield return new TestCaseData(id, a, phase).SetName($"{{m}}({a})");
            }
        }

        /// <summary>Every blow of it reaches a Kage who stands there, from as near as they can stand to the furthest it is begun from; and the right guard stops every one.</summary>
        [TestCaseSource(nameof(Moves))]
        public void EveryBlow_Lands_AndTheRightGuardStopsIt(string id, string ability, int phase)
        {
            var report = new List<string>();
            foreach (float apart in new[] { .8f, 1f, CloseQuarters.Far })
                foreach (bool guards in new[] { false, true })
                {
                    var player = new Guard();
                    Fight(id, player, new ScriptedInput(), apart, phase);
                    var move = _boss.AbilityMove(ability);
                    player.boss = guards ? _boss : null;
                    var landed = new List<int>();
                    int stopped = 0;
                    _boss.ctx.Events.Published += e =>
                    {
                        if (e.Source != _boss || e.Target != _kage) return;
                        if (e.Type == CombatEventType.Hit) landed.Add(_boss.moveFrame);
                        if (e.Type is CombatEventType.Blocked or CombatEventType.Parried) stopped++;
                    };
                    _boss.StartMove(move);
                    for (int i = 0; i < move.total * 2 && _boss.move == move; i++) { _loop.StepHeadless(); _kage.health = _kage.maxHealth; }
                    string where = $"{ability} from {apart:0.0} m";
                    report.Add($"{where}, {(guards ? "guarded" : "open")}: lands on {string.Join(" ", landed)}, stopped {stopped}, apart after {Mathf.Abs(_kage.Pos.x - _boss.Pos.x):0.00}");
                    if (guards) { Assert.IsEmpty(landed, where + " gets past the right guard\n" + string.Join("\n", report)); Assert.Greater(stopped, 0, where); }
                    else Assert.AreEqual(move.hits.Count, landed.Count, where + ": blows that land\n" + string.Join("\n", report));
                }
            Debug.Log("[Inside]\n" + string.Join("\n", report));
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

        /// <summary>
        /// Kage stands against him and does nothing. What a sub-boss begins inside reach is one of these often enough to be his way of fighting there, and each of them
        /// comes up.
        /// </summary>
        [TestCaseSource(nameof(SubBosses))]
        public void InsideHisReach_TheyAreWhatHeFightsWith(string id)
        {
            for (int phase = 0; phase < 2; phase++)
            {
                int inside = 0, all = 0;
                Dictionary<string, int> used = new(), others = new();
                for (int seed = 0; seed < 8; seed++)
                {
                    Fight(id, new FoePressureReport.Still(), new AIInputSource { level = .7f, difficulty = "normal" }, .95f, phase, 77 + seed);
                    var kit = Kit(_boss).ToDictionary(a => _boss.AbilityMove(a.id).id);
                    float hold = phase == 0 ? _boss.maxHealth : _boss.maxHealth * _boss.Phases.Current.at;
                    MoveDef was = null;
                    for (int i = 0; i < 60 * 20; i++)
                    {
                        float apart = Mathf.Abs(_kage.Pos.x - _boss.Pos.x);
                        bool feet = _kage.Grounded && !_kage.IsDown && !(_kage.IsAttacking && (_kage.move == _kage.moves.getUp || _kage.move == _kage.moves.getUpFront));
                        _loop.StepHeadless();
                        _kage.health = _kage.maxHealth; _boss.health = hold;
                        var move = _boss.InAttackMove ? _boss.move : null;
                        if (move != null && move != was && apart <= CloseQuarters.Far && feet)
                        {
                            all++;
                            if (kit.ContainsKey(move.id)) { inside++; used[move.id] = used.GetValueOrDefault(move.id) + 1; }
                            else others[move.id] = others.GetValueOrDefault(move.id) + 1;
                        }
                        was = move;
                    }
                }
                string report = $"{id}, phase {phase + 1}: {inside} of {all} attacks begun inside {CloseQuarters.Far} m, {string.Join(", ", used.Select(u => u.Key + " " + u.Value))}; besides them {string.Join(", ", others.Select(u => u.Key + " " + u.Value))}";
                Debug.Log("[Inside] " + report);
                // Kuroe's first phase keeps Kage at the length of her brush (SubBossMoveSetTests): there they only have to come up
                if (id == global::Kage.Kuroe.Id && phase == 0) { Assert.Greater(inside, 0, report); continue; }
                Assert.GreaterOrEqual(inside, all * .2f, report);
                Assert.AreEqual(Kit(_boss).Count(), used.Count, report + ": each of them comes up");
            }
        }
    }
}
