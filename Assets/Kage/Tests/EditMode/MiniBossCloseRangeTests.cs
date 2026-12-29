using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// The close-range strings of the eight mini-bosses (CloseString.cs; the owner, 2026-12-29), held to the rules <see cref="CloseQuartersTests"/> holds the sub-bosses to:
    /// a windup that can be read, a guard that stops every blow, an opening at the end, and blows that land from as near as Kage can stand.
    /// </summary>
    public class MiniBossCloseRangeTests
    {
        GameObject _root;
        SimulationMode2D _mode;
        FightLoop _loop;
        Fighter _kage, _foe;

        [SetUp] public void SetUp() => _mode = Physics2D.simulationMode;

        [TearDown]
        public void TearDown()
        {
            if (_root != null) Object.DestroyImmediate(_root);
            GameFeel.ManualClock = null;
            Physics2D.simulationMode = _mode;
        }

        void Fight(string id, IInputSource kage, IInputSource foe, float apart, int seed = 77)
        {
            if (_root != null) Object.DestroyImmediate(_root);
            _root = new GameObject("Mini-boss, chest to chest");
            var b = new FightBuilder(_root.transform, seed, manualClock: true);
            b.AddGround();
            _kage = b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, kage);
            _foe = b.Spawn(CharacterCatalog.Get(id), 1, foe);
            b.Build().Begin();
            _loop = b.Loop;
            _kage.ResetForRound(-apart / 2f, 1f); _kage.BeginFight();
            _foe.ResetForRound(apart / 2f, -1f); _foe.BeginFight();
            _loop.StepHeadless();
        }

        static IEnumerable<AbilityDef> Kit(Fighter foe) => foe.AbilityIds.Select(AbilityCatalog.Get).Where(a => a != null && a.inside);

        [TestCaseSource(typeof(FoePressureReport), nameof(FoePressureReport.Minis))]
        public void EveryMiniBoss_HasStringsForChestToChest_ThatCanBeReadAndStopped(string id)
        {
            Fight(id, new ScriptedInput(), new ScriptedInput(), 3f);
            var kit = Kit(_foe).ToList();
            Assert.GreaterOrEqual(kit.Count, 2, id);
            Assert.IsTrue(_foe.AbilityIds.Any(a => AbilityCatalog.Get(a).pushAway), id + " has a way out when he is held down");
            int floor = BossTuning.Current.modes.First(m => m.id == "normal").reactionFloor;
            foreach (var a in kit)
            {
                var move = _foe.AbilityMove(a.id);
                Assert.IsNotNull(move, a.id + ": his set doesn't have it");
                Assert.That(move.hits.Count, Is.InRange(2, 4), move.id);
                Assert.LessOrEqual(a.range.y, Tuning.Get<AiTuning>().insideReach, move.id);
                int before = 0, live = -1;
                foreach (var w in move.hits)
                {
                    Assert.GreaterOrEqual(w.from - before, live < 0 ? CloseQuarters.Windup : CloseQuarters.Beat, $"{move.id}: frames before the blow on {w.from}");
                    Assert.GreaterOrEqual((w.from - before) / _foe.PlaybackRate, floor, $"{move.id}: time to see the blow on {w.from}");
                    Assert.IsFalse(w.unguardable || w.level == HitLevel.Unblockable || w.knockdown || w.launch, move.id + " can be guarded and floors nobody");
                    if (w != move.hits[^1])
                    {
                        Assert.IsFalse(w.heavy, move.id + ": only the last blow is heavy");
                        Assert.Less(w.to + w.stun, move.hits[move.hits.IndexOf(w) + 1].from, move.id + ": he has his guard back before the next blow");
                    }
                    before = w.from;
                    live = w.to;
                }
                Assert.GreaterOrEqual(move.total - live, CloseQuarters.Open, move.id + ": how long a miss leaves him open");
                for (int k = 1; k < move.keys.Count; k++) Assert.Greater(move.keys[k].frame, move.keys[k - 1].frame, move.id + ": its poses are in order");
                Assert.IsTrue(move.fx.Any(f => f.kind == FxKind.Glint && f.from > move.hits[^2].to && f.from < move.hits[^1].from), move.id + ": the last blow glints");
            }
            Assert.Greater(kit.SelectMany(a => _foe.AbilityMove(a.id).hits).Select(w => w.level).Distinct().Count(), 1, id + " mixes the height of his blows");
        }

        static IEnumerable<TestCaseData> Strings() => FoePressureReport.Minis.SelectMany(id =>
            CharacterCatalog.Get(id).abilities.Where(a => AbilityCatalog.Get(a)?.inside == true).Select(a => new TestCaseData(id, a).SetName($"{{m}}({a})")));

        [TestCaseSource(nameof(Strings))]
        public void EveryBlow_Lands_AndTheRightGuardStopsIt(string id, string ability)
        {
            var report = new List<string>();
            foreach (float apart in new[] { .8f, 1f, CloseQuarters.Far })
                foreach (bool guards in new[] { false, true })
                {
                    var player = new Guard();
                    Fight(id, player, new ScriptedInput(), apart);
                    var move = _foe.AbilityMove(ability);
                    player.foe = guards ? _foe : null;
                    int landed = 0, stopped = 0;
                    _foe.ctx.Events.Published += e =>
                    {
                        if (e.Source != _foe || e.Target != _kage) return;
                        if (e.Type == CombatEventType.Hit) landed++;
                        if (e.Type is CombatEventType.Blocked or CombatEventType.Parried) stopped++;
                    };
                    _foe.StartMove(move);
                    for (int i = 0; i < move.total * 2 && _foe.move == move; i++) { _loop.StepHeadless(); _kage.health = _kage.maxHealth; }
                    report.Add($"{ability} from {apart:0.0} m, {(guards ? "guarded" : "open")}: lands {landed}, stopped {stopped}, apart after {Mathf.Abs(_kage.Pos.x - _foe.Pos.x):0.00}");
                    if (guards) { Assert.AreEqual(0, landed, string.Join("\n", report)); Assert.Greater(stopped, 0, string.Join("\n", report)); }
                    else Assert.AreEqual(move.hits.Count, landed, string.Join("\n", report));
                }
            Debug.Log("[Inside]\n" + string.Join("\n", report));
        }

        /// <summary>Holds the guard the coming blow asks for.</summary>
        sealed class Guard : IInputSource
        {
            public Fighter foe;
            public void Sample() { }
            public FrameInput Poll(Fighter self)
            {
                if (foe == null) return default;
                var next = foe.IsAttacking ? foe.move.hits.FirstOrDefault(w => w.to >= foe.moveFrame) : null;
                return new FrameInput { guard = true, dy = next?.level == HitLevel.Low ? -1 : 0 };
            }
        }

        [TestCaseSource(typeof(FoePressureReport), nameof(FoePressureReport.Minis))]
        public void AgainstAKageAtHisChest_HeUsesEachOfThem(string id)
        {
            string chapter = id is HollowMimic.Id or HollowWard.Id ? ActTwoRoadStyles.Chapter : null;
            var used = new HashSet<string>();
            for (int seed = 0; seed < 6; seed++)
            {
                Fight(id, new FoePressureReport.Still(), new AIInputSource { level = .57f, difficulty = "normal", chapter = chapter }, .95f, 77 + seed);
                for (int i = 0; i < 60 * 20; i++)
                {
                    _loop.StepHeadless();
                    _kage.health = _kage.maxHealth;
                    _foe.health = _foe.maxHealth;
                    if (_foe.InAttackMove) used.Add(_foe.move.id);
                }
            }
            foreach (var a in Kit(_foe)) CollectionAssert.Contains(used, _foe.AbilityMove(a.id).id);
        }
    }
}
