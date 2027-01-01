using UnityEngine;
using UnityEngine.UI;

namespace Kage
{
    /// <summary>
    /// The knock-out of Ryūjin's rage art: the whole frame, word and all, parts like the fork it was struck with. Two jagged seams run down it from top to bottom, and it stands for an instant in ink and
    /// violet; then the middle of it is driven down and the two sides are thrown up, and lightning goes across the two dark gaps between them. What is left of it runs down the screen as rain, and the
    /// fight goes on behind. One mesh for the frame and one for what is drawn over it. It runs on real time.
    /// </summary>
    public partial class Hud
    {
        StormPane _stormSplit;
        float _stormSplitIn = -1f;
        bool _stormSplitTaking;                         // the frame is being taken
        Vector2 _stormSplitAt;
        WeaponLook _stormSplitLook;

        /// <summary>The parted frame is on the screen.</summary>
        public bool StormSplitShowing => _stormSplit != null && _stormSplit.Playing;

        /// <summary>The screen parts in three over a place in the fight, <paramref name="delay"/> seconds from now.</summary>
        internal void SplitStorm(Vector2 at, WeaponLook look, float delay)
        {
            (_stormSplitAt, _stormSplitLook, _stormSplitIn) = (at, look, Mathf.Max(0f, delay));
            if (delay <= 0f) TickStormSplit(0f);
        }

        partial void TickStormSplit(float dt)
        {
            if (_stormSplitIn < 0f || GameFeel.paused) return;
            _stormSplitIn -= dt;
            if (_stormSplitIn > 0f) return;
            _stormSplitIn = -1f;
            _stormSplitTaking = true;
            TakeFrame(() => _stormSplitTaking, (frame, upsideDown) =>
            {
                _stormSplitTaking = false;
                if (_stormSplit == null)
                {
                    _stormSplit = ScreenPane("StormSplit").gameObject.AddComponent<StormPane>();
                    _stormSplit.Build();
                }
                _stormSplit.Begin(GlassPoint(_stormSplitAt), _stormSplitLook, frame, upsideDown);
                WordIsInTheFrame();
            });
        }

        partial void ClearStormSplit()
        {
            _stormSplitIn = -1f;
            _stormSplitTaking = false;
            if (_stormSplit != null) _stormSplit.Clear();
        }

        // =====================================================================================================
        // the pane
        // =====================================================================================================

        /// <summary>The frame it took, the two graphics, and their clock.</summary>
        [AddComponentMenu("")]
        sealed class StormPane : MonoBehaviour
        {
            /// <summary>The seams run down, the frame flashes, and is thrown apart; the gaps are alight until <see cref="Falls"/>, and the last of the rain is gone at the end.</summary>
            internal const float Seams = .07f, Thrown = .12f, Lit = .45f, Falls = Thrown + Lit, Seconds = Falls + .62f;

            StormFrame _panels;
            StormBolts _bolts;
            RenderTexture _frame;
            float _t, _dur;
            bool _jolted;

            internal bool Playing => _t < _dur;

            internal void Build()
            {
                var root = (RectTransform)transform;
                T Add<T>(string name) where T : Graphic
                {
                    var node = ArtNode(name, root, Vector2.zero, Vector2.zero, new Vector2(.5f, .5f));
                    Stretch(node);
                    var g = node.gameObject.AddComponent<T>();
                    g.raycastTarget = false;
                    return g;
                }
                _panels = Add<StormFrame>("Panels");
                _bolts = Add<StormBolts>("Lightning");
                gameObject.SetActive(false);
            }

            internal void Begin(Vector2 at, WeaponLook look, RenderTexture frame, bool upsideDown)
            {
                Clear();
                gameObject.SetActive(true);
                transform.SetAsLastSibling();
                (_t, _dur, _frame, _jolted) = (0f, Seconds, frame, false);
                _panels.Set(at, ((RectTransform)transform).rect, frame, upsideDown, look);
                _bolts.Set(_panels, look);
                Show();
            }

            internal void Clear()
            {
                _t = _dur = 0f;
                if (_panels != null) _panels.Drop();
                if (_frame != null) { _frame.Release(); MeshKit.DestroySafe(_frame); }
                _frame = null;
                if (gameObject.activeSelf) gameObject.SetActive(false);
            }

            void Update() { if (!GameFeel.paused) Tick(UiDeltaTime); }

            /// <summary>One drawn frame; a gallery in the editor calls it by hand.</summary>
            public void Tick(float dt)
            {
                if (!Playing) return;
                _t += dt;
                if (!Playing) { Clear(); return; }
                if (_t >= Thrown && !_jolted)
                {
                    _jolted = true;
                    GameFeel.Shake(.5f);
                }
                Show();
            }

            void Show()
            {
                _panels.Show(_t);
                _bolts.Show(_t);
            }

