using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Kage.Rules;
using UnityEngine;
using static Kage.BossAbility;

namespace Kage
{
    /// <summary>
    /// Tsugumi's abilities (SAN-163; two fights in two stances since the sprites of Act II, docs/act2-sprite-moves/tsugumi.md).
    /// <list type="bullet">
    /// <item><b>Delivery</b>: Courier's Fan, Courier Step, Dash Cut, Rising Knife, Backstep Toss, Undelivered (a counter), Cold Call, Knock Twice, Signed For and Door Shut (chest to chest) and her
    /// shove, Returned Unopened.</item>
    /// <item><b>Return to Sender</b>: the lunge of that name, Glass Scissor, Homing Knee (her Rising Knife), Return Post (knives that come back), Overflight
    /// (over his head and into his back), Express, Postage Due, Small Print and Home Address (chest to chest), False Address (a counter), her shove, Wingbeat, and her ultimate, Dead Letters.</item>
    /// </list>
    /// Tells and blows play on the ordinary move timeline. The frames are written for the speed the ladder plays them at. Her normal moves and what the two
    /// share are in <see cref="TsugumiMoves"/>. Every cue goes to <see cref="Vfx.TsugumiCue"/>.
    /// </summary>
    public static class TsugumiAbilities
    {
        public const string StepId = "courierStep", LungeId = "lunge", FanId = "tsugumiFan";
        public const string DashCutId = "tsugumi.dashCut", RisingKnifeId = "tsugumi.risingKnife";
        public const string BackstepTossId = "tsugumi.backstepToss", GlassScissorId = "tsugumi.glassScissor";
        /// <summary>Her shove in Delivery (<see cref="PushAway"/>): a heel, because both hands hold knives and she wants her throwing distance back.</summary>
        public const string ReturnedId = "tsugumi.returned";
        public const string UndeliveredId = "tsugumi.undelivered", ColdCallId = "tsugumi.coldCall";
        public const string ReturnPostId = "tsugumi.returnPost", OverflightId = "tsugumi.overflight", ExpressId = "tsugumi.express", FalseAddressId = "tsugumi.falseAddress";
        /// <summary>Her shove in Return to Sender: the folded mantle bursts open in his face.</summary>
        public const string WingbeatId = "tsugumi.wingbeat";
        /// <summary>Chest to chest, three more in each phase (<see cref="TsugumiInside"/>): Delivery's, then Return to Sender's.</summary>
        public const string KnockTwiceId = "tsugumi.knockTwice", SignedForId = "tsugumi.signedFor", DoorShutId = "tsugumi.doorShut",
            PostageDueId = "tsugumi.postageDue", SmallPrintId = "tsugumi.smallPrint", HomeAddressId = "tsugumi.homeAddress";
        /// <summary>Her ultimate.</summary>
        public const string DeadLettersId = "tsugumi.deadLetters";

        // ---- cues: the tell, the release or the cut, what follows, and FadeCue, where the trace of any blow goes out ----
        const string C = "VFX_Kage_Courier";
        public const string FanTellCue = C + "FanTell", FanCastCue = C + "FanCast", FanContactCue = C + "FanContact";
        public const string StepTellCue = C + "StepTell", StepCutCue = C + "StepCut", StepArriveCue = C + "StepArrive";
        public const string DashTellCue = C + "DashTell", DashCutCue = C + "DashCut";
        public const string RiseTellCue = C + "RiseTell", RiseCutCue = C + "RiseCut";
        public const string LungeTellCue = C + "LungeTell", LungeCutCue = C + "LungeCut";
        public const string BackstepTellCue = C + "BackstepTell";
        public const string ScissorTellCue = C + "ScissorTell", ScissorCutCue = C + "ScissorCut";
        public const string FadeCue = C + "Fade";
        public const string SlitTellCue = C + "SlitTell", SlitCutCue = C + "SlitCut", SweepTellCue = C + "SweepTell", SweepCutCue = C + "SweepCut";
        public const string SealTellCue = C + "SealTell", SealStampCue = C + "SealStamp", ColdCallTellCue = C + "ColdCallTell", ColdCallBlowCue = C + "ColdCallBlow";
        public const string BackstepLandCue = C + "BackstepLand", ReturnedTellCue = C + "ReturnedTell", ReturnedHeelCue = C + "ReturnedHeel";
        public const string VialOfferCue = C + "VialOffer", VialLiveCue = C + "VialLive", VialShatterCue = C + "VialShatter";
        public const string TalonTellCue = C + "TalonTell", TalonCutCue = C + "TalonCut", SkimTellCue = C + "SkimTell", SkimCutCue = C + "SkimCut";
        public const string KneeTellCue = C + "KneeTell", KneeLeapCue = C + "KneeLeap", KneeHitCue = C + "KneeHit";
        public const string StoopTellCue = C + "StoopTell", StoopWingsCue = C + "StoopWings", StoopFallCue = C + "StoopFall", StoopLandCue = C + "StoopLand";
        public const string ExpressTellCue = C + "ExpressTell", ExpressStabCue = C + "ExpressStab";
        public const string WingFoldCue = C + "WingFold", WingBurstCue = C + "WingBurst", HuskShatterCue = C + "HuskShatter";
        public const string PostTellCue = C + "PostTell", PostHangCue = C + "PostHang", PostHomeCue = C + "PostHome", PostCatchCue = C + "PostCatch";
        public const string FlightTellCue = C + "FlightTell", FlightPassCue = C + "FlightPass", FlightLandCue = C + "FlightLand", FlightCutCue = C + "FlightCut";
        public const string UnsealCrackCue = C + "UnsealCrack", UnsealShedCue = C + "UnsealShed", UnsealWingsCue = C + "UnsealWings", UnsealGripCue = C + "UnsealGrip";
        public const string LettersTellCue = C + "LettersTell", LettersWingsCue = C + "LettersWings", LettersGoneCue = C + "LettersGone";
        public const string DiveMarkCue = C + "DiveMark", DiveLockCue = C + "DiveLock", DiveShowCue = C + "DiveShow", DiveFallCue = C + "DiveFall", DiveLandCue = C + "DiveLand";
        public const string RecallTellCue = C + "RecallTell", RecallCallCue = C + "RecallCall", RecallSpentCue = C + "RecallSpent";

        public static readonly string[] CueIds =
        {
            FanTellCue, FanCastCue, FanContactCue, StepTellCue, StepCutCue, StepArriveCue, DashTellCue, DashCutCue,
            RiseTellCue, RiseCutCue, LungeTellCue, LungeCutCue, BackstepTellCue, ScissorTellCue, ScissorCutCue,
            FadeCue, SlitTellCue, SlitCutCue, SweepTellCue, SweepCutCue, SealTellCue, SealStampCue, ColdCallTellCue, ColdCallBlowCue,
            BackstepLandCue, ReturnedTellCue, ReturnedHeelCue, VialOfferCue, VialLiveCue, VialShatterCue,
            TalonTellCue, TalonCutCue, SkimTellCue, SkimCutCue, KneeTellCue, KneeLeapCue, KneeHitCue,
            StoopTellCue, StoopWingsCue, StoopFallCue, StoopLandCue, ExpressTellCue, ExpressStabCue, WingFoldCue, WingBurstCue, HuskShatterCue,
            PostTellCue, PostHangCue, PostHomeCue, PostCatchCue, FlightTellCue, FlightPassCue, FlightLandCue, FlightCutCue,
            UnsealCrackCue, UnsealShedCue, UnsealWingsCue, UnsealGripCue, LettersTellCue, LettersWingsCue, LettersGoneCue,
            DiveMarkCue, DiveLockCue, DiveShowCue, DiveFallCue, DiveLandCue, RecallTellCue, RecallCallCue, RecallSpentCue,
        };

