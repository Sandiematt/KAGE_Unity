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

        [TestCase(Tsugumi.Id, TsugumiAbilities.LungeId, "TsugumiPrismCut", 3.6f)]
        [TestCase(Sayo.Id, SayoAbilities.Fang, "SayoSilverCut", 1.35f)]
        [TestCase(Utsushi.Id, UtsushiAbilities.Fang, "UtsushiMirrorCut", 1.6f)]
        [TestCase(Kasane.Id, KasaneAbilities.Fang, "KasaneGoldenReap", 1.6f)]
        public void Each_cut_leaves_a_visible_imprint_only_after_its_beat(string id, string ability, string effect, float gap)
        {
            using var run = new ActTwoMotifRun(id, gap);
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
                    foreach (var mark in marks) visible[hit] |= mark.size.magnitude > 0.8f;
            }
            CollectionAssert.DoesNotContain(visible, false, effect);
            Assert.AreEqual(m.hits.Count, run.Count(effect));
            Assert.IsNull(run.badMesh);
            Assert.Zero(run.LiveCount);
        }

        [TestCase(Tsugumi.Id, TsugumiAbilities.LungeId, "TsugumiPrismWings", "TsugumiPrismCut")]
        [TestCase(Sayo.Id, SayoAbilities.Slow, "SayoSplitMoon", "SayoSilverCut")]
        [TestCase(Utsushi.Id, UtsushiAbilities.Fang, "UtsushiChorus", "UtsushiMirrorCut")]
        public void An_interrupted_windup_cannot_finish_its_cut(string id, string ability, string tell, string mark)
        {
            using var run = new ActTwoMotifRun(id, 2.5f);
            var m = AbilityCatalog.Get(ability).move;
            run.boss.QueueForcedMove(m);
            for (int i = 0; i < 80 && run.Drawn(tell).Count == 0; i++) run.Step();
            Assert.IsNotEmpty(run.Drawn(tell));
            run.boss.ResetForRound(0f, -1f);
            run.boss.BeginFight();
            for (int i = 0; i < 80; i++)
            {
                run.Step();
                Assert.IsEmpty(run.Drawn(tell));
                Assert.IsEmpty(run.Drawn(mark));
            }
        }

        [TestCase(Tsugumi.Id, "TsugumiPrismWings")]
        [TestCase(Sayo.Id, "SayoSplitMoon")]
        [TestCase(Utsushi.Id, "UtsushiChorus")]
        [TestCase(Kasane.Id, "KasaneVault")]
        public void Phase_art_frames_the_fighter_then_clears(string id, string effect)
        {
            using var run = new ActTwoMotifRun(id, 3f);
            run.boss.health = run.boss.maxHealth * 0.49f;
            float span = 0f;
            for (int i = 0; i < 100; i++)
            {
                run.Step();
                foreach (var b in run.Drawn(effect))
                    if (b.min.x < run.boss.Pos.x && b.max.x > run.boss.Pos.x)
                        span = Mathf.Max(span, b.size.x);
            }
            Assert.AreEqual(1, run.Count(effect));
            Assert.Greater(span, 2f);
            Assert.IsEmpty(run.Drawn(effect));
            Assert.IsNull(run.badMesh);
        }
    }
}
