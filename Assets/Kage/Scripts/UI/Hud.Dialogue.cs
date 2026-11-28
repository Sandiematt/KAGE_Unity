using Kage.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace Kage
{
    /// <summary>
    /// The dialogue box of a story scene (SAN-135), along the bottom of the HUD, in the JS-style kit of the prompt slip and the menus (paper,
    /// the red rule, Mincho and Cinzel type): Kage's portrait on the left and the other speaker's on the right, each in a lacquered frame;
    /// a name tab over the speaking side; the speaking portrait lit and the other dimmed; the line's text revealing quickly with its stage
    /// direction in italics above it; a continue marker once the line is out; the Next and Skip scene keys of the device used last. A video
    /// placeholder is a black card over the whole screen with its one-line caption. Drawn from <see cref="DialogueBoxView"/> each frame
    /// (<see cref="SetDialogue"/>); built on first use.
    /// </summary>
    public partial class Hud
    {
        public const float DialogueW = 1560f, DialogueH = 252f, DialoguePortraitW = 232f, DialoguePortraitH = 276f;

        sealed class DialogueSide
        {
            public RectTransform root;
            public CanvasGroup group;
            public RawImage portrait;
            public RadialGlow glow;
            public MachineArt machine;
            public ShapeGraphic shade;
            public string shownSpeaker;
            public float lit;
            public bool radio;
        }

        RectTransform _dlg, _dlgBox, _dlgTab, _dlgMarker, _video;
        CanvasGroup _dlgGroup, _videoGroup;
        Text _dlgName, _dlgText, _dlgDirection, _dlgHint, _videoCaption, _videoKicker, _videoHint;
        Image _videoBar;
        ShapeGraphic _dlgPlate;
        float _dlgPlateW;
        DialogueSide _dlgLeft, _dlgRight;
        float _dlgT, _dlgAlpha;
        DialogueBoxView? _dlgView;

        /// <summary>The dialogue box is on screen (a line or a document is up).</summary>
        public bool DialogueShowing => _dlg != null && _dlg.gameObject.activeSelf;
        /// <summary>The video placeholder card is on screen.</summary>
        public bool VideoCardShowing => _video != null && _video.gameObject.activeSelf;
        /// <summary>What the dialogue box shows now (null: no scene).</summary>
        public DialogueBoxView? DialogueView => _dlgView;

        static readonly Color Paper = new Color(0.925f, 0.898f, 0.827f, 0.97f);
        static readonly Color Ink = KMath.Hex("#1A1512");
        static readonly Color Lacquer = KMath.Hex("#120b0a");
        static readonly Color LacquerRed = KMath.Hex("#7a1c1c");
        /// <summary>A voice over the radio (SAN-136): its words in a dark radio green, its portrait washed in that green like a picture down a wire.</summary>
        static readonly Color RadioInk = KMath.Hex("#1F4A3F"), RadioTint = new Color(0.62f, 0.86f, 0.76f, 1f), RadioGlow = KMath.Hex("#4FD1A5");

        /// <summary>
        /// Shows the running scene's dialogue box (<paramref name="v"/>), or takes it off (null). <paramref name="portraits"/> gives each speaker's
        /// portrait (null: empty frames). Call every frame a scene runs.
        /// </summary>
        public void SetDialogue(DialogueBoxView? v, StoryPortraits portraits)
        {
            _dlgView = v;
            float dt = UiDeltaTime;
            SetDocument(v, dt);          // a clue's document (SAN-143) has its own panel; it stands in for the box
            if (v == null)
            {
                if (_dlg != null && _dlg.gameObject.activeSelf) _dlg.gameObject.SetActive(false);
                if (_video != null && _video.gameObject.activeSelf) _video.gameObject.SetActive(false);
                _dlgAlpha = 0f;
                return;
            }
            EnsureDialogue();
            var view = v.Value;
            bool video = view.kind == DialogueKind.Video;
            bool document = view.kind == DialogueKind.Document;
            _video.gameObject.SetActive(video);
            _dlg.gameObject.SetActive(!video && !document && view.kind != DialogueKind.Staging);
            if (document) _dlgAlpha = 0f;      // Kage's lines after it slide in afresh
            _dlgT += dt;
            if (video)
            {
                _videoCaption.text = view.caption ?? "";
                _videoHint.text = Cap(view.advanceKey) + "  SKIP";
                _videoBar.rectTransform.sizeDelta = new Vector2(900f * Mathf.Clamp01(view.videoProgress), 2f);
                _videoGroup.alpha = 1f;
                _dlgAlpha = 0f;
                return;
            }
            if (!_dlg.gameObject.activeSelf) return;
            _dlgAlpha = Mathf.MoveTowards(_dlgAlpha, 1f, dt / 0.18f);
            _dlgGroup.alpha = _dlgAlpha;
            _dlg.anchoredPosition = new Vector2(0f, 34f - 18f * (1f - KMath.Apply(Ease.OutCubic, _dlgAlpha)));

            ApplySide(_dlgLeft, view.leftSpeaker, view.leftLit, portraits, dt);
            ApplySide(_dlgRight, view.rightSpeaker, view.rightLit, portraits, dt);

            bool line = view.kind == DialogueKind.Line;
            _dlgTab.gameObject.SetActive(line);
            if (line)
            {
                _dlgName.text = (view.speakerName ?? "").ToUpperInvariant();
                float w = Mathf.Round(Mathf.Max(150f, _dlgName.preferredWidth + 64f));
                if (!Mathf.Approximately(w, _dlgPlateW))
                {
                    _dlgPlateW = w;
                    _dlgTab.sizeDelta = new Vector2(w, 44f);
                    _dlgPlate.rectTransform.sizeDelta = new Vector2(w, 44f);
                    _dlgPlate.Set(Ui.Chamfer(0, 0, w, 44, 8), Ink, Ink, Ink, false);
                }
                // over the speaking side, its foot over the red rule
                _dlgTab.anchoredPosition = view.speakerLeft ? new Vector2(DialoguePortraitW + 46f, 40f) : new Vector2(DialogueW - DialoguePortraitW - 46f - w, 40f);
            }
            _dlgDirection.text = line && view.direction != null ? view.direction : "";
            bool hasDirection = _dlgDirection.text.Length > 0;
            _dlgDirection.gameObject.SetActive(hasDirection);
            // a whisper breaks up: letters drop out as glitch gaps that flicker about eight times a second (SAN-139)
            _dlgText.supportRichText = true;
            _dlgText.text = !line ? "" : view.style == SpeakerTextStyle.Whisper ? WhisperText.Apply(view.Visible, Mathf.FloorToInt(_dlgT * 8f)) : view.Visible;
            _dlgText.color = view.style == SpeakerTextStyle.Whisper ? KMath.Hex("#5a2fb0") : view.style == SpeakerTextStyle.Recording ? KMath.Hex("#3a3046")
                : view.style == SpeakerTextStyle.Radio ? RadioInk : Ink;
            _dlgText.fontStyle = view.style == SpeakerTextStyle.Whisper ? FontStyle.Italic : FontStyle.Normal;
            // the direction above the line, as tall as it wraps; the line below it
            float dirH = hasDirection ? Mathf.Min(56f, _dlgDirection.preferredHeight) : 0f;
            float textTop = hasDirection ? 30f + dirH + 10f : 46f;
            _dlgText.rectTransform.anchoredPosition = new Vector2(DialoguePortraitW + 52f, -textTop);
            bool marker = line ? view.lineDone : view.kind == DialogueKind.Document;
            _dlgMarker.gameObject.SetActive(marker);
            if (marker) _dlgMarker.anchoredPosition = new Vector2(DialogueW - DialoguePortraitW - 70f, -(DialogueH - 62f) - 4f * Mathf.Abs(Mathf.Sin(_dlgT * 4f)));
            _dlgHint.text = Cap(view.advanceKey) + "  NEXT        " + Cap(view.skipKey) + "  SKIP SCENE";
        }

        static string Cap(string key) => string.IsNullOrEmpty(key) ? "" : "[ " + key.ToUpperInvariant() + " ]";

        void ApplySide(DialogueSide s, string speaker, bool lit, StoryPortraits portraits, float dt)
        {
            bool on = !string.IsNullOrEmpty(speaker);
            s.root.gameObject.SetActive(on);
            if (!on) { s.shownSpeaker = null; return; }
            if (s.shownSpeaker != speaker)
            {
                s.shownSpeaker = speaker;
                var tex = portraits != null ? portraits.Get(speaker) : null;
                s.portrait.texture = tex;
                s.portrait.color = tex != null ? Color.white : Color.clear;
                var machine = portraits != null ? portraits.MachineColour(speaker) : null;
                s.machine.Root.gameObject.SetActive(machine.HasValue);
                s.radio = portraits != null && portraits.IsRadio(speaker);
                if (machine.HasValue) { s.machine.SetTint(machine.Value); s.glow.color = Ui.A(machine.Value, 0.5f); }
                else s.glow.color = s.radio ? Ui.A(RadioGlow, 0.45f) : Ui.A(Ui.Acc, 0.42f);
                s.lit = lit ? 1f : 0f;
            }
            // a recording speaker is its machine, its waveform playing while it speaks
            if (s.machine.Root.gameObject.activeSelf) s.machine.Tick(_dlgT, lit ? 1f : 0.3f);
            s.lit = Mathf.MoveTowards(s.lit, lit ? 1f : 0f, dt / 0.15f);
            // lit: full colour, standing tall; dimmed: darker, a little smaller and lower
            s.group.alpha = 1f;
            s.shade.color = new Color(0.03f, 0.02f, 0.02f, 0.58f * (1f - s.lit));
            float k = Mathf.Lerp(0.93f, 1f, s.lit);
            s.root.localScale = new Vector3(k, k, 1f);
            if (s.portrait.texture != null) s.portrait.color = s.radio ? RadioTint : Color.white;
        }

        void EnsureDialogue()
        {
            if (_dlg != null) return;
            // ---- the box ----
            var go = new GameObject("Dialogue", typeof(RectTransform), typeof(CanvasGroup));
            go.transform.SetParent(_root, false);
            _dlg = (RectTransform)go.transform;
            _dlgGroup = go.GetComponent<CanvasGroup>();
            _dlgGroup.blocksRaycasts = false;
            _dlg.anchorMin = _dlg.anchorMax = new Vector2(0.5f, 0f);
            _dlg.pivot = new Vector2(0.5f, 0f);
            _dlg.sizeDelta = new Vector2(DialogueW, DialogueH);
            _dlg.anchoredPosition = new Vector2(0f, 34f);

            // a soft shadow under the paper, the paper, its red rule along the top and an ink hairline round it
            Ui.Glow(_dlg, DialogueW / 2f, DialogueH / 2f + 10f, DialogueW * 0.55f, new Color(0f, 0f, 0f, 0.5f), 2.2f).rectTransform.localScale = new Vector3(1f, 0.32f, 1f);
            _dlgBox = Ui.Node(_dlg, "Paper", 0, 0, DialogueW, DialogueH);
            var paper = _dlgBox.gameObject.AddComponent<GradRect>();
            paper.raycastTarget = false;
            paper.Set(false, new[] { Paper, Ui.Mix(Paper, KMath.Hex("#cfc3a6"), 0.55f) });
            Ui.Grad(_dlgBox, 0, 0, DialogueW, 22, Ui.A(Ink, 0.10f), Ui.A(Ink, 0f));
            Ui.Box(_dlgBox, 0, 0, DialogueW, 6, Ui.Acc, "RedRule");
            Ui.Box(_dlgBox, 0, 6, DialogueW, 1.5f, Ui.A(Ink, 0.55f), "RuleLine");
            Ui.Frame(_dlgBox, 0, 0, DialogueW, DialogueH, 1.5f, Ui.A(Ink, 0.6f));
            Ui.Box(_dlgBox, 0, DialogueH - 30, DialogueW, 30, Ink, "Foot");
            // the brush kanji 話 (speech) as a pale watermark in the text area's corner
            Ui.Label(_dlgBox, "話", UiFont.Brush, 150, Ui.A(Ink, 0.06f), DialogueW - DialoguePortraitW - 220f, 30, 200, 200, TextAnchor.MiddleCenter);

            _dlgDirection = Ui.Label(_dlgBox, "", UiFont.Body, 21, Ui.A(Ink, 0.72f), DialoguePortraitW + 52f, 30, DialogueW - 2 * DialoguePortraitW - 104f, 52, TextAnchor.UpperLeft, 0f, true);
            _dlgDirection.fontStyle = FontStyle.Italic;
            _dlgText = Ui.Label(_dlgBox, "", UiFont.Mincho, 29, Ink, DialoguePortraitW + 52f, 46, DialogueW - 2 * DialoguePortraitW - 120f, 130, TextAnchor.UpperLeft, 0f, true, 0.92f);
            // the continue marker: a small red brush triangle
            _dlgMarker = Ui.Node(_dlgBox, "Continue", 0, 0, 26, 20);
            var tri = _dlgMarker.gameObject.AddComponent<ShapeGraphic>();
            tri.raycastTarget = false;
            tri.Set(new[] { new Vector2(0, 0), new Vector2(26, 0), new Vector2(13, 20) }, Ui.Acc, Ui.Acc, Ui.Deep, false);

            // ---- the name tab: an ink plate with a red seal, over the speaking side ----
            _dlgTab = Ui.Node(_dlg, "NameTab", 0, 0, 200, 44);
            _dlgPlate = Ui.Shape(_dlgTab, 0, 0, 200, 44, Ui.Chamfer(0, 0, 200, 44, 8), Ink, Ink, Ink, false, "Plate");
            Ui.Box(_dlgTab, 13, 11, 9, 22, Ui.Acc, "Seal");
            Ui.Box(_dlgTab, 0, 42, 400, 2, Ui.A(Ui.Gold, 0f), "Pad");
            _dlgName = Ui.Label(_dlgTab, "", UiFont.Title, 23, Ui.Bone, 34, 0, 400, 44, TextAnchor.MiddleLeft, 3f);

            // ---- the portraits, standing on the box's two ends ----
            _dlgLeft = BuildSide("PortraitLeft", 18f);
            _dlgRight = BuildSide("PortraitRight", DialogueW - DialoguePortraitW - 18f);
            _dlgTab.SetAsLastSibling();

            // ---- the controls, small, in the box's ink foot ----
            _dlgHint = Ui.Label(_dlgBox, "", UiFont.Cond, 17, Ui.A(Ui.Bone, 0.78f), DialoguePortraitW + 52f, DialogueH - 30, DialogueW - 2 * DialoguePortraitW - 104f, 30, TextAnchor.MiddleRight, 2.4f);
            go.SetActive(false);

            // ---- the video placeholder: a black card with its caption ----
            var vgo = new GameObject("VideoCard", typeof(RectTransform), typeof(CanvasGroup));
            vgo.transform.SetParent(_root, false);
            _video = (RectTransform)vgo.transform;
            _videoGroup = vgo.GetComponent<CanvasGroup>();
            _videoGroup.blocksRaycasts = false;
            Stretch(_video);
            var black = MakeImage("Black", _video, Color.black);
            Stretch(black.rectTransform);
            var mid = Ui.Node(_video, "Mid", 0, 0, 1800, 200);
            mid.anchorMin = mid.anchorMax = new Vector2(0.5f, 0.5f);
            mid.pivot = new Vector2(0.5f, 0.5f);
            mid.anchoredPosition = Vector2.zero;
            _videoKicker = Ui.Label(mid, "VIDEO PLACEHOLDER", UiFont.Title, 18, Ui.A(Ui.Gold, 0.8f), 0, 20, 1800, 26, TextAnchor.MiddleCenter, 6f);
            _videoCaption = Ui.Label(mid, "", UiFont.Body, 30, Ui.A(Ui.Bone, 0.92f), 100, 66, 1600, 80, TextAnchor.UpperCenter, 0f, true);
            _videoCaption.fontStyle = FontStyle.Italic;
            Ui.Box(mid, 450, 160, 900, 2, Ui.A(Ui.Bone, 0.12f), "Track");
            _videoBar = Ui.Box(mid, 450, 160, 0, 2, Ui.A(Ui.Gold, 0.7f), "Bar");
            _videoHint = Ui.Label(_video, "", UiFont.Cond, 18, Ui.A(Ui.Bone, 0.55f), 0, 0, 600, 26, TextAnchor.MiddleRight, 2.4f);
            var hr = _videoHint.rectTransform;
            hr.anchorMin = hr.anchorMax = hr.pivot = new Vector2(1f, 0f);
            hr.anchoredPosition = new Vector2(-48f, 40f);
            vgo.SetActive(false);
        }

        /// <summary>A lacquered frame: a gold hairline, a black lacquer band, a red lacquer rim and the portrait on a dark glow inside.</summary>
        DialogueSide BuildSide(string name, float x)
        {
            var s = new DialogueSide();
            float w = DialoguePortraitW, h = DialoguePortraitH;
            s.root = Ui.Node(_dlg, name, x, DialogueH - h - 16f, w, h);
            s.root.pivot = new Vector2(0.5f, 0f);
            s.root.anchoredPosition = new Vector2(x + w / 2f, -(DialogueH - 16f));
            s.group = s.root.gameObject.AddComponent<CanvasGroup>();
            s.group.blocksRaycasts = false;
            var outer = Ui.Chamfer(0, 0, w, h, 14);
            Ui.Glow(s.root, w / 2f, h / 2f + 8f, w * 0.75f, new Color(0f, 0f, 0f, 0.55f), 2f);
            Ui.Shape(s.root, 0, 0, w, h, outer, KMath.Hex("#2a1715"), Lacquer, Lacquer, false, "Lacquer");
            Ui.Stroke(s.root, 0, 0, w, h, outer, 2f, Ui.A(Ui.Gold, 0.85f), 0f, "GoldHairline");
            float b = 12f;
            var inner = Ui.Chamfer(b, b, w - 2 * b, h - 2 * b, 9);
            Ui.Shape(s.root, 0, 0, w, h, inner, Ui.Sky1, Ui.Sky3, Ui.Sky3, false, "Inside");
            s.glow = Ui.Glow(s.root, w / 2f, h * 0.44f, w * 0.52f, Ui.A(Ui.Acc, 0.42f), 1.4f);
            // a recording speaker has no face: its machine and waveform stand here instead
            float mw = w - 2f * b - 16f;
            s.machine = MachineArt.Build(s.root, b + 8f, h * 0.5f - mw * 0.3f, mw, mw * 0.6f, Ui.Gold);
            s.machine.Root.gameObject.SetActive(false);
            var pic = Ui.Node(s.root, "Portrait", b + 3f, b + 3f, w - 2 * b - 6f, h - 2 * b - 6f);
            s.portrait = pic.gameObject.AddComponent<RawImage>();
            s.portrait.raycastTarget = false;
            s.portrait.color = Color.clear;
            Ui.Stroke(s.root, 0, 0, w, h, inner, 3f, LacquerRed, 0f, "RedRim");
            Ui.Stroke(s.root, 0, 0, w, h, Ui.Chamfer(b + 3f, b + 3f, w - 2 * b - 6f, h - 2 * b - 6f, 7), 1f, Ui.A(Ui.Gold, 0.35f), 0f, "InnerHairline");
            // a red seal on the frame's foot, the JS kit's mark
            Ui.Diamond(s.root, w / 2f, h - 6f, 12f, Ui.Acc, Ui.A(Ui.Gold, 0.9f), 1.5f);
            // the dimming of the side that listens: a dark wash over the whole frame
            s.shade = Ui.Shape(s.root, 0, 0, w, h, outer, Color.white, null, null, false, "Dim");
            s.shade.color = Color.clear;
            return s;
        }
    }
}
