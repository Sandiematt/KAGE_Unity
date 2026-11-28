using System;

namespace Kage.Rules
{
    /// <summary>
    /// The waveform of a recording (SAN-143, GLOSSARY: clue): the bars on its machine's screen, violet for the broken recording and gold for
    /// Takashi's. Deterministic in time, so a render and a test see the same bars. A damaged recording stutters: every so often the whole
    /// waveform drops out for a few frames.
    /// </summary>
    public static class DocumentWave
    {
        /// <summary>Dropouts happen on a grid of this many slots a second; about one slot in <see cref="DropoutOneIn"/> is silent.</summary>
        public const float SlotsPerSecond = 11f;
        public const int DropoutOneIn = 7;

        /// <summary>The height of bar <paramref name="i"/> of <paramref name="n"/> at <paramref name="t"/> seconds, 0.04 to 1, scaled by <paramref name="activity"/> (0 silent, 1 playing).</summary>
        public static float Height(int i, int n, float t, float activity)
        {
            activity = Math.Max(0f, Math.Min(1f, activity));
            if (Dropout(t)) return 0.04f;
            float along = n > 1 ? i / (float)(n - 1) : 0.5f;
            float envelope = 0.55f + 0.45f * (float)Math.Sin(along * Math.PI);          // taller in the middle, like a voice
            float a = Math.Abs((float)Math.Sin(t * 9.1f + i * 1.7f));
            float b = Math.Abs((float)Math.Sin(t * 4.3f + i * 0.61f + 1.3f));
            float h = activity * envelope * (0.22f + 0.78f * (0.6f * a + 0.4f * b));
            return Math.Max(0.04f, Math.Min(1f, h));
        }

        /// <summary>True while the damaged recording has dropped out.</summary>
        public static bool Dropout(float t)
        {
            int slot = (int)Math.Floor(t * SlotsPerSecond);
            uint h = (uint)slot * 2654435761u + 0x9E3779B9u;
            h ^= h >> 15; h *= 2246822519u; h ^= h >> 13;
            return h % DropoutOneIn == 0;
        }
    }
}
