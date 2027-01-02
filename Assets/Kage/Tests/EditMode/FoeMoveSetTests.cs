using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Kage.Tests
{
    /// <summary>
    /// Foes with a move set of their own (docs/foe-move-sets.md): who gets one, and one <see cref="FoeMoveSetChecks.Check"/> line per foe. The
    /// second half breaks the Ironclad's set in one way at a time, to show that each check sees its fault.
    /// </summary>
    public class FoeMoveSetTests
    {
        // ---------------------------------------------------------------------------------------------- one line per foe
        [Test] public void OrderIronclad_FightsWithMovesOfHisOwn() => FoeMoveSetChecks.Check(OrderIronclad.Id);
        [Test] public void OrderFootman_FightsWithMovesOfHisOwn() => FoeMoveSetChecks.Check(OrderFootman.Id);
        [Test] public void Kuroe_FightsWithMovesOfHerOwn() => FoeMoveSetChecks.Check(Kuroe.Id);
        [Test] public void Garan_FightsWithMovesOfHisOwn() => FoeMoveSetChecks.Check(Garan.Id,
            allowed: ("garan.fallingGate", FoeCheck.Travel, "he comes down in front of Kage wherever he stands, so the ground he covers is his distance and not his drawing's"));
        [Test] public void Hisame_FightsWithMovesOfHerOwn() => FoeMoveSetChecks.Check(Hisame.Id,
            allowed: new[]
        {
            ("hisame.kocho", FoeCheck.Travel, "she comes down behind him wherever he stands, so the ground she covers is his distance and not her drawing's"),
            (CloseQuarters.PassingShower, FoeCheck.Travel, "she comes out behind him wherever he stands, so the ground she covers is his distance and not her drawing's"),
        });
        [Test] public void Shiden_FightsWithMovesOfHisOwn() => FoeMoveSetChecks.Check(Shiden.Id, allowed: new[]
        {
            ("shiden.skyfall", FoeCheck.Travel, "he comes down a spear's length from Kage wherever he stands"),
            ("shiden.vaultingPoint", FoeCheck.Travel, "he comes down a spear's length from Kage wherever he stands"),
        });

        // Act II's six (SAN-214, docs/act2-sprite-moves). An exception that isn't needed fails too: drop it then.
        /// <summary>
        /// A step or a lunge whose feet the clip puts down where the game has them (the `go` or `travel` list of its recipe in Tools/kage_combat/characters has the
        /// same metres): the sheet's own `travel` is only the way of the source's hips, which stay where they are.
        /// </summary>
        const string DrawnSteps = "the clip sets the feet down where the move takes them, and its travel only counts the hips of the source";
        /// <summary>A rush drawn as one long held stride, off the floor: there is no planted foot to slide.</summary>
        const string HeldStride = "one held stride, off the floor, and the game carries it";

        [Test] public void Tsugumi_FightsWithMovesOfHerOwn() => FoeMoveSetChecks.Check(Tsugumi.Id, allowed: new[]
        {
            ("tsugumi.stoop", FoeCheck.Travel, "she falls on the spot where Kage stood, so the ground she covers is his distance and not her drawing's"),
            ("tsugumi.falseAddress.answer", FoeCheck.Travel, "the fall of Stoop, on whoever struck the shut wings"),
            ("tsugumi.overflight", FoeCheck.Travel, "she flies over Kage and comes down behind him wherever he stands"),
            ("tsugumi.deadLetters.dive1", FoeCheck.Travel, "out of sight she goes to the mark under Kage, however far that is"),
            ("tsugumi.deadLetters.dive2", FoeCheck.Travel, "out of sight she goes to the mark under Kage, however far that is"),
            ("tsugumi.deadLetters.dive3", FoeCheck.Travel, "out of sight she goes to the mark under Kage, however far that is"),
            ("tsugumi.dart", FoeCheck.Travel, DrawnSteps),
            ("tsugumi.skim", FoeCheck.Travel, DrawnSteps),
            ("tsugumi.dashCut", FoeCheck.Travel, DrawnSteps),
            ("tsugumi.glassScissor", FoeCheck.Travel, DrawnSteps),
            ("courierStep", FoeCheck.Travel, HeldStride),
            ("tsugumi.undelivered.answer", FoeCheck.Travel, HeldStride),
            ("tsugumi.lunge", FoeCheck.Travel, HeldStride),
            ("tsugumi.risingKnife.sender", FoeCheck.Used, "her answer to a jump: since she presses on (2026-12-29) this Kage never gets to jump at her. TsugumiFightTests has him jump"),
            ("tsugumi.falseAddress", FoeCheck.Cast, "the stance is her shut wings, drawn from the fourth picture on; the clip's strike is the burst that ends it"),
        });
        // Late Moon breaks no Cast: she hangs its lines from a step of the move (SayoAbilities.HangLines), and that check knows only what the move's own data throw or lay.
        [Test] public void Sayo_FightsWithMovesOfHerOwn() => FoeMoveSetChecks.Check(Sayo.Id,
            allowed: new[]
            {
                (SayoAbilities.LateMoon, FoeCheck.Travel, "she crosses 4.8 m in eight frames before the first blow, and is drawn on her spot; the lines she leaves on the way deliver the blows"),
                (SayoAbilities.Fang, FoeCheck.Travel, DrawnSteps),
                (SayoAbilities.Dash, FoeCheck.Travel, DrawnSteps),
                (SayoAbilities.MistSweep, FoeCheck.Travel, DrawnSteps),
                (SayoAbilities.QuietPierce, FoeCheck.Travel, DrawnSteps),
                (SayoAbilities.FallingMoon, FoeCheck.Travel, DrawnSteps),
                (SayoAbilities.WholeFang, FoeCheck.Travel, DrawnSteps),
            });
        [Test] public void Utsushi_FightsWithMovesOfItsOwn() => FoeMoveSetChecks.Check(Utsushi.Id, allowed: new[]
        {
            (UtsushiAbilities.Blink, FoeCheck.Travel, "it is gone and comes out at its mark by Kage, so the ground it covers is his distance and not its drawing's"),
            (UtsushiAbilities.Blink + UtsushiAbilities.Turned, FoeCheck.Travel, "it is gone and comes out at its mark by Kage, so the ground it covers is his distance and not its drawing's"),
            ("utsushi.mirrorThrust", FoeCheck.Travel, DrawnSteps),
            ("utsushi.maskThrust", FoeCheck.Travel, DrawnSteps),
            ("utsushi.backToFront", FoeCheck.Travel, DrawnSteps),
            ("stolenFang", FoeCheck.Travel, DrawnSteps),
            ("utsushi.takenHand.leg", FoeCheck.Used, "it gives back a kick, which this Kage throws too seldom among his last blows. UtsushiMoveSetTests has him kick"),
            ("utsushi.takenHand.fall", FoeCheck.Used, "it gives back a blow from above or a throw, and this Kage hardly has the time for either. UtsushiMoveSetTests has him strike one"),
        });
        [Test] public void Kasane_FightsWithMovesOfHisOwn() => FoeMoveSetChecks.Check(Kasane.Id, allowed: new[]
        {
            (KasaneAbilities.ContraAnswer, FoeCheck.Used, "for a Kage who strikes into the taut chain, which this one learns not to. KasaneFightTests has him do it"),
            (KasaneAbilities.Step, FoeCheck.Travel, "he vaults over Kage and comes down behind him wherever he stands"),
            (KasaneAbilities.Fang, FoeCheck.Travel, DrawnSteps),
            (KasaneAbilities.Closed, FoeCheck.Cast, "his seal opens on the floor while the third cast is still to come, and his heel brings it down long after it: the heel is no blow of the move"),
        });
        [Test] public void Akari_FightsWithMovesOfHerOwn() => FoeMoveSetChecks.Check(Akari.Id, allowed: new[]
        {
            (AkariFight.IronSnapId, FoeCheck.Windup, "she plays it in her first phase alone, where it takes 10.7 frames. Her buttons hold it too, so it is measured here at the demon's pace"),
            (AkariFight.TrappingHandsId, FoeCheck.Windup, "9.8 frames, a fifth of a frame under the ten"),
            (AkariFight.FlyingKneeId, FoeCheck.Travel, HeldStride),
            (AkariFight.FlyingKneeId + ".demon", FoeCheck.Travel, HeldStride),
            (AkariFight.RingRepulseId, FoeCheck.Reach, "the shock ring round her boot is the blow, and goes as far as the boot is drawn"),
            (AkariFight.GoldWhipId, FoeCheck.Reach, "four rings lash out from her hand: the line of them is the blow, and the drawn point is the end of it"),
            (AkariFight.SkyStepVaultId, FoeCheck.Travel | FoeCheck.Reach, "she steps over him and strikes from behind, wherever he stands"),
            (AkariFight.RingNodeBlitzId, FoeCheck.Travel, "she goes through him, three times, and the game carries her"),
            (AkariFight.PrisonFlurryId, FoeCheck.Travel, "in the cage she goes as far as she needs to be a step from him"),
            (AkariFight.SakuraReversalAnswerId, FoeCheck.Travel, "she turns round him, to his other side"),
            (AkariFight.SakuraReversalAnswerId + ".demon", FoeCheck.Travel, "she turns round him, to his other side"),
        });
        [Test] public void HollowWard_FightsWithMovesOfItsOwn() => FoeMoveSetChecks.Check(HollowWard.Id,
            allowed: new[]
            {
                ("ward.lintel", FoeCheck.Used, "its answer to a jump it can still catch: this Kage jumps too seldom in front of it. HollowWardMimicFightTests has him jump"),
                ("ward.wheel", FoeCheck.Cast, "the staff turns light blows aside while it whirls, before the first of its two drawn strikes"),
                ("ward.reach", FoeCheck.Travel, "one lunge that leaves the floor (`ground` in its recipe): the game carries it the metre, and the rear foot is gathered in after it"),
            });
        [Test] public void HollowMimic_FightsWithMovesOfItsOwn() => FoeMoveSetChecks.Check(HollowMimic.Id, chapter: ActTwoRoadStyles.Chapter,
            allowed: ("mimic.chase", FoeCheck.Travel, "it runs him down with the picture of its Stolen Step, which has one stride where the chase takes two"));

        /// <summary>
        /// The tutorial Hollow and the like may share a set, and an echo has that of the one he repeats. Everyone else of the first two acts who names one has a test above. Those of Acts III and IV were measured
        /// over their pictures (docs/act3-sprite-moves, docs/act4-sprite-moves) and are only named here.
        /// </summary>
        [Test]
        public void EveryFoeWithASetOfHisOwn_HasATestHere()
        {
            var tested = new[] { OrderIronclad.Id, OrderFootman.Id, FootmanBoss.Id, HollowShade.Id, HollowTutorial.Id, OrderRunner.Id, OrderShieldbearer.Id, OrderChainthrower.Id, HollowFlicker.Id, HollowHusk.Id, Kuroe.Id, Garan.Id, Hisame.Id, Shiden.Id,
                Tsugumi.Id, Sayo.Id, Utsushi.Id, Kasane.Id, Akari.Id, HollowWard.Id, HollowMimic.Id };
            var later = new[] { OrderGuard.Id, OrderHalberdier.Id, OrderMute.Id, OrderMirror.Id, OrderStalker.Id, OrderPowder.Id, OrderDancer.Id, OrderLamp.Id, OrderBreaker.Id,
                Gonryu.Id, Shizune.Id, Moro.Id, Nagi.Id, Soma.Id, Takashi.Id, CorruptedRem.Id };
            CollectionAssert.AreEquivalent(tested.Concat(later), CharacterCatalog.Ids.Where(id => CharacterCatalog.Get(id) is { moveSet: not null, echoOf: null }));
            foreach (string id in HollowEchoes.Ids)
                Assert.AreSame(CharacterCatalog.Get(HollowEchoes.Original(id)).moveSet, CharacterCatalog.Get(id).moveSet, id + " fights with the moves of the one it repeats");
        }

        // ---------------------------------------------------------------------------------------------- who gets which set
        [Test]
        public void ASetBelongsToTheCharactersWhoNameIt_AndToNobodyElseOfTheFamily()
        {
            var root = new GameObject("Move sets");
            var mode = Physics2D.simulationMode;
            try
            {
                var fight = new FightBuilder(root.transform, 175, manualClock: true);
                Fighter Spawn(string id, int team, Action<CharacterDef> change = null)
                {
                    var def = CharacterCatalog.Get(id).Clone();
                    change?.Invoke(def);
                    return fight.Spawn(def, team, new ScriptedInput());
                }
                var first = Spawn(OrderIronclad.Id, 1);
                var kage = Spawn(KageCharacter.Id, 0, d => { d.weaponId = "onikiri"; d.family = WeaponFamilies.Cleaver; });
                var second = Spawn(OrderIronclad.Id, 1);
                var plain = Spawn(OrderIronclad.Id, 1, d => { d.id = "someone_else"; d.moveSet = null; });
                var rearmed = Spawn(OrderIronclad.Id, 1, d => d.weaponId = "mizuchi");

                Assert.IsInstanceOf<OrderIroncladMoves>(first.moves);
                Assert.AreSame(first.moves, second.moves, "built once a fight");
                Assert.IsInstanceOf<CleaverMoves>(kage.moves, "Kage with a cleaver");
                Assert.IsInstanceOf<CleaverMoves>(plain.moves, "a foe who names no set has the family's");
                Assert.AreNotSame(kage.moves, plain.moves, "and none of what Kage adds to his (KageArts)");
                Assert.IsInstanceOf<SpearMoves>(rearmed.moves, "with a spear in his hands he fights as a spearman");
                first.EquipWeapon("mizuchi");
                first.EquipWeapon("raider_cleaver");
                Assert.AreSame(second.moves, first.moves, "with his own weapon back");
                Assert.AreSame(plain.moves.getUp, first.moves.getUp, "body moves are shared");
                Assert.AreEqual(WeaponFamilies.Cleaver, first.Family.id, "his weapon is still the family's");
            }
            finally
            {
                Object.DestroyImmediate(root);
                GameFeel.ManualClock = null;
                Physics2D.simulationMode = mode;
            }
        }

        [Test]
        public void TwoCharactersWithOneBuilder_ShareASet_AndTheirStatsStayTheirOwn()
        {
            Func<MoveSet, MoveSet> build = family => new OrderIroncladMoves(family);
            var one = new CharacterDef { id = "one", family = WeaponFamilies.Cleaver, moveSet = build };
            var two = new CharacterDef { id = "two", family = WeaponFamilies.Cleaver, moveSet = build, attackRate = .3f };
            var sets = new MoveSets();
            Assert.AreSame(sets.For(one), sets.For(two));
            Assert.AreNotSame(sets.For(one), sets.For(CharacterCatalog.Get(OrderIronclad.Id)), "another builder, another set");
            Assert.AreNotSame(sets.For(one), new MoveSets().For(one), "and another fight");
        }

        // ---------------------------------------------------------------------------------------------- the checks see faults
        static CharacterDef Broken(Action<OrderIroncladMoves> fault)
        {
            var def = CharacterCatalog.Get(OrderIronclad.Id).Clone();
            def.moveSet = family => { var set = new OrderIroncladMoves(family); fault(set); return set; };
            return def;
        }

        static void Finds(Action<OrderIroncladMoves> fault, params string[] messages)
        {
            var found = FoeMoveSetChecks.Problems(Broken(fault), out _, seeds: 0);
            foreach (string message in messages) Assert.IsTrue(found.Any(p => p.Contains(message)), $"'{message}' in:\n" + string.Join("\n", found));
            Assert.AreEqual(messages.Length, found.Count, string.Join("\n", found));
        }

        [Test] public void AMoveNoClipNames_IsFound() => Finds(s => s.swing.id = "ironclad.forgotten", "ironclad.forgotten: no clip of his names it");
        [Test] public void ABlowOnAClipThatNeverStrikes_IsFound() => Finds(s => s.spin.id = "ironclad.wall", "ironclad.wall: strikes, but its clip Block never does");
        [Test] public void ABlowPastItsDrawing_IsFound() => Finds(s => s.ram.Extend(14, .8f).Extend(18, .8f), "ironclad.ram: lands 0.8");
        [Test] public void ABlowShortOfItsDrawing_IsFound() => Finds(s => s.ram.hits[0].bladeTo = .5f, "ironclad.ram: lands 0.5");
        [Test] public void ABlowAtTheWrongHeight_IsFound() => Finds(s => { foreach (var k in s.ram.keys) k.pose.Blade(-22f); }, "below the drawn weapon");
        [Test] public void ALungeItsDrawingDoesNotMake_IsFound() => Finds(s => s.overhead.Travel(20, 28, .6f), "ironclad.overhead: has moved 0.85 m as it strikes");
        [Test] public void AQuickOverhead_IsFound() => Finds(s => s.overhead.hits[0].from = 9, "ironclad.overhead: winds up for 9 frames, fewer than the 14");
        [Test] public void AQuickBlow_IsFound() => Finds(s => s.kick.hits[0].from = 7, "ironclad.kick: winds up for 7 frames, fewer than the 10");
        [Test] public void AnUnblockableWithoutAGlint_IsFound() => Finds(s => s.spin.hits[0].level = HitLevel.Unblockable, "ironclad.spin: can't be guarded, and nothing glints before it");

        [Test]
        public void ADrawingThatStrikesTooEarly_IsFound()
        {
            var set = SpriteFighterTests.Altered(SpriteRoster.Get(OrderIronclad.Id), m => m.clips.First(c => c.id == "cleaver.charge").strikes = new[] { 0 });
            var found = FoeMoveSetChecks.Problems(CharacterCatalog.Get(OrderIronclad.Id), out _, seeds: 0, set: set);
            Assert.IsTrue(found.Any(p => p.Contains("ironclad.spin: cleaver.charge strikes on frame")), string.Join("\n", found));
        }

        [Test]
        public void AMoveTheAiNeverPlays_IsFound()
        {
            // more meter than he can ever have
            var found = FoeMoveSetChecks.Problems(Broken(s => s.rise.meterCost = 500), out _, seeds: 6);
            Assert.IsTrue(found.Any(p => p.StartsWith("ironclad.rise: the AI played it 0 times")), string.Join("\n", found));
        }

        sealed class DeadButton : OrderIroncladMoves
        {
            public DeadButton(MoveSet family) : base(family) { }
            public override MoveDef Select(Btn b, int fwd, int dy, bool air, Fighter self) => base.Select(b, fwd, dy, air, self) is var m && m == overhead ? null : m;
        }

        [Test]
        public void AButtonThatDoesNothing_IsFound()
        {
            var def = CharacterCatalog.Get(OrderIronclad.Id).Clone();
            def.moveSet = family => new DeadButton(family);
            CollectionAssert.AreEqual(new[] { "the shared AI presses S at times, and his set does nothing on it" }, FoeMoveSetChecks.Problems(def, out _, seeds: 0));
        }

        [Test]
        public void AnException_CoversItsMoveOnly_AndMustBeNeeded()
        {
            var def = Broken(s => s.kick.hits[0].from = 7);
            CollectionAssert.IsEmpty(FoeMoveSetChecks.Problems(def, out _, allowed: new[] { ("ironclad.kick", FoeCheck.Windup, "a test") }, seeds: 0));
            var found = FoeMoveSetChecks.Problems(def, out _, allowed: new[] { ("ironclad.kick", FoeCheck.Windup, "a test"), ("ironclad.spin", FoeCheck.Reach, "an old one") }, seeds: 0);
            CollectionAssert.AreEqual(new[] { "ironclad.spin passes Reach now: drop its exception (an old one)" }, found);
        }

        [Test]
        public void AFoeWithNoSet_OrWithDrawingsNobodyLooksAt_IsFound()
        {
            var plain = CharacterCatalog.Get(OrderIronclad.Id).Clone();
            plain.moveSet = null;
            StringAssert.Contains("names no move set", FoeMoveSetChecks.Problems(plain, out _).Single());
            StringAssert.Contains("has a sprite set now", FoeMoveSetChecks.Problems(CharacterCatalog.Get(OrderIronclad.Id), out _, drawn: false, seeds: 0).Single());
        }

        // ---------------------------------------------------------------------------------------------- balance
        [Test, Explicit("Compares a foe's own set with his family's in the same fights. Set KAGE_FOE to his id.")]
        public void Report_OwnSetAgainstTheFamilys()
        {
            string id = Environment.GetEnvironmentVariable("KAGE_FOE") is { Length: > 0 } foe ? foe : OrderIronclad.Id;
            var own = CharacterCatalog.Get(id);
            var family = own.Clone();
            family.moveSet = null;
            Debug.Log($"[Foe tempo] {id}, his family's set\n{FoeMoveSetChecks.Fight(family).Report()}\n[Foe tempo] {id}, his own\n{FoeMoveSetChecks.Fight(own).Report()}");
        }
    }
}
