using System.Collections.Generic;

namespace Kage
{
    /// <summary>
    /// A weapon's own set over its family's, as every weapon of the second phase starts (docs/weapon-styles.md): each button is the family's until the
    /// weapon answers it in <see cref="Select"/>. A weapon's set takes the presses it has a move for, hands the rest on with <c>base.Select</c>, and adds its
    /// moves to <see cref="All"/>. What Kage does with any weapon (<see cref="KageArts"/>) comes through the family.
    /// </summary>
    public abstract class StyledMoves : MoveSet
    {
        readonly MoveSet _family;

        protected StyledMoves(MoveSet family)
        {
            _family = family;
            ShareBodyMoves(family);
            counterSlash = family.counterSlash;
        }

        public override MoveDef Select(Btn b, int fwd, int dy, bool air, Fighter self) => _family.Select(b, fwd, dy, air, self);
        public override MoveDef Ability(string abilityId) => _family.Ability(abilityId);
        public override MoveDef BareHanded(MoveDef m) => _family.BareHanded(m);
        public override IEnumerable<MoveDef> All => _family.All;
    }
}