        // ---- what each phase has ----
        /// <summary>Delivery.</summary>
        public static readonly string[] DeliveryIds = { StepId, FanId, DashCutId, RisingKnifeId, BackstepTossId, UndeliveredId, ColdCallId, KnockTwiceId, SignedForId, DoorShutId, ReturnedId };
        /// <summary>Return to Sender. Only <see cref="RisingKnifeId"/> is in both, and there it is another move (Homing Knee).</summary>
        public static readonly string[] SenderIds = { LungeId, GlassScissorId, RisingKnifeId, ReturnPostId, OverflightId, ExpressId, PostageDueId, SmallPrintId, HomeAddressId, FalseAddressId, WingbeatId, DeadLettersId };
        /// <summary>All ability ids registered on Tsugumi's character definition besides the two JS ones (<see cref="StepId"/>, <see cref="LungeId"/>).</summary>
        public static readonly string[] AllExtraIds =
        {
            FanId, DashCutId, RisingKnifeId, BackstepTossId, ReturnedId, GlassScissorId,
            UndeliveredId, ColdCallId, ReturnPostId, OverflightId, ExpressId, FalseAddressId, WingbeatId, DeadLettersId,
            KnockTwiceId, SignedForId, DoorShutId, PostageDueId, SmallPrintId, HomeAddressId,
        };

        // ---- the moves other code asks for by name, and the ones only a step or a link starts ----
        public static MoveDef RisingKnife, HomingKnee, UndeliveredAnswer, FalseAddressAnswer, Unsealed;
        public static MoveDef DeadLetters, DeadDive1, DeadDive2, DeadDive3, DeadRecall;

        static Mesh _kunai;
        static bool _registered;

        static string SoundOf(string cue) => cue switch
        {
            VialOfferCue or VialLiveCue or WingFoldCue or DiveLockCue or PostCatchCue or UnsealGripCue => "boss_tsugumi_vial",
            FanCastCue or StepCutCue or DashCutCue or RiseCutCue or LungeCutCue or ScissorCutCue or SlitCutCue or SweepCutCue or TalonCutCue or SkimCutCue or FlightCutCue or ExpressStabCue or PostHangCue => "boss_tsugumi_quill",
            WingBurstCue or LettersWingsCue or StoopWingsCue or FlightPassCue or UnsealWingsCue => "boss_tsugumi_wings",
            VialShatterCue or HuskShatterCue or UnsealCrackCue or UnsealShedCue or DiveLandCue or SealStampCue => "boss_tsugumi_shatter",
            DiveFallCue or StoopFallCue => "boss_tsugumi_dive",
            RecallCallCue or PostHomeCue => "boss_tsugumi_recall",
            _ => null,
        };

        /// <summary>Registers Tsugumi's cues. What each draws is in Vfx.TsugumiCues.cs, by its id; one it does not know draws nothing.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void RegisterCues()
        {
            foreach (string id in CueIds) EffectCues.Register(id, SoundOf(id), (Vector2 p, in CueArgs a) => Vfx.I?.TsugumiCue(id, p, a));
        }

        /// <summary>Registers the courier's moves and their cues. The JS slots stay first in the roster.</summary>
        public static void Register()
        {
            RegisterCues();
            if (_registered) return;

            // ---------------------------------------------------------------- Delivery
            var step = JsTables.BossAbility(StepId);
            var courier = Def(StepId, Step(Frames(step.Windup), Dmg(step.Dmg)));
            courier.when = (self, target) => TsugumiStyle.Withdrawing(self, target);
            AbilityCatalog.Register(courier);
            AbilityCatalog.Register(new AbilityDef { id = FanId, move = Fan(), cooldownFrames = 360, range = Range(220, 560), chance = 0.55f });
            AbilityCatalog.Register(new AbilityDef
            {
                id = DashCutId, move = DashCut(), cooldownFrames = 190, range = new Vector2(1.35f, 3.65f), chance = 0.4f,
                when = (self, target) => self.AbilitySeen(FanId) || target.state == FState.Dash,
            });
            RisingKnife = Rising();
            HomingKnee = TsugumiMoves.HomingKnee();
            RisingKnife.variantFor = self => TsugumiMoves.IsSender(self) ? HomingKnee : null;
            AbilityCatalog.Register(new AbilityDef
            {
                id = RisingKnifeId, move = RisingKnife, cooldownFrames = 90, range = new Vector2(0f, 1.75f),
                chance = BossTuning.Current.risingKnifeGate ? BossTuning.Current.risingKnifeChance : 1f,
                when = (_, target) => !target.Grounded && (!BossTuning.Current.risingKnifeGate || target.state is FState.Air or FState.Attack),
            });
            AbilityCatalog.Register(new AbilityDef { id = BackstepTossId, move = BackstepToss(), cooldownFrames = 260, range = new Vector2(0f, 2.1f), chance = 0.45f,
                when = (self, target) => !AIInputSource.WallBehind(self, target) });       // a hop back needs room
            UndeliveredAnswer = Forwarded(Dmg(step.Dmg));
            Reg(UndeliveredId, Undelivered(), 9.0, 0f, 1.8f, 0.35f, Swinging);
            Inside(TsugumiMoves.ColdCall, 5.5);
            PushAway.Reg(ReturnedId, PushAway.Kick(ReturnedId, "Returned Unopened", TsugumiMoves.Ready, 6, 52)
                .Cue(4, ReturnedTellCue, sound: false).Cue(17, ReturnedHeelCue, sound: false).Cue(27, FadeCue, sound: false), 1.35f);

            // ---------------------------------------------------------------- Return to Sender
            AbilityCatalog.Register(new AbilityDef { id = LungeId, move = Lunge(), cooldownFrames = 300, range = Range(180, 520), chance = 0.6f });
            AbilityCatalog.Register(new AbilityDef { id = GlassScissorId, move = GlassScissor(), cooldownFrames = 300, range = new Vector2(0.4f, 2.2f), chance = 0.5f });
            Reg(ReturnPostId, ReturnPost(), 9.0, 1.7f, 5.2f, 0.6f);
            Reg(OverflightId, Overflight(), 7.5, 0.3f, 2.4f, 0.45f);
            Inside(TsugumiMoves.Express, 10.0);         // the phase cools it in less than half of that, and it takes a second and a half
            FalseAddressAnswer = TsugumiMoves.Stoop("tsugumi.falseAddress.answer", "False Address", 8)
                .Vanish(1, 12).Invuln(0, 14).Accent(0, HuskShatterCue).Fx(5, 5, FxKind.Glint);
            Reg(FalseAddressId, FalseAddress(), 11.0, 0f, 1.8f, 0.4f, Swinging);
            PushAway.Reg(WingbeatId, Wingbeat(), 1.35f);
            BuildDeadLetters();
            TsugumiInside.Register();
            var letters = Reg(DeadLettersId, DeadLetters, 55.0, 0.8f, 5.0f, 0.55f, MayFly);
            letters.weight = 2f;
            Unsealed = Unseal().Then(AbilityCatalog.Get(LungeId).move);

            // her strings. Delivery: the fan is followed in, and everything that ends beside him takes her away again
            var t = ActTwoSubBossLadder.Tsugumi;
            t.Chain(FanId, DashCutId, StepId);
            t.Chain(DashCutId, BackstepTossId);
            t.Chain(StepId, FanId, BackstepTossId);
            t.Chain(BackstepTossId, FanId, DashCutId);
            // Return to Sender: Round Trip first. The knives go past him and she comes after them, so that he has her in front of him as they come home behind him.
            // One guard stops both. Had she flown over him she would catch them before they reach him.
            t.Chain(ReturnPostId, LungeId, GlassScissorId);
            AbilityCatalog.Get(ReturnPostId).whiffChainMul = 1f;        // knives that passed him are not a miss: that is what they were thrown for
            t.Chain(LungeId, GlassScissorId, OverflightId);
            t.Chain(GlassScissorId, OverflightId, ReturnPostId);
            t.Chain(OverflightId, GlassScissorId, LungeId);
            TsugumiInside.Strings();
            _registered = true;
        }

