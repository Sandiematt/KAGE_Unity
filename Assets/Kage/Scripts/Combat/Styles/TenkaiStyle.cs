namespace Kage
{
    /// <summary>
    /// Tenkai, the rift greatblade (docs/weapon-moves/tenkai.md): it wins by choosing the second strike. The Overhead Breach leaves a rift where it lands, for a second. Back + Weapon cuts
    /// there again, Forward + Weapon leaps into it behind the point; one rift, one answer. Everything before the breach is slow, long and heavy on the guard.
    /// </summary>
    public static class TenkaiStyle
    {
        public static WeaponStyle Build() => new()
        {
            weaponId = "tenkai", name = "Rift Edge", summary = "Heavy split steel: the overhead tears a rift behind, letting you cut that spot again or lunge straight through.",
            grip = GripPose.HeavyTwoHand, bladeLength = TenkaiMoves.BladeLength,
            moveMul = 0.92f, dashMul = 0.94f, heavyStep = true,
            postureMul = 1.1f,
            look = new WeaponLook("#ffc63f", "#fbfaff", "#150f1c"),        // the gold in the cracks, the white rail, the black one
            placeMarks = new[] { new PlaceMark { moveId = TenkaiMoves.BreachId, cancelFrom = TenkaiMoves.BreachOpens } },
            placeFrames = TenkaiMoves.RiftFrames, placeReach = TenkaiMoves.RiftReach,
            placeAnswers = new[]
            {
                // how far he goes is the leap's own (Fighter.LeapIntoRift): the hook's step does not know the ends of a ledge
                new PlaceAnswer { forward = 1, move = TenkaiMoves.Step },
                new PlaceAnswer { forward = -1, move = TenkaiMoves.Close, cutFrame = TenkaiMoves.CloseCuts, cut = TenkaiMoves.ClosingCut },
            },
            buildMoves = tachi => new TenkaiMoves((TachiMoves)tachi),
        };
    }
}
