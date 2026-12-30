using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// No sub-boss and no mini-boss of either act stands about (the owner's reports of 2026-12-24 and 2026-12-29). The same fights as <see cref="FoePressureReport"/>, fewer of them, at the
    /// stages' own levels and with fixed seeds: nobody stands still for longer than <see cref="Stands"/> within reach of a Kage who does nothing, each of them
    /// strikes often enough, and none takes long to come from the other end of the stage. On the road every mini-boss gets his turn.
    /// </summary>
    public class FoePressureTests
    {
        /// <summary>Seconds, the longest stretch without a step, a blow or anything else.</summary>
        const float Stands = 1.2f;
        /// <summary>Attacks begun in a minute against a Kage who stands there and is on the floor for much of it. A heavy foe's are fewer and worse.</summary>
        const float Attacks = 28f;
        /// <summary>Seconds from the bell to the first blow, from nine metres off.</summary>
        const float Arrives = 4.5f;

        static IEnumerable<TestCaseData> Foes() => FoePressureReport.Cases().Concat(FoePressureReport.ActTwoCases()).Select(c => new TestCaseData(c.id, c.level, c.phase, c.chapter).SetName($"{{m}}({c})"));

        [TestCaseSource(nameof(Foes))]
        public void HePressesAKageWhoStandsThere(string id, float level, int phase, string chapter)
        {
            var t = FoePressureReport.Measure(new FoePressureReport.Case(id, level, phase, chapter), _ => new FoePressureReport.Still(), 1.5f, 2, 12);
            Debug.Log($"[Pressure] {id} phase {phase + 1}, near: {t}");
            Assert.LessOrEqual(t.longest / 60f, Stands, "stands still\n" + t);
            Assert.GreaterOrEqual(t.AttacksAMinute, Attacks, "attacks a minute\n" + t);
            Assert.LessOrEqual(t.StillShare, .3f, "stands still for most of the fight\n" + t);
        }

        [TestCaseSource(nameof(Foes))]
        public void HeComesFromTheOtherEndOfTheStage(string id, float level, int phase, string chapter)
        {
            var t = FoePressureReport.Measure(new FoePressureReport.Case(id, level, phase, chapter), _ => new FoePressureReport.Still(), 9f, 2, 7, firstSeed: 20);
            Debug.Log($"[Pressure] {id} phase {phase + 1}, far: {t}");
            Assert.LessOrEqual(t.firsts.Max() / 60f, Arrives, "the first blow\n" + t);
            Assert.LessOrEqual(t.longest / 60f, Stands, "stands still\n" + t);
        }

        /// <summary>Seconds, the longest a foe alone with a Kage who strikes, guards and steps away lets pass without a blow of his own.</summary>
        const float Answers = 4.5f;

        /// <summary>
        /// A Kage who keeps striking doesn't keep him quiet either (the owner, 2026-12-29). Before that day the holes were up to 6.2 seconds long: reeling began his
        /// patience again, and all he had against a string was his guard.
        /// </summary>
        [TestCaseSource(nameof(Foes))]
        public void HeAnswersAKageWhoFights(string id, float level, int phase, string chapter)
        {
            var t = FoePressureReport.Measure(new FoePressureReport.Case(id, level, phase, chapter), s => new BossSpamReport.Mixer(900 + s), 2.4f, 2, 15);
            Debug.Log($"[Pressure] {id} phase {phase + 1}, against a Kage who fights: {t}");
            Assert.LessOrEqual(t.gap / 60f, Answers, "seconds without a blow\n" + t);
        }

        /// <summary>
        /// The waves of an act's roads with a mini-boss in them, over all of them together: he used to begin no attack at all, or one every eight seconds, and in Act II
        /// a Ward let fifteen seconds pass. One foe strikes at a time, so among four he can't do much better than one in four. And never more than the engagement
        /// manager allows strike at once.
        /// </summary>
        [TestCase(null, .5f, false)]
        [TestCase(null, .5f, true)]
        [TestCase(ActTwoRoadStyles.Chapter, .57f, false)]
        [TestCase(ActTwoRoadStyles.Chapter, .57f, true)]
        public void OnTheRoad_EveryMiniBossGetsHisTurn(string chapter, float level, bool fights)
        {
            var tallies = new Dictionary<string, FoePressureReport.Tally>();
            FoePressureReport.Tally Of(string id) => !FoePressureReport.Minis.Contains(id) ? null : tallies.TryGetValue(id, out var t) ? t : tallies[id] = new FoePressureReport.Tally();
            int most = Tuning.Get<EngagementTuning>().maxAttackers, together = 0;
            foreach (var wave in FoePressureReport.Waves(chapter))
                FoePressureReport.MeasureWave(wave, level, chapter, s => fights ? new BossSpamReport.Mixer(900 + s) : new FoePressureReport.Still(), 2, 15, Of, each: foes => together = Mathf.Max(together, foes.Count(f => f.InAttackMove)));
            foreach (var (id, t) in tallies) Debug.Log($"[Pressure] {id} on the road: {t}");
            Assert.LessOrEqual(together, most, "foes in an attack at once");
            foreach (var (id, t) in tallies)
            {
                Assert.GreaterOrEqual(t.AttacksAMinute, 9f, id + ", attacks a minute\n" + t);
                // against a Kage who swings at him the Shieldbearer stands behind his shield a while longer
                Assert.LessOrEqual(t.longest / 60f, fights ? Stands + .8f : Stands, id + " stands still\n" + t);
                // Up to four mini-bosses come at a time on Act II's roads and one of them may strike: a round of turns is five seconds and more, and who is knocked down in his own
                // waits for the next. The longest wait of sixteen fights is an outlier there; it was the whole fight, fifteen seconds, for all five of them.
                bool crowded = chapter != null;
                Assert.LessOrEqual(t.GapP95, crowded || fights ? 6.5f : 5f, id + ", seconds without an attack\n" + t);
                // and against a Kage who swings back, one who reels as his turn comes waits for the next one too
                Assert.LessOrEqual(t.gap / 60f, crowded ? 14f : fights ? 11f : 8f, id + ", the longest without an attack\n" + t + "\n" + string.Join("\n", t.holes));
            }
        }

        /// <summary>
        /// The owner's order of 2026-12-24, to leave Act II alone, held here until 2026-12-29: its fights were the same blow for blow with the pressure switched off. His
        /// newer order is for both acts, so Act II is among the <see cref="Foes"/> above and held to the limits of Act I. Young Rem's friendly bout stays as it was.
        /// </summary>
        [Test]
        public void ActTwoPressesOn_AndAFriendlyBoutDoesNot()
        {
            static bool Presses(string id, string chapter = null)
            {
                var ai = new AIInputSource { level = .6f, chapter = chapter };
                ai.Configure(CharacterCatalog.Get(id));
                return ai.PressesOn;
            }
            foreach (var c in FoePressureReport.ActTwoCases()) Assert.IsTrue(Presses(c.id, c.chapter), c.ToString());
            foreach (string id in new[] { YoungRem.Id, Raikon.Id, Akari.Id, HollowTutorial.Id }) Assert.IsFalse(Presses(id), id);
        }

        [TearDown] public void TearDown() => Tuning.ClearOverrides();
    }
}