            void OnDestroy() { if (_frame != null) { _frame.Release(); MeshKit.DestroySafe(_frame); } }
        }

        // =====================================================================================================
        // the three panels
        // =====================================================================================================

        /// <summary>
        /// The frame in three, in one mesh: each panel a grid whose sides follow the seams, and the dark behind them. The columns of the grid are what runs down as rain in the end: each goes at a time of
        /// its own, draws in to a streak and falls.
        /// </summary>
        [AddComponentMenu("")]
        sealed class StormFrame : MaskableGraphic
        {
            internal const int Rows = 15;
            const int Columns = 20;
            const float Down = 70f, Up = 45f, Apart = 42f;             // the canvas's units: how far the middle goes down, the sides up, and each side from the middle

            /// <summary>The seams at rest, x at each knot from the top to the bottom.</summary>
            internal readonly float[] left = new float[Rows + 1], right = new float[Rows + 1];
            internal Rect Screen { get; private set; }
            internal float Gone { get; private set; }                   // 0 to 1, of the falling
            readonly float[] _late = new float[Columns * 3], _quick = new float[Columns * 3];
            RenderTexture _frame;
            bool _upsideDown;
            Color _tint;
            float _t, _leftAt, _rightAt;

            public override Texture mainTexture => _frame != null ? _frame : s_WhiteTexture;

            internal void Drop() => _frame = null;

            internal void Set(Vector2 at, Rect screen, RenderTexture frame, bool upsideDown, WeaponLook look)
            {
                (Screen, _frame, _upsideDown, _tint, _t, Gone) = (screen, frame, upsideDown, look.col, 0f, 0f);
                // the middle panel stands over the place of the blow, and neither side is ever less than a fifth of the screen
                float half = screen.width * .155f, x = Mathf.Clamp(at.x, screen.xMin + screen.width * .2f + half, screen.xMax - screen.width * .2f - half);
                var random = new System.Random(frame.width * 31 + Mathf.RoundToInt(x));
                (_leftAt, _rightAt) = (x - half, x + half);
                float S() => (float)random.NextDouble() * 2f - 1f;
                for (int i = 0; i <= Rows; i++)
                {
                    // hard corners, one way and then the other
                    float side = i % 2 == 0 ? 1f : -1f;
                    left[i] = _leftAt + side * (18f + 13f * S());
                    right[i] = _rightAt - side * (18f + 13f * S());
                }
                for (int i = 0; i < _late.Length; i++) (_late[i], _quick[i]) = (.26f * (.5f + .5f * S()), 1f + .45f * S());
                SetAllDirty();
            }

            /// <summary>How far a panel has been thrown: -1, 0 or 1 from the left.</summary>
            internal Vector2 Offset(int panel, float t)
            {
                float u = Mathf.Clamp01((t - StormPane.Thrown) / .1f), go = t < StormPane.Thrown ? 0f : KMath.Apply(Ease.OutBack, u);
                // a last tremor in it while the gaps are alight
                float shiver = t > StormPane.Thrown + .1f && t < StormPane.Falls && !GameFeel.reduceFlash ? 2.5f * Mathf.Sin(t * 95f + panel * 2f) * (StormPane.Falls - t) / StormPane.Lit : 0f;
                return panel == 0 ? new Vector2(0f, -Down * go + shiver) : new Vector2(panel * Apart * go, Up * go - shiver);
            }

            internal void Show(float t)
            {
                _t = t;
                Gone = Mathf.Clamp01((t - StormPane.Falls) / (StormPane.Seconds - StormPane.Falls));
                SetVerticesDirty();
            }

            protected override void OnPopulateMesh(VertexHelper vh)
            {
                vh.Clear();
                if (_frame == null) return;
                // ink and violet: what is bright in the frame is left in the colour of the weapon, and all else is black
                bool soft = GameFeel.reduceFlash;
                float stark = _t < StormPane.Seams ? 1f : 1f - Mathf.Clamp01((_t - StormPane.Seams) / (soft ? .3f : .14f));
                if (soft) stark *= .4f;
                Color tone = Color.Lerp(Color.white, Color.Lerp(_tint, Color.black, .25f), stark);
                float back = 1f - Mathf.Clamp01(Gone * 2.2f);
                if (back > .004f) Dark(vh, back);
                for (int panel = -1; panel <= 1; panel++) Panel(vh, panel, tone);
            }

