namespace Kage
{
    /// <summary>Kannuki, the gatebolt tonfa: it is to win by punishing after a block. No trait is set yet, so it fights as the twin family does. The hooks are in docs/weapon-styles.md.</summary>
    public static class KannukiStyle
    {
        public static WeaponStyle Build() => new()
        {
            weaponId = "kannuki", name = "Gatebolt", summary = "Two batons folded along the forearms: guard at the last moment, then punish.",
            buildMoves = twin => new KannukiMoves((TwinMoves)twin),
        };
    }
}
