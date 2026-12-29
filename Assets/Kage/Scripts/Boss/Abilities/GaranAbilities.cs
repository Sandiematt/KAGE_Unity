using Kage.Rules;
using UnityEngine;
using static Kage.BossAbility;
using static Kage.PoseLib;

namespace Kage
{
    /// <summary>
    /// Garan's abilities (SAN-104 + Karate · Sumō martial combos &amp; Raikon vanguard lightning, ADR-0008):
    /// <list type="bullet">
    /// <item><b>Storm Fist</b> (<c>stormFist</c>), <b>Tsuppari</b> (<c>garanTsuppari</c>), <b>Charge</b> (<c>charge</c>), and <b>Clinch</b>
    /// (<c>garan.clinch</c>): his four SAN-104 slots.</item>
    /// <item><b>Seiken · Gedan Mawashi</b> (<c>garan.gedanCombo</c>): Kyokushin + Sumō pocket combination — heavy Shiko step with a Seiken body
    /// punch, Harite guard slap, and a whipping Gedan Mawashi Geri low shin kick.</item>
    /// <item><b>Shiko Raijin Stomp</b> (<c>garan.shikoStomp</c>): ceremonial Sumō high leg lift
    /// into a thunderous stomp that sends a short Raikon-trained delayed floor spark line ahead.</item>
    /// <item><b>Broken Static Palm</b> (<c>garan.brokenPalm</c>): Garan's scarred vanguard version of Raikon's Static Palm — a
    /// heavy lunging palm.</item>
    /// <item>Hammer Drop changes guard height. Gate Lift launches with the rear gauntlet. Fault Steps come from range, Iron Reap sweeps low up close.</item>
    /// </list>
    /// All of those are his hands and feet, and belong to "Thunderstruck". Once he is "Stormbroken" the cleaver is out and stays out (the owner's
    /// rework, 2026-12-23), and he has four others: Falling Gate (a leaping cleave that closes the distance), Iron Tempest (two full turns with the
    /// cleaver), and into the ground Stormfall Quake (both fists) and Walking Faults (a fist and a step, twice). Both of those knock Kage down.
    /// His cues only sound; his hazards show the plain telegraph and strike (SAN-173).
    /// </summary>
    public static class GaranAbilities
    {
        public const string StormFistId = "stormFist", TsuppariId = "garanTsuppari", ChargeId = "charge", ClinchId = "garan.clinch";
        public const string GedanComboId = "garan.gedanCombo", ShikoStompId = "garan.shikoStomp", BrokenPalmId = "garan.brokenPalm";
        public const string ShockId = "garan.stormFist.shock", ShikoSparkId = "garan.shikoStomp.spark";

        public const string HammerDropId = "garan.hammerDrop", FaultStepsId = "garan.faultSteps";
        static MoveDef HammerDropMove, FaultStepsMove;
        public const string GateLiftId = "garan.gateLift", IronReapId = "garan.ironReap";
        public const string QuakeId = "garan.quake", WalkingFaultsId = "garan.walkingFaults", FallingGateId = "garan.fallingGate", TempestId = "garan.tempest";
        public const string QuakeShockId = "garan.quake.shock";
        static MoveDef QuakeMove, WalkingFaultsMove, FallingGateMove, TempestMove;
        public static HazardDef QuakeShock;

        /// <summary>His shoves (<see cref="PushAway"/>): elbow and shoulder while his hands are empty, the pommel once the cleaver is in them.</summary>
        public const string ShoulderId = "garan.shoulder", PommelId = "garan.pommel";
        static MoveDef ShoulderMove, PommelMove;

        /// <summary>His hands and feet, for "Thunderstruck" only.</summary>
        public static readonly string[] BareHanded =
        {
            StormFistId, TsuppariId, ChargeId, ClinchId, GedanComboId, ShikoStompId, BrokenPalmId, HammerDropId, FaultStepsId, GateLiftId, IronReapId,
            ShoulderId, CloseQuarters.Grindstone, CloseQuarters.ThreshingKnee, CloseQuarters.TwinGates, CloseQuarters.CollarTie, CloseQuarters.Pestle, CloseQuarters.HornToll,
        };
        /// <summary>With the cleaver out, for "Stormbroken" only.</summary>
        public static readonly string[] Stormbroken = { QuakeId, WalkingFaultsId, FallingGateId, TempestId, PommelId, CloseQuarters.ButcherBlock, CloseQuarters.HornRam,
            CloseQuarters.ReapAndRam, CloseQuarters.HiltStorm, CloseQuarters.HornsAndGate, CloseQuarters.TollGate };
        static MoveDef GateLiftMove, IronReapMove;

        public static readonly string[] ExtraIds = { GedanComboId, ShikoStompId, BrokenPalmId, HammerDropId, FaultStepsId, GateLiftId, IronReapId,
            QuakeId, WalkingFaultsId, FallingGateId, TempestId, ShoulderId, PommelId,
            CloseQuarters.Grindstone, CloseQuarters.ThreshingKnee, CloseQuarters.ButcherBlock, CloseQuarters.HornRam,
            CloseQuarters.TwinGates, CloseQuarters.CollarTie, CloseQuarters.Pestle, CloseQuarters.HornToll, CloseQuarters.ReapAndRam, CloseQuarters.HiltStorm, CloseQuarters.HornsAndGate, CloseQuarters.TollGate };

        // ---- effect cues ----
        public const string ShockCue = "VFX_Anime_Ground_Crack";
        public const string ScarChargeCue = "VFX_Kage_GaranScarCharge";
        public const string PalmWaveCue = "VFX_Kage_GaranPalmWave";
        public const string HeavyPalmWaveCue = "VFX_Kage_GaranHeavyPalmWave";
        public const string ShikoChargeCue = "VFX_Kage_GaranShikoCharge";
        public const string ShikoStompCue = "VFX_Kage_GaranShikoStomp";
        public const string SeikenCue = "VFX_Kage_GaranSeiken";
        public const string GedanKickCue = "VFX_Kage_GaranGedanKick";
        public const string ShikoLineMarkCue = "VFX_Kage_GaranShikoLineMark";
        public const string ShikoLineStrikeCue = "VFX_Kage_GaranShikoLineStrike";
        public const string ChargeRushCue = "VFX_Kage_GaranChargeRush";
        public const string ClinchSlamCue = "VFX_Kage_GaranClinchSlam";

        public static readonly string[] CueIds =
        {
            ShockCue, ScarChargeCue, PalmWaveCue, HeavyPalmWaveCue, ShikoChargeCue, ShikoStompCue, SeikenCue, GedanKickCue, ShikoLineMarkCue, ShikoLineStrikeCue,
            ChargeRushCue, ClinchSlamCue,
        };

