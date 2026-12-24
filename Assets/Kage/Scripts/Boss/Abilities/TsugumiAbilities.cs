using Kage.Rules;
using UnityEngine;
using static Kage.BossAbility;

namespace Kage
{
    /// <summary>Tsugumi's seven ability slots (SAN-163 + combat pass). All tells and attacks play on the ordinary move timeline.</summary>
    public static class TsugumiAbilities
    {
        public const string StepId = "courierStep", LungeId = "lunge", FanId = "tsugumiFan";
        public const string DashCutId = "tsugumi.dashCut", RisingKnifeId = "tsugumi.risingKnife";
        public const string BackstepTossId = "tsugumi.backstepToss", GlassScissorId = "tsugumi.glassScissor";

        public const string FanTellCue = "VFX_Kage_CourierFanTell", FanCastCue = "VFX_Kage_CourierFanCast";
        public const string FanContactCue = "VFX_Kage_CourierFanContact";
        public const string StepTellCue = "VFX_Kage_CourierStepTell", StepCutCue = "VFX_Kage_CourierStepCut";
        public const string StepArriveCue = "VFX_Kage_CourierStepArrive";
        public const string DashTellCue = "VFX_Kage_CourierDashTell", DashCutCue = "VFX_Kage_CourierDashCut";
        public const string RiseTellCue = "VFX_Kage_CourierRiseTell", RiseCutCue = "VFX_Kage_CourierRiseCut";
        public const string LungeTellCue = "VFX_Kage_CourierLungeTell", LungeCutCue = "VFX_Kage_CourierLungeCut";
        public const string BackstepTellCue = "VFX_Kage_CourierBackstepTell";
        public const string ScissorTellCue = "VFX_Kage_CourierScissorTell", ScissorCutCue = "VFX_Kage_CourierScissorCut";

        /// <summary>Abilities enabled in both phases (Delivery and Return to Sender).</summary>
        public static readonly string[] ExtraIds = { FanId, DashCutId, RisingKnifeId, BackstepTossId, ReturnedId };
        /// <summary>Her shove (<see cref="PushAway"/>): a heel, because both hands hold knives and she wants her throwing distance back.</summary>
        public const string ReturnedId = "tsugumi.returned";
        /// <summary>Abilities unlocked in Phase 2 (Return to Sender) alongside <see cref="LungeId"/>.</summary>
        public static readonly string[] PhaseTwoExtraIds = { GlassScissorId };
        /// <summary>All non-JS ability ids registered on Tsugumi's character definition.</summary>
        public static readonly string[] AllExtraIds = { FanId, DashCutId, RisingKnifeId, BackstepTossId, ReturnedId, GlassScissorId };

        public static readonly string[] CueIds =
        {
            FanTellCue, FanCastCue, FanContactCue, StepTellCue, StepCutCue, StepArriveCue, DashTellCue, DashCutCue,
            RiseTellCue, RiseCutCue, LungeTellCue, LungeCutCue, BackstepTellCue, ScissorTellCue, ScissorCutCue,
        };

        static readonly HitPoint[] Far = { HitPoint.Blade };
        static readonly HitPoint[] Both = { HitPoint.Blade, HitPoint.BladeN };
        static Mesh _kunai;
        static bool _registered;

