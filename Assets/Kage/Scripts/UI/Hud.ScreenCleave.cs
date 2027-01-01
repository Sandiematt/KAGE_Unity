using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Kage
{
    /// <summary>
    /// The screen cut in three (Severed Horizon, <see cref="CleaveScreen"/>), for its knock-out: the whole frame, HUD and all, is taken as it stands. Two rails go through it side by
    /// side on a slant, one of ink with gold in its cracks and one of pearl. What lies between them slides along the cut, the two others give way a little, and under them is
    /// nothing but black with a few mirror shards in it. It stands dead still for just under half a second. Then all of it snaps shut on one white hairline, and that goes out.
    /// It is one mesh on a canvas of its own over the HUD's, as the glass is (Hud.Shatter.cs), and runs on real time.
    /// </summary>
    public partial class Hud
    {
        Cleave _cleave;
        float _cleaveIn = -1f, _cleaveWay = 1f;
        bool _cleaving;                                 // the frame is being taken
        Vector2 _cleaveAt;

        /// <summary>The frame is cut in three, or the line of it is still there.</summary>
        public bool ScreenCleft => _cleave != null && _cleave.Playing;

        /// <summary>
        /// The screen is cut through near a place in the fight, <paramref name="delay"/> real seconds from now. <paramref name="way"/>: 1 for a cut that rises to the right, -1 to
        /// the left.
        /// </summary>
        internal void CleaveScreen(Vector2 at, float way, float delay)
        {
            (_cleaveAt, _cleaveWay, _cleaveIn) = (at, way < 0f ? -1f : 1f, Mathf.Max(0f, delay));
            if (delay <= 0f) TickScreenCleave(0f);
        }

        partial void TickScreenCleave(float dt)
        {
            if (_cleaveIn < 0f || GameFeel.paused) return;
            _cleaveIn -= dt;
            if (_cleaveIn > 0f) return;
            _cleaveIn = -1f;
            _cleaving = true;
            TakeFrame(() => _cleaving, (frame, upsideDown) =>
            {
                _cleaving = false;
                CleavePane().Begin(GlassPoint(_cleaveAt), _cleaveWay, frame, upsideDown);
                WordIsInTheFrame();
            });
        }

        partial void ClearScreenCleave()
        {
            _cleaveIn = -1f;
            _cleaving = false;
            if (_cleave != null) _cleave.Clear();
        }

        Cleave CleavePane()
        {
            if (_cleave != null) return _cleave;
            _cleave = ScreenPane("Cleave").gameObject.AddComponent<Cleave>();
            _cleave.Build();
            return _cleave;
        }

        /// <summary>Its clock.</summary>
        [AddComponentMenu("")]
        sealed class Cleave : MonoBehaviour
        {
            /// <summary>Seconds: the rails go through, the strips slide, all of it stands still, it snaps shut, and the hairline goes out.</summary>
            const float Cuts = .05f, Slides = .1f, Stands = .45f, Shuts = .07f, GoesOut = .17f;
            const float Shut = Cuts + Slides + Stands + Shuts, Whole = Shut + GoesOut;

            CleaveGraphic _picture;
            float _t;

            internal bool Playing { get; private set; }

            internal void Build()
            {
                // Unity finds no script asset for a class inside another, so Graphic's own [RequireComponent] does nothing: ArtNode adds the CanvasRenderer
                var node = ArtNode("Strips", transform, Vector2.zero, Vector2.zero, new Vector2(.5f, .5f));
                Stretch(node);
                _picture = node.gameObject.AddComponent<CleaveGraphic>();
                _picture.raycastTarget = false;
                gameObject.SetActive(false);
            }

            internal void Begin(Vector2 at, float way, RenderTexture frame, bool upsideDown)
            {
                Clear();
                gameObject.SetActive(true);
                transform.SetAsLastSibling();
                Playing = true;
                _t = 0f;
                _picture.Set(((RectTransform)transform).rect, at, way, frame, upsideDown);
                Show();
            }

            internal void Clear()
            {
                Playing = false;
                if (_picture != null) _picture.Drop();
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
                float cut = KMath.Apply(Ease.OutCubic, Mathf.Clamp01(_t / Cuts)), slid = KMath.Apply(Ease.OutExpo, Mathf.Clamp01((_t - Cuts) / Slides));
                float shut = KMath.Apply(Ease.InCubic, Mathf.Clamp01((_t - Cuts - Slides - Stands) / Shuts));
                _picture.Show(cut, slid * (1f - shut), shut, Mathf.Clamp01((_t - Shut) / GoesOut));
            }
        }

        /// <summary>
        /// The black, the shards in it, the three strips of the frame and the two rails, in one mesh. What is not the picture needs plain white beside it, so the frame lies in a
        /// texture with a white strip along its top, as the glass has it.
        /// </summary>
        [AddComponentMenu("")]
        sealed class CleaveGraphic : MaskableGraphic
        {
            const int White = 8;                            // rows of the strip
            const float Slant = 33f, Half = 132f;           // degrees, and half the middle strip, in the canvas's units
            const float Slide = 95f, Give = 30f;            // how far the middle one goes along the cut, and the others away from it
            const float Kuro = 11f, Shiro = 9f;             // half of each rail
            const int Kinks = 30, Shards = 26;

            static readonly Color Ink = Hex("#07040b"), Lilac = Hex("#8f86b8"), Gold = Hex("#ffc63f"), Hot = Hex("#fff3c4"), Pearl = Hex("#fdfcff"), Shade = Hex("#b9b6d6"), Ice = Hex("#9fe6ff"), Rose = Hex("#ffb4dc");

            readonly List<Vector2>[] _strips = { new(8), new(8), new(8) };     // over the cut, between the rails, under it
            RenderTexture _sheet;
            Rect _screen;
            Vector2 _white, _at, _d, _n;
            float _tall, _length;
            bool _upsideDown;
            float _cut, _slid, _shut, _out;

            public override Texture mainTexture => _sheet != null ? _sheet : s_WhiteTexture;

            internal void Drop()
            {
                if (_sheet != null) { _sheet.Release(); MeshKit.DestroySafe(_sheet); }
                _sheet = null;
            }

            protected override void OnDestroy()
            {
                Drop();
                base.OnDestroy();
            }

            /// <summary>Takes the frame: it is copied beside the white strip, and let go of.</summary>
            internal void Set(Rect screen, Vector2 at, float way, RenderTexture frame, bool upsideDown)
            {
                Drop();
                int w = frame.width, h = frame.height, all = h + White;
                _sheet = GlassTexture(w, all);
                var was = RenderTexture.active;
                RenderTexture.active = _sheet;
                GL.Clear(false, true, Color.white);
                RenderTexture.active = was;
                Graphics.CopyTexture(frame, 0, 0, 0, 0, w, h, _sheet, 0, 0, 0, 0);
                frame.Release();
                MeshKit.DestroySafe(frame);
                _white = new Vector2(.5f, (h + White * .5f) / all);
                _tall = h / (float)all;
                (_screen, _upsideDown) = (screen, upsideDown);
                // through the foe, but never so near an edge that one of the strips is missing
                _at = Vector2.Lerp(screen.center, at, .6f);
                _d = KMath.Dir(way > 0f ? Slant : 180f - Slant);
                _n = new Vector2(-_d.y, _d.x);
                if (_n.y < 0f) _n = -_n;
                _length = screen.width + screen.height;
                Clip(_strips[0], Half, float.MaxValue);
                Clip(_strips[1], -Half, Half);
                Clip(_strips[2], float.MinValue, -Half);
                SetAllDirty();
            }

            /// <summary>The part of the screen that lies between two distances from the middle of the cut.</summary>
            void Clip(List<Vector2> into, float from, float to)
            {
                var corners = new List<Vector2> { new(_screen.xMin, _screen.yMin), new(_screen.xMax, _screen.yMin), new(_screen.xMax, _screen.yMax), new(_screen.xMin, _screen.yMax) };
                if (from > float.MinValue) corners = Kept(corners, _n, from);
                if (to < float.MaxValue) corners = Kept(corners, -_n, -to);
                into.Clear();
                into.AddRange(corners);
            }

            List<Vector2> Kept(List<Vector2> all, Vector2 n, float from)
            {
                var kept = new List<Vector2>();
                for (int i = 0; i < all.Count; i++)
                {
                    Vector2 a = all[i], b = all[(i + 1) % all.Count];
                    float x = Vector2.Dot(a - _at, n) - from, y = Vector2.Dot(b - _at, n) - from;
                    if (x >= 0f) kept.Add(a);
                    if (x >= 0f != y >= 0f) kept.Add(Vector2.Lerp(a, b, x / (x - y)));
                }
                return kept;
            }

            /// <summary><paramref name="cut"/>: how far the rails are through; <paramref name="slid"/>: how far the strips are out of place; <paramref name="shut"/>: how near it is to the
            /// hairline; <paramref name="gone"/>: how much of that has gone out.</summary>
            internal void Show(float cut, float slid, float shut, float gone)
            {
                (_cut, _slid, _shut, _out) = (cut, slid, shut, gone);
                SetVerticesDirty();
            }

            Vector2 Uv(Vector2 v)
            {
                float up = (v.y - _screen.yMin) / _screen.height, edge = .5f * (1f - _tall) / White;
                if (_upsideDown) up = 1f - up;
                return new Vector2((v.x - _screen.xMin) / _screen.width, Mathf.Clamp(up * _tall, edge, _tall - edge));
            }

            protected override void OnPopulateMesh(VertexHelper vh)
            {
                vh.Clear();
                if (_sheet == null) return;
                float light = GameFeel.reduceFlash ? .4f : 1f;
                if (_shut < 1f)
                {
                    Nothing(vh);
                    Strip(vh, _strips[0], _n * (Give * _slid));
                    Strip(vh, _strips[2], _n * (-Give * _slid));
                    Strip(vh, _strips[1], _d * (Slide * _slid));
                    // each rail on the edge of the strip that gave way; as it shuts, both run together
                    float off = (Half + Give * _slid) * (1f - _shut), thin = 1f - .8f * _shut;
                    KuroRail(vh, _at + _n * (off + Kuro * thin), Kuro * thin);
                    ShiroRail(vh, _at - _n * (off + Shiro * thin), Shiro * thin);
                }
                if (_shut <= .35f) return;
                // the one hairline, drawn in from both its ends
                float a = (_shut - .35f) / .65f * (1f - _out * _out) * light, half = 2.6f * (1f - .75f * _out), reach = _length * (1f - KMath.Apply(Ease.InCubic, _out));
                Line(vh, _at, reach, half * 4f, Pearl.WithA(.2f * a));
                Line(vh, _at, reach, half, Color.white.WithA(a));
            }

            void Strip(VertexHelper vh, List<Vector2> q, Vector2 by)
            {
                if (q.Count < 3) return;
                int k = vh.currentVertCount;
                foreach (var v in q) vh.AddVert(v + by, Color.white, Uv(v));
                for (int i = 1; i < q.Count - 1; i++) vh.AddTriangle(k, k + i, k + i + 1);
            }

            // Pure black, and mirror shards where the cut lays it open: along both rails, and at the end the middle strip has left.
            void Nothing(VertexHelper vh)
            {
                Quad(vh, new Vector2(_screen.xMin, _screen.yMin), new Vector2(_screen.xMin, _screen.yMax), new Vector2(_screen.xMax, _screen.yMax), new Vector2(_screen.xMax, _screen.yMin), Color.black);
                if (_slid < .05f) return;
                float back = Reach(-_d);
                for (int i = 0; i < Shards; i++)
                {
                    float h = Vfx.Hash(i, 5.1f), g = Vfx.Hash(i, 6.3f), size = (7f + 12f * Vfx.Hash(i, 7.7f)) * _slid;
                    Vector2 p;
                    if (i < 10) { p = _at - _d * (back - Slide * (.1f + .75f * h)) + _n * ((g * 2f - 1f) * (Half - 12f)); size *= 1.7f; }
                    else p = _at + _d * ((i - 17.5f) / 8.5f * back * .95f + 40f * (h - .5f)) + _n * ((i % 2 == 0 ? 1f : -1f) * (Half + Give * (.35f + .3f * g)));
                    Vector2 d = KMath.Dir(360f * Vfx.Hash(i, 8.9f)), n = new(-d.y * .7f, d.x * .7f);
                    Color one = i % 3 == 0 ? Ice : i % 3 == 1 ? Rose : Pearl;
                    Tri(vh, p + d * size, p - d * (size * .6f) + n * size, p - d * (size * .7f) - n * (size * .7f), Pearl, one, Shade);
                }
            }

            /// <summary>How far it is from the middle of the cut to the edge of the screen, that way.</summary>
            float Reach(Vector2 d)
            {
                float x = Mathf.Abs(d.x) < 1e-4f ? float.MaxValue : ((d.x > 0f ? _screen.xMax : _screen.xMin) - _at.x) / d.x;
                float y = Mathf.Abs(d.y) < 1e-4f ? float.MaxValue : ((d.y > 0f ? _screen.yMax : _screen.yMin) - _at.y) / d.y;
                return Mathf.Min(x, y);
            }

            void KuroRail(VertexHelper vh, Vector2 at, float half)
            {
                Line(vh, at, Run, half + 2.5f, Lilac);
                Line(vh, at, Run, half, Ink);
                // the gold in it: one crack with hard corners from end to end
                Vector2 was = default;
                for (int i = 0; i <= Kinks; i++)
                {
                    float t = (i + .6f * (Vfx.Hash(i, 2.3f) - .5f)) / Kinks * 2f - 1f;
                    Vector2 p = at + _d * (t * Run) + _n * ((i % 2 == 0 ? 1f : -1f) * half * (.25f + .6f * Vfx.Hash(i, 3.1f)));
                    if (i > 0)
                    {
                        Piece(vh, was, p, 2.4f * half / Kuro, Gold);
                        Piece(vh, was, p, 1f * half / Kuro, Hot);
                    }
                    was = p;
                }
            }

            void ShiroRail(VertexHelper vh, Vector2 at, float half)
            {
                Line(vh, at, Run, half + 2.5f, Ink);
                Line(vh, at, Run, half, Shade);
                Line(vh, at + _n * (half * .2f), Run, half * .8f, Pearl);
                Line(vh, at - _n * (half * .35f), Run, half * .14f, Ice);
                Line(vh, at - _n * (half * .05f), Run, half * .1f, Lilac);
                Line(vh, at + _n * (half * .25f), Run, half * .14f, Rose);
            }

            float Run => _length * _cut;

            /// <summary>A straight line along the cut, as far either way as <paramref name="reach"/>.</summary>
            void Line(VertexHelper vh, Vector2 at, float reach, float half, Color c) => Piece(vh, at - _d * reach, at + _d * reach, half, c);

            void Piece(VertexHelper vh, Vector2 a, Vector2 b, float half, Color c)
            {
                if ((b - a).sqrMagnitude < 1e-4f || half < .05f) return;
                Vector2 side = Vector2.Perpendicular(b - a).normalized * half;
                Quad(vh, a + side, a - side, b - side, b + side, c);
            }

            void Quad(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color col)
            {
                int k = vh.currentVertCount;
                vh.AddVert(a, col, _white);
                vh.AddVert(b, col, _white);
                vh.AddVert(c, col, _white);
                vh.AddVert(d, col, _white);
                vh.AddTriangle(k, k + 1, k + 2);
                vh.AddTriangle(k, k + 2, k + 3);
            }

            void Tri(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Color ca, Color cb, Color cc)
            {
                int k = vh.currentVertCount;
                vh.AddVert(a, ca, _white);
                vh.AddVert(b, cb, _white);
                vh.AddVert(c, cc, _white);
                vh.AddTriangle(k, k + 1, k + 2);
            }
        }
    }
}