        // ---- constants of the JS ability code ----
        public const double StormBreakDmg = 19;
        public const double StormBreakGb = 110;
        public const double StormBreakRecovery = 0.75;
        public const double ShockStartPx = 120;
        const double TsuppariTell = 0.5, PalmGap = 0.17, PalmWalkPx = 170, TsuppariRecovery = 0.5;
        const int Palms = 4;
        const double PalmDmg = 6, LastPalmDmg = 10, PalmGb = 24;
        public const double ChargeTell = 0.6, ChargeWallStun = 1.7;
        const double ChargeDur = 3.2, ChargeRunPx = 1050;
        const double ChargeDmg = 22, ChargeGb = 120, ChargeStop = 0.6;
        const double ThrowDmg = 16, ThrowCarry = 0.5, ThrowReachPx = 70, ThrowLiftPx = 120;
        const double ThrowVxPx = 360, ThrowVyPx = 380;
        const float ClinchChance = 0.55f;
        const double GuardLeanPerDmg = 1.3;

        static readonly HitPoint[] Fist = { HitPoint.Fist };
        static readonly HitPoint[] FarFist = { HitPoint.FistF };
        static readonly HitPoint[] BothFists = { HitPoint.Fist, HitPoint.FistF };
        static readonly HitPoint[] LowShin = { HitPoint.ShinN, HitPoint.FootN };
        static readonly HitPoint[] Body = { HitPoint.Fist, HitPoint.FistF, HitPoint.KneeN };

        public static MoveDef GedanComboMove, ShikoStompMove, BrokenPalmMove;
        public static HazardDef ShikoSparkLine;

        public static double Windup => JsTables.AiRole("sub").Windup;
        public static float UnityPerJsDamage => KatanaMoves.Build().jab.hits[0].dmg / (float)JsTables.Move("p1").Dmg;

        static float PostureMul(double gb, double jsDmg) => (float)(gb / (jsDmg * GuardLeanPerDmg));

        /// <summary>Registers Garan's abilities in the <see cref="AbilityCatalog"/> for build scale <paramref name="scale"/>. Idempotent.</summary>
        public static void Register(float scale)
        {
            RegisterCues();
            AbilityCatalog.Register(Def(StormFistId, StormFist(JsTables.BossAbility(StormFistId), scale), roleWindupBaked: true));
            var tsuppari = Def(TsuppariId, Tsuppari(), roleWindupBaked: true);
            tsuppari.weight = 1.5f;     // his own art: of eleven bare-handed abilities the one to be sure of seeing
            AbilityCatalog.Register(tsuppari);
            var charge = Def(ChargeId, Charge());
            charge.weight = 1.2f;
            AbilityCatalog.Register(charge);
            var clinch = JsTables.FightStyle(Garan.Id).Strings;
            JsStyleString grab = null;
            foreach (var s in clinch) if (s.Seq.Length == 1 && s.Seq[0] == "grab") grab = s;
            AbilityCatalog.Register(new AbilityDef
            {
                id = ClinchId, move = Clinch(Metres(grab.Range[1]), scale), cooldownFrames = BossTuning.Current.clinchPressure ? BossTuning.Current.clinchCooldown : 0,
                range = new Vector2(Metres(grab.Range[0]), Metres(grab.Range[1])), chance = ClinchChance,
                when = (self, opp) => opp != null && opp.CanBeThrown && !opp.Has(CharacterFlags.NoGrab)
                    && (opp.IsGuarding || BossTuning.Current.clinchPressure),
            });

            BuildMartialKit();
            System.Func<Fighter, Fighter, bool> whenOpen = (self, opp) => BossTuning.Current.clinchPressure || opp == null || !opp.IsGuarding;
            Reg(GedanComboId, GedanComboMove, 9.0f, 0f, 1.65f, 0.42f, whenOpen).weight = 1.2f;
            Reg(ShikoStompId, ShikoStompMove, 10.0f, 0.65f, 2.5f, 0.32f, whenOpen);
            Reg(BrokenPalmId, BrokenPalmMove, 9.0f, 0f, 1.75f, 0.45f, whenOpen);
            Reg(HammerDropId, HammerDropMove, 8.0f, 0f, 1.45f, 0.46f, whenOpen);
            Reg(FaultStepsId, FaultStepsMove, 9.0f, 1.45f, 3.85f, 0.45f, whenOpen).weight = 1.2f;
            Reg(GateLiftId, GateLiftMove, 7.0f, 0f, 1.65f, 0.5f, whenOpen).weight = 1.2f;
            Reg(IronReapId, IronReapMove, 8.0f, 0f, 1.55f, 0.45f, whenOpen);
            Reg(QuakeId, QuakeMove, 7.5f, 0f, 2.2f, 0.4f);
            Reg(WalkingFaultsId, WalkingFaultsMove, 7.0f, 1.1f, 3.6f, 0.45f).weight = 1.4f;
            // his way in, now that he no longer charges
            Reg(FallingGateId, FallingGateMove, 6.0f, 1.5f, 4.8f, 0.55f).weight = 2.4f;
            Reg(TempestId, TempestMove, 7.0f, 0f, 2.1f, 0.42f);
            PushAway.Reg(ShoulderId, ShoulderMove, 1.15f);
            PushAway.Reg(PommelId, PommelMove, 1.45f);
            CloseQuarters.RegisterGaran();
            Patterns();
        }

        /// <summary>
        /// Garan's strings (sub-boss II, <see cref="SubBossTier.Garan"/>): a pressure brawler who walks his strings forward. The karate pocket
        /// combo flows into the Shiko stomp or the palm barrage; a palm barrage that meets a guard turns into the clinch; the stomp sets up the
        /// Storm Fist overhead or the Static Palm; the big blows roll into the Charge. Stormbroken strings its cuts and quakes only to each other.
        /// </summary>
        static void Patterns()
        {
            var t = SubBossTier.Garan;
            t.Chain(GedanComboId, HammerDropId, ShikoStompId, TsuppariId);
            t.Chain(HammerDropId, ClinchId, GateLiftId, GedanComboId);
            t.Chain(GateLiftId, IronReapId, ShikoStompId, TsuppariId);
            t.Chain(IronReapId, BrokenPalmId, FaultStepsId);
            t.Chain(TsuppariId, ClinchId, StormFistId);
            t.Chain(ShikoStompId, BrokenPalmId, StormFistId);
            t.Chain(StormFistId, FaultStepsId, ChargeId, GedanComboId);
            t.Chain(FaultStepsId, ChargeId, HammerDropId);
            t.Chain(BrokenPalmId, ChargeId, TsuppariId);
            t.Chain(FallingGateId, TempestId, WalkingFaultsId);
            t.Chain(TempestId, QuakeId, FallingGateId);
            t.Chain(WalkingFaultsId, FallingGateId, TempestId);
            t.Chain(QuakeId, WalkingFaultsId, FallingGateId);
        }

