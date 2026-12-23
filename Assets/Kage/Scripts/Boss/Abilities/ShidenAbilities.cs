using Kage.Rules;
using UnityEngine;
using static Kage.BossAbility;
using static Kage.PoseLib;

namespace Kage
{
    /// <summary>
    /// Shiden's abilities (SAN-106 + Hōzōin-ryū sōjutsu martial arts &amp; Raikon's lieutenant lightning, ADR-0008):
    /// <list type="bullet">
    /// <item><b>Vanguard Break</b> (<c>vanguardBreak</c>), <b>Brace</b> (<c>shidenBrace</c>), <b>Hold the Line</b> (<c>vanguardGuard</c>), and
    /// <b>Charging Thrust</b> (<c>shiden.chargingThrust</c>): his four SAN-106 slots.</item>
    /// <item><b>Maki-Otoshi · Ren-Tsuki</b> (<c>shiden.makiOtoshi</c>): textbook Hōzōin-ryū Omote kata — a winding downward beat of the shaft
    /// to knock down the foe's guard, a snapping probe jab, and a body-weighted piston <i>Ō-Tsuki</i> down the centerline.</item>
    /// <item><b>Suriage · Ō-Nagi</b> (<c>shiden.sojutsuSweep</c>): classical sōjutsu low shin sweep into a rising diagonal yari fang (echoing Raikon's Low Sweep → Rising Cut &amp; Sky-Splitter).</item>
    /// <item><b>Vanguard Raijin Arc</b> (<c>shiden.raijinLance</c>, Phase 2): as Raikon's closest disciple, Shiden raises the Vanguard Yari
    /// in an armoured lightning call and slashes out a ground-skimming wave (an apprentice Raijin Arc).</item>
    /// </list>
    /// Timed and measured from his drawings (SAN-186); the poses they share with his normal moves are in <see cref="ShidenMoves"/>. The brace and the
    /// counter-guard are reactions (<see cref="AbilityDef.reactive"/>): one answers a run-in, the other a blow. His cues only sound; his shock and wave show plain shapes (SAN-173).
    /// </summary>
    public static class ShidenAbilities
    {
        public const string VanguardBreakId = "vanguardBreak", BraceId = "shidenBrace", VanguardGuardId = "vanguardGuard";
        public const string ChargeId = "shiden.chargingThrust";
        public const string MakiOtoshiId = "shiden.makiOtoshi", SojutsuSweepId = "shiden.sojutsuSweep", RaijinLanceId = "shiden.raijinLance";
        public const string ShockId = "shiden.vanguardBreak.shock", RaijinWaveId = "shiden.raijinWave";

        public const string YieldingPointId = "shiden.yieldingPoint", StormFurrowId = "shiden.stormFurrow";
        static MoveDef YieldingPointMove, StormFurrowMove;
        public const string GateSplitterId = "shiden.gateSplitter", ForkedBoltId = "shiden.forkedBolt";
        static MoveDef GateSplitterMove, ForkedBoltMove;

        public static readonly string[] ExtraIds = { MakiOtoshiId, SojutsuSweepId, RaijinLanceId, YieldingPointId, StormFurrowId, GateSplitterId, ForkedBoltId };

        // ---- effect cues ----
        public const string ChargeGlintCue = "VFX_Kage_ShidenGlint";
        public const string CrackleCue = "VFX_Kage_ShidenCrackle";
        public const string ShockCue = "VFX_Kage_VanguardShock";
        public const string SpearPierceCue = "VFX_Kage_ShidenSpearPierce";
        public const string StormPierceCue = "VFX_Kage_ShidenStormPierce";
        public const string RisingFangCue = "VFX_Kage_ShidenRisingFang";
        public const string RaijinWaveFlightCue = "VFX_Kage_ShidenRaijinWave";
        public const string MakiBeatCue = "VFX_Kage_ShidenMakiBeat";
        public const string LowSweepCue = "VFX_Kage_ShidenLowSweep";

        public static readonly string[] CueIds =
        {
            ChargeGlintCue, CrackleCue, ShockCue, SpearPierceCue, StormPierceCue, RisingFangCue, RaijinWaveFlightCue, MakiBeatCue, LowSweepCue,
        };

        // ---- constants of the JS ability code ----
        // His clip shows the brace from its third drawing on (frame 18), and lifts it after ten more of them.
        const int BraceSet = 18;
        /// <summary>Metres: nearer than this a running Kage is on him before the spear is set.</summary>
        static readonly Vector2 BraceRange = new(1.9f, 4.6f);
        const int BraceThrustFrom = 12, BraceThrustLive = 8, BraceThrustEnd = 42;
        const double BraceKbPx = 560, BraceUpPx = 160, BraceStun = 0.5;
        const double RushRunPx = 140, RushCutPx = 60;
        const double GuardLeanPerDmg = 1.3;
        const int PunishFrom = 12;
        const int CounterAnswerDamage = 12;
        // The shaft stands from his second drawing (frame 8) to his seventh.
        const int GuardRaise = 8, GuardDrop = 16;
        /// <summary>Metres ahead of him that the point goes into the deck: the middle of the shock.</summary>
        const float ShockAt = 2.45f;
        const double DashPx = 900;
        /// <summary>Metres: he charges from where he usually stands and from anywhere further out. The JS 320 px (2.8 m) is further than he ever is by choice.</summary>
        const float ChargeNear = 2f;
        /// <summary>Metres: nearer than this Kage is inside the point.</summary>
        const float Inside = 1.1f;

