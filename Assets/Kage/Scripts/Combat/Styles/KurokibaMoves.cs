namespace Kage
{
    /// <summary>Kurokiba, the bearded masakari: every button is still the cleaver family's. Its own moves come here (docs/reference/final-act-weapons).</summary>
    public sealed class KurokibaMoves : StyledMoves
    {
        readonly CleaverMoves _family;

        public KurokibaMoves(CleaverMoves family) : base(family) => _family = family;

        public override MoveDef Select(Btn b, int fwd, int dy, bool air, Fighter self) => _family.Select(b, fwd, dy, air, self);
    }
}
