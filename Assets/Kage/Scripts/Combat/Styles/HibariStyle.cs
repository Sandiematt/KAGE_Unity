namespace Kage
{
    /// <summary>
    /// Hibari, the jitte (docs/weapon-moves/hibari.md): a constable who fences. Quick feet, a step with every blow, a dash or the fork out of any that landed, and what he catches in the fork he
    /// goes past. The catch and the Side Switch are the move set's (<see cref="HibariMoves"/>, Fighter.Hibari.cs).
    /// </summary>
    public static class HibariStyle
    {
        public static WeaponStyle Build() => new()
        {
            weaponId = "hibari", name = "Lark's Prong", summary = "In, tap, out: the fork catches any blow from the front but a low one or a grab, bites at once, and the next thrust comes from his other side.",
            grip = GripPose.OneHand, bladeLength = HibariMoves.BladeLength,
            moveMul = 1.08f, dashMul = 1.1f,
            parryPosture = 1.2f, parryStagger = 4,
            look = new WeaponLook("#5f86c9", "#e6f1ff", "#10142c"),
            dashCancelOnHit = true,
            buildMoves = katana => new HibariMoves((KatanaMoves)katana),
        };
    }
}