        /// <summary>
        /// "Stormbroken": the cleaver high, round and down, and the ground itself. Everything here is timed from the drawings, warns before it
        /// lands and leaves him open after it.
        /// </summary>
        static void BuildStormKit()
        {
            static Pose Hold(Pose p, float x, float y, float blade) => p.HandF(x, y).Blade(blade).Grip();
            static Pose Armed() => GaranMoves.Armed();

            PommelMove = PushAway.Blow(new MoveDef(PommelId, "Pommel Ram", 48)
                .Key(6, Hold(Armed(), 0.04f, 1.16f, 120f), Ease.OutQuad)
                .Key(10, Hold(Armed().Chest(12f), -0.10f, 1.22f, 166f), Ease.OutQuad)
                .Key(18, Hold(Armed().Chest(13f), -0.14f, 1.24f, 168f))
                .Key(20, Hold(new Pose().Hip(0.14f, -0.24f, -11f).Chest(-22f).Head(12f).Feet(0.50f, -0.34f), 0.72f, 0.88f, 183f), Ease.OutExpo)
                .Key(24, Hold(new Pose().Hip(0.15f, -0.25f, -11f).Chest(-23f).Head(12f).Feet(0.50f, -0.34f), 0.76f, 0.87f, 186f))
                .Key(30, Hold(new Pose().Hip(0.12f, -0.22f, -8f).Chest(-16f).Head(9f).Feet(0.46f, -0.34f), 0.54f, 0.86f, 150f))
                .Key(48, Armed(), Ease.InOutQuad)
                .Travel(13, 21, 0.58f).Travel(32, 44, -0.28f)
                .Cue(4, ScarChargeCue).Fx(20, 20, FxKind.Dust)
                .Impulse(20, new Vector2(2.6f, 0.6f)), 20, 23, new[] { HitPoint.Hilt }, 6, radius: .16f).Sword();

            // the whole deck round his fists, behind them too: jumped, or left
            QuakeShock = new HazardDef
            {
                id = QuakeShockId,
                telegraphFrames = 30, withMove = true, endsWithMove = true,
                strikeFrames = 6,
                size = new Vector2(3.6f, 0.55f),
                hit = new HitWindow { dmg = Dmg(9), level = HitLevel.Mid, kb = new Vector2(2.4f, 4.4f), stun = 26, hitstop = 9, shake = 0.4f, knockdown = true, heavy = true },
                telegraphCue = ShikoLineMarkCue,
                strikeCue = ShockCue,
            };
            var raised = P().Hip(-0.06f, -0.06f, 10f).Chest(22f).Head(-14f).Feet(0.34f, -0.34f).HandN(0.06f, 1.98f, 80f).HandF(-0.06f, 1.94f, 80f);
            var down = P().Hip(0.12f, -0.44f, -10f).Chest(-48f).Head(24f).Feet(0.46f, -0.34f).HandN(0.58f, 0.40f, -70f).HandF(0.52f, 0.40f, -70f);
            QuakeMove = new MoveDef(QuakeId, "Stormfall Quake", 92)
                .Key(12, raised, Ease.OutQuad).Key(38, raised)
                .Key(42, down, Ease.InCubic).Key(60, down)
                .Key(92, Armed(), Ease.InOutQuad)
                .Armour(8, 42)
                .Hit(42, 46, BothFists, Dmg(12), HitLevel.Overhead, new Vector2(3.0f, 4.2f), stun: 30, hitstop: 12, shake: 0.55f, knockdown: true, heavy: true, otg: true, radius: 0.2f, postureMul: 1f)
                .Vector(StrikeVector.HighOverhead)
                .Hazard(12, QuakeShock, 0.9f)
                .Cue(4, ScarChargeCue).Cue(16, ScarChargeCue, sound: false).Cue(28, ScarChargeCue, sound: false)
                .Fx(10, 36, FxKind.ChargeDark).Fx(34, 34, FxKind.Glint).Fx(40, 47, FxKind.TrailFist).Fx(42, 42, FxKind.Dust).Fx(42, 42, FxKind.Shockwave)
                .Impulse(42, new Vector2(2.6f, -3.0f));

            // his left fist, a step, and again. Each strip of deck glows before it goes, and the second lies beyond the first.
            WalkingFaultsMove = new MoveDef(WalkingFaultsId, "Walking Faults", 100)
                .Key(9, GaranMoves.Cocked(), Ease.OutQuad).Key(21, GaranMoves.Cocked())
                .Key(25, GaranMoves.Struck(), Ease.InCubic).Key(32, GaranMoves.Struck())
                .Key(44, GaranMoves.Cocked(), Ease.InOutQuad).Key(52, GaranMoves.Cocked())
                .Key(56, GaranMoves.Struck(), Ease.InCubic).Key(72, GaranMoves.Struck())
                .Key(100, Armed(), Ease.InOutQuad)
                .Travel(14, 24, 0.20f).Travel(36, 54, 0.95f)
                .Armour(12, 56)
                .Hit(25, 29, FarFist, Dmg(6), HitLevel.Mid, new Vector2(1.6f, 3.0f), stun: 24, hitstop: 8, shake: 0.3f, knockdown: true, heavy: true, radius: 0.18f)
                .Vector(StrikeVector.HighOverhead)
                .Hit(56, 60, FarFist, Dmg(8), HitLevel.Mid, new Vector2(2.8f, 3.8f), stun: 26, hitstop: 10, shake: 0.42f, knockdown: true, heavy: true, radius: 0.18f)
                .Vector(StrikeVector.HighOverhead)
                .Hazard(7, GaranMoves.Faultline, 1.75f).HazardAlso(38, GaranMoves.Faultline, 2.5f)
                .Cue(5, ScarChargeCue).Cue(36, ScarChargeCue, sound: false)
                .Fx(8, 8, FxKind.Glint).Fx(23, 30, FxKind.TrailFist).Fx(54, 61, FxKind.TrailFist).Fx(25, 25, FxKind.Dust).Fx(56, 56, FxKind.Dust)
                .Impulse(25, new Vector2(0.8f, -2.2f)).Impulse(56, new Vector2(1.4f, -2.8f));

            // He sinks, leaps to where Kage stood, and comes down with the cleaver. Walk under it, or step back and cut him as he pulls it free.
            var crouch = Hold(P().Hip(-0.08f, -0.42f, 6f).Chest(-20f).Head(14f).Feet(0.36f, -0.40f), -0.20f, 0.72f, 200f);
            var above = Hold(P().Hip(0f, -0.04f, 10f).Chest(20f).Head(-10f).LegN(66f, -96f).LegF(14f, -70f), -0.08f, 1.78f, 150f);
            var falling = Hold(P().Hip(0.12f, -0.46f, -10f).Chest(-40f).Head(20f).Feet(0.46f, -0.34f), 0.40f, 0.26f, -2f);
            var buried = Hold(P().Hip(0.12f, -0.47f, -10f).Chest(-42f).Head(20f).Feet(0.46f, -0.34f), 0.38f, 0.25f, -3f);
            FallingGateMove = new MoveDef(FallingGateId, "Falling Gate", 96)
                .Key(10, crouch, Ease.OutQuad).Key(20, crouch)
                .Key(28, above, Ease.OutQuad).Key(42, above)
                .Key(46, falling, Ease.InCubic).Key(48, falling)
                .Key(50, buried, Ease.InCubic).Key(68, buried)
                .Key(96, Armed(), Ease.InOutQuad)
                .Vault(20, 46, -1.55f, 1.5f, 0f, 0.6f)
                .Armour(10, 46)
                .Hit(46, 50, new[] { HitPoint.Blade }, Dmg(14), HitLevel.Overhead, new Vector2(2.6f, 3.6f), stun: 30, hitstop: 12, shake: 0.55f, knockdown: true, heavy: true, radius: 0.12f, postureMul: 1f)
                .Vector(StrikeVector.HighOverhead).Segment(0.05f, 1f)
                .Cue(6, ScarChargeCue).Cue(47, HeavyPalmWaveCue)
                .Fx(16, 16, FxKind.Glint).Fx(20, 20, FxKind.Dust).Fx(44, 51, FxKind.TrailBlade).Fx(48, 48, FxKind.Dust).Fx(48, 48, FxKind.Shockwave)
                .Impulse(47, new Vector2(1.8f, -3.4f)).Sword();

            // Two whole turns: through the middle, and then at the shins with everything behind it.
            var coiled = Hold(P().Hip(-0.06f, -0.20f, 6f).Chest(4f).Head(-2f).Feet(0.36f, -0.36f), -0.26f, 1.02f, 180f);
            var level = Hold(P().Hip(0.10f, -0.18f, -8f).Chest(-18f).Head(12f).Feet(0.42f, -0.34f), 0.36f, 0.66f, 9f);
            var lowered = Hold(P().Hip(0.10f, -0.36f, -10f).Chest(-30f).Head(18f).Feet(0.46f, -0.34f), 0.42f, 0.56f, -8f);
            TempestMove = new MoveDef(TempestId, "Iron Tempest", 88)
                .Key(10, coiled, Ease.OutQuad).Key(21, coiled)
                .Key(24, level, Ease.OutExpo).Key(28, level)
                .Key(38, coiled, Ease.InOutQuad).Key(41, coiled)
                .Key(44, lowered, Ease.OutExpo).Key(58, lowered)
                .Key(88, Armed(), Ease.InOutQuad)
                .Travel(18, 24, 0.30f).Travel(36, 44, 0.45f)
                .Armour(12, 44)
                .Hit(24, 28, new[] { HitPoint.Blade }, Dmg(7), HitLevel.Mid, new Vector2(1.0f, 0f), stun: 26, hitstop: 8, shake: 0.3f, heavy: true, radius: 0.12f, postureMul: 0.6f)
                .Vector(StrikeVector.Mid).Segment(0.05f, 1f)
                .Hit(44, 48, new[] { HitPoint.Blade }, Dmg(10), HitLevel.Low, new Vector2(3.6f, 2.6f), stun: 28, hitstop: 11, shake: 0.45f, knockdown: true, heavy: true, radius: 0.12f, postureMul: 0.8f)
                .Vector(StrikeVector.Low).Segment(0.05f, 1f)
                .Cue(6, ScarChargeCue).Cue(25, GedanKickCue).Cue(45, HeavyPalmWaveCue)
                .Fx(22, 29, FxKind.TrailBlade).Fx(42, 49, FxKind.TrailBlade).Fx(24, 24, FxKind.Dust).Fx(44, 44, FxKind.Dust)
                .Impulse(25, new Vector2(2.2f, 0.4f)).Impulse(45, new Vector2(3.0f, -0.6f)).Sword();
        }