            // The whole screen behind the panels. The texture has no dark of its own, so it is one texel of it under black.
            void Dark(VertexHelper vh, float alpha)
            {
                Color c = new(0f, 0f, 0f, alpha);
                int k = vh.currentVertCount;
                Vector2 uv = new(.5f, .5f);
                vh.AddVert(new Vector2(Screen.xMin, Screen.yMin), c, uv);
                vh.AddVert(new Vector2(Screen.xMin, Screen.yMax), c, uv);
                vh.AddVert(new Vector2(Screen.xMax, Screen.yMax), c, uv);
                vh.AddVert(new Vector2(Screen.xMax, Screen.yMin), c, uv);
                vh.AddTriangle(k, k + 1, k + 2);
                vh.AddTriangle(k, k + 2, k + 3);
            }

            void Panel(VertexHelper vh, int panel, Color tone)
            {
                Vector2 off = Offset(panel, _t);
                float since = _t - StormPane.Falls;
                for (int j = 0; j < Columns; j++)
                {
                    int id = (panel + 1) * Columns + j;
                    float t = Mathf.Max(0f, since - _late[id]), run = Mathf.Clamp01(t / .3f), fall = 3600f * _quick[id] * t * t, alpha = 1f - run * run;
                    if (since > 0f && alpha <= .01f) continue;
                    // it draws in to a streak, and its head runs ahead of its tail
                    float thin = Mathf.Lerp(1f, .05f, KMath.Apply(Ease.OutCubic, run));
                    Color c = Color.Lerp(tone, Color.Lerp(_tint, Color.white, .6f), .55f * run).WithA(alpha);
                    // and hangs straight, whatever the seam beside it did
                    float from = panel < 0 ? Screen.xMin : panel == 0 ? _leftAt : _rightAt, to = panel < 0 ? _leftAt : panel == 0 ? _rightAt : Screen.xMax;
                    float plumb = Mathf.Lerp(from, to, (j + .5f) / Columns), hangs = KMath.Smooth01(run * 2.5f);
                    int k = vh.currentVertCount;
                    for (int i = 0; i <= Rows; i++)
                    {
                        float v = i / (float)Rows, y = Mathf.Lerp(Screen.yMax, Screen.yMin, v);
                        float l = panel < 0 ? Screen.xMin : panel == 0 ? left[i] : right[i], r = panel < 0 ? left[i] : panel == 0 ? right[i] : Screen.xMax;
                        float a = Mathf.Lerp(l, r, j / (float)Columns), b = Mathf.Lerp(l, r, (j + 1f) / Columns), mid = (a + b) * .5f;
                        float drop = fall * (.55f + .75f * v), at = Mathf.Lerp(mid, plumb, hangs);
                        vh.AddVert(new Vector2(at + (a - mid) * thin, y - drop) + off, c, Uv(a, y));
                        vh.AddVert(new Vector2(at + (b - mid) * thin, y - drop) + off, c, Uv(b, y));
                        if (i == 0) continue;
                        int n = k + 2 * i;
                        vh.AddTriangle(n - 2, n - 1, n);
                        vh.AddTriangle(n - 1, n + 1, n);
                    }
                }
            }

            Vector2 Uv(float x, float y)
            {
                float up = (y - Screen.yMin) / Screen.height;
                return new Vector2((x - Screen.xMin) / Screen.width, _upsideDown ? 1f - up : up);
            }
        }

        // =====================================================================================================
        // the lightning
        // =====================================================================================================

        /// <summary>Over the panels: the two seams as they run down, the flash, both edges of each gap, and the arcs that go across it from one panel to the other.</summary>
        [AddComponentMenu("")]
        sealed class StormBolts : MaskableGraphic
        {
            const int Arcs = 6, Corners = 5;
            StormFrame _panels;
            Color _violet, _hot;
            float _t;

            internal void Set(StormFrame panels, WeaponLook look) => (_panels, _violet, _hot, _t) = (panels, look.col, Color.Lerp(look.hot, Color.white, .6f), 0f);

            internal void Show(float t)
            {
                _t = t;
                SetVerticesDirty();
            }

