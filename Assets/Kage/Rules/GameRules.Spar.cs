namespace Kage.Rules
{
    // The Interlude spar's rules (SAN-158; JS SPAR, Logic.fightFormat 'spar' and Logic.sparOutcome): one round on a clock, no knock-out,
    // and Takashi stops it when either brother's health falls to the threshold or the clock runs out. Nobody wins: the stage is cleared,
    // no win is recorded and nothing is paid (CompleteStage).
    public static partial class GameRules
    {
        /// <summary>Seconds on the spar's clock (JS <c>SPAR.timer</c>, 45).</summary>
        public static double SparTimer => JsTables.Spar.Timer;

        /// <summary>The health fraction either brother falls to before Takashi stops the spar (JS <c>SPAR.interruptAt</c>, 0.3).</summary>
        public static double SparInterruptAt => JsTables.Spar.InterruptAt;

        /// <summary>True for a spar stage (the Interlude's).</summary>
        public static bool IsSpar(string stageId) => Stage(stageId)?.Kind == StageKind.Spar;

        /// <summary>
        /// True once Takashi stops the spar (JS sparOutcome 'interrupted'): either brother's health, as a fraction of his maximum, at or below
        /// <see cref="SparInterruptAt"/>, or the fight time at <see cref="SparTimer"/>. A hair of tolerance, so a health held exactly at the
        /// threshold (the no-knock-out floor, in single precision) counts as reaching it.
        /// </summary>
        public static bool SparInterrupted(double kageHp, double remHp, double time)
        {
            const double eps = 1e-5;
            double at = SparInterruptAt + eps;
            return kageHp <= at || remHp <= at || time >= SparTimer - eps;
        }
    }
}