        public const double ChargeRunTime = 1.2;

        public static MoveDef MakiOtoshiMove, SojutsuSweepMove, RaijinLanceMove;
        public static ProjectileDef RaijinWave;

        static float Lean(double jsDmg) => HisameAbilities.PostureMul(jsDmg * GuardLeanPerDmg, Dmg(jsDmg));

        /// <summary>Registers Shiden's abilities in the <see cref="AbilityCatalog"/> for build scale <paramref name="scale"/>. Idempotent.</summary>
        public static void Register(float scale)
        {
            RegisterCues();
            // Whoever watches him walks away from it, so it comes up less often than his points.
            var slam = Def(VanguardBreakId, VanguardBreak(JsTables.BossAbility(VanguardBreakId), scale), roleWindupBaked: true);
            slam.weight = 0.3f;
            AbilityCatalog.Register(slam);
            // Two stances that answer what he sees: the brace a Kage who runs in, the counter-guard one who strikes at him.
            var brace = Def(BraceId, Brace(JsTables.ShidenBrace, scale), roleWindupBaked: true);
            brace.reactive = true;
            brace.when = Rushing;
            brace.range = BraceRange;
            AbilityCatalog.Register(brace);
            var guard = Def(VanguardGuardId, HoldTheLine(JsTables.BossAbility(VanguardGuardId)));
            guard.reactive = true;
            guard.when = JustStruck;
            AbilityCatalog.Register(guard);
            var charge = JsTables.BossAbility(GaranAbilities.ChargeId);
            var move = ChargingThrust(out float reach);
            move.roleWindupBaked = true;
            AbilityCatalog.Register(new AbilityDef
            {
                id = ChargeId, move = move, cooldownFrames = Frames(charge.Cd), chance = (float)charge.Chance,
                range = new Vector2(ChargeNear, reach), weight = 1.5f,
            });

            BuildMartialKit();
            // Each reaches as far as its first blow is drawn, with the step it takes. Closer than Inside he has no room for the long ones: there he
            // sweeps, kicks or steps back until he has it.
            Reg(MakiOtoshiId, MakiOtoshiMove, 5.5f, Inside, 2.7f, 0.35f);
            Reg(SojutsuSweepId, SojutsuSweepMove, 6.0f, 0.5f, 2.8f, 0.35f);
            Reg(RaijinLanceId, RaijinLanceMove, 6.8f, 1.2f, 6.8f, 0.45f).weight = 1.5f;
            Reg(YieldingPointId, YieldingPointMove, 5.4f, Inside, 3.2f, 0.35f);
            Reg(StormFurrowId, StormFurrowMove, 7.4f, Inside, 4.5f, 0.42f).weight = 1.5f;
            Reg(GateSplitterId, GateSplitterMove, 6.2f, Inside, 2.8f, 0.3f);
            Reg(ForkedBoltId, ForkedBoltMove, 7.2f, Inside, 3.0f, 0.42f).weight = 1.5f;
            Patterns();
        }

        /// <summary>
        /// Shiden's strings (sub-boss IV, <see cref="SubBossTier.Shiden"/>: the most frequent chains on the shortest beat, the hardest of Act I's
        /// lieutenants). The bind-and-thrust kata flows into the low sweep or the overhead Vanguard Break; the sweep's rising fang opens Kage for the
        /// Raijin wave or the charging thrust; whatever lands, the next link is already coming.
        /// </summary>
        static void Patterns()
        {
            var t = SubBossTier.Shiden;
            t.Chain(MakiOtoshiId, SojutsuSweepId, VanguardBreakId);
            t.Chain(SojutsuSweepId, StormFurrowId, RaijinLanceId, ChargeId, MakiOtoshiId);
            t.Chain(StormFurrowId, GateSplitterId, ChargeId);
            t.Chain(VanguardBreakId, MakiOtoshiId, RaijinLanceId);
            t.Chain(RaijinLanceId, ChargeId, MakiOtoshiId);
            t.Chain(ChargeId, YieldingPointId, SojutsuSweepId, MakiOtoshiId);
            t.Chain(YieldingPointId, GateSplitterId, MakiOtoshiId, ChargeId);
            t.Chain(GateSplitterId, ForkedBoltId, SojutsuSweepId);
            t.Chain(ForkedBoltId, GateSplitterId, RaijinLanceId);
        }

