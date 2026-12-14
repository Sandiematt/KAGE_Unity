namespace Kage
{
    [System.Serializable, TuningFile("fists")]
    public sealed class FistsTuning
    {
        public int lowTotal = 23, lowWind = 5, lowFrom = 7, lowTo = 11, lowDamage = 5, lowStun = 15;
        public int highTotal = 38, highWind = 12, highFrom = 18, highTo = 23, highDamage = 11, highStun = 24;
        public int riseTotal = 32, riseWind = 5, riseFrom = 7, riseTo = 13, riseDamage = 8, riseStun = 28, riseCancel = 16;
        public float reach = 0.14f, advance = 1.8f, push = 1.2f, lift = 6.6f, highPosture = 1.45f;
    }
}
