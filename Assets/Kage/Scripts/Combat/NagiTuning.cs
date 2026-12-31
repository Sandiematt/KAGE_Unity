namespace Kage
{
    /// <summary>
    /// Nagi's rings and the hush (Resources/Tuning/nagi.json, SAN-345; docs/act3-sprite-moves/nagi.md). Metres, metres a second, and frames of the fight at 60 a second. Nothing here is read in any
    /// other fight.
    /// </summary>
    [System.Serializable, TuningFile("nagi")]
    public class NagiTuning
    {
        // ---- the hush
        /// <summary>How wide it is, how long it lies, and how long it is lifted before it can be laid again.</summary>
        public float hushWide = 6f;
        public int hushLies = 720, hushLifted = 360;
        /// <summary>How far its edge stays from the ends of the arena, and for how long the edge flickers before it lifts.</summary>
        public float hushFromWall = 0.3f;
        public int hushFlickers = 60;
        /// <summary>What is left of the effects and of the music for a Kage who stands in it. Menus and the HUD keep theirs.</summary>
        public float soundInHush = 0f, musicInHush = 0.22f;
        /// <summary>In it a held walk stays a walk: he runs only out of a dash or a double tap (<see cref="Fighter.walksSoftly"/>).</summary>
        public bool walkStaysWalk = true;

        // ---- the noise he makes, 0 to 100
        public float runs = 1.2f, dashes = 35f, lands = 20f, lightBlow = 18f, heavyBlow = 30f, strikesNagi = 12f, guards = 10f, shovedOff = 20f;
        /// <summary>After so many quiet frames it falls by so much a frame.</summary>
        public int quietFor = 20;
        public float fades = 1f;
        /// <summary>Over the first he is found, under the second lost, and lost for so many frames at least.</summary>
        public float found = 60f, lost = 25f;
        public int lostAtLeast = 45;
        /// <summary>The noise the phase opens with.</summary>
        public float atFirst = 45f;
        /// <summary>A blow on Nagi while he is lost does this much posture. Nagi is deaf for so long after a silent ring has been parried.</summary>
        public float lostPosture = 1.3f;
        public int deaf = 120;
        /// <summary>Lost, Nagi strikes so often at the last noise before listening, with so many frames between two blows at least and at most.</summary>
        public int lostBlows = 3, lostWaitFrom = 26, lostWaitTo = 52;
        /// <summary>Frames between being found and the next thing Nagi does.</summary>
        public int foundWait = 16;

        // ---- the rings
        public float lowSpeed = 5.2f, midSpeed = 6.2f, highSpeed = 5.6f, bellSpeed = 6f, backSpeed = 8f, noteSpeed = 7f;
        /// <summary>Nothing arrives for so many frames after a low ring (his jump lasts about 35), and after any other.</summary>
        public int afterLow = 40, afterOther = 24;
        /// <summary>What a ring he sends back does, and the share of the posture it takes: the first time, and the second.</summary>
        public int backDamage = 6;
        public float backPosture = 0.1667f, backTwicePosture = 0.3333f;
        /// <summary>How often The Answer meets a ring that comes back, and from how far away.</summary>
        public float answers = 0.4f, answersFrom = 3f;
        /// <summary>The One Note sent back: how long there is no hush after it.</summary>
        public int noHushAfterNote = 1200;
    }
}
