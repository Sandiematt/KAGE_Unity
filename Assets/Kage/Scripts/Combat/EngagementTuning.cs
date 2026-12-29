namespace Kage
{
    /// <summary>
    /// Group fights (Resources/Tuning/engagement.json, SAN-83): how many foes may attack at once, where the others
    /// wait and how they circle, and the "nearest in front" target rule. Distances are metres, times frames (60 a second).
    /// The JS numbers (STRETCH.maxEngaged, waitRing, AIController.waitTurn) are converted at 115 px a metre (ADR-0010).
    /// </summary>
    [System.Serializable, TuningFile("engagement")]
    public class EngagementTuning
    {
        /// <summary>Foes engaged (allowed to attack) at once. JS STRETCH.maxEngaged.</summary>
        public int maxAttackers = 2;
        public bool groupCoordination = true;
        public int attackGapFrames = 12;
        public int answerFrames = 90;
        public int pincerFrames = 48;
        /// <summary>
        /// An engaged foe that is not committed to an attack gives its place to a waiting foe this much nearer to their target.
        /// Large, so places don't change hands as foes shuffle; a foe knocked far away is replaced by one standing close.
        /// </summary>
        public float swapMargin = 1.5f;
        /// <summary>
        /// A mini-boss counts this much nearer when places are given out, metres: the waves name him last, so he comes in furthest off and used to spend
        /// the fight waiting behind the footmen he came with.
        /// </summary>
        public float miniBossLead = 2.5f;
        /// <summary>
        /// Who waits this many frames for a place takes it from a foe who has had his for at least <see cref="placeFrames"/> and has struck in them. One who has not struck yet
        /// keeps his for <see cref="strikeFrames"/>, as long as he is within <see cref="claimReach"/> metres. Four mini-bosses used to come, and two of them watched; at 90 and 70 frames
        /// a round of four still took six seconds, for each of the two struck twice before he gave way. Now it is a blow and the next one's turn.
        /// </summary>
        public int waitLimit = 45, placeFrames = 30, strikeFrames = 200;
        public float claimReach = 6f;
        /// <summary>
        /// Frames the foe who struck last leaves the turn to a partner who stands within <see cref="turnReach"/> metres of Kage and is free. Without it the
        /// turn went to whoever was spawned first, over and over.
        /// </summary>
        public int turnFrames = 50;
        public float turnReach = 2.6f;
        /// <summary>The same for one who throws or strikes with a chain: from here he can use a turn.</summary>
        public float rangedReach = 4.5f;
        /// <summary>
        /// A foe with a place who has not struck for this many frames is owed the turn: the others keep it for him until it has lain unused for
        /// <see cref="owedFrames"/>.
        /// </summary>
        public int owedAfter = 180, owedFrames = 100;

        /// <summary>How far from the target a waiting foe stays. JS waitRing 360 px.</summary>
        public float waitDistance = 3.1f;
        /// <summary>A waiting foe nearer than waitDistance minus this backs away. JS ring - 70 px.</summary>
        public float retreatInside = 0.6f;
        /// <summary>A waiting foe farther than waitDistance plus this walks in. JS ring + 90 px.</summary>
        public float approachBeyond = 0.8f;
        /// <summary>Frames a waiting foe walks in or backs away before it looks again.</summary>
        public int stepFrames = 8;
        /// <summary>Chance that a waiting foe at its distance circles (a walking step to one side) rather than holds. JS 0.4.</summary>
        public float circleChance = 0.4f;
        /// <summary>Length of one circling step, in frames (JS 0.2 to 0.4 s). Its walking speed is the foe's own.</summary>
        public int circleStepMin = 12, circleStepMax = 24;
        /// <summary>Length of a hold between circling steps, in frames (JS 0.22 to 0.5 s).</summary>
        public int holdMin = 13, holdMax = 30;

        /// <summary>
        /// The target rule: a fighter targets the opposing fighter with the lowest distance, where a fighter behind it counts
        /// this much farther. So it keeps to the nearest foe in front and turns only for a foe behind that is this much nearer
        /// (or when nobody is in front).
        /// </summary>
        public float behindPenalty = 1.5f;
        /// <summary>The current target counts this much nearer, so two foes at about the same distance don't swap every frame.</summary>
        public float stickiness = 0.25f;
        /// <summary>A "!" over a foe behind Kage as it starts an attack, so he knows to turn (Guard + Back) and parry it.</summary>
        public bool warnBackAttacks = true;
    }
}
