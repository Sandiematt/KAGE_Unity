namespace Kage.CombatLab
{
    /// <summary>
    /// What Corrupted Rem does that is cut from his own drawings (docs/act4-sprite-moves/corrupted_rem.md): the two rewinds. Each begins with the clip before it, backwards, one picture to
    /// every two frames, and goes on with the clip drawn under its own name, which starts where the blow before had begun. The same exposures are in BACKWARDS of corrupted_rem_siphon.py and
    /// corrupted_rem_hollow.py.
    /// </summary>
    public static partial class SpriteSplices
    {
        static partial void OfActFour(Table t)
        {
            t.For("CorruptedRem");
            // the overhead that missed goes back up over his head, 18 frames, and then he is low
            Back(t.Clip(RemAbilities.Rewound), RemAbilities.MemoryRewind, 18, 17, 16, 15, 14, 13, 12, 11, 10).Cut(RemAbilities.Rewound, 0, 27).Strikes(17);
            // the arc of Rift Rend goes back behind him, 16 frames, and comes again as a thrust
            Back(t.Clip(RemAbilities.HollowRewind), RemAbilities.RiftRend, 14, 13, 12, 11, 10, 9, 7, 5).Cut(RemAbilities.HollowRewind, 0, 24).Strikes(15);
        }

        /// <summary>These exposures of a clip in this order, one picture each: the pictures between two of them run forwards, and would flicker.</summary>
        static SpriteSplice Back(SpriteSplice to, string clip, params int[] exposures)
        {
            foreach (int exposure in exposures) to.Hold(clip, exposure, 0, 1);
            return to;
        }
    }
}
