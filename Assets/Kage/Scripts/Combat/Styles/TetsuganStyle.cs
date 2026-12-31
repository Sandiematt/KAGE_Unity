namespace Kage
{
    /// <summary>
    /// Tetsugan, the basalt kanabo (docs/weapon-moves/tetsugan.md): it wins by checking a rush. Heavy feet and a heavy hand on the guard; in the brace the first two swings end in, and in the
    /// one he holds (<see cref="TetsuganMoves.brace"/>), a foe that rushes in is shoved away. One that waits gets his opening.
    /// </summary>
    public static class TetsuganStyle
    {
        public static WeaponStyle Build() => new()
        {
            weaponId = "tetsugan", name = "Stone Brace", summary = "Check the rush: pause early in the club's string to brace and shove chargers back, or risk the recovery.",
            grip = GripPose.HeavyTwoHand, bladeLength = TetsuganMoves.BladeLength, soundsLike = "iwakudaki",
            moveMul = 0.86f, dashMul = 0.86f, footwork = Footwork.Earth, heavyStep = true,
            postureMul = 1.3f,
            parryPosture = 1.15f, parryStagger = 6, parryPush = 1.35f,      // a parry throws the foe back out, where he has to come in again
            look = new WeaponLook("#ff6a24", "#ffd7a0", "#241a20"),
            braces = new[]
            {
                Brace("tetsugan.check", TetsuganMoves.CheckBraceFrom, TetsuganMoves.CheckBraceTo),
                Brace("tetsugan.sweep", TetsuganMoves.SweepBraceFrom, TetsuganMoves.SweepBraceTo),
                Brace("tetsugan.brace", TetsuganMoves.BraceSet, TetsuganMoves.BraceOpens - 1),
            },
            buildMoves = cleaver => new TetsuganMoves((CleaverMoves)cleaver),
        };

        static RushBrace Brace(string move, int from, int to) => new() { moveId = move, from = from, to = to, reach = TetsuganMoves.BraceReach, shove = TetsuganMoves.Shove };
    }
}