        /// <summary>
        /// Registers Tsugumi's cues (docs/act2-subbosses-vfx.md): the Courier's Fan glint, kunai trails and the seal breaking at each release; on her
        /// knife moves the same glint and one arc per cut; Courier Step's two smoke curls and glass panes (its tell, and where she stops); Return to
        /// Sender's shards gathering into a vial and its long return line. Contact is the combat look's (<see cref="TsugumiLook"/>), which a kunai's
        /// hit also reaches, so the fan's contact cue and the cut cues draw nothing.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void RegisterCues()
        {
            EffectCues.Register(FanTellCue, (Vector2 p, in CueArgs a) => Vfx.I?.TsugumiFanGlint(a.owner));
            EffectCues.Register(FanCastCue, (Vector2 p, in CueArgs a) =>
            {
                Vfx.I?.TsugumiKunaiTrail(p, a);
                Vfx.I?.TsugumiSealFlare(p, a.dir.x);
            });
            EffectCues.Register(FanContactCue, Quiet);
            EffectCues.Register(StepTellCue, (Vector2 p, in CueArgs a) =>
            {
                Vfx.I?.TsugumiKnifeGlint(a.owner, p, false);
                Vfx.I?.TsugumiStepSmoke(a.owner, p);
                Vfx.I?.TsugumiGlassPane(a.owner, true);
            });
            EffectCues.Register(StepArriveCue, (Vector2 p, in CueArgs a) =>
            {
                Vfx.I?.TsugumiStepSmoke(a.owner, p);
                Vfx.I?.TsugumiGlassPane(a.owner, false);
            });
            EffectCues.Register(DashTellCue, (Vector2 p, in CueArgs a) => Vfx.I?.TsugumiKnifeGlint(a.owner, p, false));
            EffectCues.Register(RiseTellCue, (Vector2 p, in CueArgs a) => Vfx.I?.TsugumiKnifeGlint(a.owner, p, false));
            EffectCues.Register(LungeTellCue, (Vector2 p, in CueArgs a) =>
            {
                Vfx.I?.TsugumiKnifeGlint(a.owner, p, true);
                Vfx.I?.TsugumiReturnToSender(a.owner);
            });
            EffectCues.Register(BackstepTellCue, (Vector2 p, in CueArgs a) =>
            {
                Vfx.I?.TsugumiFanGlint(a.owner);
                Vfx.I?.TsugumiStepSmoke(a.owner, p);
            });
            EffectCues.Register(ScissorTellCue, (Vector2 p, in CueArgs a) => Vfx.I?.TsugumiKnifeGlint(a.owner, p, true));
            foreach (var cut in new[] { StepCutCue, DashCutCue, RiseCutCue, LungeCutCue, ScissorCutCue }) EffectCues.Register(cut, Quiet);
        }

        static void Quiet(Vector2 pos, in CueArgs args) { }

        /// <summary>Registers the courier's moves and their cues. The JS slots stay first in the roster.</summary>
        public static void Register()
        {
            RegisterCues();
            if (_registered) return;

            var step = JsTables.BossAbility(StepId);
            var courier = Def(StepId, Step(Frames(step.Windup), Dmg(step.Dmg)));
            courier.when = (self, target) => TsugumiStyle.Withdrawing(self, target);
            AbilityCatalog.Register(courier);
            AbilityCatalog.Register(new AbilityDef
            {
                id = FanId, move = Fan(), cooldownFrames = 360, range = Range(220, 560), chance = 0.55f,
            });
            AbilityCatalog.Register(new AbilityDef
            {
                id = DashCutId, move = DashCut(), cooldownFrames = 150, range = new Vector2(1.35f, 3.65f), chance = 0.4f,
                when = (self, target) => self.AbilitySeen(FanId) || target.state == FState.Dash,
            });
            AbilityCatalog.Register(new AbilityDef
            {
                id = RisingKnifeId, move = RisingKnife(), cooldownFrames = 90, range = new Vector2(0f, 1.55f),
                chance = BossTuning.Current.risingKnifeGate ? BossTuning.Current.risingKnifeChance : 1f,
                when = (_, target) => !target.Grounded && (!BossTuning.Current.risingKnifeGate || target.state is FState.Air or FState.Attack),
            });
            AbilityCatalog.Register(new AbilityDef
            {
                id = LungeId, move = Lunge(), cooldownFrames = 210, range = Range(180, 520), chance = 0.7f,
            });
            PushAway.Reg(ReturnedId, PushAway.Kick(ReturnedId, "Returned Unopened", Ready, 6).Cue(4, StepTellCue, sound: false), 1.35f);
            AbilityCatalog.Register(new AbilityDef
            {
                id = BackstepTossId, move = BackstepToss(), cooldownFrames = 210, range = new Vector2(0f, 2.1f), chance = 0.55f,
            });
            AbilityCatalog.Register(new AbilityDef
            {
                id = GlassScissorId, move = GlassScissor(), cooldownFrames = 240, range = new Vector2(0.4f, 2.2f), chance = 0.6f,
            });
            // her string (rung one of the Act II ladder): the fan is followed in with the dash cut, or the lunge while the cut cools
            ActTwoSubBossLadder.Tsugumi.Chain(FanId, DashCutId, LungeId);
            ActTwoSubBossLadder.Tsugumi.Chain(DashCutId, GlassScissorId);
            _registered = true;
        }