        static Pose P() => new Pose();
        static Pose Guard() => FistGuard(Stance());

        static void BuildMartialKit()
        {
            if (GedanComboMove != null) return;
            BuildStormKit();

            // Shiko Stomp's floor fissure: the line is marked during the leg lift and strikes with the stomp (frames 24..28)
            ShikoSparkLine = new HazardDef
            {
                id = ShikoSparkId,
                telegraphFrames = 13, withMove = true, endsWithMove = true,
                strikeFrames = 4,
                size = new Vector2(1.55f, 0.5f),
                hit = new HitWindow { dmg = Dmg(4), level = HitLevel.Mid, kb = new Vector2(1.6f, 2.4f), stun = 18, hitstop = 6, shake = 0.2f, postureMul = 0.5f },
                telegraphCue = ShikoLineMarkCue,
                strikeCue = ShikoLineStrikeCue,
            };

            // Sink behind the lead shoulder, then drive up under the ribs with the rear gauntlet.
            GateLiftMove = new MoveDef(GateLiftId, "Gate Lift", 58)
                .Key(10, Guard().Hip(-0.08f, -0.38f, 8f).Chest(-22f).HandF(-0.08f, 0.54f).HandN(0.42f, 1.2f), Ease.OutQuad)
                .Key(18, Guard().Hip(-0.1f, -0.4f, 8f).Chest(-24f).HandF(-0.12f, 0.5f).HandN(0.44f, 1.18f))
                .Key(21, Guard().Hip(0.14f, -0.18f, -12f).Chest(-18f).Feet(0.48f, -0.34f).HandF(0.62f, 0.89f), Ease.OutExpo).Key(24, Guard().Hip(0.14f, -0.18f, -12f).Chest(-18f).Feet(0.48f, -0.34f).HandF(0.62f, 0.89f))
                .Key(28, Guard().Hip(0.1f, -0.06f, -6f).Chest(4f).HandF(0.36f, 1.68f), Ease.InCubic)
                .Key(58, Guard(), Ease.InOutQuad)
                .Move(16, 24, 4.2f)
                .Hit(21, 27, FarFist, Dmg(9), HitLevel.Mid, new Vector2(2.2f, 4.8f),
                    stun: 24, hitstop: 8, launch: true, heavy: true, radius: 0.18f, postureMul: 0.65f)
                .Cue(6, ScarChargeCue).Cue(23, SeikenCue)
                .Fx(21, 27, FxKind.TrailFist).Fx(21, 21, FxKind.Dust).Impulse(23, new Vector2(1.8f, 2.4f));

            // Show the raised shin before the armoured step. The leg stays out after the low sweep.
            IronReapMove = new MoveDef(IronReapId, "Iron Reap", 64)
                .Key(10, Guard().Hip(-0.08f, -0.16f, 8f).LegN(84f, -112f, 8f).FootF(-0.22f, 0.14f), Ease.OutQuad)
                .Key(22, Guard().Hip(-0.1f, -0.24f, 12f).Chest(14f).LegN(76f, -110f, 8f).FootF(-0.24f, 0.14f))
                .Key(27, Guard().Hip(0.22f, -0.16f, 14f).Chest(16f).LegN(66f, -2f, 22f).FootF(-0.12f, 0.14f), Ease.OutExpo)
                .Key(38, Guard().Hip(0.2f, -0.18f, 10f).LegN(62f, -4f, 18f).FootF(-0.12f, 0.14f))
                .Key(64, Guard(), Ease.InOutQuad)
                .Move(19, 27, 3.2f).Armour(16, 24)
                .Hit(26, 31, LowShin, Dmg(10), HitLevel.Low, new Vector2(3.4f, 1.2f),
                    stun: 24, hitstop: 9, knockdown: true, heavy: true, radius: 0.17f, postureMul: 0.65f)
                .Cue(6, ShikoChargeCue).Cue(16, ScarChargeCue).Cue(27, GedanKickCue)
                .Fx(25, 32, FxKind.TrailFootN).Impulse(27, new Vector2(2.2f, -1.2f));

            // A low shin check, then a conspicuous two-handed lift before the overhead.
            var raised = P().Hip(-0.05f, -0.12f, 8f).Chest(16f).Feet(0.36f, -0.32f).HandN(0.16f, 1.95f).HandF(0.05f, 1.91f);
            var falling = P().Hip(0.08f, -0.22f, -8f).Chest(-14f).Feet(0.42f, -0.32f).HandN(0.44f, 1.25f).HandF(0.38f, 1.24f);
            var hammer = P().Hip(0.14f, -0.38f, -12f).Chest(-34f).Feet(0.46f, -0.32f).HandN(0.56f, 0.58f).HandF(0.50f, 0.58f);
            HammerDropMove = new MoveDef(HammerDropId, "Heel Check · Hammer Drop", 68)
                .Key(8, Guard().LegN(76f, -96f, 12f))
                .Key(16, Guard().Hip(0.22f, -0.16f, 12f).LegN(66f, -4f, 20f), Ease.OutExpo).Key(19, Guard().Hip(0.22f, -0.16f, 12f).LegN(66f, -4f, 20f))
                .Key(31, raised, Ease.OutQuad).Key(38, raised)
                .Key(42, falling, Ease.InCubic).Key(45, hammer, Ease.InCubic).Key(54, hammer).Key(68, Guard(), Ease.InOutQuad)
                .Move(12, 17, 2.2f).Move(39, 45, 3.0f).Armour(28, 46)
                .Hit(15, 19, LowShin, Dmg(4), HitLevel.Low, new Vector2(0.8f, 0f), radius: 0.17f)
                .Hit(42, 46, BothFists, Dmg(9), HitLevel.Overhead, new Vector2(3.0f, 1.5f), stun: 24, hitstop: 8, heavy: true, radius: 0.19f)
                .Cue(5, ShikoChargeCue).Cue(16, GedanKickCue).Cue(31, ScarChargeCue).Cue(44, HeavyPalmWaveCue)
                .Fx(14, 20, FxKind.TrailFootN).Fx(41, 47, FxKind.TrailFist).Impulse(44, new Vector2(2f, -2.5f));

            // Two planted steps mark consecutive strips of floor, leaving the inside open after the first rupture.
            var kneeUp = Guard().Hip(-0.06f, -0.1f, 12f).LegN(120f, -75f, 10f).FootF(-0.22f, 0.14f);
            var planted = Guard().Hip(0.08f, -0.34f, -6f).Chest(-18f).Feet(0.5f, -0.32f);
            FaultStepsMove = new MoveDef(FaultStepsId, "Fault Steps", 78)
                .Key(9, kneeUp).Key(22, planted, Ease.InCubic)
                .Key(35, kneeUp, Ease.OutQuad).Key(49, planted, Ease.InCubic)
                .Key(78, Guard(), Ease.InOutQuad)
                .Hazard(9, ShikoSparkLine, 1.55f).HazardAlso(36, ShikoSparkLine, 3.12f)
                .Cue(5, ShikoChargeCue).Cue(22, ShikoStompCue).Cue(32, ShikoChargeCue).Cue(49, ShikoStompCue)
                .Fx(22, 22, FxKind.Dust).Fx(49, 49, FxKind.Dust)
                .Impulse(22, new Vector2(0.6f, -2f)).Impulse(49, new Vector2(1f, -2.6f));

            // Kyokushin + Sumō Inside-Outside Blaster: Seiken body punch -> Harite guard slap -> Gedan Mawashi Geri low shin kick
            GedanComboMove = new MoveDef(GedanComboId, "Seiken · Gedan Mawashi", 72)
                .Key(8, P().Hip(-0.04f, -0.22f, 6f).Chest(10f).Head(-4f).Feet(0.36f, -0.32f).HandN(0.18f, 1.05f, 30f).HandF(0.32f, 1.18f, 40f), Ease.OutQuad)
                .Key(16, P().Hip(0.12f, -0.22f, -12f).Chest(-20f).Head(10f).Feet(0.46f, -0.3f).HandF(0.66f, 0.93f, 0f).HandN(0.2f, 1.18f, 30f), Ease.OutExpo)
                .Key(23, P().Hip(0.08f, -0.2f, -6f).Chest(-10f).Head(6f).Feet(0.42f, -0.3f).HandN(0.14f, 1.32f, 60f).HandF(0.38f, 1.1f, 20f), Ease.InOutQuad)
                .Key(29, P().Hip(0.14f, -0.18f, -14f).Chest(-22f).Head(12f).Feet(0.46f, -0.3f).HandN(0.81f, 1.00f, 85f).HandF(0.22f, 1.08f, 30f), Ease.OutExpo)
                .Key(37, P().Hip(0.04f, -0.18f, 8f).Chest(8f).Head(-4f).LegN(78f, -95f, 10f).FootF(-0.18f, 0.14f).HandN(0.34f, 1.2f, 40f).HandF(0.24f, 1.14f, 40f), Ease.InOutQuad)
                .Key(43, P().Hip(0.24f, -0.16f, 14f).Chest(14f).Head(-6f).LegN(66f, -4f, 24f).FootF(-0.16f, 0.14f).HandN(0.26f, 1.18f, 35f).HandF(0.2f, 1.12f, 35f), Ease.OutExpo)
                .Key(49, P().Hip(0.22f, -0.18f, 12f).Chest(12f).Head(-4f).LegN(64f, -6f, 20f).FootF(-0.16f, 0.14f).HandN(0.28f, 1.18f, 35f).HandF(0.2f, 1.12f, 35f))
                .Key(72, Guard(), Ease.InOutQuad)
                .Move(12, 18, 2.4f).Move(25, 30, 1.5f).Move(39, 44, 1.8f)
                .Hit(16, 20, FarFist, Dmg(5), HitLevel.Mid, new Vector2(1.1f, 0f), stun: 18, hitstop: 5, shake: 0.14f, radius: 0.16f, postureMul: 0.45f)
                .Hit(28, 32, Fist, Dmg(6), HitLevel.Mid, new Vector2(1.4f, 0.2f), stun: 20, hitstop: 6, shake: 0.18f, radius: 0.16f, postureMul: 0.45f)
                .Hit(42, 46, LowShin, Dmg(8), HitLevel.Low, new Vector2(3.0f, 0.8f), stun: 24, hitstop: 8, shake: 0.28f, heavy: true, radius: 0.15f, postureMul: 0.5f)
                .Cue(17, SeikenCue).Cue(29, PalmWaveCue).Cue(43, GedanKickCue)
                .Fx(15, 20, FxKind.TrailFist).Fx(27, 32, FxKind.TrailFist).Fx(41, 47, FxKind.TrailFootN)
                .Impulse(43, new Vector2(2.4f, -0.8f));

            // Sumō Shiko Raijin Stomp: high ceremonial leg lift, then a stomp that fires the floor spark line on landing
            ShikoStompMove = new MoveDef(ShikoStompId, "Shiko Raijin Stomp", 68)
                .Key(10, P().Hip(-0.04f, -0.14f, 14f).Chest(16f).Head(-8f).LegN(128f, -72f, 15f).FootF(-0.2f, 0.14f).HandN(0.32f, 1.34f, 50f).HandF(-0.08f, 1.28f, 40f), Ease.OutQuad)
                .Key(21, P().Hip(-0.05f, -0.12f, 18f).Chest(20f).Head(-10f).LegN(140f, -64f, 18f).FootF(-0.2f, 0.14f).HandN(0.34f, 1.4f, 55f).HandF(-0.1f, 1.32f, 45f))
                .Key(24, P().Hip(0.08f, -0.38f, -6f).Chest(-24f).Head(14f).Feet(0.34f, -0.36f).HandN(0.46f, 0.86f, -30f).HandF(0.36f, 0.84f, -30f), Ease.InCubic)
                .Key(38, P().Hip(0.08f, -0.38f, -6f).Chest(-22f).Head(12f).Feet(0.34f, -0.36f).HandN(0.44f, 0.88f, -30f).HandF(0.34f, 0.86f, -30f))
                .Key(68, Guard(), Ease.InOutQuad)
                .Move(21, 25, 1.5f).Armour(10, 24)
                .Hit(24, 28, LowShin, Dmg(8), HitLevel.Mid, new Vector2(2.8f, 1.8f), stun: 22, hitstop: 9, shake: 0.35f, heavy: true, radius: 0.2f, postureMul: 0.6f)
                .Hazard(11, ShikoSparkLine, 1.55f)
                .Cue(6, ShikoChargeCue).Cue(13, ShikoChargeCue, sound: false).Cue(19, ShikoChargeCue, sound: false).Cue(25, ShikoStompCue)
                .Fx(23, 28, FxKind.TrailFootN).Fx(25, 25, FxKind.Dust)
                .Impulse(25, new Vector2(2.0f, -3.2f));

            // Broken Static Palm: Garan's vanguard inheritance of Raikon's Static Palm
            // He sinks behind a folded arm and goes through him elbow first. The far hand stays by his belt.
            ShoulderMove = PushAway.Blow(new MoveDef(ShoulderId, "Shoulder Check", 48)
                .Key(6, P().Hip(-0.06f, -0.20f, 6f).Chest(10f).Head(-5f).Feet(0.36f, -0.34f).HandN(0.10f, 1.10f, 40f).HandF(0.12f, 1.00f, 20f), Ease.OutQuad)
                .Key(18, P().Hip(-0.08f, -0.24f, 8f).Chest(12f).Head(-6f).Feet(0.36f, -0.36f).HandN(0.06f, 1.08f, 40f).HandF(0.10f, 0.98f, 20f))
                .Key(20, P().Hip(0.22f, -0.28f, -16f).Chest(-32f).Head(18f).Feet(0.52f, -0.34f).HandN(0.42f, 0.92f, 60f).HandF(0.04f, 0.78f, 10f), Ease.OutExpo)
                .Key(24, P().Hip(0.23f, -0.29f, -16f).Chest(-33f).Head(18f).Feet(0.52f, -0.34f).HandN(0.44f, 0.88f, 60f).HandF(0.02f, 0.76f, 10f))
                .Key(48, Guard(), Ease.InOutQuad)
                .Travel(13, 21, 0.50f).Travel(32, 44, -0.28f)
                .Cue(4, ScarChargeCue).Fx(20, 20, FxKind.Dust)
                .Impulse(20, new Vector2(3f, 0.6f)), 20, 23, new[] { HitPoint.Fist }, 6, radius: .2f);

            BrokenPalmMove = new MoveDef(BrokenPalmId, "Broken Static Palm", 66)
                .Key(8, P().Hip(-0.08f, -0.22f, 8f).Chest(14f).Head(-6f).Feet(0.34f, -0.34f).HandN(-0.14f, 1.12f, 10f).HandF(0.28f, 1.18f, 50f), Ease.OutQuad)
                .Key(24, P().Hip(-0.1f, -0.24f, 10f).Chest(16f).Head(-8f).Feet(0.34f, -0.36f).HandN(-0.18f, 1.1f, 10f).HandF(0.26f, 1.18f, 50f))
                .Key(28, P().Hip(0.18f, -0.2f, -14f).Chest(-28f).Head(14f).Feet(0.5f, -0.32f).HandN(0.75f, 1.03f, -80f).HandF(0.18f, 1.08f, 30f), Ease.OutExpo)
                .Key(38, P().Hip(0.18f, -0.2f, -14f).Chest(-26f).Head(14f).Feet(0.5f, -0.32f).HandN(0.75f, 1.03f, -80f).HandF(0.18f, 1.08f, 30f))
                .Key(66, Guard(), Ease.InOutQuad)
                .Armour(18, 26)
                .Move(23, 28, 4.0f)
                .Hit(26, 30, Fist, Dmg(10), HitLevel.Mid, new Vector2(4.8f, 1.6f), stun: 26, hitstop: 10, shake: 0.42f, knockdown: true, heavy: true, radius: 0.18f,
                    postureMul: 0.85f)
                .Cue(4, ScarChargeCue).Cue(10, ScarChargeCue, sound: false).Cue(16, ScarChargeCue, sound: false).Cue(22, ScarChargeCue, sound: false).Cue(26, HeavyPalmWaveCue)
                .Fx(25, 31, FxKind.TrailFist).Fx(26, 26, FxKind.Dust)
                .Impulse(26, new Vector2(3.2f, 0.8f));
        }

