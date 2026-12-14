using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Kage.Rules;
using Object = UnityEngine.Object;

namespace Kage.Tests
{
    /// <summary>Akari's small fight: her AI plays only her war-fan cuts and her Petal Waltz, walks in to fan range, and her cuts land.</summary>
    public class AkariFightTests
    {
        [Test]
        public void She_fights_with_her_war_fans_only_and_they_land()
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
                    "only her fan cuts and her waltz, never a kick, a punch, a throw or a ninja step: " + string.Join(", ", played));
                Assert.Less(kage.health, kageStart, "her cuts land on a fighter who only stands");
            }
            finally
            {
                Object.DestroyImmediate(root);
                GameFeel.ManualClock = null;
                Physics2D.simulationMode = sim;
            }
        }

        /// <summary>
        /// Against Kage's own AI, who knocks her down, jumps and rises, she still plays only her own kit: none of the shared AI's family-button
        /// presses run for her (<see cref="FoeStyle.SharedPunish"/>), not even the kip-up mash, which the input queue would play as a jab
        /// after her get-up (the PlayMode fight caught a "twin.jab" of hers on 2026-12-14), and no family attack pattern (ADR-0014) starts.
        /// </summary>
        [Test]
        public void Against_Kage_s_AI_she_never_presses_her_family_s_buttons()
        {
            var sim = Physics2D.simulationMode;
            var hers = new HashSet<string>(AkariStyle.Moves);
            var stray = new List<string>();
            int patterns = 0;
            float[] hp = { 0.95f, 0.6f, 0.28f };
            try
            {
                for (int phase = 0; phase < hp.Length; phase++)
                for (int seed = 0; seed < 2; seed++)
                {
                    var root = new GameObject("Akari vs Kage AI");
                    try
                    {
                        var builder = new FightBuilder(root.transform, 2718 + phase * 10 + seed, manualClock: true);
                        builder.AddGround();
                        var ai = new AIInputSource { level = StageWorld.FoeLevel(StageWorldKind.Boss) };
                        var kage = builder.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, new AIInputSource { level = 0.9f });
                        var akari = builder.Spawn(CharacterCatalog.Get(Akari.Id), 1, ai);
                        var ctx = builder.Build();
                        ctx.Begin();
                        kage.ResetForRound(-2f, 1f);
                        akari.ResetForRound(2f, -1f);
                        kage.BeginFight();
                        akari.BeginFight();
                        akari.health = akari.maxHealth * hp[phase];
                        akari.Phases.JumpTo(phase);

                        MoveDef last = null;
                        int lastFrame = -1;
                        for (int frame = 0; frame < 60 * 45; frame++)
                        {
                            builder.Loop.StepHeadless();
                            kage.health = kage.maxHealth;
                            if (akari.health < akari.maxHealth * (hp[phase] - 0.04f)) akari.health = akari.maxHealth * hp[phase];
                            if (!akari.IsAttacking || akari.move == null) { last = null; continue; }
                            bool started = akari.move != last || akari.moveFrame < lastFrame;
                            last = akari.move; lastFrame = akari.moveFrame;
                            if (started && !hers.Contains(akari.move.id))
                                stray.Add($"{akari.move.id} (phase {phase + 1}, seed {seed}, frame {frame}, pattern {ai.LastPattern ?? "-"}, Kage {kage.state})");
                        }
                        patterns += ai.PatternsStarted;
                    }
                    finally
                    {
                        Object.DestroyImmediate(root);
                        GameFeel.ManualClock = null;
                    }
                }
            }
            finally
            {
                Physics2D.simulationMode = sim;
            }

            Assert.IsEmpty(stray, "only her own moves: " + string.Join("; ", stray.Take(12)));
            Assert.AreEqual(0, patterns, "no family attack pattern started");
        }
    }
}
