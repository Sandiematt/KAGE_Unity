namespace Kage
{
    /// <summary>Nisshoku, the eclipse crescents: it is to win by alternating sun and moon. No trait is set yet, so it fights as the twin family does. The hooks are in docs/weapon-styles.md.</summary>
    public static class NisshokuStyle
    {
        public static WeaponStyle Build() => new()
        {
            weaponId = "nisshoku", name = "Totality", summary = "Moon and sun: the one stores a charge, the other spends it.",
            buildMoves = twin => new NisshokuMoves((TwinMoves)twin),
        };
    }
}