        // ---------------------------------------------------------------------------------------------- Storm Fist
        static MoveDef StormFist(JsBossAbility js, float scale)
        {
            int land = Frames(js.Windup * Windup);
            int slam = land - 1;
            int total = land + Frames(StormBreakRecovery);
            var overhead = P().Hip(-0.05f, -0.12f, 8f).Chest(18f).Head(-12f).Feet(0.34f, -0.32f).HandN(0.08f, 2.05f, 80f).HandF(-0.04f, 2.0f, 80f);
            var down = P().Hip(0.12f, -0.42f, -10f).Chest(-48f).Head(24f).Feet(0.46f, -0.32f).HandN(0.60f, 0.57f, -70f).HandF(0.52f, 0.56f, -70f);
            double jsSlam = StormBreakDmg * js.Dmg;
            var shock = JsTables.Projectile("shock");
            double runPx = shock.Speed * shock.Life * js.ShockLife;
            var hazard = new HazardDef
            {
                id = ShockId,
                telegraphFrames = slam - 1, withMove = true, endsWithMove = true,
                strikeFrames = Frames(shock.Life * js.ShockLife),
                size = new Vector2(Metres(runPx + 2 * shock.R), Metres(2 * shock.R)),
                hit = new HitWindow
                {
                    dmg = Dmg(shock.Dmg * js.Shock), level = shock.Unb ? HitLevel.Unblockable : HitLevel.Mid,
                    kb = new Vector2(2.2f, 3.6f), stun = 24, hitstop = 8, shake = 0.3f, knockdown = shock.Kd, heavy = true,
                },
                strikeCue = ShockCue,
            };
            var m = new MoveDef("garan.stormFist", "Storm Fist", total)
                .Key(8, overhead, Ease.OutQuad)
                .Key(land - 4, P().Hip(-0.06f, -0.1f, 10f).Chest(22f).Head(-14f).Feet(0.34f, -0.32f).HandN(0.04f, 2.1f, 80f).HandF(-0.08f, 2.05f, 80f))
                .Key(slam, down, Ease.InCubic)
                .Key(land + 16, P().Hip(0.12f, -0.42f, -10f).Chest(-46f).Head(22f).Feet(0.46f, -0.32f).HandN(0.40f, 0.55f, -70f).HandF(0.34f, 0.54f, -70f))
                .Key(total, Guard(), Ease.InOutQuad)
                .Hit(slam, slam + 4, BothFists, Dmg(jsSlam), HitLevel.Overhead, new Vector2(3.3f, 4.0f), stun: 30, hitstop: 12, shake: 0.55f,
                    knockdown: true, heavy: true, radius: 0.22f, postureMul: PostureMul(StormBreakGb, jsSlam))
                .Armour(0, land)
                .Hazard(1, hazard, Metres(ShockStartPx * scale + runPx / 2))
                .Fx(2, land - 3, FxKind.ChargeDark).Fx(land - 8, land - 8, FxKind.Glint)
                .Fx(land, land, FxKind.Dust).Fx(land, land, FxKind.Shockwave).Fx(slam - 2, land + 1, FxKind.TrailFist)
                .Impulse(land, new Vector2(2.8f, -2.6f));
            for (int f = 6; f < land - 4; f += 6) m.Cue(f, ScarChargeCue, sound: f == 6);
            return m;
        }

