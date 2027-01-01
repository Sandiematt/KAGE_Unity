using UnityEngine;
using UnityEngine.UI;

namespace Kage
{
    /// <summary>
    /// The knock-out of Total Eclipse (<see cref="TotalEclipseArt"/>). The whole frame is cut along a seam of two crescents, an S through the place of the blow: the left side goes cold, silver and indigo, the
    /// right side warm, and both turn against each other about that place. Between them it is dark, and the two cut edges are rimmed with the rainbow. They hang a moment, swing home, and the fight is there
    /// again. One mesh on one graphic, on a canvas of its own (<see cref="ScreenPane"/>). Real time.
    /// </summary>
    public partial class Hud
    {
        CrescentShutter _crescentShutter;
        float _crescentIn = -1f;
        bool _crescentTaking;                           // the frame is being taken
        Vector2 _crescentAt;
        WeaponLook _crescentLook;

        /// <summary>The two halves are on the screen.</summary>
        public bool CrescentShutterShowing => _crescentShutter != null && _crescentShutter.Playing;

        /// <summary>The screen splits about a place in the fight, <paramref name="delay"/> seconds from now: long enough for the word to have landed, for it is split with the rest.</summary>
        internal void SplitCrescentShutter(Vector2 at, WeaponLook look, float delay)
        {
            (_crescentAt, _crescentLook, _crescentIn) = (at, look, Mathf.Max(0f, delay));
            if (delay <= 0f) TickCrescentShutter(0f);
        }

        partial void TickCrescentShutter(float dt)
        {
            if (_crescentIn < 0f || GameFeel.paused) return;
            _crescentIn -= dt;
            if (_crescentIn > 0f) return;
            _crescentIn = -1f;
            _crescentTaking = true;
            TakeFrame(() => _crescentTaking, (frame, upsideDown) =>
            {
                _crescentTaking = false;
                if (_crescentShutter == null)
                {
                    _crescentShutter = ScreenPane("Crescent shutter").gameObject.AddComponent<CrescentShutter>();
                    _crescentShutter.Build();
                }
                _crescentShutter.Begin(GlassPoint(_crescentAt), _crescentLook, frame, upsideDown);
                WordIsInTheFrame();
            });
        }

        partial void ClearCrescentShutter()
        {
            _crescentIn = -1f;
            _crescentTaking = false;
            if (_crescentShutter != null) _crescentShutter.Clear();
        }

        /// <summary>The clock of the two halves, and the frame they are cut from.</summary>
        [AddComponentMenu("")]
        sealed class CrescentShutter : MonoBehaviour
        {
            const float Opens = .2f, Holds = .36f, Homes = .34f, Fades = .22f;
            const float HomeAt = Opens + Holds, FadeAt = HomeAt + Homes - .1f, Whole = FadeAt + Fades;

            CrescentHalves _halves;
            RectTransform _root;
            float _t;

            internal bool Playing { get; private set; }

            internal void Build()
            {
                _root = (RectTransform)transform;
                // Unity finds no script asset for a class inside another, so Graphic's own [RequireComponent] does nothing: ArtNode adds the CanvasRenderer
                var node = ArtNode("Halves", _root, Vector2.zero, Vector2.zero, new Vector2(.5f, .5f));
                Stretch(node);
                _halves = node.gameObject.AddComponent<CrescentHalves>();
                _halves.raycastTarget = false;
                gameObject.SetActive(false);
            }

            internal void Begin(Vector2 at, WeaponLook look, RenderTexture frame, bool upsideDown)
            {
                Clear();
                gameObject.SetActive(true);
                transform.SetAsLastSibling();
                _halves.Set(at, _root.rect, look, frame, upsideDown);
                _t = 0f;
                Playing = true;
                Show();
            }

            internal void Clear()
            {
                Playing = false;
                if (_halves != null) _halves.Drop();
                if (gameObject.activeSelf) gameObject.SetActive(false);
            }

            void Update() { if (!GameFeel.paused) Tick(UiDeltaTime); }

            /// <summary>One drawn frame; a gallery in the editor calls it by hand.</summary>
            public void Tick(float dt)
            {
                if (!Playing) return;
                _t += dt;
                if (_t >= Whole) { Clear(); return; }
                Show();
            }

