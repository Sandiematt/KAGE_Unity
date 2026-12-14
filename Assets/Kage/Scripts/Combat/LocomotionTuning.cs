namespace Kage
{
    /// <summary>Movement in metres and seconds. Timing fields use fighter frames unless marked as seconds.</summary>
    [System.Serializable, TuningFile("locomotion")]
    public class LocomotionTuning
    {
        public float walkFwd = 1.65f, walkBack = 1.3f, runSpeed = 4.6f;
        public float jumpX = 2.6f, airMaxX = 2.8f;
        public float dashSpeed = 9.5f, backDashSpeed = 7.5f, airDashSpeed = 8.2f;
        public float groundAccel = 16f, groundDecel = 22f, runAccel = 11f, skidDecel = 15f;
        public float runAfter = 0.42f;                    // seconds of forward walking before breaking into a run
        public float jumpV = 8.4f, airJumpV = 7.2f, jumpCut = 0.55f;
        public float gravity = 3.2f, riseGravity = 2.9f, apexGravity = 2.0f, fallGravity = 4.1f, maxFall = 14f;
        public float airAccel = 10f, airDrag = 1.2f;
        public int dashFrames = 13, backDashFrames = 15, airDashFrames = 14, dashCooldown = 16, backDashInvuln = 6;

        public float hangDecel = 45f, apexSpeed = 1.3f, airDashGravity = 0.6f;
        public float runBlendSpeed = 0.9f, runBlendRate = 5f, gaitThreshold = 0.05f;
        public float wallTolerance = 0.05f, groundHeight = 0.045f, groundRiseLimit = 0.1f;
        public float crowdRange = 0.95f, skidThreshold = 0.55f, reverseBraking = 1.3f, walkThreshold = 0.12f;
        public float airDashExit = 2.6f, dashExit = 1.2f, backDashExit = 0.5f;
        public int airDashFallFrames = 4, dashAttackFrame = 4, dashJumpFrame = 3, airDashLandFrame = 4, dashExitAirFrame = 10;
        public float dashInvulnSeconds = 0.5f;
        public int skidDashFrame = 3, skidLimit = 26;
        public float skidEndSpeed = 0.25f;
        public float jumpCarryMargin = 0.3f, jumpCarryLimit = 0.85f, airJumpRedirect = 0.9f, airJumpCarry = 0.6f;
        public int airActionFrame = 4, airLandFrame = 4;
        public float jumpCutMinSpeed = 2f, softImpact = 5f, hardImpact = 13f;
        public int softLandFrames = 4, hardLandFrames = 9, landCancelFrame = 2;
        public float runLandMargin = 0.4f, runLandCarry = 0.75f, landCarry = 0.4f, runLandDecel = 4f;

        // Inclusive distance between direction presses, measured in the player's advancing input polls.
        public bool gameFrameTaps = true;
        public int doubleTapFrames = 15;
        public float legacyTapSeconds = 0.26f;
    }
}
