namespace Kage
{
    /// <summary>
    /// What Nagi's hush (<see cref="NagiHush"/>) asks of a fighter. Both are off for everybody in every other fight.
    /// </summary>
    public partial class Fighter
    {
        /// <summary>
        /// A held walk never becomes a run by itself (<see cref="LocomotionTuning.runAfter"/>): he runs only out of a dash or a double tap. Set by <see cref="NagiHush"/> on every frame Kage stands in
        /// the hush, and taken back on the first he does not.
        /// </summary>
        public bool walksSoftly;

        /// <summary>Where this fighter thinks its target is, and so where it turns to: the last thing it heard. Null: it knows.</summary>
        internal float? believesFoeAt;

        /// <summary>The way to the target as far as this fighter knows, metres, to the right.</summary>
        float ToFoe => (believesFoeAt ?? opponent.Pos.x) - Pos.x;
    }
}
