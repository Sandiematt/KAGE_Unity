using Kage.Rules;
using UnityEngine;
using static Kage.BossAbility;

namespace Kage
{
    /// <summary>
    /// Hisame's abilities (SAN-105 + Tessenjutsu war-fan martial arts &amp; Raikon's training, ADR-0008):
    /// <list type="bullet">
    /// <item><b>Lightning Cut</b> (<c>lightningCut</c>), <b>Kocho</b> (<c>hisameKocho</c>), and <b>Smoke Bomb</b> (<c>smokeBomb</c>): her three
    /// SAN-105 slots.</item>
    /// <item><b>Kasumi Fan Dance</b> (<c>hisame.kasumiMai</c>): Tessenjutsu closed-fan wrist snap → Kasumi temple fan slash → a stepping
    /// falling cut of the near fan, body upright (a light courier echo of Raikon's Tempest Wheel).</item>
    /// <item><b>Shigure Fan Gust</b> (<c>hisame.rainGust</c>): a nimble spacing step that snaps both Mist Fans open and launches a fast
    /// rain gust across mid-range.</item>
    /// <item><b>Inazuma Mist Step</b> (<c>hisame.inazumaStep</c>, Phase 2): taught by Raikon — a low crouch and a dash
    /// through Kage that leaves a delayed slash hanging where she passed (a single-dash Blink Flurry).</item>
    /// </list>
    /// Every blow and cast is timed and measured from her drawings (SAN-185, docs/foe-move-sets.md): the far fan comes high, the near one through
    /// his middle or at his legs. Her cues only sound; her delayed slash and projectiles show plain shapes (SAN-173).
    /// </summary>
    public static class HisameAbilities
    {
        public const string LightningCutId = "lightningCut", KochoId = "hisameKocho", SmokeBombId = "smokeBomb";
        public const string KasumiMaiId = "hisame.kasumiMai", RainGustId = "hisame.rainGust", InazumaStepId = "hisame.inazumaStep";
        public const string SmokeProjectileId = "hisame.smokeBomb", RainGustProjectileId = "hisame.rainGust.blade";

        public const string PartingFanId = "hisame.partingFan", RainScissorsId = "hisame.rainScissors";
        static MoveDef PartingFanMove, RainScissorsMove;
        public const string RainLiftId = "hisame.rainLift", ThunderFoldId = "hisame.thunderFold";
        static MoveDef RainLiftMove, ThunderFoldMove;

        public static readonly string[] ExtraIds = { KasumiMaiId, RainGustId, InazumaStepId, PartingFanId, RainScissorsId, RainLiftId, ThunderFoldId, SquallId,
            CloseQuarters.Patter, CloseQuarters.EavesElbow, CloseQuarters.GutterKnee, CloseQuarters.FlashFlood, CloseQuarters.Eddy, CloseQuarters.PassingShower, CloseQuarters.Cloudburst };
        /// <summary>Her shove (<see cref="PushAway"/>): both fans gathered shut, pushed into him and snapped open.</summary>
        public const string SquallId = "hisame.squall";
        static MoveDef SquallMove;

        // ---- effect cues ----
        public const string KochoGlintCue = "VFX_Kage_HisameGlint";
        public const string CrackleCue = "VFX_Kage_LightningCrackle", CutGlintCue = "VFX_Kage_LightningGlint";
        public const string SmokeBombCue = "VFX_Kage_SmokeBomb";
        public const string SmokeBurstCue = "VFX_Anime_Smoke_Burst";
        public const string KochoSmokeCue = "VFX_Kage_KochoSmoke";
        public const string FanSlashCue = "VFX_Kage_HisameFanSlash";
        public const string StormFanSlashCue = "VFX_Kage_HisameStormFanSlash";
        public const string FanWheelCue = "VFX_Kage_HisameFanWheel";
        public const string RainGhostCue = "VFX_Kage_HisameRainGhost";
        public const string RainGustFlightCue = "VFX_Kage_HisameRainGust";
        public const string RainGustHitCue = "VFX_Kage_HisameRainGustHit";
        public const string InazumaMarkCue = "VFX_Kage_HisameInazumaMark";
        public const string InazumaDetonateCue = "VFX_Kage_HisameInazumaDetonate";
        public const string AtemiCue = "VFX_Kage_HisameAtemi";

        public static readonly string[] CueIds =
        {
            KochoGlintCue, CrackleCue, CutGlintCue, SmokeBombCue, SmokeBurstCue, KochoSmokeCue,
            FanSlashCue, StormFanSlashCue, FanWheelCue, RainGhostCue, RainGustFlightCue, RainGustHitCue,
            InazumaMarkCue, InazumaDetonateCue, AtemiCue,
        };

