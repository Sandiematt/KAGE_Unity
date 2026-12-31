namespace Kage
{
    /// <summary>Yamaneko, the wildcat claws: every button is still the twin family's. Its own moves come here (docs/reference/final-act-weapons).</summary>
    public sealed class YamanekoMoves : StyledMoves
    {
        readonly TwinMoves _family;

        public YamanekoMoves(TwinMoves family) : base(family) => _family = family;

        public override MoveDef Select(Btn b, int fwd, int dy, bool air, Fighter self) => _family.Select(b, fwd, dy, air, self);
    }
}
