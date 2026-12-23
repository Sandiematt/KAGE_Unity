using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    public class OrderChainthrowerMoveTests
    {
        [Test] public void OrderChainthrower_FightsWithMovesOfHisOwn() => FoeMoveSetChecks.Check(OrderChainthrower.Id);

        sealed class WalksAtHim : IInputSource
        {
            public void Sample() { }
            public FrameInput Poll(Fighter self) => new() { dx = (int)Mathf.Sign(self.opponent.Pos.x - self.Pos.x) };
        }

        /// <summary>Metres he gives up in four seconds to a Kage who only walks at him, and how much of that time Kage has him within a cut's reach.</summary>
        static (float ground, float close, float back) WalkedDown(float fightRange, int seeds = 16)
        {
            float ground = 0f, close = 0f, back = 0f;
            for (int seed = 0; seed < seeds; seed++)
            {
                var root = new GameObject("Walked down");
                var mode = Physics2D.simulationMode;
                try
                {
                    var b = new FightBuilder(root.transform, 300 + seed, manualClock: true);
                    b.AddGround();
                    var def = CharacterCatalog.Get(OrderChainthrower.Id);
                    def.fightRange = fightRange;
                    var kage = b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, new WalksAtHim());
                    var him = b.Spawn(def, 1, new AIInputSource { level = .5f });
                    b.Build().Begin();
                    kage.ResetForRound(-6f, 1f); kage.BeginFight();
                    him.ResetForRound(-3.6f, -1f); him.BeginFight();
                    float from = him.Pos.x;
                    for (int i = 0; i < 240; i++)
                    {
                        float x = him.Pos.x;
                        b.Loop.StepHeadless();
                        kage.health = kage.maxHealth;
                        back += Mathf.Max(0f, him.Pos.x - x) / seeds;
                        if (Mathf.Abs(him.Pos.x - kage.Pos.x) < 1.2f) close += 1f / 240 / seeds;
                    }
                    ground += (him.Pos.x - from) / seeds;
                }
                finally
                {
                    Object.DestroyImmediate(root);
                    GameFeel.ManualClock = null;
                    Physics2D.simulationMode = mode;
                }
            }
            return (ground, close, back);
        }

        [Test]
        public void AKageWhoWalksAtHim_CatchesHim()
        {
            var now = WalkedDown(CharacterCatalog.Get(OrderChainthrower.Id).fightRange);
            var others = new[] { 0f, 1.4f, 1.6f, 1.8f }.Select(r => (r, w: WalkedDown(r, 8))).Select(x => $"{x.r:0.0}: {x.w.ground:0.0} net {x.w.back:0.0} back {x.w.close:P0} in reach");
            Debug.Log($"[Walked down] gives up {now.ground:0.0} m in 4 s ({now.back:0.0} m of steps back), within reach {now.close:P0} of the time. By fightRange: {string.Join(", ", others)}");
            Assert.Less(now.ground, 2.5f, "metres in four seconds, with what Kage pushes him along");
            Assert.Greater(now.close, .5f, "the share of the time Kage can hit him");
        }

        [Test]
        public void HeDoesNotSnareAKageWhoIsAlreadyHit()
        {
            var root = new GameObject("Snare");
            var mode = Physics2D.simulationMode;
            try
            {
                var b = new FightBuilder(root.transform, 7, manualClock: true);
                b.AddGround();
                var kage = b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, new ScriptedInput());
                var him = b.Spawn(CharacterCatalog.Get(OrderChainthrower.Id), 1, new ScriptedInput());
                b.Build().Begin();
                kage.ResetForRound(-1f, 1f); kage.BeginFight();
                him.ResetForRound(1f, -1f); him.BeginFight();
                b.Loop.StepHeadless();
                var snare = AbilityCatalog.Get(OrderChainthrower.SnareId);
                Assert.IsTrue(snare.when(him, kage), "standing");
                kage.Stagger(30);
                Assert.IsFalse(snare.when(him, kage), "reeling");
            }
            finally
            {
                Object.DestroyImmediate(root);
                GameFeel.ManualClock = null;
                Physics2D.simulationMode = mode;
            }
        }
    }
}
