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

        /// <summary>Raikon plays a shared book (Act II's sub-bosses have sets of their own since SAN-214, and Akari since 2026-12-30). A new phase must not hand it to them afresh, which would clear their cooldowns.</summary>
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
            // her normal moves only, or the abilities leave little room for strings; and she doesn't notice that this Kage only punches, or she stands on guard
            var her = Her.Clone();
            her.abilities.Clear();
            her.oneButtonGuard = 0f;
            var strings = new[] { new HashSet<string>(), new HashSet<string>() };
            for (int phase = 0; phase < 2; phase++)
                Fight(phase, 7200, (kuroe, ai) =>
                {
                    if (ai.LastPattern != null) strings[phase].Add(ai.LastPattern);
                    var set = (KuroeMoves)kuroe.moves;
                    Assert.AreSame(phase == 0 ? set.blot : set.wetBlot, set.Select(Btn.P, -1, 0, false, kuroe));
                }, her: her);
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
        /// <summary>
        /// The owner's rework (2026-12-23): bare hands while the cleaver hangs on his back, and once he has drawn it nothing but cuts and his fists in
        /// the ground. With his whole kit, against a Kage near and far, by the moves he really starts.
        /// </summary>
        [Test]
        public void Garan_FightsBareHandedFirst_AndThenOnlyWithTheCleaverAndTheGround()
        {
            var him = CharacterCatalog.Get(Garan.Id);
            var played = new[] { new Dictionary<string, int>(), new Dictionary<string, int>() };
            for (int phase = 0; phase < 2; phase++)
                foreach (string kage in new[] { "P", "G", "" })
                {
                    MoveDef last = null;
                    int at = 0;
                    Fight(phase, 5400, (garan, _) =>
                    {
                        var move = garan.IsAttacking ? garan.move : null;
                        if (move != null && (move != last || garan.moveFrame < at)) played[phase][move.id] = played[phase].TryGetValue(move.id, out int n) ? n + 1 : 1;
                        last = move;
                        at = garan.moveFrame;
                    }, kage, him);
                }
            string all = string.Join("\n", played.Select(p => string.Join(", ", p.Select(m => m.Key + " " + m.Value))));
            Debug.Log("[Garan] by phase\n" + all);
            var moves = (GaranMoves)new MoveSets().For(him);
            var body = new[] { moves.roll.id, moves.backflip.id, moves.getUp.id, moves.getUpFront.id };
            var storm = moves.OwnWithTheCleaver.Select(m => m.id).Concat(GaranAbilities.Stormbroken).ToList();
            CollectionAssert.IsEmpty(played[1].Keys.Except(storm).Except(body), "a kick, a palm or a hold with the cleaver out\n" + all);
            CollectionAssert.IsEmpty(played[0].Keys.Intersect(storm), "the cleaver before he has drawn it\n" + all);
            int ground = Grounded(moves).Sum(m => played[1].TryGetValue(m.id, out int n) ? n : 0), cuts = played[1].Where(p => storm.Contains(p.Key)).Sum(p => p.Value) - ground;
            Assert.Greater(ground, 5, "the ground\n" + all);
            Assert.Greater(cuts, ground, "and the cleaver more\n" + all);
        }

        static MoveDef[] Grounded(GaranMoves moves) =>
            new[] { moves.faultFist, AbilityCatalog.Get(GaranAbilities.QuakeId).move, AbilityCatalog.Get(GaranAbilities.WalkingFaultsId).move };

        /// <summary>Every button in every direction, and every ability: what each phase could play, whether the AI does or not.</summary>
        [Test]
        public void Garan_HasNoUnarmedButtonLeft_OnceHeIsStormbroken()
        {
            Fight(1, 2, (garan, _) =>
            {
                var set = (GaranMoves)garan.moves;
                Assert.IsTrue(garan.Phases.InStance);
                foreach (var b in new[] { Btn.P, Btn.K, Btn.S })
                    for (int fwd = -1; fwd <= 1; fwd++)
                        for (int dy = -1; dy <= 1; dy++)
                        {
                            var move = set.Select(b, fwd, dy, false, garan);
                            CollectionAssert.Contains(set.OwnWithTheCleaver, move, $"{b} {fwd} {dy}: {move?.id}");
                            Assert.IsTrue(move == set.faultFist || move.hits.All(h => h.points[0] == HitPoint.Blade), move.id);
                            foreach (var next in move.chain.Values) CollectionAssert.Contains(set.OwnWithTheCleaver, next, move.id + " leads into " + next.id);
                        }
                CollectionAssert.IsEmpty(garan.Phases.Current.abilities.Intersect(GaranAbilities.BareHanded));
                foreach (string id in garan.Phases.Current.abilities)
                    CollectionAssert.IsSubsetOf(AbilityCatalog.Get(id).chain ?? Array.Empty<string>(), garan.Phases.Current.abilities, id + " strings into something he no longer does");
            }, her: CharacterCatalog.Get(Garan.Id));
        }

        /// <summary>Between the blow that breaks him and the cleaver in his hands he has nothing to play: no last kick.</summary>
        [Test]
        public void Garan_PlaysNothing_BeforeHeHasDrawnTheCleaver()
        {
            var him = CharacterCatalog.Get(Garan.Id);
            bool broken = false;
            var after = new List<string>();
            Fight(0, 900, (garan, _) =>
            {
                if (!broken && garan.IsAttacking && garan.move.id != "roll") { garan.health = garan.maxHealth * .4f; broken = true; garan.maxHealth = garan.health / .4f; }
                else if (broken) garan.health = garan.maxHealth * .4f;
                if (broken && garan.Phases.Index == 1 && garan.IsAttacking && (after.Count == 0 || after[^1] != garan.move.id)) after.Add(garan.move.id);
            }, her: him);
            int drawn = after.IndexOf("garan.draw");
            Assert.That(drawn, Is.InRange(0, 1), "at most what he was in the middle of comes first: " + string.Join(", ", after));
        }

        /// <summary>His fists in the ground knock Kage down, through the fight's own launch and knock-down, by the fist and by the ground that breaks.</summary>
        [TestCase("garan.faultFist", 1.0f)]
        [TestCase("garan.faultFist", 2.0f)]
        [TestCase(GaranAbilities.QuakeId, .9f)]
        [TestCase(GaranAbilities.QuakeId, 2.1f)]
        [TestCase(GaranAbilities.WalkingFaultsId, 1.1f)]
        [TestCase(GaranAbilities.WalkingFaultsId, 3.0f)]
        public void Garans_GroundBlows_KnockKageDown(string id, float apart)
        {
            var root = new GameObject("Garan and the ground");
            var mode = Physics2D.simulationMode;
            try
            {
                var b = new FightBuilder(root.transform, 184, manualClock: true);
                b.AddGround();
                var kage = b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, new ScriptedInput());
                var garan = b.Spawn(CharacterCatalog.Get(Garan.Id), 1, new ScriptedInput());
                b.Build().Begin();
                kage.ResetForRound(-apart / 2, 1f);
                garan.ResetForRound(apart / 2, -1f);
                kage.BeginFight();
                garan.BeginFight();
                garan.Phases.JumpTo(1);
                b.Loop.StepHeadless();
                var move = id == "garan.faultFist" ? ((GaranMoves)garan.moves).faultFist : AbilityCatalog.Get(id).move;
                garan.StartMove(move);
                bool launched = false, down = false;
                float health = kage.health;
                for (int i = 0; i < move.total + 90; i++)
                {
                    b.Loop.StepHeadless();
                    launched |= kage.state == FState.Launched;
                    down |= kage.state == FState.Down;
                }
                Assert.Less(kage.health, health, "it lands");
                Assert.IsTrue(launched && down, $"launched {launched}, down {down}");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
                GameFeel.ManualClock = null;
                Physics2D.simulationMode = mode;
            }
        }

        // ---------------------------------------------------------------------------------------------- hazards
        /// <summary>
        /// A shock is the blow meeting the ground. A sub-boss who is knocked out of the move first (a parry, a launch) never lands that blow, and the
        /// ground used to break open under Kage all the same.
        /// </summary>
        [TestCase(Garan.Id, GaranAbilities.StormFistId)]
        [TestCase(Garan.Id, GaranAbilities.ShikoStompId)]
        [TestCase(Garan.Id, GaranAbilities.QuakeId)]
        [TestCase(Shiden.Id, ShidenAbilities.VanguardBreakId)]
        [TestCase(Shiden.Id, ShidenAbilities.SkyfallId)]
        public void AShock_NeverComes_WhenItsOwnerIsKnockedOutOfTheMove(string id, string ability)
        {
            var root = new GameObject("A broken move");
            var mode = Physics2D.simulationMode;
            try
            {
                var b = new FightBuilder(root.transform, 184, manualClock: true);
                b.AddGround();
                b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, new ScriptedInput()).ResetForRound(-1f, 1f);
                var boss = b.Spawn(CharacterCatalog.Get(id), 1, new ScriptedInput());
                var context = b.Build();
                context.Begin();
                boss.ResetForRound(1f, -1f);
                boss.BeginFight();
                b.Loop.StepHeadless();
                var move = AbilityCatalog.Get(ability).move;
                foreach (bool broken in new[] { false, true })
                {
                    boss.ResetForRound(1f, -1f);
                    boss.BeginFight();
                    boss.StartMove(move);
                    bool laid = false, struck = false;
                    for (int i = 0; i < move.total + 30; i++)
                    {
                        b.Loop.StepHeadless();
                        var shock = context.Hazards.FirstOrDefault(h => h.Owner == boss);
                        laid |= shock != null;
                        struck |= shock != null && shock.Struck;
                        if (broken && laid && boss.move == move && boss.moveFrame == move.hazardFrame + 4) boss.StartMove(boss.moves.getUp);
                    }
                    Assert.IsTrue(laid, "marked");
                    Assert.AreEqual(!broken, struck, broken ? "nothing behind it" : "with the blow");
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
                GameFeel.ManualClock = null;
                Physics2D.simulationMode = mode;
            }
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

        [Test, Explicit("Every blow and cast of a foe against its drawing, without the AI: the quick loop while a move is being measured. Set KAGE_FOE to the id, " +
            "or to several with commas. KAGE_DRAFTS is a folder of manifests (kuroe.json) to measure instead of the exported ones, from drafts nobody has packed yet.")]
        public void Report_Moves()
        {
            string ids = Environment.GetEnvironmentVariable("KAGE_FOE") is { Length: > 0 } foe ? foe : Kuroe.Id;
            foreach (string id in ids.Split(','))
            {
                string draft = Environment.GetEnvironmentVariable("KAGE_DRAFTS") is { Length: > 0 } folder ? System.IO.Path.Combine(folder, id + ".json") : null;
                var found = FoeMoveSetChecks.Problems(CharacterCatalog.Get(id), out string report, seeds: 0, set: draft == null ? null : Draft(draft));
                Debug.Log(report + "\n[Foe problems] " + id + "\n" + string.Join("\n", found));
            }
        }

        /// <summary>A set with the timing and the points of a manifest, and one white pixel for every drawing.</summary>
        static Kage.CombatLab.SpriteFighterSet Draft(string manifest)
        {
            string json = System.IO.File.ReadAllText(manifest);
            var set = ScriptableObject.CreateInstance<Kage.CombatLab.SpriteFighterSet>();
            set.timing = new TextAsset(json);
            set.sprites = JsonUtility.FromJson<Kage.CombatLab.SpriteManifest>(json).clips.SelectMany(clip => clip.images.Select((_, i) =>
            {
                var pixel = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), Vector2.one / 2, 150f);
                pixel.name = $"{clip.id}_{i:D2}";
                return pixel;
            })).ToArray();
            return set;
        }
    }
}