        public static bool Rushing(Fighter self, Fighter kage)
        {
            if (self == null || kage == null) return false;
            float toward = Mathf.Sign(self.Pos.x - kage.Pos.x);
            if (toward == 0f) toward = 1f;
            if (kage.state == FState.Dash) return kage.LogicVelocity.x * toward > 0f;
            float vx = kage.LogicVelocity.x;
            if ((kage.state == FState.Walk || kage.state == FState.Run) && Mathf.Sign(vx) == toward && Mathf.Abs(vx) > Metres(RushRunPx)) return true;
            if (kage.state != FState.Attack || kage.move == null) return false;
            int first = int.MaxValue;
            foreach (var w in kage.move.hits) first = Mathf.Min(first, w.from);
            return first != int.MaxValue && kage.moveFrame < first && kage.facing == toward && Mathf.Sign(vx) == toward && Mathf.Abs(vx) > Metres(RushCutPx);
        }

        /// <summary>Kage in front of him has struck a light blow in the last second, and may well strike again: the counter-guard's moment.</summary>
        public static bool JustStruck(Fighter self, Fighter kage) =>
            self != null && kage != null && kage.LightAttacksWithin(StruckWindow) > 0 && (kage.Pos.x - self.Pos.x) * self.facing > 0f;
        const int StruckWindow = 60;

        static Pose P() => new Pose();
        static Pose Hold(Pose p, float x, float y, float blade) => p.HandF(x, y).Blade(blade).Grip();
        static Pose Ready() => Stance();

