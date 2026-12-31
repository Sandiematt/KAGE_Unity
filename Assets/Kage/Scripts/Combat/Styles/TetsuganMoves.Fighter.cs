namespace Kage
{
    /// <summary>What Tetsugan's brace asks of the Weapon button (<see cref="TetsuganMoves"/>). The rush it answers is <see cref="StyleBraceStep"/>'s.</summary>
    public partial class Fighter
    {
        /// <summary>The swing is over, the stone is across him, and the button is still down: he stays there and calls the foe on.</summary>
        internal void StayBraced(MoveDef brace)
        {
            if (!HoldsWeapon) return;
            StartMove(brace);
            _moveTime = moveFrame = TetsuganMoves.BraceCarriedOn;
        }

        /// <summary>He has let go of the button: the stone comes down now, and he is open for as long as if he had waited it out.</summary>
        internal void LetBraceDown()
        {
            if (HoldsWeapon) return;
            _moveTime = moveFrame = TetsuganMoves.BraceOpens;
        }
    }
}