        // ---- constants of the JS ability code ----
        const double SwingDmg = 15, SwingGb = 70, SwingKbPx = 420, SwingUpPx = 240, SwingStun = 0.5;
        const double SwingRecovery = 0.6;
        const double DashTime = 0.16, CutDelay = 0.06, GlintLead = 0.2;
        const double KochoWindup = 0.14, KochoArc = 0.34;
        const double KochoHeightPx = 150, KochoPastPx = 110, KochoRoomPx = 60, KochoMarginPx = 30;
        const double KochoCutStartup = 0.2;
        /// <summary>After the cut she stands open: the JS 0.13 s was too short to catch her in (SAN-185).</summary>
        const int KochoRecovery = 20;
        const double ChasedPx = 280, ChasedSpeedPx = 120;
        // The JS threw it 0.18 s into 0.5 s. Her hand is drawn letting go a little later (SAN-185).
        const int SmokeTotal = 36, SmokeRelease = 14;
        const double SmokeVyPx = 520, SmokeVxMinPx = 380, SmokeVxMaxPx = 560;
        const double JsGuardMax = 100;

        static readonly Vector2 SmokeFrom = new(0.5f, 1.35f);

        static readonly HitPoint[] Fans = { HitPoint.BladeN, HitPoint.Blade, HitPoint.Fist, HitPoint.FistF };
        static readonly HitPoint[] NearFan = HisameMoves.Near;
        static readonly HitPoint[] FarFan = HisameMoves.Far;

        public static MoveDef KasumiMaiMove, RainGustMove, InazumaStepMove;
        public static ProjectileDef RainGustBlade;
        public static HazardDef InazumaDelayedSlash;

        public static float PostureMul(double gb, int unityDmg) =>
            (float)(gb / JsGuardMax * new CharacterDef().postureMax / (unityDmg * Tuning.Get<GuardTuning>().blockPostureFactor));

        public static bool Chased(Fighter self, Fighter kage)
        {
            if (self == null || kage == null || !kage.Grounded) return false;
            float dx = self.Pos.x - kage.Pos.x;
            if (Mathf.Abs(dx) >= Metres(ChasedPx)) return false;
            float vx = kage.LogicVelocity.x;
            bool toward = Mathf.Sign(vx) == Mathf.Sign(dx);
            if (kage.state == FState.Dash) return toward;
            return (kage.state == FState.Walk || kage.state == FState.Run) && toward && Mathf.Abs(vx) > Metres(ChasedSpeedPx);
        }

        /// <summary>Registers Hisame's abilities in the <see cref="AbilityCatalog"/> for build scale <paramref name="scale"/>. Idempotent.</summary>
        public static void Register(float scale)
        {
            RegisterCues();
            AbilityCatalog.Register(Def(LightningCutId, LightningCut(JsTables.BossAbility(LightningCutId)), roleWindupBaked: true));
            var kocho = Def(KochoId, Kocho(scale), roleWindupBaked: true);
            // one evasion at a time (CharacterDef.evadeLimit)
            kocho.when = (self, kage) => Chased(self, kage) && self.input is not AIInputSource { MayEvade: false };
            kocho.weight = 10f;    // he seldom chases her: when he does, this is her answer, also among the many she has in Downpour
            AbilityCatalog.Register(kocho);
            AbilityCatalog.Register(Def(SmokeBombId, SmokeBomb()));

            BuildMartialKit();
            // the ones with wide fans are for a step away: chest to chest she has other things (CloseQuarters)
            Reg(KasumiMaiId, KasumiMaiMove, 5.2f, 0.9f, 2.0f, 0.45f);
            Reg(RainGustId, RainGustMove, 6.0f, 2.0f, 5.8f, 0.45f);
            Reg(InazumaStepId, InazumaStepMove, 7.0f, 1.1f, 2.2f, 0.45f);
            Reg(PartingFanId, PartingFanMove, 5.6f, 0.3f, 1.55f, 0.4f);
            Reg(RainScissorsId, RainScissorsMove, 6.8f, 0.85f, 1.8f, 0.42f);
            Reg(RainLiftId, RainLiftMove, 5.4f, 0.3f, 1.45f, 0.4f);
            Reg(ThunderFoldId, ThunderFoldMove, 7.2f, 0.85f, 1.5f, 0.42f);
            PushAway.Reg(SquallId, SquallMove, 1.3f);
            CloseQuarters.RegisterHisame();
            Patterns();
        }

        /// <summary>
        /// Hisame's strings (sub-boss III, <see cref="SubBossTier.Hisame"/>): hit-and-run. The fan gust is chased by the dash cuts; the Lightning
        /// Cut lands her beside Kage for the fan dance, or vanishes behind a smoke bomb; the fan dance's last cut throws her clear for another gust; a
        /// smoke bomb covers a dash in.
        /// </summary>
        static void Patterns()
        {
            var t = SubBossTier.Hisame;
            t.Chain(RainGustId, InazumaStepId, LightningCutId);
            t.Chain(LightningCutId, CloseQuarters.EavesElbow, KasumiMaiId, SmokeBombId);
            t.Chain(KasumiMaiId, RainGustId, InazumaStepId);
            t.Chain(SmokeBombId, LightningCutId, InazumaStepId);
            t.Chain(InazumaStepId, RainScissorsId, KasumiMaiId, RainGustId);
            t.Chain(RainScissorsId, PartingFanId, KasumiMaiId);
            t.Chain(KochoId, PartingFanId, KasumiMaiId, LightningCutId);
            t.Chain(PartingFanId, RainLiftId, RainGustId, LightningCutId);
            t.Chain(RainLiftId, ThunderFoldId, RainGustId);
            t.Chain(ThunderFoldId, PartingFanId, InazumaStepId);
        }

