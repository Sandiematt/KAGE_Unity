namespace Kage
{
    /// <summary>
    /// Chained executions (Resources/Tuning/chain_execution.json, <see cref="ChainExecutions"/>): every window, distance and threshold of Kage's kill
    /// streak on mini-bosses. Frames are 60 a second, distances metres, speeds metres a second. When a blow lands is not here: that is the drawing's
    /// (SpriteSplices.Finishers.cs), and the windows are counted from it.
    /// </summary>
    [System.Serializable, TuningFile("chain_execution")]
    public class ChainExecutionTuning
    {
        /// <summary>Off: a mini-boss gets one of the four mixed finishers of hand and foot, as before the executions.</summary>
        public bool enabled = true;

        /// <summary>
        /// On: a mini-boss with no other near it dies by an execution too. Off: it gets the mixed finisher of hand and foot, two to three seconds that nobody takes for an ordinary blow, and
        /// the executions come where there is somebody to go on to (<see cref="ChainExecutions.Follows"/>).
        /// </summary>
        public bool openAlone = false;

        // ---- who can be next ----
        /// <summary>The Order's footmen and runners die in a chain too, and one may open it. Alone they fall at once, as they always did.</summary>
        public bool ordinaryFoes = true;
        /// <summary>How far from Kage the next mini-boss of the chain may stand.</summary>
        public float chainAcquireRange = 5.5f;
        /// <summary>
        /// The share of its health a foe may have left and still be the next of the chain: 1 is the full streak, one kill opens the rest (the owner, 2026-12-31); .03 is
        /// only those a finisher would take anyway (<see cref="Finishers.LowHealth"/>). The first of a chain always has to be nearly beaten.
        /// </summary>
        public float chainHealthThreshold = 1f;
        /// <summary>A mini-boss whose guard is broken can be the next whatever health it has.</summary>
        public bool chainGuardBroken = true;
        /// <summary>
        /// A mini-boss on the floor scrambles up after <see cref="CombatTuning.quickWakeFrames"/> while Kage is in a chain, not after the whole of its knockdown. Nobody who is down can be the
        /// next, and a wide cut puts two down at once: the second of them used to lie through the whole window of the first's kill.
        /// </summary>
        public bool fallenRiseSooner = true;

        // ---- the warp ----
        /// <summary>He is carried to the victim from <c>warpStart</c> for <c>warpFrames</c> frames, and longer where <c>maxWarpSpeed</c> asks for it.</summary>
        public int warpStart = 0, warpFrames = 10;
        public float maxWarpSpeed = 34f;
        /// <summary>A warp at least this long leaves his weapon's dash trail, or after-images.</summary>
        public float warpTrailFrom = .8f;
        /// <summary>The distance he stops at is measured from the drawing's own reach, and held between these.</summary>
        public float syncGapMin = .55f, syncGapMax = 1.6f;
        /// <summary>However far a drawing lunges, he comes no nearer than this.</summary>
        public float closeGap = .5f;
        /// <summary>How fast a victim that is not where the blow will be is drawn there, between the warp and the lethal blow.</summary>
        public float magnetSpeed = 5f;

        // ---- the chain's window, from the lethal blow ----
        /// <summary>An attack button from so many frames before the lethal blow to so many after it asks for the next link.</summary>
        public int inputLead = 10, inputTail = 12;
        /// <summary>The next link starts this many frames after the lethal blow at the earliest; one that goes through the victim takes <c>crossingDelay</c> longer.</summary>
        public int transitionDelay = 5, crossingDelay = 2;

        // ---- the way out ----
        /// <summary>Frames a victim reels when he lets it go before the lethal blow.</summary>
        public int unpinStagger = 18;
        /// <summary>A blow due within so many frames from a foe within so many metres is a threat: he may break off on any frame then.</summary>
        public int threatFrames = 16;
        public float threatRange = 2.8f;

        // ---- how it builds ----
        /// <summary>Each link plays so much faster than the one before, up to the most.</summary>
        public float tempoStep = .05f, tempoMax = 1.15f;
        public int woundHitstop = 3, lethalHitstop = 6, lethalHitstopPerLink = 1, lethalHitstopMax = 8;
        public float lethalShake = .2f, lethalPunch = .1f;
        /// <summary>The least the camera shows round him in a chain, metres.</summary>
        public float cameraHeight = 4.6f, cameraWidth = 5.2f;

        // ---- everybody else (EngagementManager) ----
        /// <summary>
        /// One foe at a time strikes at him in a chain, at least <c>bystanderGap</c> frames after the last, and none begins later than <c>bystanderLead</c>
        /// frames before a lethal blow: so what comes arrives where he can still guard or dodge out.
        /// </summary>
        public bool paceBystanders = true;
        public int bystanderGap = 50, bystanderLead = 6;
    }
}
