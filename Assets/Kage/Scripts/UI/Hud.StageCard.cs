using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Kage
{
    /// <summary>What a tutorial prompt says (SAN-96): the verb, the keys or buttons, the hint and how it is drawn.</summary>
    public struct PromptView
    {
        public string verb, hint;
        public string[] keys;
        /// <summary>Separator between two key caps; null or empty defaults to "/".</summary>
        public string keySep;
        /// <summary>0..1: fades in over the first frames; fades out after being done.</summary>
        public float alpha;
        /// <summary>The prompt is done: gold, crossed out and floating up by <see cref="rise"/> pixels.</summary>
        public bool done;
        public float rise;
    }

    /// <summary>
    /// The stage title card and the tutorial prompt slip (SAN-96), two small pieces of HUD a stretch needs. Both are built on first use, so
    /// a fight that never shows one carries nothing extra.
    /// <para><b>Title card</b> (<see cref="TitleCard"/>): the plain card that opens a stage in place of story scenes: a dark band across the
    /// middle of the screen with the chapter and kind in small gold capitals, the stage name below and a gold rule, fading in and out
    /// (the flow's <c>StageHudPanel</c> draws the same card for the campaign).</para>
    /// <para><b>Prompt slip</b> (<see cref="SetPrompt"/>): the JS tutorial prompt: a paper slip with a red seal, the verb, the keys as
    /// key caps and the hint, drifting above Kage; a done prompt turns gold, is crossed out and floats away.</para>
    /// </summary>
    public partial class Hud
    {
        // ---------------- title card ----------------
        RectTransform _card;
        CanvasGroup _cardGroup;
        Text _cardKicker, _cardName, _cardSub;
        float _cardT = 99f, _cardDur = 1f;

        /// <summary>The title card is on screen.</summary>
        public bool TitleCardShowing => _cardT < _cardDur;
        public string TitleCardName => _cardName != null ? _cardName.text : null;
        public string TitleCardKicker => _cardKicker != null ? _cardKicker.text : null;
        /// <summary>The card's opacity now, 0..1.</summary>
        public float TitleCardAlpha => _cardGroup != null && TitleCardShowing ? _cardGroup.alpha : 0f;

        /// <summary>Inset for campaign duel titles. Road titles have no single opponent.</summary>
        internal static void StageOpponent(RectTransform band, string opponent, Text title)
        {
            if (string.IsNullOrEmpty(opponent)) return;
            var face = PortraitCards.Find(CharacterCatalog.Get(opponent));
            if (face == null) return;
            const float side = 136f;
            var pic = Ui.Node(band, "Opponent", 86f, 52f, side, side).gameObject.AddComponent<RawImage>();
            pic.raycastTarget = false;
            PortraitCards.Bind(pic, face);
            Ui.Frame(band, 86f, 52f, side, side, 1.5f, Ui.Gold);
            // Reserve the same space on both sides to keep the stage name centered.
            title.rectTransform.sizeDelta = new Vector2(1100f, 84f);
            title.rectTransform.anchoredPosition = new Vector2(250f, -88f);
            title.resizeTextForBestFit = true;
            title.resizeTextMinSize = 32;
            title.resizeTextMaxSize = 64;
        }

        void EnsureCard()
        {
            if (_card != null) return;
            var go = new GameObject("TitleCard", typeof(RectTransform), typeof(CanvasGroup));
            go.transform.SetParent(_root, false);
            _card = (RectTransform)go.transform;
            _cardGroup = go.GetComponent<CanvasGroup>();
            _cardGroup.blocksRaycasts = false;
            Place(_card, new Vector2(0.5f, 0.5f), new Vector2(0f, 60f), new Vector2(2400f, 300f));
            var bg = MakeImage("Bg", _card, Ui.PanelA(.98f));
            Stretch(bg.rectTransform);
            var topLine = MakeImage("TopLine", _card, KMath.Hex("#C9A45C").WithA(0.45f));
            Place(topLine.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -2f), new Vector2(1500f, 2f));
            var botLine = MakeImage("BotLine", _card, KMath.Hex("#C9A45C").WithA(0.45f));
            Place(botLine.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 2f), new Vector2(1500f, 2f));
            _cardKicker = MakeText("Kicker", _card, 26, TextAnchor.MiddleCenter, KMath.Hex("#C9A45C"), new Vector2(0.5f, 0.5f), new Vector2(0f, 82f), new Vector2(1400f, 36f), true);
            _cardKicker.font = Ui.FontOf(UiFont.Title);
            _cardName = MakeText("Name", _card, 92, TextAnchor.MiddleCenter, KMath.Hex("#ECE5D3"), new Vector2(0.5f, 0.5f), new Vector2(0f, 8f), new Vector2(1800f, 120f), false);
            _cardName.font = Ui.FontOf(UiFont.Mincho);
            _cardSub = MakeText("Sub", _card, 26, TextAnchor.MiddleCenter, new Color(0.93f, 0.9f, 0.83f, 0.75f), new Vector2(0.5f, 0.5f), new Vector2(0f, -66f), new Vector2(1400f, 40f), false);
            _cardSub.font = Ui.FontOf(UiFont.Body);
            var rule = MakeImage("Rule", _card, KMath.Hex("#C9A45C"));
            Place(rule.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -108f), new Vector2(220f, 3f));
            go.SetActive(false);
        }

        /// <summary>
        /// The plain title card at the start of a stage: <paramref name="kicker"/> (the chapter and kind, shown in capitals), the stage
        /// <paramref name="name"/> and an optional <paramref name="subtitle"/>, on screen for <paramref name="seconds"/> in all, fading
        /// in over a quarter of a second and out over the last third. On unscaled time.
        /// </summary>
        public void TitleCard(string kicker, string name, string subtitle, float seconds)
        {
            EnsureCard();
            _cardKicker.text = (kicker ?? "").ToUpperInvariant();
            _cardName.text = name ?? "";
            _cardSub.text = subtitle ?? "";
            _cardT = 0f;
            _cardDur = Mathf.Max(0.5f, seconds);
            _card.gameObject.SetActive(true);
            TickTitleCard(0f);
        }

        /// <summary>Takes the title card off at once.</summary>
        public void HideTitleCard()
        {
            _cardT = _cardDur;
            if (_card != null) _card.gameObject.SetActive(false);
        }

        void TickTitleCard(float dt)
        {
            if (_card == null) return;
            if (_cardT >= _cardDur) { if (_card.gameObject.activeSelf) _card.gameObject.SetActive(false); return; }
            _cardT += dt;
            float a = Mathf.Clamp01(_cardT / 0.25f) * Mathf.Clamp01((_cardDur - _cardT) / 0.35f);
            _cardGroup.alpha = a;
            if (_cardT >= _cardDur) _card.gameObject.SetActive(false);
        }

        // ---------------- tutorial prompt slip ----------------
        const int MaxSlipCaps = 3;

        sealed class Slip
        {
            public RectTransform root;
            public CanvasGroup group;
            public Image paper, strike;
            public Text verb, hint;
            public readonly Image[] capBg = new Image[MaxSlipCaps];
            public readonly Text[] capText = new Text[MaxSlipCaps];
            public readonly Text[] slash = new Text[MaxSlipCaps - 1];
        }

        Slip _slipNow, _slipDone;
        Vector2 _slipWorld, _doneWorld;
        float _slipX = float.NaN;
        PromptView _viewNow, _viewDone;
        bool _hasNow, _hasDone, _placeMode;
        string _placeVerb;
        readonly List<Rect> _avoidRects = new();

        // ---------------- small world key hint (SAN-354, for SAN-339 objects) ----------------
        RectTransform _worldHint, _worldHintCap;
        CanvasGroup _worldHintGroup;
        ShapeGraphic _worldHintPlate;
        PolyRing _worldHintRim;
        Image _worldHintCapBg;
        Text _worldHintKey, _worldHintLabel;
        WorldHint _worldHintData;
        float _worldHintAlpha, _worldHintW, _worldHintT;
        bool _hasWorldHint;

        /// <summary>The small world key hint currently on screen (its key or label), or null.</summary>
        public string WorldHintShowing => _worldHint != null && _worldHint.gameObject.activeSelf
            ? (!string.IsNullOrEmpty(_worldHintData.label) ? _worldHintData.label : _worldHintData.key)
            : null;

        /// <summary>The current prompt's slip is on screen, with this verb (null when none).</summary>
        public string PromptVerb => _hasNow && _slipNow != null && _slipNow.root.gameObject.activeSelf ? _slipNow.verb.text : null;
        public string PromptHint => _hasNow && _slipNow != null ? _slipNow.hint.text : null;
        /// <summary>The key caps of the current prompt, in order.</summary>
        public string[] PromptKeys
        {
            get
            {
                if (!_hasNow || _slipNow == null) return new string[0];
                int n = _viewNow.keys != null ? Mathf.Min(MaxSlipCaps, _viewNow.keys.Length) : 0;
                var k = new string[n];
                for (int i = 0; i < n; i++) k[i] = _slipNow.capText[i].text;
                return k;
            }
        }
        /// <summary>The prompt just done is on screen, crossed out (its verb), or null.</summary>
        public string PromptDoneVerb => _hasDone && _slipDone != null && _slipDone.root.gameObject.activeSelf ? _slipDone.verb.text : null;

        Slip BuildSlip(string name)
        {
            var s = new Slip();
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasGroup));
            go.transform.SetParent(_root, false);
            s.root = (RectTransform)go.transform;
            s.group = go.GetComponent<CanvasGroup>();
            s.group.blocksRaycasts = false;
            Place(s.root, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(620f, 150f));
            s.paper = MakeImage("Paper", s.root, new Color(0.925f, 0.898f, 0.827f, 0.96f));
            Stretch(s.paper.rectTransform);
            var seal = MakeImage("Seal", s.root, KMath.Hex("#C8343A"));
            Place(seal.rectTransform, new Vector2(0f, 0.5f), new Vector2(6f, 0f), new Vector2(12f, 118f));
            s.verb = MakeText("Verb", s.root, 48, TextAnchor.MiddleLeft, KMath.Hex("#1A1512"), new Vector2(0f, 1f), new Vector2(40f + 100f, -48f), new Vector2(240f, 70f), false);
            s.verb.font = Ui.FontOf(UiFont.Title);
            var vo = s.verb.GetComponent<Outline>();
            if (vo != null) vo.enabled = false;
            s.verb.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            for (int i = 0; i < MaxSlipCaps; i++)
            {
                s.capBg[i] = MakeImage("Cap" + i, s.root, KMath.Hex("#1A1512"));
                s.capText[i] = MakeText("CapText" + i, s.capBg[i].transform, 32, TextAnchor.MiddleCenter, KMath.Hex("#ECE5D3"), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(300f, 56f), false);
                s.capText[i].font = Ui.FontOf(UiFont.Cond);
                var o = s.capText[i].GetComponent<Outline>();
                if (o != null) o.enabled = false;
                s.capText[i].horizontalOverflow = HorizontalWrapMode.Overflow;
            }
            for (int i = 0; i < MaxSlipCaps - 1; i++)
            {
                s.slash[i] = MakeText("Slash" + i, s.root, 32, TextAnchor.MiddleCenter, KMath.Hex("#1A1512"), new Vector2(0f, 1f), Vector2.zero, new Vector2(30f, 50f), false);
                s.slash[i].font = Ui.FontOf(UiFont.Cond);
                var so = s.slash[i].GetComponent<Outline>();
                if (so != null) so.enabled = false;
            }
            s.hint = MakeText("Hint", s.root, 24, TextAnchor.MiddleLeft, ActLook.SkyInk, new Vector2(0f, 0f), new Vector2(40f + 270f, 30f), new Vector2(540f, 36f), false);
            s.hint.font = Ui.FontOf(UiFont.Body);
            var ho = s.hint.GetComponent<Outline>();
            if (ho != null) ho.enabled = false;
            s.strike = MakeImage("Strike", s.root, KMath.Hex("#C8343A"));
            go.SetActive(false);
            return s;
        }

        void LayoutSlip(Slip s, in PromptView v)
        {
            s.verb.text = v.verb ?? "";
            s.hint.text = v.hint ?? "";
            float verbW = Mathf.Max(120f, s.verb.preferredWidth);
            float x = 40f;
            s.verb.rectTransform.sizeDelta = new Vector2(verbW, 70f);
            s.verb.rectTransform.anchoredPosition = new Vector2(x + verbW / 2f, -48f);
            x += verbW + 28f;
            int n = v.keys != null ? Mathf.Min(MaxSlipCaps, v.keys.Length) : 0;
            string sep = string.IsNullOrEmpty(v.keySep) ? "/" : v.keySep;
            for (int i = 0; i < MaxSlipCaps; i++)
            {
                bool on = i < n;
                s.capBg[i].gameObject.SetActive(on);
                if (!on) continue;
                s.capText[i].text = v.keys[i];
                float w = Mathf.Max(52f, s.capText[i].preferredWidth + 28f);
                var r = s.capBg[i].rectTransform;
                r.anchorMin = r.anchorMax = new Vector2(0f, 1f);
                r.pivot = new Vector2(0f, 0.5f);
                r.anchoredPosition = new Vector2(x, -48f);
                r.sizeDelta = new Vector2(w, 56f);
                x += w;
                if (i < n - 1)
                {
                    var sl = s.slash[i];
                    sl.gameObject.SetActive(true);
                    sl.text = sep;
                    sl.rectTransform.anchoredPosition = new Vector2(x + 17f, -48f);
                    x += 34f;
                }
            }
            for (int i = Mathf.Max(0, n - 1); i < MaxSlipCaps - 1; i++) s.slash[i].gameObject.SetActive(false);
            float hw = Mathf.Max(s.hint.preferredWidth, 200f);
            s.hint.rectTransform.sizeDelta = new Vector2(hw, 36f);
            s.hint.rectTransform.anchoredPosition = new Vector2(40f + hw / 2f, 30f);
            float width = Mathf.Max(x, 40f + hw) + 34f;
            s.root.sizeDelta = new Vector2(width, 118f);
            s.paper.color = v.done ? new Color(0.788f, 0.643f, 0.361f, 0.94f) : new Color(0.925f, 0.898f, 0.827f, 0.94f);
            s.strike.gameObject.SetActive(v.done);
            if (v.done)
            {
                var r = s.strike.rectTransform;
                r.anchorMin = r.anchorMax = new Vector2(0f, 1f);
                r.pivot = new Vector2(0f, 0.5f);
                r.anchoredPosition = new Vector2(34f, -46f);
                r.sizeDelta = new Vector2(verbW + 10f, 5f);
                r.localRotation = Quaternion.Euler(0f, 0f, 3f);
            }
        }

        /// <summary>
        /// Shows the tutorial prompt <paramref name="v"/> on a slip above <paramref name="world"/> (Kage's head); call it every frame it is
        /// on. <paramref name="done"/>, when given, is the prompt just cleared, drawn crossed out above the current one. Call
        /// <see cref="ClearPrompts"/> when nothing shows.
        /// </summary>
        public void SetPrompt(PromptView? now, PromptView? done, Vector2 world)
        {
            _placeMode = false;
            _placeVerb = null;
            _slipWorld = _doneWorld = world;
            ApplySlipViews(now, done);
            PlaceSlips();
        }

        /// <summary>
        /// Shows an in-world place prompt (<see cref="PlacePrompts"/>, SAN-354) on the same paper slip as the Prologue,
        /// anchored at <paramref name="nowWorld"/> (and <paramref name="doneWorld"/> for a cleared slip) and placed clear of
        /// Kage, active telegraphs, top HUD panels and the boss bar (<see cref="PromptPlacement"/>).
        /// </summary>
        public void SetPlacePrompt(PromptView? now, Vector2 nowWorld, PromptView? done, Vector2 doneWorld)
        {
            string nextVerb = now.HasValue ? now.Value.verb : null;
            if (!_placeMode || nextVerb != _placeVerb) _slipX = float.NaN;
            _placeMode = true;
            _placeVerb = nextVerb;
            _slipWorld = nowWorld;
            _doneWorld = doneWorld;
            ApplySlipViews(now, done);
            PlaceSlips();
        }

        void ApplySlipViews(PromptView? now, PromptView? done)
        {
            _hasNow = now.HasValue;
            _hasDone = done.HasValue;
            if (now.HasValue)
            {
                _slipNow ??= BuildSlip("PromptSlip");
                _viewNow = now.Value;
                if (!_slipNow.root.gameObject.activeSelf) _slipNow.root.gameObject.SetActive(true);
                LayoutSlip(_slipNow, _viewNow);
                _slipNow.group.alpha = _viewNow.alpha;
            }
            else if (_slipNow != null && _slipNow.root.gameObject.activeSelf) _slipNow.root.gameObject.SetActive(false);
            if (done.HasValue)
            {
                _slipDone ??= BuildSlip("PromptSlipDone");
                _viewDone = done.Value;
                if (!_slipDone.root.gameObject.activeSelf) _slipDone.root.gameObject.SetActive(true);
                LayoutSlip(_slipDone, _viewDone);
                _slipDone.group.alpha = _viewDone.alpha;
            }
            else if (_slipDone != null && _slipDone.root.gameObject.activeSelf) _slipDone.root.gameObject.SetActive(false);
        }

        public void ClearPrompts()
        {
            SetPrompt(null, null, _slipWorld);
            SetWorldHint(null);
        }

        /// <summary>
        /// Shows a compact key hint above a world object (SAN-354, for SAN-339's throwables), kept clear of Kage, telegraphs
        /// and the boss bar. Call every frame while active; pass null to fade out.
        /// </summary>
        public void SetWorldHint(WorldHint? hint)
        {
            float dt = UiDeltaTime;
            bool on = hint.HasValue && (!string.IsNullOrEmpty(hint.Value.key) || !string.IsNullOrEmpty(hint.Value.label));
            _hasWorldHint = on;
            if (on) _worldHintData = hint.Value;
            _worldHintAlpha = Mathf.MoveTowards(_worldHintAlpha, on ? 1f : 0f, dt / 0.16f);
            if (_worldHintAlpha <= 0f)
            {
                if (_worldHint != null && _worldHint.gameObject.activeSelf) _worldHint.gameObject.SetActive(false);
                return;
            }
            if (_worldHint == null) BuildWorldHint();
            _worldHintT += dt;
            LayoutWorldHint();
            PlaceWorldHint();
        }

        void BuildWorldHint()
        {
            var go = new GameObject("WorldHint", typeof(RectTransform), typeof(CanvasGroup));
            go.transform.SetParent(_root, false);
            _worldHint = (RectTransform)go.transform;
            _worldHintGroup = go.GetComponent<CanvasGroup>();
            _worldHintGroup.blocksRaycasts = false;
            _worldHint.anchorMin = _worldHint.anchorMax = new Vector2(0.5f, 0.5f);
            _worldHint.pivot = new Vector2(0.5f, 0.5f);
            _worldHint.sizeDelta = new Vector2(120f, 44f);
            _worldHintPlate = Ui.Shape(_worldHint, 0, 0, 120, 44, Ui.Chamfer(0, 0, 120, 44, 6), Ink, Ink, Ink, false, "Plate");
            _worldHintRim = Ui.Stroke(_worldHint, 0, 0, 120, 44, Ui.Chamfer(0, 0, 120, 44, 6), 1.5f, Ui.A(Ui.Gold, 0.85f), 0f, "GoldHairline");
            _worldHintCapBg = MakeImage("KeyCap", _worldHint, Ui.A(Ui.Gold, 0.18f));
            _worldHintCap = _worldHintCapBg.rectTransform;
            _worldHintCap.anchorMin = _worldHintCap.anchorMax = new Vector2(0f, 0.5f);
            _worldHintCap.pivot = new Vector2(0f, 0.5f);
            _worldHintKey = Ui.Label(_worldHintCap, "", UiFont.Cond, 20, Ui.Gold, 0, 0, 36, 30, TextAnchor.MiddleCenter);
            _worldHintKey.rectTransform.anchorMin = _worldHintKey.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            _worldHintKey.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            _worldHintKey.rectTransform.anchoredPosition = Vector2.zero;
            _worldHintLabel = Ui.Label(_worldHint, "", UiFont.Title, 16, Ui.Bone, 0, 0, 120, 44, TextAnchor.MiddleLeft, 2f);
            _worldHintLabel.rectTransform.anchorMin = _worldHintLabel.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            _worldHintLabel.rectTransform.pivot = new Vector2(0f, 0.5f);
            go.SetActive(false);
        }

        void LayoutWorldHint()
        {
            const float h = 44f, pad = 12f, capH = 28f;
            bool hasKey = !string.IsNullOrEmpty(_worldHintData.key);
            bool hasLbl = !string.IsNullOrEmpty(_worldHintData.label);
            float x = pad;
            _worldHintCap.gameObject.SetActive(hasKey);
            if (hasKey)
            {
                _worldHintKey.text = _worldHintData.key;
                float kw = Mathf.Max(30f, _worldHintKey.preferredWidth + 16f);
                _worldHintCap.anchoredPosition = new Vector2(x, 0f);
                _worldHintCap.sizeDelta = new Vector2(kw, capH);
                _worldHintKey.rectTransform.sizeDelta = new Vector2(kw, capH);
                x += kw;
            }
            _worldHintLabel.gameObject.SetActive(hasLbl);
            if (hasLbl)
            {
                if (hasKey) x += 10f;
                string upper = _worldHintData.label.ToUpperInvariant();
                _worldHintLabel.text = upper;
                float lw = Mathf.Max(20f, _worldHintLabel.preferredWidth + upper.Length * 2f + 4f);
                _worldHintLabel.rectTransform.anchoredPosition = new Vector2(x, 0f);
                _worldHintLabel.rectTransform.sizeDelta = new Vector2(lw, h);
                x += lw;
            }
            float w = Mathf.Round(Mathf.Max(54f, x + pad));
            if (!Mathf.Approximately(w, _worldHintW))
            {
                _worldHintW = w;
                _worldHint.sizeDelta = new Vector2(w, h);
                _worldHintPlate.rectTransform.sizeDelta = new Vector2(w, h);
                _worldHintPlate.Set(Ui.Chamfer(0, 0, w, h, 6), Ink, Ink, Ink, false);
                _worldHintRim.Set(Ui.Chamfer(0, 0, w, h, 6), 0f, 1.5f);
                _worldHintRim.rectTransform.sizeDelta = new Vector2(w, h);
            }
        }

        void PlaceWorldHint()
        {
            if (_worldHint == null || _cam == null) return;
            var lp = PromptPlacement.WorldToRoot(_cam, _canvas, _root, _worldHintData.world);
            var safe = PromptPlacement.SafeRect(_root, _model.Boss.Visible);
            PromptPlacement.CollectAvoidRects(_lFighter?.ctx, _lFighter, _cam, _canvas, _root, _avoidRects);
            var desired = new Vector2(lp.x, lp.y + 28f + 3f * Mathf.Sin(_worldHintT * 3f));
            bool ok = PromptPlacement.TryPlace(desired, _worldHint.sizeDelta, safe, _avoidRects, out var pos);
            if (_worldHint.gameObject.activeSelf != ok) _worldHint.gameObject.SetActive(ok);
            if (!ok) return;
            _worldHint.anchoredPosition = pos;
            _worldHintGroup.alpha = _worldHintAlpha;
        }

        void PlaceSlips()
        {
            if (_cam == null) return;
            if (_placeMode)
            {
                PlaceSafeSlips();
                return;
            }
            Vector3 sp = _cam.WorldToScreenPoint(_slipWorld);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, sp, _canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _canvas.worldCamera, out var lp);
            // the slip drifts after Kage (JS damp 5), and stays on screen
            _slipX = float.IsNaN(_slipX) ? lp.x : Mathf.Lerp(_slipX, lp.x, 1f - Mathf.Exp(-5f * Mathf.Max(Time.unscaledDeltaTime, 0.0001f)));
            var rect = _root.rect;
            void Put(Slip s, bool on, float rise)
            {
                if (s == null || !on) return;
                float w = s.root.sizeDelta.x;
                float x = Mathf.Clamp(_slipX, rect.xMin + 24f + w / 2f, rect.xMax - 24f - w / 2f);
                s.root.anchorMin = s.root.anchorMax = new Vector2(0.5f, 0.5f);
                s.root.anchoredPosition = new Vector2(x, lp.y + 40f + rise);
            }
            Put(_slipNow, _hasNow, 0f);
            Put(_slipDone, _hasDone, _viewDone.rise);
        }

        void PlaceSafeSlips()
        {
            var safe = PromptPlacement.SafeRect(_root, _model.Boss.Visible);
            PromptPlacement.CollectAvoidRects(_lFighter?.ctx, _lFighter, _cam, _canvas, _root, _avoidRects);
            if (_hasNow && _slipNow != null)
            {
                var lp = PromptPlacement.WorldToRoot(_cam, _canvas, _root, _slipWorld);
                _slipX = float.IsNaN(_slipX) ? lp.x : Mathf.Lerp(_slipX, lp.x, 1f - Mathf.Exp(-5f * Mathf.Max(UiDeltaTime, 0.0001f)));
                var desired = new Vector2(_slipX, lp.y + 40f);
                bool ok = PromptPlacement.TryPlace(desired, _slipNow.root.sizeDelta, safe, _avoidRects, out var pos);
                if (_slipNow.root.gameObject.activeSelf != ok) _slipNow.root.gameObject.SetActive(ok);
                if (ok)
                {
                    _slipNow.root.anchorMin = _slipNow.root.anchorMax = new Vector2(0.5f, 0.5f);
                    _slipNow.root.anchoredPosition = pos;
                    var sz = _slipNow.root.sizeDelta;
                    _avoidRects.Add(new Rect(pos.x - sz.x * 0.5f - 8f, pos.y - sz.y * 0.5f - 8f, sz.x + 16f, sz.y + 16f));
                }
            }
            if (_hasDone && _slipDone != null)
            {
                var lp = PromptPlacement.WorldToRoot(_cam, _canvas, _root, _doneWorld);
                var desired = new Vector2(lp.x, lp.y + 40f + _viewDone.rise);
                bool ok = PromptPlacement.TryPlace(desired, _slipDone.root.sizeDelta, safe, _avoidRects, out var pos);
                if (_slipDone.root.gameObject.activeSelf != ok) _slipDone.root.gameObject.SetActive(ok);
                if (ok)
                {
                    _slipDone.root.anchorMin = _slipDone.root.anchorMax = new Vector2(0.5f, 0.5f);
                    _slipDone.root.anchoredPosition = pos;
                }
            }
        }

        void TickStageCard(float dt)
        {
            TickTitleCard(dt);
            if (_hasNow || _hasDone) PlaceSlips();
            if (_hasWorldHint || _worldHintAlpha > 0f) PlaceWorldHint();
        }
    }
}
