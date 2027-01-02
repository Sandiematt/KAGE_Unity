namespace Kage
{
    public static partial class RemCues
    {
        // ---- the change to phase II (Vfx.RemArise.cs)
        /// <summary>His claw goes into the deck; nothing sounds; the word, and the wave that runs out with it; he roars; three wisps round him.</summary>
        public const string AriseClaw = "rem.arise.claw", AriseSilence = "rem.arise.silence", AriseWord = "rem.arise.word", AriseRoars = "rem.arise.roars", AriseWisps = "rem.arise.wisps";
        /// <summary>A pool that nothing comes out of: the deck gives way.</summary>
        public const string AriseWell = "rem.arise.well";

        // ---- the goblins (Vfx.RemGoblins.cs)
        /// <summary>A pool tears open in the deck; one is out of it; it leaps (pale); it is turned aside and flies back; it has gone into him; it is cut in two; it has bitten; it is gone by itself.</summary>
        public const string GoblinPool = "rem.goblin.pool", GoblinRises = "rem.goblin.rises", GoblinLeaps = "rem.goblin.leaps", GoblinTurned = "rem.goblin.turned", GoblinBursts = "rem.goblin.bursts",
            GoblinCut = "rem.goblin.cut", GoblinBites = "rem.goblin.bites", GoblinFades = "rem.goblin.fades";
        /// <summary>It crouches, and the pale star stands over it; it has burst on a guard; and the word he calls them with, once a phase has begun.</summary>
        public const string GoblinSigns = "rem.goblin.signs", GoblinGuarded = "rem.goblin.guarded", PackCalls = "rem.pack.calls";
        /// <summary>The pool under Kage's feet (a hazard's, magenta), and the hands that come out of it.</summary>
        public const string SnarePool = "rem.snare.pool", SnareHands = "rem.snare.hands", SnareHolds = "rem.snare.holds";
        /// <summary>His foot comes down and sends it off; Kage has cut the hands as they came.</summary>
        public const string SnareStamps = "rem.snare.stamps", SnareCut = "rem.snare.cut";
        /// <summary>He sinks into his shadow; he is out of a goblin's back.</summary>
        public const string ShadowSinks = "rem.shadow.sinks", ShadowBursts = "rem.shadow.bursts";

        // ---- wisps and the long arm (Vfx.RemArise.cs)
        /// <summary>One in flight (it rides it), one that met somebody, one that is spent; the three run together; the one they make, along the deck, and its end.</summary>
        public const string WispFlies = "rem.wisp", WispMeets = "rem.wisp.hit", WispSpent = "rem.wisp.end", MawGathers = "rem.maw.gathers", MawRuns = "rem.maw", MawMeets = "rem.maw.hit", MawSpent = "rem.maw.end";
        /// <summary>The next wisp of a volley is about to go (pale, on the wisp itself); his arm grows behind him.</summary>
        public const string WispTell = "rem.wisp.tell", ArmGrows = "rem.arm.grows";
        /// <summary>He leaves the deck; he comes down; the spikes that run out from there (a hazard's mark, and they stand).</summary>
        public const string LeapLeaves = "rem.leap.leaves", LeapLands = "rem.leap.lands", SpikeMark = "rem.spike.mark", SpikeStands = "rem.spike";
        public const string RoarGathers = "rem.roar.gathers", RoarBursts = "rem.roar.bursts";

        static readonly string[] OfArise =
        {
            AriseClaw, AriseSilence, AriseWord, AriseRoars, AriseWisps, GoblinPool, GoblinRises, GoblinLeaps, GoblinTurned, GoblinBursts, GoblinCut, GoblinBites, GoblinFades, SnareHolds, ShadowSinks, ShadowBursts,
            WispFlies, WispMeets, WispSpent, MawGathers, MawRuns, MawMeets, MawSpent, LeapLeaves, LeapLands, RoarGathers, RoarBursts,
            AriseWell, GoblinSigns, GoblinGuarded, PackCalls, SnareStamps, SnareCut, WispTell, ArmGrows,
        };

        static partial void RegisterArise()
        {
            foreach (var cue in OfArise) Silent(cue);
            Marked(SnarePool, CorruptedRemPartSet.Doom); Marked(SpikeMark, CorruptedRemPartSet.Doom);
            Struck(SnareHands); Struck(SpikeStands);
        }
    }
}
