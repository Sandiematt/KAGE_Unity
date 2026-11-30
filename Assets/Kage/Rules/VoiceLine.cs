using System.Text;

namespace Kage.Rules
{
    /// <summary>
    /// The clip id of a spoken line (story dialogue and fight lines, Tools/voice): the speaker's id and a 32-bit FNV-1a hash of the line's
    /// exact text, e.g. <c>raikon_1f3c9a07</c>. The clip lives at Resources/Audio/Voice/&lt;speaker&gt;/&lt;id&gt;. Rewording a line changes
    /// its id, so an old recording never plays under new words: the line is silent until it is voiced again. Tools/voice/cast.py computes
    /// the same id.
    /// </summary>
    public static class VoiceLine
    {
        public static string Key(string speaker, string text)
        {
            uint h = 2166136261u;
            foreach (byte b in Encoding.UTF8.GetBytes(text ?? ""))
            {
                h ^= b;
                h *= 16777619u;
            }
            return (speaker ?? "line") + "_" + h.ToString("x8");
        }

        /// <summary>The Resources path of a line's clip (no extension).</summary>
        public static string ResourcePath(string speaker, string text) => "Audio/Voice/" + (speaker ?? "line") + "/" + Key(speaker, text);
    }
}