            void Show()
            {
                // open with a jerk and a little too far, drift on while they hang, and swing home before they are gone
                float open = KMath.Apply(Ease.OutBack, Mathf.Clamp01(_t / Opens)) + .05f * Mathf.Clamp01((_t - Opens) / Holds);
                open *= 1f - KMath.Apply(Ease.InOutCubic, Mathf.Clamp01((_t - HomeAt) / Homes));
                _halves.Show(open, 1f - KMath.Smooth01((_t - FadeAt) / Fades), _t);
            }

            void OnDisable() { if (Playing) { Playing = false; if (_halves != null) _halves.Drop(); } }
        }

        /// <summary>
        /// The two halves of the frame in rows from top to bottom, each turned about the place of the blow, with the dark behind them and a rim along each cut. Beyond its edges the picture is carried on by
        /// its last line, so that no corner of the screen is bare as they turn. The rims need plain white beside the picture: the frame lies in a texture with a white strip along its top.
        /// </summary>
        [AddComponentMenu("")]
        sealed class CrescentHalves : MaskableGraphic
        {
            /// <summary>How far each half turns, degrees, and goes to its side; how far the S swings out, and how tall one of its two crescents is.</summary>
            const float Turn = 24f, Part = 46f, Bow = 150f, Tall = 580f;
            const float Far = 2600f;                    // past the furthest corner, from anywhere on the screen
            const int Rows = 44, White = 8;
            static readonly Color Dark = new(.022f, .016f, .05f, 1f), Cold = new(.6f, .72f, 1f, 1f), Warm = new(1f, .8f, .5f, 1f);

            RenderTexture _sheet;
            Rect _screen;
            Vector2 _at, _white;
            Color _silver, _gold;
            bool _upsideDown;
            float _picture = 1f, _half, _open, _alpha, _t;      // the picture's share of the sheet's height, and half a line of it
            readonly float[] _rows = new float[Rows + 3];

            public override Texture mainTexture => _sheet != null ? _sheet : s_WhiteTexture;

            internal void Drop()
            {
                if (_sheet != null) { _sheet.Release(); MeshKit.DestroySafe(_sheet); }
                _sheet = null;
                SetAllDirty();
            }

            protected override void OnDestroy()
            {
                if (_sheet != null) { _sheet.Release(); MeshKit.DestroySafe(_sheet); }
                _sheet = null;
                base.OnDestroy();
            }

            /// <summary>Takes the frame over: it is copied and let go here.</summary>
            internal void Set(Vector2 at, Rect screen, WeaponLook look, RenderTexture frame, bool upsideDown)
            {
                Drop();
                int w = frame.width, h = frame.height, all = h + White;
                try
                {
                    _sheet = GlassTexture(w, all);
                    var was = RenderTexture.active;
                    RenderTexture.active = _sheet;
                    GL.Clear(false, true, Color.white);
                    RenderTexture.active = was;
                    Graphics.CopyTexture(frame, 0, 0, 0, 0, w, h, _sheet, 0, 0, 0, 0);
                }
                finally
                {
                    frame.Release();
                    MeshKit.DestroySafe(frame);
                }
                (_at, _screen, _upsideDown) = (at, screen, upsideDown);
                _white = new Vector2(.5f, (h + White * .5f) / all);
                (_picture, _half) = (h / (float)all, .5f / all);
                (_silver, _gold) = (look.hot, Color.Lerp(look.col, look.hot, .25f));
                // rows at both edges of the screen, where the picture ends, and one far out beyond each
                for (int i = 0; i <= Rows; i++) _rows[i + 1] = Mathf.Lerp(screen.yMin, screen.yMax, i / (float)Rows);
                (_rows[0], _rows[Rows + 2]) = (screen.yMin - Far, screen.yMax + Far);
                SetAllDirty();
            }

            internal void Show(float open, float alpha, float t)
            {
                (_open, _alpha, _t) = (open, alpha, t);
                SetVerticesDirty();
            }

            /// <summary>Where the cut is at a height: the upper crescent bows to the left and the lower one to the right, drawn out to nothing above and below.</summary>
            float Seam(float y)
            {
                float u = Mathf.Clamp((y - _at.y) / Tall, -1f, 1f);
                return _at.x - Bow * Mathf.Sin(Mathf.PI * u) * (1f - u * u);
            }