        static void BuildMartialKit()
        {
            if (MakiOtoshiMove != null) return;

            RaijinWave = new ProjectileDef
            {
                id = RaijinWaveId,
                speed = 6.2f,
                groundWave = true,
                radius = 0.25f,
                lifeFrames = 85,
                maxHits = 1,
                hit = new HitWindow { dmg = Dmg(7), level = HitLevel.Mid, kb = new Vector2(2.8f, 1.8f), stun = 22, hitstop = 7, shake = 0.22f, heavy = true },
                flightCue = RaijinWaveFlightCue,
                bodyMesh = ProjectileDef.PlainBody(0.25f, ShidenPalette.Accent, ShidenPalette.Pale),
            };

            // Give ground with the point withdrawn, then take it all back behind one thrust.
            YieldingPointMove = new MoveDef(YieldingPointId, "Yielding Point", 58)
                .Key(9, ShidenMoves.Coiled(), Ease.OutQuad).Key(23, ShidenMoves.Coiled())
                .Key(26, ShidenMoves.Thrust(), Ease.OutExpo)
                .Key(30, ShidenMoves.ThrustEnd()).Key(36, ShidenMoves.ThrustEnd())
                .Key(58, Ready(), Ease.InOutQuad)
                .Travel(4, 13, -0.55f).Travel(20, 26, 1.20f)
                .Hit(26, 30, ShidenMoves.Weight, Dmg(8), HitLevel.Mid, new Vector2(3.3f, 0.5f), stun: 23, radius: 0.11f)
                .Vector(StrikeVector.Thrust)
                .Cue(16, ChargeGlintCue).Cue(27, SpearPierceCue)
                .Fx(25, 31, FxKind.TrailBlade).Fx(20, 20, FxKind.Dust).Impulse(27, new Vector2(3.2f, 0.4f)).Sword();

            // The point goes round through the ankles into the deck, and the storm runs on along the floor from where it stopped.
            StormFurrowMove = new MoveDef(StormFurrowId, "Storm Furrow", 66)
                .Key(8, Hold(GuardBody(), 0.10f, 0.96f, 160f), Ease.OutQuad).Key(16, Hold(GuardBody(), 0.08f, 0.94f, 164f))
                .Key(19, ShidenMoves.Reaped(), Ease.OutExpo).Key(21, ShidenMoves.Reaped())
                .Key(24, ShidenMoves.ReapedEnd(), Ease.InCubic).Key(38, ShidenMoves.ReapedEnd())
                .Key(47, Hold(GuardBody().Chest(8f), 0.30f, 1.62f, 60f), Ease.OutExpo)
                .Key(66, Ready(), Ease.InOutQuad)
                .Travel(6, 19, 0.34f)
                .Hit(19, 24, new[] { HitPoint.Blade }, Dmg(6), HitLevel.Low, new Vector2(2.2f, 0.3f), radius: 0.12f)
                .Vector(StrikeVector.Low)
                .Throw(22, RaijinWave, new Vector2(2.3f, RaijinWave.radius))
                .Cue(7, ChargeGlintCue).Cue(13, CrackleCue).Cue(20, LowSweepCue).Cue(45, RisingFangCue)
                .Fx(17, 25, FxKind.TrailBlade).Fx(22, 22, FxKind.Dust).Impulse(22, new Vector2(1.8f, 0.8f)).Sword();

            // Show the shaft above the helmet, then bring the point straight down without a shockwave.
            GateSplitterMove = new MoveDef(GateSplitterId, "Gate Splitter", 58)
                .Key(11, ShidenMoves.OverCrest(), Ease.OutQuad).Key(24, ShidenMoves.OverCrest())
                .Key(27, ShidenMoves.Felled(), Ease.InCubic).Key(29, ShidenMoves.Felled())
                .Key(31, ShidenMoves.FelledEnd(), Ease.InCubic).Key(38, ShidenMoves.FelledEnd())
                .Key(58, Ready(), Ease.InOutQuad)
                .Travel(16, 26, 0.42f)
                .Hit(26, 31, new[] { HitPoint.Blade }, Dmg(11), HitLevel.Overhead, new Vector2(2.5f, 0.4f), stun: 26, heavy: true, radius: 0.12f)
                .Vector(StrikeVector.HighOverhead)
                .Cue(12, ChargeGlintCue).Cue(28, MakiBeatCue)
                .Fx(24, 32, FxKind.TrailBlade).Fx(28, 28, FxKind.Dust).Impulse(28, new Vector2(1.5f, -2.8f)).Sword();

            // A thrust at the chest draws a standing guard. The point drops to his knee, crackles, and goes in again under it.
            var knee = Hold(ShidenMoves.Sunk(), 0.49f, 0.72f, -11f);
            ForkedBoltMove = new MoveDef(ForkedBoltId, "Forked Bolt", 68)
                .Key(8, ShidenMoves.Coiled(), Ease.OutQuad).Key(15, ShidenMoves.Coiled())
                .Key(18, ShidenMoves.Thrust(), Ease.OutExpo).Key(23, ShidenMoves.ThrustEnd())
                .Key(31, Hold(GuardBody().Hip(-0.1f, -0.34f, 4f), -0.02f, 0.78f, -8f), Ease.InOutQuad)
                .Key(37, Hold(GuardBody().Hip(-0.1f, -0.34f, 4f), -0.04f, 0.78f, -8f))
                .Key(40, knee, Ease.OutExpo).Key(50, knee)
                .Key(68, Ready(), Ease.InOutQuad)
                .Travel(12, 18, 0.34f).Travel(30, 40, 0.90f)
                .Hit(18, 22, ShidenMoves.Weight, Dmg(5), HitLevel.Mid, new Vector2(1.0f, 0f), stun: 20, radius: 0.11f)
                .Vector(StrikeVector.Thrust)
                .Hit(40, 44, new[] { HitPoint.Blade }, Dmg(9), HitLevel.Low, new Vector2(3.2f, 0.5f), stun: 24, heavy: true, radius: 0.12f)
                .Vector(StrikeVector.Low)
                .Cue(6, ChargeGlintCue).Cue(19, SpearPierceCue).Cue(28, CrackleCue).Cue(32, ChargeGlintCue).Cue(41, StormPierceCue)
                .Fx(17, 23, FxKind.TrailBlade).Fx(39, 45, FxKind.TrailBlade).Impulse(41, new Vector2(3.6f, -0.6f)).Sword();

            // Hōzōin-ryū Maki-Otoshi · Ren-Tsuki: the shaft wound over beats the guard down, a probe slips in after it, and his whole weight follows.
            MakiOtoshiMove = new MoveDef(MakiOtoshiId, "Maki-Otoshi · Ren-Tsuki", 72)
                .Key(9, Hold(P().Hip(-0.04f, -0.1f, 4f).Chest(10f).Head(-6f).Feet(0.28f, -0.32f), 0.02f, 1.66f, 112f), Ease.OutQuad)
                .Key(13, Hold(P().Hip(-0.04f, -0.1f, 4f).Chest(10f).Head(-6f).Feet(0.28f, -0.32f), 0.02f, 1.68f, 116f))
                .Key(16, Hold(ShidenMoves.Sunk(), 0.54f, 0.90f, -14f), Ease.OutExpo).Key(18, Hold(ShidenMoves.Sunk(), 0.54f, 0.90f, -14f))
                .Key(20, Hold(ShidenMoves.Sunk(), 0.54f, 0.85f, -22f), Ease.InCubic)
                .Key(26, Hold(GuardBody(), 0.04f, 1.04f, 2f), Ease.InOutQuad)
                .Key(29, Hold(ShidenMoves.Driven(), 0.72f, 1.06f, 2f), Ease.OutExpo).Key(33, Hold(ShidenMoves.Driven(), 0.73f, 1.06f, 2f))
                .Key(39, Hold(GuardBody().Hip(-0.08f, -0.22f, 2f), 0.0f, 1.0f, 3f), Ease.InOutQuad)
                .Key(43, Hold(ShidenMoves.Driven(), 0.80f, 1.0f, 1f), Ease.OutExpo).Key(47, Hold(ShidenMoves.Driven(), 0.85f, 0.97f, 0f))
                .Key(53, Hold(ShidenMoves.Driven(), 0.85f, 0.97f, 0f))
                .Key(72, Ready(), Ease.InOutQuad)
                .Travel(8, 16, 0.24f).Travel(24, 29, 0.36f).Travel(37, 43, 0.44f)
                .Hit(16, 20, new[] { HitPoint.Blade }, Dmg(5), HitLevel.Mid, new Vector2(0.7f, -0.4f), stun: 22, hitstop: 5, shake: 0.14f, radius: 0.11f, postureMul: 1.6f)
                .Vector(StrikeVector.Mid)
                .Hit(29, 33, ShidenMoves.Weight, Dmg(5), HitLevel.Mid, new Vector2(0.8f, 0f), stun: 22, hitstop: 5, shake: 0.14f, radius: 0.09f)
                .Vector(StrikeVector.Thrust)
                .Hit(43, 47, ShidenMoves.Weight, Dmg(8), HitLevel.Mid, new Vector2(3.8f, 1.2f), stun: 26, hitstop: 9, shake: 0.3f, heavy: true, radius: 0.1f)
                .Vector(StrikeVector.Thrust)
                .Cue(6, ChargeGlintCue).Cue(17, MakiBeatCue).Cue(30, SpearPierceCue).Cue(44, StormPierceCue)
                .Fx(15, 21, FxKind.TrailBlade).Fx(28, 34, FxKind.TrailBlade).Fx(42, 48, FxKind.TrailBlade).Fx(43, 43, FxKind.Dust)
                .Impulse(44, new Vector2(3.0f, 0.4f)).Sword();

            // Suriage · Ō-Nagi: low across the shins from behind his hip, and the point torn up out of the same turn
            Pose Behind() => P().Hip(-0.10f, -0.38f, 4f).Chest(-24f).Head(16f).FootN(0.28f, 0.13f).FootF(-0.32f, 0.15f, -25f);
            Pose Torn() => P().Hip(0.14f, -0.08f, -4f).Chest(8f).Head(-8f).Feet(0.44f, -0.28f);
            SojutsuSweepMove = new MoveDef(SojutsuSweepId, "Suriage · Ō-Nagi", 60)
                .Key(9, Hold(Behind(), -0.1f, 0.72f, 174f), Ease.OutQuad).Key(17, Hold(Behind(), -0.14f, 0.68f, 176f))
                .Key(20, Hold(ShidenMoves.Sunk(), 0.57f, 0.65f, -10f), Ease.OutExpo).Key(22, Hold(ShidenMoves.Sunk(), 0.57f, 0.65f, -10f))
                .Key(24, Hold(ShidenMoves.Sunk(), 0.70f, 0.66f, -14f), Ease.InCubic)
                .Key(31, Hold(GuardBody().Hip(0.04f, -0.26f, -2f), 0.34f, 0.80f, 6f), Ease.InOutQuad)
                .Key(35, Hold(Torn(), 0.48f, 1.32f, 57f), Ease.OutExpo).Key(37, Hold(Torn(), 0.48f, 1.32f, 57f))
                .Key(39, Hold(Torn(), 0.27f, 1.26f, 66f), Ease.InCubic).Key(44, Hold(Torn(), 0.27f, 1.26f, 66f))
                .Key(60, Ready(), Ease.InOutQuad)
                .Travel(13, 20, 0.30f).Travel(26, 35, 0.60f)
                .Hit(20, 24, new[] { HitPoint.Blade }, Dmg(6), HitLevel.Low, new Vector2(0.8f, 0f), stun: 24, hitstop: 6, shake: 0.16f, radius: 0.13f)
                .Vector(StrikeVector.Low)
                .Hit(35, 39, new[] { HitPoint.Blade }, Dmg(8), HitLevel.Mid, new Vector2(3.0f, 2.4f), stun: 26, hitstop: 8, shake: 0.26f, heavy: true, radius: 0.15f)
                .Vector(StrikeVector.Upward)
                .Cue(8, ChargeGlintCue).Cue(21, LowSweepCue).Cue(36, RisingFangCue)
                .Fx(19, 25, FxKind.TrailBlade).Fx(33, 40, FxKind.TrailBlade)
                .Impulse(36, new Vector2(2.0f, 2.4f)).Sword();

            // Vanguard Raijin Arc (Phase 2): he calls the storm down the raised shaft and cuts it into the ground. The wave leaves the point there.
            Pose Called() => P().Hip(-0.04f, -0.06f, 6f).Chest(14f).Head(-12f).Feet(0.3f, -0.32f);
            RaijinLanceMove = new MoveDef(RaijinLanceId, "Vanguard Raijin Arc", 58)
                .Key(10, Hold(Called(), 0.08f, 1.88f, 96f), Ease.OutQuad).Key(25, Hold(Called(), 0.04f, 1.92f, 94f))
                .Key(28, Hold(ShidenMoves.Sunk(), 0.40f, 1.00f, -14f), Ease.InCubic).Key(30, Hold(ShidenMoves.Sunk(), 0.40f, 1.00f, -14f))
                .Key(32, Hold(ShidenMoves.Sunk(), 0.61f, 0.91f, -22f), Ease.InCubic).Key(42, Hold(ShidenMoves.Sunk(), 0.61f, 0.91f, -22f))
                .Key(58, Ready(), Ease.InOutQuad)
                .Armour(0, 26).Travel(22, 28, 0.12f)
                .Hit(28, 32, new[] { HitPoint.Blade }, Dmg(9), HitLevel.Mid, new Vector2(2.8f, 1.4f), stun: 24, hitstop: 9, shake: 0.34f, heavy: true, radius: 0.13f)
                .Vector(StrikeVector.Mid)
                .Throw(30, RaijinWave, new Vector2(2.4f, RaijinWave.radius))
                .Cue(6, CrackleCue).Cue(12, CrackleCue, sound: false).Cue(18, CrackleCue, sound: false).Cue(20, ChargeGlintCue).Cue(29, StormPierceCue)
                .Fx(27, 33, FxKind.TrailBlade).Fx(30, 30, FxKind.Dust).Fx(30, 30, FxKind.Shockwave)
                .Impulse(30, new Vector2(2.8f, -2.2f)).Sword();
        }

