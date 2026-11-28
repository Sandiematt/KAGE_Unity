using Kage.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace Kage
{
    /// <summary>
    /// A small recording machine with a cracked casing, two tape reels and a screen showing a flickering waveform (SAN-143): the broken
    /// recording's document, and the portrait of a recording speaker in the dialogue box (SAN-133: a machine and waveform in place of a face).
    /// The waveform's colour is the speaker's (violet for the broken recording, gold for Takashi's). Drawn from UI shapes in a <c>w</c> by
    /// <c>h</c> box; <see cref="Tick"/> animates the bars (<see cref="DocumentWave"/>) and the blinking light.
    /// </summary>
    public sealed class MachineArt
    {
        public const int BarCount = 30;

        public RectTransform Root { get; private set; }
        public Color Tint { get; private set; }

        readonly Image[] _bars = new Image[BarCount];
        float _barW, _barX0, _barStep, _screenMid, _screenH;
        RadialGlow _glow, _ledGlow;
        Image _led;
        PolyRing _screenRim, _casingRim;

        static readonly Color Iron = KMath.Hex("#2a2630"), IronDeep = KMath.Hex("#15121a"), IronLit = KMath.Hex("#4a4452"), Black = KMath.Hex("#06040a");

        public static MachineArt Build(Transform parent, float x, float y, float w, float h, Color tint)
        {
            var m = new MachineArt { Tint = tint };
            m.Root = Ui.Node(parent, "Machine", x, y, w, h);

            // the glow the waveform throws, and the table-top shadow
            m._glow = Ui.Glow(m.Root, w / 2f, h * 0.5f, w * 0.62f, Ui.A(tint, 0.26f), 1.8f);
            Ui.Box(m.Root, w * 0.07f, h * 0.935f, w * 0.86f, h * 0.045f, new Color(0f, 0f, 0f, 0.42f), "TableShadow");

            // the casing: chamfered iron with a lit top lip, a tinted hairline, two feet
            var body = Ui.Chamfer(w * 0.04f, h * 0.17f, w * 0.92f, h * 0.77f, w * 0.04f);
            Ui.Shape(m.Root, 0, 0, w, h, body, Iron, IronDeep, IronDeep, false, "Casing");
            Ui.Box(m.Root, w * 0.07f, h * 0.17f, w * 0.86f, Mathf.Max(2f, h * 0.012f), IronLit, "TopLip");
            m._casingRim = Ui.Stroke(m.Root, 0, 0, w, h, body, Mathf.Max(1.5f, h * 0.008f), Ui.A(tint, 0.45f), 0f, "CasingRim");
            Ui.Box(m.Root, w * 0.12f, h * 0.94f, w * 0.12f, h * 0.04f, IronDeep, "FootL");
            Ui.Box(m.Root, w * 0.76f, h * 0.94f, w * 0.12f, h * 0.04f, IronDeep, "FootR");

            // two tape reels on top, the tape sagging between them
            // a carrying handle over the top
            Ui.Line(m.Root, new[] { new Vector2(w * 0.16f, h * 0.18f), new Vector2(w * 0.18f, h * 0.075f), new Vector2(w * 0.66f, h * 0.075f), new Vector2(w * 0.68f, h * 0.18f) }, Mathf.Max(6f, h * 0.022f), IronLit);
            float r = h * 0.14f, cy = h * 0.40f;
            float reelA = w * 0.2f, reelB = w * 0.47f;
            foreach (float cx in new[] { reelA, reelB })
            {
                Ui.Disc(m.Root, cx, cy, r * 1.12f, Black);
                Ui.Disc(m.Root, cx, cy, r, IronLit);
                Ui.Disc(m.Root, cx, cy, r * 0.84f, KMath.Hex("#0d0b11"));
                for (int s = 0; s < 3; s++)
                {
                    float a = (s * 120f + (cx == reelA ? 12f : 48f)) * Mathf.Deg2Rad;
                    var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r * 0.78f;
                    Ui.Line(m.Root, new[] { new Vector2(cx, cy) - d, new Vector2(cx, cy) + d }, Mathf.Max(3f, h * 0.014f), Iron);
                }
                Ui.Disc(m.Root, cx, cy, r * 0.26f, IronLit);
                Ui.Disc(m.Root, cx, cy, r * 0.1f, Black);
            }
            Ui.Line(m.Root, new[] { new Vector2(reelA, cy + r), new Vector2(reelA + w * 0.07f, cy + r * 1.3f), new Vector2(reelB - w * 0.07f, cy + r * 1.3f), new Vector2(reelB, cy + r) }, Mathf.Max(2f, h * 0.008f), KMath.Hex("#4a3a2a"));

            // the speaker grille and two knobs on the right-hand panel
            float gx = w * 0.79f, gy = h * 0.37f, gr = h * 0.17f;
            Ui.Disc(m.Root, gx, gy, gr * 1.1f, Black);
            Ui.Disc(m.Root, gx, gy, gr, KMath.Hex("#1c1822"));
            for (int s = -2; s <= 2; s++)
                Ui.Box(m.Root, gx - gr * 0.72f * Mathf.Sqrt(1f - (s * 0.3f) * (s * 0.3f)), gy + s * gr * 0.3f - 2f, gr * 1.44f * Mathf.Sqrt(1f - (s * 0.3f) * (s * 0.3f)), 4f, Black, "Slot" + s);
            Ui.Disc(m.Root, w * 0.71f, h * 0.55f, h * 0.035f, IronLit);
            Ui.Disc(m.Root, w * 0.87f, h * 0.55f, h * 0.035f, IronLit);
            Ui.Disc(m.Root, w * 0.71f, h * 0.55f, h * 0.012f, Black);
            Ui.Disc(m.Root, w * 0.87f, h * 0.55f, h * 0.012f, Black);

            // the screen, with the waveform's bars
            float sx = w * 0.09f, sy = h * 0.64f, sw = w * 0.82f, sh = h * 0.22f;
            var screen = Ui.Chamfer(sx, sy, sw, sh, 5f);
            Ui.Shape(m.Root, 0, 0, w, h, screen, Black, KMath.Hex("#0b0812"), Black, false, "Screen");
            m._screenRim = Ui.Stroke(m.Root, 0, 0, w, h, screen, 2f, Ui.A(tint, 0.7f), 0f, "ScreenRim");
            m._screenMid = sy + sh / 2f;
            m._screenH = sh - 12f;
            float inner = sw - 20f;
            m._barStep = inner / BarCount;
            m._barW = m._barStep * 0.58f;
            m._barX0 = sx + 10f + (m._barStep - m._barW) / 2f;
            for (int i = 0; i < BarCount; i++)
                m._bars[i] = Ui.Box(m.Root, m._barX0 + i * m._barStep, m._screenMid - 2f, m._barW, 4f, tint, "Bar" + i);

            // the blinking light, and the crack that runs from the lip down to the screen
            m._ledGlow = Ui.Glow(m.Root, w * 0.64f, h * 0.27f, h * 0.08f, Ui.A(tint, 0.6f), 1.4f);
            m._led = Ui.Box(m.Root, w * 0.64f - 5f, h * 0.27f - 5f, 10f, 10f, tint, "Led");
            var crack = new[] { new Vector2(w * 0.60f, h * 0.17f), new Vector2(w * 0.575f, h * 0.27f), new Vector2(w * 0.61f, h * 0.36f), new Vector2(w * 0.565f, h * 0.47f), new Vector2(w * 0.60f, h * 0.55f), new Vector2(w * 0.57f, h * 0.65f), new Vector2(w * 0.585f, h * 0.74f) };
            Ui.Line(m.Root, crack, Mathf.Max(2.5f, h * 0.011f), Black);
            var lit = new Vector2[crack.Length];
            for (int i = 0; i < crack.Length; i++) lit[i] = crack[i] + new Vector2(2.5f, 0f);
            Ui.Line(m.Root, lit, 1.5f, Ui.A(IronLit, 0.7f));
            m.Tick(0f, 1f);
            return m;
        }

        /// <summary>Recolours the waveform, the screen rim, the light and the glow.</summary>
        public void SetTint(Color c)
        {
            if (Tint == c) return;
            Tint = c;
            _glow.color = Ui.A(c, 0.26f);
            _ledGlow.color = Ui.A(c, 0.6f);
            _screenRim.color = Ui.A(c, 0.7f);
            _casingRim.color = Ui.A(c, 0.45f);
            foreach (var b in _bars) b.color = c;
        }

        /// <summary>Animates the bars and the light at <paramref name="t"/> seconds; <paramref name="activity"/> 1 is a voice playing, 0 a quiet line.</summary>
        public void Tick(float t, float activity)
        {
            bool drop = DocumentWave.Dropout(t);
            for (int i = 0; i < BarCount; i++)
            {
                float hgt = Mathf.Max(3f, DocumentWave.Height(i, BarCount, t, activity) * _screenH);
                var rt = _bars[i].rectTransform;
                rt.anchoredPosition = new Vector2(_barX0 + i * _barStep, -(_screenMid - hgt / 2f));
                rt.sizeDelta = new Vector2(_barW, hgt);
                _bars[i].color = drop ? Ui.A(Tint, 0.35f) : Tint;
            }
            float blink = Mathf.Abs(Mathf.Sin(t * 3.4f));
            _led.color = Ui.A(Tint, drop ? 0.15f : 0.35f + 0.65f * blink);
            _ledGlow.color = Ui.A(Tint, (drop ? 0.1f : 0.25f + 0.4f * blink));
            _glow.color = Ui.A(Tint, drop ? 0.1f : 0.16f + 0.14f * activity);
        }
    }
}
