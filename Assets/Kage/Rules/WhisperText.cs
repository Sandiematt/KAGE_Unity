using System.Text;

namespace Kage.Rules
{
    /// <summary>
    /// The tutorial Hollow's text style (SAN-139, <see cref="SpeakerTextStyle.Whisper"/>): a broken whisper. A few letters of the line drop
    /// out as glitch gaps and the gaps move as time goes on, so the line flickers like a damaged recording but stays readable. Pure and
    /// deterministic: the same line and tick always give the same gaps; the HUD passes a tick that advances several times a second.
    /// </summary>
    public static class WhisperText
    {
        /// <summary>Roughly one letter in this many is gapped.</summary>
        const int OneIn = 9;

        /// <summary>Which characters of <paramref name="text"/> are gapped at <paramref name="tick"/>. Only letters drop out, and never two in a row.</summary>
        public static bool[] Gaps(string text, int tick)
        {
            text = text ?? "";
            var gaps = new bool[text.Length];
            if (tick < 0) return gaps;
            for (int i = 0; i < text.Length; i++)
            {
                if (!char.IsLetter(text[i]) || (i > 0 && gaps[i - 1])) continue;
                gaps[i] = Hash(i, tick) % OneIn == 0;
            }
            return gaps;
        }

        /// <summary>
        /// <paramref name="text"/> with its gapped letters made clear (rich text), so every letter keeps its place and the line doesn't reflow.
        /// A negative tick returns the line as it is.
        /// </summary>
        public static string Apply(string text, int tick)
        {
            if (string.IsNullOrEmpty(text) || tick < 0) return text ?? "";
            var gaps = Gaps(text, tick);
            var sb = new StringBuilder(text.Length + 24);
            for (int i = 0; i < text.Length; i++)
            {
                if (gaps[i]) sb.Append("<color=#00000000>").Append(text[i]).Append("</color>");
                else sb.Append(text[i]);
            }
            return sb.ToString();
        }

        static uint Hash(int index, int tick)
        {
            uint h = (uint)index * 2654435761u ^ (uint)tick * 40503u + 0x9E3779B9u;
            h ^= h >> 15; h *= 2246822519u; h ^= h >> 13; h *= 3266489917u; h ^= h >> 16;
            return h;
        }
    }
}