        // ---------------------------------------------------------------------------------------------- Vanguard Break
        static MoveDef VanguardBreak(JsBossAbility js, float scale)
        {
            int land = Frames(js.Windup * GaranAbilities.Windup);
            int slam = land;
            int total = land + Frames(GaranAbilities.StormBreakRecovery);
            var overhead = Hold(P().Hip(-0.06f, -0.1f, 8f).Chest(16f).Head(-10f).Feet(0.34f, -0.32f), 0.0f, 1.80f, 124f);
            var higher = Hold(P().Hip(-0.08f, -0.08f, 10f).Chest(20f).Head(-12f).Feet(0.34f, -0.32f), -0.04f, 1.84f, 128f);
            var down = Hold(ShidenMoves.Sunk(), 0.38f, 0.97f, -13f);
            var struck = Hold(P().Hip(0.12f, -0.42f, -10f).Chest(-38f).Head(20f).Feet(0.48f, -0.32f), 0.48f, 0.71f, -20f);
            double jsSlam = GaranAbilities.StormBreakDmg * js.Dmg;
            var shock = JsTables.Projectile("shock");
            double runPx = shock.Speed * shock.Life * js.ShockLife;
            var hazard = new HazardDef
            {
                id = ShockId,
                telegraphFrames = slam - 1, withMove = true,
                strikeFrames = Frames(shock.Life * js.ShockLife),
                size = new Vector2(Metres(runPx + 2 * shock.R), Metres(2 * shock.R)),
                hit = new HitWindow
                {
                    dmg = Dmg(shock.Dmg * js.Shock), level = shock.Unb ? HitLevel.Unblockable : HitLevel.Mid,
                    kb = new Vector2(2.2f, 3.6f), stun = 24, hitstop = 8, shake = 0.3f, knockdown = shock.Kd, heavy = true,
                },
                strikeCue = ShockCue,
            };
            var m = new MoveDef("shiden.vanguardBreak", "Vanguard Break", total)
                .Key(8, overhead, Ease.OutQuad)
                .Key(land - 4, higher)
                .Key(land, down, Ease.InCubic).Key(land + 2, down)
                .Key(land + 4, struck, Ease.InCubic).Key(land + 20, struck)
                .Key(total, Ready(), Ease.InOutQuad)
                .Hit(slam, slam + 4, new[] { HitPoint.Blade }, Dmg(jsSlam), HitLevel.Overhead, new Vector2(3.3f, 4.0f), stun: 30, hitstop: 12,
                    shake: 0.5f, knockdown: true, heavy: true, radius: 0.1f, postureMul: HisameAbilities.PostureMul(GaranAbilities.StormBreakGb, Dmg(jsSlam)))
                .Vector(StrikeVector.HighOverhead)
                .Armour(0, land)
                .Hazard(1, hazard, ShockAt)
                .Fx(land - 8, land - 8, FxKind.Glint)
                .Fx(land, land, FxKind.Dust).Fx(land, land, FxKind.Shockwave).Fx(slam - 2, land + 1, FxKind.TrailBlade)
                .Impulse(land, new Vector2(2.6f, -2.5f)).Sword();
            for (int f = 4; f < land; f += 4) m.Cue(f, CrackleCue, sound: f == 4);
            return m;
        }

