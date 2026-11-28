using Kage.Rules;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// One kind of clue document, drawn as the object itself (SAN-143, GLOSSARY: clue). The HUD's document panel (<see cref="Hud"/>) builds the
    /// art for a clue's <see cref="ClueKind"/> once, shows it while that document is up and feeds it the dialogue box's view every frame:
    /// <see cref="DialogueBoxView.Visible"/> is the words revealed so far, <see cref="DialogueBoxView.documentColour"/> the waveform colour.
    /// <para>To add a kind: write a class like <see cref="PhotographDocument"/> and give <see cref="DocumentArts.Make"/> its case (the sword marks
    /// close-up and the burnt report are <see cref="SwordMarksDocument"/> and <see cref="ReportDocument"/>; Takashi's gold recording is the recording's art in the speaker's colour). The scene data needs nothing new: a document step
    /// names its clue, and the clue's kind comes from the stage table.</para>
    /// </summary>
    public abstract class DocumentArt
    {
        /// <summary>The document's root, centred in the panel; null until <see cref="BuildInto"/>.</summary>
        public RectTransform Root { get; private set; }

        /// <summary>The size of the object in HUD pixels (the HUD is 1600 by 900).</summary>
        public abstract Vector2 Size { get; }

        /// <summary>Builds the object under <paramref name="host"/>, centred.</summary>
        public void BuildInto(Transform host)
        {
            Root = Ui.Node(host, GetType().Name, 0f, 0f, Size.x, Size.y);
            Root.anchorMin = Root.anchorMax = Root.pivot = new Vector2(0.5f, 0.5f);
            Root.anchoredPosition = Vector2.zero;
            Build(Root);
        }

        protected abstract void Build(RectTransform root);

        /// <summary>Draws the document for this moment: <paramref name="t"/> seconds since it opened.</summary>
        public abstract void Apply(in DialogueBoxView view, float t);

        /// <summary>The same text with its not yet revealed part made clear, so the layout never reflows as the words come.</summary>
        protected static string Revealed(string text, int shown, string colourOfRest = "#00000000") =>
            string.IsNullOrEmpty(text) ? "" : text.Substring(0, Mathf.Clamp(shown, 0, text.Length)) + "<color=" + colourOfRest + ">" + text.Substring(Mathf.Clamp(shown, 0, text.Length)) + "</color>";

        /// <summary>A hand-torn line from <paramref name="a"/> to <paramref name="b"/>: jagged points <paramref name="step"/> px apart, off the line by up to <paramref name="amp"/>, the same every time for a <paramref name="seed"/>.</summary>
        public static Vector2[] TornEdge(Vector2 a, Vector2 b, float amp, float step, int seed)
        {
            float len = Vector2.Distance(a, b);
            int n = Mathf.Max(1, Mathf.RoundToInt(len / step));
            var d = (b - a) / len;
            var normal = new Vector2(-d.y, d.x);
            var pts = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                float k = i / (float)n;
                float jitter = (Hash(seed * 131 + i) - 0.5f) * 2f * amp;
                pts[i] = Vector2.Lerp(a, b, k) + normal * jitter;
            }
            return pts;
        }

        /// <summary>A repeatable number in 0..1 from an integer.</summary>
        public static float Hash(int i)
        {
            uint h = (uint)i * 2654435761u + 0x9E3779B9u;
            h ^= h >> 15; h *= 2246822519u; h ^= h >> 13; h *= 3266489917u; h ^= h >> 16;
            return (h & 0xFFFFFF) / (float)0x1000000;
        }
    }

    /// <summary>Which art draws which clue kind.</summary>
    public static class DocumentArts
    {
        /// <summary>
        /// The art for a clue of <paramref name="kind"/>. A kind with no art of its own yet (and a clue the road doesn't know) is drawn on plain
        /// aged paper, so a document is never blank.
        /// </summary>
        public static DocumentArt Make(ClueKind? kind)
        {
            switch (kind)
            {
                case ClueKind.Recording: return new RecordingDocument();
                case ClueKind.Photograph: return new PhotographDocument();
                case ClueKind.SwordMarks: return new SwordMarksDocument();
                case ClueKind.Report: return new ReportDocument();
                default: return new LetterDocument();
            }
        }
    }
}