        static Pose T() => HisameMoves.T();
        static Pose Rest() => HisameMoves.Rest();
        static Pose Lean(float hip, float drop, float chest) => HisameMoves.Lean(hip, drop, chest);

        static void BuildMartialKit()
        {
            if (KasumiMaiMove != null) return;

            RainGustBlade = new ProjectileDef
            {
                id = RainGustProjectileId,
                speed = 7.4f,
                launchVy = -0.7f,      // it leaves the fan at head height and slants down to his chest
                radius = 0.24f,
                lifeFrames = 70,
                maxHits = 1,
                hit = new HitWindow { dmg = Dmg(5), level = HitLevel.Mid, kb = new Vector2(1.9f, 0.5f), stun = 18, hitstop = 5, shake = 0.14f },
                flightCue = RainGustFlightCue,
                hitCue = RainGustHitCue,
                endCue = RainGustHitCue,
                bodyMesh = ProjectileDef.PlainBody(0.24f, HisamePalette.Accent, HisamePalette.Pale),
            };

            InazumaDelayedSlash = new HazardDef
            {
                id = "hisame.inazumaStep.slash",
                telegraphFrames = 22,
                strikeFrames = 4,
                size = new Vector2(1.25f, 1.6f),
                hit = new HitWindow { dmg = Dmg(5), level = HitLevel.Mid, kb = new Vector2(1.4f, 2.6f), stun = 20, hitstop = 6, shake = 0.18f },
                telegraphCue = InazumaMarkCue,
                strikeCue = InazumaDetonateCue,
            };

            // The fans scoop together from a deep crouch. One rising contact, even at point blank.
            var scooped = Lean(0.14f, -0.20f, -16f).HandN(0.67f, 1.31f).BladeN(-4f).HandF(0.60f, 1.16f).Blade(40f);
            var risen = Lean(0.17f, -0.20f, -16f).HandN(0.68f, 1.32f).BladeN(12f).HandF(0.58f, 1.24f).Blade(56f);
            RainLiftMove = new MoveDef(RainLiftId, "Rain Lift", 49)
                .Key(10, Rest().Hip(-0.08f, -0.36f, 6f).Chest(-26f).HandN(0.22f, 0.62f).BladeN(-64f).HandF(0.14f, 0.7f).Blade(-82f))
                .Key(14, Rest().Hip(-0.08f, -0.36f, 6f).Chest(-26f).HandN(0.22f, 0.62f).BladeN(-64f).HandF(0.14f, 0.7f).Blade(-82f))
                .Key(17, scooped, Ease.OutExpo).Key(19, scooped)
                .Key(22, risen, Ease.InCubic).Key(28, risen)
                .Key(49, Rest(), Ease.InOutQuad)
                .Travel(11, 17, 0.38f).Travel(30, 42, -0.3f)
                .Hit(17, 22, Fans, Dmg(8), HitLevel.Mid, new Vector2(1.8f, 2.5f), stun: 23, radius: 0.12f).Vector(StrikeVector.Upward)
                .Cue(6, KochoGlintCue).Cue(18, FanWheelCue)
                .Fx(16, 23, FxKind.TrailBladeN).Fx(16, 23, FxKind.TrailBlade).Impulse(18, new Vector2(0.8f, 2.2f)).Sword();

            // The near fan, folded, checks his chest. That buys a beat to raise the far one for the lightning chop.
            var check = Lean(0.08f, -0.20f, -28f).HandN(0.76f, 1.10f).BladeN(0f).HandF(-0.10f, 1.16f).Blade(140f);
            var chopRaised = Lean(-0.02f, -0.16f, 8f).HandN(0.14f, 1.02f).BladeN(110f).HandF(0.04f, 1.66f).Blade(108f);
            var chop = Lean(0.08f, -0.24f, -12f).HandN(0.12f, 1.12f).BladeN(110f).HandF(0.66f, 0.88f).Blade(-14f);
            var chopped = Lean(0.08f, -0.28f, -16f).HandN(0.12f, 1.08f).BladeN(112f).HandF(0.66f, 0.76f).Blade(-28f);
            ThunderFoldMove = new MoveDef(ThunderFoldId, "Thunder Fold", 65)
                .Key(9, Rest().HandN(0.16f, 1.18f).BladeN(116f).HandF(-0.12f, 1.26f).Blade(140f))
                .Key(13, Rest().HandN(0.12f, 1.18f).BladeN(80f).HandF(-0.12f, 1.26f).Blade(140f))
                .Key(16, check, Ease.OutExpo).Key(20, check)
                .Key(30, chopRaised, Ease.OutQuad).Key(35, chopRaised)
                .Key(38, chop, Ease.InCubic).Key(39, chop)
                .Key(42, chopped, Ease.InCubic).Key(48, chopped)
                .Key(65, Rest(), Ease.InOutQuad)
                .Travel(11, 16, 0.30f).Travel(33, 38, 0.18f).Travel(50, 60, -0.24f)
                .Hit(16, 20, NearFan, Dmg(4), HitLevel.Mid, new Vector2(0.8f, 0f), stun: 16, radius: 0.12f).Vector(StrikeVector.Thrust)
                .Hit(38, 42, FarFan, Dmg(9), HitLevel.Overhead, new Vector2(2.9f, 0.6f), stun: 24, heavy: true, radius: 0.12f).Vector(StrikeVector.HighOverhead)
                .Cue(5, KochoGlintCue).Cue(17, AtemiCue).Cue(24, CrackleCue).Cue(30, CutGlintCue).Cue(40, StormFanSlashCue)
                .Fx(15, 21, FxKind.TrailBladeN).Fx(36, 43, FxKind.TrailBlade).Impulse(40, new Vector2(2f, -2f)).Sword();

            // The near fan clips the lead leg. She hops off behind it, and the far one cuts the air and throws the gust back down the lane.
            var lowFan = Lean(0.06f, -0.30f, -18f).HandN(0.52f, 0.76f).BladeN(-28f).HandF(0.24f, 0.96f).Blade(70f);
            var folded = Rest().Hip(-0.08f, -0.10f, 6f).HandF(0.12f, 1.50f).Blade(120f).HandN(0.16f, 0.92f).BladeN(20f);
            var cast = Lean(0.10f, -0.08f, -10f).HandF(0.70f, 1.18f).Blade(0f).HandN(-0.10f, 0.96f).BladeN(-20f);
            var castOut = Lean(0.12f, -0.16f, -14f).HandF(0.74f, 1.00f).Blade(-6f).HandN(-0.10f, 0.90f).BladeN(-28f);
            SquallMove = PushAway.Blow(new MoveDef(SquallId, "Squall", 46)
                .Key(7, Lean(-0.04f, -0.08f, 8f).HandN(-0.10f, 1.36f).BladeN(88f).HandF(-0.14f, 1.34f).Blade(94f), Ease.OutQuad)
                .Key(18, Lean(-0.05f, -0.09f, 10f).HandN(-0.14f, 1.38f).BladeN(90f).HandF(-0.18f, 1.36f).Blade(96f))
                .Key(20, Lean(0.14f, -0.18f, -20f).HandN(0.80f, 1.00f).BladeN(60f).HandF(0.78f, 0.96f).Blade(-60f), Ease.OutExpo)
                .Key(25, Lean(0.15f, -0.19f, -21f).HandN(0.82f, 0.99f).BladeN(62f).HandF(0.80f, 0.95f).Blade(-62f))
                .Key(46, Rest(), Ease.InOutQuad)
                .Travel(14, 20, .12f).Travel(30, 40, -.12f)
                .Cue(4, KochoGlintCue)
                .Impulse(20, new Vector2(2.2f, 0.8f)), 20, 23, new[] { HitPoint.Fist, HitPoint.FistF }, 4, radius: .17f);

            PartingFanMove = new MoveDef(PartingFanId, "Parting Fan", 62)
                .Key(7, Rest().HandN(0.18f, 0.94f).BladeN(118f)).Key(10, Rest().HandN(0.16f, 0.94f).BladeN(118f))
                .Key(13, lowFan, Ease.OutExpo).Key(17, lowFan)
                .Key(28, folded, Ease.OutQuad).Key(33, folded)
                .Key(36, cast, Ease.OutExpo).Key(37, cast).Key(39, castOut, Ease.InCubic).Key(46, castOut)
                .Key(62, Rest(), Ease.InOutQuad)
                .Travel(9, 13, 0.10f).Travel(20, 35, -1.45f)
                .Hit(13, 17, NearFan, Dmg(4), HitLevel.Low, new Vector2(1.3f, 0f), radius: 0.12f).Vector(StrikeVector.Low)
                .Hit(36, 39, FarFan, Dmg(3), HitLevel.High, new Vector2(1.6f, 0.2f), radius: 0.10f).Vector(StrikeVector.Mid)
                .Throw(37, RainGustBlade, new Vector2(1.30f, 1.40f))
                .Cue(6, KochoGlintCue).Cue(14, FanSlashCue).Cue(37, FanSlashCue)
                .Fx(12, 18, FxKind.TrailBladeN).Fx(35, 40, FxKind.TrailBlade)
                .Impulse(37, new Vector2(-1.6f, 0.7f)).Sword();

            // The far fan falls first. The near one stays tucked at the hip until the delayed low cut.
            var blade1 = Lean(0.11f, -0.20f, -12f).HandF(0.72f, 0.99f).Blade(-18f).HandN(-0.16f, 0.90f).BladeN(150f);
            var blade1Down = Lean(0.18f, -0.24f, -12f).HandF(0.73f, 0.85f).Blade(-30f).HandN(-0.16f, 0.88f).BladeN(154f);
            var blade2 = Lean(0.11f, -0.30f, -44f).HandN(0.83f, 0.67f).BladeN(-26f).HandF(0.20f, 1.16f).Blade(60f);
            var blade2Down = Lean(0.11f, -0.32f, -44f).HandN(0.81f, 0.62f).BladeN(-32f).HandF(0.20f, 1.14f).Blade(64f);
            RainScissorsMove = new MoveDef(RainScissorsId, "Rain Scissors", 62)
                .Key(9, Rest().HandF(0.02f, 1.7f).Blade(104f).HandN(0.02f, 0.86f).BladeN(148f)).Key(14, Rest().HandF(0.0f, 1.7f).Blade(108f).HandN(0.02f, 0.86f).BladeN(148f))
                .Key(17, blade1, Ease.InCubic).Key(18, blade1).Key(20, blade1Down, Ease.InCubic)
                .Key(30, Rest().HandF(0.16f, 1.30f).Blade(90f).HandN(0.0f, 0.78f).BladeN(166f), Ease.InOutQuad).Key(33, Rest().HandF(0.16f, 1.30f).Blade(90f).HandN(0.0f, 0.78f).BladeN(166f))
                .Key(36, blade2, Ease.OutExpo).Key(38, blade2).Key(40, blade2Down, Ease.InCubic).Key(46, blade2Down)
                .Key(62, Rest(), Ease.InOutQuad)
                .Travel(11, 17, 0.28f).Travel(31, 36, 0.24f).Travel(48, 58, -0.2f)
                .Hit(17, 20, FarFan, Dmg(6), HitLevel.Overhead, new Vector2(1.1f, 0f), radius: 0.12f).Vector(StrikeVector.HighOverhead)
                .Hit(36, 40, NearFan, Dmg(7), HitLevel.Low, new Vector2(2.7f, 0.6f), stun: 22, radius: 0.12f).Vector(StrikeVector.Low)
                .Cue(7, KochoGlintCue).Cue(18, StormFanSlashCue).Cue(38, FanSlashCue)
                .Fx(15, 21, FxKind.TrailBlade).Fx(35, 41, FxKind.TrailBladeN).Impulse(38, new Vector2(2.1f, -0.6f)).Sword();

            // Tessenjutsu Kasumi Fan Dance: on one foot and right round, the far fan jabs shut and then opens, both at his head, and the near one
            // falls through his middle as she comes back to the front.
            KasumiMaiMove = new MoveDef(KasumiMaiId, "Kasumi Fan Dance", 70)
                .Key(7, Lean(0.02f, -0.14f, -10f).HandF(0.14f, 1.20f).Blade(80f).HandN(0f, 0.96f).BladeN(150f), Ease.OutQuad)
                .Key(11, Lean(0.02f, -0.16f, -10f).HandF(0.12f, 1.18f).Blade(60f).HandN(-0.10f, 0.92f).BladeN(160f))
                .Key(14, Lean(0.08f, -0.12f, -16f).HandF(0.58f, 1.24f).Blade(2f).HandN(-0.20f, 0.92f).BladeN(176f), Ease.OutExpo)
                .Key(17, Lean(0.08f, -0.12f, -16f).HandF(0.58f, 1.22f).Blade(0f).HandN(-0.26f, 0.94f).BladeN(176f))
                .Key(23, Lean(0.04f, -0.10f, -4f).HandF(0.22f, 1.22f).Blade(76f).HandN(-0.34f, 1.10f).BladeN(166f), Ease.InOutQuad)
                .Key(26, Lean(0.08f, -0.06f, -8f).HandF(0.52f, 1.20f).Blade(6f).HandN(-0.36f, 1.30f).BladeN(150f), Ease.OutExpo)
                .Key(28, Lean(0.08f, -0.06f, -8f).HandF(0.52f, 1.20f).Blade(6f).HandN(-0.36f, 1.34f).BladeN(150f))
                .Key(30, Lean(0.06f, -0.06f, -8f).HandF(0.50f, 1.16f).Blade(-16f).HandN(-0.36f, 1.36f).BladeN(150f), Ease.InCubic)
                .Key(37, Lean(-0.02f, -0.14f, 4f).HandN(-0.08f, 1.34f).BladeN(146f).HandF(-0.22f, 1.28f).Blade(140f), Ease.InOutQuad)
                .Key(40, Lean(0.10f, -0.18f, -16f).HandN(0.62f, 1.00f).BladeN(-4f).HandF(-0.32f, 1.26f).Blade(150f), Ease.OutExpo)
                .Key(42, Lean(0.10f, -0.18f, -16f).HandN(0.62f, 1.00f).BladeN(-4f).HandF(-0.32f, 1.26f).Blade(150f))
                .Key(45, Lean(0.10f, -0.28f, -24f).HandN(0.56f, 0.70f).BladeN(-22f).HandF(-0.10f, 1.24f).Blade(130f), Ease.InCubic)
                .Key(50, Lean(0.10f, -0.28f, -24f).HandN(0.54f, 0.68f).BladeN(-24f).HandF(0.0f, 1.20f).Blade(110f))
                .Key(70, Rest(), Ease.InOutQuad)
                .Travel(7, 14, 0.24f).Travel(18, 26, 0.22f).Travel(32, 40, 0.24f)
                .Hit(14, 17, FarFan, Dmg(4), HitLevel.High, new Vector2(0.9f, 0f), stun: 18, hitstop: 4, shake: 0.1f, radius: 0.09f).Vector(StrikeVector.Thrust)
                .Hit(26, 30, FarFan, Dmg(5), HitLevel.High, new Vector2(1.2f, 0.3f), stun: 20, hitstop: 5, shake: 0.14f, radius: 0.1f).Vector(StrikeVector.Mid)
                .Hit(40, 45, NearFan, Dmg(7), HitLevel.Mid, new Vector2(3.2f, 1.1f), stun: 24, hitstop: 8, shake: 0.24f, heavy: true, radius: 0.12f).Vector(StrikeVector.Mid)
                .Cue(15, AtemiCue).Cue(27, FanSlashCue).Cue(41, FanWheelCue).Cue(44, FanWheelCue, sound: false)
                .Fx(13, 18, FxKind.TrailBlade).Fx(25, 31, FxKind.TrailBlade).Fx(39, 46, FxKind.TrailBladeN)
                .Impulse(39, new Vector2(-3.0f, 1.6f)).Sword();

            // Shigure Fan Gust: a small step back into a dip, and the near fan flung up and open throws the gust
            RainGustMove = new MoveDef(RainGustId, "Shigure Fan Gust", 46)
                .Key(9, Lean(-0.06f, -0.30f, -18f).HandN(0.10f, 0.72f).BladeN(-110f).HandF(0.04f, 0.98f).Blade(120f), Ease.OutQuad)
                .Key(14, Lean(-0.04f, -0.30f, -18f).HandN(0.16f, 0.66f).BladeN(-80f).HandF(-0.16f, 1.0f).Blade(130f))
                .Key(17, Lean(0.08f, -0.12f, -16f).HandN(0.61f, 1.37f).BladeN(10f).HandF(-0.34f, 1.02f).Blade(150f), Ease.OutExpo)
                .Key(21, Lean(0.05f, -0.04f, -8f).HandN(0.24f, 1.72f).BladeN(34f).HandF(-0.40f, 1.06f).Blade(156f), Ease.InCubic)
                .Key(28, Lean(0.05f, -0.04f, -8f).HandN(0.24f, 1.72f).BladeN(38f).HandF(-0.40f, 1.06f).Blade(156f))
                .Key(46, Rest(), Ease.InOutQuad)
                .Travel(2, 10, -0.36f)
                .Throw(17, RainGustBlade, new Vector2(1.30f, 1.50f))
                .Cue(6, KochoGlintCue).Cue(17, FanSlashCue)
                .Fx(15, 21, FxKind.TrailBladeN)
                .Impulse(17, new Vector2(2.4f, 0.8f)).Sword();

            // Inazuma Mist Step (Phase 2): a slide that starts slowly enough to see, opens both fans and goes on through him. The delayed
            // slash hangs where he stood. The hit is short of the fans' full reach at first contact because she is still coming.
            InazumaStepMove = new MoveDef(InazumaStepId, "Inazuma Mist Step", 58)
                .Key(9, T().Hip(-0.06f, -0.4f, 8f).Chest(-26f).Head(18f).Feet(0.48f, -0.34f).HandN(-0.18f, 0.64f).BladeN(-158f).HandF(-0.24f, 0.7f).Blade(-170f), Ease.OutQuad)
                .Key(22, T().Hip(-0.08f, -0.44f, 10f).Chest(-30f).Head(22f).Feet(0.5f, -0.34f).HandN(-0.22f, 0.6f).BladeN(-164f).HandF(-0.28f, 0.66f).Blade(-174f))
                .Key(25, T().Hip(0.05f, -0.40f, -6f).Chest(-14f).Head(8f).Feet(0.50f, -0.32f).HandN(0.44f, 0.80f).BladeN(4f).HandF(0.36f, 1.02f).Blade(48f), Ease.OutExpo)
                .Key(28, T().Hip(0.05f, -0.40f, -6f).Chest(-14f).Head(8f).Feet(0.50f, -0.32f).HandN(0.44f, 0.80f).BladeN(4f).HandF(0.36f, 1.02f).Blade(48f))
                .Key(32, T().Hip(0.05f, -0.42f, -8f).Chest(-16f).Head(10f).Feet(0.52f, -0.32f).HandN(0.40f, 0.66f).BladeN(-16f).HandF(0.38f, 0.96f).Blade(34f), Ease.InCubic)
                .Key(38, T().Hip(0.05f, -0.42f, -8f).Chest(-16f).Head(10f).Feet(0.52f, -0.32f).HandN(0.40f, 0.66f).BladeN(-16f).HandF(0.38f, 0.96f).Blade(34f))
                .Key(58, Rest(), Ease.InOutQuad)
                .Travel(13, 24, 0.9f).Travel(25, 33, 1.15f)
                .NoPush(16, 36)
                .Hit(25, 32, Fans, Dmg(6), HitLevel.Mid, new Vector2(2.2f, 0.8f), stun: 22, hitstop: 7, shake: 0.2f, radius: 0.22f)
                .HazardOnTarget(25, InazumaDelayedSlash)
                .Cue(6, CrackleCue).Cue(12, CrackleCue, sound: false).Cue(16, CutGlintCue)
                .Cue(24, RainGhostCue).Cue(27, RainGhostCue, sound: false).Cue(30, RainGhostCue, sound: false).Cue(28, StormFanSlashCue)
                .Fx(24, 34, FxKind.TrailBlade).Fx(24, 34, FxKind.TrailBladeN).Fx(24, 24, FxKind.Dust)
                .Impulse(24, new Vector2(-5.5f, 1.4f)).Sword();
        }

