namespace Kage
{
    /// <summary>Nisshoku, the eclipse crescents: it is to win by alternating sun and moon. No trait is set yet, so it fights as the twin family does. The hooks are in docs/weapon-styles.md.</summary>
    public static class NisshokuStyle
    {
        public static WeaponStyle Build() => new()
        {
            weaponId = "nisshoku", name = "Wax and Wane", summary = "Alternate the pair: a moon hit stores a charge for a bouncing sun launch, or disengage to keep it.",
            buildMoves = twin => new NisshokuMoves((TwinMoves)twin),
        };
    }
}
