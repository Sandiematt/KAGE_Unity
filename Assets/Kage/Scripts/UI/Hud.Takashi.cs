using UnityEngine;
using UnityEngine.UI;

namespace Kage
{
    public partial class Hud
    {
        enum Verse { Invocation, Warning, Eclipse, Negative, Erased, Break }
        readonly Scroll[] _verses = new Scroll[12];         // the second six for his echo

        Scroll Pane(Verse verse)
        {
            bool echo = Vfx.Hollow;
            int i = (int)verse + (echo ? 6 : 0);
            if (_verses[i] == null)
            {
                var page = ScreenPane("Takashi " + verse + (echo ? " hollow" : "")).gameObject.AddComponent<Scroll>();
                page.Echo = echo;
                page.Build(verse);
                _verses[i] = page;
            }
            return _verses[i];
        }

        internal void DomainInvocation(float seconds) => Pane(Verse.Invocation).Begin(seconds, "無言の残響", "DOMAIN EXPANSION: INFINITE SILENCE", "boss_takashi_stage_seal");
        internal void TakashiRageWarning(float seconds) => Pane(Verse.Warning).Begin(seconds, "父・日蝕", "", "boss_takashi_stage_warning");
        internal void TakashiRageWord(string word) => Pane(Verse.Eclipse).Begin(.96f, word, "", "boss_takashi_stage_word");
        internal void SilenceBreaks(Vector2 at) => Pane(Verse.Break).Begin(1, "", "", null);

        internal void NegativeFrames(int frames)
        {
            if (GameFeel.reduceFlash || frames <= 0) return;
            var pane = Pane(Verse.Negative);
            if (pane.Pending || pane.gameObject.activeSelf) return;
            pane.Pending = true;
            TakeFrame(() => pane != null && pane.Pending, (frame, flip) =>
            {
                pane.Begin(Mathf.Clamp(frames, 2, 3) / 60f, "", "", "boss_takashi_stage_negative");
                pane.Negative(frame, flip);
            });
        }

        internal void EraseScreen(Vector2 at, float way)
        {
            var pane = Pane(Verse.Erased);
            pane.Pending = true;
            TakeFrame(() => pane != null && pane.Pending, (frame, flip) =>
            {
                pane.Begin(1.24f, "忘", "ERASED", "boss_takashi_stage_erase");
                pane.Split(frame, flip, GlassPoint(at), way);
            });
        }

        /// <summary>One clock per impression. The drawing can be held by hit-stop while the ink continues spreading.</summary>
        [AddComponentMenu("")]
        sealed class Scroll : MonoBehaviour
        {
            internal bool Pending, Echo;
            Color Gold => Echo ? EchoPalette.Of(Brushwork.Gold) : Brushwork.Gold;
            Color Pale => Echo ? EchoPalette.Of(Brushwork.Pale) : Brushwork.Pale;
            Verse _kind;
            RectTransform _root, _type;
            CanvasGroup _paper, _ink;
            Text _title, _caption;
            Shadow _bleed;
            RawImage _upper, _lower;
            RenderTexture _still;
            Texture2D _print;
            Brushwork _brush;
            string _word;
            float _time, _duration, _y, _way;

            internal void Build(Verse kind)
            {
                _kind = kind;
                _root = (RectTransform)transform;
                _paper = gameObject.AddComponent<CanvasGroup>();
                _paper.blocksRaycasts = _paper.interactable = false;
                if (kind == Verse.Erased)
                {
                    var black = Ui.Fill(transform, "Nothing").gameObject.AddComponent<Image>();
                    black.raycastTarget = false;
                    black.color = Color.black;
                    _lower = Photo();
                }
                if (kind is Verse.Negative or Verse.Erased) _upper = Photo();
                if (kind != Verse.Negative)
                {
                    _brush = Ui.Fill(transform, "Ink").gameObject.AddComponent<Brushwork>();
                    _brush.rectTransform.pivot = Vector2.one * .5f;
                    _brush.raycastTarget = false;
                    _brush.kind = kind;
                    _brush.echo = Echo;
                }
                if (kind is not (Verse.Negative or Verse.Break))
                {
                    bool english = kind == Verse.Eclipse, erased = kind == Verse.Erased;
                    _type = ArtNode("Inscription", transform, default, default, Vector2.one * .5f);
                    _ink = _type.gameObject.AddComponent<CanvasGroup>();
                    Text Letter(UiFont font, int size, float y, Color color) =>
                        ArtText("Impression", _type, font, size, TextAnchor.MiddleCenter, Vector2.up * y, new Vector2(1700, 420), Vector2.one * .5f, color);
                    _title = Letter(english ? UiFont.Marker : UiFont.Kanji, erased ? 258 : english ? 182 : 192, erased ? 42 : kind == Verse.Invocation ? 34 : 0, Pale);
                    _caption = Letter(UiFont.TitleHeavy, erased ? 55 : 34, erased ? -130 : -105, Gold);
                    _bleed = _title.gameObject.AddComponent<Shadow>();
                }
                gameObject.SetActive(false);
            }

            RawImage Photo()
            {
                var image = Ui.Fill(transform, "Still").gameObject.AddComponent<RawImage>();
                image.raycastTarget = false;
                return image;
            }

