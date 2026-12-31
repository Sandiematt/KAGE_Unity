namespace Kage
{
    /// <summary>Ryūjin, the dragon trident: it is to win by catching a landing. No trait is set yet, so it fights as the spear family does. The hooks are in docs/weapon-styles.md.</summary>
    public static class RyujinStyle
    {
        public static WeaponStyle Build() => new()
        {
            weaponId = "ryujin", name = "Dragon Fork", summary = "Longest reach: catch a falling foe between the horns to link a grounded thrust; keep foes off the shaft.",
            buildMoves = spear => new RyujinMoves((SpearMoves)spear),
        };
    }
}
