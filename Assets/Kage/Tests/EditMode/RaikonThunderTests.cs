using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// Raikon's thunder pass (docs/raikon-ascendant-vfx.md): the boss strings (<see cref="AbilityDef.chain"/>) and the AI that follows them, the phase
    /// weights of his kit, and the storm's per-phase state (<see cref="RaikonStorm.Phase"/>, <see cref="RaikonAura"/>, <see cref="RaikonSkyStorm"/>).
    /// The effects themselves draw nothing headless; their look is the screenshot fixture's.
    /// </summary>
    public class RaikonThunderTests
    {
        sealed class StandStill : IInputSource
        {
            public void Sample() { }
            public FrameInput Poll(Fighter self) => default;
        }

        GameObject _root;
        SimulationMode2D _simMode;
        readonly List<(AbilityDef a, System.Func<Fighter, float> chance, float whiff)> _restore = new();

        [SetUp]
        public void SetUp() { _simMode = Physics2D.simulationMode; CharacterCatalog.Get(Raikon.Id); }

        [TearDown]
        public void TearDown()
        {
            foreach (var (a, chance, whiff) in _restore) { a.chainChance = chance; a.whiffChainMul = whiff; }
            _restore.Clear();
            if (_root != null) Object.DestroyImmediate(_root);
            _root = null;
            GameFeel.ManualClock = null;
            Physics2D.simulationMode = _simMode;
        }

        (FightLoop loop, FightContext ctx, Fighter kage, Fighter raikon) Fight(float kageX, float raikonX, IInputSource raikonIn)
        {
            _root = new GameObject("RaikonThunder");
            var b = new FightBuilder(_root.transform, 4242, manualClock: true);
            b.AddGround();
            var kage = b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, new StandStill());
            var raikon = b.Spawn(CharacterCatalog.Get(Raikon.Id), 1, raikonIn);
            var ctx = b.Build();
            ctx.Begin();
            float toRaikon = Mathf.Sign(raikonX - kageX);
            kage.ResetForRound(kageX, toRaikon); kage.BeginFight();
            raikon.ResetForRound(raikonX, -toRaikon); raikon.BeginFight();
            b.Loop.StepHeadless();
            return (b.Loop, ctx, kage, raikon);
        }

        static void Run(FightLoop loop, int frames, System.Action each = null)
        {
            for (int i = 0; i < frames; i++) { loop.StepHeadless(); each?.Invoke(); }
        }

        // ================================================================ data

        [Test]
        public void ChargePulsesPlayAudioOnTheFirstFrameOfEachRun()
        {
            var move = RaikonAscendant.FinalOverload;
            var blade = move.cues.Where(c => c.cue == RaikonAscendant.BladeChargeCue).OrderBy(c => c.frame).ToArray();
            Assert.Greater(blade.Length, 1);
            Assert.IsTrue(blade[0].sound);
            Assert.IsFalse(blade.Skip(1).Any(c => c.sound));
            CollectionAssert.AreEqual(new[] { 2, 84 }, move.cues
                .Where(c => c.cue == RaikonAscendant.AuraCue && c.sound).Select(c => c.frame));
            Assert.IsTrue(move.cues.Single(c => c.cue == RaikonAscendant.FinisherCue).sound);
            Assert.IsFalse(move.cues.Single(c => c.cue == RaikonAscendant.DimCue).sound);
            CollectionAssert.AreEqual(new[] { 0 }, move.cues
                .Where(c => c.cue == RaikonAscendant.InwardCue && c.sound).Select(c => c.frame));
            CollectionAssert.AreEqual(new[] { 18 }, RaikonAscendant.FulminationDragStorm.cues
                .Where(c => c.cue == RaikonAscendant.RoosterCue && c.sound).Select(c => c.frame));
            foreach (var m in new[] { RaikonAscendant.StormKindling, RaikonAscendant.ThunderStep, RaikonAscendant.StaticPalm, RaikonAscendant.RaikoThrust })
                Assert.IsFalse(m.cues.Any(c => c.cue == RaikonAscendant.BladeChargeCue && c.sound), m.id);
        }

        [Test]
        public void PureSamuraiHasNoElectricChargeBlinkSliceOrSlam()
        {
            var (_, _, _, f) = Fight(-2, 2, new StandStill());
            string Sound(string cue) => RaikonAscendant.PhaseSound(cue, f);
            Assert.IsNull(Sound(RaikonAscendant.BladeChargeCue));
            Assert.IsNull(Sound(RaikonAscendant.BladeArcCue));
            Assert.IsNull(Sound(RaikonAscendant.GhostCue));
            Assert.AreEqual("boss_raikon_blade_static", Sound(RaikonAscendant.BladeStaticCue));
            Assert.AreEqual("boss_raikon_needle", Sound(RaikonAscendant.IaiSliceCue));
            Assert.AreEqual("boss_raikon_needle", Sound(RaikonAscendant.NeedleCue));
            Assert.AreEqual("boss_raikon_slam_stone", Sound(RaikonAscendant.SlamCue));
            RaikonStorm.Enter(f, 1);
            Assert.AreEqual("boss_raikon_charge_blade", Sound(RaikonAbilities.BladeChargeCue));
            Assert.AreEqual("boss_raikon_blink", Sound(RaikonAscendant.GhostCue));
            Assert.AreEqual("boss_raikon_arc_slice", Sound(RaikonAscendant.IaiSliceCue));
            Assert.AreEqual("boss_raikon_slam_fissure", Sound(RaikonAscendant.SlamCue));
        }

        [Test]
        public void HiddenBladeNeverChargesEvenInTheStorm()
        {
            var (_, _, _, f) = Fight(-2, 2, new StandStill());
            RaikonStorm.Enter(f, 2);
            f.state = FState.Attack;
            foreach (var (move, frame) in new[] { (RaikonAscendant.SheatheCrossStorm, 12),
                (RaikonAscendant.ArcAnchor, RaikonAscendant.AnchorThrowFrame), (RaikonAscendant.ZenithGuillotine, 20) })
            {
                f.move = move;
                f.moveFrame = frame;
                Assert.IsTrue(RaikonAscendant.BladeHidden(f), move.id);
                Assert.IsNull(RaikonAscendant.PhaseSound(RaikonAscendant.BladeChargeCue, f), move.id);
                Assert.IsNull(RaikonAscendant.PhaseSound(RaikonAscendant.BladeArcCue, f), move.id);
            }
        }

        [Test]
        public void OnlyVisibleStormBladeWindowsUseTheElectricSwing()
        {
            var (_, _, _, f) = Fight(-2, 2, new StandStill());
            var cut = RaikonAscendant.KesaGiri.hits[0];
            Assert.AreEqual("swing_cleaver_light", f.SwingKey(cut));
            RaikonStorm.Enter(f, 1);
            Assert.AreEqual("boss_raikon_swing", f.SwingKey(cut));
            foreach (var m in new[] { RaikonAscendant.PommelKick, RaikonAscendant.RaijinCoil,
                RaikonAscendant.StaticPalm, RaikonAscendant.AscendantRush, RaikonAscendant.ThunderStep })
                foreach (var w in m.hits.Where(w => !w.sword))
                    StringAssert.StartsWith("swing_fist_", f.SwingKey(w), m.id);
            foreach (var m in new[] { RaikonAscendant.ZenithGuillotine, RaikonAscendant.GaleSever, RaikonAscendant.GaleSeverStorm })
            {
                f.move = m;
                Assert.IsNull(f.SwingKey(m.hits[0]), m.id);
            }
            f.move = RaikonAscendant.FinalOverload;
            Assert.IsNull(f.SwingKey(f.move.hits[0]), "leave space for the stop before release");
            Assert.AreEqual("boss_raikon_swing", f.SwingKey(f.move.hits[1]));
        }

        // EffectCues.Play skips presentation in Edit Mode. Exercise the registered players directly,
        // as SubBossStrippedVfxTests does, and check the actual voices from the fighter's bank.
        [TestCase(RaikonAscendant.BladeChargeCue, 0)]
        [TestCase(RaikonAscendant.BladeChargeCue, 1, "charge_blade")]
        [TestCase(RaikonAscendant.BladeStaticCue, 0, "blade_static")]
        [TestCase(RaikonAscendant.SlamCue, 0, "slam_stone")]
        [TestCase(RaikonAscendant.SlamCue, 2, "slam_fissure")]
        [TestCase(RaikonAscendant.SteelSayaCue, 0, "tell_steel", "saya")]
        [TestCase(RaikonAscendant.DrawArcCue, 0, "draw")]
        [TestCase(RaikonAscendant.DrawArcReverseCue, 0, "draw")]
        [TestCase(RaikonAscendant.FeintSmearCue, 0, "air_shear")]
        [TestCase(RaikonAscendant.NeedleCue, 0, "needle")]
        [TestCase(RaikonAscendant.PlantShockCue, 1, "plant")]
        [TestCase(RaikonAscendant.BladeIgniteCue, 1, "thunder_strike", "ignite")]
        [TestCase(RaikonAscendant.SpiralBurstCue, 2, "ascension")]
        [TestCase(RaikonAscendant.BootStaticCue, 1, "boot_static")]
        [TestCase(RaikonAscendant.FootArcCue, 2, "kick_arc")]
        [TestCase(RaikonAscendant.RoosterCue, 1, "drag")]
        [TestCase(RaikonAscendant.GougePillarCue, 2, "pillar")]
        [TestCase(RaikonAscendant.VacuumBladeCue, 1, "air_shear")]
        [TestCase(RaikonAscendant.LowCrescentCue, 1, "gale_low")]
        [TestCase(RaikonAscendant.XCrescentCue, 2, "gale_cross")]
        [TestCase(RaikonAscendant.ResidueCue, 2, "residue")]
        [TestCase(RaikonAscendant.DecoyPopCue, 2, "decoy_pop")]
        [TestCase(RaikonAscendant.ZenithColumnCue, 2, "zenith_rise")]
        [TestCase(RaikonAscendant.MeteorCue, 2, "meteor")]
        [TestCase(RaikonAscendant.DimCue, 3)]
        [TestCase(RaikonAscendant.InwardCue, 3, "overload_pull")]
        public void RegisteredCuePlaysOnlyItsOwnClipsUnlessMuted(string cue, int phase, params string[] keys)
        {
            const BindingFlags hidden = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic;
            var previous = Vfx.I;
            bool enabled = KageAudio.SfxOn;
            try
            {
                var (_, ctx, _, f) = Fight(-2, 2, new StandStill());
                RaikonStorm.Enter(f, phase);
                RaikonAscendant.RegisterCues();
                RaikonAbilities.RegisterCues(); // either registration order must respect the phase
                var players = (Dictionary<string, CuePlayer>)typeof(EffectCues).GetField("Players", hidden).GetValue(null);
                KageAudio.SfxOn = true;
                ctx.Audio = _root.AddComponent<KageAudio>();
                typeof(KageAudio).GetMethod("Awake", hidden).Invoke(ctx.Audio, null);
                Vfx.I = null;
                if (cue is RaikonAscendant.BladeIgniteCue or RaikonAscendant.MeteorCue or RaikonAscendant.SpiralBurstCue)
                    typeof(Vfx).GetMethod("Awake", hidden).Invoke(_root.AddComponent<Vfx>(), null);
                var sources = _root.GetComponents<AudioSource>();
                var args = new CueArgs { owner = f, muteSound = true, scale = 1f };
                players[cue](f.Pos, args);
                Assert.IsFalse(sources.Any(s => !s.loop && s.clip != null), "muted cue");
                args.muteSound = false;
                players[cue](f.Pos, args);
                var voices = sources.Where(s => !s.loop && s.clip != null).ToArray();
                CollectionAssert.AreEquivalent(keys.Select(k => "boss_raikon_" + k),
                    voices.Select(s => KageAudio.KeyOf(s.clip.name)), cue);
                if (cue is RaikonAscendant.SpiralBurstCue or RaikonAscendant.InwardCue or RaikonAscendant.MeteorCue)
                    Assert.AreEqual(1f, voices.Single().pitch, .001f, "frame-locked");
            }
            finally
            {
                Vfx.I = previous;
                KageAudio.SfxOn = enabled;
            }
        }

        [Test]
        public void DecoyAndResidueSoundOnceAtTheirHazardPositions()
        {
            RaikonAscendant.RegisterCues();
            var decoy = RaikonAscendant.DecoyPop;
            Assert.AreEqual(14, decoy.telegraphFrames);
            Assert.IsNull(decoy.telegraphCue);
            Assert.AreEqual(RaikonAscendant.DecoyPopCue, decoy.strikeCue);
            Assert.IsTrue(EffectCues.IsRegistered(decoy.strikeCue));
            Assert.AreEqual(RaikonAscendant.ResidueCue, RaikonAscendant.StaticResidue.telegraphCue);
            Assert.IsNull(RaikonAscendant.StaticResidue.strikeCue);
        }

        [Test]
        public void Every_string_links_his_own_abilities_and_never_an_escape_or_itself()
        {
            var def = CharacterCatalog.Get(Raikon.Id);
            Assert.IsNotEmpty(RaikonAscendant.Strings);
            foreach (var (from, next) in RaikonAscendant.Strings)
            {
                var a = AbilityCatalog.Get(from);
                Assert.IsNotNull(a, from);
                CollectionAssert.AreEqual(next, a.chain, from + " carries its string");
                Assert.IsNotNull(a.chainChance, from);
                Assert.IsNotNull(a.chainBeat, from);
                foreach (var id in next)
                {
                    Assert.IsTrue(def.abilities.Contains(id), $"{from} → {id}: one of his slots");
                    Assert.AreNotEqual(from, id, "no string repeats its own ability");
                    if (!AbilityCatalog.Get(id).pushAway) Assert.AreEqual(0, AbilityCatalog.Get(id).escapeAfterHits, $"{from} → {id}: the escape is never chained into");
                    // a reaction is chained only after a move that makes its situation (Fulmination Drag's launch → the anti-air); the AI still checks
                    // the reaction's own situation before it takes the string (AIInputSource.ChainStep asks AbilityDef.when)
                    if (AbilityCatalog.Get(id).reactive)
                        Assert.IsTrue(a.move.hits.Any(w => w.launch), $"{from} → {id}: a reaction follows only a launcher, and waits for its own situation");
                }
            }
            Assert.AreEqual(RaikonAscendant.Strings.Length, RaikonAscendant.Strings.Select(s => s.from).Distinct().Count(), "one string per ability");
        }

        [Test]
        public void Every_phase_has_a_string_it_can_follow_with_its_own_abilities()
        {
            var b = RaikonAscendant.Boss();
            foreach (var p in b.phases)
            {
                bool any = RaikonAscendant.Strings.Any(s => p.abilities.Contains(s.from) && s.next.Any(n => p.abilities.Contains(n)));
                Assert.IsTrue(any, p.name + " has a string");
            }
            // phase 1's own: the push kick throws Kage out to the iaijutsu's range
            var kick = AbilityCatalog.Get(RaikonAscendant.PommelKickId);
            Assert.AreEqual(RaikonAscendant.CrimsonFlashId, kick.chain[0]);
        }

        [Test]
        public void The_strings_come_faster_and_more_often_each_phase()
        {
            var (_, _, _, raikon) = Fight(-1.5f, 1.5f, new StandStill());
            float lastChance = -1f;
            int lastBeat = int.MaxValue;
            for (int phase = 0; phase < 4; phase++)
            {
                raikon.health = raikon.maxHealth * new[] { 1f, 0.6f, 0.25f, 0.1f }[phase];
                raikon.Phases.Tick();
                Assert.AreEqual(phase, RaikonAscendant.PhaseOf(raikon));
                float c = RaikonAscendant.ChainChance(raikon);
                int beat = RaikonAscendant.ChainBeat(raikon);
                Assert.Greater(c, lastChance, "phase " + phase);
                Assert.Less(beat, lastBeat, "phase " + phase);
                Assert.LessOrEqual(c, 1f);
                Assert.GreaterOrEqual(beat, 1);
                lastChance = c; lastBeat = beat;
            }
        }

        [Test]
        public void A_phase_weights_its_own_new_abilities_up()
        {
            // the expansion's moves are featured in their phase, and so are his close abilities (RaikonAscendant.CloseQuarters.cs)
            // the move set's four are featured like the expansion's (RaikonAscendant.MoveSet.cs)
            float Featured(string id) => (System.Array.IndexOf(RaikonAscendant.ExpansionIds, id) >= 0 || System.Array.IndexOf(RaikonAscendant.MoveSetIds, id) >= 0 ? RaikonAscendant.ExpansionWeight : 1f)
                * (System.Array.IndexOf(RaikonAscendant.CloseQuartersIds, id) >= 0 ? RaikonAscendant.CloseQuartersWeight : 1f);
            foreach (var id in RaikonAscendant.Phase1) Assert.AreEqual(Featured(id), AbilityCatalog.Get(id).weight, id);
            foreach (var id in RaikonAscendant.Phase2Adds) Assert.AreEqual(RaikonAscendant.Phase2Weight * Featured(id), AbilityCatalog.Get(id).weight, 1e-5f, id);
            foreach (var id in RaikonAscendant.Phase3Adds) Assert.AreEqual(RaikonAscendant.Phase3Weight * Featured(id), AbilityCatalog.Get(id).weight, 1e-5f, id);
            Assert.Greater(RaikonAscendant.ExpansionWeight, 1f, "the expansion's moves are featured in their phase");
            Assert.Greater(RaikonAscendant.Phase3Weight, RaikonAscendant.Phase2Weight);
            Assert.Greater(RaikonAscendant.Phase2Weight, 1f);
        }

        [Test]
        public void The_thunder_cues_are_registered_once_each()
        {
            RaikonAscendant.RegisterCues();
            Assert.AreEqual(RaikonAscendant.CueIds.Length, RaikonAscendant.CueIds.Distinct().Count(), "no cue id twice");
            foreach (var id in new[] { RaikonAscendant.GatherKindleCue, RaikonAscendant.GatherAscendCue, RaikonAscendant.GatherOverloadCue, RaikonAscendant.SlamCue })
            {
                Assert.Contains(id, RaikonAscendant.CueIds);
                Assert.IsTrue(EffectCues.IsRegistered(id), id);
            }
            // each phase shift gathers its cloud before its bolt, and the slams carry the slam's thunder
            Assert.IsTrue(RaikonAscendant.StormKindling.cues.Any(c => c.cue == RaikonAscendant.GatherKindleCue && c.frame < RaikonAscendant.StormKindling.cues.First(k => k.cue == RaikonAscendant.BladeIgniteCue).frame));
            Assert.IsTrue(RaikonAscendant.Ascension.cues.Any(c => c.cue == RaikonAscendant.GatherAscendCue));
            Assert.IsTrue(RaikonAscendant.FinalOverload.cues.Any(c => c.cue == RaikonAscendant.GatherOverloadCue && c.frame == 0));
            foreach (var m in new[] { RaikonAscendant.KesaGiri, RaikonAscendant.KesaGiriStorm, RaikonAscendant.RaijinArc, RaikonAscendant.AscendantRush, RaikonAscendant.BlinkFlurry3, RaikonAscendant.FinalOverload })
                Assert.IsTrue(m.cues.Any(c => c.cue == RaikonAscendant.SlamCue), m.id + " slams with thunder");
        }

        [Test]
        public void The_gather_times_end_on_the_bolts_they_announce()
        {
            int ignite = RaikonAscendant.StormKindling.cues.First(c => c.cue == RaikonAscendant.BladeIgniteCue).frame;
            int kindle = RaikonAscendant.StormKindling.cues.First(c => c.cue == RaikonAscendant.GatherKindleCue).frame;
            Assert.AreEqual(ignite - kindle, Mathf.RoundToInt(RaikonAscendant.KindleGather * 60f), "Storm Kindling's cloud is whole when the bolt strikes the blade");
            int burst = RaikonAscendant.Ascension.hazard != null ? RaikonAscendant.Ascension.hazardFrame : 20;
            int ascend = RaikonAscendant.Ascension.cues.First(c => c.cue == RaikonAscendant.GatherAscendCue).frame;
            Assert.AreEqual(burst - ascend, Mathf.RoundToInt(RaikonAscendant.AscendGather * 60f), "Ascension's cloud is whole when the burst breaks it");
            int release = RaikonAscendant.FinalOverload.cues.First(c => c.cue == RaikonAscendant.ReleaseCue).frame;
            Assert.AreEqual(release, Mathf.RoundToInt(RaikonAscendant.OverloadGather * 60f), "the Overload's cloud is whole at the release");
        }

        // ================================================================ the storm's state

        [Test]
        public void Each_phase_sets_the_storm_the_aura_and_the_sky_to_its_level()
        {
            var (loop, _, kage, raikon) = Fight(-1.5f, 1.5f, new StandStill());
            var storm = raikon.GetComponent<RaikonStorm>();
            Assert.AreEqual(0, storm.Phase);
            Assert.AreEqual(0, raikon.GetComponent<RaikonAura>().Level, "the aura is on from the first phase");
            Assert.AreEqual(0, raikon.GetComponent<RaikonSkyStorm>().Level, "and the storm in the backdrop");
            float[] at = { 0.6f, 0.25f, 0.1f };
            for (int i = 0; i < at.Length; i++)
            {
                kage.health = kage.maxHealth;
                raikon.health = raikon.maxHealth * at[i];
                Run(loop, 2);
                Assert.AreEqual(i + 1, raikon.Phases.Index);
                Assert.AreEqual(i + 1, storm.Phase);
                Assert.AreEqual(Mathf.Min(i + 1, 2), storm.Level, "the blade static stops at its top level");
                Assert.AreEqual(i + 1, raikon.GetComponent<RaikonAura>().Level);
                Assert.AreEqual(i + 1, raikon.GetComponent<RaikonSkyStorm>().Level);
                Assert.AreEqual(i + 1, RaikonStorm.PowerOf(raikon));
                Run(loop, 230, () => kage.health = kage.maxHealth);         // the entry move plays out
            }
        }

        // ================================================================ the AI follows a string

        [Test]
        public void The_AI_goes_from_the_push_kick_straight_into_Crimson_Flash_on_the_strings_beat()
        {
            var ai = new AIInputSource();
            var (loop, _, kage, raikon) = Fight(-1.5f, 2.0f, ai);           // the kick whiffs: it ends ~3.1 m off, in the iaijutsu's band
            Assert.IsNotNull(ai.profile, "Raikon decides with the boss profile");
            var kick = AbilityCatalog.Get(RaikonAscendant.PommelKickId);
            _restore.Add((kick, kick.chainChance, kick.whiffChainMul));
            kick.whiffChainMul = 1f;
            kick.chainChance = _ => 1f;                                       // follow it every time, for the test
            raikon.QueueForcedMove(RaikonAscendant.PommelKick);
            Run(loop, 2, () => kage.health = kage.maxHealth);
            Assert.AreEqual(RaikonAscendant.PommelKick, raikon.move, "the kick runs");

            int endedAt = -1, flashAt = -1;
            for (int f = 0; f < 200 && flashAt < 0; f++)
            {
                Run(loop, 1, () => kage.health = kage.maxHealth);
                if (endedAt < 0 && raikon.move != RaikonAscendant.PommelKick) endedAt = f;
                if (raikon.IsAttacking && (raikon.move == RaikonAscendant.CrimsonFlash || raikon.move == RaikonAscendant.CrimsonFlashStorm)) flashAt = f;
                else if (endedAt >= 0 && raikon.IsAttacking && raikon.move != RaikonAscendant.PommelKick)
                    Assert.Fail($"went into {raikon.move.id} instead (distance {Mathf.Abs(kage.Pos.x - raikon.Pos.x):0.00} m)");
            }
            Assert.GreaterOrEqual(flashAt, 0, $"Crimson Flash followed the kick (distance {Mathf.Abs(kage.Pos.x - raikon.Pos.x):0.00} m)");
            int beat = RaikonAscendant.ChainBeat(raikon);
            if (BossTuning.Current.whiffOpenings) beat = Mathf.Max(beat, BossTuning.Current.whiffBeat);
            Assert.GreaterOrEqual(flashAt - endedAt, beat, "after the string's beat");
            Assert.LessOrEqual(flashAt - endedAt, beat + 4, "and straight after it");
        }
    }
}
