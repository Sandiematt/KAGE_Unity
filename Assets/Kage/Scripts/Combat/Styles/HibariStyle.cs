namespace Kage
{
    /// <summary>Hibari, the jitte: it is to win by catching and redirecting. No trait is set yet, so it fights as the katana family does. The hooks are in docs/weapon-styles.md.</summary>
    public static class HibariStyle
    {
        public static WeaponStyle Build() => new()
        {
            weaponId = "hibari", name = "Broken Rhythm", summary = "A forked rod in one hand: catch a high cut and come out on the other side.",
            buildMoves = katana => new HibariMoves((KatanaMoves)katana),
        };
    }
}
