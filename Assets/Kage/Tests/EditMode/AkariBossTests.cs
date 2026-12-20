using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Kage.Tests
{
    /// <summary>
    /// Akari's boss fight (docs/akari-fans-combat.md): the phases as data, every move well formed, every cue registered and drawn, and the systems
    /// under her moves played in headless fights on a manual clock (poison, the lotus bind and its finisher, the trap and its mist, the cleanup a
    /// phase change does, the Requiem once, and a whole AI fight through every phase without an error).
    /// </summary>
    public class AkariBossTests
    {
        sealed class StandStill : IInputSource
        {
            public void Sample() { }
            public FrameInput Poll(Fighter self) => default;
        }

        GameObject _root;
        SimulationMode2D _simMode;
        Vfx _prevVfx;

        [SetUp]
        public void SetUp()
        {
            _simMode = Physics2D.simulationMode;
            _prevVfx = Vfx.I;
            CharacterCatalog.Get(Akari.Id);
        }

        [TearDown]
        public void TearDown()
        {
            if (_root != null) Object.DestroyImmediate(_root);
            _root = null;
            GameFeel.ManualClock = null;
            Physics2D.simulationMode = _simMode;
            Vfx.I = _prevVfx;
        }

        (FightLoop loop, FightContext ctx, Fighter kage, Fighter akari) Fight(float kageX = -1.5f, float akariX = 1.5f, IInputSource akariIn = null, IInputSource kageIn = null)
        {
            if (_root != null) Object.DestroyImmediate(_root);
            _root = new GameObject("AkariBoss");
            var b = new FightBuilder(_root.transform, 2718, manualClock: true);
            b.AddGround();
            var kage = b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, kageIn ?? new StandStill());
            var akari = b.Spawn(CharacterCatalog.Get(Akari.Id), 1, akariIn ?? new StandStill());
            var ctx = b.Build();
            ctx.Begin();
            float toAkari = Mathf.Sign(akariX - kageX);
            kage.ResetForRound(kageX, toAkari); kage.BeginFight();
            akari.ResetForRound(akariX, -toAkari); akari.BeginFight();
            b.Loop.StepHeadless();
            return (b.Loop, ctx, kage, akari);
        }

        static void Run(FightLoop loop, int frames, System.Action each = null)
        {
            for (int i = 0; i < frames; i++) { loop.StepHeadless(); each?.Invoke(); }
        }

        // ================================================================ data

        [Test]
        public void Her_boss_has_three_phases_and_the_Requiem_with_cumulative_pools()
        {
            var def = CharacterCatalog.Get(Akari.Id);
            Assert.AreEqual(Akari.Id, def.bossId, "she is a boss");
            var b = BossCatalog.Get(Akari.Id);
            Assert.AreEqual(4, b.Count);
            CollectionAssert.AreEqual(new[] { 1f, AkariFight.Phase2At, AkariFight.Phase3At, AkariFight.RequiemAt }, b.phases.Select(p => p.at).ToArray());
            Assert.IsNull(b.phases[0].enterMove);
            Assert.AreSame(AkariFight.ShiftII, b.phases[1].enterMove);
            Assert.AreSame(AkariFight.ShiftIII, b.phases[2].enterMove);
            Assert.AreSame(AkariFight.Requiem, b.phases[3].enterMove);
            for (int i = 1; i < 4; i++)
                CollectionAssert.IsSubsetOf(b.phases[i - 1].abilities, b.phases[i].abilities, "the pools are cumulative");
            CollectionAssert.IsSubsetOf(AkariFight.PhaseISignatures, b.phases[0].abilities);
            CollectionAssert.DoesNotContain(b.phases[0].abilities, AkariFight.PetalStormId);
            CollectionAssert.DoesNotContain(b.phases[0].abilities, AkariFight.PetalTornadoId);
            CollectionAssert.Contains(b.phases[1].abilities, AkariFight.PetalTornadoId);
            CollectionAssert.Contains(b.phases[1].abilities, AkariFight.LotusBindId, "phase II has Lotus Prison for the guard read");
            CollectionAssert.IsSubsetOf(AkariFight.PhaseIIISignatures, b.phases[2].abilities);
            for (int i = 0; i < 4; i++)
            {
                Assert.AreEqual(AkariFight.PhaseSpeed[i], b.phases[i].speedMul);
                Assert.AreEqual(AkariFight.PhaseCooldown[i], b.phases[i].cooldownMul);
                Assert.AreEqual(AkariFight.PhaseDamage[i], b.phases[i].damageMul);
                Assert.AreEqual(1f, b.phases[i].moveRateMul, "her wind-ups are never compressed");
                Assert.IsNotNull(b.phases[i].onEnter, "each phase clears what she left out");
            }
            foreach (var id in AkariFight.AllAbilityIds)
            {
                CollectionAssert.Contains(def.abilities, id);
                var a = AbilityCatalog.Get(id);
                Assert.IsNotNull(a, id);
                Assert.IsNotNull(a.move, id);
                Assert.IsFalse(a.when(null, null), id + ": the shared AI never picks it; her style presses it");
            }
        }

        [Test]
        public void Every_phase_has_its_compiled_cut_and_textures()
        {
            using var library = new UnityEditor.SerializedObject(Resources.Load<AkariAttackEffects>("AkariAttackEffects"));
            var cuts = library.FindProperty("phaseCuts");
            string[] names = { "SilkMoon", "RoseSpindle", "OniFangs", "EclipseLily" };
            Assert.AreEqual(names.Length, cuts.arraySize);
            for (int i = 0; i < names.Length; i++)
                Check(cuts.GetArrayElementAtIndex(i).objectReferenceValue, names[i]);
            Check(library.FindProperty("hellwheel").objectReferenceValue, "Hellwheel");
            Check(library.FindProperty("bloodSun").objectReferenceValue, "BloodSun");

            void Check(Object asset, string name)
            {
                Assert.IsNotNull(asset, name);
                Assert.AreEqual("VFX_Akari_" + name, asset.name);
                using var effect = new UnityEditor.SerializedObject(asset);
                var textures = effect.FindProperty("textureResources");
                Assert.Positive(textures.arraySize);
                for (int j = 0; j < textures.arraySize; j++)
                    Assert.IsNotNull(textures.GetArrayElementAtIndex(j).FindPropertyRelative("texture").objectReferenceValue, asset.name);
            }
        }

        [TestCase(2, AkariFight.DemonReelId, 3, 0)]
        [TestCase(3, AkariFight.DemonReelId, 4, 0)]
        [TestCase(2, AkariFight.NightParadeId, 3, 2)]
        [TestCase(3, AkariFight.NightParadeId, 4, 3)]
        public void Late_combos_commit_to_their_marks_and_finish_once(int phase, string move, int hits, int marks)
        {
            int slot = CharacterCatalog.Get(Akari.Id).abilities.IndexOf(move) + 1;
            var press = new ScriptedInput().Add(3).Add(1, ability: slot).Add(180);
            var (loop, ctx, kage, akari) = Fight(-.6f, .6f, press);
            Assert.IsFalse(akari.AbilityEnabled(move));
            akari.health = akari.maxHealth * (phase == 2 ? .28f : .12f);
            akari.Phases.JumpTo(phase);
            var marked = new List<Vector2>();
            var visited = new List<Vector2>();
            int wheels = 0;
            void Observe(string id, Vector2 at, in CueArgs args)
            {
                if (args.owner != akari) return;
                if (id == AkariFight.ImprintCue) marked.Add(at);
                if (id == AkariFight.ArriveCue) visited.Add(at);
                if (id == AkariFight.HellwheelCue)
                {
                    Assert.AreSame(akari.move.hits.Last(), args.window);
                    wheels++;
                }
            }
            EffectCues.Played += Observe;
            try
            {
                Run(loop, 12);
                Assert.AreEqual(move, akari.move?.id);
                Assert.AreEqual(hits, akari.move.hits.Count);
                Run(loop, 150, () => kage.health = kage.maxHealth);
                Assert.AreEqual(marks, marked.Count);
                CollectionAssert.AreEqual(marked, visited);
                Assert.AreEqual(1, wheels);
            }
            finally { EffectCues.Played -= Observe; }
        }

        [TestCase(0, "-1:36,0:48,1:60")]
        [TestCase(1, "-1:36,1:36,0:54")]
        [TestCase(2, "0:36,-1:46,1:54,-2:62,2:70")]
        [TestCase(3, "-2:36,2:36,-1:47,1:47,0:58")]
        public void Folding_Sky_locks_its_lanes_then_strikes_once_per_mark(int phase, string expected)
        {
            int slot = CharacterCatalog.Get(Akari.Id).abilities.IndexOf(AkariFight.FoldingSkyId) + 1;
            var press = new ScriptedInput().Add(3).Add(1, ability: slot).Add(160);
            var (loop, ctx, kage, akari) = Fight(0f, 3f, press);
            akari.health = akari.maxHealth * new[] { .95f, .55f, .27f, .12f }[phase];
            akari.Phases.JumpTo(phase);
            float hp = kage.health;
            var strikes = new List<string>();
            void Observe(string id, Vector2 at, in CueArgs args)
            {
                if (id != AkariFight.SkyCutCue) return;
                var h = args.follow.GetComponent<Hazard>();
                Assert.AreEqual(h.TelegraphFrames + 1, h.Age);
                Assert.AreEqual(h.Def.size, args.size);
                Assert.AreEqual(h.Centre.x, at.x);
                strikes.Add($"{Mathf.RoundToInt(-at.x / 1.95f)}:{h.TelegraphFrames}");
            }
            EffectCues.Played += Observe;
            try
            {
                Run(loop, 24);
                Assert.AreSame(AkariFight.FoldingSky[phase], akari.move);
                Assert.AreEqual(expected.Split(',').Length, ctx.Hazards.Count);
                Assert.AreEqual(hp, kage.health);
                Run(loop, 120);
                Assert.AreEqual(expected, string.Join(",", strikes));
                Assert.Less(kage.health, hp);
                Assert.IsEmpty(ctx.Hazards);
            }
            finally { EffectCues.Played -= Observe; }
        }

        [Test]
        public void Folding_Sky_skips_offstage_lanes_and_cancels_on_interrupt()
        {
            var (loop, ctx, kage, akari) = Fight(-7.4f, -3f);
            akari.QueueForcedMove(AkariFight.FoldingSky[0]);
            Run(loop, 23);
            Assert.AreEqual(2, ctx.Hazards.Count);
            Assert.AreEqual(2, ctx.Hazards.Select(h => h.Centre.x).Distinct().Count());
            float hp = kage.health;
            akari.QueueForcedMove(AkariFight.Tell);
            Run(loop, 2);
            Assert.IsEmpty(ctx.Hazards);
            Run(loop, 80);
            Assert.AreEqual(hp, kage.health);
        }

        [Test]
        public void Every_move_of_hers_is_well_formed()
        {
            AkariFight.Register();
            Assert.Greater(AkariFight.AllMoves.Count, 40);
            foreach (var m in AkariFight.AllMoves)
            {
                Assert.Greater(m.total, 0, m.id);
                for (int i = 1; i < m.keys.Count; i++)
                    Assert.LessOrEqual(m.keys[i - 1].frame, m.keys[i].frame, m.id + ": pose keys in frame order");
                foreach (var k in m.keys) Assert.LessOrEqual(k.frame, m.total, m.id + ": a key past the move's end");
                foreach (var w in m.hits)
                {
                    Assert.IsTrue(w.fixedDamage, m.id + ": the authored damage");
                    Assert.Less(w.from, m.total, m.id);
                    Assert.LessOrEqual(w.from, w.to, m.id);
                    Assert.Greater(w.dmg, 0, m.id);
                }
                foreach (var (frame, _) in m.steps) Assert.LessOrEqual(frame, m.total, m.id + ": a step past the move's end");
                foreach (var (frame, cue, _) in m.cues)
                {
                    Assert.LessOrEqual(frame, m.total, m.id + ": a cue past the move's end");
                    Assert.IsTrue(EffectCues.IsRegistered(cue), m.id + " plays an unregistered cue " + cue);
                }
            }
        }

        [Test]
        public void Every_cue_of_hers_is_registered_and_poison_ticks_with_hers()
        {
            AkariFight.RegisterCues();
            foreach (var id in AkariFight.AllCueIds) Assert.IsTrue(EffectCues.IsRegistered(id), id);
            Assert.AreEqual(AkariFight.PoisonTickCue, Fighter.PoisonTickCue);
            foreach (var d in new[] { AkariFight.PoisonDart, AkariFight.Bloom, AkariFight.Seal, AkariFight.BurstPetal })
                foreach (var cue in new[] { d.flightCue, d.hitCue, d.endCue })
                    if (cue != null) Assert.IsTrue(EffectCues.IsRegistered(cue), d.id + " " + cue);
            foreach (var h in new[] { AkariFight.Storm, AkariFight.Mist, AkariFight.Trap, AkariFight.Tornado, AkariFight.DiveRing, AkariFight.LotusFinish })
            {
                Assert.IsTrue(EffectCues.IsRegistered(h.telegraphCue), h.id + " " + h.telegraphCue);
                Assert.IsTrue(EffectCues.IsRegistered(h.strikeCue), h.id + " " + h.strikeCue);
            }
        }

        // ================================================================ the systems

        [Test]
        public void Poison_ticks_every_quarter_second_refreshes_to_the_longer_and_never_takes_the_last_point()
        {
            var (loop, _, kage, akari) = Fight();
            float hp = kage.health;
            kage.Poison(AkariFight.F(1.6), 2f, akari);
            Run(loop, AkariFight.F(1.6) + 2);
            Assert.AreEqual(hp - 2f * (AkariFight.F(1.6) / Fighter.PoisonTickFrames), kage.health, 1e-3f, "one tick a quarter second");
            Assert.AreEqual(0, kage.PoisonLeft);

            kage.Poison(60, 2f, akari);
            Run(loop, 20);
            kage.Poison(10, 2f, akari);
            Assert.AreEqual(40, kage.PoisonLeft, "a shorter dose never cuts the timer short");

            kage.health = 2.5f;
            Run(loop, 60);
            Assert.AreEqual(1f, kage.health, 1e-4f, "poison stops at 1");
        }

        [Test]
        public void The_seal_binds_a_grounded_Kage_who_cannot_be_hit_and_its_lotus_knocks_him_down_when_it_expires()
        {
            var (loop, ctx, kage, akari) = Fight(-1.0f, 1.5f);
            float hp = kage.health;
            var p = Projectile.SpawnAimed(ctx, akari, AkariFight.Seal, kage.Pos + new Vector2(0.9f, 1.0f), new Vector2(-AkariFight.M(1800), 0f));
            p.Tag = AkariFight.BindFrames;
            bool bound = false, untouchable = true, down = false;
            Run(loop, 12, () => bound |= kage.IsBound);
            Assert.IsTrue(bound, "the seal took hold");
            Assert.AreSame(akari, kage.BoundBy);
            Assert.IsFalse(kage.HittableBy(new HitWindow { dmg = 5, level = HitLevel.Mid }), "nothing else touches a bound fighter");
            Vector2 at = kage.Pos;
            Run(loop, AkariFight.BindFrames + 40, () =>
            {
                if (kage.IsBound && Mathf.Abs(kage.Pos.x - at.x) > 0.05f) untouchable = false;
                down |= kage.state is FState.Down or FState.Launched;
            });
            Assert.IsTrue(untouchable, "held where he stood");
            Assert.IsFalse(kage.IsBound, "the bind ran out");
            Assert.IsTrue(down, "the lotus closes on him: a knockdown");
            Assert.Less(kage.health, hp - AkariFight.Dmg(36) * 0.5f, "the 36 finisher landed");
        }

        [Test]
        public void An_airborne_Kage_evades_the_seal()
        {
            var (loop, ctx, kage, akari) = Fight(-1.0f, 1.5f);
            kage.rb.position += Vector2.up * 1.5f;
            kage.transform.position = kage.rb.position;
            var p = Projectile.SpawnAimed(ctx, akari, AkariFight.Seal, kage.rb.position + new Vector2(0.9f, 0.8f), new Vector2(-AkariFight.M(1800), 0f));
            p.Tag = AkariFight.BindFrames;
            bool bound = false;
            Run(loop, 20, () => bound |= kage.IsBound);
            Assert.IsFalse(bound);
        }

        [Test]
        public void A_sprung_trap_poisons_and_leaves_mist_and_a_trap_nobody_touches_withers_without_it()
        {
            var (loop, ctx, kage, akari) = Fight(-1.0f, 2.5f);
            Hazard.Spawn(ctx, akari, AkariFight.Trap, new Vector2(kage.Pos.x, 0f));
            var far = Hazard.Spawn(ctx, akari, AkariFight.Trap, new Vector2(-6.5f, 0f));
            bool poisoned = false;
            Run(loop, AkariFight.Trap.telegraphFrames + AkariFight.Trap.strikeFrames + 4, () => poisoned |= kage.PoisonLeft > 0);
            Assert.IsTrue(poisoned || kage.state is FState.Blockstun, "the thorns poison an unguarded Kage");
            Assert.IsTrue(ctx.Hazards.Any(h => h.Def == AkariFight.TrapMist), "the struck trap leaves its mist");
            Run(loop, AkariFight.Trap.waitFrames + 10);
            Assert.IsFalse(far.Alive, "the far trap withered");
            Assert.AreEqual(0, ctx.Hazards.Count(h => h.Def == AkariFight.TrapMist && Mathf.Abs(h.Centre.x - -6.5f) < 0.5f), "a withered trap leaves no mist");
        }

        [Test]
        public void A_phase_change_clears_everything_she_left_out_and_lets_a_bound_Kage_go_unhurt()
        {
            var (loop, ctx, kage, akari) = Fight(-1.0f, 1.5f);
            Hazard.Spawn(ctx, akari, AkariFight.Storm, new Vector2(-4f, 0f));
            Hazard.Spawn(ctx, akari, AkariFight.Tornado, new Vector2(4f, 0f));
            Projectile.SpawnAimed(ctx, akari, AkariFight.PoisonDart, new Vector2(0f, 3f), new Vector2(0f, 1f));
            var shade = AkariShade.Make(akari, AkariShade.Kind.Clone, new Vector2(3f, 0f), -1f, 400, 1f);
            float hp = kage.health;
            Assert.IsTrue(kage.TryBind(akari, 200, (v, how) => { }));
            akari.health = akari.maxHealth * 0.6f;
            Run(loop, 2);
            Assert.AreEqual(1, akari.Phases.Index);
            Assert.IsFalse(kage.IsBound, "the fail-safe let him go");
            Assert.AreEqual(hp, kage.health, 1e-4f, "unhurt");
            Assert.IsFalse(ctx.Projectiles.Any(p => p.Owner == akari && p.Def == AkariFight.PoisonDart), "her darts are gone");
            Assert.IsFalse(ctx.Hazards.Any(h => h.Owner == akari && (h.Def == AkariFight.Storm || h.Def == AkariFight.Tornado)), "her storms are gone");
            Assert.IsTrue(shade == null || shade.Gone, "her copy is gone");
        }

        [Test]
        public void A_copy_breaks_on_one_blow_of_his_and_her_own_blows_pass_through_it()
        {
            var (loop, _, kage, akari) = Fight(-1.0f, 2.5f);
            var c = AkariShade.Make(akari, AkariShade.Kind.Clone, new Vector2(0f, 0f), -1f, 400, 1f);
            Assert.AreEqual(HitResult.Whiff, c.ReceiveHit(new HitInfo { attacker = akari, dmg = 3, w = new HitWindow { dmg = 3 } }));
            Assert.IsFalse(c.Gone);
            Assert.AreEqual(HitResult.Hit, c.ReceiveHit(new HitInfo { attacker = kage, dmg = 3, w = new HitWindow { dmg = 3 }, contact = c.Pos + Vector2.up }));
            Assert.IsTrue(c.Broken && c.Gone);
            Run(loop, 2);
            Assert.IsTrue(c == null, "released by her director");
        }

        [Test]
        public void Requiem_pairs_the_fans_then_opens_Blood_Sun_on_the_storm()
        {
            var (loop, ctx, kage, akari) = Fight();
            akari.health = akari.maxHealth * .14f;
            akari.Phases.JumpTo(3);
            akari.QueueForcedMove(AkariFight.BloodSunRitual);
            CollectionAssert.AreEqual(new[] { 66, 73, 96, 103, 126, 133 }, AkariFight.BloodSunRitual.hits.Select(h => h.from));
            var suns = new List<int>();
            int firstStorm = int.MaxValue, safe = 0, openings = 0;
            void Observe(string id, Vector2 at, in CueArgs args)
            {
                if (args.owner != akari) return;
                if (id == AkariFight.SafeMarkCue) safe++;
                if (id == AkariFight.BloodSunCue) suns.Add(akari.moveFrame);
                if (id == AkariFight.StormColumnCue) firstStorm = Mathf.Min(firstStorm, akari.moveFrame);
                if (id == AkariFight.OpeningCue) openings++;
            }
            EffectCues.Played += Observe;
            try
            {
                Run(loop, AkariFight.BloodSunEnd, () => kage.health = kage.maxHealth);
                Assert.AreEqual(1, safe);
                Assert.AreEqual(1, suns.Count);
                Assert.AreEqual(18, firstStorm - suns[0]);
                Assert.AreEqual(1, openings);
            }
            finally { EffectCues.Played -= Observe; }
        }

        [Test]
        public void Three_Requiem_copies_warn_and_strike_before_the_storm_field()
        {
            var (loop, ctx, kage, akari) = Fight();
            akari.health = akari.maxHealth * 0.14f;
            akari.Phases.JumpTo(3);
            akari.QueueForcedMove(AkariFight.BloodSunRitual);
            var warnings = new List<int>();
            var cuts = new List<int>();
            void Observe(string id, Vector2 at, in CueArgs args)
            {
                if (args.owner != akari) return;
                if (id == AkariFight.CopyEdgeCue) warnings.Add(ctx.Clock.Frame);
                if (id != AkariFight.CloneCutCue) return;
                cuts.Add(ctx.Clock.Frame);
                Assert.IsTrue(ctx.Hazards.Any(h => h.Def == AkariFight.CloneCut && Vector2.Distance(h.Centre, at) < 0.01f));
            }
            EffectCues.Played += Observe;
            try
            {
                Run(loop, AkariFight.RequiemStorms + 30, () => kage.health = kage.maxHealth);
                Assert.AreEqual(3, cuts.Count);
                Assert.AreEqual(3, warnings.Count);
                for (int i = 0; i < 3; i++) Assert.GreaterOrEqual(cuts[i] - warnings[i], 14);
                Assert.IsEmpty(AkariDirector.Of(akari).Clones);
            }
            finally { EffectCues.Played -= Observe; }
        }

        [Test]
        public void Petal_rain_title_persists_until_the_counter_and_shows_the_full_meter_command()
        {
            var input = new ScriptedInput();
            var (loop, ctx, kage, akari) = Fight(kageIn: input);
            var cam = _root.AddComponent<Camera>();
            cam.orthographic = true;
            var go = new GameObject("HUD", typeof(RectTransform));
            try
            {
                var hud = go.AddComponent<Hud>();
                hud.Build(cam);
                hud.Bind(kage);
                hud.BindBoss(akari, BossCatalog.Get(Akari.Id), ctx.Events);
                akari.health = akari.maxHealth * .14f;
                Run(loop, 10);
                hud.Tick(kage, akari, 60f, 1, false);
                var title = go.GetComponentsInChildren<UnityEngine.UI.Text>().Single(t => t.text == "Thousand Petal Requiem");
                Assert.IsTrue(title.isActiveAndEnabled);
                Assert.IsEmpty(go.transform.Find("Banner").GetComponent<UnityEngine.UI.Text>().text);
                Run(loop, 320);
                kage.meter = 100f;
                hud.Tick(kage, akari, 60f, 1, false);
                Assert.IsTrue(title.isActiveAndEnabled);
                Assert.IsTrue(go.GetComponentsInChildren<UnityEngine.UI.Text>().Any(t => t.text.Contains("DOWN + SPECIAL")));
                input.Add(1, dy: -1, buttons: "X");
                Run(loop, 1);
                hud.Tick(kage, akari, 60f, 1, false);
                Assert.IsFalse(title.isActiveAndEnabled);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [TestCase(-1f)]
        [TestCase(1f)]
        public void Petal_rain_pushes_out_of_an_attack_and_discards_inputs_until_the_opening(float side)
        {
            var input = new ScriptedInput();
            var (loop, _, kage, akari) = Fight(side, -side, kageIn: input);
            input.Add(1, buttons: "S");
            Run(loop, 1);
            Assert.IsTrue(kage.IsAttacking);
            float start = kage.Pos.x;
            akari.health = akari.maxHealth * .14f;
            Run(loop, 5);
            Assert.AreEqual(FState.Hitstun, kage.state);
            Assert.Greater(HudReader.PetalRainFrame(kage), 0);
            Run(loop, 26);
            Assert.Greater((kage.Pos.x - start) * side, .75f);
            input.Add(6, buttons: "G");
            Run(loop, 6);
            Assert.IsTrue(kage.IsGuarding);
            for (int i = 0; i < 1100 && HudReader.PetalRainFrame(kage) >= 0; i++)
            {
                kage.meter = 60f;
                // Hit-stop pauses input polling too. Never schedule a press beyond the locked frames.
                if (input.Done) input.Add(1, dy: -1, buttons: "PKSX", ability: 1);
                loop.StepHeadless();
                Assert.IsFalse(kage.IsAttacking);
                Assert.IsNull(kage.ActiveRageArt);
            }
            Assert.AreEqual(548, akari.moveFrame);
            Run(loop, 6);
            Assert.IsFalse(kage.IsAttacking, "No queued attack should leak into the opening");
            input.Add(1, buttons: "S");
            Run(loop, 1);
            Assert.IsTrue(kage.IsAttacking);
        }

        [TestCase(5, false)]
        [TestCase(58, false)]
        [TestCase(73, false)]
        [TestCase(486, false)]
        [TestCase(182, false)]
        [TestCase(182, true)]
        [TestCase(330, false)]
        [TestCase(352, false)]
        [TestCase(352, true)]
        [TestCase(456, false)]
        public void Petal_rain_breaks_to_full_Rage_during_pushback_a_mark_or_stun(int at, bool guard)
        {
            var input = new ScriptedInput();
            var (loop, ctx, kage, akari) = Fight(kageIn: input);
            akari.health = akari.maxHealth * .14f;
            if (guard) input.fallback = new ScriptedInput().Add(1000, buttons: "G");
            // A guarded sequence takes more wall-clock ticks than an unguarded one.
            for (int tick = 0; tick < at + 120 && akari.moveFrame < at; tick++) loop.StepHeadless();
            Assert.AreEqual(at, akari.moveFrame);
            if (at is 58 or 73 or 330 or 486) Assert.IsNotEmpty(ctx.Hazards);
            else Assert.AreEqual(guard ? FState.Blockstun : FState.Hitstun, kage.state);
            float hp = akari.health;
            int arts = 0;
            ctx.Events.Published += e => { if (e.Type == CombatEventType.RageArt && e.Source == kage) arts++; };
            kage.meter = 100f;
            Assert.IsTrue(HudReader.RageCue(kage).On);
            input.Add(1, dy: -1, buttons: "X");
            // A block freezes both fighters. Check the first tick that actually polls the command.
            for (int i = 0; i < 12 && !input.Done; i++) loop.StepHeadless();
            Assert.IsTrue(input.Done);
            Assert.AreEqual(1, arts);
            Assert.AreEqual(0f, kage.meter);
            Assert.AreEqual(-1, HudReader.PetalRainFrame(kage));
            Assert.IsFalse(AkariDirector.Of(akari).RequiemActive);
            Assert.IsFalse(ctx.Hazards.Any(h => h.Alive));
            Run(loop, 170);
            Assert.Less(akari.health, hp);
            Assert.IsEmpty(ctx.Hazards);
        }

        [TestCase(58)]
        [TestCase(330)]
        public void Petal_rain_can_be_evaded_and_an_interruption_releases_the_lane(int at)
        {
            var (loop, ctx, kage, akari) = Fight(1.5f, -1.5f);
            akari.health = akari.maxHealth * .14f;
            for (int tick = 0; tick < at + 120 && akari.moveFrame < at; tick++) loop.StepHeadless();
            float hp = kage.health;
            Assert.AreEqual(1, ctx.Hazards.Count);
            kage.Warp(new Vector2(4f, kage.Pos.y));
            Run(loop, 32);
            Assert.AreEqual(hp, kage.health);
            Assert.AreEqual(1, ctx.Hazards.Count);
            Assert.That(ctx.Hazards[0].Centre.x, Is.EqualTo(4f).Within(.01f));
            akari.QueueForcedMove(AkariFight.Tell);
            Run(loop, 2);
            Assert.IsEmpty(ctx.Hazards);
            Assert.IsFalse(AkariDirector.Of(akari).RequiemActive);
            Run(loop, 55);
            Assert.AreEqual(hp, kage.health);
            Assert.IsTrue(akari.Grounded);
        }

        [Test]
        public void Petal_rain_does_not_follow_Kage_out_of_the_first_flurry()
        {
            var (loop, ctx, kage, akari) = Fight();
            akari.health = akari.maxHealth * .14f;
            int hits = 0;
            ctx.Events.Published += e => { if (e.Type == CombatEventType.Hit && e.Source == akari) hits++; };
            Run(loop, 76);
            Assert.AreEqual(1, hits);
            kage.Warp(new Vector2(-5f, kage.Pos.y));
            Run(loop, 12);
            Assert.AreEqual(1, hits, "the second cut should miss");
        }

        [TestCase(-1f)]
        [TestCase(1f)]
        public void Petal_rain_rebounds_at_either_wall_and_lands_inside_the_court(float side)
        {
            var (loop, ctx, kage, akari) = Fight(side * 7.7f, side * 4.6f);
            akari.health = akari.maxHealth * .14f;
            for (int tick = 0; tick < 600; tick++)
            {
                loop.StepHeadless();
                kage.health = kage.maxHealth;
                Assert.That(akari.Pos.x, Is.InRange(akari.StageLeft, akari.StageRight));
                Assert.IsTrue(float.IsFinite(akari.Pos.y));
                if (akari.moveFrame is 83 or 501)
                    Assert.Greater(side * (kage.Pos.x - akari.Pos.x), .9f);
            }
            Assert.IsTrue(akari.Grounded);
            Assert.IsEmpty(ctx.Hazards);
        }

        [Test]
        public void Petal_rain_hits_twenty_nine_times_across_fourteen_fixed_marks()
        {
            var (loop, ctx, kage, akari) = Fight(-1.35f, 1.05f);
            float floor = akari.Pos.y;
            akari.health = akari.maxHealth * .14f;
            var strikes = new List<int>();
            var locks = new Dictionary<Hazard, Vector2>();
            var contacts = new List<int>();
            int passes = 0;
            float high = 0f, side = Mathf.Sign(akari.Pos.x - kage.Pos.x);
            ctx.Events.Published += e =>
            {
                if (e.Type == CombatEventType.Hit && e.Source == akari) contacts.Add(akari.moveFrame);
            };
            for (int i = 0; i < 720; i++)
            {
                if (!loop.StepHeadless()) continue;
                kage.health = kage.maxHealth;
                if (akari.move != AkariFight.Requiem) continue;
                float delta = akari.Pos.x - kage.Pos.x;
                if (akari.moveFrame <= 500 && Mathf.Abs(delta) > .8f && side * delta < 0f)
                {
                    passes++;
                    side = Mathf.Sign(delta);
                }
                high = Mathf.Max(high, akari.Pos.y - floor);
                if (akari.moveFrame == 515) Assert.IsTrue(akari.Grounded, "the finishing slash lands low");
                foreach (var h in ctx.Hazards.Where(h => h.Owner == akari && h.Alive))
                {
                    if (h.Age == 1) locks.Add(h, h.Centre);
                    Assert.AreEqual(locks[h], h.Centre);
                    if (h.Age == h.TelegraphFrames + 1) strikes.Add(akari.moveFrame);
                }
            }
            Assert.AreEqual(15, passes, "fourteen passes plus the return through the last flurry");
            Assert.That(high, Is.InRange(1.4f, 1.95f), "the dives start overhead");
            Assert.AreEqual(660, AkariFight.Requiem.total);
            CollectionAssert.AreEqual(new[] { 74, 107, 142, 180, 218, 246, 274, 306, 344, 370, 394, 417, 448, 488 }, strikes);
            CollectionAssert.AreEqual(new[]
            {
                74, 80, 107, 113, 142, 148, 180, 186, 218, 246, 274, 306, 312, 344, 350, 356,
                370, 376, 382, 394, 400, 417, 423, 448, 454, 460, 466, 472, 488
            }, contacts);
            Assert.IsTrue(akari.Grounded);
            Assert.IsFalse(AkariDirector.Of(akari).RequiemActive);
            Assert.IsEmpty(ctx.Hazards);
        }

        [Test]
        public void The_Requiem_plays_once_at_15_percent()
        {
            var (loop, _, kage, akari) = Fight();
            System.Action keepKage = () => kage.health = kage.maxHealth;
            akari.health = akari.maxHealth * 0.14f;
            Run(loop, 2, keepKage);
            Assert.AreEqual(3, akari.Phases.Index);
            Assert.AreSame(AkariFight.Requiem, akari.move, "the last entry replaces the shifts still waiting");
            for (int i = 0; i < AkariFight.Requiem.total + 120 && akari.move == AkariFight.Requiem; i++) Run(loop, 1, keepKage);
            Assert.AreNotSame(AkariFight.Requiem, akari.move, "the Requiem ran out");
            akari.health = akari.maxHealth * 0.05f;
            Run(loop, 3, keepKage);
            Assert.AreNotSame(AkariFight.Requiem, akari.move, "once only");
        }

        [Test]
        public void Her_AI_fights_through_every_phase_with_her_own_kit_and_no_error()
        {
            var ai = new AIInputSource { level = 0.8f };
            var (loop, ctx, kage, akari) = Fight(-1.6f, 1.6f, ai);
            var played = new HashSet<string>();
            System.Action each = () =>
            {
                kage.health = kage.maxHealth;
                if (akari.IsAttacking) played.Add(akari.move.id);
            };
            float[] at = { 1f, 0.6f, 0.3f, 0.12f };
            for (int p = 0; p < at.Length; p++)
            {
                akari.health = akari.maxHealth * at[p];
                Run(loop, 60 * 25, () => { each(); if (akari.health < akari.maxHealth * at[p] * 0.9f) akari.health = akari.maxHealth * at[p]; });
                Assert.AreEqual(p, akari.Phases.Index);
            }
            var hers = new HashSet<string>(AkariStyle.Moves);
            var stray = played.Where(id => !hers.Contains(id)).ToArray();
            Assert.IsEmpty(stray, "only her own moves: " + string.Join(", ", stray));
            int sigs = AkariFight.PhaseISignatures.Concat(AkariFight.PhaseIISignatures).Concat(AkariFight.PhaseIIISignatures).Count(played.Contains);
            Assert.GreaterOrEqual(sigs, 8, "her signatures come up: " + string.Join(", ", played));
            Assert.IsTrue(played.Contains(AkariFight.ShiftIIId) && played.Contains(AkariFight.ShiftIIIId) && played.Contains(AkariFight.RequiemId), "the shifts and the Requiem played: " + string.Join(", ", played));
        }

        // ================================================================ the drawing (edit mode: the cue players driven directly)

        [Test]
        public void Every_effect_of_hers_builds_over_its_whole_life_in_every_phase_with_no_bad_vertex()
        {
            var (_, _, kage, akari) = Fight();
            var go = new GameObject("AkariVfx");
            go.transform.SetParent(_root.transform, false);
            var v = go.AddComponent<Vfx>();
            typeof(Vfx).GetMethod("Awake", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(v, null);
            Vfx.I = v;
            var follow = new GameObject("Follow").transform;
            follow.SetParent(_root.transform, false);
            follow.position = new Vector3(0f, 0.5f, 0f);
            var ids = AkariFight.AllCueIds.ToArray();
            Assert.Greater(ids.Length, 60);
            for (int phase = 0; phase < 4; phase++)
            {
                akari.Phases.JumpTo(phase);
                foreach (var id in ids)
                {
                    var player = AkariFight.PlayerOf(id);
                    Assert.IsNotNull(player, id);
                    var args = new CueArgs
                    {
                        owner = akari, dir = new Vector2(phase % 2 == 0 ? 1f : -1f, 0.2f), scale = 1f, seconds = 0.8f, size = new Vector2(2.1f, 2.6f), follow = follow,
                    };
                    player(akari.Pos + Vector2.up * 1.1f, args);
                }
            }
            var live = (System.Collections.IList)typeof(Vfx).GetField("_live", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(v);
            Assert.Greater(live.Count, 200, "the effects are alive");
            var fxType = typeof(Vfx).GetNestedType("Fx", System.Reflection.BindingFlags.NonPublic);
            var tField = fxType.GetField("t");
            var lifeField = fxType.GetField("life");
            for (int step = 0; step <= 90; step++)
            {
                if (step == 45) Object.DestroyImmediate(follow.gameObject);       // what they ride is gone: they end, never hang
                for (int i = 0; i < live.Count; i++)
                {
                    var fx = live[i];
                    float life = (float)lifeField.GetValue(fx);
                    float t = Mathf.Min(life, step / 60f);
                    if ((float)tField.GetValue(fx) >= life) continue;
                    tField.SetValue(fx, t);
                    fx.GetType().GetMethod("Tick").Invoke(fx, new object[] { Mathf.Clamp01(t / Mathf.Max(1e-3f, life)) });
                    foreach (var fi in fx.GetType().GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic))
                    {
                        if (fi.FieldType != typeof(Ribbon) || fi.GetValue(fx) is not Ribbon rib) continue;
                        foreach (var p in rib.mesh.vertices)
                            Assert.IsTrue(float.IsFinite(p.x) && float.IsFinite(p.y), $"{fx.GetType().Name}.{fi.Name} at step {step}");
                    }
                }
            }
            int riding = 0;
            for (int i = 0; i < live.Count; i++)
                if ((float)tField.GetValue(live[i]) < (float)lifeField.GetValue(live[i]) && (float)lifeField.GetValue(live[i]) > 2f) riding++;
            Assert.AreEqual(0, riding, "every long effect that rode the destroyed transform ended with it");
        }
    }
}