        // ---------------------------------------------------------------------------------------------- Lightning Cut
        static MoveDef LightningCut(JsBossAbility js)
        {
            int tell = Frames(js.Windup * GaranAbilities.Windup);
            int dash = Frames(DashTime);
            int cut = tell + Frames(CutDelay);
            int total = tell + Frames(SwingRecovery);
            double jsDmg = SwingDmg * js.Dmg;
            var low = T().Hip(-0.06f, -0.44f, 10f).Chest(-30f).Head(22f).Feet(0.52f, -0.34f)
                .HandN(-0.18f, 0.6f).BladeN(-160f).HandF(-0.26f, 0.66f).Blade(-172f);
            var lower = T().Hip(-0.08f, -0.48f, 12f).Chest(-34f).Head(24f).Feet(0.54f, -0.34f)
                .HandN(-0.24f, 0.56f).BladeN(-165f).HandF(-0.32f, 0.62f).Blade(-176f);
            var through = T().Hip(0.11f, -0.40f, -12f).Chest(-24f).Head(15f).Feet(0.56f, -0.3f)
                .HandN(0.66f, 0.69f).BladeN(8f).HandF(0.45f, 0.80f).Blade(6f);      // low enough to jump, both fans
            var past = T().Hip(0.08f, -0.40f, -12f).Chest(-24f).Head(15f).Feet(0.58f, -0.3f)
                .HandN(0.54f, 0.60f).BladeN(0f).HandF(0.46f, 0.76f).Blade(-2f);
            var skid = T().Hip(0.08f, -0.36f, -10f).Chest(-30f).Head(18f).Feet(0.6f, -0.32f)
                .HandN(0.56f, 0.8f).BladeN(-30f).HandF(0.2f, 1.0f).Blade(40f);
            var m = new MoveDef("hisame.lightningCut", "Lightning Cut", total)
                .Key(10, low, Ease.OutQuad)
                .Key(tell - 1, lower)
                .Key(cut - 1, through, Ease.OutExpo).Key(cut, through)
                .Key(cut + 3, past, Ease.InCubic)
                .Key(tell + 14, skid, Ease.OutQuad)
                .Key(total, Rest(), Ease.InOutQuad)
                .Move(tell, tell + dash - 1, Metres(js.Dash))
                .Hit(cut - 1, cut + 3, Fans, Dmg(jsDmg), HitLevel.Mid, new Vector2(Metres(SwingKbPx), Metres(SwingUpPx)), stun: Frames(SwingStun),
                    hitstop: 10, shake: 0.25f, heavy: true, radius: 0.10f, postureMul: PostureMul(SwingGb, Dmg(jsDmg)))
                .Armour(0, tell - 1)
                .NoPush(tell, tell + dash + 2)
                .Fx(tell, tell + dash, FxKind.AfterImage).Fx(tell, tell, FxKind.Dust).Fx(cut - 1, cut + 4, FxKind.TrailBlade)
                .Fx(cut - 1, cut + 4, FxKind.TrailBladeN).Fx(cut, cut, FxKind.SlashLine).Fx(tell + dash, tell + dash, FxKind.Dust)
                .Cue(tell - Frames(GlintLead), CutGlintCue).Cue(cut, StormFanSlashCue)
                .Impulse(tell, new Vector2(-4.8f, 1.2f)).Sword();
            for (int f = 3; f < tell; f += 3) m.Cue(f, CrackleCue, sound: f == 3);
            return m;
        }

