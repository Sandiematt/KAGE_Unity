namespace Kage
{
    /// <summary>Tenkai, the rift greatblade: it is to win by choosing the second strike. No trait is set yet, so it fights as the tachi family does. The hooks are in docs/weapon-styles.md.</summary>
    public static class TenkaiStyle
    {
        public static WeaponStyle Build() => new()
        {
            weaponId = "tenkai", name = "Rift Edge", summary = "Heavy split steel: the overhead tears a rift behind, letting you cut that spot again or lunge straight through.",
            buildMoves = tachi => new TenkaiMoves((TachiMoves)tachi),
        };
    }
}
