namespace Kage
{
    /// <summary>
    /// Kannuki, the gatebolt tonfa (docs/weapon-moves/kannuki.md). It wins by punishing after a block: a parry, or a guard pressed just too early for one, opens
    /// <see cref="LastMomentFrames"/> frames in which the first hit of the string can be cut short into the Opened Gate, a kick (Weapon, then Kick). One block pays
    /// for one kick, and the jab has to land. Without such a block Kick does nothing there: the jab has no link of its own on it.
    /// </summary>
    public static class KannukiStyle
    {
        /// <summary>Long enough to see the block, press Weapon and land its hit on frame 7 to 9; too short to save it for later.</summary>
        public const int LastMomentFrames = 50;
        /// <summary>The frame of the jab from which the kick may take over: the last of its hit window, so that every jab that lands can be cancelled.</summary>
        public const int KickFrom = 9;

        public static WeaponStyle Build() => new()
        {
            weaponId = "kannuki", name = "Gate Guard",
            summary = "Close guard work: a late block cancels your opening baton jab into a kick; a missed spin leaves you open.",
            bladeLength = 0.36f,
            look = new WeaponLook("#00989c", "#ffe2b8", "#1c0f0a"),       // the teal of the wrap, copper light, iron
            parryPush = 0.55f,                                          // whoever is parried stays in reach of short bars
            lastMomentFrames = LastMomentFrames,
            cancels = new[]
            {
                new StyleCancel { moveId = KannukiMoves.JabId, button = Btn.K, from = KickFrom, when = CancelWhen.LastMomentBlock, into = KannukiMoves.OpenedGate },
            },
            buildMoves = twin => new KannukiMoves((TwinMoves)twin),
        };
    }
}
