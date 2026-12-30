using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// The bosses' adaptive scores (BossScore.cs, MusicDirector.cs, BossMusic.cs): each score fits its boss (a section for every phase, ultimates that
    /// are real moves of his or hers, phase-entry moves left to the phase), the section the stage calls for at each point of a fight, the dwell that
    /// keeps the music from flickering, the beat and bar grid, the equal-power fades and the ducks. Audio-free: no clip is played.
    /// </summary>
    public class BossMusicTests
    {
        static BossDef BossOf(string id) => id == Raikon.Id ? RaikonAscendant.Boss() : Akari.Boss();

        static IEnumerable<string> MoveIdsOf(BossDef boss)
        {
            var seen = new HashSet<string>();
            foreach (var p in boss.phases)
            {
                if (p.enterMove != null && seen.Add(p.enterMove.id)) yield return p.enterMove.id;
                for (var m = p.lastStand; m != null && seen.Add(m.id); m = m.then) yield return m.id;       // and what it goes on into
                if (p.abilities == null) continue;
                foreach (var a in p.abilities)
                {
                    var def = AbilityCatalog.Get(a);
                    string id = def?.move?.id ?? def?.moveId ?? a;
                    if (seen.Add(id)) yield return id;
                }
            }
        }

        [TestCase("raikon")]
        [TestCase("akari")]
        public void TheScoreHasASectionForEveryPhase(string id)
        {
            var score = BossScores.For(id);
            Assert.IsNotNull(score, id + " has no score");
            var boss = BossOf(id);
            Assert.AreEqual(boss.phases.Count, score.phaseSections.Length, "one section per phase");
            Assert.AreEqual(MusicSection.Combat, score.PhaseSection(0), "the first phase states the motif");
            // Raikon's last phase is his peak. Akari keeps hers for the Requiem inside the last one, which lifts the music as an ultimate does
            bool heldBack = boss.phases[^1].lastStand != null;
            Assert.AreEqual(heldBack ? MusicSection.Final : MusicSection.Ultimate, score.PhaseSection(boss.phases.Count - 1), "the last phase");
            if (heldBack) Assert.IsTrue(score.IsSurge(boss.phases[^1].lastStand.id), "and its last stand is the peak");
            for (int i = 1; i < score.phaseSections.Length; i++)
                Assert.GreaterOrEqual((int)score.phaseSections[i], (int)score.phaseSections[i - 1], "the music never steps down as the phases go on");
        }

        [TestCase("raikon")]
        [TestCase("akari")]
        public void EveryUltimateIsAMoveOfTheBossAndNoPhaseEntryIs(string id)
        {
            var score = BossScores.For(id);
            var boss = BossOf(id);
            var moves = MoveIdsOf(boss).ToList();
            foreach (var key in score.surgeMoves)
                Assert.IsTrue(moves.Any(m => m.IndexOf(key, System.StringComparison.OrdinalIgnoreCase) >= 0), $"{id}: no move of the boss is '{key}'");
            // a phase's entry move plays right after its dialogue: the music rebuilds into the phase's own section instead of jumping to the peak
            for (int i = 1; i < boss.phases.Count - 1; i++)
            {
                var enter = boss.phases[i].enterMove;
                if (enter != null) Assert.IsFalse(score.IsSurge(enter.id), $"{id}: phase {i}'s entry move {enter.id} lifts the music");
            }
        }

        [Test]
        public void EverySectionHasItsClipOnceTheScoreIsMade()
        {
            foreach (var score in BossScores.Every)
            {
                var own = score.ClipSections.ToList();
                var missing = own.Where(s => Resources.Load<AudioClip>(score.ClipPath(s)) == null).ToList();
                if (missing.Count == own.Count) continue;      // not composed yet (Tools/music): the fight plays to its ambience
                Assert.IsEmpty(missing, $"{score.bossId}'s score is missing sections");
            }
        }

        static MusicState Fighting(int phase = 0) => new() { begun = true, fightBegun = true, phase = phase };

        [Test]
        public void TheSectionFollowsTheFight()
        {
            var score = BossScores.For("raikon");
            MusicSection Pick(MusicState st) => MusicDirector.Choose(score, st);

            Assert.AreEqual(MusicSection.None, Pick(default), "the loadout's tableau has the menu theme");
            Assert.AreEqual(MusicSection.Intro, Pick(new MusicState { begun = true }), "the title card opens the intro");
            Assert.AreEqual(MusicSection.Intro, Pick(new MusicState { begun = true, sceneRunning = true }), "the intro builds under the scene before the fight");
            Assert.AreEqual(MusicSection.Dialogue, Pick(new MusicState { begun = true, sceneRunning = true, introEnded = true }), "a long scene carries on in the dialogue loop");
            Assert.AreEqual(MusicSection.Combat, Pick(Fighting(0)));
            Assert.AreEqual(MusicSection.Intense, Pick(Fighting(1)));
            Assert.AreEqual(MusicSection.Final, Pick(Fighting(2)));
            Assert.AreEqual(MusicSection.Ultimate, Pick(Fighting(3)));

            var phaseScene = Fighting(1); phaseScene.sceneRunning = true;
            Assert.AreEqual(MusicSection.Dialogue, Pick(phaseScene), "a phase's dialogue");
            var surge = Fighting(0); surge.surging = true;
            Assert.AreEqual(MusicSection.Ultimate, Pick(surge), "an ultimate lifts the first phase to the peak");
            surge.sceneRunning = true;
            Assert.AreEqual(MusicSection.Dialogue, Pick(surge), "a scene wins over an ultimate");

            var down = Fighting(3); down.bossDown = true; down.surging = true;
            Assert.AreEqual(MusicSection.Defeat, Pick(down), "the boss falls: the lament");
            down.defeatEnded = true; down.sceneRunning = true;
            Assert.AreEqual(MusicSection.Dialogue, Pick(down), "the scene after the win outlasts the lament");
            down.sceneRunning = false;
            Assert.AreEqual(MusicSection.None, Pick(down));

            var lost = Fighting(2); lost.playerDown = true;
            Assert.AreEqual(MusicSection.None, Pick(lost), "Kage falls: the score fades away");
            Assert.AreEqual(MusicSection.None, MusicDirector.Choose(null, Fighting(0)), "a foe without a score");
        }

        [TestCase("raikon")]
        [TestCase("akari")]
        public void SectionsThatShareAClipResolveToOneWithItsOwn(string id)
        {
            var score = BossScores.For(id);
            var own = score.ClipSections.ToList();
            foreach (var s in BossScore.All) CollectionAssert.Contains(own, score.Resolve(s), $"{s} plays a clip that exists");
            CollectionAssert.IsSubsetOf(new[] { MusicSection.Intro, MusicSection.Combat, MusicSection.Intense, MusicSection.Dialogue, MusicSection.Defeat }, own);
            Assert.AreEqual(MusicSection.Intense, score.Resolve(MusicSection.Ultimate), "the peak is the composition's climax");
        }

        [Test]
        public void CombatSectionsHoldBeforeAnotherTakesOver()
        {
            Assert.IsFalse(MusicDirector.MayLeave(MusicSection.Combat, MusicSection.Ultimate, 1f));
            Assert.IsTrue(MusicDirector.MayLeave(MusicSection.Combat, MusicSection.Ultimate, MusicDirector.MinDwell));
            Assert.IsFalse(MusicDirector.MayLeave(MusicSection.Ultimate, MusicSection.Intense, 0.5f));
            Assert.IsTrue(MusicDirector.MayLeave(MusicSection.Combat, MusicSection.Dialogue, 0f), "a scene is never kept waiting");
            Assert.IsTrue(MusicDirector.MayLeave(MusicSection.Dialogue, MusicSection.Intense, 0f));
            Assert.IsTrue(MusicDirector.MayLeave(MusicSection.Ultimate, MusicSection.Defeat, 0f));
            Assert.IsFalse(MusicDirector.MayLeave(MusicSection.Final, MusicSection.Final, 99f));
        }

        [Test]
        public void TransitionsLandOnTheGridAndNeverCut()
        {
            float bar = BossScores.For("raikon").BarSeconds(MusicSection.Combat);
            var phase = MusicDirector.Plan(MusicSection.Combat, MusicSection.Intense, bar);
            Assert.AreEqual(MusicQuantize.Bar, phase.at, "a phase change waits for the bar");
            Assert.That(phase.fadeOut, Is.EqualTo(phase.fadeIn).And.GreaterThanOrEqualTo(1.2f), "and crossfades over about a bar");

            var scene = MusicDirector.Plan(MusicSection.Final, MusicSection.Dialogue, bar);
            Assert.AreEqual(MusicQuantize.Beat, scene.at, "a scene takes the music on the next beat");
            Assert.GreaterOrEqual(scene.fadeOut, 1.5f, "the combat ebbs away under the first words");
            var back = MusicDirector.Plan(MusicSection.Dialogue, MusicSection.Final, bar);
            Assert.GreaterOrEqual(back.fadeIn, 2.5f, "after the scene the fight rebuilds");

            Assert.AreEqual(MusicQuantize.Beat, MusicDirector.Plan(MusicSection.Combat, MusicSection.Ultimate, bar).at);
            Assert.AreEqual(MusicQuantize.Bar, MusicDirector.Plan(MusicSection.Intro, MusicSection.Combat, bar).at, "'FIGHT!' lands the motif on a downbeat");
            Assert.AreEqual(MusicQuantize.Now, MusicDirector.Plan(MusicSection.Ultimate, MusicSection.Defeat, bar).at);

            foreach (var from in BossScore.All)
            foreach (var to in BossScore.All.Append(MusicSection.None))
            {
                if (from == to) continue;
                var t = MusicDirector.Plan(from, to, bar);
                Assert.Greater(t.fadeOut, 0f, $"{from} -> {to}: the old section is faded, never cut");
                if (to != MusicSection.None) Assert.Greater(t.fadeIn, 0f, $"{from} -> {to}: the new section fades in");
            }
        }

        [Test]
        public void TheGridFindsTheNextBeatAndBar()
        {
            Assert.AreEqual(0.5f, MusicDirector.UntilNext(1.5f, 1f, 0f), 1e-4f);
            Assert.AreEqual(1f, MusicDirector.UntilNext(2f, 1f, 0f), 1e-4f, "a line under the lead goes to the next one");
            Assert.AreEqual(0.25f, MusicDirector.UntilNext(2f, 1f, 0.25f), 1e-4f, "the grid starts at the clip's first downbeat");
            Assert.AreEqual(0.3f, MusicDirector.UntilNext(0f, 2f, 0.3f), 1e-4f, "before the first downbeat");
            Assert.GreaterOrEqual(MusicDirector.UntilNext(0.99f, 1f, 0f), 0.06f);
        }

        [Test]
        public void FadesAreEqualPowerAndTheDucksComeBack()
        {
            for (float u = 0f; u <= 1f; u += 0.1f)
            {
                float a = MusicDirector.FadeGain(u), b = MusicDirector.FadeGain(1f - u);
                Assert.AreEqual(1f, a * a + b * b, 1e-4f, "a crossfade keeps its power at " + u);
            }
            Assert.AreEqual(1f, MusicDirector.HitDuck(-1f));
            Assert.Less(MusicDirector.HitDuck(0.05f), 0.75f, "a clash cuts through the music");
            Assert.AreEqual(1f, MusicDirector.HitDuck(1f), "and the music is back within a second");
            Assert.AreEqual(0.5f, MusicDirector.VoiceDuck(MusicSection.Final, true), "a bark mid-fight: -6 dB");
            Assert.Greater(MusicDirector.VoiceDuck(MusicSection.Dialogue, true), 0.5f, "the dialogue arrangement is already quiet");
            Assert.AreEqual(1f, MusicDirector.VoiceDuck(MusicSection.Combat, false));
        }

        [Test]
        public void TheScoreFollowsTheFightsEvents()
        {
            var go = new GameObject("BossMusicTest");
            try
            {
                var events = new CombatEvents();
                var m = BossMusic.Create(go.transform, BossScores.For("akari"), events, null, null, null);
                // with no fighters bound, only boss-less facts land: an unrelated knock-out changes nothing
                events.Publish(CombatEvent.KnockedOut(0, null, null, "x", Vector2.zero, Vector2.zero));
                Assert.IsFalse(m.State.bossDown || m.State.playerDown);
                m.SetStage(true, true, false, false);
                Assert.IsTrue(m.State.begun && m.State.fightBegun && !m.State.sceneRunning);
                Assert.AreEqual(MusicSection.None, m.Current, "nothing plays before the first update");
                Assert.AreEqual(BossScores.For("akari").ClipSections.Count(), go.GetComponentsInChildren<AudioSource>().Length, "one source per clip");
                Assert.IsTrue(go.GetComponentsInChildren<AudioSource>().All(s => s.ignoreListenerPause && s.spatialBlend == 0f && !s.playOnAwake));
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