            protected override void OnPopulateMesh(VertexHelper vh)
            {
                vh.Clear();
                if (_panels == null) return;
                bool soft = GameFeel.reduceFlash;
                var screen = _panels.Screen;
                // one sheet of violet between the ink and the throw
                float sheet = _t < StormPane.Seams ? 0f : 1f - Mathf.Clamp01((_t - StormPane.Seams) / .11f);
                if (sheet > .01f) Sheet(vh, screen, _violet.WithA(sheet * (soft ? .16f : .5f)));
                float alight = _t < StormPane.Falls ? 1f : 1f - Mathf.Clamp01((_t - StormPane.Falls) / .12f);
                if (alight <= .01f) return;
                float ran = Mathf.Clamp01(_t / StormPane.Seams) * StormFrame.Rows;
                for (int gap = -1; gap <= 1; gap += 2)
                {
                    float[] x = gap < 0 ? _panels.left : _panels.right;
                    Vector2 near = _panels.Offset(gap < 0 ? -1 : 0, _t), far = _panels.Offset(gap < 0 ? 0 : 1, _t);
                    bool apart = _t >= StormPane.Thrown;
                    for (int i = 0; i < StormFrame.Rows && i < ran; i++)
                    {
                        float y0 = Row(i), y1 = Mathf.Lerp(y0, Row(i + 1), Mathf.Min(1f, ran - i));
                        Vector2 a = new(x[i], y0), b = new(Mathf.Lerp(x[i], x[i + 1], Mathf.Min(1f, ran - i)), y1);
                        // the seam, and then an edge of light on either panel
                        for (int side = 0; side < (apart ? 2 : 1); side++)
                        {
                            Vector2 off = side == 0 ? near : far;
                            float w = apart ? .55f : 1f;
                            Segment(vh, a + off, b + off, 17f * w, _violet.WithA(.45f * alight));
                            Segment(vh, a + off, b + off, 7f * w, _violet.WithA(alight));
                            Segment(vh, a + off, b + off, 3.2f * w, _hot.WithA(alight));
                        }
                    }
                    if (apart) Across(vh, x, near, far, gap, alight, soft);
                }

                float Row(int i) => Mathf.Lerp(screen.yMax, screen.yMin, i / (float)StormFrame.Rows);
            }

            // From the edge of one panel to the edge of the next, at six heights; each jumps to a new place many times a second, or hardly at all with flashes reduced.
            void Across(VertexHelper vh, float[] x, Vector2 near, Vector2 far, int gap, float alight, bool soft)
            {
                var screen = _panels.Screen;
                for (int i = 0; i < Arcs; i++)
                {
                    int beat = (int)((_t - StormPane.Thrown) * (soft ? 3f : 19f) + i * .37f), seed = beat * 53 + i * 17 + gap * 7;
                    if (!soft && Vfx.Hash(seed, 1f) < .22f) continue;
                    float v = (i + .15f + .7f * Vfx.Hash(seed, 2f)) / Arcs, tall = (Vfx.Hash(seed, 3f) - .5f) * 150f, bold = .6f + .7f * Vfx.Hash(seed, 4f);
                    Vector2 a = Edge(v) + near, b = Edge(Mathf.Clamp01(v + tall / screen.height)) + far;
                    // it takes hold a hand's breadth inside either panel
                    a.x -= 26f;
                    b.x += 26f;
                    Vector2 span = b - a, n = new Vector2(-span.y, span.x).normalized, was = a;
                    for (int k = 1; k <= Corners; k++)
                    {
                        float u = k / (float)Corners;
                        Vector2 to = a + span * u + (k == Corners ? Vector2.zero : n * ((k % 2 == 0 ? 1f : -1f) * (8f + 17f * Vfx.Hash(seed + k, 5f))));
                        Segment(vh, was, to, 15f * bold, _violet.WithA(.38f * alight));
                        Segment(vh, was, to, 6.5f * bold, _violet.WithA(alight));
                        Segment(vh, was, to, 2.8f * bold, _hot.WithA(alight));
                        was = to;
                    }
                }

                Vector2 Edge(float v)
                {
                    float at = v * StormFrame.Rows;
                    int i = Mathf.Min(StormFrame.Rows - 1, (int)at);
                    return new Vector2(Mathf.Lerp(x[i], x[i + 1], at - i), Mathf.Lerp(screen.yMax, screen.yMin, v));
                }
            }

            static void Sheet(VertexHelper vh, Rect r, Color c)
            {
                int k = vh.currentVertCount;
                vh.AddVert(new Vector2(r.xMin, r.yMin), c, Vector2.zero);
                vh.AddVert(new Vector2(r.xMin, r.yMax), c, Vector2.zero);
                vh.AddVert(new Vector2(r.xMax, r.yMax), c, Vector2.zero);
                vh.AddVert(new Vector2(r.xMax, r.yMin), c, Vector2.zero);
                vh.AddTriangle(k, k + 1, k + 2);
                vh.AddTriangle(k, k + 2, k + 3);
            }

            static void Segment(VertexHelper vh, Vector2 a, Vector2 b, float width, Color c)
            {
                Vector2 d = b - a;
                if (d.sqrMagnitude < 1e-3f) return;
                d.Normalize();
                // a little longer than it is, so that the corners are shut
                Vector2 side = new Vector2(-d.y, d.x) * (width * .5f), on = d * (width * .25f);
                int k = vh.currentVertCount;
                vh.AddVert(a - on + side, c, Vector2.zero);
                vh.AddVert(a - on - side, c, Vector2.zero);
                vh.AddVert(b + on - side, c, Vector2.zero);
                vh.AddVert(b + on + side, c, Vector2.zero);
                vh.AddTriangle(k, k + 1, k + 2);
                vh.AddTriangle(k, k + 2, k + 3);
            }
        }
    }
}
