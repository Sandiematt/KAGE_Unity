using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace Kage
{
    /// <summary>
    /// The screen of glass (Earthsplitter):
    /// <list type="bullet">
    /// <item><see cref="CrackScreen"/>, the warning: a jagged star of cracks shoots out round the impact, a glint runs along it, and it is gone in under a
    /// second. Nothing is captured and the fight goes on under it.</item>
    /// <item><see cref="ShatterScreen"/>, the knock-out: the whole frame, HUD and all, is taken as it stands on the screen. The cracks race over it, it
    /// hangs for a moment, and it breaks from the impact outwards. Every shard is a plate of glass with a thickness: it turns about all three axes, falls,
    /// flies at the viewer or away from him in perspective, is lit from the upper left, flashes as its face turns through the light, shows its dark back
    /// and its bright edges, and the fight goes on behind it.</item>
    /// </list>
    /// It is drawn as one mesh on a canvas of its own over the HUD's, so it needs nothing from the renderer. It runs on real time.
    /// </summary>
    public partial class Hud
    {
        /// <summary>Seconds from the first crack of a shatter until the glass gives.</summary>
        public const float GlassBreakAt = .38f;

        Glass _glass;
        float _shatterIn = -1f;
        bool _breaking;                                 // the frame is being taken
        Vector2 _shatterAt;
        WeaponLook _shatterLook;

        /// <summary>The cracks or the shards are on the screen, and only the shards.</summary>
        public bool GlassShowing => _glass != null && _glass.Playing;
        public bool Shattering => GlassShowing && _glass.Breaks;

        /// <summary>The screen cracks round a place in the fight.</summary>
        internal void CrackScreen(Vector2 at, WeaponLook look)
        {
            if (Shattering) return;
            GlassPane().Begin(GlassPoint(at), look, null, false);
        }

        /// <summary>The screen breaks from a place in the fight, <paramref name="delay"/> seconds from now.</summary>
        internal void ShatterScreen(Vector2 at, WeaponLook look, float delay)
        {
            (_shatterAt, _shatterLook, _shatterIn) = (at, look, Mathf.Max(0f, delay));
            if (delay <= 0f) TickGlassWait(0f);
        }

        void TickGlassWait(float dt)
        {
            if (_shatterIn < 0f || GameFeel.paused) return;
            _shatterIn -= dt;
            if (_shatterIn > 0f) return;
            _shatterIn = -1f;
            _breaking = true;
            TakeFrame(() => _breaking, (frame, upsideDown) =>
            {
                _breaking = false;
                GlassPane().Begin(GlassPoint(_shatterAt), _shatterLook, frame, upsideDown);
                WordIsInTheFrame();
            });
        }

        /// <summary>
        /// The whole frame, HUD and all, as it stands on the screen, for a knock-out that takes it apart. It comes at the end of this frame, and not at all
        /// when <paramref name="wanted"/> is false by then. Whoever gets it releases and destroys it. <c>true</c> with it: it is upside down.
        /// </summary>
        void TakeFrame(Func<bool> wanted, Action<RenderTexture, bool> then)
        {
            // A camera that draws into a texture holds the frame already, and the end of a frame never comes in the editor's own renders.
            if (_cam != null && _cam.targetTexture != null) then(GlassFrame(_cam.targetTexture), false);
            else StartCoroutine(TakeFrameAtItsEnd(wanted, then));
        }

        static IEnumerator TakeFrameAtItsEnd(Func<bool> wanted, Action<RenderTexture, bool> then)
        {
            yield return new WaitForEndOfFrame();
            if (!wanted()) yield break;
            var frame = GlassTexture(Screen.width, Screen.height);
            ScreenCapture.CaptureScreenshotIntoRenderTexture(frame);
            then(frame, SystemInfo.graphicsUVStartsAtTop);          // there the captured frame comes in upside down
        }

        /// <summary>The word was taken with the frame and goes with it: its own text is put away.</summary>
        void WordIsInTheFrame()
        {
            _wordT = WordSeconds;
            if (_word != null) _word.gameObject.SetActive(false);
        }

        void ClearGlass()
        {
            _shatterIn = -1f;
            _breaking = false;
            if (_glass != null) _glass.Clear();
        }

        static RenderTexture GlassTexture(int w, int h) =>
            new(Mathf.Max(64, w), Mathf.Max(64, h), 0, RenderTextureFormat.ARGB32) { name = "Glass", wrapMode = TextureWrapMode.Clamp };

        static RenderTexture GlassFrame(RenderTexture of)
        {
            var frame = GlassTexture(of.width, of.height);
            Graphics.Blit(of, frame);
            return frame;
        }

        /// <summary>A place in the fight on the HUD's own canvas.</summary>
        Vector2 GlassPoint(Vector2 world)
        {
            if (_cam == null) return Vector2.zero;
            var eye = _canvas.renderMode != RenderMode.ScreenSpaceOverlay ? _canvas.worldCamera : null;
            Vector3 at = _cam.WorldToScreenPoint(world);
            if (_cam.targetTexture != null && eye == null)
                at = new Vector3(at.x / _cam.targetTexture.width * Screen.width, at.y / _cam.targetTexture.height * Screen.height, at.z);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, at, eye, out var point);
            var r = _root.rect;
            return new Vector2(Mathf.Clamp(point.x, r.xMin, r.xMax), Mathf.Clamp(point.y, r.yMin, r.yMax));
        }

        Glass GlassPane()
        {
            if (_glass != null) return _glass;
            _glass = ScreenPane("Glass").gameObject.AddComponent<Glass>();
            _glass.Build();
            return _glass;
        }

        /// <summary>A node over the whole screen on a canvas of its own, for what a knock-out does to the frame.</summary>
        RectTransform ScreenPane(string name)
        {
            var node = ArtNode(name, _root, Vector2.zero, Vector2.zero, new Vector2(.5f, .5f));
            Stretch(node);
            var canvas = node.gameObject.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            // over every panel of the HUD (100) and under the menus (200); where the HUD hangs on a camera, over the fighters
            canvas.sortingOrder = _canvas.renderMode == RenderMode.ScreenSpaceOverlay ? 150 : 30000;
            return node;
        }

        // =====================================================================================================
        // the pane
        // =====================================================================================================

        /// <summary>The dark behind the shards, the shards and the web of cracks, and their clock.</summary>
        [AddComponentMenu("")]
        sealed class Glass : MonoBehaviour
        {
            const float CrackReach = 620f, CrackSeconds = .85f, ShatterSeconds = GlassBreakAt + 1.42f;

            RectTransform _root;
            Image _back;
            ShardGraphic _shards;
            WebGraphic _web;
            RenderTexture _frame;
            float _t, _dur;
            bool _broke;

            internal bool Playing => _t < _dur;
            internal bool Breaks { get; private set; }

            internal void Build()
            {
                _root = (RectTransform)transform;
                // Unity finds no script asset for a class inside another, so Graphic's own [RequireComponent] does nothing: ArtNode adds the CanvasRenderer
                T Add<T>(string name) where T : Graphic
                {
                    var node = ArtNode(name, _root, Vector2.zero, Vector2.zero, new Vector2(.5f, .5f));
                    Stretch(node);
                    var g = node.gameObject.AddComponent<T>();
                    g.raycastTarget = false;
                    return g;
                }
                _back = Add<Image>("Dark");
                _shards = Add<ShardGraphic>("Shards");
                _web = Add<WebGraphic>("Cracks");
                gameObject.SetActive(false);
            }

            internal void Begin(Vector2 at, WeaponLook look, RenderTexture frame, bool upsideDown)
            {
                Clear();
                gameObject.SetActive(true);
                transform.SetAsLastSibling();
                Breaks = frame != null;
                _broke = false;
                _t = 0f;
                _dur = Breaks ? ShatterSeconds : CrackSeconds;
                _frame = frame;
                var web = Web.Make(at, _root.rect, Random.Range(0, 100000), Breaks ? 0f : CrackReach);
                _web.Set(web.lines, look.hot);
                _shards.enabled = Breaks;
                if (Breaks) _shards.Set(web.cells, _root.rect, frame, upsideDown, at, look);
                Show();
            }

            internal void Clear()
            {
                _t = _dur = 0f;
                Breaks = false;
                if (_shards != null) _shards.Drop();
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
                if (Breaks) _shards.Step(_t - GlassBreakAt, dt);
                Show();
            }

            void Show()
            {
                if (!Breaks)
                {
                    // out in a tenth of a second, held a moment, gone
                    float a = 1f - Mathf.Clamp01((_t - .24f) / (CrackSeconds - .24f));
                    _web.Show(KMath.Apply(Ease.OutCubic, Mathf.Clamp01(_t / .1f)) * CrackReach, a * a, _t);
                    _back.color = Color.clear;
                    return;
                }
                float since = _t - GlassBreakAt;
                if (since >= 0f && !_broke)
                {
                    _broke = true;
                    GameFeel.Shake(.6f);
                }
                _web.Show(KMath.Apply(Ease.OutCubic, Mathf.Clamp01(_t / .14f)) * 2800f, since < 0f ? 1f : 1f - Mathf.Clamp01(since / .14f), _t);
                _back.color = new Color(0f, 0f, 0f, since < 0f ? 0f : .55f * (1f - Mathf.Clamp01((since - .05f) / .5f)));
            }

            void OnDestroy() { if (_frame != null) { _frame.Release(); MeshKit.DestroySafe(_frame); } }
        }

        // =====================================================================================================
        // how it breaks
        // =====================================================================================================

        /// <summary>
        /// A pane struck at one point. Long cracks run out from it, kinking as they go. As a warning each has its own length, thins out to nothing and may
        /// fork, with a few short cracks between them near the impact. When the pane gives they run off the screen, and each wedge between two of them
        /// breaks across at a slant, further apart the further out, and every piece still too large for its place breaks again across its longest way.
        /// </summary>
        sealed class Web
        {
            /// <summary>One straight piece of a crack: its ends, how far from the impact it begins, and its share of the full width at either end.</summary>
            internal readonly struct Line
            {
                internal readonly Vector2 a, b;
                internal readonly float far, wide, wideEnd;
                internal Line(Vector2 a, Vector2 b, float far, float wide, float wideEnd) => (this.a, this.b, this.far, this.wide, this.wideEnd) = (a, b, far, wide, wideEnd);
            }

            internal readonly List<Line> lines = new();
            internal readonly List<Vector2[]> cells = new();

            const int Rays = 13;
            const float Out = 2600f;                                        // past the furthest corner, from anywhere on the screen
            static readonly float[] Knots = { 0f, 70f, 160f, 300f, 480f, 720f, 1050f, 1500f, Out };

            Vector2 _at;
            Rect _screen;
            System.Random _random;
            readonly Vector2[,] _knots = new Vector2[Rays, 9];
            readonly float[] _angle = new float[Rays], _length = new float[Rays];

            float R() => (float)_random.NextDouble();
            float S() => R() * 2f - 1f;
            float R(float from, float to) => from + (to - from) * R();

            /// <summary><paramref name="reach"/>: the longest crack of a warning; 0 for a pane that gives.</summary>
            internal static Web Make(Vector2 at, Rect screen, int seed, float reach)
            {
                var web = new Web { _at = at, _screen = screen, _random = new System.Random(seed) };
                web.Break(reach);
                return web;
            }

            static Vector2 Way(float angle) => new(Mathf.Cos(angle), Mathf.Sin(angle));

            /// <summary>A place on a ray, that far from the impact.</summary>
            Vector2 On(int ray, float far)
            {
                int k = 1;
                while (k < Knots.Length - 1 && far > Knots[k]) k++;
                return Vector2.Lerp(_knots[ray, k - 1], _knots[ray, k], (far - Knots[k - 1]) / (Knots[k] - Knots[k - 1]));
            }

            Vector2 Kink(Vector2 a, Vector2 b, float by) => (a + b) * .5f + Vector2.Perpendicular(b - a) * (S() * by);

            // by the box round it: a large piece may have every corner off the screen
            bool Seen(List<Vector2> q)
            {
                Vector2 lo = q[0], hi = q[0];
                foreach (var v in q) (lo, hi) = (Vector2.Min(lo, v), Vector2.Max(hi, v));
                return hi.x > _screen.xMin && lo.x < _screen.xMax && hi.y > _screen.yMin && lo.y < _screen.yMax;
            }

            void Crack(Vector2 a, Vector2 b, float wide, float wideEnd)
            {
                Vector2 lo = Vector2.Min(a, b), hi = Vector2.Max(a, b);
                if (hi.x > _screen.xMin && lo.x < _screen.xMax && hi.y > _screen.yMin && lo.y < _screen.yMax)
                    lines.Add(new Line(a, b, Mathf.Min((a - _at).magnitude, (b - _at).magnitude), wide, wideEnd));
            }

            void Break(float reach)
            {
                bool gives = reach <= 0f;
                for (int i = 0; i < Rays; i++)
                {
                    _angle[i] = (i + S() * .42f) / Rays * Mathf.PI * 2f;
                    _length[i] = gives ? Out : reach * R(.34f, 1f);
                    _knots[i, 0] = _at;
                    for (int k = 1; k < Knots.Length; k++) _knots[i, k] = _at + Way(_angle[i] + S() * .1f) * Knots[k];
                }
                for (int i = 0; i < Rays; i++)
                {
                    float Wide(float far) => gives ? 1f : 1f - far / _length[i] * .85f;
                    float from = 0f;
                    for (int k = 1; k < Knots.Length && from < _length[i]; k++)
                    {
                        float to = Mathf.Min(Knots[k], _length[i]);
                        Crack(On(i, from), On(i, to), Wide(from), Wide(to));
                        from = to;
                    }
                    if (gives || R() > .7f) continue;
                    Vector2 fork = On(i, _length[i] * R(.3f, .7f)), tip = fork + Way(_angle[i] + R(.45f, .8f) * (R() < .5f ? 1f : -1f)) * (_length[i] * R(.16f, .36f)), mid = Kink(fork, tip, .1f);
                    Crack(fork, mid, .55f, .35f);
                    Crack(mid, tip, .35f, .05f);
                }
                for (int i = 0; i < Rays; i++) Wedge(i, (i + 1) % Rays, gives);
            }

            /// <summary>The cracks across one wedge, and the pieces they leave.</summary>
            void Wedge(int ray, int next, bool gives)
            {
                float far = 42f * R(.8f, 1.3f), left = 0f, right = 0f;
                Vector2 middle = _at;
                bool first = true;
                while (Mathf.Max(left, right) < 2400f)
                {
                    float l = Mathf.Min(Out, Mathf.Max(left * 1.15f + 8f, far * R(.74f, 1.34f))), r = Mathf.Min(Out, Mathf.Max(right * 1.15f + 8f, far * R(.74f, 1.34f)));
                    Vector2 a = On(ray, l), b = On(next, r), m = Kink(a, b, .09f);
                    if (gives || (Mathf.Max(l, r) < Mathf.Min(_length[ray], _length[next]) && (far < 210f || R() < .16f)))
                    {
                        Crack(a, m, .6f, .6f);
                        Crack(m, b, .6f, .6f);
                    }
                    if (gives)
                    {
                        // round it, through the kinks of the rays between its corners, so that it fits its neighbours
                        var piece = new List<Vector2> { On(ray, left) };
                        for (int k = 1; k < Knots.Length; k++) if (Knots[k] > left && Knots[k] < l) piece.Add(_knots[ray, k]);
                        piece.Add(a);
                        piece.Add(m);
                        piece.Add(b);
                        for (int k = Knots.Length - 1; k > 0; k--) if (Knots[k] > right && Knots[k] < r) piece.Add(_knots[next, k]);
                        if (!first) { piece.Add(On(next, right)); piece.Add(middle); }
                        Piece(piece, 0);
                    }
                    (left, right, middle, first) = (l, r, m, false);
                    far *= R(1.45f, 1.9f);
                }
            }

            /// <summary>Keeps a piece, or breaks it across its longest way while it is too large for its distance from the impact.</summary>
            void Piece(List<Vector2> q, int deep)
            {
                if (!Seen(q)) return;
                int n = q.Count;
                Vector2 centre = Vector2.zero, from = q[0], to = q[0];
                float size = 0f;
                for (int i = 0; i < n; i++)
                {
                    centre += q[i] / n;
                    for (int j = 0; j < i; j++)
                        if ((q[i] - q[j]).magnitude is var d && d > size) (size, from, to) = (d, q[j], q[i]);
                }
                if (deep >= 5 || size <= Mathf.Min(400f, 95f + .42f * (centre - _at).magnitude)) { cells.Add(q.ToArray()); return; }
                Vector2 on = Vector2.Lerp(from, to, R(.36f, .64f)), way = KMath.Rot((to - from) / size, S() * 28f);
                float Side(int i) => Vector2.Dot(q[i % n] - on, way);
                int one = -1, two = -1, cuts = 0;
                for (int i = 0; i < n; i++)
                    if (Side(i) > 0f != Side(i + 1) > 0f)
                    {
                        if (cuts++ == 0) one = i;
                        else two = i;
                    }
                if (cuts != 2) { cells.Add(q.ToArray()); return; }
                Vector2 Cut(int i) => Vector2.Lerp(q[i], q[(i + 1) % n], Side(i) / (Side(i) - Side(i + 1)));
                Vector2 a = Cut(one), b = Cut(two), m = Kink(a, b, .07f);
                Crack(a, m, .5f, .5f);
                Crack(m, b, .5f, .5f);
                var near = new List<Vector2> { a };
                for (int i = one + 1; i <= two; i++) near.Add(q[i]);
                near.Add(b);
                near.Add(m);
                var other = new List<Vector2> { b };
                for (int i = two + 1; i <= one + n; i++) other.Add(q[i % n]);
                other.Add(a);
                other.Add(m);
                Piece(near, deep + 1);
                Piece(other, deep + 1);
            }
        }

        // =====================================================================================================
        // the cracks
        // =====================================================================================================

        /// <summary>The web while the pane holds: a soft light, a dark line beside a white one, as the edge of a crack in thick glass, and a glint running out.</summary>
        [AddComponentMenu("")]
        sealed class WebGraphic : MaskableGraphic
        {
            List<Web.Line> _lines = new();
            Color _light;
            float _reach, _alpha, _t;

            internal void Set(List<Web.Line> lines, Color light) => (_lines, _light) = (lines, light);

            internal void Show(float reach, float alpha, float t)
            {
                (_reach, _alpha, _t) = (reach, alpha, t);
                SetVerticesDirty();
            }

            protected override void OnPopulateMesh(VertexHelper vh)
            {
                vh.Clear();
                if (_alpha < .002f) return;
                var bevel = new Vector2(1.6f, -1.8f);
                foreach (var l in _lines)
                {
                    if (l.far > _reach) continue;
                    float near = Mathf.Clamp01(1f - l.far / 1300f), glint = Mathf.Clamp01(1f - Mathf.Abs(_t * 2400f - l.far - 120f) / 260f);
                    Strip(vh, l, default, 7f + 9f * near, _light.WithA(.24f * _alpha * (.4f + .6f * near) * (.3f + .7f * l.wide)));
                    Strip(vh, l, bevel, 2.2f + 1.8f * near, new Color(.02f, .02f, .03f, .6f * _alpha));
                    Strip(vh, l, default, 1.6f + 2.4f * near + 2f * glint,
                        Color.Lerp(Color.Lerp(Color.white, _light, .25f), Color.white, glint).WithA(_alpha * (.4f + .6f * l.wide) * (.62f + .38f * glint)));
                }
            }

            static void Strip(VertexHelper vh, in Web.Line l, Vector2 off, float width, Color c)
            {
                if ((l.b - l.a).sqrMagnitude < 1e-4f) return;
                Vector2 side = Vector2.Perpendicular(l.b - l.a).normalized * (width * .5f), a = l.a + off, b = l.b + off;
                int k = vh.currentVertCount;
                vh.AddVert(a + side * l.wide, c, Vector2.zero);
                vh.AddVert(a - side * l.wide, c, Vector2.zero);
                vh.AddVert(b - side * l.wideEnd, c, Vector2.zero);
                vh.AddVert(b + side * l.wideEnd, c, Vector2.zero);
                vh.AddTriangle(k, k + 1, k + 2);
                vh.AddTriangle(k, k + 2, k + 3);
            }
        }

        // =====================================================================================================
        // the shards
        // =====================================================================================================

        /// <summary>
        /// All the shards in one mesh, the furthest first. A shard is a plate with a front, a back and walls between them, turned and moved in three
        /// dimensions and thrown onto the screen in perspective. x and y are the canvas's units, z goes into the screen; the eye is before its middle.
        /// Its light needs plain white beside the picture, so the frame lies in a texture with a white strip along its top.
        /// </summary>
        [AddComponentMenu("")]
        sealed class ShardGraphic : MaskableGraphic
        {
            const float Eye = 1500f, Close = 260f;          // units from the eye to the screen, and as near to the eye as a shard is drawn
            const float Gravity = 3300f, Spread = 5200f;    // units a second squared; and a second, the break running out from the impact
            const int White = 8;                            // rows of the strip

            static readonly Vector3 Light = new Vector3(-.46f, .64f, -.62f).normalized;
            // half way between the light and an eye straight ahead: a face that looks this way flashes
            static readonly Vector3 Flash = (Light + Vector3.back).normalized;

            sealed class Shard
            {
                internal Vector3 at, speed, axis;
                internal float turning, leaves, thick, alpha = 1f;      // degrees a second, seconds after the break, units
                internal Quaternion turn = Quaternion.identity, lean;
                internal Vector2[] outline, uv;                         // from its middle; in the frame
                internal Vector2 uvMiddle;
                internal bool free;
            }

            readonly List<Shard> _shards = new();
            RenderTexture _sheet;
            Vector2 _white, _middle;
            Vector2[] _front = new Vector2[8], _rear = new Vector2[8];
            Color _glass;

            public override Texture mainTexture => _sheet != null ? _sheet : s_WhiteTexture;

            internal void Drop()
            {
                _shards.Clear();
                if (_sheet != null) { _sheet.Release(); MeshKit.DestroySafe(_sheet); }
                _sheet = null;
            }

            protected override void OnDestroy()
            {
                Drop();
                base.OnDestroy();
            }

            internal void Set(List<Vector2[]> cells, Rect screen, RenderTexture frame, bool upsideDown, Vector2 impact, WeaponLook look)
            {
                Drop();
                int w = frame.width, h = frame.height, all = h + White;
                _sheet = GlassTexture(w, all);
                var was = RenderTexture.active;
                RenderTexture.active = _sheet;
                GL.Clear(false, true, Color.white);
                RenderTexture.active = was;
                Graphics.CopyTexture(frame, 0, 0, 0, 0, w, h, _sheet, 0, 0, 0, 0);
                _white = new Vector2(.5f, (h + White * .5f) / all);
                _middle = screen.center;
                _glass = look.hot * .4f + new Color(.62f, .86f, .92f) * .3f + look.col * .3f;       // the green of thick glass, with the weapon's own light in it
                _glass.a = 1f;

                float half = .5f / all;
                Vector2 Uv(Vector2 v)
                {
                    float up = (v.y - screen.yMin) / screen.height;
                    if (upsideDown) up = 1f - up;
                    return new Vector2((v.x - screen.xMin) / screen.width, Mathf.Clamp(up * h / all, half, h / (float)all - half));
                }
                foreach (var cell in cells)
                {
                    Vector2 middle = Vector2.zero;
                    foreach (var v in cell) middle += v;
                    middle /= cell.Length;
                    var s = new Shard { at = middle, outline = new Vector2[cell.Length], uv = new Vector2[cell.Length], uvMiddle = Uv(middle), thick = Random.Range(9f, 15f) };
                    for (int i = 0; i < cell.Length; i++) (s.outline[i], s.uv[i]) = (cell[i] - middle, Uv(cell[i]));

                    Vector2 away = middle - impact;
                    float far = away.magnitude, near = Mathf.Clamp01(1f - far / 1200f);
                    Vector2 dir = far > 1f ? away / far : Random.insideUnitCircle.normalized;
                    s.leaves = far / Spread + Random.Range(0f, .05f);
                    // Those at the impact are driven outwards and through; the far ones mostly drop. One in four comes at the viewer.
                    Vector2 out2 = dir * Random.Range(180f, 460f) * Mathf.Lerp(.7f, 2f, near) + Vector2.up * Random.Range(20f, 260f);
                    float depth = Random.value < .25f ? -Random.Range(250f, 760f) : Random.Range(80f, 900f) * Mathf.Lerp(.7f, 1.5f, near);
                    s.speed = new Vector3(out2.x, out2.y, depth);
                    // Struck from the impact's side it tips over its far edge, and spins about whatever axis is left. Small ones are quicker.
                    float size = 0f;
                    foreach (var v in s.outline) size = Mathf.Max(size, v.magnitude);
                    s.axis = (new Vector3(-dir.y, dir.x, 0f) * 1.2f + Random.onUnitSphere).normalized;
                    s.turning = Random.Range(120f, 420f) * Mathf.Lerp(1.7f, .8f, Mathf.InverseLerp(30f, 230f, size));
                    s.lean = Quaternion.AngleAxis(Random.Range(.6f, 2f), Vector3.Cross(new Vector3(dir.x, dir.y, 0f), Vector3.back) + Random.onUnitSphere * .5f);
                    _shards.Add(s);
                }
                int corners = 0;
                foreach (var cell in cells) corners = Mathf.Max(corners, cell.Length);
                if (_front.Length < corners) (_front, _rear) = (new Vector2[corners], new Vector2[corners]);
                SetAllDirty();
            }

            /// <summary><paramref name="since"/>: seconds since the glass gave, below 0 before it.</summary>
            internal void Step(float since, float dt)
            {
                foreach (var s in _shards)
                {
                    if (since < s.leaves)
                    {
                        // cracked through, each piece sits a hair out of true, and shivers as it is about to go
                        float set = Mathf.Clamp01((since + GlassBreakAt) / .12f), shiver = Mathf.Sin((since + s.leaves * 9f) * 160f) * .25f * set;
                        s.turn = Quaternion.SlerpUnclamped(Quaternion.identity, s.lean, set * (1f + shiver));
                        continue;
                    }
                    s.free = true;
                    s.speed.y -= Gravity * dt;
                    s.speed.x *= Mathf.Exp(-.5f * dt);
                    s.speed.z *= Mathf.Exp(-.9f * dt);
                    s.at += s.speed * dt;
                    s.turn = Quaternion.AngleAxis(s.turning * dt, s.axis) * s.turn;
                    s.alpha = Mathf.Clamp01((s.at.z + Eye - Close) / 260f) * (1f - Mathf.Clamp01((since - 1f) / .4f));
                }
                SetVerticesDirty();
            }

            Vector2 Seen(Vector3 p)
            {
                float k = Eye / Mathf.Max(Close, Eye + p.z);
                return _middle + new Vector2(p.x - _middle.x, p.y - _middle.y) * k;
            }

            protected override void OnPopulateMesh(VertexHelper vh)
            {
                vh.Clear();
                if (_sheet == null) return;
                _shards.Sort(static (a, b) => b.at.z.CompareTo(a.at.z));
                float glare = GameFeel.reduceFlash ? .35f : 1f;
                foreach (var s in _shards) if (s.alpha > .004f) Draw(vh, s, glare);
            }

            void Draw(VertexHelper vh, Shard s, float glare)
            {
                int n = s.outline.Length;
                Vector3 toEye = (new Vector3(_middle.x, _middle.y, -Eye) - s.at).normalized;
                Vector3 normal = s.turn * Vector3.back;             // the way its front looks; at rest straight at the eye
                bool front = Vector3.Dot(normal, toEye) > 0f;
                if (!front) normal = -normal;
                float lit = Vector3.Dot(normal, Light), rest = -Light.z, edgeOn = 1f - Mathf.Clamp01(Vector3.Dot(normal, toEye));
                // at rest exactly as the screen was; darker as it turns from the light. White alone can be laid over the picture, so a flash is a veil.
                float shade = Mathf.Clamp(.42f + .58f * lit / rest, .22f, 1f), flash = Mathf.Pow(Mathf.Clamp01(Vector3.Dot(normal, Flash)), 90f);
                Vector3 deep = s.turn * new Vector3(0f, 0f, s.thick);
                for (int i = 0; i < n; i++)
                {
                    Vector3 v = s.at + s.turn * s.outline[i];
                    _front[i] = Seen(v);
                    _rear[i] = Seen(v + deep);
                }

                // the walls that look at the eye: the cut edge of thick glass, lit along its length
                if (s.free)
                    for (int i = 0; i < n; i++)
                    {
                        int j = (i + 1) % n;
                        Vector2 along = s.outline[j] - s.outline[i];
                        var face = new Vector2(along.y, -along.x).normalized;
                        if (Vector2.Dot(face, s.outline[i] + s.outline[j]) < 0f) face = -face;
                        Vector3 wall = s.turn * face;
                        if (Vector3.Dot(wall, toEye) <= 0f) continue;
                        float bright = Mathf.Clamp01(Vector3.Dot(wall, Light));
                        var c = Color.Lerp(_glass * .5f, Color.white, bright * bright).WithA(s.alpha * (.72f + .28f * bright));
                        int k = vh.currentVertCount;
                        vh.AddVert(_front[i], c, _white);
                        vh.AddVert(_front[j], c, _white);
                        vh.AddVert(_rear[j], c * .75f + new Color(0f, 0f, 0f, c.a * .25f), _white);
                        vh.AddVert(_rear[i], c * .75f + new Color(0f, 0f, 0f, c.a * .25f), _white);
                        vh.AddTriangle(k, k + 1, k + 2);
                        vh.AddTriangle(k, k + 2, k + 3);
                    }

                // the face: the picture, or from behind the same picture through dark glass
                var at = front ? _front : _rear;
                Vector2 middle = Seen(front ? s.at : s.at + deep);
                Color tone = front ? Color.Lerp(_glass * .5f, Color.white, .35f + .65f * shade) * shade : Color.Lerp(_glass, Color.white, .35f) * (.42f + .4f * shade);
                Fan(vh, at, middle, n, s.uv, s.uvMiddle, tone.WithA(s.alpha));
                if (!s.free) return;
                float veil = Mathf.Clamp01(flash * .85f + edgeOn * edgeOn * .22f) * glare;
                if (veil > .01f) Fan(vh, at, middle, n, null, _white, Color.white.WithA(veil * s.alpha));

                // and a line of light on the rim, stronger the more edge-on it is seen
                var rim = Color.Lerp(_glass, Color.white, .5f + .5f * flash).WithA(s.alpha * Mathf.Clamp01(.3f + .55f * edgeOn + .5f * flash));
                float width = 1.6f * Eye / Mathf.Max(Close, Eye + s.at.z);
                for (int i = 0; i < n; i++)
                {
                    Vector2 a = at[i], b = at[(i + 1) % n];
                    if ((b - a).sqrMagnitude < .01f) continue;
                    // inwards only, or neighbours that have not moved yet would be drawn over
                    Vector2 In(Vector2 v) => v + Vector2.ClampMagnitude(middle - v, width);
                    int k = vh.currentVertCount;
                    vh.AddVert(a, rim, _white);
                    vh.AddVert(b, rim, _white);
                    vh.AddVert(In(b), rim, _white);
                    vh.AddVert(In(a), rim, _white);
                    vh.AddTriangle(k, k + 1, k + 2);
                    vh.AddTriangle(k, k + 2, k + 3);
                }
            }

            static void Fan(VertexHelper vh, Vector2[] at, Vector2 middle, int n, Vector2[] uv, Vector2 uvMiddle, Color c)
            {
                int k = vh.currentVertCount;
                vh.AddVert(middle, c, uvMiddle);
                for (int i = 0; i < n; i++) vh.AddVert(at[i], c, uv != null ? uv[i] : uvMiddle);
                for (int i = 0; i < n; i++) vh.AddTriangle(k, k + 1 + i, k + 1 + (i + 1) % n);
            }
        }
    }
}
