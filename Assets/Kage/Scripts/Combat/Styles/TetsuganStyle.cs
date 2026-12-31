namespace Kage
{
    /// <summary>Tetsugan, the basalt kanabo: it is to win by bracing against a rush. No trait is set yet, so it fights as the cleaver family does. The hooks are in docs/weapon-styles.md.</summary>
    public static class TetsuganStyle
    {
        public static WeaponStyle Build() => new()
        {
            weaponId = "tetsugan", name = "Stone Brace", summary = "Check the rush: pause early in the club's string to brace and shove chargers back, or risk the recovery.",
            buildMoves = cleaver => new TetsuganMoves((CleaverMoves)cleaver),
        };
    }
}