        internal static Pose Stance(Pose p) => p.Dual().Hip(-0.035f, -0.14f, 4f).Chest(-11f).Head(8f).Feet(0.31f, -0.32f)
            .HandF(0.37f, 1.13f).Blade(21f).HandN(0.17f, 0.89f).BladeN(-26f);

        static Pose Ready() => Stance(new Pose());

        static Pose Pocket() => Ready().Hip(-0.10f, -0.19f, 7f).Chest(8f).Head(-6f)
            .HandF(0.12f, 0.80f).Blade(103f).HandN(0.14f, 0.9f).BladeN(-55f);

        static MoveDef Fan() => new MoveDef(FanId, "Courier's Fan", 58)
            .Key(9, Pocket())
            .Key(20, Pocket().HandN(-0.05f, 1.42f).BladeN(109f))
            .Key(24, Ready().Chest(-19f).HandN(0.75f, 1.47f).BladeN(10f), Ease.OutExpo)
            .Key(29, Pocket())
            .Key(34, Ready().Chest(-24f).HandN(0.48f, 1.09f).BladeN(0f), Ease.OutExpo)
            .Key(43, Pocket().Hip(-0.06f, -0.32f, 5f).HandN(0.17f, 0.6f).BladeN(-114f))
            .Key(51, Ready().Hip(0.06f, -0.43f, -15f).Chest(-25f).HandN(0.45f, 0.39f).BladeN(-13f), Ease.OutExpo)
            .Key(58, Ready(), Ease.InOutQuad)
            .Cue(9, FanTellCue, sound: false)
            .Throw(24, Kunai("tsugumi.fan.high", HitLevel.High, StrikeVector.Mid), new Vector2(0.72f, 1.47f))
            .ThrowAlso(34, Kunai("tsugumi.fan.mid", HitLevel.Mid, StrikeVector.Mid), new Vector2(0.40f, 1.06f))
            .ThrowAlso(51, Kunai("tsugumi.fan.low", HitLevel.Low, StrikeVector.Low), new Vector2(0.40f, 0.29f));

        static ProjectileDef Kunai(string id, HitLevel level, StrikeVector vector) => new()
        {
            id = id, speed = 11f, radius = 0.12f, lifeFrames = 55,
            hit = new HitWindow
            {
                dmg = Dmg(5), level = level, strikeVector = vector, kb = new Vector2(0.45f, 0f),
                stun = 10, hitstop = 3, postureMul = 0.5f,
            },
            bodyMesh = KunaiMesh,
            flightCue = FanCastCue, hitCue = FanContactCue,
        };

        // Ornate thorn-ribbed obsidian & rose-gold Courier Kunai with crimson-sakura glowing edge.
        static Mesh KunaiMesh()
        {
            if (_kunai != null) return _kunai;
            _kunai = MeshKit.PolyMulti(new[]
            {
                (new Vector2[] { new(-0.20f, 0f), new(-0.175f, -0.025f), new(-0.148f, 0f), new(-0.175f, 0.025f) }, TsugumiPalette.RoseGold),
                (new Vector2[] { new(-0.184f, 0f), new(-0.175f, -0.011f), new(-0.165f, 0f), new(-0.175f, 0.011f) }, TsugumiPalette.AshDeep),
                (new Vector2[] { new(-0.155f, -0.014f), new(-0.05f, -0.016f), new(-0.05f, 0.016f), new(-0.155f, 0.014f) }, TsugumiPalette.Wine),
                (new Vector2[] { new(-0.062f, -0.042f), new(-0.042f, -0.024f), new(-0.042f, 0.024f), new(-0.062f, 0.042f) }, TsugumiPalette.RoseGold),
                (new Vector2[] { new(-0.05f, -0.028f), new(-0.01f, -0.046f), new(0.01f, -0.028f), new(0.05f, -0.042f), new(0.07f, -0.022f), new(0.16f, 0f), new(0.02f, 0.040f), new(-0.05f, 0.028f) }, TsugumiPalette.Steel),
                (new Vector2[] { new(-0.05f, -0.028f), new(0.05f, -0.030f), new(0.16f, 0f), new(-0.05f, -0.002f) }, TsugumiPalette.SteelDark),
                (new Vector2[] { new(-0.045f, 0.024f), new(0.02f, 0.040f), new(0.16f, 0f), new(0.02f, 0.022f), new(-0.045f, 0.014f) }, TsugumiPalette.Accent),
                (new Vector2[] { new(-0.03f, 0.022f), new(0.02f, 0.035f), new(0.145f, 0.002f), new(0.02f, 0.028f) }, TsugumiPalette.Hot),
            }, Vector2.zero, "Courier Kunai");
            return _kunai;
        }