        // ---------------------------------------------------------------------------------------------- Brace
        static MoveDef Brace(JsBrace js, float scale)
        {
            int set = BraceSet;
            int held = set + Frames(js.Hold) - 1;
            int total = held + 1 + Frames(js.Open);
            var low = Hold(P().Hip(-0.12f, -0.36f, 0f).Chest(-14f).Head(10f).Feet(0.40f, -0.38f), -0.16f, 0.74f, 6f);
            var lower = Hold(P().Hip(-0.13f, -0.37f, 0f).Chest(-15f).Head(10f).Feet(0.40f, -0.38f), -0.17f, 0.73f, 6f);
            var lifted = Hold(P().Hip(-0.02f, -0.08f, 2f).Chest(6f).Head(-4f).Feet(0.26f, -0.28f), 0.22f, 1.26f, 62f);
            return new MoveDef("shiden.brace", "Brace", total)
                .Key(set, low, Ease.OutExpo)
                .Key(held, lower)
                .Key(held + 10, lifted, Ease.OutQuad)
                .Key(total, Ready(), Ease.InOutQuad)
                .Brace(set, held, Metres(js.Trigger * scale), BraceThrust(js, scale), Rushing)
                .Cue(set, ChargeGlintCue).Sword();
        }

        static MoveDef BraceThrust(JsBrace js, float scale)
        {
            const int from = BraceThrustFrom, to = from + BraceThrustLive;
            var held = Hold(P().Hip(-0.12f, -0.36f, 0f).Chest(-14f).Head(10f).Feet(0.40f, -0.38f), -0.18f, 0.76f, 0f);
            var thrust = Hold(ShidenMoves.Driven().Hip(0.18f, -0.30f, -14f), 0.81f, 0.80f, -4f);
            var m = new MoveDef("shiden.braceThrust", "Braced Thrust", BraceThrustEnd)
                .Key(4, held, Ease.OutQuad).Key(from - 3, held)
                .Key(from, thrust, Ease.OutExpo).Key(to, thrust)
                .Key(BraceThrustEnd, Ready(), Ease.InOutQuad)
                .Travel(from - 4, from, 0.60f)
                .Armour(0, from)          // whoever ran onto it doesn't get out by swinging: he is already behind the point
                .Hit(from, to, ShidenMoves.Weight, Dmg(js.Dmg), HitLevel.Mid, new Vector2(Metres(BraceKbPx), Metres(BraceUpPx)), stun: Frames(BraceStun),
                    hitstop: 10, shake: 0.3f, heavy: true, radius: 0.09f, postureMul: Lean(js.Dmg))
                .Vector(StrikeVector.Thrust)
                .Cue(1, ChargeGlintCue).Cue(from + 1, SpearPierceCue)
                .Fx(from - 1, to, FxKind.TrailBlade).Fx(from - 4, from - 4, FxKind.Dust).Sword();
            m.hits[0].critical = true;
            return m;
        }

