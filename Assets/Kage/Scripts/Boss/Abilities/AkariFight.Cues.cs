using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Akari's cue ids (ADR-0007: gameplay asks for a cue by id) and what plays for each: the procedural families in Vfx.AkariFans.cs and
    /// Vfx.AkariInk.cs, with her standing aura in AkariAura.cs (docs/akari-fans-combat.md, "Concept pass"). They carry no sound key: the fan foley
    /// rides the move keys (docs/akari-fans-combat.md lists the bank entries still to make).
    /// </summary>
    public static partial class AkariFight
    {
        const string C = "VFX_Akari_";

        // fan cuts (played at the far hand by the move's cue keys)
        public const string GemCue = C + "Gem", GemNearCue = C + "GemNear";
        public const string CutCue = C + "Cut", RiseCue = C + "Rise", CrossCutCue = C + "CrossCut", FallCutCue = C + "FallCut", CutHeavyCue = C + "CutHeavy";
        public const string WindCutCue = C + "WindCut", DownCutCue = C + "DownCut", ArcLowCue = C + "ArcLow", ArcHighCue = C + "ArcHigh";
        public const string SweepHeavyCue = C + "SweepHeavy", SweepLowCue = C + "SweepLow", CrossTellCue = C + "CrossTell", CrossSlashCue = C + "CrossSlash";
        public const string CloneCutCue = C + "CloneCut";

        // the strike's beats, driven by the director from every move's authored hit windows: a fan-pivot glint a few frames before a window (the
        // wind-up), an edge flash on its first frame (the release); and a crisp spark when a blow of hers is parried, or she parries one
        public const string WindupCue = C + "Windup", ReleaseCue = C + "Release", ParryCue = C + "Parry";
        /// <summary>
        /// The blossom storm of one blow (the hanafubuki pass, Vfx.AkariHanafubuki.cs): once per window on its first frame, at the striking fan's
        /// edge, whichever fans strike: petals thrown at him and a shake; gusts, cherry branches and the giant blossom on the heavier blows.
        /// </summary>
        public const string HanafubukiCue = C + "Hanafubuki";
        /// <summary>How many frames before a window its wind-up glint comes (fewer when the window follows another closely; none under 3).</summary>
        public const int WindupLead = 8;

        // movement
        public const string VanishCue = C + "Vanish", ArriveCue = C + "Arrive", VeilCue = C + "Veil", ImprintCue = C + "Imprint", WakeCue = C + "Wake";
        public const string GlintCue = C + "Glint", LeapCue = C + "Leap", FlipCue = C + "Flip", DiveCue = C + "Dive", DiveMarkCue = C + "DiveMark", DiveLandCue = C + "DiveLand";
        public const string DashMarkCue = C + "DashMark", DashTrailCue = C + "DashTrail";

        // darts, the blade, the seal, poison
        public const string PetalFlickCue = C + "PetalFlick", DartFlightCue = C + "DartFlight", DartHitCue = C + "DartHit", DartEndCue = C + "DartEnd";
        public const string PoisonTickCue = C + "PoisonTick";
        public const string BloomCastCue = C + "BloomCast", BloomFlightCue = C + "BloomFlight", BloomEndCue = C + "BloomEnd", BloomCatchCue = C + "BloomCatch";
        public const string SealTellCue = C + "SealTell", SealFlightCue = C + "SealFlight", SealEndCue = C + "SealEnd";

        // the lotus
        public const string LotusCageCue = C + "LotusCage", LotusConvergeCue = C + "LotusConverge", LotusScatterCue = C + "LotusScatter";
        public const string LotusFormCue = C + "LotusForm", LotusCollapseCue = C + "LotusCollapse";

        // the burst
        public const string ConductCue = C + "Conduct", BurstBloomCue = C + "BurstBloom", PetalLaunchCue = C + "PetalLaunch", PetalFlightCue = C + "PetalFlight";
        public const string BurstHomeCue = C + "BurstHome", OpeningCue = C + "Opening";

        // storms, mist, traps, the tornado
        public const string StormMarkCue = C + "StormMark", StormColumnCue = C + "StormColumn", MistCue = C + "Mist";
        public const string SkyMarkCue = C + "SkyMark", SkyCutCue = C + "SkyCut";
        public const string PhaseCutCue = C + "PhaseCut";
        public const string HellwheelCue = C + "Hellwheel", BloodSunCue = C + "BloodSun";
        public const string TrapCastCue = C + "TrapCast", TrapSealCue = C + "TrapSeal", TrapSpringCue = C + "TrapSpring";
        public const string TornadoSpinCue = C + "TornadoSpin", TornadoCue = C + "Tornado";

        // copies and shades
        public const string CloneSplitCue = C + "CloneSplit", ShadeBreakCue = C + "ShadeBreak", ShadeFadeCue = C + "ShadeFade";
        /// <summary>A copy's wind-up lights only its fan's edge; a defeated copy breaks into dark fragments.</summary>
        public const string CopyEdgeCue = C + "CopyEdge", CopyBreakCue = C + "CopyBreak";

        // the shifts and the Requiem
        public const string ShiftPillarCue = C + "ShiftPillar", ShiftHaloCue = C + "ShiftHalo", ShiftWaveCue = C + "ShiftWave";
        public const string RequiemTellCue = C + "RequiemTell", SafeMarkCue = C + "SafeMark";

        /// <summary>A hazard drawn by its own cue elsewhere (or a hit that needs none): plays nothing.</summary>
        public const string NoneCue = C + "None";

        static readonly Dictionary<string, CuePlayer> Players = new()
        {
            [GemCue] = (Vector2 p, in CueArgs a) => Vfx.I?.AkariGem(p, a, false),
            [GemNearCue] = (Vector2 p, in CueArgs a) => Vfx.I?.AkariGem(p, a, true),
            [CutCue] = (Vector2 p, in CueArgs a) => Vfx.I?.AkariCut(p, a, Vfx.ArcKind.Light),
            [RiseCue] = (Vector2 p, in CueArgs a) => Vfx.I?.AkariCut(p, a, Vfx.ArcKind.Rise),
            [CrossCutCue] = (Vector2 p, in CueArgs a) => Vfx.I?.AkariCut(p, a, Vfx.ArcKind.Cross),
            [FallCutCue] = (Vector2 p, in CueArgs a) => Vfx.I?.AkariCut(p, a, Vfx.ArcKind.Fall),
            [CutHeavyCue] = (Vector2 p, in CueArgs a) => Vfx.I?.AkariCut(p, a, Vfx.ArcKind.Heavy),
            [WindCutCue] = (Vector2 p, in CueArgs a) => Vfx.I?.AkariCut(p, a, Vfx.ArcKind.Wind),
            [DownCutCue] = (Vector2 p, in CueArgs a) => Vfx.I?.AkariCut(p, a, Vfx.ArcKind.Down),
            [ArcLowCue] = (Vector2 p, in CueArgs a) => Vfx.I?.AkariCut(p, a, Vfx.ArcKind.Low),
            [ArcHighCue] = (Vector2 p, in CueArgs a) => Vfx.I?.AkariCut(p, a, Vfx.ArcKind.High),
            [SweepHeavyCue] = (Vector2 p, in CueArgs a) => Vfx.I?.AkariCut(p, a, Vfx.ArcKind.Sweep),
            [SweepLowCue] = (Vector2 p, in CueArgs a) => Vfx.I?.AkariCut(p, a, Vfx.ArcKind.Ground),
            [CloneCutCue] = (Vector2 p, in CueArgs a) => Vfx.I?.AkariCut(p, a, Vfx.ArcKind.CloneCut),
            [CrossTellCue] = (Vector2 p, in CueArgs a) => Vfx.I?.AkariCrossTell(p, a),
            [CrossSlashCue] = (Vector2 p, in CueArgs a) => Vfx.I?.AkariCrossSlash(p, a),
            [WindupCue] = (Vector2 p, in CueArgs a) => Vfx.I?.AkariWindup(p, a),
            [ReleaseCue] = (Vector2 p, in CueArgs a) => Vfx.I?.AkariRelease(p, a),
            [ParryCue] = (Vector2 p, in CueArgs a) => Vfx.I?.AkariParry(p, a),
            [HanafubukiCue] = (Vector2 p, in CueArgs a) => Vfx.I?.AkariHanafubuki(p, a),

            [VanishCue] = (Vector2 p, in CueArgs a) => Vfx.I?.AkariVanish(p, a),
            [ArriveCue] = (Vector2 p, in CueArgs a) => Vfx.I?.AkariArrive(p, a),
            [VeilCue] = (Vector2 p, in CueArgs a) => Vfx.I?.AkariVeil(p, a),
            [ImprintCue] = (Vector2 p, in CueArgs a) => Vfx.I?.AkariImprint(p, a),
            [WakeCue] = (Vector2 p, in CueArgs a) => Vfx.I?.AkariWake(p, a),
            [GlintCue] = (Vector2 p, in CueArgs a) => Vfx.I?.AkariGlint(p, a),
            [LeapCue] = (Vector2 p, in CueArgs a) => Vfx.I?.AkariLeap(p, a),
            [FlipCue] = (Vector2 p, in CueArgs a) => Vfx.I?.AkariFlip(p, a),
            [DiveCue] = (Vector2 p, in CueArgs a) => Vfx.I?.AkariDive(p, a),
            [DiveMarkCue] = (Vector2 p, in CueArgs a) => Vfx.I?.AkariDiveMark(p, a),
            [DiveLandCue] = (Vector2 p, in CueArgs a) => Vfx.I?.AkariDiveLand(p, a),
            [DashMarkCue] = (Vector2 p, in CueArgs a) => Vfx.I?.AkariDashMark(p, a),
            [DashTrailCue] = (Vector2 p, in CueArgs a) => Vfx.I?.AkariDashTrail(p, a),

            [PetalFlickCue] = (Vector2 p, in CueArgs a) => Vfx.I?.AkariPetalFlick(p, a),
            [DartFlightCue] = (Vector2 p, in CueArgs a) => Vfx.I?.AkariDartFlight(p, a),
            [DartHitCue] = (Vector2 p, in CueArgs a) => Vfx.I?.AkariDartHit(p, a),
            [DartEndCue] = (Vector2 p, in CueArgs a) => Vfx.I?.AkariDartEnd(p, a),
            [PoisonTickCue] = (Vector2 p, in CueArgs a) => Vfx.I?.AkariPoisonTick(p, a),
            [BloomCastCue] = (Vector2 p, in CueArgs a) => Vfx.I?.AkariBloomCast(p, a),
            [BloomFlightCue] = (Vector2 p, in CueArgs a) => Vfx.I?.AkariBloomFlight(p, a),
            [BloomEndCue] = (Vector2 p, in CueArgs a) => Vfx.I?.AkariBloomEnd(p, a),
            [BloomCatchCue] = (Vector2 p, in CueArgs a) => Vfx.I?.AkariBloomCatch(p, a),
            [SealTellCue] = (Vector2 p, in CueArgs a) => Vfx.I?.AkariSealTell(p, a),
            [SealFlightCue] = (Vector2 p, in CueArgs a) => Vfx.I?.AkariSealFlight(p, a),
            [SealEndCue] = (Vector2 p, in CueArgs a) => Vfx.I?.AkariSealEnd(p, a),

            [LotusCageCue] = (Vector2 p, in CueArgs a) => Vfx.I?.AkariLotusCage(p, a),
            [LotusConvergeCue] = (Vector2 p, in CueArgs a) => Vfx.I?.AkariLotusConverge(p, a),
            [LotusScatterCue] = (Vector2 p, in CueArgs a) => Vfx.I?.AkariLotusScatter(p, a),
            [LotusFormCue] = (Vector2 p, in CueArgs a) => Vfx.I?.AkariLotusForm(p, a),
            [LotusCollapseCue] = (Vector2 p, in CueArgs a) => Vfx.I?.AkariLotusCollapse(p, a),

            [ConductCue] = (Vector2 p, in CueArgs a) => Vfx.I?.AkariConduct(p, a),
            [BurstBloomCue] = (Vector2 p, in CueArgs a) => Vfx.I?.AkariBurstBloom(p, a),
            [PetalLaunchCue] = (Vector2 p, in CueArgs a) => Vfx.I?.AkariPetalLaunch(p, a),
            [PetalFlightCue] = (Vector2 p, in CueArgs a) => Vfx.I?.AkariPetalFlight(p, a),
            [BurstHomeCue] = (Vector2 p, in CueArgs a) => Vfx.I?.AkariBurstHome(p, a),
            [OpeningCue] = (Vector2 p, in CueArgs a) => Vfx.I?.AkariOpening(p, a),

            [StormMarkCue] = (Vector2 p, in CueArgs a) => Vfx.I?.AkariStormMark(p, a),
            [SkyMarkCue] = (Vector2 p, in CueArgs a) => Vfx.I?.AkariSkyLane(p, a, false),
            [SkyCutCue] = (Vector2 p, in CueArgs a) => Vfx.I?.AkariSkyLane(p, a, true),
            [PhaseCutCue] = (Vector2 p, in CueArgs a) => AkariAttackEffects.PhaseCut(p, PhaseOf(a.owner), .73f, a.dir.x),
            [HellwheelCue] = (Vector2 p, in CueArgs a) => AkariAttackEffects.Hellwheel(p, a.dir.x, PhaseOf(a.owner)),
            [BloodSunCue] = (Vector2 p, in CueArgs a) => AkariAttackEffects.BloodSun(p, a.owner),
            [StormColumnCue] = (Vector2 p, in CueArgs a) => Vfx.I?.AkariStormColumn(p, a),
            [MistCue] = (Vector2 p, in CueArgs a) => Vfx.I?.AkariMist(p, a),
            [TrapCastCue] = (Vector2 p, in CueArgs a) => Vfx.I?.AkariTrapCast(p, a),
            [TrapSealCue] = (Vector2 p, in CueArgs a) => Vfx.I?.AkariTrapSeal(p, a),
            [TrapSpringCue] = (Vector2 p, in CueArgs a) => Vfx.I?.AkariTrapSpring(p, a),
            [TornadoSpinCue] = (Vector2 p, in CueArgs a) => Vfx.I?.AkariTornadoSpin(p, a),
            [TornadoCue] = (Vector2 p, in CueArgs a) => Vfx.I?.AkariTornado(p, a),

            [CloneSplitCue] = (Vector2 p, in CueArgs a) => Vfx.I?.AkariCloneSplit(p, a),
            [ShadeBreakCue] = (Vector2 p, in CueArgs a) => Vfx.I?.AkariShadeBreak(p, a),
            [ShadeFadeCue] = (Vector2 p, in CueArgs a) => Vfx.I?.AkariShadeFade(p, a),
            [CopyEdgeCue] = (Vector2 p, in CueArgs a) => Vfx.I?.AkariCopyEdge(p, a),
            [CopyBreakCue] = (Vector2 p, in CueArgs a) => Vfx.I?.AkariCopyBreak(p, a),

            [ShiftPillarCue] = (Vector2 p, in CueArgs a) => Vfx.I?.AkariShiftPillar(p, a),
            [ShiftHaloCue] = (Vector2 p, in CueArgs a) => Vfx.I?.AkariShiftHalo(p, a),
            [ShiftWaveCue] = (Vector2 p, in CueArgs a) => Vfx.I?.AkariShiftWave(p, a),
            [RequiemTellCue] = (Vector2 p, in CueArgs a) => Vfx.I?.AkariRequiemTell(p, a),
            [SafeMarkCue] = (Vector2 p, in CueArgs a) => Vfx.I?.AkariSafeMark(p, a),

            [NoneCue] = (Vector2 p, in CueArgs a) => { },
        };

        /// <summary>Every cue id of hers (the tests check each is registered and played by something).</summary>
        public static IEnumerable<string> AllCueIds => Players.Keys;

        /// <summary>What draws one of her cues (null when the id is not hers): the edit-mode tests drive the drawing with it, where EffectCues.Play draws nothing.</summary>
        public static CuePlayer PlayerOf(string id) => id != null && Players.TryGetValue(id, out var p) ? p : null;

        /// <summary>Registers her cues (idempotent: a re-registration replaces the same players) and the poison's tick cue.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void RegisterCues()
        {
            foreach (var kv in Players) EffectCues.Register(kv.Key, kv.Value);
            Fighter.PoisonTickCue = PoisonTickCue;
        }
    }
}