        // ---------------------------------------------------------------------------------------------- Kocho
        static MoveDef Kocho(float scale)
        {
            var tw1 = JsTables.Move("tw1");
            int wind = Frames(KochoWindup * GaranAbilities.Windup);
            int land = wind + Frames(KochoArc);
            int cut = land + Frames(System.Math.Max(tw1.T[0], KochoCutStartup));
            int active = Frames(tw1.T[1]);
            int total = cut + active + KochoRecovery;
            var spread = T().Hip(0f, -0.3f, 4f).Chest(-8f).Head(6f).Feet(0.36f, -0.3f)
                .HandN(0.3f, 1.36f).BladeN(120f).HandF(-0.34f, 1.24f).Blade(160f);
            var air = T().Hip(0f, 0f, 0f).Chest(8f).Head(-4f).LegN(100f, -130f).LegF(84f, -120f)
                .HandN(0.4f, 1.56f).BladeN(70f).HandF(-0.4f, 1.5f).Blade(150f);
            var landing = T().Hip(0f, -0.34f, -4f).Chest(-16f).Head(10f).Feet(0.36f, -0.3f)
                .HandN(0.14f, 1.12f).BladeN(100f).HandF(0.12f, 0.96f).Blade(50f);
            var raised = T().Hip(0f, -0.14f, -2f).Chest(4f).Head(2f).Feet(0.28f, -0.26f)
                .HandN(0.16f, 1.32f).BladeN(118f).HandF(0.2f, 1.0f).Blade(40f);
            var strike = T().Hip(0.1f, -0.1f, -10f).Chest(-22f).Head(10f).Feet(0.36f, -0.24f)
                .HandN(0.60f, 1.14f).BladeN(-4f).HandF(-0.10f, 1.02f).Blade(96f);
            return new MoveDef("hisame.kocho", "Kocho", total)
                .Key(wind, spread, Ease.OutQuad)
                .Key(wind + 6, air, Ease.OutQuad)
                .Key(land - 3, air)
                .Key(land, landing, Ease.InQuad)
                .Key(cut - 3, raised, Ease.InOutQuad)
                .Key(cut + 1, strike, Ease.OutExpo)
                .Key(cut + active + 1, strike)
                .Key(total, Rest(), Ease.InOutQuad)
                .Vault(wind, land, Metres(KochoPastPx * scale), Metres(KochoHeightPx * scale), Metres(KochoRoomPx * scale), Metres(KochoMarginPx))
                .Invuln(0, land)
                .NoPush(wind, land + 2)
                .Hit(cut, cut + active - 1, NearFan, Dmg(tw1.Dmg), HitLevel.Mid, new Vector2(0.78f, 0f), stun: 16, hitstop: 4, shake: 0.06f, radius: 0.08f)
                .Fx(wind, land, FxKind.AfterImage).Fx(wind, wind, FxKind.Dust).Fx(cut - 1, cut + active + 1, FxKind.TrailBladeN)
                .Cue(wind, RainGhostCue).Cue(land, KochoSmokeCue).Cue(land, KochoGlintCue).Cue(cut, FanSlashCue)
                .Impulse(wind, new Vector2(-2.2f, 2.5f)).Sword();
        }

