namespace Kage.Rules
{
    // The Interlude spar's rules (SAN-158). The JS game (SPAR, Logic.fightFormat 'spar' and Logic.sparOutcome) ran one round on a 45 s clock
    // and had Takashi stop it once either brother's health fell to 30 %. Here there is no clock and no early stop (the owner, 2026-12-30: fight
    // until their health is over), so the Timer and InterruptAt of JsTables.Spar, which is generated and keeps the JS numbers, are not used.
    // What follows is as before: nobody dies and nobody wins. The one with an empty bar goes down, Takashi calls them in, the stage is cleared,
    // no win is recorded and nothing is paid (CompleteStage). So that both halves last, the two have half again their JS health in Tuning/health.json.
    public static partial class GameRules
    {
        /// <summary>True for a spar stage (the Interlude's).</summary>
        public static bool IsSpar(string stageId) => Stage(stageId)?.Kind == StageKind.Spar;

        /// <summary>
        /// True once Takashi calls it: either brother, his health given as a fraction of its maximum, has none left. Both at once is the same call.
        /// </summary>
        public static bool SparInterrupted(double kageHp, double remHp) => kageHp <= 0 || remHp <= 0;
    }
}
