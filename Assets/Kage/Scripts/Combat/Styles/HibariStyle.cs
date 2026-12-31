namespace Kage
{
    /// <summary>
    /// Hibari, the jitte (docs/weapon-moves/hibari.md): it wins by catching and redirecting. One hand, a short line and quick feet; its blows are light, and what it earns it earns
    /// with the fork. The catch and the Side Switch it opens are the move set's (<see cref="HibariMoves"/>).
    /// </summary>
    public static class HibariStyle
    {
        public static WeaponStyle Build() => new()
        {
            weaponId = "hibari", name = "Lark's Prong", summary = "Catch and turn: take a high weapon in the prong to switch sides on the next thrust; low blows and grabs beat it.",
            grip = GripPose.OneHand, bladeLength = HibariMoves.BladeLength,
            moveMul = 1.04f, dashMul = 1.06f,
            parryPosture = 1.2f, parryStagger = 4,
            look = new WeaponLook("#5f86c9", "#e6f1ff", "#10142c"),
            buildMoves = katana => new HibariMoves((KatanaMoves)katana),
        };
    }
}
