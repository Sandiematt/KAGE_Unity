using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// The combat swarm's move set for Raikon (RaikonAscendant.MoveSet.cs, 2026-12-21): Kabuto-Wari (phase 1, the turtle's answer), Thunderlight Thrust
    /// (phase 2, the run's answer), Raijin Coil (phase 2, close quarters) and Thunder Procession (phase 3, the storm down a lane). Their data (slots, phases,
    /// weights, strings), frames and damage against the kit, the three-colour telegraph, the situations the two reactions read, and headless fights on a
    /// manual clock: the guard break and the rise, the whiff, the spear's reach, the coil's ring, the procession's single bolt, and the AI answering a
    /// turtle. Also the reverse draw of Sheathe Cross (fixed in the same pass), whose blade now cuts in front of him.
    /// </summary>
    public class RaikonMoveSetTests
    {
        sealed class StandStill : IInputSource
        {
            public void Sample() { }
            public FrameInput Poll(Fighter self) => default;
        }

        GameObject _root;
        SimulationMode2D _simMode;

        [SetUp]
        public void SetUp() { _simMode = Physics2D.simulationMode; CharacterCatalog.Get(Raikon.Id); }

        [TearDown]
        public void TearDown()
        {
            if (_root != null) Object.DestroyImmediate(_root);
            _root = null;
            GameFeel.ManualClock = null;
            Physics2D.simulationMode = _simMode;
        }

        (FightLoop loop, FightContext ctx, Fighter kage, Fighter raikon) Fight(float kageX, float raikonX, IInputSource kageIn = null, IInputSource raikonIn = null)
        {
            if (_root != null) Object.DestroyImmediate(_root);
            _root = new GameObject("RaikonMoveSet");
            var b = new FightBuilder(_root.transform, 4242, manualClock: true);
            b.AddGround();
            var kage = b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, kageIn ?? new StandStill());
            var raikon = b.Spawn(CharacterCatalog.Get(Raikon.Id), 1, raikonIn ?? new StandStill());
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

        static MoveDef[] NewMoves => new[]
        {
            RaikonAscendant.KabutoWari, RaikonAscendant.KabutoRise, RaikonAscendant.RaikoThrust, RaikonAscendant.RaijinCoil, RaikonAscendant.ThunderProcession,
        };

        /// <summary>Every hazard a move lays: (frame laid, def).</summary>
        static IEnumerable<(int frame, HazardDef def)> HazardsOf(MoveDef m)
        {
            if (m.hazard != null) yield return (m.hazardFrame, m.hazard);
            foreach (var h in m.extraHazards) yield return (h.frame, h.def);
        }

        // ================================================================ data

        [Test]
        public void The_four_moves_are_registered_and_their_phases_enable_them()
        {
            var d = Raikon.Def();
            CollectionAssert.AreEqual(new[] { "kabutoWari", "raikoThrust", "raijinCoil", "thunderProcession" }, RaikonAscendant.MoveSetIds);
            foreach (var id in RaikonAscendant.MoveSetIds)
            {
                var a = AbilityCatalog.Get(id);
                Assert.IsNotNull(a, id);
                Assert.IsNotNull(a.move, id + " has a move");
                Assert.Greater(a.cooldownFrames, 0, id + " cools down");
                Assert.Contains(id, d.abilities, id + " is one of his slots");
                Assert.Contains(id, RaikonAscendant.AllIds.ToList());
            }
            Assert.Contains(RaikonAscendant.KabutoWariId, RaikonAscendant.Phase1);
            Assert.Contains(RaikonAscendant.RaikoThrustId, RaikonAscendant.Phase2Adds);
            Assert.Contains(RaikonAscendant.RaijinCoilId, RaikonAscendant.Phase2Adds);
            Assert.Contains(RaikonAscendant.ThunderProcessionId, RaikonAscendant.Phase3Adds);

            var b = RaikonAscendant.Boss();
            string[] P(int i) => b.phases[i].abilities;
            Assert.Contains(RaikonAscendant.KabutoWariId, P(0));
            foreach (var later in new[] { RaikonAscendant.RaikoThrustId, RaikonAscendant.RaijinCoilId, RaikonAscendant.ThunderProcessionId })
                CollectionAssert.DoesNotContain(P(0), later, later + " waits for the storm");
            foreach (var id in new[] { RaikonAscendant.KabutoWariId, RaikonAscendant.RaikoThrustId, RaikonAscendant.RaijinCoilId })
                Assert.Contains(id, P(1));
            CollectionAssert.DoesNotContain(P(1), RaikonAscendant.ThunderProcessionId, "the sky is phase 3's");
            for (int i = 2; i < 4; i++)
                foreach (var id in RaikonAscendant.MoveSetIds) Assert.Contains(id, P(i), $"{b.phases[i].name} inherits {id}");
            Assert.IsTrue(b.phases.All(p => p.showWholeKit), "every phase plays every ability it enables, the new ones too");

            Assert.IsTrue(AbilityCatalog.Get(RaikonAscendant.KabutoWariId).reactive, "Kabuto-Wari answers a turtle the moment it happens");
            Assert.IsTrue(AbilityCatalog.Get(RaikonAscendant.RaikoThrustId).reactive, "the thrust answers a run the moment it happens");
            Assert.IsFalse(AbilityCatalog.Get(RaikonAscendant.RaijinCoilId).reactive);
            Assert.IsFalse(AbilityCatalog.Get(RaikonAscendant.ThunderProcessionId).reactive);
            Assert.Contains(RaikonAscendant.RaijinCoilId, RaikonAscendant.CloseQuartersIds, "the coil is a close ability");

            float W(string id) => AbilityCatalog.Get(id).weight;
            Assert.AreEqual(RaikonAscendant.ExpansionWeight, W(RaikonAscendant.KabutoWariId), 1e-5f, "featured in phase 1");
            Assert.AreEqual(RaikonAscendant.Phase2Weight * RaikonAscendant.ExpansionWeight, W(RaikonAscendant.RaikoThrustId), 1e-5f);
            Assert.AreEqual(RaikonAscendant.Phase2Weight * RaikonAscendant.ExpansionWeight * RaikonAscendant.CloseQuartersWeight, W(RaikonAscendant.RaijinCoilId), 1e-5f);
            Assert.AreEqual(RaikonAscendant.Phase3Weight * RaikonAscendant.ExpansionWeight, W(RaikonAscendant.ThunderProcessionId), 1e-5f);
        }

        [Test]
        public void Their_strings_link_abilities_their_own_phase_enables()
        {
            var b = RaikonAscendant.Boss();
            var d = CharacterCatalog.Get(Raikon.Id);
            Assert.AreEqual(4, RaikonAscendant.MoveSetStrings.Length);
            foreach (var (from, next) in RaikonAscendant.MoveSetStrings)
            {
                var a = AbilityCatalog.Get(from);
                CollectionAssert.AreEqual(next, a.chain, from + " carries its string");
                Assert.IsNotNull(a.chainChance, from);
                Assert.IsNotNull(a.chainBeat, from);
                var first = b.phases.First(p => p.abilities.Contains(from));
                Assert.IsTrue(next.Any(n => first.abilities.Contains(n)), $"{from}: {first.name} enables a follow-up");
                foreach (var id in next)
                {
                    Assert.IsTrue(d.abilities.Contains(id), $"{from} → {id}: one of his slots");
                    Assert.AreNotEqual(from, id);
                    Assert.IsFalse(AbilityCatalog.Get(id).reactive, $"{from} → {id}: no reaction chained");
                    if (!AbilityCatalog.Get(id).pushAway) Assert.AreEqual(0, AbilityCatalog.Get(id).escapeAfterHits, $"{from} → {id}: the escape is never chained into");
                }
                Assert.IsFalse(RaikonAscendant.Strings.Any(s => s.from == from), "one string per ability");
            }
        }

        [Test]
        public void Frames_and_damage_sit_with_the_kit()
        {
            Raikon.Def();
            // the kit's blows run from the pommel's Dmg(5) to the Overhead Cleave's Dmg(15) (the Overload's 18 is the finisher): the new ones sit inside
            int lo = RaikonAscendant.PommelKick.hits[0].dmg, hi = RaikonAscendant.OverheadCleave.hits[0].dmg;
            foreach (var m in NewMoves)
                foreach (var w in m.hits)
                {
                    Assert.IsTrue(w.fixedDamage, m.id + ": the authored damage");
                    Assert.That(w.dmg, Is.InRange(lo, hi - 1), m.id + " f" + w.from);
                }

            var k = RaikonAscendant.KabutoWari;
            var split = k.hits.Single();
            Assert.GreaterOrEqual(split.from, 30, "a half second of jodan before the blade comes down");
            Assert.AreEqual(HitLevel.Overhead, split.level, "a crouching guard does not stop it");
            Assert.IsTrue(split.heavy, "his armour holds against Kage's lights, a heavy still stops it");
            Assert.Less(k.armorTo, split.from, "the armour is off when the blade falls");
            var guard = Tuning.Get<GuardTuning>();
            float onBlock = split.dmg * guard.blockPostureFactor * split.postureMul;
            Assert.GreaterOrEqual(onBlock, CharacterCatalog.Get(KageCharacter.Id).postureMax, "a full guard breaks");
            Assert.GreaterOrEqual(k.total - split.to, 50, "whiffed, the blade bites the floor: a long punish window");
            Assert.AreSame(RaikonAscendant.KabutoRise, k.onContact, "on contact the blade is ripped up");
            Assert.IsTrue(RaikonAscendant.KabutoRise.hits.Single().launch);
            Assert.Less(RaikonAscendant.KabutoRise.hits.Single().from, guard.breakFrames, "the rise lands inside the guard break");

            var t = RaikonAscendant.RaikoThrust;
            Assert.AreEqual(RaikonAscendant.LightningSpear, t.projectile);
            Assert.AreEqual(24, t.projectileFrame);
            Assert.GreaterOrEqual(t.projectileFrame, 20, "a readable 0.33 s chamber before the spear");
            var spear = RaikonAscendant.LightningSpear;
            Assert.AreEqual(HitLevel.Mid, spear.hit.level, "the spear can be blocked");
            Assert.IsFalse(spear.hit.unguardable, "and parried");
            Assert.IsTrue(spear.hit.fixedDamage);
            Assert.GreaterOrEqual(spear.speed * spear.lifeFrames / 60f, AbilityCatalog.Get(RaikonAscendant.RaikoThrustId).range.y, "the spear reaches the far end of its band");
            Assert.Greater(spear.speed, Tuning.Get<LocomotionTuning>().runSpeed * 3f, "far faster than a run");
            Assert.GreaterOrEqual(t.total - t.hits.Single().to, 45, "0.75 s open after the thrust");

            var c = RaikonAscendant.RaijinCoil;
            var elbow = c.hits.Single();
            Assert.AreEqual(HitLevel.Mid, elbow.level, "the elbow can be blocked and parried");
            Assert.AreSame(RaikonAscendant.CoilRing, c.hazard);
            int strike = c.hazardFrame + RaikonAscendant.CoilRing.telegraphFrames;
            Assert.AreEqual(RaikonAscendant.CoilStrikeFrame, strike, "the ring strikes with the plant");
            Assert.GreaterOrEqual(strike - elbow.to, 24, "0.4 s after the elbow to leave the ring");
            Assert.IsTrue(RaikonAscendant.CoilRing.withMove, "timed in his frames, so a faster phase still strikes with the plant");
            Assert.AreEqual(HitLevel.Unblockable, RaikonAscendant.CoilRing.hit.level);
            Assert.AreEqual(0f, c.hazardAhead, "centred on him");
            Assert.GreaterOrEqual(c.total - (strike + RaikonAscendant.CoilRing.strikeFrames), 40, "the blade stuck in the floor after");

            var p = RaikonAscendant.ThunderProcession;
            var bolts = p.extraHazards.Where(h => h.def == RaikonAscendant.ProcessionBolt).ToList();
            Assert.AreEqual(RaikonAscendant.ProcessionBolts, bolts.Count);
            for (int i = 1; i < bolts.Count; i++)
            {
                Assert.AreEqual(RaikonAscendant.ProcessionBeat, bolts[i].frame - bolts[i - 1].frame, "a mark every 4 frames");
                Assert.AreEqual(RaikonAscendant.ProcessionStep, bolts[i].ahead - bolts[i - 1].ahead, 1e-4f, "each one a step further out");
            }
            Assert.AreEqual(RaikonAscendant.ProcessionStart, bolts[0].ahead, 1e-4f);
            float walk = RaikonAscendant.ProcessionStep / (RaikonAscendant.ProcessionBeat / 60f);
            Assert.Greater(walk, Tuning.Get<LocomotionTuning>().runSpeed * 2f, "the line walks out far faster than Kage runs");
            Assert.IsTrue(RaikonAscendant.ProcessionBolt.withMove);
            Assert.IsNotNull(RaikonAscendant.ProcessionBolt.onHit, "one bolt that lands ends the rest");
            Assert.IsEmpty(p.hits, "the storm strikes, not the blade");
        }

        [Test]
        public void Every_new_window_is_told_by_its_colour_before_it_lands()
        {
            Raikon.Def();
            var steel = new[] { RaikonAscendant.SteelCue, RaikonAscendant.SteelHandCue, RaikonAscendant.SteelFootCue, RaikonAscendant.SteelSayaCue };
            foreach (var m in NewMoves)
            {
                bool Told(string[] ids, int before) => m.cues.Any(c => ids.Contains(c.cue) && c.frame < before);
                foreach (var w in m.hits)
                {
                    if (w.level == HitLevel.Unblockable) Assert.IsTrue(Told(new[] { RaikonAscendant.AuraCue }, w.from), $"{m.id} f{w.from}: under the aura");
                    else if (w.unguardable) Assert.IsTrue(Told(new[] { RaikonAscendant.EyeCue }, w.from), $"{m.id} f{w.from}: under the eye");
                    else Assert.IsTrue(Told(steel, w.from), $"{m.id} f{w.from}: a blockable blow shows the steel first");
                }
                foreach (var (frame, def) in HazardsOf(m))
                    if (def.hit.level == HitLevel.Unblockable)
                        Assert.IsTrue(Told(new[] { RaikonAscendant.AuraCue }, frame + def.telegraphFrames), $"{m.id}: {def.id} strikes under the aura");
            }
            // Kabuto-Wari is phase 1's: pure steel, no lightning, no blinks
            foreach (var m in new[] { RaikonAscendant.KabutoWari, RaikonAscendant.KabutoRise })
            {
                Assert.IsNull(m.projectile, m.id);
                Assert.IsEmpty(m.extraThrows, m.id);
                Assert.IsNull(m.hazard, m.id);
                Assert.IsEmpty(m.extraHazards, m.id);
                Assert.IsEmpty(m.steps, m.id);
                Assert.Less(m.vaultFrom, 0, m.id);
                Assert.IsFalse(m.cues.Any(c => c.cue == RaikonAscendant.AuraCue || c.cue == RaikonAscendant.EyeCue), m.id + ": steel only");
            }
            // the phase 2 moves call nothing from the sky
            foreach (var m in new[] { RaikonAscendant.RaikoThrust, RaikonAscendant.RaijinCoil })
            {
                Assert.IsFalse(m.hazardOnTarget || m.extraHazards.Any(h => h.onTarget), m.id + ": no strike called onto Kage");
                Assert.IsFalse(m.cues.Any(c => c.cue is RaikonAscendant.CageCloudsCue or RaikonAscendant.MeteorCue or RaikonAscendant.EyeCloudCue
                    or RaikonAscendant.GatherAscendCue or RaikonAscendant.MirageSplitCue), m.id + ": no clouds");
                Assert.AreEqual(-1, m.vanishFrom, m.id);
            }
            // every cue they, their hazards and their spear play is registered
            RaikonAscendant.RegisterCues();
            RaikonAbilities.RegisterCues();
            var used = new HashSet<string>();
            foreach (var m in NewMoves)
            {
                foreach (var c in m.cues) used.Add(c.cue);
                foreach (var (_, def) in HazardsOf(m)) { if (def.telegraphCue != null) used.Add(def.telegraphCue); if (def.strikeCue != null) used.Add(def.strikeCue); }
            }
            used.Add(RaikonAscendant.LightningSpear.flightCue);
            used.Add(RaikonAscendant.LightningSpear.endCue);
            foreach (var id in used) Assert.IsTrue(EffectCues.IsRegistered(id), id);
        }

        // ================================================================ the situations

        [Test]
        public void Kabuto_Wari_reads_a_held_guard_and_the_thrust_reads_a_run_or_a_dash()
        {
            var (loop, _, kage, raikon) = Fight(-1f, 1f, new ScriptedInput().Add(120, 0, 0, "G"));
            Run(loop, 5);
            Assert.IsTrue(kage.IsGuarding);
            Assert.IsFalse(RaikonAscendant.Turtling(raikon, kage), "a guard just raised is not a turtle");
            Run(loop, RaikonAscendant.TurtleFrames + 2);
            Assert.IsTrue(RaikonAscendant.Turtling(raikon, kage), "half a second behind the guard");
            Assert.IsFalse(RaikonAscendant.OnTheRun(raikon, kage));

            (loop, _, kage, raikon) = Fight(-1f, 1f);
            Run(loop, 60);
            Assert.IsFalse(RaikonAscendant.Turtling(raikon, kage), "standing is not turtling");
            Assert.IsFalse(RaikonAscendant.OnTheRun(raikon, kage), "standing is not running");

            // a run in from across the arena
            (loop, _, kage, raikon) = Fight(-5f, 4f, new ScriptedInput().Add(90, 1));
            bool ran = false;
            Run(loop, 90, () => ran |= RaikonAscendant.OnTheRun(raikon, kage));
            Assert.IsTrue(ran, "Kage ran the gap down");

            // a back-dash away
            (loop, _, kage, raikon) = Fight(-1f, 2f, new ScriptedInput().Add(1, -1, dash: true).Add(30));
            bool dashed = false;
            Run(loop, 30, () => dashed |= RaikonAscendant.OnTheRun(raikon, kage));
            Assert.IsTrue(dashed, "Kage dashed away");
        }

        // ================================================================ in a fight

        [Test]
        public void Kabuto_Wari_breaks_a_held_guard_and_rips_the_blade_up_into_the_broken_Kage()
        {
            var (loop, _, kage, raikon) = Fight(-0.5f, 1.3f, new ScriptedInput().Add(600, 0, 0, "G"));
            Run(loop, RaikonAscendant.TurtleFrames + 4);
            Assert.IsTrue(RaikonAscendant.Turtling(raikon, kage));
            float before = kage.health;
            raikon.QueueForcedMove(RaikonAscendant.KabutoWari);
            bool broken = false, rose = false;
            for (int i = 0; i < 240; i++)
            {
                loop.StepHeadless();
                broken |= kage.GuardBroken;
                rose |= raikon.move == RaikonAscendant.KabutoRise;
                if (rose && !raikon.IsAttacking) break;
            }
            Assert.IsTrue(broken, "the splitter breaks a full guard");
            Assert.IsTrue(rose, "and the blade comes up out of the floor");
            Assert.Less(kage.health, before, "the rise lands on the broken guard");
        }

        [Test]
        public void Kabuto_Wari_whiffed_leaves_the_blade_in_the_floor()
        {
            var (loop, _, _, raikon) = Fight(-4.5f, 1.5f);
            raikon.QueueForcedMove(RaikonAscendant.KabutoWari);
            int last = -1;
            bool rose = false;
            for (int i = 0; i < 200; i++)
            {
                loop.StepHeadless();
                if (raikon.move == RaikonAscendant.KabutoWari && raikon.IsAttacking) last = Mathf.Max(last, raikon.moveFrame);
                rose |= raikon.move == RaikonAscendant.KabutoRise;
                if (i > 4 && !raikon.IsAttacking && raikon.ForcedMove == null) break;
            }
            Assert.IsFalse(rose, "no contact, no rise");
            Assert.GreaterOrEqual(last, 80, "he plays the stuck blade out");
        }

        [Test]
        public void Thunderlight_Thrust_throws_a_spear_that_catches_Kage_far_off_and_a_guard_stops_it()
        {
            var (loop, ctx, kage, raikon) = Fight(-4f, 3f);
            float before = kage.health;
            raikon.QueueForcedMove(RaikonAscendant.RaikoThrust);
            bool spear = false, down = false;
            Run(loop, 110, () => { spear |= ctx.Projectiles.Any(p => p != null && p.Def == RaikonAscendant.LightningSpear); down |= kage.IsDown || kage.state == FState.Launched; });
            Assert.IsTrue(spear, "the thrust throws the spear");
            float open = before - kage.health;
            Assert.Greater(open, 0f, "7 m off, the spear still lands");
            Assert.IsTrue(down, "and knocks him down");

            (loop, ctx, kage, raikon) = Fight(-4f, 3f, new ScriptedInput().Add(300, 0, 0, "G"));
            Run(loop, 10);
            before = kage.health;
            raikon.QueueForcedMove(RaikonAscendant.RaikoThrust);
            down = false;
            Run(loop, 110, () => down |= kage.IsDown || kage.state == FState.Launched);
            Assert.Less(before - kage.health, open, "a guard takes it");
            Assert.IsFalse(down, "and stays on its feet");
        }

        [Test]
        public void Raijin_Coil_rings_him_with_lightning_that_strikes_with_the_plant_and_spares_a_Kage_outside_it()
        {
            var (loop, ctx, kage, raikon) = Fight(-0.2f, 0.9f);
            float before = kage.health;
            raikon.QueueForcedMove(RaikonAscendant.RaijinCoil);
            bool ring = false, down = false;
            Run(loop, 120, () => { ring |= ctx.Hazards.Any(h => h.Def == RaikonAscendant.CoilRing); down |= kage.IsDown || kage.state == FState.Launched; });
            Assert.IsTrue(ring, "the ring is laid round him");
            Assert.Less(kage.health, before, "the elbow and the ring land on a Kage who stays in");
            Assert.IsTrue(down, "the discharge knocks him down");

            (loop, ctx, kage, raikon) = Fight(-2.8f, 0.9f);
            before = kage.health;
            raikon.QueueForcedMove(RaikonAscendant.RaijinCoil);
            Run(loop, 120);
            Assert.AreEqual(before, kage.health, "outside the ring nothing lands");
        }

        [Test]
        public void Thunder_Procession_walks_its_bolts_out_down_the_lane_and_one_bolt_ends_it()
        {
            var (loop, ctx, kage, raikon) = Fight(-3f, 1.5f);
            raikon.Phases.JumpTo(2);
            float face = raikon.facing;
            var laid = new List<float>();
            var seen = new HashSet<Hazard>();
            int hits = 0;
            float last = kage.health;
            raikon.QueueForcedMove(RaikonAscendant.ThunderProcession);
            for (int i = 0; i < 160; i++)
            {
                loop.StepHeadless();
                foreach (var h in ctx.Hazards)
                    if (h.Def == RaikonAscendant.ProcessionBolt && seen.Add(h)) laid.Add((h.transform.position.x - raikon.Pos.x) * face);
                if (kage.health < last) hits++;
                last = kage.health;
            }
            Assert.AreEqual(RaikonAscendant.ProcessionBolts, laid.Count, "every mark of the line is laid");
            for (int i = 1; i < laid.Count; i++) Assert.Greater(laid[i], laid[i - 1], "each one further out from him");
            Assert.AreEqual(1, hits, "Kage in the lane is struck once: the first bolt that lands ends the procession");

            (loop, ctx, kage, raikon) = Fight(-5.5f, 4.5f);
            raikon.Phases.JumpTo(2);
            float far = kage.health;
            raikon.QueueForcedMove(RaikonAscendant.ThunderProcession);
            Run(loop, 160);
            Assert.AreEqual(far, kage.health, "beyond the last bolt the lane ends");
        }

        [Test]
        public void The_new_blade_moves_and_Sheathe_Cross_cut_in_front_of_him()
        {
            var tryLive = typeof(Fighter).GetMethod("TryLiveStrikeSegment", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            Assert.IsNotNull(tryLive);
            Raikon.Def();
            foreach (var m in new[] { RaikonAscendant.SheatheCross, RaikonAscendant.KabutoWari, RaikonAscendant.KabutoRise, RaikonAscendant.RaikoThrust })
            {
                var (loop, _, _, raikon) = Fight(-5.5f, 3f);
                var reach = new float[m.hits.Count];
                for (int i = 0; i < reach.Length; i++) reach[i] = float.NegativeInfinity;
                raikon.QueueForcedMove(m);
                for (int s = 0; s < 200; s++)
                {
                    loop.StepHeadless();
                    if (raikon.move != m || !raikon.IsAttacking) { if (s > 4 && raikon.ForcedMove == null) break; continue; }
                    for (int i = 0; i < m.hits.Count; i++)
                    {
                        var w = m.hits[i];
                        if (raikon.moveFrame < w.from || raikon.moveFrame > w.to || w.points == null || !w.points.Contains(HitPoint.Blade)) continue;
                        var args = new object[] { HitPoint.Blade, w, null, null };
                        if (!(bool)tryLive.Invoke(raikon, args)) continue;
                        var tip = (Vector2)args[3];
                        reach[i] = Mathf.Max(reach[i], (tip.x - raikon.Pos.x) * raikon.facing);
                    }
                }
                for (int i = 0; i < m.hits.Count; i++)
                    if (m.hits[i].points.Contains(HitPoint.Blade))
                        Assert.Greater(reach[i], 0.6f, $"{m.id} f{m.hits[i].from}: the blade tip is out in front during the window");
            }
        }

        [Test]
        public void His_AI_answers_a_turtle_with_Kabuto_Wari_and_leaves_it_alone_when_Kage_never_guards()
        {
            var ai = new AIInputSource();
            var (loop, _, kage, raikon) = Fight(-0.6f, 1.0f, new ScriptedInput().Add(60 * 40, 0, 0, "G"), ai);
            var phase = raikon.Phases.Current;
            phase.showWholeKit = false;
            try
            {
                for (int f = 0; f < 60 * 30 && !raikon.AbilitySeen(RaikonAscendant.KabutoWariId); f++)
                {
                    loop.StepHeadless();
                    kage.health = kage.maxHealth;
                    raikon.health = raikon.maxHealth * 0.95f;
                }
                Assert.IsTrue(raikon.AbilitySeen(RaikonAscendant.KabutoWariId), "a Kage who sits behind his guard meets the helm splitter");
            }
            finally { phase.showWholeKit = true; }

            ai = new AIInputSource();
            (loop, _, kage, raikon) = Fight(-0.6f, 1.0f, null, ai);
            phase = raikon.Phases.Current;
            phase.showWholeKit = false;
            try
            {
                for (int f = 0; f < 60 * 20; f++)
                {
                    loop.StepHeadless();
                    kage.health = kage.maxHealth;
                    raikon.health = raikon.maxHealth * 0.95f;
                }
                Assert.IsFalse(raikon.AbilitySeen(RaikonAscendant.KabutoWariId), "the splitter only answers a guard: Kage never guarded");
            }
            finally { phase.showWholeKit = true; }
        }
    }
}
