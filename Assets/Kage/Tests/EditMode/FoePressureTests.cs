using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// No sub-boss and no mini-boss of Act I stands about (the owner's report of 2026-12-24). The same fights as <see cref="FoePressureReport"/>, fewer of them, at the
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

        static IEnumerable<TestCaseData> Foes() => FoePressureReport.Cases().Select(c => new TestCaseData(c.id, c.level, c.phase, c.chapter).SetName($"{{m}}({c})"));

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

        /// <summary>
        /// The waves of Act I's roads with a mini-boss in them, over all of them together: he used to begin no attack at all, or one every eight seconds. One foe
        /// strikes at a time, so among four he can't do much better than one in four.
        /// </summary>
        [Test]
        public void OnTheRoad_EveryMiniBossGetsHisTurn()
        {
            var tallies = new Dictionary<string, FoePressureReport.Tally>();
            FoePressureReport.Tally Of(string id) => !FoePressureReport.Minis.Contains(id) ? null : tallies.TryGetValue(id, out var t) ? t : tallies[id] = new FoePressureReport.Tally();
            foreach (var wave in FoePressureReport.Waves(null))
                FoePressureReport.MeasureWave(wave, .5f, null, _ => new FoePressureReport.Still(), 2, 15, Of);
            foreach (var (id, t) in tallies) Debug.Log($"[Pressure] {id} on the road: {t}");
            foreach (var (id, t) in tallies)
            {
                Assert.GreaterOrEqual(t.AttacksAMinute, 7f, id + ", attacks a minute\n" + t);
                Assert.LessOrEqual(t.longest / 60f, Stands, id + " stands still\n" + t);
                Assert.LessOrEqual(t.GapP95, 10f, id + ", seconds without an attack\n" + t);
            }
        }

        static IEnumerable<TestCaseData> ActTwo() => FoePressureReport.ActTwoCases().Select(c => new TestCaseData(c.id, c.level, c.phase, c.chapter).SetName($"{{m}}({c})"));

        /// <summary>
        /// The owner, 2026-12-24: leave Act II alone. Its sub-bosses and its road foes fight the very same fight, blow for blow, with everything above switched on
        /// and off, and none of them has a close-range attack.
        /// <para>
        /// The owner, 2026-12-25 (SAN-214): Tsugumi, Sayo, Utsushi and Kasane get fights of their own, with two answers or more in each phase to a Kage who stands against
        /// them. For these four the newer order wins: they have close-range attacks (<see cref="AbilityDef.inside"/>), and these stay on in both fights compared here.
        /// Nothing else of Act I's pressure has come to them, and to everybody else of Act II the order of the 24th still applies in full.
        /// </para>
        /// </summary>
        [TestCaseSource(nameof(ActTwo))]
        public void ActTwo_IsLeftAsItWas(string id, float level, int phase, string chapter)
        {
            string Fight() => string.Join("\n", new (System.Func<int, IInputSource> kage, float apart)[] { (_ => new FoePressureReport.Still(), 1.5f), (_ => new FoePressureReport.Still(), 9f), (s => new BossSpamReport.Mixer(900 + s), 2.4f) }
                .Select(k => FoePressureReport.Measure(new FoePressureReport.Case(id, level, phase, chapter), k.kage, k.apart, 1, 12)).Select(t => t + " " + string.Join(",", t.used)));
            bool ownFight = FoePressureReport.ActTwo.Contains(id);
            float reach = Tuning.Get<AiTuning>().insideReach;
            string now = Fight();
            FoePressureReport.AsBefore();
            if (ownFight)
            {
                var ai = JsonUtility.FromJson<AiTuning>(JsonUtility.ToJson(Tuning.Get<AiTuning>()));
                ai.insideReach = reach;
                Tuning.Override(ai);
            }
            Assert.AreEqual(Fight(), now);
            if (!ownFight)
            {
                Assert.IsEmpty(CharacterCatalog.Get(id).abilities.Where(a => AbilityCatalog.Get(a)?.inside == true));
                return;
            }
            var close = BossCatalog.Get(CharacterCatalog.Get(id).bossId).phases[phase].abilities.Where(a => AbilityCatalog.Get(a) is { } d && (d.inside || d.pushAway)).ToList();
            Assert.IsTrue(close.Any(a => AbilityCatalog.Get(a).inside), "a close-range attack of this phase");
            Assert.GreaterOrEqual(close.Count, 2, "answers to a Kage who stands against him, his shove among them: " + string.Join(", ", close));
        }

        [Test]
        public void ActTwosRoads_AreLeftAsTheyWere()
        {
            string Fight() => string.Join("\n", FoePressureReport.Waves(ActTwoRoadStyles.Chapter).Select(wave =>
            {
                var t = new FoePressureReport.Tally();
                FoePressureReport.MeasureWave(wave, .57f, ActTwoRoadStyles.Chapter, s => new BossSpamReport.Mixer(900 + s), 1, 10, _ => t);
                return t + " " + string.Join(",", t.used);
            }));
            string now = Fight();
            FoePressureReport.AsBefore();
            Assert.AreEqual(Fight(), now);
        }

        [TearDown] public void TearDown() => Tuning.ClearOverrides();
    }
}
