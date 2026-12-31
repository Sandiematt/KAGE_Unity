namespace Kage
{
    /// <summary>Tetsugan, the basalt kanabo: every button is still the cleaver family's. Its own moves come here (docs/reference/final-act-weapons).</summary>
    public sealed class TetsuganMoves : StyledMoves
    {
        readonly CleaverMoves _family;

        public TetsuganMoves(CleaverMoves family) : base(family) => _family = family;

        public override MoveDef Select(Btn b, int fwd, int dy, bool air, Fighter self) => _family.Select(b, fwd, dy, air, self);
    }
}
