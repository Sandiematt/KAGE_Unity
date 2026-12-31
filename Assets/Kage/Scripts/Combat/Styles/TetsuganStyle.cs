namespace Kage
{
    /// <summary>Tetsugan, the basalt kanabo: it is to win by bracing against a rush. No trait is set yet, so it fights as the cleaver family does. The hooks are in docs/weapon-styles.md.</summary>
    public static class TetsuganStyle
    {
        public static WeaponStyle Build() => new()
        {
            weaponId = "tetsugan", name = "Last Watch", summary = "A stone club: stop a swing to brace, and shove back whoever runs into it.",
            buildMoves = cleaver => new TetsuganMoves((CleaverMoves)cleaver),
        };
    }
}
