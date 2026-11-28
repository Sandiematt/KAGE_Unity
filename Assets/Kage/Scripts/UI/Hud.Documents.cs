using System.Collections.Generic;
using Kage.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace Kage
{
    /// <summary>
    /// The clue document panel (SAN-143, GLOSSARY: clue): while a scene's document step is up, the screen dims and the document stands in the
    /// middle drawn as the object itself (<see cref="DocumentArt"/>: the broken recording's machine and waveform, the scratched photograph,
    /// Takashi's torn note), with the clue's label over it, the screenplay's description of it under it and the Next and Skip scene keys of
    /// the device used last. It replaces the dialogue box for as long as the document is up; Kage's lines follow in the box. Drawn from the
    /// dialogue box's view (<see cref="DialogueBoxView"/>, kind Document) by <see cref="SetDialogue"/>; each kind's art is built on first use.
    /// </summary>
    public partial class Hud
    {
        RectTransform _doc, _docHost;
        CanvasGroup _docGroup;
        Text _docKicker, _docCaption, _docHint;
        readonly Dictionary<string, DocumentArt> _docArts = new();
        DocumentArt _docArt;
        string _docOpen;
        float _docT, _docAlpha;

        /// <summary>A clue document is on screen.</summary>
        public bool DocumentShowing => _doc != null && _doc.gameObject.activeSelf;
        /// <summary>The art drawing the document on screen (SAN-150: tests and renders read what it has drawn); null when none shows.</summary>
        public DocumentArt DocumentArtShowing => DocumentShowing ? _docArt : null;
        /// <summary>What the document on screen is drawn as; null when none shows or its clue has no kind.</summary>
        public ClueKind? DocumentKind => DocumentShowing ? _docKind : null;
        ClueKind? _docKind;

        void SetDocument(DialogueBoxView? v, float dt)
        {
            if (v == null || v.Value.kind != DialogueKind.Document)
            {
                if (_doc != null && _doc.gameObject.activeSelf) _doc.gameObject.SetActive(false);
                _docOpen = null;
                return;
            }
            var view = v.Value;
            EnsureDocument();
            string key = view.sceneId + "/" + view.clue;
            if (key != _docOpen)
            {
                // a new document opens: it fades in on the dimmed screen and its words start from the beginning
                _docOpen = key;
                _docT = 0f;
                _docAlpha = 0f;
                if (_docArt != null) _docArt.Root.gameObject.SetActive(false);
                string artKey = view.clueKind.HasValue ? view.clueKind.Value.ToString() : "plain";
                if (!_docArts.TryGetValue(artKey, out _docArt))
                {
                    _docArt = DocumentArts.Make(view.clueKind);
                    _docArt.BuildInto(_docHost);
                    _docArts[artKey] = _docArt;
                }
                _docArt.Root.gameObject.SetActive(true);
                _docKind = view.clueKind;
                _docKicker.text = (view.clueLabel ?? "").ToUpperInvariant();
                _docCaption.text = view.direction ?? "";
            }
            _doc.gameObject.SetActive(true);
            _docT += dt;
            _docAlpha = Mathf.MoveTowards(_docAlpha, 1f, dt / 0.22f);
            float ease = KMath.Apply(Ease.OutCubic, _docAlpha);
            _docGroup.alpha = _docAlpha;
            _docHost.anchoredPosition = new Vector2(0f, 24f - 16f * (1f - ease));
            _docHost.localScale = Vector3.one * Mathf.Lerp(0.95f, 1f, ease);
            _docArt.Apply(view, _docT);
            _docHint.text = Cap(view.advanceKey) + (view.lineDone ? "  CLOSE" : "  FINISH") + "        " + Cap(view.skipKey) + "  SKIP SCENE";
        }

        // ---------------- the prompt over a clue ----------------

        RectTransform _clueHint;
        CanvasGroup _clueHintGroup;
        Text _clueHintText;
        ShapeGraphic _clueHintPlate;
        PolyRing _clueHintRim;
        string _clueHintLabel;
        Vector2 _clueHintWorld;
        float _clueHintAlpha, _clueHintW, _clueHintT;

        /// <summary>The clue prompt on screen, or null: the label the player reads over the clue he is walking up to.</summary>
        public string ClueHintShowing => _clueHint != null && _clueHint.gameObject.activeSelf ? _clueHintLabel : null;

        /// <summary>
        /// The prompt over a clue (SAN-143): a small ink plate with a gold diamond and the clue's label, floating over <paramref name="world"/>.
        /// Call it every frame on a road; a null or empty <paramref name="label"/> fades it out.
        /// </summary>
        public void SetClueHint(string label, Vector2 world)
        {
            float dt = UiDeltaTime;
            bool on = !string.IsNullOrEmpty(label);
            if (on) { _clueHintLabel = label; _clueHintWorld = world; }
            _clueHintAlpha = Mathf.MoveTowards(_clueHintAlpha, on ? 1f : 0f, dt / 0.2f);
            if (_clueHintAlpha <= 0f)
            {
                if (_clueHint != null && _clueHint.gameObject.activeSelf) _clueHint.gameObject.SetActive(false);
                return;
            }
            if (_clueHint == null) BuildClueHint();
            if (!_clueHint.gameObject.activeSelf) _clueHint.gameObject.SetActive(true);
            _clueHintT += dt;
            _clueHintText.text = _clueHintLabel.ToUpperInvariant();
            float w = Mathf.Round(Mathf.Max(160f, _clueHintText.preferredWidth + _clueHintLabel.Length * 2.5f + 64f));
            if (!Mathf.Approximately(w, _clueHintW))
            {
                _clueHintW = w;
                _clueHint.sizeDelta = new Vector2(w, 40f);
                _clueHintPlate.rectTransform.sizeDelta = new Vector2(w, 40f);
                _clueHintPlate.Set(Ui.Chamfer(0, 0, w, 40, 7), Ink, Ink, Ink, false);
                _clueHintRim.Set(Ui.Chamfer(0, 0, w, 40, 7), 0f, 1.5f);
                _clueHintRim.rectTransform.sizeDelta = new Vector2(w, 40f);
                _clueHintText.rectTransform.sizeDelta = new Vector2(w - 50f, 40f);
            }
            _clueHintGroup.alpha = _clueHintAlpha;
            if (_cam == null) return;
            // by the camera's viewport, so the plate follows the clue whatever the screen's size
            Vector3 vp = _cam.WorldToViewportPoint(_clueHintWorld);
            var rect = _root.rect;
            var lp = new Vector2(rect.xMin + vp.x * rect.width, rect.yMin + vp.y * rect.height);
            float x = Mathf.Clamp(lp.x, rect.xMin + 24f + w / 2f, rect.xMax - 24f - w / 2f);
            _clueHint.anchorMin = _clueHint.anchorMax = new Vector2(0.5f, 0.5f);
            _clueHint.anchoredPosition = new Vector2(x, lp.y + 8f + 3f * Mathf.Sin(_clueHintT * 3f));
        }

        void BuildClueHint()
        {
            var go = new GameObject("ClueHint", typeof(RectTransform), typeof(CanvasGroup));
            go.transform.SetParent(_root, false);
            _clueHint = (RectTransform)go.transform;
            _clueHintGroup = go.GetComponent<CanvasGroup>();
            _clueHintGroup.blocksRaycasts = false;
            _clueHint.pivot = new Vector2(0.5f, 0f);
            _clueHint.sizeDelta = new Vector2(200f, 40f);
            _clueHintPlate = Ui.Shape(_clueHint, 0, 0, 200, 40, Ui.Chamfer(0, 0, 200, 40, 7), Ink, Ink, Ink, false, "Plate");
            _clueHintRim = Ui.Stroke(_clueHint, 0, 0, 200, 40, Ui.Chamfer(0, 0, 200, 40, 7), 1.5f, Ui.A(Ui.Gold, 0.8f), 0f, "GoldHairline");
            Ui.Diamond(_clueHint, 20f, 20f, 9f, Ui.Acc, Ui.A(Ui.Gold, 0.9f), 1.5f);
            _clueHintText = Ui.Label(_clueHint, "", UiFont.Title, 17, Ui.Bone, 38, 0, 150, 40, TextAnchor.MiddleLeft, 2.5f);
            go.SetActive(false);
        }

        void EnsureDocument()
        {
            if (_doc != null) return;
            var go = new GameObject("Document", typeof(RectTransform), typeof(CanvasGroup));
            go.transform.SetParent(_root, false);
            _doc = (RectTransform)go.transform;
            _docGroup = go.GetComponent<CanvasGroup>();
            _docGroup.blocksRaycasts = false;
            Stretch(_doc);
            // the screen dims behind the object, darker at the edges
            var dim = MakeImage("Dim", _doc, new Color(0.02f, 0.015f, 0.02f, 0.72f));
            Stretch(dim.rectTransform);

            _docHost = Ui.Node(_doc, "Object", 0, 0, 10, 10);
            _docHost.anchorMin = _docHost.anchorMax = _docHost.pivot = new Vector2(0.5f, 0.5f);
            _docHost.anchoredPosition = new Vector2(0f, 24f);

            // the clue's label, in the kit's gold caps over the object; the screenplay's description under it
            _docKicker = Ui.Label(_doc, "", UiFont.Title, 22, Ui.A(Ui.Gold, 0.9f), 0, 0, 900, 30, TextAnchor.MiddleCenter, 7f);
            var kr = _docKicker.rectTransform;
            kr.anchorMin = kr.anchorMax = kr.pivot = new Vector2(0.5f, 1f);
            kr.anchoredPosition = new Vector2(0f, -34f);
            _docCaption = Ui.Label(_doc, "", UiFont.Body, 22, Ui.A(Ui.Bone, 0.82f), 0, 0, 1180, 70, TextAnchor.UpperCenter, 0f, true, 1.05f);
            _docCaption.fontStyle = FontStyle.Italic;
            var cr = _docCaption.rectTransform;
            cr.anchorMin = cr.anchorMax = cr.pivot = new Vector2(0.5f, 0f);
            cr.anchoredPosition = new Vector2(0f, 74f);
            _docHint = Ui.Label(_doc, "", UiFont.Cond, 18, Ui.A(Ui.Bone, 0.6f), 0, 0, 900, 26, TextAnchor.MiddleCenter, 2.4f);
            var hr = _docHint.rectTransform;
            hr.anchorMin = hr.anchorMax = hr.pivot = new Vector2(0.5f, 0f);
            hr.anchoredPosition = new Vector2(0f, 30f);
            go.SetActive(false);
        }
    }
}
