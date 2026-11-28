using Kage.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace Kage
{
    /// <summary>
    /// A fight line's popup (SAN-140, HudFightLine.cs): a small paper slip over the speaker's head in the dialogue box's kit (paper, the red
    /// rule, Cinzel and Mincho type), with the speaker's portrait in a lacquered frame on its left (Raikon's is his painted card, the boss
    /// bar's), the speaker's name and the line, and a tail pointing down at the head. It pops in, holds about two seconds and fades out like
    /// a combat callout, never covers the side panels or the boss bar, and stands aside while a story scene's dialogue box is up. Built on
    /// first use. The speakers' names and portraits come from <see cref="SetFightLineSpeakers"/>.
    /// </summary>
    public partial class Hud
    {
        public const float FightLinePortraitW = 54f, FightLinePortraitH = 64f, FightLineTextW = 236f;
        const float FlPad = 8f, FlTextX = FlPad + FightLinePortraitW + 11f, FlW = FlTextX + FightLineTextW + 12f, FlTextY = 25f;

        RectTransform _flRoot, _flTail, _flPaperRt;
        CanvasGroup _flGroup;
        RawImage _flPortrait;
        GradRect _flPaper;
        PolyRing _flHair;
        Text _flName, _flText;
        int _flBound = -1;
        float _flH;
        StoryPortraits _flPortraits;
        StoryScript _flScript;
        /// <summary>The fighter the last fight line came from (its event's Source): the popup follows its head.</summary>
        Fighter _lineSpeaker;

        /// <summary>The fight line's popup as the model has it (null before the HUD is built).</summary>
        public HudFightLineView FightLine => _model.FightLine;
        /// <summary>The popup is on screen now (it is hidden under a story scene's dialogue box).</summary>
        public bool FightLineShowing => _flRoot != null && _flRoot.gameObject.activeSelf;
        /// <summary>Where the popup was last drawn, in the JS stage's pixels (y down).</summary>
        public Rect FightLineRect { get; private set; }

        /// <summary>The speakers' names and portraits for the popups (the stage world's story script and portraits).</summary>
        public void SetFightLineSpeakers(StoryPortraits portraits, StoryScript script)
        {
            _flPortraits = portraits;
            _flScript = script;
            _flBound = -1;
        }

        void BuildFightLine()
        {
            _flRoot = Ui.Node(_js, "FightLine", 0f, 0f, FlW, 90f);
            _flRoot.pivot = new Vector2(0.5f, 0f);
            _flGroup = _flRoot.gameObject.AddComponent<CanvasGroup>();
            _flGroup.blocksRaycasts = false;
            _flGroup.interactable = false;

            // a soft shadow, the paper, its red rule, an ink hairline
            Ui.Glow(_flRoot, FlW / 2f, 48f, FlW * 0.62f, new Color(0f, 0f, 0f, 0.42f), 2.2f).rectTransform.localScale = new Vector3(1f, 0.42f, 1f);
            _flPaperRt = Ui.Node(_flRoot, "Paper", 0, 0, FlW, 90f);
            _flPaper = _flPaperRt.gameObject.AddComponent<GradRect>();
            _flPaper.raycastTarget = false;
            _flPaper.Set(false, new[] { Paper, Ui.Mix(Paper, KMath.Hex("#cfc3a6"), 0.55f) });
            Ui.Box(_flPaperRt, 0, 0, FlW, 3.5f, Ui.Acc, "RedRule");
            _flHair = Ui.Stroke(_flRoot, 0, 0, FlW, 90f, Ui.Chamfer(0, 0, FlW, 90f, 3f), 1.2f, Ui.A(Ink, 0.6f), 0f, "Hairline");

            // the tail: a paper triangle under the slip, over the speaker's head
            _flTail = Ui.Node(_flRoot, "Tail", 0, 0, 20f, LayoutTail);
            var tail = _flTail.gameObject.AddComponent<ShapeGraphic>();
            tail.raycastTarget = false;
            var paperFoot = Ui.Mix(Paper, KMath.Hex("#cfc3a6"), 0.55f);
            tail.Set(new[] { new Vector2(0, 0), new Vector2(20, 0), new Vector2(10, LayoutTail) }, paperFoot, paperFoot, paperFoot, false);

            // the portrait in a small lacquered frame
            var frame = Ui.Node(_flRoot, "Portrait", FlPad, FlPad + 2f, FightLinePortraitW, FightLinePortraitH);
            var outer = Ui.Chamfer(0, 0, FightLinePortraitW, FightLinePortraitH, 6);
            Ui.Shape(frame, 0, 0, FightLinePortraitW, FightLinePortraitH, outer, KMath.Hex("#2a1715"), Lacquer, Lacquer, false, "Lacquer");
            float b = 4f;
            Ui.Shape(frame, 0, 0, FightLinePortraitW, FightLinePortraitH, Ui.Chamfer(b, b, FightLinePortraitW - 2 * b, FightLinePortraitH - 2 * b, 4), Ui.Sky1, Ui.Sky3, Ui.Sky3, false, "Inside");
            var clip = Ui.Node(frame, "Clip", b, b, FightLinePortraitW - 2 * b, FightLinePortraitH - 2 * b);
            clip.gameObject.AddComponent<RectMask2D>();
            var pic = Ui.Node(clip, "Picture", 0, 0, FightLinePortraitW - 2 * b, FightLinePortraitH - 2 * b);
            _flPortrait = pic.gameObject.AddComponent<RawImage>();
            _flPortrait.raycastTarget = false;
            _flPortrait.color = Color.clear;
            Ui.Stroke(frame, 0, 0, FightLinePortraitW, FightLinePortraitH, outer, 1.5f, Ui.A(Ui.Gold, 0.85f), 0f, "GoldHairline");
            Ui.Stroke(frame, 0, 0, FightLinePortraitW, FightLinePortraitH, Ui.Chamfer(b, b, FightLinePortraitW - 2 * b, FightLinePortraitH - 2 * b, 4), 1.5f, LacquerRed, 0f, "RedRim");

            // the speaker's name and the line
            Ui.Box(_flRoot, FlTextX, 10f, 3f, 11f, Ui.Acc, "Seal");
            _flName = Ui.Label(_flRoot, "", UiFont.Title, 11, Ui.A(Ink, 0.85f), FlTextX + 7f, 6f, FightLineTextW - 7f, 18f, TextAnchor.MiddleLeft, 2.2f);
            _flText = Ui.Label(_flRoot, "", UiFont.Mincho, 15, Ink, FlTextX, FlTextY, FightLineTextW, 60f, TextAnchor.UpperLeft, 0f, true, 0.94f);
            _flRoot.gameObject.SetActive(false);
        }

        const float LayoutTail = HudLayoutRects.FightLineTail;

        void ApplyFightLine(HudFightLineView v)
        {
            if (_js == null) return;
            bool show = v.Visible && !DialogueShowing && !VideoCardShowing;
            if (!show)
            {
                if (_flRoot != null && _flRoot.gameObject.activeSelf) _flRoot.gameObject.SetActive(false);
                return;
            }
            if (_flRoot == null) BuildFightLine();
            if (!_flRoot.gameObject.activeSelf) _flRoot.gameObject.SetActive(true);
            if (_flBound != v.Count) BindFightLine(v);

            float stageW = _js.rect.width > 1f ? _js.rect.width : HudLayoutRects.StageW;
            float stageH = _js.rect.height > 1f ? _js.rect.height : HudLayoutRects.StageH;
            Vector2 lp = v.HasWorld ? WorldToJsPoint(v.World) : new Vector2(stageW * 0.5f, -stageH * 0.36f);
            var head = new Vector2(lp.x, -lp.y);
            var r = HudLayoutRects.FightLinePopup(head, FlW, _flH, _model.Boss.Visible);
            FightLineRect = r;
            _flRoot.anchoredPosition = new Vector2(r.x + r.width / 2f, -(r.y + r.height));
            float s = v.Scale;
            _flRoot.localScale = new Vector3(s, s, 1f);
            _flGroup.alpha = v.Alpha;
            // the tail points at the head where the slip had to move aside, and hides when the head is far from it (off the top of the screen)
            float tx = Mathf.Clamp(head.x - r.x - 10f, 10f, FlW - 30f);
            _flTail.anchoredPosition = new Vector2(tx, -_flH);
            _flTail.gameObject.SetActive(Mathf.Abs(head.y - (r.yMax + LayoutTail)) < 40f);
        }

        void BindFightLine(HudFightLineView v)
        {
            _flBound = v.Count;
            var sp = _flScript?.Speaker(v.Speaker);
            _flName.text = (sp != null ? sp.name : v.Speaker ?? "").ToUpperInvariant();
            _flText.text = v.Text ?? "";
            Canvas.ForceUpdateCanvases();
            float textH = Mathf.Max(18f, _flText.preferredHeight);
            _flH = Mathf.Max(FlPad * 2f + FightLinePortraitH + 2f, FlTextY + textH + 12f);
            _flRoot.sizeDelta = new Vector2(FlW, _flH);
            _flPaperRt.sizeDelta = new Vector2(FlW, _flH);
            _flText.rectTransform.sizeDelta = new Vector2(FightLineTextW, textH + 4f);
            _flHair.rectTransform.sizeDelta = new Vector2(FlW, _flH);
            _flHair.Set(Ui.Chamfer(0, 0, FlW, _flH, 3f), 0f, 1.2f);

            var tex = _flPortraits != null ? _flPortraits.Get(v.Speaker) : null;
            _flPortrait.texture = tex;
            _flPortrait.color = tex != null ? Color.white : Color.clear;
            if (tex != null)
            {
                bool card = sp != null && sp.portrait != null && sp.portrait.kind == PortraitKind.Card;
                if (card)
                {
                    // the painted card's head and shoulders: the middle 60 % of its width, from near its top, at the frame's aspect
                    float uw = 0.6f, uh = uw * tex.width / Mathf.Max(1f, tex.height) * (FightLinePortraitH - 8f) / (FightLinePortraitW - 8f);
                    uh = Mathf.Min(uh, 1f);
                    _flPortrait.uvRect = new Rect(0.2f, Mathf.Max(0f, 0.97f - uh), uw, uh);
                }
                else _flPortrait.uvRect = new Rect(0f, 0f, 1f, 1f);
            }
        }
    }
}
