using Kage.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace Kage
{
    /// <summary>
    /// A recording's document (SAN-143): its small machine with the waveform flickering in the speaker's colour, and the recorded line typed
    /// out on a dark readout under it with glitch gaps (<see cref="WhisperText"/>: letters drop out and the gaps move, as on a damaged
    /// recording). The broken recording is violet; Takashi's recording in the archive (SAN-150) is gold, with the same art: the colour is the speaker's, by data alone.
    /// </summary>
    public sealed class RecordingDocument : DocumentArt
    {
        MachineArt _machine;
        Text _line;
        ShapeGraphic _plate;
        PolyRing _rim;
        Image _marker;
        static readonly Color DefaultTint = KMath.Hex("#9b6bff");

        public override Vector2 Size => new Vector2(1000f, 600f);

        /// <summary>The colour the waveform is drawn in now: the speaker's (violet for the broken recording, gold for Takashi's).</summary>
        public Color WaveformTint => _machine != null ? _machine.Tint : DefaultTint;

        protected override void Build(RectTransform root)
        {
            _machine = MachineArt.Build(root, 130f, 0f, 740f, 400f, DefaultTint);
            // the readout: a dark plate under the machine, the line in light type on it
            var plate = Ui.Chamfer(20f, 424f, 960f, 164f, 10f);
            _plate = Ui.Shape(root, 0, 0, 1000, 600, plate, KMath.Hex("#0b0812"), KMath.Hex("#120d1c"), KMath.Hex("#0b0812"), false, "Readout");
            _rim = Ui.Stroke(root, 0, 0, 1000, 600, plate, 2f, Ui.A(DefaultTint, 0.6f), 0f, "ReadoutRim");
            _marker = Ui.Box(root, 44f, 448f, 8f, 116f, DefaultTint, "ReadoutBar");
            _line = Ui.Label(root, "", UiFont.Mincho, 35, Color.white, 76f, 442f, 880f, 130f, TextAnchor.MiddleLeft, 0f, true, 1.1f);
            _line.supportRichText = true;
        }

        public override void Apply(in DialogueBoxView v, float t)
        {
            Color tint = ColorUtility.TryParseHtmlString(v.documentColour ?? "", out var c) ? c : DefaultTint;
            _machine.SetTint(tint);
            // the voice plays while its line is still coming; a finished line leaves a quiet murmur
            _machine.Tick(t, v.lineDone ? 0.45f : 1f);
            _rim.color = Ui.A(tint, 0.6f);
            _marker.color = tint;
            Color ink = Color.Lerp(tint, Color.white, 0.62f);
            _line.color = ink;
            // a long recording (Takashi's evacuation order) is set smaller, so it stays on the readout
            int len = v.text != null ? v.text.Length : 0;
            _line.fontSize = len <= 95 ? 35 : len <= 140 ? 30 : 27;
            int tick = Mathf.FloorToInt(t * 8f);
            string typed = WhisperText.Apply(v.Visible, tick);
            // a cursor while the line is still being typed; the part still to come is clear, so the line never reflows
            if (!v.lineDone && Mathf.FloorToInt(t * 3f) % 2 == 0) typed += "<color=#" + ColorUtility.ToHtmlStringRGB(tint) + ">_</color>";
            string rest = v.text != null ? v.text.Substring(Mathf.Clamp(v.shown, 0, v.text.Length)) : "";
            _line.text = typed + "<color=#00000000>" + rest + "</color>";
        }
    }
}