        // ---------------------------------------------------------------------------------------------- Hold the Line
        static Pose GuardBody() => P().Hip(-0.05f, -0.14f, -2f).Chest(2f).Head(-4f).Feet(0.26f, -0.32f);

        static MoveDef HoldTheLine(JsBossAbility js)
        {
            int counterTo = GuardRaise + Frames(js.Stance) - 1;
            int total = counterTo + 1 + GuardDrop;
            var m = new MoveDef("shiden.holdTheLine", "Hold the Line", total)
                .Key(GuardRaise, Hold(GuardBody(), 0.28f, 1.12f, 87f), Ease.OutQuad)
                .Key(counterTo, Hold(GuardBody().Hip(-0.05f, -0.15f, -2f), 0.27f, 1.12f, 90f))
                .Key(total, Ready(), Ease.InOutQuad)
                .Cue(GuardRaise, ChargeGlintCue)
                .Fx(GuardRaise, GuardRaise, FxKind.Glint).Sword();
            m.counterFrom = GuardRaise;
            m.counterTo = counterTo;
            m.counterFrontOnly = true;
            m.counterAnswer = HoldTheLinePunish(js);
            return m;
        }

        static MoveDef HoldTheLinePunish(JsBossAbility js)
        {
            const int from = PunishFrom, to = from + 6, total = from + 32;
            var level = js.Unb == true ? HitLevel.Unblockable : HitLevel.Mid;
            int dmg = Mathf.RoundToInt(CounterAnswerDamage * (float)js.Dmg);
            var turned = Hold(GuardBody().Chest(-4f), 0.0f, 0.98f, 8f);
            return new MoveDef("shiden.holdTheLinePunish", "Hold the Line", total)
                .Key(7, turned, Ease.OutQuad).Key(from - 3, turned)
                .Key(from, Hold(ShidenMoves.Driven(), 0.75f, 0.99f, -6f), Ease.OutExpo)
                .Key(to, Hold(ShidenMoves.Driven(), 0.75f, 0.94f, -7f)).Key(to + 6, Hold(ShidenMoves.Driven(), 0.75f, 0.94f, -7f))
                .Key(total, Ready(), Ease.InOutQuad)
                .Travel(from - 5, from, 0.45f)
                .Armour(0, from)
                .Hit(from, to, ShidenMoves.Weight, dmg, level, new Vector2(2.8f, 3.2f), stun: 26, hitstop: 9, shake: 0.3f,
                    knockdown: true, heavy: true, radius: 0.09f)
                .Vector(StrikeVector.Thrust)
                .Cue(3, CrackleCue).Cue(from + 1, StormPierceCue)
                .Fx(from - 1, to, FxKind.TrailBlade).Fx(from - 4, to, FxKind.AfterImage).Fx(from - 4, from - 4, FxKind.Dust).Sword();
        }