        // ---------------------------------------------------------------------------------------------- Tsuppari
        static MoveDef Tsuppari()
        {
            int tell = Frames(TsuppariTell * Windup);
            int end = Frames(TsuppariTell * Windup + Palms * PalmGap);
            int total = Frames(TsuppariTell * Windup + Palms * PalmGap + TsuppariRecovery);
            var crouch = P().Hip(0f, -0.44f, 2f).Chest(-30f).Head(22f).Feet(0.52f, -0.34f).HandN(0.44f, 0.46f, -80f).HandF(0.36f, 0.44f, -80f);
            var m = new MoveDef("garan.tsuppari", "Tsuppari", total)
                .Key(tell - 6, crouch, Ease.OutQuad)
                .Key(tell - 1, P().Hip(0f, -0.46f, 2f).Chest(-32f).Head(24f).Feet(0.52f, -0.34f).HandN(0.46f, 0.44f, -80f).HandF(0.38f, 0.42f, -80f))
                .Cue(6, ScarChargeCue);
            double jsSmall = PalmDmg, jsLast = LastPalmDmg;
            for (int i = 0; i < Palms; i++)
            {
                int at = Frames(TsuppariTell * Windup + i * PalmGap);
                bool near = i % 2 == 0, last = i == Palms - 1;
                var thrust = P().Hip(0.12f, -0.2f, -10f).Chest(-22f).Head(10f).Feet(0.44f, -0.3f);
                thrust = near ? thrust.HandN(0.82f, 0.96f, 0f).HandF(0.2f, 1.12f, 30f) : thrust.HandF(0.69f, 0.88f, 0f).HandN(0.24f, 1.2f, 30f);
                var chamber = P().Hip(0.06f, -0.22f, -6f).Chest(-16f).Head(8f).Feet(0.4f, -0.3f).HandN(0.4f, 1.24f, 60f).HandF(0.34f, 1.18f, 60f);
                m.Key(at + 2, thrust, Ease.OutExpo).Key(at + 7, chamber, Ease.InOutQuad);
                double js = last ? jsLast : jsSmall;
                m.Hit(at, at + 3, near ? Fist : FarFist, Dmg(js), HitLevel.Mid, last ? new Vector2(4.2f, 0.8f) : new Vector2(1.6f, 0f),
                    stun: last ? 26 : 16, hitstop: last ? 9 : 5, shake: last ? 0.3f : 0.12f, heavy: last, radius: 0.16f, postureMul: PostureMul(PalmGb, js));
                m.Fx(at, at + 3, FxKind.TrailFist).Cue(at + 1, last ? HeavyPalmWaveCue : PalmWaveCue);
            }
            return m.Key(total, Guard(), Ease.InOutQuad)
                .Move(tell, end, Metres(PalmWalkPx))
                .Armour(0, end)
                .Fx(tell, tell, FxKind.Dust);
        }

