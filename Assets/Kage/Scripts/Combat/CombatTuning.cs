namespace Kage
{
    /// <summary>Combat-wide switches (Resources/Tuning/combat.json).</summary>
    [System.Serializable, TuningFile("combat")]
    public class CombatTuning
    {
        /// <summary>
        /// The legacy switch: true restores the old hit and push resolution until the owner signs off the
        /// physics pass: distance checks of each hit point against the opponent and the extra target,
        /// inside the attacker's own tick (SAN-65); the fight loop's manual push instead of push colliders,
        /// and knockback that ignores mass (SAN-68). Read when a fight is built.
        /// </summary>
        public bool legacyHitResolution;

        // Rage earned on a clean hit, before the fighter's Rage multiplier.
        public float rageDealtBase = 5f, rageDealtPerDamage = 0.6f;
        public float rageTakenBase = 3f, rageTakenPerDamage = 0.3f;

        // Wake on the first frame after the threshold. Any attack button allows the early kip-up.
        public int otgCap = 2, wakeFrames = 52, quickWakeFrames = 16;
        /// <summary>The longest hit-stop of one clean blow, whatever adds to it (a critical, a counter, a legendary weapon): tight, so a string keeps its beat.</summary>
        public int hitstopCap = 15;
        public float hitstunDecel = 11f, blockstunDecel = 9f, downDecel = 14f;
    }
}
