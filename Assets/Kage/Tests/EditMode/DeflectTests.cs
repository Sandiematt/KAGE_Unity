using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// A sub-boss meets blows that are too fast to react to (AIInputSource.Deflect.cs; the owner, 2026-12-29: "the sub bosses are not even deflecting our attacks"): each single blow by itself,
    /// with a foe who stands free. Written without having been run: nobody ran tests on that day.
    /// </summary>
    public class DeflectTests
    {
        GameObject _root;
        SimulationMode2D _mode;
        FightLoop _loop;
        Fighter _kage, _foe;
        AIInputSource _ai;

        static readonly string[] SubBosses = { Kuroe.Id, Garan.Id, Hisame.Id, Shiden.Id, Tsugumi.Id, Sayo.Id, Utsushi.Id, Kasane.Id };
        /// <summary>They came later, with odds of their own: a boss may meet more than a sub-boss.</summary>
        static readonly string[] Later = { Gonryu.Id, Shizune.Id, Moro.Id, Nagi.Id, Soma.Id, Takashi.Id, CorruptedRem.Id };
        static readonly string[] ActTwo = { Tsugumi.Id, Sayo.Id, Utsushi.Id, Kasane.Id };

        [SetUp] public void SetUp() => _mode = Physics2D.simulationMode;

        [TearDown]
        public void TearDown()
        {
            if (_root != null) Object.DestroyImmediate(_root);
            GameFeel.ManualClock = null;
            Physics2D.simulationMode = _mode;
            Tuning.ClearOverrides();
        }

        void Fight(string id, int seed)
        {
            if (_root != null) Object.DestroyImmediate(_root);
            _root = new GameObject("Deflect");
            var b = new FightBuilder(_root.transform, seed, manualClock: true);
            b.AddGround();
            _ai = new AIInputSource { level = ActTwo.Contains(id) ? .8f : .7f, passive = true };
            _kage = b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, new ScriptedInput());
            _foe = b.Spawn(CharacterCatalog.Get(id), 1, _ai);
            b.Build().Begin();
            _loop = b.Loop;
            _kage.ResetForRound(-.5f, 1f); _kage.BeginFight();
            _foe.ResetForRound(.5f, -1f); _foe.BeginFight();
            _loop.StepHeadless();
            _ai.passive = false;
        }

        /// <summary>One set of odds for everybody, everything else as it is played.</summary>
        static void Odds(float parry, float dodge)
        {
            CharacterCatalog.Get(Tsugumi.Id);
            var t = JsonUtility.FromJson<BossTuning>(JsonUtility.ToJson(BossTuning.Current));
            t.deflectCap = 1f;
            foreach (var row in t.deflects) (row.parry, row.dodge) = (parry, dodge);
            Tuning.Override(t);
        }

        [Test]
        public void EverySubBossHasItsOdds_AndActTwoMeetsMore()
        {
            var t = BossTuning.Current;
            CollectionAssert.AreEquivalent(SubBosses.Concat(Later), t.deflects.Select(d => d.id));
            foreach (var d in t.deflects) Assert.That(d.parry + d.dodge, Is.InRange(.2f, d.id == Takashi.Id ? .68f : .6f), d.id + ": seen in every fight, and no wall");
            Assert.Greater(ActTwo.Min(id => t.DeflectOf(id).parry + t.DeflectOf(id).dodge), SubBosses.Except(ActTwo).Max(id => t.DeflectOf(id).parry + t.DeflectOf(id).dodge));
            foreach (string id in ActTwo) Assert.Greater(t.DeflectOf(id).dodge, 0f, id + " dodges too");
        }

        [TestCaseSource(nameof(SubBosses))]
        public void TheFirstCut_EightFrames_IsTurnedAside(string id)
        {
            Odds(1f, 0f);
            Fight(id, 11);
            int parried = 0, hit = 0;
            _foe.ctx.Events.Published += e =>
            {
                if (e.Target != _foe) return;
                if (e.Type == CombatEventType.Parried) parried++;
                if (e.Type == CombatEventType.Hit) hit++;
            };
            var cut = ((KatanaMoves)_kage.moves).iai;
            Assert.LessOrEqual(cut.hits[0].from, BossTuning.Current.reactionFloor, "faster than he may react");
            _kage.StartMove(cut);
            for (int i = 0; i < 40; i++) _loop.StepHeadless();
            Assert.AreEqual((1, 0), (parried, hit), id);
        }

        [Test]
        public void AMetBlow_LeavesHimUnready_AndTwoAreTheMost()
        {
            Odds(1f, 0f);
            Fight(Shiden.Id, 12);
            _kage.StartMove(((KatanaMoves)_kage.moves).iai);
            for (int i = 0; i < 40; i++) _loop.StepHeadless();         // he counts it once the hit-stop of the parry lets him go
            Assert.AreEqual(1, _ai.BlowsMet);
            Assert.Greater(BossTuning.Current.deflectRest, 60, "Kage has a whole string that is not met behind every one that is");
            Assert.LessOrEqual(BossTuning.Current.deflectRun, 2);
        }

        [Test]
        public void AThrow_IsNeverMet()
        {
            Odds(1f, 0f);
            Fight(Sayo.Id, 13);
            _kage.StartMove(_kage.moves.throwGrab);
            for (int i = 0; i < 12; i++) _loop.StepHeadless();
            Assert.AreEqual(0, _ai.BlowsRolled);
        }

        [Test]
        public void MiniBossesAndBosses_KeepTheirOwnWays()
        {
            Odds(1f, 0f);
            foreach (string id in new[] { OrderIronclad.Id, HollowShade.Id, Raikon.Id, Akari.Id })
            {
                Fight(id, 14);
                Assert.AreEqual((0f, 0f), _ai.MeetingChance(_foe, ((KatanaMoves)_kage.moves).iai, false), id);
            }
        }
    }
}
