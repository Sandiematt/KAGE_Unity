namespace Kage
{
    /// <summary>Shiranui, the twinblade staff: every button is still the spear family's. Its own moves come here (docs/reference/final-act-weapons).</summary>
    public sealed class ShiranuiMoves : StyledMoves
    {
        readonly SpearMoves _family;

        public ShiranuiMoves(SpearMoves family) : base(family) => _family = family;

        public override MoveDef Select(Btn b, int fwd, int dy, bool air, Fighter self) => _family.Select(b, fwd, dy, air, self);
    }
}
