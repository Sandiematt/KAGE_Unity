using System.Collections.Generic;
using System.Linq;

namespace Kage
{
    /// <summary>
    /// A foe's own move set (docs/foe-move-sets.md): his moves, the buttons the shared AI presses to play them, and the strings it plays.
    /// One subclass per foe in Combat/Foes, named by <see cref="CharacterDef.moveSet"/>. The weapon family still gives him his weapon, grip
    /// and stance; only the moves are his. Abilities stay in his Roster file.
    /// </summary>
    public abstract class FoeMoves : MoveSet
    {
        /// <summary>Takes the roll, the back hop, the get-ups and the throw from <paramref name="family"/>, by reference as every set does.</summary>
        protected FoeMoves(MoveSet family) => ShareBodyMoves(family);

        /// <summary>
        /// The moves he can play besides his abilities. The AI has to use every one that strikes (FoeMoveSetChecks). List
        /// <see cref="MoveSet.throwGrab"/> too if a button of his throws.
        /// </summary>
        public abstract IEnumerable<MoveDef> Own { get; }

        /// <summary>
        /// The strings the shared AI plays with these buttons (ADR-0014). The bands in <paramref name="tuning"/> give each its distance,
        /// weight and cooldown; a string no shared band suits may bring its own.
        /// </summary>
        internal abstract AttackPattern[] Book(AiTuning tuning);

        /// <summary>A boss's strings in a phase of his (0 = the first). By default he plays the same ones in every phase.</summary>
        internal virtual AttackPattern[] Book(AiTuning tuning, int phase) => Book(tuning);

        /// <summary>
        /// The button he answers one button pressed over and over with (<see cref="CharacterDef.oneButtonGuard"/>), for a foe with a stance of his
        /// own that turns such a string back. Null: he raises his guard.
        /// </summary>
        internal virtual PatternStep? OneButtonAnswer => null;

        public sealed override IEnumerable<MoveDef> All =>
            Own.Concat(new[] { throwGrab, throwWhiff, roll, backflip, getUp, getUpFront }).Distinct();
    }
}
