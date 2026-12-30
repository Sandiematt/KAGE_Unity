using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// The owner's request of 2026-12-24: a boss who is spammed defends himself and makes room. Every boss reads one button and one string pressed over and
    /// over, his answer climbs from a guard to a parry to a shove (<see cref="AIInputSource.SpamStage"/>), and each has a close-range counter of his own that
    /// throws a crowding Kage back (<see cref="PushAway"/>), slow enough to see and to answer. A Kage who mixes his blows is not read at all.
    /// </summary>
    public class BossAntiSpamTests
    {
        static readonly string[] Bosses = BossSpamReport.Bosses;

        GameObject _root;
        SimulationMode2D _mode;
        FightLoop _loop;
        Fighter _kage, _boss;
        AIInputSource _ai;

        [SetUp]
        public void SetUp() => _mode = Physics2D.simulationMode;

        [TearDown]
        public void TearDown()
        {
            if (_root != null) Object.DestroyImmediate(_root);
            GameFeel.ManualClock = null;
            Physics2D.simulationMode = _mode;
        }

        void Fight(string id, IInputSource player, float apart = 2f, int seed = 31, float level = .7f)
        {
            if (_root != null) Object.DestroyImmediate(_root);
            _root = new GameObject("Anti-spam");
            var b = new FightBuilder(_root.transform, seed, manualClock: true);
            b.AddGround();
            _kage = b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, player);
            _boss = b.Spawn(CharacterCatalog.Get(id), 1, _ai = new AIInputSource { level = level });
            b.Build().Begin();
            _loop = b.Loop;
            _kage.ResetForRound(-apart / 2f, 1f); _kage.BeginFight();
            _boss.ResetForRound(apart / 2f, -1f); _boss.BeginFight();
        }

        static IEnumerable<AbilityDef> Shoves(Fighter boss) =>
            boss.AbilityIds.Where(boss.AbilityEnabled).Select(AbilityCatalog.Get).Where(a => a != null && a.pushAway);

        [TestCaseSource(nameof(Bosses))]
        public void EveryBoss_ReadsRepetition_AndHasAShoveInEveryPhase(string id)
        {
            Assert.Greater(CharacterCatalog.Get(id).oneButtonGuard, 0f, id + " doesn't notice a spammer");
            Fight(id, new ScriptedInput());
            for (int phase = 0; phase < _boss.Phases.Count; phase++)
            {
                _boss.Phases.JumpTo(phase);
                if (id == Akari.Id && phase == 2) continue;         // the demon wants him close
                // Weave Snap makes room by going under a hand too quick for the palm, and throws nobody: the palm is the shove of her first phase
                var shoves = Shoves(_boss).Where(a => a.id != AkariFight.WeaveSnapId).ToList();
                Assert.IsNotEmpty(shoves, $"{id}, phase {phase + 1}");
                foreach (var shove in shoves)
                {
                    var move = _boss.AbilityMove(shove.id);
                    var last = move.hits[^1];
                    string who = $"{id} {move.id} in phase {phase + 1}";
                    Assert.GreaterOrEqual(last.kb.x, 6f, who + " throws him well back");
                    Assert.IsFalse(last.unguardable, who + " can be guarded or parried");
                    if (id == Akari.Id) Assert.AreEqual(HitLevel.Unblockable, last.level, who + " is red, and stepped out of");
                    else if (move != RaikonAscendant.StaticPalm) Assert.AreEqual(HitLevel.Mid, last.level, who + " is stopped by either guard");
                    float speed = _boss.PlaybackRate;
                    Assert.GreaterOrEqual(last.from / speed, 10f, who + ": the windup, in frames of the fight");
                    Assert.GreaterOrEqual((move.total - last.to) / speed, 16f, who + ": how long a miss leaves him open");
                    Assert.GreaterOrEqual(Mathf.Max(shove.cooldownFrames * _boss.AbilityCooldownMul, Tuning.Get<AiTuning>().shoveRest), 180f, who);
                    Assert.LessOrEqual(shove.range.x, .1f, who + " works at touching distance");
                }
            }
        }

        /// <summary>A shove that lands, from as near as he can stand, leaves Kage out of close range. A guarded one gives ground too.</summary>
        [TestCaseSource(nameof(Bosses))]
        public void AShove_GivesHimHisDistanceBack(string id)
        {
            foreach (bool guards in new[] { false, true })
            {
                var player = new ScriptedInput();
                if (guards) player.Add(200, buttons: "G");
                Fight(id, player, .95f);
                _ai.passive = true;
                _loop.StepHeadless();
                float before = Mathf.Abs(_kage.Pos.x - _boss.Pos.x);
                var move = _boss.AbilityMove(Shoves(_boss).First().id);
                _boss.StartMove(move);
                bool met = false;
                float far = 0f;
                for (int i = 0; i < move.total + 30; i++)
                {
                    _loop.StepHeadless();
                    met |= _boss.MoveConnected;
                    far = Mathf.Max(far, Mathf.Abs(_kage.Pos.x - _boss.Pos.x));
                }
                Assert.IsTrue(met, $"{id}'s {move.id} misses a Kage {before:0.00} m away");
                Assert.Greater(far, guards ? 1.6f : 2.3f, $"{id}'s {move.id}, {(guards ? "guarded" : "clean")}, from {before:0.00} m");
            }
        }

        [Test]
        public void OneButton_OneString_AndEverythingElse_AreToldApart()
        {
            foreach (var (keys, spam) in new[] { ("S", true), ("P", true), ("PPKS", true), ("PS", true), ("KKS", true) })
            {
                Fight(Garan.Id, new BossSpamReport.Spammer(keys));
                int read = 0, stage = 0;
                for (int i = 0; i < 60 * 40; i++)
                {
                    _loop.StepHeadless();
                    _kage.health = _kage.maxHealth; _boss.health = _boss.maxHealth;
                    if (_ai.ReadsSpam) read++;
                    stage = Mathf.Max(stage, _ai.SpamStage);
                }
                Assert.AreEqual(spam, read > 0, keys);
                Assert.GreaterOrEqual(stage, 2, keys + ": the answer climbs while he goes on");
            }
        }

        /// <summary>The Kage of <see cref="BossSpamReport.Mixer"/> fights each boss exactly as if the boss could not read anybody.</summary>
        [TestCaseSource(nameof(Bosses))]
        public void AKageWhoMixesHisBlows_IsNeverRead(string id)
        {
            foreach (int seed in new[] { 1, 2, 3 })
            {
                Fight(id, new BossSpamReport.Mixer(900 + seed), seed: 60 + seed);
                for (int i = 0; i < 60 * 20; i++)
                {
                    _loop.StepHeadless();
                    _kage.health = _kage.maxHealth; _boss.health = _boss.maxHealth;
                    Assert.IsFalse(_ai.ReadsSpam, $"seed {seed}, frame {i}");
                }
            }
        }

        /// <summary>
        /// What the reading is worth, on the same fights with and without it: a spammer lands fewer blows, more of them are stopped, and the boss reels for
        /// less of the fight. Sixteen fights of each kind, because one shove or one parry sends a single fight another way.
        /// </summary>
        [TestCaseSource(nameof(Bosses))]
        public void Spam_IsStopped(string id)
        {
            float landed = 0f, landedOff = 0f, stopped = 0f, stoppedOff = 0f, stunned = 0f, stunnedOff = 0f;
            foreach (string keys in new[] { "S", "PPKS" })
            {
                BossSpamReport.Tally With(bool reads) => BossSpamReport.Measure(id, _ => new BossSpamReport.Spammer(keys), 16, 14, change: reads ? null : d => d.oneButtonGuard = 0f);
                var on = With(true);
                var off = With(false);
                Debug.Log($"[Spam] {id} {keys}\n  read     {on}\n  not read {off}");
                landed += on.landed; landedOff += off.landed;
                stopped += Answers(on); stoppedOff += Answers(off);
                stunned += on.stunned; stunnedOff += off.stunned;
            }
            Assert.Less(landed, landedOff, id + ": fewer blows land");
            Assert.Greater(stopped, stoppedOff, id + ": he stops, or slips, more of them");
            Assert.Less(stunned, stunnedOff, id + ": he reels for less of the fight");

            // Akari's answer is to be under his blow, over him, or to shove him off
            int Answers(BossSpamReport.Tally t) => t.stopped + t.parried + t.countered + (id != Akari.Id ? 0 : t.used.Where(u =>
                u.Key is AkariFight.WeaveSnapId or AkariFight.RingRepulseId or AkariFight.BackflipVolleyId or AkariFight.SkyStepVaultId or AkariFight.DemonUpperId or "backflip").Sum(u => u.Value));
        }

        /// <summary>
        /// The two who still lost as much life to a spammer as ever, though he landed less (2026-12-24): their long blows were begun in front of a swinging Kage,
        /// who cut into them for a critical. Now they pick their moment (<see cref="FoeStyle.PicksItsMoment"/>), and what is held here is the life lost, over
        /// enough fights that the difference is several times its error. A boss who can't be hit is no answer either, so there is a floor.
        /// </summary>
        [TestCase(Utsushi.Id, "S", .65f, 40, 20, 0)]
        [TestCase(Utsushi.Id, "PPKS", .8f, 40, 20, 0)]
        [TestCase(Utsushi.Id, "S", .65f, 40, 20, 1)]
        [TestCase(Akari.Id, "S", .7f, 40, 20, 0)]
        [TestCase(Akari.Id, "S", .8f, 16, 60, 0)]       // after twenty seconds she takes a risk for what he has not seen (AkariStyle.SigPick)
        public void Spam_CostsHimLessLife(string id, string keys, float most, int fights, int seconds, int phase)
        {
            BossSpamReport.Tally With(bool reads) => BossSpamReport.Measure(id, _ => new BossSpamReport.Spammer(keys), fights, seconds, phase, .8f, reads ? null : d => d.oneButtonGuard = 0f);
            var on = With(true);
            var off = With(false);
            var (dealt, error) = on.Dealt();
            var (dealtOff, errorOff) = off.Dealt();
            string report = $"{id} {keys}, phase {phase + 1}, {seconds} s: {dealt:0} ± {error:0} a minute read, {dealtOff:0} ± {errorOff:0} not read";
            Debug.Log($"[Spam] {report}\n  read     {on}\n  not read {off}");
            Assert.Less(dealt, dealtOff * most, report);
            Assert.Greater(dealtOff - dealt, 3f * Mathf.Sqrt(error * error + errorOff * errorOff), report + ": more than chance");
            Assert.Greater(on.landed * 3600f / on.frames, 5f, report + ": he can still be hit");
        }

        /// <summary>
        /// In the Crimson Orbit she keeps a spammer off with her rings whether she has read him or not (an armoured kick, a reversal, a flip away): a tenth of her life a minute at the most.
        /// </summary>
        [Test]
        public void InTheCrimsonOrbit_ASpammerGetsNextToNothing()
        {
            var tally = BossSpamReport.Measure(Akari.Id, _ => new BossSpamReport.Spammer("S"), 40, 20, 1, .8f);
            var (dealt, error) = tally.Dealt();
            Debug.Log($"[Spam] akari S, phase 2: {dealt:0} ± {error:0} a minute of {tally.health:0}");
            Assert.Less(dealt, tally.health * .1f);
        }

        /// <summary>
        /// Akari's string spammer never had much from her: she slips most of it. He gets no more than a Kage who mixes his blows, and a tenth of her life a minute
        /// at the most.
        /// </summary>
        [Test]
        public void AStringSpammer_GetsNoMoreFromAkari_ThanAKageWhoMixesHisBlows()
        {
            BossSpamReport.Tally With(System.Func<int, IInputSource> player) => BossSpamReport.Measure(Akari.Id, player, 40, 20, level: .8f);
            var spammer = With(_ => new BossSpamReport.Spammer("PPKS"));
            var (spam, error) = spammer.Dealt();
            var (mixed, errorMixed) = With(s => new BossSpamReport.Mixer(900 + s)).Dealt();
            string report = $"PPKS {spam:0} ± {error:0} a minute, mixed {mixed:0} ± {errorMixed:0}";
            Debug.Log("[Spam] akari " + report);
            Assert.LessOrEqual(spam, mixed + 2f * Mathf.Sqrt(error * error + errorMixed * errorMixed), report);
            Assert.Less(spam, spammer.health * .1f, report);
        }

        /// <summary>He is not shoved about: one at a time, with a rest between two, and never while he reels, lies or gets up.</summary>
        [TestCaseSource(nameof(Bosses))]
        public void Shoves_KeepTheirDistanceInTime_AndSpareAKageWhoIsDown(string id)
        {
            Fight(id, new BossSpamReport.Spammer("S"));
            int last = -9999, count = 0;
            MoveDef was = null;
            for (int i = 0; i < 60 * 40; i++)
            {
                var before = _kage.state;
                _loop.StepHeadless();
                _kage.health = _kage.maxHealth; _boss.health = _boss.maxHealth;
                var move = _boss.IsAttacking ? _boss.move : null;
                if (move != was && move != null && Shoves(_boss).Any(a => _boss.AbilityMove(a.id) == move && a.reactive))
                {
                    Assert.GreaterOrEqual(i - last, Tuning.Get<AiTuning>().shoveRest, $"{id}: two shoves in a row, frame {i}");
                    Assert.IsFalse(before is FState.Hitstun or FState.Launched or FState.Down, $"{id}, frame {i}: Kage was {before}");
                    last = i;
                    count++;
                }
                was = move;
            }
            Debug.Log($"[Shoves] {id}: {count} in 40 s of one button");
        }
    }
}
