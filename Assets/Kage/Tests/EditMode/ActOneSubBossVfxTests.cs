using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// Shared EditMode verification for Act I's four sub-bosses (Kuroe, Garan, Hisame, Shiden) against their VFX contract:
    /// cue registration and sounds, dedicated <see cref="CombatLook"/> with sprite trails and own hit/block drawings,
    /// custom projectile and hazard visuals (no plain disc or <see cref="HazardMark"/>), <see cref="SubBossAura"/> phase-two
    /// escalation and burst, per-move effect/particle budgets and cleanup, interrupt cleanup within 8 frames,
    /// <see cref="HazardDef.endsWithMove"/> mark cleanup on early death, and Raikon's unchanged Storm Break shock.
    /// </summary>
    public class ActOneSubBossVfxTests
    {
        const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic;
        const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        const int MaxLiveEffects = 18;
        const int MaxParticles = 40;
        const int PostMoveDrainFrames = 90; // 1.5 s at 60 FPS

        sealed class StandStill : IInputSource
        {
            public void Sample() { }
            public FrameInput Poll(Fighter self) => default;
        }

        readonly List<GameObject> _roots = new();
        SimulationMode2D _simMode;
        Vfx _prevVfx;

        static readonly string[] Bosses = { Kuroe.Id, Garan.Id, Hisame.Id, Shiden.Id };

        [SetUp]
        public void SetUp()
        {
            _simMode = Physics2D.simulationMode;
            _prevVfx = Vfx.I;
            foreach (var id in Bosses) CharacterCatalog.Get(id);
            CharacterCatalog.Get(Raikon.Id);
            KuroeAbilities.RegisterCues();
            GaranAbilities.RegisterCues();
            HisameAbilities.RegisterCues();
            ShidenAbilities.RegisterCues();
            RaikonAbilities.RegisterCues();
            typeof(Hazard).GetMethod("RegisterCues", Hidden).Invoke(null, null);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var go in _roots) if (go != null) Object.DestroyImmediate(go);
            _roots.Clear();
            Vfx.I = _prevVfx;
            GameFeel.ManualClock = null;
            SampledTrail.TestClock = null;
            Physics2D.simulationMode = _simMode;
        }

        // ------------------------------------------------------------------------------------------------ harness

        GameObject Root(string name)
        {
            var go = new GameObject(name);
            _roots.Add(go);
            return go;
        }

        (FightLoop loop, FightContext ctx, Fighter kage, Fighter boss) Spawn(string bossId, float kageX = -1.5f, float bossX = 1.5f)
        {
            var b = new FightBuilder(Root("ActOneVfx_" + bossId).transform, 5173, manualClock: true);
            b.AddGround();
            var kage = b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, new StandStill());
            var boss = b.Spawn(CharacterCatalog.Get(bossId), 1, new StandStill());
            var ctx = b.Build();
            ctx.Begin();
            kage.ResetForRound(kageX, 1f); kage.BeginFight();
            boss.ResetForRound(bossX, -1f); boss.BeginFight();
            b.Loop.StepHeadless();
            return (b.Loop, ctx, kage, boss);
        }

        /// <summary>A fresh effects layer, made current: whatever a player draws shows up in <see cref="Ink"/>.</summary>
        Vfx Layer()
        {
            var v = Root("ActOneTestVfx").AddComponent<Vfx>();
            typeof(Vfx).GetMethod("Awake", Hidden).Invoke(v, null);
            Vfx.I = v;
            return v;
        }

        /// <summary>Everything an effect can leave behind: live effects, batched ribbons, particles and new objects.</summary>
        readonly struct Ink
        {
            public readonly int live, batched, particles, objects;

            public Ink(Vfx v)
            {
                live = ((IList)typeof(Vfx).GetField("_live", Hidden).GetValue(v)).Count;
                batched = 0;
                foreach (var batch in (IList)typeof(Vfx).GetField("_dynBatchList", Hidden).GetValue(v))
                    batched += ((IList)batch.GetType().GetField("items").GetValue(batch)).Count;
                particles = v.GetComponentsInChildren<ParticleSystem>(true).Sum(p => p.particleCount);
                objects = Resources.FindObjectsOfTypeAll<Transform>().Length;
            }

            Ink(int l, int b, int p, int o) { live = l; batched = b; particles = p; objects = o; }
            public static Ink operator -(Ink a, Ink b) => new(a.live - b.live, a.batched - b.batched, a.particles - b.particles, a.objects - b.objects);
            public bool Nothing => live == 0 && batched == 0 && particles == 0 && objects == 0;
            public override string ToString() => $"live {live}, batched {batched}, particles {particles}, objects {objects}";
        }

        static Dictionary<string, CuePlayer> Players => (Dictionary<string, CuePlayer>)typeof(EffectCues).GetField("Players", Hidden).GetValue(null);

        static Ink Present(Vfx v, string cue, Vector2 pos, in CueArgs args)
        {
            var before = new Ink(v);
            Players[cue](pos, args);
            return new Ink(v) - before;
        }

        CueArgs Args(Fighter owner) => new()
        {
            owner = owner, dir = Vector2.right, scale = 1f, seconds = 0.4f, size = new Vector2(1.5f, 0.5f), follow = Root("CueFollow").transform,
        };

        static string[] CuesOf(string id) => id == Kuroe.Id ? KuroeAbilities.CueIds : id == Garan.Id ? GaranAbilities.CueIds
            : id == Hisame.Id ? HisameAbilities.CueIds : ShidenAbilities.CueIds;

        static string BossPrefix(string id) => id switch
        {
            Kuroe.Id => "Kuroe",
            Garan.Id => "Garan",
            Hisame.Id => "Hisame",
            Shiden.Id => "Shiden",
            _ => id,
        };

        static MoveDef MoveByName(Fighter boss, string moveName) =>
            moveName == "kuroe.sumiNidan.storm" ? KuroeAbilities.SumiNidanStormMove
            : AbilityCatalog.Get(moveName)?.move ?? boss.moves.All.FirstOrDefault(m => m != null && m.id == moveName);

        static List<string> LiveBossEffects(ActTwoMotifRun run, string prefix)
        {
            var alive = new List<string>();
            foreach (var fx in run.Live)
            {
                var go = (GameObject)fx.GetType().GetField("go", Any)?.GetValue(fx);
                if (go != null && go.name.StartsWith(prefix, System.StringComparison.OrdinalIgnoreCase))
                    alive.Add(go.name);
            }
            if (typeof(Vfx).GetField("_dynBatchList", Any)?.GetValue(run.vfx) is IList batches)
            {
                foreach (var batch in batches)
                {
                    if (batch.GetType().GetField("items", Any)?.GetValue(batch) is not IList items) continue;
                    foreach (var fx in items)
                    {
                        var name = fx.GetType().GetField("name", Any)?.GetValue(fx) as string;
                        if (name != null && name.StartsWith(prefix, System.StringComparison.OrdinalIgnoreCase))
                            alive.Add(name);
                    }
                }
            }
            return alive;
        }

        static List<MoveDef> PhaseMoves(Fighter boss, int phase)
        {
            var list = new List<MoveDef>();
            void Add(MoveDef m)
            {
                if (m != null && !list.Contains(m)) list.Add(m);
            }
            var p = boss.Phases.Boss.phases[phase];
            if (p.abilities != null)
                foreach (var ab in p.abilities)
                {
                    var m = AbilityCatalog.Get(ab)?.move;
                    if (m == null) continue;
                    Add(m.variantFor?.Invoke(boss) ?? m);
                }
            Add(p.enterMove);
            foreach (var m in boss.moves.All) Add(m);
            for (int i = 0; i < list.Count; i++)
                foreach (var next in new[] { list[i].then, list[i].onContact, list[i].counterAnswer, list[i].braceAnswer })
                    Add(next);
            return list;
        }

        static void ClearRun(ActTwoMotifRun run)
        {
            foreach (var h in run.context.Hazards.ToArray()) if (h != null) h.Kill();
            foreach (var p in run.context.Projectiles.ToArray()) if (p != null) p.Kill();
            var live = run.Live;
            var goF = typeof(Vfx).GetNestedType("Fx", Hidden)?.GetField("go", Any);
            for (int i = live.Count - 1; i >= 0; i--)
            {
                var fx = live[i];
                var go = (GameObject)goF?.GetValue(fx);
                live.RemoveAt(i);
                if (go != null) Object.DestroyImmediate(go);
                else fx.GetType().GetMethod("Kill", Any)?.Invoke(fx, null);
            }
            if (typeof(Vfx).GetField("_dynBatchList", Any)?.GetValue(run.vfx) is IList batches)
                foreach (var batch in batches)
                    (batch.GetType().GetField("items", Any)?.GetValue(batch) as IList)?.Clear();
            typeof(Vfx).GetMethod("FlushDynBatches", Hidden)?.Invoke(run.vfx, null);
            foreach (var ps in run.vfx.GetComponentsInChildren<ParticleSystem>(true)) ps.Clear(false);
            run.maxLive = 0;
            run.maxParticles = 0;
            run.badMesh = null;
            run.played.Clear();
        }

        static void ResetFighters(ActTwoMotifRun run, int phase, float gap)
        {
            var saved = Vfx.I;
            Vfx.I = null;
            run.kage.ResetForRound(-gap, 1f);
            run.kage.BeginFight();
            run.boss.ResetForRound(0f, -1f);
            run.boss.BeginFight();
            if (phase > 0) run.boss.Phases?.JumpTo(phase);
            Vfx.I = saved;
        }

        static void PutInHitstun(Fighter kage, Fighter boss)
        {
            var w = new HitWindow
            {
                dmg = 1, level = HitLevel.Unblockable, stun = 26, kb = new Vector2(1.4f, 0f),
                heavy = true, keepsFeet = true, sword = true, points = new[] { HitPoint.Blade },
            };
            boss.ReceiveHit(new HitInfo
            {
                attacker = kage, w = w, dmg = 1, kb = new Vector2(w.kb.x * kage.facing, 0f),
                contact = boss.Pos + Vector2.up * 1.1f, moveId = "act1_interrupt", window = -1,
            });
        }

        // ------------------------------------------------------------------------------------------------ registration and looks

        [Test]
        public void Every_sub_boss_cue_is_registered()
        {
            var missing = new List<string>();
            foreach (var id in Bosses)
                foreach (var cue in CuesOf(id))
                    if (!EffectCues.IsRegistered(cue)) missing.Add($"{id}: {cue}");
            CollectionAssert.IsEmpty(missing, "unregistered sub-boss cues");
        }

        [Test]
        public void Every_sub_boss_has_its_own_CombatLook_with_sprite_trails()
        {
            var expected = new (string id, System.Type type)[]
            {
                (Kuroe.Id, typeof(KuroeLook)),
                (Garan.Id, typeof(GaranLook)),
                (Hisame.Id, typeof(HisameLook)),
                (Shiden.Id, typeof(ShidenLook)),
            };
            var wrong = new List<string>();
            foreach (var (id, type) in expected)
            {
                var look = CombatLook.For(id);
                if (look == null) { wrong.Add($"{id}: CombatLook.For returned null"); continue; }
                if (look.GetType() != type) wrong.Add($"{id}: expected {type.Name}, got {look.GetType().Name}");
                if (!look.SpriteTrail) wrong.Add($"{id}: SpriteTrail is false");
            }
            CollectionAssert.IsEmpty(wrong);
        }

        [Test]
        public void Each_sub_boss_look_draws_its_own_landed_and_guarded_blows()
        {
            var failures = new List<string>();
            foreach (var id in Bosses)
            {
                var (_, _, _, boss) = Spawn(id);
                var v = Layer();
                if (boss.Look == null) { failures.Add($"{id}: boss.Look is null"); continue; }
                var window = new HitWindow { heavy = true, knockdown = true, points = new[] { HitPoint.Blade } };

                var beforeHit = new Ink(v);
                bool hitHandled = boss.Look.Hit(boss, boss.Pos + Vector2.up, Vector2.left, window, true);
                var hitInk = new Ink(v) - beforeHit;
                if (!hitHandled) failures.Add($"{id}: Look.Hit returned false");
                if (hitInk.Nothing) failures.Add($"{id}: Look.Hit drew nothing");

                var beforeBlock = new Ink(v);
                bool blockHandled = boss.Look.Block(boss, boss.Pos + Vector2.up, Vector2.left, window);
                var blockInk = new Ink(v) - beforeBlock;
                if (!blockHandled) failures.Add($"{id}: Look.Block returned false");
                if (blockInk.Nothing) failures.Add($"{id}: Look.Block drew nothing");
            }
            CollectionAssert.IsEmpty(failures);
        }

        // ------------------------------------------------------------------------------------------------ aura and phase two

        [Test]
        public void Sub_boss_aura_tracks_phase_and_draws_on_entering_phase_two()
        {
            var expected = new (string id, SubBossAura.Kind kind)[]
            {
                (Kuroe.Id, SubBossAura.Kind.Kuroe),
                (Garan.Id, SubBossAura.Kind.Garan),
                (Hisame.Id, SubBossAura.Kind.Hisame),
                (Shiden.Id, SubBossAura.Kind.Shiden),
            };
            var failures = new List<string>();
            foreach (var (id, kind) in expected)
            {
                var (_, _, _, boss) = Spawn(id);
                var v = Layer();
                var aura = boss.GetComponent<SubBossAura>();
                if (aura == null) { failures.Add($"{id}: missing SubBossAura"); continue; }
                if (aura.BossKind != kind) failures.Add($"{id}: expected aura Kind {kind}, got {aura.BossKind}");
                if (aura.Level != 0) failures.Add($"{id}: expected phase 1 aura level 0, got {aura.Level}");

                var before = new Ink(v);
                boss.Phases.JumpTo(1);
                var burst = new Ink(v) - before;

                if (aura.Level != 1) failures.Add($"{id}: expected phase 2 aura level 1, got {aura.Level}");
                if (burst.Nothing) failures.Add($"{id}: entering phase 2 drew nothing");
            }
            CollectionAssert.IsEmpty(failures);
        }

        // ------------------------------------------------------------------------------------------------ projectiles and hazards

        static readonly (string bossId, string moveName, string projectileId)[] Projectiles =
        {
            (Kuroe.Id, "kuroe.bokuseki", KuroeAbilities.InkWaveProjectileId),
            (Hisame.Id, "hisame.rainGust", HisameAbilities.RainGustProjectileId),
            (Hisame.Id, "smokeBomb", HisameAbilities.SmokeProjectileId),
            (Shiden.Id, "shiden.raijinLance", ShidenAbilities.RaijinWaveId),
        };

        [Test]
        public void No_sub_boss_projectile_uses_the_plain_disc()
        {
            var failures = new List<string>();
            foreach (var (id, moveName, projectileId) in Projectiles)
            {
                using var run = new ActTwoMotifRun(id, 7f, bossX: 3f);
                var move = MoveByName(run.boss, moveName);
                if (move == null) { failures.Add($"{id}: missing move {moveName}"); continue; }
                run.boss.StartMove(move);

                int frames = 0, plainFrames = 0, invisibleFrames = 0;
                for (int i = 0; i < 150; i++)
                {
                    run.Step();
                    foreach (var p in run.context.Projectiles.Where(x => x.Def.id == projectileId))
                    {
                        frames++;
                        var meshes = p.GetComponentsInChildren<MeshFilter>(true)
                            .Select(mf => mf.sharedMesh)
                            .Where(m => m != null && m.vertexCount > 0)
                            .ToArray();
                        if (meshes.Any(m => m.name == "PlainProjectile")) plainFrames++;
                        bool hasCustomMesh = meshes.Any(m => m.name != "PlainProjectile");
                        bool hasVfx = run.LiveCount > 0 || run.vfx.GetComponentsInChildren<ParticleSystem>(true).Any(ps => ps.particleCount > 0);
                        if (!hasCustomMesh && !hasVfx) invisibleFrames++;
                    }
                    if (frames > 0 && run.context.Projectiles.Count == 0) break;
                }
                if (frames <= 5) failures.Add($"{id} {moveName}: expected projectile {projectileId} to fly (saw {frames} frames)");
                if (plainFrames > 0) failures.Add($"{id} {moveName} ({projectileId}): still used PlainProjectile disc on {plainFrames}/{frames} frames");
                if (invisibleFrames > 0) failures.Add($"{id} {moveName} ({projectileId}): drew nothing on {invisibleFrames}/{frames} flight frames");
            }
            CollectionAssert.IsEmpty(failures);
        }

        static readonly (string bossId, int phase, string moveName, string hazardId)[] Hazards =
        {
            (Kuroe.Id, 1, "kuroe.sumiNidan.storm", "kuroe.sumiNidan.inkLine"),
            (Kuroe.Id, 1, "kuroe.thunderRedaction", "kuroe.thunderRedaction.seal"),
            (Kuroe.Id, 1, CloseQuarters.RedLine, "kuroe.redLine.ink"),
            (Garan.Id, 0, "stormFist", GaranAbilities.ShockId),
            (Garan.Id, 0, "garan.shikoStomp", GaranAbilities.ShikoSparkId),
            (Garan.Id, 1, "garan.quake", GaranAbilities.QuakeShockId),
            (Garan.Id, 1, "garan.faultFist", "garan.faultline"),
            (Hisame.Id, 1, "hisame.inazumaStep", "hisame.inazumaStep.slash"),
            (Shiden.Id, 0, "vanguardBreak", ShidenAbilities.ShockId),
            (Shiden.Id, 0, "shiden.skyfall", ShidenAbilities.SkyfallShockId),
        };

        [Test]
        public void No_sub_boss_hazard_shows_a_plain_HazardMark()
        {
            var failures = new List<string>();
            foreach (var (id, phase, moveName, hazardId) in Hazards)
            {
                using var run = new ActTwoMotifRun(id, 2.2f);
                if (phase > 0) ResetFighters(run, phase, 2.2f);
                var move = MoveByName(run.boss, moveName);
                if (move == null) { failures.Add($"{id}: missing move {moveName}"); continue; }
                run.boss.StartMove(move);

                bool seen = false, sawPlainMark = false, sawStruck = false;
                for (int i = 0; i < 160; i++)
                {
                    run.Step();
                    var h = run.context.Hazards.FirstOrDefault(x => x.Def.id == hazardId);
                    if (h != null)
                    {
                        seen = true;
                        if (h.GetComponentInChildren<HazardMark>(true) != null) sawPlainMark = true;
                        if (h.Phase == HazardPhase.Strike || h.Struck) sawStruck = true;
                    }
                    else if (seen && sawStruck) break;
                }
                if (!seen) failures.Add($"{id} {moveName}: did not spawn hazard {hazardId}");
                if (sawPlainMark) failures.Add($"{id} {moveName} ({hazardId}): still showed a plain HazardMark");
                if (seen && !sawStruck) failures.Add($"{id} {moveName} ({hazardId}): hazard never reached its strike");
            }
            CollectionAssert.IsEmpty(failures);
        }

        // ------------------------------------------------------------------------------------------------ budget and cleanup

        [TestCase(Kuroe.Id)]
        [TestCase(Garan.Id)]
        [TestCase(Hisame.Id)]
        [TestCase(Shiden.Id)]
        public void Every_move_stays_within_the_effect_budget_and_clears_after_ending(string id)
        {
            string prefix = BossPrefix(id);
            var failures = new List<string>();
            using var run = new ActTwoMotifRun(id, 1.5f, contacts: true);
            float gap = run.boss.Character.fightRange > 0f ? Mathf.Min(run.boss.Character.fightRange, 1.6f) : 1.3f;

            for (int phase = 0; phase < 2; phase++)
            {
                ResetFighters(run, phase, gap);
                var moves = PhaseMoves(run.boss, phase);
                foreach (var move in moves)
                {
                    ResetFighters(run, phase, gap);
                    ClearRun(run);
                    if (move.airborne) run.boss.rb.position = run.boss.transform.position = new Vector2(run.boss.Pos.x, 1.1f);
                    run.boss.StartMove(move);
                    run.PlayOut(240);
                    for (int i = 0; i < PostMoveDrainFrames && (LiveBossEffects(run, prefix).Count > 0 || run.context.Hazards.Count > 0 || run.context.Projectiles.Count > 0); i++)
                        run.Step();

                    string tag = $"{id} P{phase + 1} {move.id}";
                    if (run.maxLive > MaxLiveEffects)
                        failures.Add($"{tag}: {run.maxLive} live effects at once (budget {MaxLiveEffects})");
                    if (run.maxParticles > MaxParticles)
                        failures.Add($"{tag}: {run.maxParticles} particles at once (budget {MaxParticles})");
                    if (run.badMesh != null)
                        failures.Add($"{tag}: bad mesh ({run.badMesh})");
                    var leftover = LiveBossEffects(run, prefix);
                    if (leftover.Count > 0)
                        failures.Add($"{tag}: still alive 1.5 s after move end: {string.Join(", ", leftover.Distinct())}");
                }
            }
            CollectionAssert.IsEmpty(failures);
        }

        // ------------------------------------------------------------------------------------------------ interrupt cleanup

        [TestCase(Kuroe.Id)]
        [TestCase(Garan.Id)]
        [TestCase(Hisame.Id)]
        [TestCase(Shiden.Id)]
        public void Interrupting_a_move_before_its_first_hit_clears_its_effects_within_eight_frames(string id)
        {
            string prefix = BossPrefix(id);
            var failures = new List<string>();
            using var run = new ActTwoMotifRun(id, 2.5f, contacts: true);

            for (int phase = 0; phase < 2; phase++)
            {
                ResetFighters(run, phase, 2.5f);
                var moves = PhaseMoves(run.boss, phase).Where(m => m.hits.Count > 0 && m.hits[0].from >= 4).ToList();
                foreach (var move in moves)
                {
                    int firstHit = move.hits[0].from;
                    if (move.Invulnerable(firstHit - 2)) continue;

                    ResetFighters(run, phase, 2.5f);
                    ClearRun(run);
                    if (move.airborne) run.boss.rb.position = run.boss.transform.position = new Vector2(run.boss.Pos.x, 1.1f);
                    run.boss.StartMove(move);

                    int cap = move.total + 20;
                    for (int i = 0; i < cap && run.boss.IsAttacking && run.boss.move == move && run.boss.MoveTime < firstHit - 2f; i++)
                        run.Step();

                    string tag = $"{id} P{phase + 1} {move.id}";
                    if (!run.boss.IsAttacking || run.boss.move != move)
                    {
                        failures.Add($"{tag}: move ended before reaching frame {firstHit - 2}");
                        continue;
                    }

                    PutInHitstun(run.kage, run.boss);
                    if (run.boss.state != FState.Hitstun)
                    {
                        failures.Add($"{tag}: expected Hitstun on interrupt, got {run.boss.state}");
                        continue;
                    }

                    for (int f = 0; f < 8; f++) run.Step();

                    bool independentAlive = run.context.Projectiles.Any(p => p.Owner == run.boss)
                        || run.context.Hazards.Any(h => h.Owner == run.boss && !h.Def.endsWithMove);
                    if (!independentAlive)
                    {
                        var lingering = LiveBossEffects(run, prefix);
                        if (lingering.Count > 0)
                            failures.Add($"{tag}: still alive 8 frames after interrupt: {string.Join(", ", lingering.Distinct())}");
                    }
                }
            }
            CollectionAssert.IsEmpty(failures);
        }

        // ------------------------------------------------------------------------------------------------ endsWithMove hazard cleanup

        static readonly (string bossId, int phase, string moveName, string hazardId)[] EndsWithMoveHazards =
        {
            (Garan.Id, 0, "stormFist", GaranAbilities.ShockId),
            (Garan.Id, 0, "garan.shikoStomp", GaranAbilities.ShikoSparkId),
            (Garan.Id, 1, "garan.quake", GaranAbilities.QuakeShockId),
            (Garan.Id, 1, "garan.faultFist", "garan.faultline"),
            (Shiden.Id, 0, "vanguardBreak", ShidenAbilities.ShockId),
            (Shiden.Id, 0, "shiden.skyfall", ShidenAbilities.SkyfallShockId),
        };

        [Test]
        public void A_hazard_with_endsWithMove_that_dies_before_its_strike_takes_its_mark_with_it()
        {
            var failures = new List<string>();
            foreach (var (id, phase, moveName, hazardId) in EndsWithMoveHazards)
            {
                string prefix = BossPrefix(id);
                using var run = new ActTwoMotifRun(id, 2.5f);
                if (phase > 0) ResetFighters(run, phase, 2.5f);
                var move = MoveByName(run.boss, moveName);
                if (move == null) { failures.Add($"{id}: missing move {moveName}"); continue; }
                run.boss.StartMove(move);

                Hazard hazard = null;
                string strikeCue = null;
                for (int i = 0; i < 120; i++)
                {
                    run.Step();
                    var h = run.context.Hazards.FirstOrDefault(x => x.Def.id == hazardId);
                    if (h != null && h.Phase == HazardPhase.Telegraph && h.Age >= 2)
                    {
                        hazard = h;
                        strikeCue = h.Def.strikeCue;
                        break;
                    }
                }
                string tag = $"{id} {moveName} ({hazardId})";
                if (hazard == null) { failures.Add($"{tag}: hazard never entered telegraph"); continue; }
                if (!hazard.Def.endsWithMove) { failures.Add($"{tag}: expected endsWithMove to be true"); continue; }
                if (hazard.GetComponentInChildren<HazardMark>(true) != null)
                    failures.Add($"{tag}: used plain HazardMark");
                if (LiveBossEffects(run, prefix).Count == 0)
                    failures.Add($"{tag}: drew no boss-named mark while telegraphing");

                PutInHitstun(run.kage, run.boss);
                run.Step();
                if (run.context.Hazards.Any(x => x.Def.id == hazardId))
                {
                    failures.Add($"{tag}: hazard stayed alive after its move was interrupted");
                    continue;
                }
                // Six frames after interrupt is still before the shortest telegraph (13 f) would have ended naturally.
                for (int f = 0; f < 5; f++) run.Step();

                if (strikeCue != null && run.played.Any(p => p.cue == strikeCue))
                    failures.Add($"{tag}: strike cue {strikeCue} fired even though the hazard died early");
                var lingering = LiveBossEffects(run, prefix);
                if (lingering.Count > 0)
                    failures.Add($"{tag}: mark stayed alive after hazard died: {string.Join(", ", lingering.Distinct())}");
            }
            CollectionAssert.IsEmpty(failures);
        }

        // ------------------------------------------------------------------------------------------------ sounds still fire

        static readonly (string cue, string sound)[] Sounds =
        {
            (KuroeAbilities.SealGlintCue, "boss_kuroe_tell_seal"), (KuroeAbilities.InkArcDownCue, "boss_kuroe_brush_down"),
            (KuroeAbilities.InkArcUpCue, "boss_kuroe_brush_up"), (KuroeAbilities.InkPunishCue, "boss_kuroe_ink_cut"),
            (KuroeAbilities.InkSweepCue, "boss_kuroe_brush_down"), (KuroeAbilities.InkSlamCue, "boss_kuroe_ink_slam"),
            (KuroeAbilities.InkSoakCue, "boss_kuroe_charge_ink"), (KuroeAbilities.InkWaveFlightCue, "boss_kuroe_ink_wave"),
            (KuroeAbilities.InkWaveHitCue, "boss_kuroe_ink_splat"), (KuroeAbilities.InkLineMarkCue, "boss_kuroe_tell_seal"),
            (KuroeAbilities.InkLineStrikeCue, "boss_kuroe_ink_cut"), (KuroeAbilities.RedactionMarkCue, "boss_kuroe_tell_seal"),
            (KuroeAbilities.RedactionBoltCue, "boss_kuroe_redaction_bolt"),

            (GaranAbilities.ShockCue, "boss_garan_palm_shock"), (GaranAbilities.ScarChargeCue, "boss_garan_charge_earth"),
            (GaranAbilities.PalmWaveCue, "boss_garan_palm_wave"), (GaranAbilities.HeavyPalmWaveCue, "boss_garan_palm_shock"),
            (GaranAbilities.ShikoChargeCue, "boss_garan_charge_earth"), (GaranAbilities.ShikoStompCue, "boss_garan_shiko_stomp"),
            (GaranAbilities.SeikenCue, "boss_garan_seiken"), (GaranAbilities.GedanKickCue, "boss_garan_gedan"),
            (GaranAbilities.ShikoLineMarkCue, null), (GaranAbilities.ShikoLineStrikeCue, "boss_garan_fissure"),
            (GaranAbilities.ChargeRushCue, "boss_garan_charge_rush"), (GaranAbilities.ClinchSlamCue, "boss_garan_clinch_slam"),

            (HisameAbilities.KochoGlintCue, "boss_hisame_tell_fan"), (HisameAbilities.CrackleCue, "boss_hisame_mist_static"),
            (HisameAbilities.CutGlintCue, "boss_hisame_tell_fan"), (HisameAbilities.SmokeBombCue, "boss_hisame_smoke_lob"),
            (HisameAbilities.SmokeBurstCue, "boss_hisame_mist"), (HisameAbilities.KochoSmokeCue, "boss_hisame_mist"),
            (HisameAbilities.FanSlashCue, "boss_hisame_fan_cut"), (HisameAbilities.StormFanSlashCue, "boss_hisame_storm_fan"),
            (HisameAbilities.FanWheelCue, "boss_hisame_fan_wheel"), (HisameAbilities.RainGhostCue, "boss_hisame_blink_mist"),
            (HisameAbilities.RainGustFlightCue, "boss_hisame_rain_gust"), (HisameAbilities.RainGustHitCue, "boss_hisame_rain_cut"),
            (HisameAbilities.InazumaMarkCue, "boss_hisame_tell_fan"), (HisameAbilities.InazumaDetonateCue, "boss_hisame_rain_cleave"),
            (HisameAbilities.AtemiCue, "boss_hisame_atemi"),

            (ShidenAbilities.ChargeGlintCue, "boss_shiden_tell_tip"), (ShidenAbilities.CrackleCue, "boss_shiden_charge_tip"),
            (ShidenAbilities.ShockCue, "boss_shiden_spear_shock"), (ShidenAbilities.SpearPierceCue, "boss_shiden_pierce"),
            (ShidenAbilities.StormPierceCue, "boss_shiden_storm_pierce"), (ShidenAbilities.RisingFangCue, "boss_shiden_rising_fang"),
            (ShidenAbilities.RaijinWaveFlightCue, "boss_shiden_vanguard_wave"), (ShidenAbilities.MakiBeatCue, "boss_shiden_spear_bind"),
            (ShidenAbilities.LowSweepCue, "boss_shiden_low_sweep"),
        };

        [Test]
        public void Every_sub_boss_cue_still_plays_its_sound()
        {
            CollectionAssert.AreEquivalent(
                KuroeAbilities.CueIds.Concat(GaranAbilities.CueIds).Concat(HisameAbilities.CueIds).Concat(ShidenAbilities.CueIds),
                Sounds.Select(s => s.cue), "the table covers every cue id");
            var owners = new Dictionary<string, (FightContext ctx, Fighter boss)>();
            foreach (var id in Bosses)
            {
                var (_, ctx, _, boss) = Spawn(id);
                foreach (var cue in CuesOf(id)) owners[cue] = (ctx, boss);
            }
            Layer();
            var wrong = new List<string>();
            var stub = AudioClip.Create("stub", 64, 1, 44100, false);
            foreach (var (cue, sound) in Sounds)
            {
                var (ctx, boss) = owners[cue];
                var go = Root("Audio");
                var audio = go.AddComponent<KageAudio>();
                typeof(KageAudio).GetMethod("Awake", Hidden).Invoke(audio, null);
                // three of these keys have no recorded clip yet, so the bank would not show they were asked for: stand one in
                if (sound != null && !audio.Has(sound))
                    ((Dictionary<string, AudioClip[]>)typeof(KageAudio).GetField("_bank", Hidden).GetValue(audio))[sound] = new[] { stub };
                ctx.Audio = audio;
                Players[cue](boss.Pos, Args(boss));
                var heard = ((Dictionary<string, float>)typeof(KageAudio).GetField("_lastPlayed", Hidden).GetValue(audio)).Keys.ToArray();
                if (!heard.SequenceEqual(sound == null ? new string[0] : new[] { sound }))
                    wrong.Add($"{cue}: wanted {sound ?? "silence"}, heard {string.Join(", ", heard)}");
                Object.DestroyImmediate(go);
            }
            Object.DestroyImmediate(stub);
            CollectionAssert.IsEmpty(wrong);
        }

        // ------------------------------------------------------------------------------------------------ Raikon keeps what he shared

        /// <summary>His Storm Break shock was drawn by Garan's cue player. The counts were recorded from it before the sub-boss effects went.</summary>
        [Test]
        public void Raikons_Storm_Break_still_draws_its_slam_and_fissure()
        {
            var (_, _, _, raikon) = Spawn(Raikon.Id);
            var v = Layer();
            Random.InitState(173);
            var ink = Present(v, RaikonAbilities.StormBreakCue, new Vector2(1f, 0f), Args(raikon));
            Assert.AreEqual("live 1, batched 28, particles 35, objects 19", ink.ToString());

            // and every piece of it builds over its whole life
            var flush = typeof(Vfx).GetMethod("FlushDynBatches", Hidden);
            var batches = (IList)typeof(Vfx).GetField("_dynBatchList", Hidden).GetValue(v);
            for (int step = 0; step < 20; step++)
            {
                foreach (var batch in batches)
                    foreach (var item in (IList)batch.GetType().GetField("items").GetValue(batch))
                    {
                        var type = item.GetType();
                        type.GetField("t").SetValue(item, (float)type.GetField("life").GetValue(item) * step / 20f);
                    }
                flush.Invoke(v, null);
            }
        }
    }
}
