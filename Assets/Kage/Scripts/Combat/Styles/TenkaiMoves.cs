namespace Kage
{
    /// <summary>Tenkai, the rift greatblade: every button is still the tachi family's. Its own moves come here (docs/reference/final-act-weapons).</summary>
    public sealed class TenkaiMoves : StyledMoves
    {
        readonly TachiMoves _family;

        public TenkaiMoves(TachiMoves family) : base(family) => _family = family;

        public override MoveDef Select(Btn b, int fwd, int dy, bool air, Fighter self) => _family.Select(b, fwd, dy, air, self);
    }
}