            Vector2 Uv(Vector2 v)
            {
                float up = Mathf.Clamp01((v.y - _screen.yMin) / Mathf.Max(1f, _screen.height));
                if (_upsideDown) up = 1f - up;
                return new Vector2((v.x - _screen.xMin) / Mathf.Max(1f, _screen.width), Mathf.Clamp(up * _picture, _half, _picture - _half));
            }

            Vector2 Moved(Vector2 v, float side) => _at + KMath.Rot(v - _at, -side * Turn * _open) + new Vector2(side * Part * _open, 0f);

            protected override void OnPopulateMesh(VertexHelper vh)
            {
                vh.Clear();
                if (_sheet == null || _alpha < .004f) return;
                // behind them it is dark, and only while they are apart
                float gap = Mathf.Clamp01(Mathf.Abs(_open) * 6f);
                Color dark = Dark.WithA(_alpha * gap);
                int k = vh.currentVertCount;
                vh.AddVert(new Vector2(_screen.xMin, _screen.yMin), dark, _white);
                vh.AddVert(new Vector2(_screen.xMin, _screen.yMax), dark, _white);
                vh.AddVert(new Vector2(_screen.xMax, _screen.yMax), dark, _white);
                vh.AddVert(new Vector2(_screen.xMax, _screen.yMin), dark, _white);
                vh.AddTriangle(k, k + 1, k + 2);
                vh.AddTriangle(k, k + 2, k + 3);
                for (float side = -1f; side <= 1f; side += 2f)
                {
                    Half(vh, side, gap);
                    Rim(vh, side, 26f, .2f * (GameFeel.reduceFlash ? .4f : 1f) * gap, true);
                    Rim(vh, side, 5.5f, gap, false);
                }
            }

            /// <summary>One side of the frame, from the cut out past the edge of the screen. It is darkest along the cut.</summary>
            void Half(VertexHelper vh, float side, float gap)
            {
                Color tone = Color.Lerp(Color.white, side < 0f ? Cold : Warm, gap).WithA(_alpha), shade = Color.Lerp(tone, tone * .5f, gap * .8f).WithA(_alpha);
                int first = vh.currentVertCount;
                for (int i = 0; i < _rows.Length; i++)
                {
                    float y = _rows[i], x = Seam(y);
                    Vector2 cut = new(x, y), by = new(x + side * 90f, y), far = new(x + side * Far, y);
                    vh.AddVert(Moved(cut, side), shade, Uv(cut));
                    vh.AddVert(Moved(by, side), tone, Uv(by));
                    vh.AddVert(Moved(far, side), tone, Uv(far));
                    if (i == 0) continue;
                    int a = first + i * 3 - 3, b = a + 3;
                    for (int q = 0; q < 2; q++)
                    {
                        vh.AddTriangle(a + q, b + q, b + q + 1);
                        vh.AddTriangle(a + q, b + q + 1, a + q + 1);
                    }
                }
            }

            /// <summary>The cut edge in every colour, running along it; the soft one lies under it on the dark side.</summary>
            void Rim(VertexHelper vh, float side, float width, float alpha, bool soft)
            {
                if (alpha < .004f) return;
                int first = vh.currentVertCount;
                for (int i = 0; i < _rows.Length; i++)
                {
                    float y = _rows[i], x = Seam(y);
                    Color c = Color.Lerp(Color.HSVToRGB(Mathf.Repeat(y / 620f + (side < 0f ? .5f : 0f) + _t * .35f, 1f), .62f, 1f), side < 0f ? _silver : _gold, .3f);
                    Vector2 on = new(x, y), off = new(soft ? x - side * width : x + side * width, y);
                    vh.AddVert(Moved(on, side), c.WithA(alpha * _alpha), _white);
                    vh.AddVert(Moved(off, side), c.WithA(soft ? 0f : alpha * _alpha), _white);
                    if (i == 0) continue;
                    int a = first + i * 2 - 2;
                    vh.AddTriangle(a, a + 2, a + 3);
                    vh.AddTriangle(a, a + 3, a + 1);
                }
            }
        }
    }
}
