namespace Kage
{
    /// <summary>
    /// Kannuki's Gate Lock (<see cref="KannukiStyle"/>): what primes it, beside the last-moment block every weapon may ask for (Fighter.Style.Hooks.cs), and what spends it. The window itself is
    /// <see cref="GateOpeningLeft"/>, for one use. A style without <see cref="WeaponStyle.openingString"/> and <see cref="WeaponStyle.anyBlockOpens"/> never comes here.
    /// </summary>
    public partial class Fighter
    {
        int _openingBlows;      // blows of the opening string that landed one after the other

        /// <summary>A blow of his landed on a foe: the opening string counts on, begins again or is broken, and its last blow primes the lock.</summary>
        void NoteOpeningString(string moveId)
        {
            var wanted = Style.openingString;
            _openingBlows = _openingBlows < wanted.Length && moveId == wanted[_openingBlows] ? _openingBlows + 1 : moveId == wanted[0] ? 1 : 0;
            if (_openingBlows < wanted.Length) return;
            _openingBlows = 0;
            NoteLastMomentBlock();
        }

        /// <summary>The cross guard caught a blow, which is as good as a guard.</summary>
        public void PrimeGate() => NoteLastMomentBlock();

        /// <summary>The Opened Gate begins: the lock is spent, whichever press or link played it.</summary>
        internal void SpendGate() => _lastMomentLeft = 0;
    }
}