        /// <summary>A blow for a Kage who stands against her: asked before anything else, and only from there (<see cref="AbilityDef.inside"/>).</summary>
        static void Inside(MoveDef move, double cooldown)
        {
            var a = Reg(move.id, move, cooldown, 0f, CloseQuarters.Far, 1f);
            a.inside = true;
        }

        /// <summary>He has been swinging: a stance that waits for a blow is worth holding.</summary>
        static bool Swinging(Fighter self, Fighter target) =>
            target.Grounded && !target.IsDown && AIInputSource.Of(self)?.Reader is { } reader && reader.AttacksWithin(120) >= 2;

        /// <summary>Her ultimate waits until the phase has run a while, or she is close to losing.</summary>
        static bool MayFly(Fighter self, Fighter target) =>
            target.Grounded && !target.IsDown && (self.FramesWithAbilities > 720 || self.health <= self.maxHealth * 0.3f);

        // ---------------------------------------------------------------------------------------------- poses
        /// <summary>Her stance between moves (Fighter.SubBossStance): the far knife's point at chin height, the near one low behind her hip.</summary>
        internal static Pose Stance(Pose p) => p.Dual().Hip(-0.035f, -0.14f, 4f).Chest(-11f).Head(8f).Feet(0.31f, -0.32f)
            .HandF(0.37f, 1.13f).Blade(21f).HandN(-0.08f, 0.85f).BladeN(-26f);

        static Pose Ready() => TsugumiMoves.Ready();
        static Pose Sender() => TsugumiMoves.Sender();
        static Pose T() => TsugumiMoves.T();
        static Pose Lean(float hip, float drop, float chest) => TsugumiMoves.Lean(hip, drop, chest);

        /// <summary>The near hand at the sheath on her hip, the far knife across her as a guard.</summary>
        static Pose Pocket() => Ready().Hip(-0.08f, -0.19f, 7f).Chest(6f).Head(-6f)
            .HandF(0.26f, 1.04f).Blade(70f).HandN(-0.02f, 0.82f).BladeN(-70f);
        static Pose HighBack() => Pocket().HandN(-0.12f, 1.38f).BladeN(112f);
        static Pose HighOut() => Lean(0.10f, -0.14f, -16f).HandN(0.68f, 1.16f).BladeN(4f).HandF(-0.08f, 0.98f).Blade(110f);
        static Pose MidBack() => Pocket().Hip(-0.06f, -0.24f, 4f).HandN(-0.18f, 0.88f).BladeN(-170f);
        static Pose MidOut() => Lean(0.11f, -0.20f, -16f).HandN(0.70f, 0.84f).BladeN(2f).HandF(-0.04f, 0.94f).Blade(116f);
        static Pose LowBack() => Pocket().Hip(-0.04f, -0.40f, 0f).Chest(-16f).HandN(-0.14f, 0.52f).BladeN(-150f);
        static Pose LowOut() => T().Hip(0.10f, -0.46f, -14f).Chest(-32f).Head(30f).Feet(0.48f, -0.44f).HandN(0.68f, 0.34f).BladeN(0f).HandF(-0.12f, 0.80f).Blade(130f);

        static Pose Coil() => T().Hip(-0.12f, -0.29f, 8f).Chest(-30f).Head(20f).Feet(0.40f, -0.44f)
            .HandF(-0.10f, 0.80f).Blade(160f).HandN(-0.08f, 0.66f).BladeN(-160f);
        static Pose Sunk() => Coil().Hip(-0.15f, -0.40f, 9f);
        static Pose Cut() => Lean(0.13f, -0.22f, -20f).HandF(0.72f, 0.94f).Blade(4f).HandN(0.50f, 0.78f).BladeN(-14f);
        static Pose CutThrough() => Lean(0.13f, -0.24f, -22f).HandF(0.66f, 0.84f).Blade(-16f).HandN(0.44f, 0.70f).BladeN(-24f);

