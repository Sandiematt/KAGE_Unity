namespace Kage
{
    /// <summary>Kurokiba, the bearded masakari: it is to win by breaking a retreat. No trait is set yet, so it fights as the cleaver family does. The hooks are in docs/weapon-styles.md.</summary>
    public static class KurokibaStyle
    {
        public static WeaponStyle Build() => new()
        {
            weaponId = "kurokiba", name = "Boar's Tusk", summary = "A bearded axe: hook the foe that backs away and pull it a step closer.",
            buildMoves = cleaver => new KurokibaMoves((CleaverMoves)cleaver),
        };
    }
}
