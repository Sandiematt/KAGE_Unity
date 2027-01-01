namespace Kage
{
    /// <summary>
    /// The beats of the second phase that are not a move's own: what the giant does, which is drawn and heard by Vfx.TakashiSusanoo*.cs. Until that is there they are silent.
    /// </summary>
    public static partial class TakashiCues
    {
        /// <summary>The marks over what it will strike: one a guard or a parry stops (gold), one neither does (crimson and gold), the lane of the wave out of the core, and the line the fissures will run along.</summary>
        public const string TitanMark = "takashi.susanoo.mark", TitanMarkRed = "takashi.susanoo.markRed", TitanMarkWave = "takashi.susanoo.markWave", TitanMarkCrack = "takashi.susanoo.markCrack";
        /// <summary>It gathers out of light round him; it bursts out; it cracks and falls in on him.</summary>
        public const string TitanGathers = "takashi.susanoo.gathers", TitanBursts = "takashi.susanoo.bursts", TitanFalls = "takashi.susanoo.falls";
        /// <summary>The swell on the great blade, and the crimson and gold glint of what no guard stops.</summary>
        public const string TitanSwell = "takashi.susanoo.swell", TitanGlint = "takashi.susanoo.glint", TitanLeaps = "takashi.susanoo.leaps", CoreDraws = "takashi.susanoo.coreDraws";
        /// <summary>What strikes, on the frame it strikes: the ribs, the sweep, a fist, the blade in the deck, the black wave, the closing hand, a raking hand, the two fissures.</summary>
        public const string RibsBurst = "takashi.susanoo.ribs", TitanSweeps = "takashi.susanoo.sweeps", TitanPunches = "takashi.susanoo.punches", TitanCleaves = "takashi.susanoo.cleaves", CoreWave = "takashi.susanoo.wave",
            HandCloses = "takashi.susanoo.closes", HandRakes = "takashi.susanoo.rakes", FissuresOpen = "takashi.susanoo.fissures";
        /// <summary>Kage in the great hand, held high, and flung down.</summary>
        public const string HandHolds = "takashi.susanoo.holds", HandFlings = "takashi.susanoo.flings";
        /// <summary>The breaking wave and a fissure while they run, and where they end.</summary>
        public const string CrestRuns = "takashi.susanoo.crest", CrestBreaks = "takashi.susanoo.crestBreaks", FissureRuns = "takashi.susanoo.fissure", FissureEnds = "takashi.susanoo.fissureEnds";
        /// <summary>A parry has cracked it; three have, and it staggers; a light blow rings off its ribs; its weight comes down as he walks.</summary>
        public const string TitanCracks = "takashi.susanoo.cracks", TitanStaggers = "takashi.susanoo.staggers", RibSparks = "takashi.susanoo.sparks", TitanTreads = "takashi.susanoo.treads";

        internal static readonly string[] OfTheSusanoo =
        {
            TitanMark, TitanMarkRed, TitanMarkWave, TitanMarkCrack, TitanGathers, TitanBursts, TitanFalls, TitanSwell, TitanGlint, TitanLeaps, CoreDraws, RibsBurst, TitanSweeps, TitanPunches, TitanCleaves, CoreWave,
            HandCloses, HandRakes, FissuresOpen, HandHolds, HandFlings, CrestRuns, CrestBreaks, FissureRuns, FissureEnds, TitanCracks, TitanStaggers, RibSparks, TitanTreads,
        };

        static partial void RegisterSusanoo()
        {
            foreach (var cue in OfTheSusanoo) Silent(cue);
        }
    }
}
