namespace Kage
{
    public static partial class TakashiCues
    {
        // ---- the entry of phase III
        /// <summary>The giant falls in on him; his palms meet; the sky breaks; he stands in it with the sword on fire.</summary>
        public const string GiantFalls = TakashiAbilities.DomainExpansion + ".falls", Seal = TakashiAbilities.DomainExpansion + ".seal", SkyBreaks = TakashiAbilities.DomainExpansion + ".breaks",
            StandsInIt = TakashiAbilities.DomainExpansion + ".stands";
        // ---- its moves
        /// <summary>He points, and the lines hang.</summary>
        public const string LinesHang = TakashiAbilities.InfiniteCuts + ".hang";
        /// <summary>His knee is up; his foot strikes the mirror; the cracks run to where the deck will break, for as long as that warns; it breaks.</summary>
        public const string HorizonLifts = TakashiAbilities.FracturedHorizon + ".lifts", HorizonFoot = TakashiAbilities.FracturedHorizon + ".foot", HorizonRuns = TakashiAbilities.FracturedHorizon + ".runs",
            HorizonBreaks = TakashiAbilities.FracturedHorizon + ".breaks";
        /// <summary>Low and still; gone; there.</summary>
        public const string StepLow = TakashiAbilities.FlashStep + ".low", StepGone = TakashiAbilities.FlashStep + ".gone", StepThere = TakashiAbilities.FlashStep + ".there";
        public const string SunLeaps = TakashiAbilities.Sunfall + ".leaps", SunLands = TakashiAbilities.Sunfall + ".lands", HeelTurns = TakashiAbilities.VoidHeel + ".turns", PalmPushes = TakashiAbilities.Palm + ".pushes";
        /// <summary>The sword over his head; the ring on the deck as far as it will reach; the burst.</summary>
        public const string KneelLifts = TakashiAbilities.KneelingSun + ".lifts", KneelWarns = TakashiAbilities.KneelingSun + ".warns", KneelBursts = TakashiAbilities.KneelingSun + ".bursts";
        /// <summary>The burning sword is up and the sky answers; it points at Kage, and they come.</summary>
        public const string RushCalls = TakashiAbilities.SwordRush + ".calls", RushComes = TakashiAbilities.SwordRush + ".comes";
        /// <summary>The blade goes home, and the click on which every line opens.</summary>
        public const string LastHome = TakashiAbilities.LastClick + ".home", LastClicks = TakashiAbilities.LastClick + ".click";
        // ---- the verdict
        /// <summary>It falls silent; he leaves the deck; he points.</summary>
        public const string VerdictFalls = TakashiAbilities.Verdict + ".falls", VerdictRises = TakashiAbilities.Verdict + ".rises", VerdictPoints = TakashiAbilities.Verdict + ".points";
        /// <summary>On the deck, low; the ring in crimson and gold; gone; the draw.</summary>
        public const string ErasureLands = TakashiAbilities.Erasure + ".lands", ErasureGlints = TakashiAbilities.Erasure + ".glints", ErasureGone = TakashiAbilities.Erasure + ".gone", ErasureDraws = TakashiAbilities.Erasure + ".draws";
        public const string BrokenKneels = TakashiAbilities.VerdictBroken + ".kneels", BrokenRises = TakashiAbilities.VerdictBroken + ".rises";
        // ---- the catch of the rage art
        public const string RageCoils = TakashiAbilities.RageCatch + ".coils", RageRuns = TakashiAbilities.RageCatch + ".runs", RageSpent = TakashiAbilities.RageCatch + ".spent";

        static readonly string[] PhaseThree =
        {
            GiantFalls, Seal, SkyBreaks, StandsInIt, LinesHang, HorizonLifts, HorizonFoot, HorizonRuns, HorizonBreaks, StepLow, StepGone, StepThere, SunLeaps, SunLands, HeelTurns, PalmPushes, KneelLifts,
            KneelWarns, KneelBursts, RushCalls, RushComes, LastHome, LastClicks, VerdictFalls, VerdictRises, VerdictPoints, ErasureLands, ErasureGlints, ErasureGone, ErasureDraws, BrokenKneels, BrokenRises, RageCoils, RageRuns,
            RageSpent,
        };

        static partial void RegisterDomain()
        {
            foreach (var cue in PhaseThree) Silent(cue);
            TakashiPhaseCues.Register();
        }
    }
}