        static Pose Coil() => Ready().Hip(-0.12f, -0.29f, 8f).Chest(-30f).Head(18f).Feet(0.40f, -0.44f)
            .HandF(-0.10f, 0.75f).Blade(155f).HandN(0.09f, 0.58f).BladeN(-148f);

        static Pose Cut() => Ready().Hip(0.12f, -0.20f, -14f).Chest(-24f).Head(14f).Feet(0.44f, -0.38f)
            .HandF(0.71f, 1.10f).Blade(3f).HandN(0.48f, 0.88f).BladeN(-17f);

        static MoveDef Step(int tell, int damage) => new MoveDef(StepId, "Courier Step", tell + 43)
            .Key(12, Coil())
            .Key(tell, Coil().Hip(-0.15f, -0.41f, 9f))
            .Key(tell + 5, Cut(), Ease.OutExpo)
            .Key(tell + 24, Cut().HandF(0.62f, 0.95f).Blade(-19f))
            .Key(tell + 43, Ready(), Ease.InOutQuad)
            .Move(tell + 1, tell + 24, 17f).NoPush(tell + 1, tell + 28).Invuln(tell + 1, tell + 8)
            .Hit(tell + 4, tell + 23, Both, damage, HitLevel.Mid, new Vector2(0.9f, 0f), stun: 16, radius: 0.15f)
            .Vector(StrikeVector.Mid)
            .Cue(12, StepTellCue, sound: false).Cue(tell + 4, StepCutCue, sound: false).Cue(tell + 24, StepArriveCue, sound: false).Sword();

        static MoveDef DashCut() => new MoveDef(DashCutId, "Dash Cut", 43)
            .Key(12, Coil().HandF(0.06f, 1.16f).Blade(128f))
            .Key(18, Coil().HandF(0.06f, 1.16f).Blade(128f))
            .Key(23, Cut(), Ease.OutExpo)
            .Key(43, Ready(), Ease.InOutQuad)
            .Move(16, 29, 10.8f)
            .Hit(21, 31, Far, 6, HitLevel.Mid, new Vector2(2.4f, 0.3f), radius: 0.16f)
            .Vector(StrikeVector.Mid)
            .Cue(12, DashTellCue, sound: false).Cue(21, DashCutCue, sound: false).Sword();

        static MoveDef RisingKnife() => new MoveDef(RisingKnifeId, "Rising Knife", 32)
            .Key(4, Ready().Hip(-0.06f, -0.30f, 8f).HandF(0.16f, 0.65f).Blade(-60f))
            .Key(9, Ready().Hip(0.06f, -0.01f, -10f).Chest(-17f).HandF(0.64f, 1.57f).Blade(55f), Ease.OutExpo)
            .Key(15, Ready().HandF(0.56f, 1.68f).Blade(81f))
            .Key(32, Ready(), Ease.InOutQuad)
            .Move(4, 12, 3.8f)
            .Hit(8, 15, Far, 6, HitLevel.High, new Vector2(1.1f, 3.8f), stun: 22, launch: true, radius: 0.19f)
            .Vector(StrikeVector.Upward).Crit()
            .Cue(4, RiseTellCue, sound: false).Cue(8, RiseCutCue, sound: false).Sword();

