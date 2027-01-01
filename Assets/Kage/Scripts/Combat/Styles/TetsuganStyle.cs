namespace Kage
{
    /// <summary>
    /// Tetsugan, the basalt kanabo (docs/weapon-moves/tetsugan.md): a juggernaut, and the slowest weapon of the nine. Nothing stops a heavy swing once it is on
    /// its way, the three of the string may be held back to land harder, a stone that lands crushes through a guard and staggers whoever stands near, and a brace (<see cref="TetsuganMoves.brace"/>)
    /// turns into whatever he likes. The brace itself is <c>Fighter.HoldBrace</c>, the deck <c>Fighter.Tremor</c>, the blow held back <c>Fighter.HoldTick</c>.
    /// </summary>
    public static class TetsuganStyle
    {
        public static WeaponStyle Build() => new()
        {
            weaponId = "tetsugan", name = "Stone Brace",
            summary = "Slow, and nothing stops it: hold Weapon to wind a swing up further. Hold Back and Weapon to stand behind the stone, then let go to shove, go forward to ram, or press again to bring it down.",
            grip = GripPose.HeavyTwoHand, bladeLength = TetsuganMoves.BladeLength, soundsLike = "iwakudaki",
            moveMul = 0.80f, dashMul = 0.82f, footwork = Footwork.Earth, heavyStep = true,
            postureMul = 1.45f, guardCrushChip = 0.35f, guardCrushPush = 0.8f,
            parryPosture = 1.3f, parryStagger = 10, parryPush = 0.7f,            // a parry holds the foe where the slowest blow of all still finds him
            levelSpeed = 0.2f, committed = true,
            look = new WeaponLook("#ff4a2a", "#ffb79a", "#1a1418"),
            // a rush is met from further off than one who only stands there
            braces = new[] { new RushBrace { moveId = TetsuganMoves.BraceId, from = TetsuganMoves.BraceSet, to = TetsuganMoves.BraceTo, reach = TetsuganMoves.RushReach, shove = TetsuganMoves.Shove } },
            // held for all of it, a swing is worth one and a half, and the drop more
            holds = new[]
            {
                new HoldBlow { moveId = TetsuganMoves.CheckId, at = 12, most = 30, stop = 2, damage = 1.5f, posture = 1.7f },
                new HoldBlow { moveId = TetsuganMoves.SweepId, at = 13, most = 34, stop = 3, damage = 1.55f, posture = 1.8f },
                new HoldBlow { moveId = TetsuganMoves.DropId, at = 16, most = 40, stop = 3, damage = 1.65f, posture = 2f },
            },
            buildMoves = cleaver => new TetsuganMoves((CleaverMoves)cleaver),
        };
    }
}
