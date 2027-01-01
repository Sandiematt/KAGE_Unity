using System.Collections.Generic;
using Kage.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace Kage
{
    /// <summary>
    /// What a rage art puts on the screen (<see cref="RageArt"/>):
    /// <list type="bullet">
    /// <item><b>The band</b> (<see cref="ArtBegins"/>): it slides across the upper third with the art's kanji and name, between two lines in the
    /// colours of the weapon's tier.</item>
    /// <item><b>The word</b> (<see cref="ArtWord"/>): slammed onto the screen by the finisher in the brush font, the kanji large behind it.</item>
    /// <item><b>The tier</b> (<see cref="ArtTier"/>) sets both apart at a glance: the rainbow is the Legendary's alone; an Epic has amethyst and gold and its
    /// weapon's colours; a Rare thin blue steel, and is a size smaller.</item>
    /// <item><b>The glass</b> is in Hud.Shatter.cs, and the mark over a boss that is open to the art in Hud.RageCue.cs.</item>
    /// </list>
    /// It runs on real time, so neither the held world nor hit-stop stops it.
    /// </summary>
    public partial class Hud
    {
        // ---- the band ----
        const float BandW = 2500f, BandH = 176f, BandTilt = 2f;
        const float BandIn = .2f, BandOut = .2f;            // seconds it takes to slide in and out again
        const float KanjiX = -520f, NameX = 840f, NameY = 20f, RuleY = -18f, SubY = -44f, NameMaxW = 1100f;
        static readonly Color ArtInk = new(.015f, .008f, .012f, 1f), LegendGold = new(1f, .925f, .761f, 1f), LegendKanji = new(1f, .965f, .875f, 1f);

        RectTransform _band;
        CanvasGroup _bandGroup;
        GradRect _bandBg, _bandWash, _bandRule;
        RadialGlow _bandGlow;
        Text _bandKanji, _bandKanjiDark, _bandName, _bandNameDark, _bandSub, _bandSubDark;
        Tracking _bandNameGap, _bandNameDarkGap;
        float _bandT = 99f, _bandDur = 1f, _bandRuleW = 460f, _bandWay = 1f, _bandSize = 1f;
        Color _bandTint;
        readonly GradRect[] _bandEdges = new GradRect[2], _bandHairs = new GradRect[2];
        readonly List<Rainbow> _bandRainbow = new(), _wordRainbow = new();

        // ---- the word ----
        const float WordY = 225f, WordW = 1500f, WordH = 420f, WordSeconds = 1.35f, BrushDown = WordH * .5f + 62f;
        RectTransform _word;
        RadialGlow _wordInk, _wordGlow;
        ShapeGraphic _wordBrushDark, _wordBrush;
        Text _wordKanjiDark, _wordKanji, _wordDark, _wordRim, _wordText, _wordSubDark, _wordSub;
        Outline _wordDarkFx, _wordRimFx, _wordSubFx;
        float _wordT = 99f, _wordSize = 1f;
        Color _wordCol, _wordHot, _wordDeep, _wordLetters, _wordTrim;

        /// <summary>The band with the name is on the screen, and the finisher's word is.</summary>
        public bool ArtBandShowing => _bandT < _bandDur;
        public bool ArtWordShowing => _wordT < WordSeconds;

        // =====================================================================================================
        // what the art calls
        // =====================================================================================================

        /// <summary>The art begins: its band slides across.</summary>
        internal void ArtBegins(RageArt art)
        {
            ClearKnockOuts();
            _wordT = WordSeconds;
            var tier = ArtTier.Of(art.WeaponId);
            ShowBand(art.Name.ToUpperInvariant(), art.Kanji, tier.Title + "  ·  " + WeaponName(art.WeaponId), WeaponLook.For(art.WeaponId), tier, art.BandSeconds);
        }

        /// <summary>The finisher has landed: its word.</summary>
        internal void ArtWord(RageArt art)
        {
            _bandT = _bandDur;
            string name = art.Name.ToUpperInvariant(), word = art.Word.ToUpperInvariant();
            var tier = ArtTier.Of(art.WeaponId);
            string under = (name == word ? tier.Title : name) + "  ·  " + WeaponName(art.WeaponId);
            ShowWord(word, art.Kanji, under, WeaponLook.For(art.WeaponId), tier);
        }

        /// <summary>The art is over. The word and the glass play to their own end; an art that was cut short takes them with it.</summary>
        internal void ArtEnds(bool cut)
        {
            if (!cut && _rFighter != null && _rFighter.health > 0f) ShowPhaseBanner();      // a phase its blows opened
            _phaseBanner = null;
            if (!cut) return;
            _bandT = _bandDur;
            _wordT = WordSeconds;
            ClearKnockOuts();
            TickArt(0f);
        }

        /// <summary>What a Legendary's knock-out does to the whole screen goes at once, with the frame it took.</summary>
        void ClearKnockOuts()
        {
            ClearGlass();
            ClearCrescentShutter();
            ClearStormSplit();
            ClearScreenCleave();
        }

        // Hud.CrescentShutter.cs (Nisshoku), Hud.StormSplit.cs (Ryūjin), Hud.ScreenCleave.cs (Tenkai)
        partial void TickCrescentShutter(float dt);
        partial void ClearCrescentShutter();
        partial void TickStormSplit(float dt);
        partial void ClearStormSplit();
        partial void TickScreenCleave(float dt);
        partial void ClearScreenCleave();

        static string WeaponName(string id) => (JsTables.Weapon(id)?.Name ?? id ?? "").ToUpperInvariant();

        /// <summary>How the band and the word are trimmed for a weapon of this tier (<see cref="GameRules.WeaponTiers"/>).</summary>
        internal sealed class ArtTier
        {
            /// <summary>What it is called under the name: "EPIC RAGE ART".</summary>
            public string Title { get; private set; }
            /// <summary>The lines and the letters run through every colour: the Legendary's alone.</summary>
            public bool Rainbow { get; private set; }
            /// <summary>The line along each edge, from its ends to its middle, and how thick it is.</summary>
            public Color Line { get; private set; }
            public Color LineMiddle { get; private set; }
            public float LineHeight { get; private set; }
            /// <summary>The hairlines, the rule and the small letters.</summary>
            public Color Trim { get; private set; }
            /// <summary>The size of the band and of the word against the Legendary's.</summary>
            public float Size { get; private set; }

            static readonly ArtTier Legendary = new()
            {
                Title = "LEGENDARY RAGE ART", Rainbow = true, Line = Color.white, LineMiddle = Color.white, LineHeight = 5f, Trim = LegendGold, Size = 1f,
            };
            static readonly ArtTier Epic = new()
            {
                Title = "EPIC RAGE ART", Line = Hex("#8b3fe8"), LineMiddle = Hex("#f0c46a"), LineHeight = 4f, Trim = Hex("#ead4ff"), Size = .92f,
            };
            static readonly ArtTier Rare = new()
            {
                Title = "RARE RAGE ART", Line = Hex("#2c6a94"), LineMiddle = Hex("#a9d6ee"), LineHeight = 2.5f, Trim = Hex("#cfe6f2"), Size = .82f,
            };

            public static ArtTier Of(string weaponId) => GameRules.Item(GearKind.Weapons, weaponId)?.Tier switch
            {
                "legendary" => Legendary,
                "epic" => Epic,
                _ => Rare,
            };

            /// <summary>The name and the word: white under the rainbow, else the weapon's own light with some of its body in it.</summary>
            public Color Letters(WeaponLook look) => Rainbow ? Color.white : Color.Lerp(look.hot, look.col, .3f);
        }

        void TickArt(float dt)
        {
            TickBand(dt);
            TickWord(dt);
            TickGlassWait(dt);
            TickCrescentShutter(dt);
            TickStormSplit(dt);
            TickScreenCleave(dt);
        }

        // =====================================================================================================
        // the band
        // =====================================================================================================

        void BuildBand()
        {
            _band = ArtNode("ArtBand", _root, Vector2.zero, new Vector2(BandW, BandH), new Vector2(.5f, .5f));
            _band.anchorMin = _band.anchorMax = new Vector2(.5f, .66f);
            _band.localRotation = Quaternion.Euler(0f, 0f, BandTilt);
            _bandGroup = _band.gameObject.AddComponent<CanvasGroup>();
            _bandGroup.blocksRaycasts = _bandGroup.interactable = false;

            // lacquer in the weapon's deep colour, a wash of its body colour, light along the top
            _bandBg = ArtGrad("Ink", _band);
            Stretch(_bandBg.rectTransform);
            _bandWash = ArtGrad("Wash", _band);
            Stretch(_bandWash.rectTransform);
            var sheen = ArtGrad("Sheen", _band);
            Stretch(sheen.rectTransform);
            sheen.Set(false, new[] { new Color(1f, .97f, .9f, .08f), Color.clear, new Color(0f, 0f, 0f, .26f) });

            // the line of the tier along both edges, a pale hairline inside each; ShowBand colours them
            foreach (bool top in new[] { true, false })
            {
                var line = _bandEdges[top ? 0 : 1] = Edge(top ? "TierTop" : "TierBottom", top, 0f, 5f);
                _bandRainbow.Add(InRainbow(line));
                _bandHairs[top ? 0 : 1] = Edge(top ? "HairTop" : "HairBottom", top, 9f, 1.5f);
            }

            var glow = ArtNode("KanjiGlow", _band, new Vector2(KanjiX, 0f), new Vector2(210f, 210f), new Vector2(.5f, .5f));
            glow.localScale = new Vector3(1.65f, .92f, 1f);
            _bandGlow = glow.gameObject.AddComponent<RadialGlow>();
            _bandGlow.raycastTarget = false;
            _bandGlow.power = 1.85f;
            _bandKanjiDark = ArtText("KanjiDark", _band, UiFont.Kanji, 112, TextAnchor.MiddleCenter, new Vector2(KanjiX + 4f, -3f), new Vector2(360f, 160f), new Vector2(.5f, .5f), ArtInk.WithA(.92f));
            _bandKanji = ArtText("Kanji", _band, UiFont.Kanji, 112, TextAnchor.MiddleCenter, new Vector2(KanjiX, 2f), new Vector2(360f, 160f), new Vector2(.5f, .5f), LegendKanji);
            var cut = ArtGrad("Cut", _band);
            Place(cut.rectTransform, new Vector2(.5f, .5f), new Vector2(-365f, 0f), new Vector2(2f, 98f));
            cut.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -8f);
            cut.Set(false, new[] { LegendGold.WithA(0f), LegendGold.WithA(.62f), LegendGold.WithA(0f) });

            // The Legendary's rainbow is on the name's own letters only. Their dark rim is a text of its own behind them, or it would take the colours too.
            var right = new Vector2(1f, .5f);
            _bandNameDark = ArtText("NameDark", _band, UiFont.TitleHeavy, 72, TextAnchor.MiddleRight, new Vector2(NameX, NameY), new Vector2(NameMaxW, 96f), right, ArtInk.WithA(.92f));
            _bandNameDarkGap = _bandNameDark.gameObject.AddComponent<Tracking>();
            var rim = _bandNameDark.gameObject.AddComponent<Outline>();
            rim.effectColor = ArtInk.WithA(.92f);
            rim.effectDistance = new Vector2(3f, -3f);
            _bandName = ArtText("Name", _band, UiFont.TitleHeavy, 72, TextAnchor.MiddleRight, new Vector2(NameX, NameY), new Vector2(NameMaxW, 96f), right, Color.white);
            _bandNameGap = _bandName.gameObject.AddComponent<Tracking>();
            _bandRainbow.Add(InRainbow(_bandName));

            _bandRule = ArtGrad("Rule", _band);
            var rule = _bandRule.rectTransform;
            rule.anchorMin = rule.anchorMax = new Vector2(.5f, .5f);
            rule.pivot = right;
            _bandSubDark = ArtText("SubDark", _band, UiFont.Cond, 24, TextAnchor.MiddleRight, new Vector2(NameX + 2f, SubY - 2f), new Vector2(NameMaxW, 38f), right, ArtInk.WithA(.92f));
            _bandSubDark.gameObject.AddComponent<Tracking>().px = 4.5f;
            _bandSub = ArtText("Sub", _band, UiFont.Cond, 24, TextAnchor.MiddleRight, new Vector2(NameX, SubY), new Vector2(NameMaxW, 38f), right, LegendGold);
            _bandSub.gameObject.AddComponent<Tracking>().px = 4.5f;
            _band.gameObject.SetActive(false);
        }

        void ShowBand(string name, string kanji, string under, WeaponLook look, ArtTier tier, float seconds)
        {
            if (_band == null) BuildBand();
            foreach (var r in _bandRainbow) r.enabled = tier.Rainbow;
            // one hue a vertex: enough stops for the rainbow to run through
            var stops = new Color[13];
            for (int i = 0; i < stops.Length; i++)
                stops[i] = Color.Lerp(tier.Line, tier.LineMiddle, Mathf.Sin(Mathf.PI * i / (stops.Length - 1f))).WithA(i == 0 || i == stops.Length - 1 ? .3f : 1f);
            foreach (var line in _bandEdges)
            {
                line.rectTransform.sizeDelta = new Vector2(0f, tier.LineHeight);
                line.Set(true, stops);
            }
            var hair = new[] { tier.Trim.WithA(.12f), tier.Trim.WithA(.58f), tier.Trim.WithA(.58f), tier.Trim.WithA(.12f) };
            foreach (var line in _bandHairs) line.Set(true, hair);
            _bandRule.Set(true, new[] { tier.Trim.WithA(0f), (tier.Rainbow ? new Color(1f, .84f, .48f) : tier.LineMiddle).WithA(.78f), tier.Trim.WithA(.95f) });
            _bandName.color = Color.Lerp(tier.Letters(look), LegendKanji, .24f);
            _bandKanji.color = tier.Rainbow ? LegendKanji : Color.Lerp(LegendKanji, look.hot, .6f);
            _bandSub.color = tier.Trim;
            _bandSize = tier.Size;
            Color edge = Color.Lerp(look.deep, ArtInk, .6f).WithA(.99f);
            _bandBg.Set(true, new[] { edge, Color.Lerp(look.deep, ArtInk, .45f).WithA(.99f), edge });
            _bandWash.Set(true, new[] { look.col.WithA(.03f), look.col.WithA(.12f), look.col.WithA(.06f), look.col.WithA(.05f) });
            _bandTint = look.col;

            int size = kanji.Length <= 2 ? 112 : 92;
            _bandKanji.font = _bandKanjiDark.font = KanjiFont(kanji, size);
            _bandKanji.fontSize = _bandKanjiDark.fontSize = size;
            _bandKanji.text = _bandKanjiDark.text = kanji;

            // the largest size at which the name keeps clear of the kanji
            float gap = 5f, width;
            _bandName.text = _bandNameDark.text = name;
            for (size = 72; ; size -= 2)
            {
                _bandName.fontSize = size;
                width = _bandName.preferredWidth + gap * name.Length;
                if (width <= NameMaxW || size <= 38) break;
            }
            _bandNameDark.fontSize = size;
            _bandNameGap.px = _bandNameDarkGap.px = gap;
            _bandSub.text = _bandSubDark.text = under;
            _bandRuleW = Mathf.Clamp(Mathf.Max(width, _bandSub.preferredWidth + 4.5f * under.Length) + 28f, 340f, NameMaxW);

            _bandWay = _lFighter != null ? _lFighter.facing : 1f;       // it goes the way he faces
            _bandT = 0f;
            _bandDur = Mathf.Max(BandIn + BandOut + .2f, seconds);
            _band.SetAsLastSibling();
            _band.gameObject.SetActive(true);
            TickBand(0f);
        }

        void TickBand(float dt)
        {
            if (_band == null || !_band.gameObject.activeSelf) return;
            _bandT += dt;
            if (_bandT >= _bandDur) { _band.gameObject.SetActive(false); return; }
            float t = _bandT, u = t / _bandDur;
            float come = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(t / BandIn)), go = KMath.Apply(Ease.InCubic, Mathf.Clamp01((t - _bandDur + BandOut) / BandOut));
            // in from behind him, a slow drift while it is read, and out ahead of him
            float x = _bandWay * (-(1f - come) * BandW + go * BandW + Mathf.Lerp(-16f, 16f, u));
            _band.anchoredPosition = new Vector2(x, x * Mathf.Tan(BandTilt * Mathf.Deg2Rad));
            _band.localScale = new Vector3(_bandSize, _bandSize * Mathf.Lerp(.72f, 1f, come) * Mathf.Lerp(1f, .8f, go), 1f);
            _bandGroup.alpha = Mathf.Clamp01(t / .05f);

            // the kanji and the name run on into their places a little after the band
            float late = KMath.Apply(Ease.OutCubic, Mathf.Clamp01((t - .05f) / .24f)), later = KMath.Apply(Ease.OutCubic, Mathf.Clamp01((t - .1f) / .24f));
            float kx = KanjiX - _bandWay * (1f - late) * 220f, pop = Mathf.Lerp(1.22f, 1f, late);
            _bandKanji.rectTransform.anchoredPosition = new Vector2(kx, 2f);
            _bandKanjiDark.rectTransform.anchoredPosition = new Vector2(kx + 4f, -3f);
            _bandKanji.rectTransform.localScale = _bandKanjiDark.rectTransform.localScale = new Vector3(pop, pop, 1f);
            _bandGlow.rectTransform.anchoredPosition = new Vector2(kx, 0f);
            _bandGlow.color = _bandTint.WithA(.24f + .1f * Mathf.Sin(u * Mathf.PI));
            float nx = NameX - _bandWay * (1f - late) * 320f, sx = NameX - _bandWay * (1f - later) * 420f;
            _bandName.rectTransform.anchoredPosition = _bandNameDark.rectTransform.anchoredPosition = new Vector2(nx, NameY);
            _bandSub.rectTransform.anchoredPosition = new Vector2(sx, SubY);
            _bandSubDark.rectTransform.anchoredPosition = new Vector2(sx + 2f, SubY - 2f);
            _bandRule.rectTransform.anchoredPosition = new Vector2(NameX, RuleY);
            _bandRule.rectTransform.sizeDelta = new Vector2(Mathf.Max(2f, _bandRuleW * later), 2f);
        }

        // =====================================================================================================
        // the word
        // =====================================================================================================

        void BuildWord()
        {
            _word = ArtNode("ArtWord", _root, new Vector2(0f, WordY), new Vector2(WordW, WordH), new Vector2(.5f, .5f));
            var middle = new Vector2(.5f, .5f);
            _wordInk = Ui.Glow(_word, 0, 0, 175f, Color.clear, 1.45f);
            Place(_wordInk.rectTransform, middle, new Vector2(0f, -14f), new Vector2(350f, 350f));
            _wordInk.rectTransform.localScale = new Vector3(3.77f, 1f, 1f);
            _wordGlow = Ui.Glow(_word, 0, 0, 150f, Color.clear, 1.8f);
            Place(_wordGlow.rectTransform, middle, new Vector2(0f, 8f), new Vector2(300f, 300f));
            _wordGlow.rectTransform.localScale = new Vector3(3.07f, 1f, 1f);

            Text Line(UiFont font, int size, Vector2 at, float h, float gap = 0f)
            {
                var t = Ui.Label(_word, "", font, size, Color.clear, 0, 0, WordW, h, TextAnchor.MiddleCenter, gap);
                Place(t.rectTransform, middle, at, new Vector2(WordW, h));
                return t;
            }
            Outline Rim(Text t, float by)
            {
                var o = t.gameObject.AddComponent<Outline>();
                o.effectDistance = new Vector2(by, -by);
                return o;
            }
            _wordKanjiDark = Line(UiFont.Kanji, 240, new Vector2(4f, 11f), 340f);
            _wordKanji = Line(UiFont.Kanji, 240, new Vector2(0f, 16f), 340f);
            _wordBrushDark = Ui.Shape(_word, 0, 0, 100, 40, new Vector2[0], Color.black, horizontal: true, name: "BrushDark");
            _wordBrush = Ui.Shape(_word, 0, 0, 100, 40, new Vector2[0], Color.white, horizontal: true, name: "Brush");
            _wordDark = Line(UiFont.Marker, 128, new Vector2(6f, -1f), 240f);
            _wordDarkFx = Rim(_wordDark, 2f);
            _wordRim = Line(UiFont.Marker, 128, new Vector2(0f, 6f), 240f);
            _wordRimFx = Rim(_wordRim, 3.5f);
            _wordText = Line(UiFont.Marker, 128, new Vector2(0f, 6f), 240f);
            _wordSubDark = Line(UiFont.Cond, 28, new Vector2(2f, -100f), 60f, 5.5f);
            _wordSubFx = Rim(_wordSubDark, 1.5f);
            _wordSub = Line(UiFont.Cond, 28, new Vector2(0f, -98f), 60f, 5.5f);
            _wordRainbow.Add(InRainbow(_wordText));
            _wordRainbow.Add(InRainbow(_wordBrush));
            _word.gameObject.SetActive(false);
        }

        void ShowWord(string word, string kanji, string under, WeaponLook look, ArtTier tier)
        {
            if (_word == null) BuildWord();
            foreach (var r in _wordRainbow) r.enabled = tier.Rainbow;
            (_wordLetters, _wordTrim, _wordSize) = (tier.Letters(look), tier.Trim, tier.Size);
            int len = word.Length;
            _wordText.fontSize = _wordRim.fontSize = _wordDark.fontSize = len <= 8 ? 128 : len <= 11 ? 114 : 100;
            _wordText.text = _wordRim.text = _wordDark.text = word;
            _wordKanji.font = _wordKanjiDark.font = KanjiFont(kanji, 240);
            _wordKanji.text = _wordKanjiDark.text = kanji;
            _wordSub.text = _wordSubDark.text = under;

            float bw = Mathf.Clamp(Mathf.Max(len, 6) * 76f + 160f, 560f, 1180f), bx = (WordW - bw) * .5f;
            var stroke = InkBanner.Stroke(0f, 2f, bw, -2f, 10f, InkBanner.SeedOf(word) + 17);
            Ui.Place(_wordBrushDark.rectTransform, bx + 3f, BrushDown + 4f, bw, 40f);
            Ui.Place(_wordBrush.rectTransform, bx, BrushDown, bw, 40f);
            _wordBrushDark.Set(stroke, ArtInk, ArtInk, ArtInk, true);
            _wordBrush.Set(stroke, look.col, look.hot, look.col, true);

            (_wordCol, _wordHot, _wordDeep) = (look.col, look.hot, look.deep);
            _wordT = 0f;
            _word.SetAsLastSibling();
            _word.gameObject.SetActive(true);
            TickWord(0f);
        }

        void TickWord(float dt)
        {
            if (_word == null || !_word.gameObject.activeSelf) return;
            _wordT += dt;
            if (_wordT >= WordSeconds) { _word.gameObject.SetActive(false); return; }
            float t = _wordT, u = t / WordSeconds;
            // in big and tilted, past its size and back; a tight shake as it settles; then thin and gone
            float slam = Mathf.Clamp01(t / .12f), pop = slam < 1f ? Mathf.LerpUnclamped(1.7f, 1f, KMath.Apply(Ease.OutBack, slam)) : 1f + .035f * u;
            float shake = t > .12f && t < .3f ? Mathf.Sin(t * 120f) * 6f * (.3f - t) / .18f : 0f;
            float going = Mathf.Clamp01((u - .74f) / .26f), fade = 1f - going;
            _word.localScale = new Vector3(pop, pop * Mathf.Lerp(1f, .84f, going), 1f) * _wordSize;
            _word.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-6f, -2.5f, slam));
            _word.anchoredPosition = new Vector2(shake, WordY);

            _wordInk.color = Color.Lerp(ArtInk, _wordDeep, .35f).WithA(.7f * fade);
            _wordGlow.color = _wordCol.WithA(Mathf.Lerp(.4f, .24f, Mathf.Clamp01(t / .14f)) * fade);
            _wordKanjiDark.color = ArtInk.WithA(.42f * fade);
            _wordKanji.color = Color.Lerp(_wordCol, _wordHot, .28f).WithA(.32f * fade);
            _wordDark.color = ArtInk.WithA(.86f * fade);
            _wordDarkFx.effectColor = ArtInk.WithA(.62f * fade);
            _wordRim.color = _wordRimFx.effectColor = ArtInk.WithA(.96f * fade);
            _wordText.color = _wordLetters.WithA(fade);
            // the stroke under it is drawn from left to right as it lands
            var brush = new Vector3(KMath.Apply(Ease.OutExpo, Mathf.Clamp01(.35f + t / .09f * .65f)), 1f - .3f * u, 1f);
            _wordBrush.rectTransform.localScale = _wordBrushDark.rectTransform.localScale = brush;
            _wordBrush.color = Color.white.WithA(fade);
            _wordBrushDark.color = Color.white.WithA(.75f * fade);
            _wordSubDark.color = ArtInk.WithA(.92f * fade);
            _wordSubFx.effectColor = ArtInk.WithA(.82f * fade);
            _wordSub.color = _wordTrim.WithA(fade);
        }

        // =====================================================================================================
        // pieces
        // =====================================================================================================

        /// <summary>The rainbow of the Legendary tier, drifting. For letters and lines without an outline of their own.</summary>
        static Rainbow InRainbow(Graphic g)
        {
            var r = g.gameObject.AddComponent<Rainbow>();
            r.saturation = .66f;
            r.speed = .32f;
            return r;
        }

        static RectTransform ArtNode(string name, Transform parent, Vector2 at, Vector2 size, Vector2 pivot)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer)) { layer = 5 };
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(.5f, .5f);
            rt.pivot = pivot;
            rt.anchoredPosition = at;
            rt.sizeDelta = size;
            return rt;
        }

        static GradRect ArtGrad(string name, Transform parent)
        {
            var g = ArtNode(name, parent, Vector2.zero, Vector2.zero, new Vector2(.5f, .5f)).gameObject.AddComponent<GradRect>();
            g.raycastTarget = false;
            return g;
        }

        GradRect Edge(string name, bool top, float inset, float height)
        {
            var g = ArtGrad(name, _band);
            var rt = g.rectTransform;
            float y = top ? 1f : 0f;
            rt.anchorMin = new Vector2(0f, y);
            rt.anchorMax = new Vector2(1f, y);
            rt.pivot = new Vector2(.5f, y);
            rt.sizeDelta = new Vector2(0f, height);
            rt.anchoredPosition = new Vector2(0f, top ? -inset : inset);
            return g;
        }

        static Text ArtText(string name, Transform parent, UiFont font, int size, TextAnchor align, Vector2 at, Vector2 box, Vector2 pivot, Color c)
        {
            var t = ArtNode(name, parent, at, box, pivot).gameObject.AddComponent<Text>();
            t.font = Ui.FontOf(font);
            t.fontSize = size;
            t.alignment = align;
            t.color = c;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.supportRichText = t.raycastTarget = false;
            return t;
        }

        static readonly Dictionary<int, Font> _systemKanji = new();
        static readonly string[] SystemKanji = { "Yu Mincho", "MS PMincho", "MS Mincho", "BIZ UDMincho", "Noto Serif CJK JP", "Yu Gothic UI", "Meiryo", "MS Gothic" };

        /// <summary>One font that has every kanji of the name, so no two of them are drawn by different hands: a brush font of ours, else a system one.</summary>
        static Font KanjiFont(string kanji, int size)
        {
            foreach (var f in new[] { UiFont.Kanji, UiFont.Brush, UiFont.Mincho })
            {
                var font = Ui.FontOf(f);
                bool all = font != null;
                foreach (char c in kanji) all = all && font.HasCharacter(c);
                if (all) return font;
            }
            if (!_systemKanji.TryGetValue(size, out var system) || system == null)
                _systemKanji[size] = system = Font.CreateDynamicFontFromOSFont(SystemKanji, size);
            return system != null ? system : Ui.FontOf(UiFont.Kanji);
        }
    }
}