            internal void Begin(float duration, string word, string caption, string sound)
            {
                Pending = false;
                if (sound != null) KageGame.I?.Audio?.PlayKey(sound);
                gameObject.SetActive(true);
                transform.SetAsLastSibling();
                (_time, _duration, _word) = (0, Mathf.Max(.01f, duration), word);
                if (_caption != null) _caption.text = caption;
                Tick(0);
            }

            // Posterise one small proof of the frame. There is no pass on the live camera.
            internal void Negative(RenderTexture frame, bool flip)
            {
                int w = Mathf.Min(frame.width, 720), h = Mathf.RoundToInt(w * (float)frame.height / frame.width);
                var proof = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32);
                var before = RenderTexture.active;
                Graphics.Blit(frame, proof);
                RenderTexture.active = proof;
                if (_print == null || _print.width != w || _print.height != h)
                {
                    if (_print != null) MeshKit.DestroySafe(_print);
                    _print = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
                }
                _print.ReadPixels(new Rect(0, 0, w, h), 0, 0, false);
                RenderTexture.active = before;
                RenderTexture.ReleaseTemporary(proof);
                frame.Release();
                MeshKit.DestroySafe(frame);
                var pixels = _print.GetRawTextureData<Color32>();
                Color32 black = Color.black, white = Color.white, gold = Gold;
                for (int i = 0; i < pixels.Length; i++)
                {
                    var p = pixels[i];
                    int l = p.r * 3 + p.g * 6 + p.b;
                    pixels[i] = l < 390 ? white : l > 1080 ? black : gold;
                }
                _print.Apply(false);
                _upper.uvRect = flip ? new Rect(0, 1, 1, -1) : new Rect(0, 0, 1, 1);
                _upper.texture = _print;
            }

            internal void Split(RenderTexture frame, bool flip, Vector2 at, float way)
            {
                Drop();
                _still = frame;
                _way = Mathf.Sign(way);
                _y = Mathf.Clamp(at.y, -.18f * _root.rect.height, .18f * _root.rect.height);
                float mid = .5f + _y / _root.rect.height;
                void Half(RawImage image, float lo, float hi)
                {
                    var rt = image.rectTransform;
                    rt.anchorMin = new Vector2(0, lo);
                    rt.anchorMax = new Vector2(1, hi);
                    rt.sizeDelta = rt.anchoredPosition = default;
                    image.texture = frame;
                    image.uvRect = new Rect(0, flip ? 1 - lo : lo, 1, flip ? lo - hi : hi - lo);
                }
                Half(_upper, mid, 1);
                Half(_lower, 0, mid);
                Tick(0);
            }

            void Drop()
            {
                if (_still == null) return;
                _still.Release();
                MeshKit.DestroySafe(_still);
                _still = null;
            }

            void OnDisable() => Drop();
            void OnDestroy() { Drop(); if (_print != null) MeshKit.DestroySafe(_print); }
            void Update() { if (!GameFeel.paused) Tick(UiDeltaTime); }

            public void Tick(float dt)
            {
                // The still arrives after presentation. Count the next two or three draws, even on a slow frame.
                if (_kind == Verse.Negative)
                {
                    if (dt > 0) _time += 1f / 60f;
                    if (_time > _duration + .001f) gameObject.SetActive(false);
                    return;
                }
                _time += dt;
                float t = _time / _duration;
                if (t >= 1) { gameObject.SetActive(false); return; }
                _paper.alpha = Mathf.Clamp01((1 - t) * 5);
                bool first = _kind == Verse.Invocation && t < .38f;
                float beat = _kind == Verse.Invocation && !first ? t - .38f : t;
                float slide = KMath.Apply(Ease.OutCubic, Mathf.Clamp01((_time - .045f) * 6));
                float scale = Mathf.Min(_root.rect.width / 1480, _root.rect.height / 1080);
                if (_kind == Verse.Erased)
                {
                    var shift = new Vector2(_way * 121, 208) * (slide * scale);
                    _upper.rectTransform.anchoredPosition = shift;
                    _lower.rectTransform.anchoredPosition = -shift;
                    beat = t - .105f;
                }
                else _y = _kind == Verse.Warning ? _root.rect.height * .21f : _kind == Verse.Break ? _root.rect.height * .16f :
                    _kind == Verse.Invocation ? _root.rect.height * -.30f : 0;      // under his hands: the seal and his face are what the camera has gone in for
                if (_kind == Verse.Invocation) scale *= .74f;
                if (_type != null)
                {
                    _title.text = first ? "領域展開" : _word;
                    _title.color = first || _kind == Verse.Erased ? Gold : Pale;
                    _caption.enabled = !first;
                    _type.anchoredPosition = Vector2.up * (_y + (first ? -16 : 0));
                    float wet = Mathf.Clamp01(beat * 3.5f);
                    _bleed.effectDistance = new Vector2(-2 - wet * 2, -3 - wet * 5);
                    _bleed.effectColor = (Echo ? EchoPalette.Of(new Color(.66f, .24f, .025f)) : new Color(.66f, .24f, .025f)).WithA(.88f - .33f * wet);
                    _type.localScale = Vector3.one * (scale * (1 + .58f * Mathf.Pow(Mathf.Clamp01(1 - beat * 9), 3) + .035f * beat));
                    _ink.alpha = Mathf.Clamp01(beat * 38);
                }
                _brush.Show(t, _y, scale, slide);
            }
        }
    }
}
