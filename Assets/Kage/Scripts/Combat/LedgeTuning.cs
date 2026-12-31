namespace Kage
{
    /// <summary>
    /// How foes behave in a climbing arena (Resources/Tuning/ledges.json, SAN-340). Frames are 60 a second, distances metres. "Easy" and "hard" are the two ends of
    /// the stage's AI level. Nothing here is read on a stage without ledges.
    /// </summary>
    [System.Serializable, TuningFile("ledges")]
    public class LedgeTuning
    {
        /// <summary>Frames until a foe takes in that Kage stands on another floor now. This is the first part of what a ledge is worth.</summary>
        public int noticeEasy = 28, noticeHard = 14;
        /// <summary>
        /// A foe who stays below comes up after all when nobody has been able to get at Kage for this many frames. Without it a wave of heavy foes alone would leave Kage a
        /// safe place on a high ledge. 0 = never.
        /// </summary>
        public int comesUpAfter = 360;
        /// <summary>Struck off a climb or a ledge he stays below for this long, twice and three times as long the next times.</summary>
        public int restAfterFall = 50;
        /// <summary>He gives up a way that has not brought him to the next floor in this many frames, and rests as after a fall.</summary>
        public int wayLimit = 300;
        /// <summary>Where a foe waits below, sideways from Kage: no nearer than this, one who throws no nearer than the second, and no further than the band beyond it.</summary>
        public float waitNear = 1.7f, throwerNear = 2.6f, waitBand = 1.3f;
        /// <summary>Frames between two blows struck up at a ledge: the least, and how many more at most.</summary>
        public int knockRest = 45, knockRestMore = 40;
        /// <summary>The chance that he meets a Kage who comes down on his floor with a blow. Rolled once for each fall.</summary>
        public float antiAirEasy = 0.35f, antiAirHard = 0.8f;
        /// <summary>Added to his guard rate against a blow from another floor.</summary>
        public float guardMore = 0.15f;
        /// <summary>Frames a ledge is out for when a foe has broken it (SAN-339).</summary>
        public int deckOut = 300;
        /// <summary>Frames between two things a foe throws up at a ledge: the least, and how many more at most.</summary>
        public int throwRest = 70, throwRestMore = 50;
        /// <summary>Metres to the side he goes for something to throw.</summary>
        public float fetches = 6f;
        /// <summary>Metres he keeps from the end of a ledge he fights on.</summary>
        public float edgeRoom = 0.3f;

        // ---- who hunts from above (LedgeWay.Hunts, SAN-350) ----
        /// <summary>His feet are out of Kage's reach this far over Kage's floor. After <see cref="huntAloft"/> frames of that he comes down, which takes him less than a second.</summary>
        public float huntReach = 1.2f;
        public int huntAloft = 115;
        /// <summary>Frames he fights below between two climbs: the least, and how many more at most.</summary>
        public int huntRest = 170, huntRestMore = 130;
        /// <summary>Frames he hangs at the height of Kage's head on the way up, and sits at the end of the ledge before he does anything.</summary>
        public int huntHangs = 24, huntSits = 20;
        /// <summary>Metres to the side he falls on Kage from, and the highest ledge over his floor he goes up to.</summary>
        public float huntFalls = 3.4f, huntHighest = 4.6f;
        /// <summary>He gives up a way up that has taken this many frames.</summary>
        public int huntLimit = 170;
    }
}
