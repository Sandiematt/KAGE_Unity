namespace Kage
{
    /// <summary>Kurokiba, the bearded masakari: it is to win by breaking a retreat. No trait is set yet, so it fights as the cleaver family does. The hooks are in docs/weapon-styles.md.</summary>
    public static class KurokibaStyle
    {
        public static WeaponStyle Build() => new()
        {
            weaponId = "kurokiba", name = "Bearded Hook", summary = "Break a retreat: the outer edge chops, while the inside beard pulls a backing foe into punch range.",
            buildMoves = cleaver => new KurokibaMoves((CleaverMoves)cleaver),
        };
    }
}
