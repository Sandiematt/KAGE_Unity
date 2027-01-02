using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// The answer to one button pressed over and over (<see cref="CharacterDef.oneButtonGuard"/>, SAN-195): a foe who has it meets the next string with
    /// his guard up. A Kage who mixes his blows gets the very same fight with it or without it. Since 2026-12-24 every boss and sub-boss has it, and one string
    /// over and over is read like one button (BossAntiSpamTests), so the Kage who mixes is no longer the one who repeats PPKS.
    /// </summary>
    public class OneButtonGuardTests
    {
        static readonly string[] Who = { Garan.Id, Hisame.Id, OrderIronclad.Id };

        /// <summary>Walks up to his foe and goes round these buttons for good.</summary>
        sealed class Presser : IInputSource
        {
            readonly string _buttons;
            int _n, _wait;
            public Presser(string buttons) => _buttons = buttons;
            public void Sample() { }
            public FrameInput Poll(Fighter self)
            {
                var o = new FrameInput();
                float dx = self.opponent.Pos.x - self.Pos.x;
                if (_wait > 0) { _wait--; return o; }
                if (Mathf.Abs(dx) > 1.15f) { o.dx = (int)Mathf.Sign(dx); return o; }
                char b = _buttons[_n++ % _buttons.Length];
                o.p = b == 'P'; o.k = b == 'K'; o.s = b == 'S';
                _wait = _n % 4 == 0 ? 12 : 9;
                return o;
            }
        }

        static (List<string> story, int guarded, bool read) Fight(string id, string buttons, float guard, int seed, IInputSource player = null)
        {
            var root = new GameObject("One button");
            var mode = Physics2D.simulationMode;
            try
            {
                var b = new FightBuilder(root.transform, seed, manualClock: true);
                b.AddGround();
                var def = CharacterCatalog.Get(id);
                def.oneButtonGuard = guard;
                var ai = new AIInputSource { level = .7f };
                var kage = b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, player ?? new Presser(buttons));
                var foe = b.Spawn(def, 1, ai);
                var ctx = b.Build();
                ctx.Begin();
                kage.ResetForRound(-1f, 1f); kage.BeginFight();
                foe.ResetForRound(1f, -1f); foe.BeginFight();
                var story = new List<string>();
                int guarded = 0;
                ctx.Events.Published += e =>
                {
                    story.Add($"{e.Frame} {e.Type} {e.SourceId} {e.MoveId} {e.Damage}");
                    if (e.Target == foe && e.Type is CombatEventType.Blocked or CombatEventType.Countered) guarded++;
                };
                bool read = false;
                for (int i = 0; i < 60 * 20; i++)
                {
                    b.Loop.StepHeadless();
                    kage.health = kage.maxHealth;
                    foe.health = foe.maxHealth;
                    read |= ai.ReadsSpam;
                }
                return (story, guarded, read);
            }
            finally
            {
                Object.DestroyImmediate(root);
                GameFeel.ManualClock = null;
                Physics2D.simulationMode = mode;
            }
        }

        [Test]
        public void OnlyTheseAskForIt()
        {
            CollectionAssert.AreEquivalent(BossSpamReport.Bosses.Append(OrderIronclad.Id).Concat(ActThreeSubBossLadder.Ladder.Select(t => t.id))
                .Concat(new[] { Takashi.Id, CorruptedRem.Id, HollowEchoes.RaikonId, HollowEchoes.AkariId, HollowEchoes.TakashiId }).Concat(CharacterCatalog.Ids.Where(id => CharacterCatalog.Get(id).mindsItsReach)), CharacterCatalog.Ids.Where(id => CharacterCatalog.Get(id).oneButtonGuard > 0f));
        }

        [TearDown] public void TearDown() => Tuning.ClearOverrides();

        /// <summary>Of the guard alone. Since 2026-12-29 a sub-boss also turns single blows aside without having read anything (DeflectTests), which would hide what is compared here.</summary>
        [TestCaseSource(nameof(Who))]
        public void TheSwordButtonAlone_IsReadAndGuarded(string id)
        {
            BossTuningTests.WithoutDeflects();
            float guard = CharacterCatalog.Get(id).oneButtonGuard;
            int with = 0, without = 0;
            for (int seed = 0; seed < 4; seed++)
            {
                var on = Fight(id, "S", guard, 40 + seed);
                var off = Fight(id, "S", 0f, 40 + seed);
                Assert.IsTrue(on.read, "seed " + seed);
                Assert.IsFalse(off.read, "nothing is counted without it");
                with += on.guarded;
                without += off.guarded;
            }
            Debug.Log($"[One button] {id}: guards {with} blows in 80 s, {without} without it");
            Assert.Greater(with, without * 1.5f);
        }

        [TestCaseSource(nameof(Who))]
        public void AKageWhoMixes_IsNeverRead_AndTheFightIsTheSameWithoutIt(string id)
        {
            foreach (int seed in new[] { 51, 52, 53 })
            {
                var on = Fight(id, "", CharacterCatalog.Get(id).oneButtonGuard, seed, new BossSpamReport.Mixer(seed));
                var off = Fight(id, "", 0f, seed, new BossSpamReport.Mixer(seed));
                Assert.IsFalse(on.read, $"seed {seed}\n" + string.Join("\n", on.story.Where(e => e.Contains("MoveStarted kage"))));
                CollectionAssert.AreEqual(off.story, on.story);
            }
        }
    }
}
