namespace Kage
{
    /// <summary>
    /// Tenkai, the split heaven (docs/weapon-moves/tenkai.md): one weapon in the shop and two great swords in his hands, black on the Weapon button and white on the Punch button. He is slow, and his
    /// rifts are not: the Overhead Breach, the Special and a White Horizon held back to the full tear one each, two may stand, and he steps through the one (Forward + Weapon), shuts both swords on it from
    /// where he stands (Back + Weapon), or holds Weapon and severs all of them at once.
    /// </summary>
    public static class TenkaiStyle
    {
        public static WeaponStyle Build()
        {
            var style = Rules();
            style.buildMoves = tachi =>
            {
                var moves = new TenkaiMoves((TachiMoves)tachi);
                style.holds = Holds(moves);
                return moves;
            };
            return style;
        }

        static WeaponStyle Rules() => new()
        {
            weaponId = "tenkai", name = "Split Heaven",
            summary = "Weapon is the black sword, Punch the white one, and both are slow. Their great blows tear rifts: step through one, shut both swords on it from afar, or hold Weapon and sever them all.",
            grip = GripPose.Dual, bladeLength = TenkaiMoves.BladeLength,
            moveMul = 0.88f, dashMul = 0.90f, postureMul = 1.2f, levelSpeed = 0.2f, committed = true,
            parryPosture = 1.1f, parryStagger = 6,
            look = new WeaponLook("#ffc63f", "#fbfaff", "#150f1c"),        // the gold in the cracks, the white one, the black one
            placeMarks = new[]
            {
                new PlaceMark { moveId = TenkaiMoves.BreachId, cancelFrom = TenkaiMoves.Opens, high = TenkaiMoves.RiftHigh }, new PlaceMark { moveId = TenkaiMoves.SkyId, cancelFrom = TenkaiMoves.Opens, high = TenkaiMoves.SkyHigh },
                new PlaceMark { moveId = TenkaiMoves.HorizonId, cancelFrom = TenkaiMoves.Opens, high = TenkaiMoves.HorizonHigh, heldOnly = true },
            },
            placeFrames = TenkaiMoves.RiftFrames, placeMax = TenkaiMoves.RiftMost, placeReach = TenkaiMoves.RiftReach,
            placeAnswers = new[]
            {
                // how far he goes is the step's own (Fighter.LeapIntoRift): the hook's does not know the ends of a ledge
                new PlaceAnswer { forward = 1, move = TenkaiMoves.Step },
                new PlaceAnswer { forward = -1, move = TenkaiMoves.Close, cutFrame = TenkaiMoves.CloseCuts, cut = TenkaiMoves.ClosingCut, anywhere = true },
            },
            // the launcher has no link, but it has the Special
            cancels = new[] { new StyleCancel { moveId = TenkaiMoves.RiseId, button = Btn.X, from = 28 } },
        };

        static HoldBlow[] Holds(TenkaiMoves moves) => new[]
        {
            new HoldBlow { moveId = TenkaiMoves.BreachId, at = 11, most = 34, stop = 3, damage = 1.5f, posture = 1.6f },
            new HoldBlow { moveId = TenkaiMoves.HorizonId, button = Btn.P, at = 14, most = 28, stop = 2, damage = 1.45f, posture = 1.5f },
            new HoldBlow { moveId = TenkaiMoves.CheckId, at = TenkaiMoves.SeverAsks, most = TenkaiMoves.SeverHeld, into = moves.sever, when = f => f.RiftOpen },
        };
    }
}
