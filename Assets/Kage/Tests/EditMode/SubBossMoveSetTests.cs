using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// What the foe checks (<see cref="FoeMoveSetChecks"/>) ask of a sub-boss beyond a road foe: casts that belong to their drawings, a counter
    /// stance that is up while it is drawn, and phases that differ. Kuroe is the worked example (docs/foe-move-sets.md). Each fault below is put
    /// into one of her shared moves and taken out again.
    /// </summary>
    public class SubBossMoveSetTests
    {
        static CharacterDef Her => CharacterCatalog.Get(Kuroe.Id);

        /// <summary>Raikon and Act II's bosses play a shared book. A new phase must not hand it to them afresh, which would clear their cooldowns.</summary>
        [Test]
        public void ANewPhase_RenewsTheStringsOfABossWithASetOfHisOwnOnly()
        {
            const System.Reflection.BindingFlags Hidden = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var hasBook = typeof(AIInputSource).GetMethod("HasBook", Hidden);
            var book = typeof(AIInputSource).GetField("_book", Hidden);
            var mode = Physics2D.simulationMode;
            int shared = 0;
            foreach (string id in new[] { Kuroe.Id, Garan.Id, Hisame.Id, Shiden.Id, Raikon.Id, Akari.Id, Tsugumi.Id, Sayo.Id, Utsushi.Id, Kasane.Id })
            {
                var root = new GameObject("Phases of " + id);
                try
                {
                    var builder = new FightBuilder(root.transform, 183, manualClock: true);
                    builder.AddGround();
                    var ai = new AIInputSource();
                    builder.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, new ScriptedInput());
                    var boss = builder.Spawn(CharacterCatalog.Get(id), 1, ai);
                    builder.Build().Begin();
                    Assert.IsNotNull(boss.Phases, id);
                    if (!(bool)hasBook.Invoke(ai, new object[] { boss })) continue;
                    object first = book.GetValue(ai);
                    boss.Phases.JumpTo(1);
                    hasBook.Invoke(ai, new object[] { boss });
                    if (boss.moves is FoeMoves) Assert.AreNotSame(first, book.GetValue(ai), id);
                    else { shared++; Assert.AreSame(first, book.GetValue(ai), id); }
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(root);
                    GameFeel.ManualClock = null;
                    Physics2D.simulationMode = mode;
                }
            }
            Assert.Greater(shared, 0, "bosses on a shared book");
        }

        static void Finds(Action fault, Action mend, string message)
        {
            List<string> found;
            fault();
            try { found = FoeMoveSetChecks.Problems(Her, out _, seeds: 0); }
            finally { mend(); }
            Assert.IsTrue(found.Any(p => p.Contains(message)), $"'{message}' in:\n" + string.Join("\n", found));
        }

        [Test]
        public void AWaveThatLeavesBeforeItsStroke_IsFound()
        {
            _ = Her;
            var m = KuroeAbilities.BokusekiMove;
            int frame = m.projectileFrame;
            Finds(() => m.projectileFrame = 14, () => m.projectileFrame = frame, "kuroe.bokuseki: throws kuroe.inkWave on frame 14, when its drawing");
        }

        [Test]
        public void AWaveOutOfHerSleeve_IsFound()
        {
            _ = Her;
            var m = AbilityCatalog.Get(KuroeAbilities.CrossedSealId).move;
            var from = m.projectileFrom;
            Finds(() => m.projectileFrom = new Vector2(-.6f, .3f), () => m.projectileFrom = from, "m away from the drawn weapon");
        }

        [Test]
        public void ASealThatBelongsToNoStroke_IsFound()
        {
            _ = Her;
            var m = KuroeAbilities.ThunderRedactionMove;
            int frame = m.hazardFrame;
            Finds(() => m.hazardFrame = 2, () => m.hazardFrame = frame, "kuroe.thunderRedaction: lays kuroe.thunderRedaction.seal on frame 2, and it neither starts nor bursts on a strike");
        }

        [Test]
        public void ASealThatBurstsAsItLocks_IsFound()
        {
            _ = Her;
            var seal = KuroeAbilities.RedactionSeal;
            int follows = seal.followFrames;
            Finds(() => seal.followFrames = seal.telegraphFrames - 4, () => seal.followFrames = follows, "kuroe.thunderRedaction.seal stands still for 4 frames before it bursts, fewer than the 10");
        }

        [Test]
        public void ACounterBeforeItsStance_IsFound()
        {
            _ = Her;
            var m = AbilityCatalog.Get(KuroeAbilities.CensureId).move;
            int from = m.counterFrom;
            Finds(() => m.counterFrom = 4, () => m.counterFrom = from, "kuroe.censure: catches a blow on frame 4, before its stance is drawn");
        }

        [Test]
        public void AnAbilityIsTimedAtTheSpeedOfThePhaseThatHasIt()
        {
            _ = Her;
            var phases = BossCatalog.Get(Kuroe.Id).phases;
            var blow = AbilityCatalog.Get(KuroeAbilities.MarginStrokeId).move.hits[0];
            int from = blow.from;
            float rate = phases[1].moveRateMul;
            // the first phase's only: a faster second phase doesn't shorten it
            blow.from = 11;
            phases[1].moveRateMul = 1.5f;
            try { Assert.IsFalse(FoeMoveSetChecks.Problems(Her, out _, seeds: 0).Any(p => p.Contains("kuroe.marginStroke: winds up"))); }
            finally { blow.from = from; phases[1].moveRateMul = rate; }
            Finds(() => phases[1].moveRateMul = 2f, () => phases[1].moveRateMul = rate, "kuroe.sumiNidan.storm: winds up for");
        }

        // ---------------------------------------------------------------------------------------------- her two phases
        /// <summary>One fight of her AI against a Kage who presses blows now and then, in one phase.</summary>
        static void Fight(int phase, int frames, Action<Fighter, AIInputSource> watch, string kageButtons = "P", CharacterDef her = null)
        {
            var root = new GameObject("Kuroe alone");
            var mode = Physics2D.simulationMode;
            try
            {
                var b = new FightBuilder(root.transform, 183, manualClock: true);
                b.AddGround();
                var ai = new AIInputSource { level = .9f };
                var press = new ScriptedInput();
                for (int i = 0; i < frames / 60; i++) press.Add(40).Add(20, buttons: kageButtons);
                var kage = b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, press);
                var kuroe = b.Spawn(her ?? Her, 1, ai);
                b.Build().Begin();
                kage.ResetForRound(-2.5f, 1f);
                kuroe.ResetForRound(2.5f, -1f);
                kage.BeginFight();
                kuroe.BeginFight();
                kuroe.Phases.JumpTo(phase);
                for (int i = 0; i < frames; i++)
                {
                    b.Loop.StepHeadless();
                    kage.health = kage.maxHealth;
                    kuroe.health = kuroe.maxHealth;
                    watch(kuroe, ai);
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
                GameFeel.ManualClock = null;
                Physics2D.simulationMode = mode;
            }
        }

        [Test]
        public void Kuroe_PlaysOtherStringsInEachPhase_AndHerBlotLeavesInkInTheSecond()
        {
            // her normal moves only, or the abilities leave little room for strings
            var her = Her.Clone();
            her.abilities.Clear();
            var strings = new[] { new HashSet<string>(), new HashSet<string>() };
            for (int phase = 0; phase < 2; phase++)
                Fight(phase, 7200, (kuroe, ai) =>
                {
                    if (ai.LastPattern != null) strings[phase].Add(ai.LastPattern);
                    var set = (KuroeMoves)kuroe.moves;
                    Assert.AreSame(phase == 0 ? set.blot : set.wetBlot, set.Select(Btn.P, -1, 0, false, kuroe));
                });
            string all = string.Join(", ", strings[0]) + " | " + string.Join(", ", strings[1]);
            CollectionAssert.IsNotEmpty(strings[0].Intersect(new[] { "check", "line", "pause" }), all);
            CollectionAssert.IsNotEmpty(strings[1].Intersect(new[] { "cross out", "run on", "hesitate" }), all);
            CollectionAssert.IsEmpty(strings[0].Intersect(new[] { "cross out", "run on", "hesitate", "wake blot" }), all);
            CollectionAssert.IsEmpty(strings[1].Intersect(new[] { "check", "line", "pause" }), all);

            var moves = (KuroeMoves)new MoveSets().For(Her);
            Assert.IsNull(moves.blot.hazard);
            Assert.AreSame(KuroeAbilities.InkSparkLine, moves.wetBlot.hazard);
        }

        [Test]
        public void Kuroe_StandsWhereTheBrushReaches_AndTheRestOfTheProfileIsShared()
        {
            var stands = new List<float>();
            int frame = 0;
            Fight(0, 3600, (kuroe, ai) =>
            {
                Assert.AreEqual(Kuroe.FightRange, ai.fightRange);
                Assert.AreEqual(AiProfiles.Get("defensive").preferredRange, ai.profile.preferredRange, "the profile keeps its own number");
                if (++frame > 300 && kuroe.state is FState.Idle or FState.Crouch && kuroe.opponent.state == FState.Idle)
                    stands.Add(Mathf.Abs(kuroe.opponent.Pos.x - kuroe.Pos.x));
            }, "");
            stands.Sort();
            Assert.That(stands[stands.Count / 2], Is.InRange(1.35f, 2.2f), "her usual distance from a Kage who stands still");
        }

        // ---------------------------------------------------------------------------------------------- Garan
        [Test]
        public void Garan_IsAKarateFighterFirst_AndCutsWithTheCleaverOnceBroken()
        {
            var him = CharacterCatalog.Get(Garan.Id).Clone();
            him.abilities.Clear();
            var played = new[] { new Dictionary<string, int>(), new Dictionary<string, int>() };
            for (int phase = 0; phase < 2; phase++)
            {
                MoveDef last = null;
                int at = 0;
                Fight(phase, 7200, (garan, _) =>
                {
                    var set = (GaranMoves)garan.moves;
                    Assert.AreSame(phase == 0 ? set.hew : set.storm, set.Select(Btn.S, 0, 0, false, garan));
                    var move = garan.IsAttacking ? garan.move : null;
                    if (move != null && move.hits.Count > 0 && (move != last || garan.moveFrame < at))
                        played[phase][move.id] = played[phase].TryGetValue(move.id, out int n) ? n + 1 : 1;
                    last = move;
                    at = garan.moveFrame;
                }, her: him);
            }
            var moves = (GaranMoves)new MoveSets().For(him);
            float Cuts(int phase) => moves.Own.Where(m => m.hits[0].sword && played[phase].ContainsKey(m.id)).Sum(m => played[phase][m.id]) / (float)played[phase].Values.Sum();
            string all = string.Join("\n", played.Select(p => string.Join(", ", p.Select(m => m.Key + " " + m.Value))));
            Assert.Less(Cuts(0), .5f, "mostly fists and feet\n" + all);
            Assert.Greater(Cuts(1), .5f, "mostly the cleaver\n" + all);
            CollectionAssert.DoesNotContain(played[0].Keys, moves.storm.id);
            CollectionAssert.DoesNotContain(played[0].Keys, moves.arc.id);
        }

        [Test]
        public void Garan_NeverBreaksOffACut_SoTheCleaverIsAlwaysPutBack()
        {
            var him = CharacterCatalog.Get(Garan.Id);
            var moves = (GaranMoves)new MoveSets().For(him);
            foreach (var move in moves.Own.Where(m => m.hits[0].sword))
            {
                CollectionAssert.IsEmpty(move.chain, move.id + " leads into another move with the cleaver still in his hands");
                Assert.Greater(move.cancelFrom, move.total, move.id);
                Assert.Less(move.jumpCancelFrom, 0, move.id);
            }
            foreach (var move in him.abilities.Select(a => AbilityCatalog.Get(a).move))
                Assert.IsFalse(move.hits.Any(h => h.sword), move.id + ": his abilities are his hands, his feet and his weight");
        }

        // ---------------------------------------------------------------------------------------------- balance
        [Test, Explicit("Plays a boss's phases one by one against a scripted Kage and prints attacks and damage a minute. Set KAGE_FOE to one id, or to several with commas.")]
        public void Report_EachPhase()
        {
            string ids = Environment.GetEnvironmentVariable("KAGE_FOE") is { Length: > 0 } foe ? foe : Kuroe.Id;
            foreach (string id in ids.Split(','))
            {
                var def = CharacterCatalog.Get(id);
                var phases = BossCatalog.Get(def.bossId).phases;
                Debug.Log(string.Join("\n", phases.Select((p, i) => $"[Phase tempo] {id}, phase {i + 1} \"{p.name}\"\n{FoeMoveSetChecks.Fight(def, FoeMoveSetChecks.Seeds, i).Report()}")));
            }
        }

        [Test, Explicit("Every blow and cast of a foe against its drawing, without the AI: the quick loop while a move is being measured. Set KAGE_FOE to the id.")]
        public void Report_Moves()
        {
            string id = Environment.GetEnvironmentVariable("KAGE_FOE") is { Length: > 0 } foe ? foe.Split(',')[0] : Kuroe.Id;
            var found = FoeMoveSetChecks.Problems(CharacterCatalog.Get(id), out string report, seeds: 0);
            Debug.Log(report + "\n" + string.Join("\n", found));
        }
    }
}
