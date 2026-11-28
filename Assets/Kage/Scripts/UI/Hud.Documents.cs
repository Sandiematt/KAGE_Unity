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
