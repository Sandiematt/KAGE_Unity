using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// SAN-173: Act I's four sub-bosses have none of their old effects, and every attack that would have gone invisible still shows: the
    /// game's plain telegraph and strike for their hazards, a plain shape for their projectiles. Their cues keep their sounds. Each cue a fight
    /// plays is presented through its registered player onto a fresh effects layer, as the game presents it outside EditMode.
    /// </summary>
    public class SubBossStrippedVfxTests
    {
        const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic;

        sealed class StandStill : IInputSource
        {
            public void Sample() { }
            public FrameInput Poll(Fighter self) => default;
        }

        readonly List<GameObject> _roots = new();
        SimulationMode2D _simMode;
        Vfx _prevVfx;
        CueObserver _present;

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
            if (_present != null) EffectCues.Played -= _present;
            _present = null;
            foreach (var go in _roots) if (go != null) Object.DestroyImmediate(go);
            _roots.Clear();
            Vfx.I = _prevVfx;
            GameFeel.ManualClock = null;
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
            var b = new FightBuilder(Root("Stripped_" + bossId).transform, 5173, manualClock: true);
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

        /// <summary>A fresh effects layer, made current: whatever a player draws shows up in <see cref="Drawn"/>.</summary>
        Vfx Layer()
        {
            var v = Root("StrippedVfx").AddComponent<Vfx>();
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

        static void Run(FightLoop loop, Fighter kage, int frames, System.Action each)
        {
            for (int i = 0; i < frames; i++)
            {
                kage.health = kage.maxHealth;
                loop.StepHeadless();
                each();
            }
        }

        // ------------------------------------------------------------------------------------------------ the old effects are gone

        static IEnumerable<string> HazardCues => new[]
        {
            KuroeAbilities.InkLineMarkCue, KuroeAbilities.InkLineStrikeCue, KuroeAbilities.RedactionMarkCue, KuroeAbilities.RedactionBoltCue,
            GaranAbilities.ShockCue, GaranAbilities.ShikoLineMarkCue, GaranAbilities.ShikoLineStrikeCue,
            HisameAbilities.InazumaMarkCue, HisameAbilities.InazumaDetonateCue,
            ShidenAbilities.ShockCue,
        };

        static string[] CuesOf(string id) => id == Kuroe.Id ? KuroeAbilities.CueIds : id == Garan.Id ? GaranAbilities.CueIds
            : id == Hisame.Id ? HisameAbilities.CueIds : ShidenAbilities.CueIds;

        [TestCase(Kuroe.Id)]
        [TestCase(Garan.Id)]
        [TestCase(Hisame.Id)]
        [TestCase(Shiden.Id)]
        public void A_sub_boss_cue_that_marks_no_hazard_draws_nothing_in_either_phase(string id)
        {
            var (_, _, _, boss) = Spawn(id);
            var v = Layer();
            var drew = new List<string>();
            for (int phase = 0; phase < 2; phase++)
            {
                if (phase == 1) boss.Phases.JumpTo(1);
                foreach (var cue in CuesOf(id).Except(HazardCues))
                {
                    var ink = Present(v, cue, boss.Pos + Vector2.up, Args(boss));
                    if (!ink.Nothing) drew.Add($"{cue} (phase {phase + 1}): {ink}");
                }
            }
            CollectionAssert.IsEmpty(drew);
        }

        [TestCase(Kuroe.Id, SubBossAura.Kind.Kuroe)]
        [TestCase(Garan.Id, SubBossAura.Kind.Garan)]
        [TestCase(Hisame.Id, SubBossAura.Kind.Hisame)]
        [TestCase(Shiden.Id, SubBossAura.Kind.Shiden)]
        public void A_sub_boss_has_no_aura_and_no_phase_burst(string id, SubBossAura.Kind kind)
        {
            var (_, _, _, boss) = Spawn(id);
            var v = Layer();
            var aura = boss.GetComponent<SubBossAura>();
            var update = typeof(SubBossAura).GetMethod("Update", Hidden);
            var due = typeof(SubBossAura).GetField("_next", Hidden);
            var before = new Ink(v);

            for (int i = 0; i < 20; i++) { due.SetValue(aura, 0f); update.Invoke(aura, null); }
            boss.Phases.JumpTo(1);
            for (int i = 0; i < 20; i++) { due.SetValue(aura, 0f); update.Invoke(aura, null); }

            Assert.AreEqual(kind, aura.BossKind);
            Assert.AreEqual(1, aura.Level, "the phase state still follows the fight");
            var ink = new Ink(v) - before;
            Assert.IsTrue(ink.Nothing, ink.ToString());
        }

        [TestCase(Kuroe.Id)]
        [TestCase(Garan.Id)]
        [TestCase(Hisame.Id)]
        [TestCase(Shiden.Id)]
        public void A_sub_boss_has_no_weapon_trail(string id)
        {
            var (_, _, _, boss) = Spawn(id);
            Layer();
            Assert.IsNotNull(boss.Look, "with no look of its own a fighter would get the generic trails");
            var parent = Root("Trails").transform;
            float clock = 0f;
            SampledTrail.TestClock = () => clock;
            try
            {
                foreach (TrailSlot slot in System.Enum.GetValues(typeof(TrailSlot)))
                {
                    var trail = boss.Look.Trail(boss, slot, parent, 0);
                    Assert.IsNotNull(trail, slot + " would fall back to the generic trail");
                    for (int f = 0; f < 8; f++)
                    {
                        clock += 1f / 60f;
                        trail.Tick(true, new Vector2(f * 0.1f, 1f), new Vector2(f * 0.2f, 1.6f));
                    }
                    Assert.IsEmpty(parent.GetComponentsInChildren<MeshFilter>(true).Where(m => m.sharedMesh != null && m.sharedMesh.vertexCount > 0),
                        slot + " drew a trail");
                    trail.Dispose();
                }
            }
            finally { SampledTrail.TestClock = null; }
        }

        [TestCase(Kuroe.Id)]
        [TestCase(Garan.Id)]
        [TestCase(Hisame.Id)]
        [TestCase(Shiden.Id)]
        public void A_sub_boss_blow_lands_and_is_guarded_with_the_shared_sparks(string id)
        {
            var (_, _, _, boss) = Spawn(id);
            var v = Layer();
            var before = new Ink(v);
            var window = new HitWindow { heavy = true, knockdown = true };
            Assert.IsFalse(boss.Look != null && boss.Look.Hit(boss, Vector2.up, Vector2.right, window, true), "the shared hit burst plays");
            Assert.IsFalse(boss.Look != null && boss.Look.Block(boss, Vector2.up, Vector2.right, window), "the shared guard spark plays");
            var ink = new Ink(v) - before;
            Assert.IsTrue(ink.Nothing, ink.ToString());
        }

        // ------------------------------------------------------------------------------------------------ hazards stay visible

        [TestCase(Kuroe.Id, "kuroe.sumiNidan.storm", "kuroe.sumiNidan.inkLine")]
        [TestCase(Kuroe.Id, "kuroe.thunderRedaction", "kuroe.thunderRedaction.seal")]
        [TestCase(Garan.Id, "stormFist", GaranAbilities.ShockId)]
        [TestCase(Garan.Id, "garan.shikoStomp", GaranAbilities.ShikoSparkId)]
        [TestCase(Hisame.Id, "hisame.inazumaStep", "hisame.inazumaStep.slash")]
        [TestCase(Shiden.Id, "vanguardBreak", ShidenAbilities.ShockId)]
        public void A_sub_boss_hazard_shows_the_plain_telegraph_and_strike(string id, string moveName, string hazardId)
        {
            var (loop, ctx, kage, boss) = Spawn(id, -1.2f, 1.2f);
            var move = moveName == "kuroe.sumiNidan.storm" ? KuroeAbilities.SumiNidanStormMove : AbilityCatalog.Get(moveName).move;
            var v = Layer();
            var shown = new Dictionary<string, Ink>();
            var played = new List<(string cue, Vector2 pos, CueArgs args)>();
            _present = (string cue, Vector2 pos, in CueArgs a) =>
            {
                if (a.owner != boss) return;
                var ink = Present(v, cue, pos, a);
                played.Add((cue, pos, a));
                shown[cue] = ink;
            };
            EffectCues.Played += _present;

            boss.StartMove(move);
            Hazard hazard = null;
            bool marked = false;
            Run(loop, kage, 120, () =>
            {
                var h = ctx.Hazards.FirstOrDefault(x => x.Def.id == hazardId);
                if (h == null) return;
                hazard = h;
                if (h.Phase == HazardPhase.Telegraph) marked = h.GetComponentInChildren<HazardMark>() != null;
            });

            Assert.IsNotNull(hazard, moveName + " lays " + hazardId);
            Assert.IsTrue(marked, "the plain ground mark shows through the telegraph");

            var strike = played.LastOrDefault(p => p.cue == hazard.Def.strikeCue);
            Assert.IsNotNull(strike.cue, "the hazard struck");
            var plain = Present(Layer(), "VFX_Kage_HazardStrike", strike.pos, strike.args);
            var own = shown[hazard.Def.strikeCue];
            Assert.AreEqual(plain.live, own.live, "strike rings");
            Assert.AreEqual(plain.batched, own.batched, "strike ribbons");
            Assert.AreEqual(plain.particles, own.particles, "strike dust");
        }

        // ------------------------------------------------------------------------------------------------ projectiles stay visible

        [TestCase(Kuroe.Id, "kuroe.bokuseki", KuroeAbilities.InkWaveProjectileId)]
        [TestCase(Hisame.Id, "hisame.rainGust", HisameAbilities.RainGustProjectileId)]
        [TestCase(Hisame.Id, "smokeBomb", HisameAbilities.SmokeProjectileId)]
        [TestCase(Shiden.Id, "shiden.raijinLance", ShidenAbilities.RaijinWaveId)]
        public void A_sub_boss_projectile_shows_a_plain_shape_for_its_whole_flight(string id, string moveName, string projectileId)
        {
            var (loop, ctx, kage, boss) = Spawn(id, -4f, 3f);
            kage.ResetForRound(-7f, 1f); kage.BeginFight();
            boss.StartMove(AbilityCatalog.Get(moveName).move);
            int frames = 0, bare = 0;
            float radius = 0f, halfSize = 0f;
            Run(loop, kage, 150, () =>
            {
                foreach (var p in ctx.Projectiles.Where(p => p.Def.id == projectileId))
                {
                    frames++;
                    var shape = p.GetComponentsInChildren<MeshRenderer>()
                        .Select(r => r.GetComponent<MeshFilter>().sharedMesh)
                        .FirstOrDefault(m => m != null && m.vertexCount > 0);
                    if (shape == null) { bare++; continue; }
                    radius = p.Def.radius;
                    halfSize = shape.bounds.extents.y;
                }
            });
            Assert.Greater(frames, 10, moveName + " throws " + projectileId);
            Assert.AreEqual(0, bare, "frames of its flight with nothing to see");
            Assert.AreEqual(radius, halfSize, radius * 0.2f, "the shape is the size of what can hurt");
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
            var (_, ctx, _, boss) = Spawn(Kuroe.Id);
            Layer();
            var wrong = new List<string>();
            var stub = AudioClip.Create("stub", 64, 1, 44100, false);
            foreach (var (cue, sound) in Sounds)
            {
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