        // ---------------------------------------------------------------------------------------------- Delivery
        static ProjectileDef Kunai(string id, HitLevel level, StrikeVector vector, int dmg = 0, float speed = 11f) => new()
        {
            id = id, speed = speed, radius = 0.12f, lifeFrames = 55,
            hit = new HitWindow
            {
                dmg = dmg > 0 ? dmg : Dmg(5), level = level, strikeVector = vector, kb = new Vector2(0.45f, 0f),
                stun = 12, hitstop = 3, postureMul = 0.5f,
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

        /// <summary>
        /// Courier's Fan: three knives from the near hand, one after the other, at his head, his belt and his ankles. The hand goes back to where the next one comes
        /// from: over her shoulder, across her hip, down by her knee.
        /// </summary>
        static MoveDef Fan() => new MoveDef(FanId, "Courier's Fan", 78)
            .Key(9, Pocket(), Ease.OutQuad).Key(17, HighBack()).Key(21, HighBack())
            .Key(24, HighOut(), Ease.OutExpo).Key(27, HighOut())
            .Key(33, MidBack(), Ease.InOutQuad).Key(36, MidBack())
            .Key(39, MidOut(), Ease.OutExpo).Key(42, MidOut())
            .Key(49, LowBack(), Ease.InOutQuad).Key(52, LowBack())
            .Key(55, LowOut(), Ease.OutExpo).Key(61, LowOut())
            .Key(78, Ready(), Ease.InOutQuad)
            .Cue(9, FanTellCue, sound: false).Cue(60, FadeCue, sound: false)
            .Throw(24, Kunai("tsugumi.fan.high", HitLevel.High, StrikeVector.Mid), new Vector2(0.88f, 1.47f))
            .ThrowAlso(39, Kunai("tsugumi.fan.mid", HitLevel.Mid, StrikeVector.Mid), new Vector2(0.88f, 1.06f))
            .ThrowAlso(55, Kunai("tsugumi.fan.low", HitLevel.Low, StrikeVector.Low), new Vector2(0.88f, 0.36f));

        /// <summary>Courier Step: smoke at her feet, then through him with both knives out, and smoke again where she stops.</summary>
        static MoveDef Step(int tell, int damage) => new MoveDef(StepId, "Courier Step", tell + 47)
            .Key(12, Coil())
            .Key(tell, Sunk())
            .Key(tell + 4, Cut(), Ease.OutExpo)
            .Key(tell + 23, CutThrough())
            .Key(tell + 30, CutThrough())
            .Key(tell + 47, Ready(), Ease.InOutQuad)
            .Move(tell + 1, tell + 24, 17f).NoPush(tell + 1, tell + 28).Invuln(tell + 1, tell + 8)
            .Hit(tell + 4, tell + 23, TsugumiMoves.Knives, damage, HitLevel.Mid, new Vector2(0.9f, 0f), stun: 18, radius: 0.15f)
            .Vector(StrikeVector.Mid)
            .Cue(12, StepTellCue, sound: false).Accent(tell + 4, StepCutCue).Cue(tell + 24, StepArriveCue, sound: false).Cue(tell + 30, FadeCue, sound: false).Sword();

        /// <summary>What Undelivered answers with: the same step, shorter, out of the breaking glass.</summary>
        static MoveDef Forwarded(int damage) => new MoveDef("tsugumi.undelivered.answer", "Forwarded", 64)
            .Key(8, Coil(), Ease.OutQuad)
            .Key(22, Sunk())
            .Key(26, Cut(), Ease.OutExpo)
            .Key(36, CutThrough()).Key(44, CutThrough())
            .Key(64, Ready(), Ease.InOutQuad)
            .Move(23, 37, 11.5f).NoPush(23, 40).Invuln(0, 8)
            .Hit(26, 36, TsugumiMoves.Knives, damage + 2, HitLevel.Mid, new Vector2(1.4f, 0.2f), stun: 22, hitstop: 7, shake: 0.16f, radius: 0.15f)
            .Vector(StrikeVector.Mid)
            .Accent(0, VialShatterCue).Cue(8, StepTellCue, sound: false).Accent(26, StepCutCue).Cue(37, StepArriveCue, sound: false).Cue(44, FadeCue, sound: false).Sword();

        /// <summary>Dash Cut: a long flat run-in behind the far knife.</summary>
        static MoveDef DashCut() => new MoveDef(DashCutId, "Dash Cut", 52)
            .Key(12, Coil().HandF(-0.12f, 0.96f).Blade(164f), Ease.OutQuad)
            .Key(18, Coil().HandF(-0.12f, 0.96f).Blade(164f))
            .Key(22, Cut(), Ease.OutExpo).Key(26, Cut())
            .Key(29, CutThrough(), Ease.InCubic).Key(34, CutThrough())
            .Key(52, Ready(), Ease.InOutQuad)
            .Travel(15, 28, 2.30f)
            .Hit(22, 29, TsugumiMoves.FarKnife, 6, HitLevel.Mid, new Vector2(2.4f, 0.3f), stun: 20, radius: 0.16f)
            .Vector(StrikeVector.Mid)
            .Cue(12, DashTellCue, sound: false).Accent(22, DashCutCue).Cue(33, FadeCue, sound: false).Fx(15, 15, FxKind.Dust).Sword();

        /// <summary>Rising Knife: out of a deep dip, the far knife straight up in front of her. Against a jump.</summary>
        static MoveDef Rising() => new MoveDef(RisingKnifeId, "Rising Knife", 48)
            .Key(8, T().Hip(-0.02f, -0.36f, 4f).Chest(-22f).Head(26f).Feet(0.34f, -0.36f).HandF(0.12f, 0.60f).Blade(-58f).HandN(-0.18f, 0.80f).BladeN(-120f), Ease.OutQuad)
            .Key(15, T().Hip(-0.02f, -0.38f, 4f).Chest(-22f).Head(26f).Feet(0.34f, -0.36f).HandF(0.10f, 0.58f).Blade(-60f).HandN(-0.18f, 0.80f).BladeN(-120f))
            .Key(18, T().Hip(0.08f, -0.12f, -6f).Chest(-8f).Head(-4f).Feet(0.38f, -0.32f).HandF(0.58f, 1.24f).Blade(42f).HandN(-0.24f, 0.84f).BladeN(-140f), Ease.OutExpo)
            .Key(20, T().Hip(0.08f, -0.12f, -6f).Chest(-8f).Head(-4f).Feet(0.38f, -0.32f).HandF(0.58f, 1.24f).Blade(42f).HandN(-0.24f, 0.84f).BladeN(-140f))
            .Key(24, T().Hip(0.06f, -0.03f, 0f).Chest(4f).Head(-14f).Feet(0.34f, -0.30f).HandF(0.36f, 1.70f).Blade(74f).HandN(-0.26f, 0.86f).BladeN(-140f), Ease.InCubic)
            .Key(31, T().Hip(0.06f, -0.03f, 0f).Chest(4f).Head(-14f).Feet(0.34f, -0.30f).HandF(0.32f, 1.72f).Blade(82f).HandN(-0.26f, 0.86f).BladeN(-140f))
            .Key(48, Ready(), Ease.InOutQuad)
            .Travel(12, 19, .32f).Travel(32, 42, -.24f)
            .Hit(18, 24, TsugumiMoves.FarKnife, 6, HitLevel.High, new Vector2(1.1f, 3.8f), stun: 22, launch: true, radius: 0.19f)
            .Vector(StrikeVector.Upward).Crit()
            .Cue(4, RiseTellCue, sound: false).Accent(18, RiseCutCue).Cue(30, FadeCue, sound: false).Sword();

        /// <summary>
        /// Backstep Toss: she is not there. One hop back out of his blow, untouchable while she leaves the ground, and a knife at his belt as she lands. She stands on
        /// her heels for 28 frames after it: whoever follows her in catches her.
        /// </summary>
        static MoveDef BackstepToss() => new MoveDef(BackstepTossId, "Backstep Toss", 54)
            .Key(4, Pocket().Hip(-0.06f, -0.30f, 6f), Ease.OutQuad)
            .Key(10, T().Hip(-0.08f, -0.05f, 10f).Chest(8f).Head(-8f).FootN(0.22f, 0.26f, -12f).FootF(-0.12f, 0.22f, -30f).HandF(0.36f, 1.16f).Blade(60f).HandN(-0.10f, 1.00f).BladeN(-120f), Ease.OutQuad)
            .Key(17, MidBack(), Ease.InQuad).Key(23, MidBack())
            .Key(26, MidOut(), Ease.OutExpo).Key(33, MidOut())
            .Key(54, Ready(), Ease.InOutQuad)
            .Travel(4, 17, -1.60f).Invuln(4, 14)
            .Cue(4, BackstepTellCue, sound: false).Cue(17, BackstepLandCue, sound: false).Cue(33, FadeCue, sound: false).Fx(4, 4, FxKind.Dust).Fx(17, 17, FxKind.Dust)
            .Throw(26, Kunai("tsugumi.backstepToss.kunai", HitLevel.Mid, StrikeVector.Mid), new Vector2(0.88f, 1.06f));

        /// <summary>
        /// Undelivered: she holds a vial out to him on her open hand and waits. Whoever strikes it from the front breaks it, reels, and is cut by her step
        /// (<see cref="Forwarded"/>). Whoever leaves it alone, throws something at it or walks round her has 24 frames as she puts it away.
        /// </summary>
        static MoveDef Undelivered()
        {
            Pose offered = Ready().Hip(-0.09f, -0.15f, 8f).Chest(4f).Head(-4f).HandN(0.54f, 1.04f).BladeN(90f).HandF(-0.22f, 0.92f).Blade(150f);
            var m = new MoveDef(UndeliveredId, "Undelivered", 68)
                .Key(10, offered, Ease.OutQuad).Key(44, offered.Clone())
                .Key(68, Ready(), Ease.InOutQuad)
                .Accent(2, VialOfferCue).Accent(14, VialLiveCue).Cue(46, FadeCue, sound: false).Fx(3, 3, FxKind.Glint);
            m.counterFrom = 14;
            m.counterTo = 44;
            m.counterFrontOnly = true;
            m.counterAnswer = UndeliveredAnswer;
            return m;
        }

        // ---------------------------------------------------------------------------------------------- Return to Sender
        /// <summary>Return to Sender: the knife drawn back past her ear, and one long thrust with her whole body behind it.</summary>
        static MoveDef Lunge() => new MoveDef("tsugumi.lunge", "Return to Sender", 69)
            .Key(10, T().Hip(-0.10f, -0.30f, 8f).Chest(-14f).Head(12f).Feet(0.38f, -0.44f).HandF(-0.10f, 1.16f).Blade(8f).HandN(0.34f, 0.96f).BladeN(-120f), Ease.OutQuad)
            .Key(23, T().Hip(-0.14f, -0.36f, 9f).Chest(-16f).Head(14f).Feet(0.40f, -0.46f).HandF(-0.16f, 1.12f).Blade(6f).HandN(0.36f, 0.92f).BladeN(-120f))
            .Key(26, Lean(0.17f, -0.26f, -24f).HandF(0.80f, 0.94f).Blade(0f).HandN(-0.32f, 0.90f).BladeN(-170f), Ease.OutExpo)
            .Key(39, Lean(0.18f, -0.30f, -26f).HandF(0.80f, 0.88f).Blade(-4f).HandN(-0.34f, 0.92f).BladeN(-170f))
            .Key(48, Lean(0.16f, -0.34f, -24f).HandF(0.66f, 0.78f).Blade(-14f).HandN(-0.26f, 0.84f).BladeN(-160f), Ease.OutQuad)
            .Key(69, Sender(), Ease.InOutQuad)
            .Armour(19, 25).Move(23, 39, 13.8f)
            .Hit(26, 39, TsugumiMoves.FarKnife, Dmg(15), HitLevel.Mid, new Vector2(3.6f, 0.8f), stun: 24, heavy: true, radius: 0.18f)
            .Vector(StrikeVector.Thrust)
            .Cue(10, LungeTellCue, sound: false).Accent(26, LungeCutCue).Cue(47, FadeCue, sound: false).Fx(23, 23, FxKind.Dust).Sword();

        /// <summary>Glass Scissor: both arms wide, the far knife across him, a beat, and the two of them shut on him. The second one floors him.</summary>
        static MoveDef GlassScissor() => new MoveDef(GlassScissorId, "Glass Scissor", 71)
            .Key(8, T().Hip(-0.06f, -0.24f, 4f).Chest(6f).Head(0f).Feet(0.36f, -0.40f).HandF(-0.22f, 1.26f).Blade(150f).HandN(-0.28f, 0.78f).BladeN(-150f), Ease.OutQuad)
            .Key(17, T().Hip(-0.08f, -0.26f, 5f).Chest(8f).Head(-2f).Feet(0.36f, -0.40f).HandF(-0.24f, 1.28f).Blade(154f).HandN(-0.30f, 0.76f).BladeN(-154f))
            .Key(20, Lean(0.13f, -0.22f, -18f).HandF(0.72f, 0.98f).Blade(-6f).HandN(-0.28f, 0.76f).BladeN(-154f), Ease.OutExpo)
            .Key(23, Lean(0.13f, -0.23f, -20f).HandF(0.66f, 0.90f).Blade(-22f).HandN(-0.28f, 0.76f).BladeN(-154f), Ease.InCubic)
            .Key(31, T().Hip(-0.02f, -0.26f, 0f).Chest(2f).Head(2f).Feet(0.40f, -0.40f).HandF(-0.06f, 1.34f).Blade(140f).HandN(-0.12f, 0.70f).BladeN(-140f), Ease.InOutQuad)
            .Key(34, T().Hip(-0.02f, -0.26f, 0f).Chest(2f).Head(2f).Feet(0.40f, -0.40f).HandF(-0.06f, 1.34f).Blade(140f).HandN(-0.12f, 0.70f).BladeN(-140f))
            .Key(37, Lean(0.16f, -0.24f, -20f).HandF(0.74f, 1.02f).Blade(-14f).HandN(0.68f, 0.80f).BladeN(16f), Ease.OutExpo)
            .Key(41, Lean(0.16f, -0.28f, -24f).HandF(0.66f, 0.84f).Blade(-28f).HandN(0.62f, 0.88f).BladeN(30f), Ease.InCubic)
            .Key(50, Lean(0.15f, -0.28f, -24f).HandF(0.62f, 0.80f).Blade(-32f).HandN(0.58f, 0.86f).BladeN(34f))
            .Key(71, Sender(), Ease.InOutQuad)
            .Travel(12, 21, .85f).Travel(31, 38, .62f)
            .Hit(20, 23, TsugumiMoves.FarKnife, 6, HitLevel.Mid, new Vector2(0.6f, 0f), stun: 22, radius: 0.16f)
            .Vector(StrikeVector.Mid)
            .Hit(37, 41, TsugumiMoves.Knives, 9, HitLevel.Mid, new Vector2(3.2f, 1.2f), stun: 24, knockdown: true, heavy: true, radius: 0.17f, postureMul: 1.5f)
            .Vector(StrikeVector.Mid)
            .Cue(4, ScissorTellCue, sound: false).Accent(20, ScissorCutCue).Accent(37, ScissorCutCue).Cue(49, FadeCue, sound: false).Sword();

        /// <summary>
        /// Return Post: a knife at his head from the near hand and one at his ankles from the far one. A knife that he guards or takes is spent. One he ducks, jumps or
        /// steps past stops behind him, hangs there and comes back (<see cref="Letter"/>).
        /// </summary>
        static MoveDef ReturnPost() => new MoveDef(ReturnPostId, "Return Post", 74)
            .Key(9, T().Hip(-0.08f, -0.22f, 6f).Chest(6f).Head(-4f).Feet(0.34f, -0.40f).HandN(-0.14f, 1.36f).BladeN(110f).HandF(0.30f, 0.90f).Blade(-140f), Ease.OutQuad)
            .Key(20, T().Hip(-0.09f, -0.23f, 7f).Chest(8f).Head(-6f).Feet(0.34f, -0.40f).HandN(-0.16f, 1.38f).BladeN(114f).HandF(0.30f, 0.90f).Blade(-140f))
            .Key(24, HighOut().HandF(-0.10f, 0.86f).Blade(-140f), Ease.OutExpo).Key(28, HighOut().HandF(-0.10f, 0.86f).Blade(-140f))
            .Key(35, Lean(0.0f, -0.40f, -20f).HandF(-0.18f, 0.54f).Blade(-150f).HandN(0.28f, 0.90f).BladeN(-130f), Ease.InOutQuad)
            .Key(39, Lean(0.0f, -0.40f, -20f).HandF(-0.20f, 0.54f).Blade(-150f).HandN(0.28f, 0.90f).BladeN(-130f))
            .Key(42, T().Hip(0.12f, -0.46f, -14f).Chest(-32f).Head(30f).Feet(0.50f, -0.44f).HandF(0.72f, 0.36f).Blade(0f).HandN(-0.24f, 0.72f).BladeN(-150f), Ease.OutExpo)
            .Key(52, T().Hip(0.12f, -0.46f, -14f).Chest(-32f).Head(30f).Feet(0.50f, -0.44f).HandF(0.70f, 0.38f).Blade(4f).HandN(-0.24f, 0.72f).BladeN(-150f))
            .Key(74, Sender(), Ease.InOutQuad)
            .Cue(4, PostTellCue, sound: false).Cue(52, FadeCue, sound: false)
            .Throw(24, Letter("tsugumi.returnPost.high", HitLevel.High), new Vector2(0.88f, 1.47f))
            .ThrowAlso(42, Letter("tsugumi.returnPost.low", HitLevel.Low), new Vector2(0.92f, 0.36f));

        /// <summary>
        /// Overflight: over his head with a knife hanging under her, down behind him, a beat in which she can be seen to turn, and both knives into his back. The first
        /// is an overhead that passes over a Kage who ducks, the second any guard stops, whichever way he faces.
        /// </summary>
        static MoveDef Overflight() => new MoveDef(OverflightId, "Overflight", 85)
            .Key(7, T().Hip(0f, -0.40f, -6f).Chest(-24f).Head(26f).Feet(0.32f, -0.34f).HandN(0.10f, 0.70f).BladeN(-120f).HandF(-0.18f, 0.80f).Blade(-150f), Ease.OutQuad)
            .Key(14, T().Hip(0f, -0.42f, -6f).Chest(-24f).Head(28f).Feet(0.32f, -0.34f).HandN(0.10f, 0.68f).BladeN(-120f).HandF(-0.18f, 0.78f).Blade(-150f))
            .Key(22, Tucked(-34f, 0.62f), Ease.OutQuad)
            .Key(25, Tucked(-52f, 0.44f), Ease.OutExpo).Key(29, Tucked(-52f, 0.42f))
            .Key(39, T().Hip(0f, -0.38f, -4f).Chest(-14f).Head(12f).Feet(0.36f, -0.36f).HandN(-0.10f, 0.72f).BladeN(-140f).HandF(-0.16f, 0.90f).Blade(-150f), Ease.InQuad)
            .Key(49, T().Hip(-0.06f, -0.30f, 4f).Chest(2f).Head(2f).Feet(0.36f, -0.40f).HandN(-0.20f, 0.80f).BladeN(-40f).HandF(-0.14f, 1.00f).Blade(-30f), Ease.InOutQuad)
            .Key(54, T().Hip(-0.07f, -0.30f, 5f).Chest(3f).Head(2f).Feet(0.36f, -0.40f).HandN(-0.22f, 0.80f).BladeN(-36f).HandF(-0.16f, 1.00f).Blade(-26f))
            .Key(57, Lean(0.16f, -0.22f, -20f).HandN(0.68f, 0.82f).BladeN(4f).HandF(0.70f, 0.98f).Blade(-4f), Ease.OutExpo)
            .Key(61, Lean(0.17f, -0.23f, -22f).HandN(0.68f, 0.80f).BladeN(2f).HandF(0.70f, 0.96f).Blade(-6f)).Key(67, Lean(0.17f, -0.23f, -22f).HandN(0.66f, 0.78f).BladeN(0f).HandF(0.68f, 0.94f).Blade(-8f))
            .Key(85, Sender(), Ease.InOutQuad)
            .Vault(14, 39, 0.98f, 1.3f, 0.7f, 0.35f).NoPush(14, 40).Invuln(15, 23)
            .Travel(50, 57, .30f)
            .Hit(25, 29, UnderHer, 4, HitLevel.Overhead, new Vector2(0.4f, 0f), stun: 18, hitstop: 5, shake: 0.10f, radius: 0.13f).Vector(StrikeVector.HighOverhead)
            .Hit(57, 61, TsugumiMoves.Knives, 6, HitLevel.Mid, new Vector2(2.2f, 0.4f), stun: 22, hitstop: 7, shake: 0.16f, radius: 0.13f).Vector(StrikeVector.Thrust)
            .Cue(4, FlightTellCue, sound: false).Accent(25, FlightPassCue).Cue(39, FlightLandCue, sound: false).Accent(57, FlightCutCue).Cue(66, FadeCue, sound: false)
            .Fx(4, 4, FxKind.Glint).Fx(14, 14, FxKind.Dust).Fx(39, 39, FxKind.Dust).Sword();
        static readonly HitPoint[] UnderHer = { HitPoint.BladeN };
        static Pose Tucked(float bow, float hand) => T().Hip(0f, 0f, -14f).Chest(bow).Head(20f).LegN(86f, -128f).LegF(64f, -118f).HandN(0.20f, hand).BladeN(-88f).HandF(-0.34f, 1.02f).Blade(-170f);

        // her mantle shut round her like two wings, and thrown open
        static Pose Folded() => T().Hip(-0.05f, -0.22f, 4f).Chest(-6f).Head(8f).Feet(0.32f, -0.36f).HandN(0.20f, 1.14f).BladeN(-110f).HandF(0.24f, 1.18f).Blade(-110f);
        static Pose Burst() => T().Hip(0.16f, -0.18f, -12f).Chest(-22f).Head(16f).Feet(0.48f, -0.32f).HandN(0.76f, 0.94f).BladeN(-150f).HandF(0.78f, 1.00f).Blade(150f);

        /// <summary>Wingbeat, her shove once she is the Sender: the mantle shuts round her, and bursts open with both forearms behind it.</summary>
        internal static MoveDef Wingbeat() => PushAway.Blow(new MoveDef(WingbeatId, "Wingbeat", 53)
            .Key(7, Folded(), Ease.OutQuad).Key(16, Folded())
            .Key(19, Burst(), Ease.OutExpo).Key(30, Burst())
            .Key(53, Sender(), Ease.InOutQuad)
            .Travel(12, 19, .20f).Travel(32, 44, -.20f)
            .Accent(3, WingFoldCue).Accent(18, WingBurstCue).Cue(30, FadeCue, sound: false), 18, 23, TsugumiMoves.Hands, 5, radius: .17f);

        /// <summary>
        /// False Address: the same shut wings, held. A blow from the front breaks an empty shell of glass, and she comes down on him from above
        /// (<see cref="FalseAddressAnswer"/>). So shut wings always say one thing: guard, don't swing. Left alone they open on nothing.
        /// </summary>
        static MoveDef FalseAddress()
        {
            var m = new MoveDef(FalseAddressId, "False Address", 68)
                .Key(8, Folded(), Ease.OutQuad).Key(43, Folded())
                .Key(47, Burst().Hip(0f, -0.20f, 0f), Ease.OutQuad).Key(52, Burst().Hip(0f, -0.20f, 0f))
                .Key(68, Sender(), Ease.InOutQuad)
                .Accent(3, WingFoldCue).Accent(14, VialLiveCue).Cue(46, FadeCue, sound: false).Fx(3, 3, FxKind.Glint);
            m.counterFrom = 14;
            m.counterTo = 42;
            m.counterFrontOnly = true;
            m.counterAnswer = FalseAddressAnswer;
            return m;
        }

        /// <summary>
        /// The change (<see cref="PhaseDef.enterMove"/>): the vials on her hat crack, the seal goes, the mantle opens as wings of glass, and she turns both knives round.
        /// Nothing hurts her until the wings stand, and she hurts nobody. The lunge the phase is named for follows it.
        /// </summary>
        static MoveDef Unseal() => new MoveDef("tsugumi.unsealed", "Return to Sender", 118)
            .Key(12, T().Hip(-0.06f, -0.20f, 4f).Chest(-20f).Head(-14f).Feet(0.28f, -0.32f).HandF(0.16f, 0.80f).Blade(-50f).HandN(0.10f, 0.76f).BladeN(-60f), Ease.InOutQuad)
            .Key(32, T().Hip(-0.06f, -0.34f, 2f).Chest(-34f).Head(-10f).Feet(0.30f, -0.34f).HandF(0.18f, 0.92f).Blade(-80f).HandN(0.14f, 0.88f).BladeN(-86f), Ease.InOutQuad)
            .Key(46, T().Hip(-0.06f, -0.36f, 2f).Chest(-36f).Head(-10f).Feet(0.30f, -0.34f).HandF(0.16f, 0.94f).Blade(-84f).HandN(0.12f, 0.90f).BladeN(-90f))
            .Key(56, T().Hip(0f, -0.02f, 6f).Chest(16f).Head(-22f).Feet(0.26f, -0.30f).HandF(0.42f, 1.54f).Blade(60f).HandN(-0.44f, 1.42f).BladeN(130f), Ease.OutExpo)
            .Key(80, T().Hip(0f, -0.04f, 5f).Chest(14f).Head(-18f).Feet(0.26f, -0.30f).HandF(0.44f, 1.50f).Blade(56f).HandN(-0.44f, 1.38f).BladeN(134f))
            .Key(96, T().Hip(0.02f, -0.18f, -6f).Chest(-14f).Head(12f).Feet(0.36f, -0.38f).HandF(0.42f, 1.02f).Blade(-150f).HandN(0.18f, 0.92f).BladeN(-150f), Ease.InOutQuad)
            .Key(118, Sender(), Ease.InOutQuad)
            .Invuln(0, 96).Armour(0, 118)
            .Accent(4, UnsealCrackCue).Accent(32, UnsealShedCue).Accent(52, UnsealWingsCue).Accent(90, UnsealGripCue)
            .Fx(52, 52, FxKind.Dust).Gust(52, new Vector2(3f, 6f), 0.3f)
            .Step(117, FaceHim).Sword();

        // ---------------------------------------------------------------------------------------------- knives that come back
        /// <summary>How far past him an outgoing knife stops, metres; the frames it hangs there, and how fast it comes home.</summary>
        const float Past = 2.2f, HomeSpeed = 9.5f;
        const int Hangs = 28;
        static readonly ProjectileDef HungHigh = Hung(HitLevel.High), HungMid = Hung(HitLevel.Mid), HungLow = Hung(HitLevel.Low);
        static readonly ProjectileDef HomeHigh = Home(HitLevel.High), HomeMid = Home(HitLevel.Mid), HomeLow = Home(HitLevel.Low);

        /// <summary>Where a knife on its way out turns (world x).</summary>
        sealed class Turn { public float x; }

        /// <summary>A knife of Return Post on its way out: it stops <see cref="Past"/> behind where he stood as it left her hand, or at the wall.</summary>
        static ProjectileDef Letter(string id, HitLevel level)
        {
            var d = Kunai(id, level, level == HitLevel.Low ? StrikeVector.Low : StrikeVector.Mid);
            d.lifeFrames = 90;
            d.steer = p =>
            {
                var f = p.Owner;
                if (Gone(f)) { p.Kill(); return; }
                if (p.Tag is not Turn turn)
                {
                    float past = (f.opponent != null ? f.opponent.Pos.x : p.Position.x + p.Dir * 2f) + p.Dir * Past;
                    p.Tag = turn = new Turn { x = Mathf.Clamp(past, f.StageLeft + 0.2f, f.StageRight - 0.2f) };
                }
                if ((p.Position.x - turn.x) * p.Dir < 0f) return;
                var at = p.Position;
                p.Kill();
                Hang(f, level, at);
            };
            return d;
        }

        /// <summary>She is beaten, or there is no fight: her knives go with her.</summary>
        static bool Gone(Fighter f) => f == null || f.ctx == null || f.state == FState.KO;

        /// <summary>Hangs a knife in the air at <paramref name="at"/>, its point at her. It hurts nobody until it flies.</summary>
        static void Hang(Fighter f, HitLevel level, Vector2 at)
        {
            var d = level == HitLevel.High ? HungHigh : level == HitLevel.Low ? HungLow : HungMid;
            Projectile.SpawnAimed(f.ctx, f, d, at, new Vector2(Toward(f, at.x) * 0.01f, 0f)).Harmless = true;
        }

        static float Toward(Fighter f, float x) => f.Pos.x >= x ? 1f : -1f;

        static ProjectileDef Hung(HitLevel level) => new()
        {
            id = "tsugumi.letter.hung", speed = 0f, radius = 0.12f, lifeFrames = 240, ignoreBounds = true,
            hit = new HitWindow { dmg = 1, level = level },          // never used: it is harmless
            bodyMesh = KunaiMesh, flightCue = PostHangCue,
            steer = p =>
            {
                var f = p.Owner;
                if (Gone(f)) { p.Kill(); return; }
                p.Harmless = true;
                p.Velocity = Vector2.zero;
                if (p.Age < Hangs) return;
                var at = p.Position;
                p.Kill();
                var home = level == HitLevel.High ? HomeHigh : level == HitLevel.Low ? HomeLow : HomeMid;
                Projectile.SpawnAimed(f.ctx, f, home, at, new Vector2(Toward(f, at.x) * HomeSpeed, 0f));
            },
        };

        /// <summary>On its way back to her hand, level, at the height it hung at. She catches it.</summary>
        static ProjectileDef Home(HitLevel level)
        {
            string height = level == HitLevel.High ? "high" : level == HitLevel.Low ? "low" : "mid";
            var d = Kunai("tsugumi.letter." + height, level, level == HitLevel.Low ? StrikeVector.Low : StrikeVector.Mid, 4, HomeSpeed);
            d.lifeFrames = 150;
            d.ignoreBounds = true;
            d.flightCue = PostHomeCue;
            d.steer = p =>
            {
                var f = p.Owner;
                if (Gone(f)) { p.Kill(); return; }
                if ((f.Pos.x - p.Position.x) * p.Dir > 0.45f) return;
                EffectCues.Play(PostCatchCue, p.Position, new CueArgs { owner = f, dir = new Vector2(p.Dir, 0f), scale = 1f });
                p.Kill();
            };
            return d;
        }

        // ---------------------------------------------------------------------------------------------- Dead Letters
        /// <summary>What a flight remembers: the floor, the spot the next dive is for and the side it comes from.</summary>
        sealed class Flight { public float ground, x, side = 1f; }
        static readonly ConditionalWeakTable<Fighter, Flight> Flights = new();
        static Flight Of(Fighter f) => Flights.GetValue(f, _ => new Flight());

        /// <summary>How far to his side and how high over the floor she shows before a dive, metres, and how fast she falls (metres a second, down).</summary>
        const float DiveSide = 1.5f, DiveHeight = 2.2f, DiveFall = 11f;

        /// <summary>
        /// Dead Letters, her ultimate. The wings open and she is gone from sight (<see cref="DeadLetters"/>). Three times a mark follows Kage, locks, and she drops on it
        /// out of the air and skims on through to his other side (<see cref="DeadDive1"/> to 3). Then she lands, opens both arms, and three knives hang behind him and
        /// come back to her: head, belt, ankles (<see cref="DeadRecall"/>). It leaves her on one knee for more than a second.
        /// Every beat has its own warning: the mark and 18 frames of her hanging in sight before a dive, 28 frames of each knife hanging before it flies. A blow that is
        /// more than a light one stops the opening, and any blow stops the recall.
        /// </summary>
        static void BuildDeadLetters()
        {
            DeadRecall = new MoveDef("tsugumi.deadLetters.recall", "Dead Letters", 206)
                .Key(10, T().Hip(0f, -0.36f, 0f).Chest(-16f).Head(10f).Feet(0.40f, -0.40f).HandF(0.20f, 0.70f).Blade(-140f).HandN(0.10f, 0.62f).BladeN(-150f), Ease.OutQuad)
                .Key(28, T().Hip(-0.04f, -0.22f, 6f).Chest(12f).Head(-8f).Feet(0.34f, -0.40f).HandF(0.62f, 1.22f).Blade(80f).HandN(-0.40f, 1.24f).BladeN(110f), Ease.InOutQuad)
                .Key(136, T().Hip(-0.05f, -0.24f, 7f).Chest(13f).Head(-8f).Feet(0.34f, -0.40f).HandF(0.60f, 1.18f).Blade(84f).HandN(-0.40f, 1.20f).BladeN(112f))
                .Key(150, T().Hip(0f, -0.46f, -8f).Chest(-34f).Head(14f).FootN(0.34f, 0.13f).FootF(-0.36f, 0.18f, -40f).HandF(0.38f, 0.44f).Blade(-60f).HandN(0.16f, 0.46f).BladeN(-70f), Ease.InQuad)
                .Key(184, T().Hip(0f, -0.46f, -8f).Chest(-36f).Head(16f).FootN(0.34f, 0.13f).FootF(-0.36f, 0.18f, -40f).HandF(0.38f, 0.43f).Blade(-60f).HandN(0.16f, 0.45f).BladeN(-70f))
                .Key(206, Sender(), Ease.InOutQuad)
                .Step(0, FaceHim)
                .Step(36, f => Recall(f, HitLevel.High, 1.45f)).Step(58, f => Recall(f, HitLevel.Mid, 1.05f)).Step(80, f => Recall(f, HitLevel.Low, 0.36f))
                .Cue(22, RecallTellCue, sound: false).Accent(36, RecallCallCue).Accent(58, RecallCallCue).Accent(80, RecallCallCue)
                .Cue(146, RecallSpentCue, sound: false).Sword();
            DeadDive3 = Dive("tsugumi.deadLetters.dive3").Then(DeadRecall);
            DeadDive2 = Dive("tsugumi.deadLetters.dive2").Then(DeadDive3);
            DeadDive1 = Dive("tsugumi.deadLetters.dive1").Then(DeadDive2);
            DeadLetters = new MoveDef(DeadLettersId, "Dead Letters", 64)
                .Key(12, T().Hip(-0.02f, -0.38f, 0f).Chest(-28f).Head(24f).Feet(0.34f, -0.36f).HandF(0.14f, 0.74f).Blade(-120f).HandN(0.08f, 0.70f).BladeN(-120f), Ease.OutQuad)
                .Key(24, T().Hip(0f, -0.06f, 6f).Chest(12f).Head(-14f).Feet(0.30f, -0.34f).HandF(0.52f, 1.48f).Blade(40f).HandN(-0.46f, 1.38f).BladeN(150f), Ease.OutExpo)
                .Key(42, T().Hip(0f, -0.10f, 5f).Chest(10f).Head(-12f).Feet(0.30f, -0.34f).HandF(0.54f, 1.44f).Blade(36f).HandN(-0.46f, 1.34f).BladeN(152f))
                .Key(48, T().Hip(0f, -0.40f, -4f).Chest(-20f).Head(20f).Feet(0.32f, -0.34f).HandF(-0.14f, 0.80f).Blade(-150f).HandN(-0.20f, 0.72f).BladeN(-150f), Ease.OutQuad)
                .Key(56, T().Hip(0f, 0.04f, 2f).Chest(8f).Head(-14f).LegN(10f, -20f, -30f).LegF(-14f, -20f, -40f).HandF(0.10f, 1.70f).Blade(90f).HandN(0f, 1.66f).BladeN(90f), Ease.OutExpo)
                .Key(64, T().Hip(0f, 0.04f, 2f).Chest(8f).Head(-14f).LegN(10f, -20f, -30f).LegF(-14f, -20f, -40f).HandF(0.10f, 1.70f).Blade(90f).HandN(0f, 1.66f).BladeN(90f))
                .Armour(18, 48).Invuln(50, 64).Vanish(56, 64).NoPush(50, 64)
                .Step(0, f => Of(f).ground = f.Pos.y)
                .Cue(4, LettersTellCue, sound: false).Accent(20, LettersWingsCue).Cue(56, LettersGoneCue, sound: false)
                .Fx(4, 4, FxKind.Glint).Fx(50, 50, FxKind.Dust).Gust(20, new Vector2(2f, 7f), 0.3f)
                .Then(DeadDive1).Sword();
        }

        /// <summary>One dive. Out of sight to frame 25; the mark follows him to 16 and locks; she shows on 26, falls from 38, lands by 50 and skims on through him.</summary>
        static MoveDef Dive(string id) => new MoveDef(id, "Dead Letters", 70)
            .Key(26, TsugumiMoves.StoopHang(), Ease.Linear).Key(38, TsugumiMoves.StoopHang())
            .Key(43, TsugumiMoves.StoopPoint(), Ease.OutQuad).Key(47, TsugumiMoves.StoopPoint())
            .Key(50, TsugumiMoves.StoopDown(), Ease.OutQuad).Key(60, TsugumiMoves.StoopDown())
            .Key(70, Sender(), Ease.InOutQuad)
            .Vanish(0, 25).Invuln(0, 27).NoPush(0, 63).Hang(26, 37)
            .Step(1, DiveMark).Step(16, DiveLock).Step(26, DiveShow).Step(38, DiveDrop)
            .Travel(51, 62, 1.90f)
            .Hit(44, 52, TsugumiMoves.Knives, 5, HitLevel.Overhead, new Vector2(1.2f, 0.4f), stun: 24, hitstop: 7, shake: 0.20f, heavy: true, radius: 0.13f).Vector(StrikeVector.HighOverhead)
            .Cue(26, DiveShowCue, sound: false).Accent(38, DiveFallCue).Accent(50, DiveLandCue)
            .Fx(26, 26, FxKind.Glint).Fx(50, 50, FxKind.Dust).Sword();

        /// <summary>Turns her to him where she stands.</summary>
        static void FaceHim(Fighter f)
        {
            if (f.opponent != null) f.Warp(f.Pos, f.opponent.Pos.x);
        }

        static void DiveMark(Fighter f)
        {
            var him = f.opponent;
            if (him == null) return;
            EffectCues.Play(DiveMarkCue, new Vector2(him.Pos.x, Of(f).ground), new CueArgs { owner = f, muteSound = true, scale = 1f, follow = him.transform, seconds = f.TicksUntil(16) / 60f });
        }

        /// <summary>The spot is fixed. She comes from the side she is on, unless the wall leaves no room there.</summary>
        static void DiveLock(Fighter f)
        {
            var s = Of(f);
            s.x = Mathf.Clamp(f.opponent != null ? f.opponent.Pos.x : f.Pos.x, f.StageLeft, f.StageRight);
            s.side = f.Pos.x >= s.x ? 1f : -1f;
            float room = s.side > 0f ? f.StageRight - s.x : s.x - f.StageLeft;
            if (room < 0.9f) s.side = -s.side;
            EffectCues.Play(DiveLockCue, new Vector2(s.x, s.ground), new CueArgs { owner = f, scale = 1f, dir = new Vector2(-s.side, 0f), seconds = f.TicksUntil(44) / 60f });
        }

        static void DiveShow(Fighter f)
        {
            var s = Of(f);
            f.Warp(new Vector2(s.x + s.side * DiveSide, s.ground + DiveHeight), s.x);
        }

        /// <summary>Down so that her points are on him at the height of his chest, and she touches the deck just in front of the spot.</summary>
        static void DiveDrop(Fighter f)
        {
            var s = Of(f);
            float gap = Mathf.Max(0f, Mathf.Abs(s.x - f.Pos.x) - 0.75f);
            f.rb.linearVelocity = new Vector2(f.facing * gap / 0.117f, -DiveFall);
        }

        /// <summary>One of her knives hangs behind him, out of the glass that fell there, and flies home.</summary>
        static void Recall(Fighter f, HitLevel level, float height)
        {
            if (Gone(f)) return;
            float him = f.opponent != null ? f.opponent.Pos.x : f.Pos.x + f.facing * 2f, away = him >= f.Pos.x ? 1f : -1f;
            float x = Mathf.Clamp(him + away * Past, f.StageLeft - 0.8f, f.StageRight + 0.8f);
            Hang(f, level, new Vector2(x, f.Pos.y + height));
        }
    }
}
