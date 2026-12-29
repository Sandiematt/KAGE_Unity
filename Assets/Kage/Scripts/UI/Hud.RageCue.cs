using UnityEngine;
using UnityEngine.UI;

namespace Kage
{
    /// <summary>
    /// The mark over a sub-boss or a boss that is open to Kage's rage art (<see cref="Fighter.OpenToRageArt"/>): a small gold diamond with 怒 in it and a
    /// chevron under it. It is lit only while his Rage is full, a weapon that has an art is in his hands, and the art would take hold now instead of being turned
    /// aside. It snaps in with each opening and fades where it was when the opening closes, so a short one is still read and a flickering one does not strobe.
    /// </summary>
    public partial class Hud
    {
        const float CueIn = .07f, CueOut = .18f, CuePop = .32f;     // seconds to appear, to go, and to settle from its first size
        static readonly Color CueHigh = Hex("#ffeec8"), CueGold = Hex("#f3d48f"), CueLow = Hex("#c9a45c"), CueInk = Hex("#1a0907"), CueRed = new(1f, .25f, .2f);

        RectTransform _cue, _cueChevron;
        CanvasGroup _cueGroup;
        RadialGlow _cueBeat, _cueHalo;
        float _cueAlpha, _cuePop, _cueAge;
        bool _cueOn;
        Vector2 _cueAt;

        void TickRageCue(Fighter kage, float dt)
        {
            bool on = HudReader.RageArtOpening(kage, out var at);
            if (on && !_cueOn) (_cuePop, _cueAge) = (1f, 0f);
            _cueOn = on;
            if (on) _cueAt = at;
            _cueAlpha = Mathf.Clamp01(_cueAlpha + (on ? dt / CueIn : -dt / CueOut));
            _cuePop = Mathf.Max(0f, _cuePop - dt / CuePop);
            _cueAge += dt;
            bool seen = _cueAlpha > .001f && kage != null && kage.Art == null;
            if (!seen)
            {
                if (_cue != null && _cue.gameObject.activeSelf) _cue.gameObject.SetActive(false);
                return;
            }
            if (_cue == null) BuildRageCue();
            if (!_cue.gameObject.activeSelf) _cue.gameObject.SetActive(true);

            float w = _js.rect.width > 1f ? _js.rect.width : HudLayoutRects.StageW, h = _js.rect.height > 1f ? _js.rect.height : HudLayoutRects.StageH;
            var p = WorldToJsPoint(_cueAt);
            p.y += 3f * Mathf.Sin(_cueAge * Mathf.PI * 2.2f);
            _cue.anchoredPosition = new Vector2(Mathf.Clamp(p.x, 30f, Mathf.Max(30f, w - 30f)), Mathf.Clamp(p.y, 40f - h, -96f));     // under the panels, over the deck
            float breath = Mathf.Sin(_cueAge * Mathf.PI * 4.4f), beat = Mathf.Max(_cuePop, .5f + .5f * breath);
            float size = 1f + .55f * _cuePop * _cuePop * _cuePop + .06f * breath;
            _cue.localScale = new Vector3(size, size, 1f);
            _cueGroup.alpha = _cueAlpha;
            _cueBeat.color = A(CueRed, .18f + .3f * beat);
            _cueHalo.color = A(CueHigh, .25f + .35f * beat);
            _cueChevron.anchoredPosition = new Vector2(0f, -29f - 3f * beat);
        }

        void BuildRageCue()
        {
            // from the stage's top left corner, as the call-outs, so that WorldToJsPoint's places are its own
            _cue = Ui.Node(_js, "RageCue", 0f, 0f, 46f, 46f);
            _cue.pivot = new Vector2(.5f, .5f);
            _cueGroup = _cue.gameObject.AddComponent<CanvasGroup>();
            _cueGroup.blocksRaycasts = _cueGroup.interactable = false;
            RadialGlow Glow(string name, float d, float power)
            {
                var g = CenteredChild(_cue, name, 0f, 0f, d, d).gameObject.AddComponent<RadialGlow>();
                g.raycastTarget = false;
                g.power = power;
                return g;
            }
            _cueBeat = Glow("Beat", 96f, 2.2f);
            _cueHalo = Glow("Halo", 58f, 1.8f);
            RectTransform Shape(string name, Vector2[] points, float w, float h, float y, Color a, Color b, Color c)
            {
                var node = CenteredChild(_cue, name, 0f, y, w, h);
                var s = node.gameObject.AddComponent<ShapeGraphic>();
                s.raycastTarget = false;
                s.Set(points, a, b, c, false);
                return node;
            }
            static Vector2[] Diamond(float r) => new[] { new Vector2(0f, -r), new Vector2(r, 0f), new Vector2(0f, r), new Vector2(-r, 0f) };
            Shape("Rim", Diamond(20f), 40f, 40f, 0f, CueInk, CueInk, CueInk);
            Shape("Face", Diamond(17.5f), 36f, 36f, 0f, CueHigh, CueGold, CueLow);
            var kanji = CenteredChild(_cue, "Ikari", 0f, -.5f, 30f, 30f).gameObject.AddComponent<Text>();
            kanji.font = Ui.FontOf(UiFont.Kanji);
            kanji.fontSize = 20;
            kanji.text = "怒";
            kanji.color = CueInk;
            kanji.alignment = TextAnchor.MiddleCenter;
            kanji.horizontalOverflow = HorizontalWrapMode.Overflow;
            kanji.verticalOverflow = VerticalWrapMode.Overflow;
            kanji.raycastTarget = false;
            _cueChevron = Shape("Chevron", new[] { new Vector2(-8f, -4.5f), new Vector2(8f, -4.5f), new Vector2(0f, 4.5f) }, 16f, 9f, -29f, CueHigh, CueGold, CueLow);
        }
    }
}