        // ---------------------------------------------------------------------------------------------- Smoke Bomb
        public static ProjectileDef SmokeBombProjectile()
        {
            var p = JsTables.Projectile("smoke");
            return new ProjectileDef
            {
                id = SmokeProjectileId,
                hit = new HitWindow { dmg = Dmg(p.Dmg), level = HitLevel.Mid, kb = new Vector2(Metres(p.Kb), 0f), stun = Frames(p.Hs), hitstop = 4, shake = 0.08f },
                speed = Metres(SmokeVxMinPx), speedMax = Metres(SmokeVxMaxPx), launchVy = Metres(SmokeVyPx),
                gravityScale = Metres(p.Grav) / -Physics2D.gravity.y,
                radius = Metres(p.R), lifeFrames = Frames(p.Life), maxHits = 1,
                flightCue = SmokeBombCue, hitCue = SmokeBurstCue, endCue = SmokeBurstCue,
                bodyMesh = ProjectileDef.PlainBody(Metres(p.R), HisamePalette.RainLit, HisamePalette.Pale),
            };
        }

        static MoveDef SmokeBomb()
        {
            var back = T().Hip(-0.04f, -0.12f, 6f).Chest(8f).Head(-2f).Feet(0.3f, -0.28f)
                .HandN(-0.12f, 1.42f).BladeN(150f).HandF(0.3f, 0.92f).Blade(20f);
            var fling = T().Hip(0.08f, -0.12f, -10f).Chest(-18f).Head(8f).Feet(0.36f, -0.26f)
                .HandN(0.62f, 1.3f).BladeN(30f).HandF(0.22f, 0.96f).Blade(30f);
            return new MoveDef("hisame.smokeBomb", "Smoke Bomb", SmokeTotal)
                .Key(SmokeRelease - 6, back, Ease.OutQuad).Key(SmokeRelease - 3, back)
                .Key(SmokeRelease, fling, Ease.OutExpo).Key(SmokeRelease + 8, fling)
                .Key(SmokeTotal, Rest(), Ease.InOutQuad)
                .Throw(SmokeRelease, SmokeBombProjectile(), SmokeFrom);
        }