        // ---------------------------------------------------------------------------------------------- Charge
        static MoveDef Charge()
        {
            int tell = Frames(ChargeTell), total = Frames(ChargeDur);
            var set = P().Hip(-0.08f, -0.24f, 10f).Chest(14f).Head(-8f).Feet(0.3f, -0.4f).HandN(0.14f, 1.0f, 20f).HandF(-0.02f, 0.96f, 20f);
            var runA = P().Hip(0.12f, -0.22f, -18f).Chest(-34f).Head(26f).FootN(0.5f, 0.18f).FootF(-0.42f, 0.2f).HandN(0.56f, 1.10f, 0f).HandF(0.48f, 1.04f, 0f);
            var runB = P().Hip(0.12f, -0.18f, -18f).Chest(-34f).Head(26f).FootN(-0.36f, 0.2f).FootF(0.46f, 0.18f).HandN(0.56f, 1.12f, 0f).HandF(0.48f, 1.06f, 0f);
            var m = new MoveDef("garan.charge", "Charge", total)
                .Key(10, set, Ease.OutQuad)
                .Key(tell - 6, P().Hip(-0.1f, -0.26f, 12f).Chest(18f).Head(-10f).Feet(0.3f, -0.42f).HandN(0.1f, 0.98f, 20f).HandF(-0.04f, 0.94f, 20f));
            for (int f = tell, k = 0; f < total; f += 8, k++) m.Key(f, k % 2 == 0 ? runA : runB, Ease.InOutQuad);
            m.Travel(tell - 8, tell - 1, .2f)         // he tips forward into the run
                .Move(tell, total, Metres(ChargeRunPx))
                .Hit(tell, total, Body, Dmg(ChargeDmg), HitLevel.Mid, new Vector2(5.0f, 3.0f), stun: 34, hitstop: 14, shake: 0.6f,
                    knockdown: true, heavy: true, radius: 0.2f, postureMul: PostureMul(ChargeGb, ChargeDmg))
                .Armour(0, total)
                .Cue(12, ScarChargeCue).Cue(24, ScarChargeCue, sound: false).Cue(tell, ChargeRushCue)
                .Fx(tell, total, FxKind.AfterImage).Fx(tell, tell, FxKind.Dust);
            m.onContact = new MoveDef("garan.chargeStop", "Charge", Frames(ChargeStop))
                .Key(10, P().Hip(-0.04f, -0.24f, 8f).Chest(10f).Head(-4f).Feet(0.46f, -0.3f).HandN(0.5f, 1.1f, 10f).HandF(0.4f, 1.02f, 10f), Ease.OutQuad)
                .Key(Frames(ChargeStop), Guard(), Ease.InOutQuad)
                .Move(0, 8, 2.4f)
                .Fx(0, 0, FxKind.Dust);
            m.wallStagger = Frames(ChargeWallStun);
            return m;
        }