        // ---------------------------------------------------------------------------------------------- the charging thrust
        static MoveDef ChargingThrust(out float reach)
        {
            var lunge = SpearMoves.Build(KatanaMoves.Build()).lunge.hits[0];
            int tell = Frames(GaranAbilities.ChargeTell * GaranAbilities.Windup);
            int run = Frames(ChargeRunTime);
            int end = tell + run - 1;
            int total = end + 1 + 24;
            float speed = Metres(DashPx);
            reach = speed * run / 60f;
            var drawn = Hold(P().Hip(-0.14f, -0.34f, -2f).Chest(-16f).Head(14f).FootN(0.4f, 0.13f).FootF(-0.44f, 0.15f, -25f), -0.12f, 0.84f, 2f);
            var deeper = Hold(P().Hip(-0.16f, -0.36f, -2f).Chest(-18f).Head(15f).FootN(0.4f, 0.13f).FootF(-0.46f, 0.15f, -25f), -0.16f, 0.83f, 2f);
            var runA = Hold(P().Hip(0.18f, -0.26f, -18f).Chest(-30f).Head(20f).FootN(0.5f, 0.18f).FootF(-0.42f, 0.2f), 0.77f, 0.94f, 0f);
            var runB = Hold(P().Hip(0.18f, -0.22f, -18f).Chest(-30f).Head(20f).FootN(-0.36f, 0.2f).FootF(0.46f, 0.18f), 0.77f, 0.98f, 0f);
            var m = new MoveDef("shiden.chargingThrust", "Charging Thrust", total)
                .Key(10, drawn, Ease.OutQuad)
                .Key(tell - 1, deeper);
            for (int f = tell + 3, k = 0; f < end; f += 8, k++) m.Key(f, k % 2 == 0 ? runA : runB, Ease.InOutQuad);
            m.Key(end, runA)
                .Key(total, Ready(), Ease.InOutQuad)
                .Move(tell, end, speed)
                .Hit(tell, end, new[] { HitPoint.Blade }, lunge.dmg, lunge.level, new Vector2(3.2f, 2.6f), stun: lunge.stun, hitstop: lunge.hitstop,
                    shake: lunge.shake, knockdown: true, heavy: true, radius: lunge.radius, postureMul: lunge.postureMul)
                .NoPush(tell, end + 2)
                .Cue(tell - 12, ChargeGlintCue).Cue(tell + 1, SpearPierceCue)
                .Fx(tell, end, FxKind.AfterImage).Fx(tell, tell, FxKind.Dust).Fx(tell, end, FxKind.TrailBlade).Sword();
            m.onContact = new MoveDef("shiden.chargeStop", "Charging Thrust", 30)
                .Key(8, Hold(P().Hip(0.04f, -0.26f, -6f).Chest(-14f).Head(8f).Feet(0.48f, -0.32f), 0.6f, 0.94f, 6f), Ease.OutQuad)
                .Key(30, Ready(), Ease.InOutQuad)
                .Move(0, 6, 2.0f)
                .Fx(0, 0, FxKind.Dust).Sword();
            m.wallStagger = Frames(GaranAbilities.ChargeWallStun);
            return m;
        }

        // ---------------------------------------------------------------------------------------------- cues
        // Sound only (SAN-173): the Vanguard Break shock is a hazard and shows the plain telegraph and strike.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void RegisterCues()
        {
            EffectCues.RegisterSound(ChargeGlintCue, "boss_shiden_tell_tip");
            EffectCues.RegisterSound(CrackleCue, "boss_shiden_charge_tip");
            EffectCues.RegisterSound(SpearPierceCue, "boss_shiden_pierce");
            EffectCues.RegisterSound(StormPierceCue, "boss_shiden_storm_pierce");
            EffectCues.RegisterSound(RisingFangCue, "boss_shiden_rising_fang");
            EffectCues.RegisterSound(RaijinWaveFlightCue, "boss_shiden_vanguard_wave");
            EffectCues.RegisterSound(MakiBeatCue, "boss_shiden_spear_bind");
            EffectCues.RegisterSound(LowSweepCue, "boss_shiden_low_sweep");
            EffectCues.Register(ShockCue, "boss_shiden_spear_shock", Hazard.PlayStrike);
        }
    }
}