        static MoveDef Lunge() => new MoveDef("tsugumi.lunge", "Return to Sender", 59)
            .Key(10, Ready().Hip(-0.13f, -0.20f, 10f).HandF(0.08f, 1.40f).Blade(158f))
            .Key(21, Coil().HandF(0.05f, 1.31f).Blade(170f))
            .Key(26, Cut().HandF(0.80f, 1.23f).Blade(0f), Ease.OutExpo)
            .Key(37, Cut().Hip(0.17f, -0.31f, -16f).HandF(0.68f, 0.96f).Blade(-14f))
            .Key(59, Ready(), Ease.InOutQuad)
            .Armour(19, 24).Move(22, 38, 13.8f)
            .Hit(25, 39, Both, Dmg(15), HitLevel.Mid, new Vector2(3.6f, 0.8f), stun: 22, heavy: true, radius: 0.18f)
            .Vector(StrikeVector.Thrust)
            .Cue(10, LungeTellCue, sound: false).Cue(25, LungeCutCue, sound: false).Sword();

        /// <summary>
        /// Backstep Toss (Phase 1 &amp; 2): a quick disengage slide backward that flicks a single Mid kunai on the way out.
        /// Readable 17-frame wind-up with smoke and hand glint, no invulnerability, and 27 frames of recovery after release.
        /// </summary>
        static MoveDef BackstepToss() => new MoveDef(BackstepTossId, "Backstep Toss", 44)
            .Key(5, Pocket().Hip(-0.08f, -0.22f, 9f))
            .Key(13, Pocket().HandN(0.02f, 1.26f).BladeN(96f))
            .Key(17, Ready().Hip(-0.14f, -0.18f, 12f).Chest(-16f).HandN(0.56f, 1.08f).BladeN(2f), Ease.OutExpo)
            .Key(25, Ready().Hip(-0.08f, -0.16f, 6f))
            .Key(44, Ready(), Ease.InOutQuad)
            .Move(10, 22, -8.5f)
            .Cue(5, BackstepTellCue, sound: false)
            .Throw(17, Kunai("tsugumi.backstepToss.kunai", HitLevel.Mid, StrikeVector.Mid), new Vector2(0.48f, 1.06f));

        /// <summary>
        /// Glass Scissor (Phase 2 — Return to Sender): wide twin-kunai draw-back into a two-beat stepping cross-slash.
        /// 19-frame readable tell, blockable/parryable Mid into heavy knockdown finisher, and 24 frames of recovery.
        /// </summary>
        static MoveDef GlassScissor() => new MoveDef(GlassScissorId, "Glass Scissor", 60)
            .Key(4, Coil().HandF(-0.14f, 1.24f).Blade(150f).HandN(-0.06f, 0.68f).BladeN(-140f))
            .Key(15, Coil().Hip(-0.14f, -0.34f, 10f).HandF(-0.16f, 1.30f).Blade(158f).HandN(-0.08f, 0.64f).BladeN(-148f))
            .Key(20, Cut().HandF(0.72f, 1.06f).Blade(-8f).HandN(0.18f, 0.82f).BladeN(-120f), Ease.OutExpo)
            .Key(27, Coil().Hip(-0.06f, -0.26f, 6f).HandF(0.02f, 1.38f).Blade(142f).HandN(0.04f, 0.72f).BladeN(-132f))
            .Key(32, Cut().Hip(0.14f, -0.24f, -15f).HandF(0.78f, 1.18f).Blade(-12f).HandN(0.68f, 0.94f).BladeN(14f), Ease.OutExpo)
            .Key(40, Cut().HandF(0.64f, 0.96f).Blade(-22f).HandN(0.52f, 0.82f).BladeN(-18f))
            .Key(60, Ready(), Ease.InOutQuad)
            .Move(14, 21, 7.5f).Move(27, 32, 6.0f)
            .Hit(19, 23, Far, 6, HitLevel.Mid, new Vector2(0.6f, 0f), stun: 14, radius: 0.16f)
            .Vector(StrikeVector.Mid)
            .Hit(31, 36, Both, 9, HitLevel.Mid, new Vector2(3.2f, 1.2f), stun: 22, knockdown: true, heavy: true, radius: 0.17f, postureMul: 1.5f)
            .Vector(StrikeVector.HighOverhead)
            .Cue(4, ScissorTellCue, sound: false).Cue(19, ScissorCutCue, sound: false).Sword();
    }
}
