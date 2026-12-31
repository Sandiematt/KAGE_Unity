namespace Kage
{
    /// <summary>Ryūjin, the dragon trident: it is to win by catching a landing. No trait is set yet, so it fights as the spear family does. The hooks are in docs/weapon-styles.md.</summary>
    public static class RyujinStyle
    {
        public static WeaponStyle Build() => new()
        {
            weaponId = "ryujin", name = "Thunderhead", summary = "A long fork: catch a falling foe between the horns, then thrust.",
            buildMoves = spear => new RyujinMoves((SpearMoves)spear),
        };
    }
}
