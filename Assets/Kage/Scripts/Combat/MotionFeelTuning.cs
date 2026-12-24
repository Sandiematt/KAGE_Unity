namespace Kage
{
    /// <summary>Presentation only. The combat pose, move clock and gait clock are independent of these switches.</summary>
    [System.Serializable, TuningFile("motionFeel")]
    public class MotionFeelTuning
    {
        public bool kineticChain = true;
        public bool stagger = true;
        public bool blockBrace = true;
        public bool dashPhases = true;
        public bool skidLean = true;
        public bool weaponCarry = true;
        public bool footsteps = true;
        public float walkVolume = .18f, runVolume = .32f;
        public float walkDust = .18f, runDust = .32f;
        public float heavyStepScale = 1.55f;

        public (string key, float volume, float dust) Footstep(bool run, bool heavy)
        {
            float scale = heavy ? heavyStepScale : 1f;
            return (heavy ? "move_heavy_step" : run ? "move_run_step" : "move_walk_step",
                (run ? runVolume : walkVolume) * scale, (run ? runDust : walkDust) * scale);
        }
    }
}
