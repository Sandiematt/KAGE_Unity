using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Kage
{
    /// <summary>
    /// Takashi's torn note (SAN-143): a sheet of aged, creased paper with a hand-torn right edge and a corner gone, the letter in dark ink
    /// appearing line by line, and Takashi's gold seal pressed under the signature once it is written. The text is the document step's
    /// words: the last line (the signature, after the last line break) sits apart from the body, with the seal under it. Also the plain paper
    /// a clue kind with no art of its own yet is drawn on.
    /// </summary>
    public sealed class LetterDocument : DocumentArt
    {
        const float PaperW = 720f, PaperH = 640f, TextX = 66f, TextY = 58f, TextW = 560f;

        static readonly Color Ink = KMath.Hex("#2b1c12"), Gold = KMath.Hex("#c9a45c"), GoldLit = KMath.Hex("#e6cb86"), GoldDeep = KMath.Hex("#7d6638"), Stain = KMath.Hex("#6b4a22");

        Text _body, _signature;
        RectTransform _seal;
        CanvasGroup _sealGroup;
        string _laidOutFor;
        float _signatureY, _doneAt = -1f;

        public override Vector2 Size => new Vector2(800f, 690f);

        protected override void Build(RectTransform root)
        {
            var paper = Ui.Node(root, "Paper", 40f, 24f, PaperW, PaperH);
            paper.pivot = new Vector2(0.5f, 0.5f);
            paper.anchoredPosition = new Vector2(40f + PaperW / 2f, -(24f + PaperH / 2f));
            paper.localRotation = Quaternion.Euler(0f, 0f, 0.9f);

            // the sheet: straight top and left, the top right corner torn off, the right and bottom edges torn
            var outline = new List<Vector2> { new Vector2(0f, 0f) };
            outline.AddRange(TornEdge(new Vector2(0f, 0f), new Vector2(500f, 3f), 1.5f, 30f, 1));
            outline.AddRange(TornEdge(new Vector2(500f, 3f), new Vector2(PaperW, 104f), 7f, 17f, 2));
            outline.AddRange(TornEdge(new Vector2(PaperW, 104f), new Vector2(PaperW - 22f, PaperH), 9f, 15f, 3));
            outline.AddRange(TornEdge(new Vector2(PaperW - 22f, PaperH), new Vector2(0f, PaperH - 10f), 6f, 21f, 4));
            outline.AddRange(TornEdge(new Vector2(0f, PaperH - 10f), new Vector2(0f, 0f), 2f, 40f, 5));
            var pts = outline.ToArray();

            var shadow = new Vector2[pts.Length];
            for (int i = 0; i < pts.Length; i++) shadow[i] = pts[i] + new Vector2(10f, 14f);
            Ui.Shape(paper, 0, 0, PaperW + 20f, PaperH + 20f, shadow, new Color(0f, 0f, 0f, 0.42f), null, null, false, "Shadow");
            Ui.Shape(paper, 0, 0, PaperW, PaperH, pts, KMath.Hex("#e0d0a2"), KMath.Hex("#d1bc8b"), KMath.Hex("#bea270"), false, "Sheet");
            // age: stains, a coffee ring, the folds, a dark worn edge
            Ui.Glow(paper, 90f, 560f, 110f, Ui.A(Stain, 0.22f), 1.5f);
            Ui.Glow(paper, 640f, 330f, 120f, Ui.A(Stain, 0.2f), 1.6f);
            Ui.Glow(paper, 300f, 30f, 90f, Ui.A(Stain, 0.12f), 1.5f);
            Ui.Stroke(paper, 0, 0, PaperW, PaperH, Ui.Circle(150f, 545f, 44f, 36), 4f, Ui.A(Stain, 0.2f), 0f, "Ring");
            Ui.Box(paper, 4f, 214f, PaperW - 40f, 2f, new Color(1f, 0.98f, 0.88f, 0.3f), "FoldLight1");
            Ui.Box(paper, 4f, 216f, PaperW - 40f, 3f, new Color(0.25f, 0.15f, 0.05f, 0.14f), "FoldShade1");
            Ui.Box(paper, 4f, 428f, PaperW - 40f, 2f, new Color(1f, 0.98f, 0.88f, 0.26f), "FoldLight2");
            Ui.Box(paper, 4f, 430f, PaperW - 40f, 3f, new Color(0.25f, 0.15f, 0.05f, 0.12f), "FoldShade2");
            Ui.Stroke(paper, 0, 0, PaperW, PaperH, pts, 3f, Ui.A(KMath.Hex("#5e4826"), 0.55f), 0f, "WornEdge");
            // the letter's ink; text still to come is clear, so the lines never move
            _body = Ui.Label(paper, "", UiFont.Mincho, 25, Ink, TextX, TextY, TextW, 420f, TextAnchor.UpperLeft, 0f, true, 1.16f);
            _body.supportRichText = true;
            _signature = Ui.Label(paper, "", UiFont.Mincho, 29, Ink, TextX, 400f, TextW, 50f, TextAnchor.UpperRight, 0f, true);
            _signature.supportRichText = true;

            // Takashi's seal, pressed under the signature
            _seal = Ui.Node(paper, "Seal", 0f, 0f, 120f, 120f);
            _seal.pivot = new Vector2(0.5f, 0.5f);
            _sealGroup = _seal.gameObject.AddComponent<CanvasGroup>();
            BuildSeal(_seal);
            _seal.gameObject.SetActive(false);
        }

        /// <summary>A gold wax seal: a wobbling blob, a ring, a crest of eight rays round a diamond, a drip and a glint.</summary>
        static void BuildSeal(RectTransform s)
        {
            const float cx = 60f, cy = 60f;
            Ui.Glow(s, cx + 3f, cy + 6f, 62f, new Color(0f, 0f, 0f, 0.4f), 1.4f);
            var blob = new Vector2[28];
            for (int i = 0; i < blob.Length; i++)
            {
                float a = i / (float)blob.Length * Mathf.PI * 2f;
                float r = 46f + (DocumentArt.Hash(900 + i) - 0.5f) * 7f;
                blob[i] = new Vector2(cx + Mathf.Cos(a) * r, cy + Mathf.Sin(a) * r);
            }
            Ui.Shape(s, 0, 0, 120, 120, blob, GoldLit, Gold, GoldDeep, false, "Wax");
            Ui.Shape(s, 0, 0, 120, 120, new[] { new Vector2(cx - 18, cy + 42), new Vector2(cx - 6, cy + 42), new Vector2(cx - 8, cy + 58), new Vector2(cx - 15, cy + 60) }, Gold, GoldDeep, GoldDeep, false, "Drip");
            Ui.Stroke(s, 0, 0, 120, 120, Ui.Circle(cx, cy, 33f, 32), 3f, Ui.A(GoldDeep, 0.95f), 0f, "Ring");
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                Ui.Line(s, new[] { new Vector2(cx, cy) + d * 11f, new Vector2(cx, cy) + d * 26f }, 4f, GoldDeep);
            }
            Ui.Disc(s, cx, cy, 9f, GoldDeep);
            Ui.Disc(s, cx, cy, 4.5f, GoldLit);
            Ui.Line(s, new[] { new Vector2(cx - 30f, cy - 22f), new Vector2(cx - 22f, cy - 33f), new Vector2(cx - 10f, cy - 39f) }, 3f, Ui.A(Color.white, 0.55f));
        }

        public override void Apply(in DialogueBoxView v, float t)
        {
            string text = v.text ?? "";
            if (_laidOutFor != text) LayOut(text);
            int split = text.LastIndexOf('\n');
            string body = split >= 0 ? text.Substring(0, split) : text;
            string sig = split >= 0 ? text.Substring(split + 1) : "";
            int shown = Mathf.Clamp(v.shown, 0, text.Length);
            int bodyShown = Mathf.Min(shown, body.Length);
            int sigShown = Mathf.Clamp(shown - body.Length - 1, 0, sig.Length);
            _body.text = Revealed(body, bodyShown);
            _signature.text = Revealed(sig, sigShown);

            // the seal is pressed once the signature is written: it drops in, a little too big, and settles
            bool pressed = v.lineDone && sig.Length > 0;
            if (pressed && _doneAt < 0f) _doneAt = t;
            if (!pressed) _doneAt = -1f;
            _seal.gameObject.SetActive(pressed);
            if (pressed)
            {
                float k = Mathf.Clamp01((t - _doneAt) / 0.28f);
                float scale = Mathf.Lerp(1.5f, 1f, 1f - Mathf.Pow(1f - k, 3f));
                _seal.localScale = new Vector3(scale, scale, 1f);
                _seal.localRotation = Quaternion.Euler(0f, 0f, -9f);
                _sealGroup.alpha = k;
            }
        }

        void LayOut(string text)
        {
            _laidOutFor = text;
            int split = text.LastIndexOf('\n');
            string body = split >= 0 ? text.Substring(0, split) : text;
            _body.text = body;
            float bodyH = _body.preferredHeight;
            _signatureY = TextY + bodyH + 20f;
            Ui.Place(_signature.rectTransform, TextX, _signatureY, TextW, 50f);
            Ui.Place(_seal, PaperW - 130f, _signatureY + 128f, 120f, 120f);
            _doneAt = -1f;
        }
    }
}
