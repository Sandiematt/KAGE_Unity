namespace Kage
{
    /// <summary>Shiranui, the twinblade staff: it is to win by reversing the spin. No trait is set yet, so it fights as the spear family does. The hooks are in docs/weapon-styles.md.</summary>
    public static class ShiranuiStyle
    {
        public static WeaponStyle Build() => new()
        {
            weaponId = "shiranui", name = "Ghost Lantern", summary = "A blade at each end: a front cut that lands opens a faster one from behind.",
            buildMoves = spear => new ShiranuiMoves((SpearMoves)spear),
        };
    }
}
