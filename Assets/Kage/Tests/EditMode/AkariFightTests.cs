using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Kage.Tests
{
    /// <summary>Akari's small fight: her AI plays only her two scythe cuts, walks in to scythe range, and her cuts land.</summary>
    public class AkariFightTests
    {
        [Test]
        public void She_fights_with_her_two_scythe_cuts_only_and_they_land()
        {
            var sim = Physics2D.simulationMode;
            var root = new GameObject("Akari fight");
            try
            {
                var builder = new FightBuilder(root.transform, 157, manualClock: true);
                builder.AddGround();
                var ai = new AIInputSource { level = .6f };
                var akari = builder.Spawn(CharacterCatalog.Get(Akari.Id), 1, ai);
                var kage = builder.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, new ScriptedInput());
                var ctx = builder.Build();
                ctx.Begin();
                kage.ResetForRound(-1.6f, 1f);
                akari.ResetForRound(1.6f, -1f);
                kage.BeginFight();
                akari.BeginFight();

                var played = new List<string>();
                MoveDef last = null;
                int lastFrame = -1;
                float kageStart = kage.health;
                for (int frame = 0; frame < 60 * 20 && kage.health > 0; frame++)
                {
                    builder.Loop.StepHeadless();
                    if (!akari.IsAttacking) { last = null; continue; }
                    if (akari.move != last || akari.moveFrame < lastFrame) { last = akari.move; played.Add(akari.move.id); }
                    lastFrame = akari.moveFrame;
                }

                Assert.IsInstanceOf<AkariStyle>(ai.Style, "her pattern is her own style");
                Assert.GreaterOrEqual(played.Count, 4, "she walks in and cuts, again and again: " + string.Join(", ", played));
                CollectionAssert.IsSubsetOf(played.Distinct().ToArray(), AkariStyle.Moves,
                    "only the reaping sweep and the rising cut, never a kick, a punch, a throw or a ninja step: " + string.Join(", ", played));
                Assert.Less(kage.health, kageStart, "her cuts land on a fighter who only stands");
            }
            finally
            {
                Object.DestroyImmediate(root);
                GameFeel.ManualClock = null;
                Physics2D.simulationMode = sim;
            }
        }
    }
}
