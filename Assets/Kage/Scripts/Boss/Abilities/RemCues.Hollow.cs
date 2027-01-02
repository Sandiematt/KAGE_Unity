namespace Kage
{
    public static partial class RemCues
    {
        // ---- the change to phase III (Vfx.RemHollow.cs)
        /// <summary>The three wisps break; the mask closes over his face; he roars; he hangs over the deck.</summary>
        public const string WispsBreak = "rem.phase3.wisps", MaskCloses = "rem.phase3.mask", HollowRoars = "rem.phase3", HollowHangs = "rem.hoverAura";
        // ---- its moves
        /// <summary>The crescent leaves his blade; it runs along the deck (a projectile's, it rides it); it met somebody; it is spent.</summary>
        public const string RiftLeaves = "rem.riftWave.leaves", RiftRuns = "rem.riftWave", RiftMeets = "rem.riftWave.hit", RiftSpent = "rem.riftWave.end";
        /// <summary>All three of Phantom Predation turned aside: he falls out of the air.</summary>
        public const string PredationFalls = "rem.p3.phantomPredation.falls";
        /// <summary>He leaves the deck with the claw over his head; the hand is in the deck; the rift lies open (a hazard's, as long as it is there); it has burned Kage.</summary>
        public const string CrushLeaps = "rem.p3.corruptionCrush.leaps", CrushLands = "rem.p3.corruptionCrush.lands", RiftFloor = "rem.riftFloor", RiftBurns = "rem.riftFloor.burns";
        public const string VoidPush = "rem.voidShove";
        /// <summary>The Corruption Shell begins to empty his guard bar.</summary>
        public const string ShellCloses = "rem.shell";
        // ---- Chorus of Hollows (Vfx.RemFinale.cs)
        /// <summary>The arena goes dark; he leaves the deck for the clash; he comes down; the mask breaks; the arena is light again.</summary>
        public const string FinaleStart = "rem.finaleStart", ClashLeaps = "rem.p3.clash.leaps", ClashLands = "rem.p3.clash.lands", MaskCrack = "rem.maskCrack", FinaleEnd = "rem.finaleEnd";

        static readonly string[] OfTheHollow =
        {
            WispsBreak, MaskCloses, HollowRoars, HollowHangs, RiftLeaves, RiftRuns, RiftMeets, RiftSpent, PredationFalls, CrushLeaps, CrushLands, RiftBurns, VoidPush, ShellCloses,
            FinaleStart, ClashLeaps, ClashLands, MaskCrack, FinaleEnd,
        };

        static partial void RegisterHollow()
        {
            foreach (var cue in OfTheHollow) Silent(cue);
            Marked(RiftFloor, CorruptedRemPartSet.Claw);
        }
    }
}