        // ---------------------------------------------------------------------------------------------- cues
        // Sound only (SAN-173): the delayed slash is a hazard and shows the plain telegraph and strike.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void RegisterCues()
        {
            EffectCues.RegisterSound(KochoGlintCue, "boss_hisame_tell_fan");
            EffectCues.RegisterSound(CrackleCue, "boss_hisame_mist_static");
            EffectCues.RegisterSound(CutGlintCue, "boss_hisame_tell_fan");
            EffectCues.RegisterSound(SmokeBombCue, "boss_hisame_smoke_lob");
            EffectCues.RegisterSound(SmokeBurstCue, "boss_hisame_mist");
            EffectCues.RegisterSound(KochoSmokeCue, "boss_hisame_mist");
            EffectCues.RegisterSound(FanSlashCue, "boss_hisame_fan_cut");
            EffectCues.RegisterSound(StormFanSlashCue, "boss_hisame_storm_fan");
            EffectCues.RegisterSound(FanWheelCue, "boss_hisame_fan_wheel");
            EffectCues.RegisterSound(RainGhostCue, "boss_hisame_blink_mist");
            EffectCues.RegisterSound(RainGustFlightCue, "boss_hisame_rain_gust");
            EffectCues.RegisterSound(RainGustHitCue, "boss_hisame_rain_cut");
            EffectCues.RegisterSound(AtemiCue, "boss_hisame_atemi");
            EffectCues.Register(InazumaMarkCue, "boss_hisame_tell_fan", Hazard.PlayTelegraph);
            EffectCues.Register(InazumaDetonateCue, "boss_hisame_rain_cleave", Hazard.PlayStrike);
        }
    }
}
