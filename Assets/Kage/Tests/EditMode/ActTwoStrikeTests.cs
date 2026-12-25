using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    public class ActTwoStrikeTests
    {
        [TestCase(2.3f, true)]
        [TestCase(5.5f, false)]
        public void Gold_chains_lock_only_on_a_confirmed_catch(float gap, bool caught)
        {
            using var run = new ActTwoMotifRun(Kasane.Id, gap);
            var cast = AbilityCatalog.Get(KasaneAbilities.Chain).move;
            run.boss.QueueForcedMove(cast);
            bool locked = false;
            for (int i = 0; i < 150; i++)
            {
                run.Step();
                foreach (var b in run.Drawn("KasaneChainLock"))
                {
                    Assert.AreSame(cast.onContact, run.boss.move);
                    Assert.Less(run.boss.MoveTime, cast.onContact.hits[0].from - 6);
                    Assert.Less(Vector2.Distance(b.center, run.kage.rig.World(B.Chest, Vector2.zero)), 0.1f);
                    locked = true;
                }
            }
            Assert.AreEqual(caught, locked);
            Assert.Zero(run.LiveCount);
        }

        // The last number is the least an imprint measures from corner to corner, metres. Sayo's is the flash of the steel; its hair and its night lie behind both
        // fighters (SayoCutNight).
        [TestCase(Tsugumi.Id, TsugumiAbilities.LungeId, "TsugumiPrismCut", 3.6f, 0.8f)]
        [TestCase(Sayo.Id, SayoAbilities.Fang, "SayoCut", 1.35f, 0.4f)]
        [TestCase(Utsushi.Id, UtsushiAbilities.Fang, "UtsushiMirrorCut", 1.6f, 0.8f)]
        [TestCase(Kasane.Id, KasaneAbilities.Fang, "KasaneGoldenReap", 1.6f, 0.8f)]
        public void Each_cut_leaves_a_visible_imprint_only_after_its_beat(string id, string ability, string effect, float gap, float least)
        {
            using var run = new ActTwoMotifRun(id, gap, contacts: true);
            var m = AbilityCatalog.Get(ability).move;
            run.boss.QueueForcedMove(m);
            bool[] visible = new bool[m.hits.Count];
            for (int i = 0; i < 160; i++)
            {
                run.Step();
                if (run.boss.move != m) continue;
                int hit = -1;
                while (hit + 1 < m.hits.Count && run.boss.MoveTime >= m.hits[hit + 1].from) hit++;
                var marks = run.Drawn(effect);
                if (hit < 0) Assert.IsEmpty(marks);
                else if (run.boss.MoveTime < m.hits[hit].from + 6)
                    foreach (var mark in marks) visible[hit] |= mark.size.magnitude > least;
            }
            CollectionAssert.DoesNotContain(visible, false, effect);
            Assert.AreEqual(m.hits.Count, run.Count(effect));
            Assert.IsNull(run.badMesh);
            Assert.Zero(run.LiveCount);
        }

        // tell: what warns. mark: what the cut leaves. scenery: what comes only with a blow that has landed (the owner, 2026-12-25)
        [TestCase(Tsugumi.Id, TsugumiAbilities.LungeId, "TsugumiMantleEdge", "TsugumiPrismCut", "TsugumiReturnLine")]
        [TestCase(Sayo.Id, SayoAbilities.Slow, "SayoCount", "SayoLateLine", "SayoSplitMoon")]
        [TestCase(Utsushi.Id, UtsushiAbilities.Fang, "UtsushiChorus", "UtsushiMirrorCut", "UtsushiWound")]
        public void An_interrupted_windup_cannot_finish_its_cut(string id, string ability, string tell, string mark, string scenery)
        {
            using var run = new ActTwoMotifRun(id, 2.5f, contacts: true);
            var m = AbilityCatalog.Get(ability).move;
            run.boss.QueueForcedMove(m);
            for (int i = 0; i < 80 && run.Drawn(tell).Count == 0; i++) run.Step();
            Assert.IsNotEmpty(run.Drawn(tell));
            Assert.Zero(run.Count(scenery), "the windup leaves the scene as it is");
            run.boss.ResetForRound(0f, -1f);
            run.boss.BeginFight();
            for (int i = 0; i < 80; i++)
            {
                run.Step();
                Assert.IsEmpty(run.Drawn(tell));
                Assert.IsEmpty(run.Drawn(mark));
            }
            Assert.Zero(run.landed);
            Assert.Zero(run.Count(scenery), "and no blow has landed that could change it");
            Assert.Zero(run.Count("TsugumiPrismWings"), "her wings come only with a blow that lands or is guarded");
        }

        /// <summary>
        /// The change to the second phase is a move of its own (<see cref="PhaseDef.enterMove"/>). The piece it is known by stands round the fighter, comes once and is gone
        /// when the move is over. The scenes stay as they are: what is as large as scenery is gone in about half a second and never comes before its beat.
        /// Tsugumi's are short tips of glass behind her own mantle, which stay for as long as the move lasts: her wings wait for the thrust to land. Sayo's upward cut hits nobody, so her moon is a small one on the point of the
        /// raised sword (0.88 m, a little more as its halves part) and not the one that proves a hit.
        /// </summary>
        [TestCase(Tsugumi.Id, "TsugumiMantleEdge", TsugumiAbilities.UnsealWingsCue, 0.6f, 1.2f, false)]
        [TestCase(Sayo.Id, "SayoSecondMoon", "VFX_Kage_sayo_secondHand_cut", 0.8f, 1.35f, true)]
        [TestCase(Utsushi.Id, "UtsushiRobeTurn", UtsushiAbilities.BodyTurnCue, 1.2f, float.MaxValue, true)]
        [TestCase(Kasane.Id, "KasaneVault", KasaneAbilities.SettleScaleCue, 2f, float.MaxValue, true)]
        public void Phase_art_frames_the_fighter_then_clears(string id, string effect, string beat, float least, float most, bool brief)
        {
            using var run = new ActTwoMotifRun(id, 3f, contacts: true);
            var change = run.boss.Phases.Boss.phases[1].enterMove;
            Assert.IsTrue(change.cues.Exists(c => c.cue == beat), beat);
            run.boss.health = run.boss.maxHealth * 0.49f;
            float span = 0f;
            int shown = 0;
            bool began = false;
            for (int i = 0; i < 260; i++)
            {
                run.Step();
                bool changing = run.boss.IsAttacking && run.boss.move == change;
                if (began && !changing) break;
                began |= changing;
                var drawn = run.Drawn(effect);
                if (drawn.Count > 0) shown++;
                if (!run.played.Exists(c => c.cue == beat)) Assert.IsEmpty(drawn, "nothing of it before its beat");
                foreach (var b in drawn)
                    if (Mathf.Abs(b.center.x - run.boss.Pos.x) < 1f)
                        span = Mathf.Max(span, b.size.x);
            }
            Assert.IsTrue(began, "the change is played");
            Assert.AreEqual(1, run.Count(effect));
            Assert.Greater(span, least);
            Assert.Less(span, most);
            Assert.Zero(run.Count("SayoSplitMoon"), "the moon of a cut that has landed: this one hits nobody");
            Assert.Zero(run.Count("TsugumiPrismWings"), "nor do her wings burst before a blow has landed or been guarded");
            if (id == Utsushi.Id) Assert.AreEqual(1, run.Count("UtsushiSmileFalls"), "the smile falls once, on the last of three jerks");
            if (brief) Assert.LessOrEqual(shown, 36, "gone in about half a second");
            Assert.IsEmpty(run.Drawn(effect));
            Assert.IsNull(run.badMesh);
        }
    }
}
