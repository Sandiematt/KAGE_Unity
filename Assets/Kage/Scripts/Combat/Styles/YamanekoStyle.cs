namespace Kage
{
    /// <summary>Yamaneko, the wildcat claws: it is to win by chasing a launch. No trait is set yet, so it fights as the twin family does. The hooks are in docs/weapon-styles.md.</summary>
    public static class YamanekoStyle
    {
        public static WeaponStyle Build() => new()
        {
            weaponId = "yamaneko", name = "Wildcat Leap", summary = "Air chase: the shortest reach and fastest hands; a clean rising rake buys an extra air strike before landing.",
            buildMoves = twin => new YamanekoMoves((TwinMoves)twin),
        };
    }
}