        // ---------------------------------------------------------------------------------------------- Clinch
        static MoveDef Clinch(float reach, float scale)
        {
            var grab = JsTables.Move("grab");
            // Ten frames to read the open arms before the original four-frame step and five-frame grab window.
            const int warning = 10;
            int from = warning + Frames(grab.T[0]);
            int to = from + Frames(grab.T[1]) - 1;
            int release = to + Frames(ThrowCarry);
            int recovery = Frames(grab.T[2]);
            var wide = P().Hip(0.08f, -0.2f, -8f).Chest(-22f).Head(12f).Feet(0.4f, -0.28f).HandN(0.78f, 1.38f, 10f).HandF(0.72f, 1.16f, 10f);
            var clamp = P().Hip(0.12f, -0.22f, -10f).Chest(-26f).Head(14f).Feet(0.42f, -0.28f).HandN(0.52f, 1.26f, -20f).HandF(0.48f, 1.14f, -20f);
            var whiff = new MoveDef("garan.clinchWhiff", "Clinch", to + recovery)
                .Key(from, wide, Ease.OutExpo).Key(to, clamp, Ease.InQuad)
                .Key(to + recovery, Guard(), Ease.InOutQuad)
                .Armour(0, to);
            var m = new MoveDef("garan.clinch", "Clinch", release + recovery)
                .Key(from, wide, Ease.OutExpo).Key(to, clamp, Ease.InQuad)
                .Key(to + 10, P().Hip(0f, -0.32f, -2f).Chest(-6f).Head(-4f).Feet(0.32f, -0.3f).HandN(0.28f, 1.72f).HandF(0.2f, 1.68f), Ease.InOutQuad)
                .Key(to + 20, P().Hip(-0.04f, -0.18f, 10f).Chest(18f).Head(-12f).Feet(0.3f, -0.3f).HandN(-0.08f, 1.96f).HandF(-0.18f, 1.9f), Ease.InOutQuad)
                .Key(release, P().Hip(-0.06f, -0.36f, -12f).Chest(-44f).Head(20f).Feet(0.26f, -0.3f).HandN(-0.52f, 0.7f).HandF(-0.46f, 0.6f), Ease.InQuad)
                .Key(release + recovery, Guard(), Ease.InOutQuad)
                .Move(warning + 1, to, 1.6f)
                .Cue(2, ScarChargeCue).Fx(2, 8, FxKind.Glint)
                .Armour(0, release)
                .Cue(release, ClinchSlamCue)
                .Fx(release, release, FxKind.Dust).Fx(release, release, FxKind.Shockwave);
            m.isThrow = true;
            m.grabFrame = from;
            m.grabTo = to;
            m.releaseFrame = release;
            m.whiff = whiff;
            m.grabRange = reach;
            m.throwDmg = Dmg(ThrowDmg);
            m.carryFrom = Metres(ThrowReachPx * scale) * Mathf.Cos(0.2f);
            m.carryTo = Metres(ThrowReachPx * scale) * Mathf.Cos(Mathf.PI * 0.95f);
            m.carryHeight = Metres(ThrowLiftPx * scale);
            m.throwKb = new Vector2(-Metres(ThrowVxPx), Metres(ThrowVyPx));
            return m;
        }

        // ---------------------------------------------------------------------------------------------- cues
        // Sound only (SAN-173): the Storm Fist shock and the Shiko line are hazards and show the plain telegraph and strike.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void RegisterCues()
        {
            EffectCues.RegisterSound(ScarChargeCue, "boss_garan_charge_earth");
            EffectCues.RegisterSound(PalmWaveCue, "boss_garan_palm_wave");
            EffectCues.RegisterSound(HeavyPalmWaveCue, "boss_garan_palm_shock");
            EffectCues.RegisterSound(ShikoChargeCue, "boss_garan_charge_earth");
            EffectCues.RegisterSound(ShikoStompCue, "boss_garan_shiko_stomp");
            EffectCues.RegisterSound(SeikenCue, "boss_garan_seiken");
            EffectCues.RegisterSound(GedanKickCue, "boss_garan_gedan");
            EffectCues.RegisterSound(ChargeRushCue, "boss_garan_charge_rush");
            EffectCues.RegisterSound(ClinchSlamCue, "boss_garan_clinch_slam");
            EffectCues.Register(ShockCue, "boss_garan_palm_shock", Hazard.PlayStrike);
            EffectCues.Register(ShikoLineMarkCue, Hazard.PlayTelegraph);
            EffectCues.Register(ShikoLineStrikeCue, "boss_garan_fissure", Hazard.PlayStrike);
        }
    }
}
