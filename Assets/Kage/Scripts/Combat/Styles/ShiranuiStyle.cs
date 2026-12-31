namespace Kage
{
    /// <summary>Shiranui, the twinblade staff: it is to win by reversing the spin. No trait is set yet, so it fights as the spear family does. The hooks are in docs/weapon-styles.md.</summary>
    public static class ShiranuiStyle
    {
        public static WeaponStyle Build() => new()
        {
            weaponId = "shiranui", name = "Reverse Spin", summary = "Both ends live: a landed front cut opens a quicker reverse strike, or stop short to keep your distance.",
            buildMoves = spear => new ShiranuiMoves((SpearMoves)spear),
        };
    }
}
