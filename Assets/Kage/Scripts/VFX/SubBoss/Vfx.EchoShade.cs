using System.Collections.Generic;
using Kage.CombatLab;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The Hollow Shade on an Act II road (docs/act2-sprite-moves/hollow_shade.md). One idea: it is <b>hollow</b>. Its cuts are two edges with nothing
    /// between them, a blow that waits is counted down by an empty diamond closing on the raised point, and its stance stays standing where it was while
    /// it strikes. The street behind it is bright pink, so everything is drawn flat with an ink line round it, and nothing is added light.
    /// <para>Only <see cref="EchoShadeLight"/> plays these, and only a Shade fighting in <see cref="EchoShadeStyle"/> has one.</para>
    /// </summary>
    public partial class Vfx
    {
        public static readonly Color ShadeInk = KMath.Hex("#150F26");
        public static readonly Color ShadeDeep = HollowPalette.VioletDeep;
        public static readonly Color ShadeViolet = KMath.Hex("#8A6CF0");
        public static readonly Color ShadePearl = HollowPalette.Eye;

        const int ShadeOrder = Order + 54;

        // Worked out and used within one call, on the main thread.
        static readonly Vector2[] _shadeAt = new Vector2[ShadePath.N], _shadeIn = new Vector2[ShadePath.N];
        static readonly float[] _shadeWide = new float[ShadePath.N], _shadeLine = new float[ShadePath.N];

        /// <summary>
        /// One cut: a hollow crescent along <paramref name="path"/>, which the drawn blade opens as it passes. It goes with the Shade until just after the blow
        /// lands, then stays in the street and is eaten from its tail in <paramref name="fade"/> seconds. A cut stopped before it lands is gone at once.
        /// </summary>
        internal void ShadeCrescent(Fighter f, MoveDef m, HitWindow w, ShadePath path, float width, float fade)
        {
            const float Life = 1.5f;                 // enough for a cut played at a quarter of its speed
            float landed = -1f, head = 0f, face = 1f;
            Vector2 stands = default;
            Track("ShadeCrescent", MeshKit.Alpha, ShadeOrder, Life, (rib, u) =>
            {
                float now = u * Life;
                bool on = Strikes(f, m);
                float t = on ? Mathf.Max(f.MoveTime, f.moveFrame) : 0f;
                if (!on && landed < 0f) return false;
                if (on)
                {
                    if (landed < 0f && t >= w.from) landed = now;
                    head = Mathf.Max(head, path.Head(t));
                    if (t < w.from + 2f) (stands, face) = (f.Sprites.Stands, f.Sprites.Facing);
                }
                float age = landed < 0f ? 0f : (now - landed) / fade;
                if (age >= 1f) return false;
                HollowCrescent(rib, path, stands, face, head, age, width);
                return true;
            });
        }

        static bool Strikes(Fighter f, MoveDef m) => f != null && f.Sprites != null && f.state == FState.Attack && f.move == m;

        static void HollowCrescent(Ribbon rib, ShadePath path, Vector2 stands, float face, float head, float age, float width)
        {
            const int N = ShadePath.N;
            float tail = 0.92f * Mathf.Pow(age, 1.5f);
            int from = Mathf.CeilToInt(tail * (N - 1)), to = Mathf.RoundToInt(head * (N - 1));
            if (to - from < 3) return;

            float side = 0f;
            for (int i = 0; i < N; i++)
            {
                Vector2 At(Vector2 p) => new(stands.x + face * p.x, stands.y + p.y);
                _shadeAt[i] = At(path.point[i]);
                Vector2 way = At(path.point[Mathf.Min(N - 1, i + 1)]) - At(path.point[Mathf.Max(0, i - 1)]);
                way = way.sqrMagnitude > 1e-10f ? way.normalized : Vector2.right;
                _shadeIn[i] = new Vector2(-way.y, way.x);
                side += Vector2.Dot(_shadeIn[i], At(path.hand[i]) - _shadeAt[i]);
            }
            float turn = side < 0f ? -1f : 1f;                    // the inner edge lies on the hand's side, all the way
            float line = 1f - 0.55f * age;
            for (int i = from; i <= to; i++)
            {
                float v = (i - from) / (float)(to - from);
                _shadeIn[i] *= turn;
                _shadeWide[i] = width * Mathf.Min(1f, Mathf.Pow(v, 0.9f) * Mathf.Sqrt(1f - v) / 0.62f) * (1f - 0.72f * age);
                _shadeLine[i] = Mathf.Min(1f, 3.2f * v) * Mathf.Min(1f, 7f * (1f - v)) * line;
            }

            var wash = ShadeDeep.WithA(0.3f * (1f - age));
            rib.Break();
            for (int i = from; i <= to; i++) rib.Add(_shadeAt[i], _shadeAt[i] + _shadeIn[i] * _shadeWide[i], wash, wash);
            Edge(0f, -0.024f, 0.036f, ShadeInk);
            Edge(0f, -0.010f, 0.022f, ShadeViolet);
            Edge(0f, -0.001f, 0.012f, ShadePearl);
            Edge(1f, -0.020f, 0.014f, ShadeInk);
            Edge(1f, -0.009f, 0.004f, ShadeViolet);
            rib.Break();

            void Edge(float inner, float a, float b, Color c)
            {
                rib.Break();
                for (int i = from; i <= to; i++)
                {
                    Vector2 p = _shadeAt[i] + _shadeIn[i] * (_shadeWide[i] * inner);
                    rib.Add(p + _shadeIn[i] * (a * _shadeLine[i]), p + _shadeIn[i] * (b * _shadeLine[i]), c, c);
                }
            }
        }

        /// <summary>
        /// A blow without a swing (the thrust, the palm, the boot): a long hollow diamond from the hand or the hip out past the point. It rides the drawing and
        /// is eaten from its root in seven frames.
        /// </summary>
        internal void ShadeLance(Fighter f, MoveDef m, HitWindow w, bool limb)
        {
            const float Frames = 7f;
            Track("ShadeLance", MeshKit.Alpha, ShadeOrder, 1.5f, (rib, u) =>
            {
                if (!Strikes(f, m)) return false;
                float q = (Mathf.Max(f.MoveTime, f.moveFrame) - w.from) / Frames;
                if (q >= 1f) return false;
                if (q < 0f) return true;
                Vector2 root, point;
                if (limb)
                {
                    point = f.Sprites.Contact;
                    root = point - new Vector2(f.Sprites.Facing, (point.y - f.SeenHips.y) * 0.35f).normalized * 0.42f;
                }
                else (root, point) = (f.Sprites.Weapon(0f), f.Sprites.Weapon(1f));
                Vector2 way = (point - root).normalized;
                float reach = (point - root).magnitude + 0.18f, gone = 0.8f * Mathf.Pow(q, 1.3f), half = reach * (1f - gone) * 0.5f;
                HollowDiamond(rib, root + way * (reach - half), way, half, (limb ? 0.094f : 0.075f) * (1f - 0.7f * q), 0.011f * (1f - 0.4f * q));
                return true;
            });
        }

        /// <summary>
        /// A blow that waits, from frame <paramref name="from"/> to <paramref name="to"/>: light runs up the edge from the grip, then an empty diamond closes
        /// on the point. When it has closed, the blade falls.
        /// </summary>
        internal void ShadeCountdown(Fighter f, MoveDef m, float from, float to)
        {
            Track("ShadeCountdown", MeshKit.Alpha, ShadeOrder, 3f, (rib, u) =>
            {
                float t = Strikes(f, m) ? Mathf.Max(f.MoveTime, f.moveFrame) : float.MaxValue;
                if (t >= to) return false;
                float q = Mathf.Clamp01((t - from) / (to - from));
                Vector2 grip = f.Sprites.Weapon(0f), point = f.Sprites.Weapon(1f);
                LitEdge(rib, grip, point, Mathf.Min(1f, q / 0.45f), 0.013f);
                if (q <= 0.3f) return true;
                float open = Mathf.Pow(1f - (q - 0.3f) / 0.7f, 1.2f);
                HollowDiamond(rib, point, (point - grip).normalized, 0.02f + 0.26f * open, 0.02f + 0.17f * open, 0.011f);
                return true;
            });
        }

        /// <summary>
        /// Light along the whole edge while it answers or waits to answer: after a parry until the answering cut begins
        /// (<paramref name="m"/> null), or on frames <paramref name="from"/> to <paramref name="to"/> of its counter stance.
        /// </summary>
        internal void ShadeEdge(Fighter f, MoveDef m = null, float from = 0f, float to = 0f)
        {
            const float Longest = 0.9f;
            float life = m == null ? Longest : 3f;
            Track("ShadeEdge", MeshKit.Alpha, ShadeOrder, life, (rib, u) =>
            {
                if (f == null || f.Sprites == null) return false;
                float width;
                if (m != null)
                {
                    float t = Strikes(f, m) ? Mathf.Max(f.MoveTime, f.moveFrame) : float.MaxValue;
                    if (t > to) return false;
                    width = 0.012f * Mathf.Clamp01((t - from + 1f) / 3f);
                }
                else
                {
                    if (f.state is FState.Hitstun or FState.Launched or FState.Thrown or FState.Down or FState.KO) return false;
                    if (f.InAttackMove && (f.move.hits.Count == 0 || f.MoveTime >= f.move.hits[0].from - 4)) return false;
                    float s = u * Longest;
                    width = Mathf.Lerp(0.024f, 0.012f, s / 0.15f) * Mathf.Clamp01((Longest - s) / 0.12f);
                }
                if (f.Sprites.Clip.weapon == "drawn") LitEdge(rib, f.Sprites.Weapon(0f), f.Sprites.Weapon(1f), 1f, width);
                return true;
            });
        }

        static void LitEdge(Ribbon rib, Vector2 grip, Vector2 point, float lit, float w)
        {
            Vector2 way = point - grip;
            if (w <= 0.001f || lit <= 0.01f || way.sqrMagnitude < 1e-6f) return;
            Vector2 end = grip + way * lit;
            way.Normalize();
            Vector2 n = new(-way.y, way.x);
            Layer(2.3f, ShadeInk);
            Layer(1.25f, ShadeViolet);
            Layer(0.5f, ShadePearl);

            void Layer(float k, Color c)
            {
                rib.Break();
                rib.Add(grip + n * (w * k * 0.5f), grip - n * (w * k * 0.5f), c, c);
                rib.Add(end + n * (w * k), end - n * (w * k), c, c);
                rib.Add(end + way * (0.03f * k), end + way * (0.03f * k), c, c);
                rib.Break();
            }
        }

        static void HollowDiamond(Ribbon rib, Vector2 c, Vector2 way, float half, float across, float line)
        {
            Vector2 n = new(-way.y, way.x);
            Ring(line * 1.9f, ShadeInk);
            Ring(line * 0.8f, ShadeViolet);

            void Ring(float e, Color col)
            {
                Vector2 At(int k, float by)
                {
                    float a = Mathf.Max(0f, half + by * 1.6f), b = Mathf.Max(0f, across + by);
                    return (k % 4) switch { 0 => c + way * a, 1 => c + n * b, 2 => c - way * a, _ => c - n * b };
                }
                rib.Break();
                for (int k = 0; k <= 4; k++) rib.Add(At(k, e), At(k, -e), col, col);
                rib.Break();
            }
        }

        /// <summary>
        /// A blow of its lands on <paramref name="p"/>, or is met there: a hollow diamond along the cut springs open and breaks into its two halves. Eight
        /// frames on real time, so it opens in the hit-stop. A clean blow has a pearl splinter through it and three sparks, a heavy one five.
        /// </summary>
        internal void ShadeNick(Vector2 p, Vector2 dir, bool heavy, bool met)
        {
            Vector2 way = dir.sqrMagnitude > 1e-6f ? dir.normalized : Vector2.right, n = new(-way.y, way.x);
            float size = heavy ? 0.34f : met ? 0.2f : 0.25f;
            Dyn("ShadeNick", MeshKit.Alpha, Order + 58, 8 / 60f, true, (rib, u) =>
            {
                float open = 0.55f + 0.45f * KMath.Apply(Ease.OutExpo, Mathf.Clamp01(u / 0.25f)), apart = Mathf.Clamp01((u - 0.25f) / 0.75f);
                float reach = size * open, bulge = size * 0.27f * open, line = size * 0.075f * (1f - 0.85f * apart * apart);
                for (int k = -1; k <= 1; k += 2)
                {
                    Vector2 off = n * (k * size * 0.3f * KMath.Apply(Ease.OutQuad, apart)) + way * (k * size * 0.12f * apart);
                    Half(off, k, line * 1.9f, ShadeInk);
                    Half(off, k, line, ShadeViolet);
                }
                if (!met && u < 0.5f)
                {
                    float thin = size * 0.055f * (1f - u / 0.5f), far = size * 1.35f * open;
                    Kite(rib, p, way, -far, far, thin, ShadeInk, 0.008f, 0.5f);
                    Kite(rib, p, way, -far, far, thin, ShadePearl, 0f, 0.5f);
                }

                void Half(Vector2 off, int k, float w, Color c)
                {
                    Vector2 mid = p + off + n * (k * bulge);
                    rib.Break();
                    rib.Add(p + off - way * reach, p + off - way * reach, c, c);
                    rib.Add(mid + n * (k * w), mid - n * (k * w), c, c);
                    rib.Add(p + off + way * reach, p + off + way * reach, c, c);
                    rib.Break();
                }
            });
            if (met) return;
            float ang = KMath.Ang(way);
            for (int i = 0; i < (heavy ? 5 : 3); i++)
                Spark(p, KMath.Dir(ang + Random.Range(-34f, 34f)) * Random.Range(3f, 5.5f), ShadeViolet, 0.02f, 0.16f);
        }
    }

    /// <summary>
    /// One blow as the drawings make it: the way of the weapon's point, and of the hand that holds it, from the moment the point begins to move until the blow
    /// lands, in metres ahead of his feet and up. It comes from the clip's own pictures at the frames that show them, so it lies on the drawn blade at any
    /// frame rate, and a blow played late or slowly has the same shape.
    /// </summary>
    internal sealed class ShadePath
    {
        public const int N = 40;
        const int Fine = 8;
        public readonly Vector2[] point = new Vector2[N], hand = new Vector2[N];
        readonly float[] _frame = new float[N];
        readonly List<float> _new = new();              // the frames on which another picture comes up

        struct Node { public float frame; public Vector2 hand, point; }

        /// <summary>The frame the point begins to move at.</summary>
        public float Begins => _frame[0];

        /// <summary>How much of the path the picture on show at <paramref name="frame"/> has covered, 0 to 1.</summary>
        public float Head(float frame)
        {
            float shown = float.MinValue;
            foreach (float f in _new) if (f <= frame + 0.01f) shown = f;
            int i = -1;
            while (i + 1 < N && _frame[i + 1] <= shown + 0.01f) i++;
            return Mathf.Max(0, i) / (N - 1f);
        }

        /// <summary>The path of <paramref name="w"/> of <paramref name="move"/> as <paramref name="clip"/> shows it, or null when the point hardly moves.</summary>
        public static ShadePath Of(SpriteClip clip, MoveDef move, HitWindow w, float scale)
        {
            // a rising cut goes on through its window. Any other has done its work as it lands
            float last = w.from + (w.launch ? 5f : 0.5f);
            var s = new List<Node>();
            int image = -1;
            for (float t = Mathf.Max(0f, w.from - 5f); t <= last; t += 0.5f)
            {
                int i = clip.At(clip.Exposure(move, t));
                if (i == image) continue;
                image = i;
                Vector2 At(float[] uv) => SpriteFighterView.Anchor(clip, uv, default, 1f, scale);
                s.Add(new Node { frame = t, hand = At(clip.images[i].Blade_Hilt), point = At(clip.images[i].Blade_Tip) });
            }
            float Speed(int k) => (s[k + 1].point - s[k].point).magnitude / Mathf.Max(0.5f, s[k + 1].frame - s[k].frame);
            while (s.Count > 2 && Speed(0) < 0.12f) s.RemoveAt(0);
            while (s.Count > 2 && s[^1].frame > w.from && Speed(s.Count - 2) < 0.09f) s.RemoveAt(s.Count - 1);
            if (s.Count < 2) return null;

            // Between two pictures the blade swings round the hand. One that points at the camera has no angle worth following.
            var fine = new List<Node>();
            for (int k = 0; k + 1 < s.Count; k++)
            {
                Node a = s[k], b = s[k + 1];
                Vector2 ra = a.point - a.hand, rb = b.point - b.hand;
                float la = ra.magnitude, lb = rb.magnitude, angle = KMath.Ang(ra), turn = Mathf.DeltaAngle(angle, KMath.Ang(rb));
                bool swings = Mathf.Min(la, lb) > 0.55f && Mathf.Abs(turn) > 10f;
                for (int i = 0; i < Fine; i++)
                {
                    float t = i / (float)Fine;
                    Vector2 hand = Vector2.Lerp(a.hand, b.hand, t);
                    fine.Add(new Node
                    {
                        frame = Mathf.Lerp(a.frame, b.frame, t), hand = hand,
                        point = swings ? hand + KMath.Dir(angle + turn * t) * Mathf.Lerp(la, lb, t) : Vector2.Lerp(a.point, b.point, t),
                    });
                }
            }
            fine.Add(s[^1]);

            var along = new float[fine.Count];
            for (int i = 1; i < along.Length; i++) along[i] = along[i - 1] + (fine[i].point - fine[i - 1].point).magnitude;
            float whole = along[^1];
            if (whole < 0.4f) return null;
            var path = new ShadePath();
            foreach (var node in s) path._new.Add(node.frame);
            for (int i = 0, j = 0; i < N; i++)
            {
                float at = whole * i / (N - 1f);
                while (j < fine.Count - 2 && along[j + 1] < at) j++;
                float t = Mathf.InverseLerp(along[j], along[j + 1], at);
                path._frame[i] = Mathf.Lerp(fine[j].frame, fine[j + 1].frame, t);
                path.hand[i] = Vector2.Lerp(fine[j].hand, fine[j + 1].hand, t);
                path.point[i] = Vector2.Lerp(fine[j].point, fine[j + 1].point, t);
            }

            // A level cut comes round between it and the camera: bow it towards the viewer.
            Vector2 chord = path.point[N - 1] - path.point[0];
            float wide = Mathf.Abs(chord.x);
            if (wide > 0.9f && Mathf.Abs(chord.y) < 0.45f * wide && whole < 1.35f * chord.magnitude)
                for (int i = 0; i < N; i++) path.point[i].y -= 0.16f * wide * Mathf.Sin(Mathf.PI * i / (N - 1f));

            Round(path.point);
            Round(path.hand);
            return path;
        }

        static void Round(Vector2[] p)
        {
            for (int pass = 0; pass < 10; pass++)
            {
                Vector2 before = p[0];
                for (int i = 1; i < N - 1; i++)
                {
                    Vector2 here = p[i];
                    p[i] = 0.25f * before + 0.5f * here + 0.25f * p[i + 1];
                    before = here;
                }
            }
        }
    }

    /// <summary>
    /// Watches a Hollow Shade that fights in <see cref="EchoShadeStyle"/> and plays its effects: the stance it leaves standing, its cuts, the countdown of a
    /// blow that waits, the lit edge after a parry, and its contacts. The style puts it on the Shade it drives (<see cref="On"/>), and the style exists only
    /// on an Act II road (<see cref="FoeStyles.For(string,string)"/>), so no other Shade ever has one. Should the style be taken off, it draws nothing.
    /// It reads the fighter and changes nothing about him. In a headless fight it isn't made.
    /// </summary>
    [DefaultExecutionOrder(240)]        // after the fighter has drawn himself, before Vfx builds its ribbons
    public sealed class EchoShadeLight : MonoBehaviour
    {
        /// <summary>The stance's picture: how much of it is violet, how much of it is seen, and the frames it stays after the last blow.</summary>
        const float Tint = 0.82f, Seen = 0.5f, Stays = 3f;

        Fighter _f;
        MoveDef _move;
        float _frame, _until;
        readonly List<HitWindow> _blows = new();        // of the move it is in, those whose effect is still to come
        readonly Dictionary<HitWindow, ShadePath> _paths = new();
        bool _hangs;                                    // the wait before its second blow is still to be counted down
        SpriteFighterSet _pathsOf;
        int _parries;

        // the last picture of its stance, and that picture left behind
        SpriteRenderer _echo;
        MaterialPropertyBlock _block;
        Sprite _stance;
        Vector3 _at, _size, _left;
        float _since = float.MaxValue, _shown, _closing;
        bool _broken;

        /// <summary>Puts the effects on <paramref name="f"/> when he is on a screen. True once he has them.</summary>
        public static bool On(Fighter f)
        {
            if (f == null || !f.PresentsCombat || Vfx.I == null) return false;
            Attach(f);
            return true;
        }

        /// <summary>The same without asking for a screen, for pictures taken of a headless fight: call <see cref="Step"/> after each frame is drawn.</summary>
        public static EchoShadeLight Attach(Fighter f)
        {
            if (f.TryGetComponent<EchoShadeLight>(out var light)) return light;
            light = f.gameObject.AddComponent<EchoShadeLight>();
            light._f = f;
            light._parries = f.ParriesMade;
            f.onHit += light.Landed;
            return light;
        }

        /// <summary>The Shade is driven by its Act II style and drawn from its sprites.</summary>
        bool Worn => _f != null && _f.Sprites != null && Vfx.I != null && AIInputSource.Of(_f)?.Style is EchoShadeStyle;

        void LateUpdate() => Step(Time.deltaTime);

        public void Step(float dt)
        {
            if (!Worn) { PutAway(); return; }
            bool strikes = _f.InAttackMove;
            float frame = strikes ? Mathf.Max(_f.MoveTime, _f.moveFrame) : 0f;
            if (!strikes) { _move = null; _blows.Clear(); }
            else if (_f.move != _move || frame < _frame - 0.01f) Begin(_f.move);
            _frame = frame;
            if (strikes) Blows();
            Parry();
            Stance(dt);
        }

        void Begin(MoveDef move)
        {
            _move = move;
            _blows.Clear();
            _blows.AddRange(move.hits);
            _until = Fighter.LastActiveFrame(move);
            _hangs = false;
            if (_f.moves is HollowShadeMoves own)
            {
                _hangs = move == own.echo;          // it hangs its blade behind it before the second blow
                if (move == own.breath) Vfx.I.ShadeCountdown(_f, move, 14f, Path(move, move.hits[0])?.Begins ?? 31f);
                if (move == own.guard) Vfx.I.ShadeEdge(_f, move, move.counterFrom, move.counterTo);
            }
            // The Slip Step has afterimages of its own, and a throw or a counter stance has no blow. In a string the first picture stays.
            bool leaves = move.hits.Count > 0 && !move.fx.Exists(e => e.kind == FxKind.AfterImage);
            if (leaves && _stance != null && _since < 0.1f && (_echo == null || !_echo.enabled)) Leave();
        }

        /// <summary>Starts each blow's effect as its weapon begins to move.</summary>
        void Blows()
        {
            for (int i = 0; i < _blows.Count; i++)
            {
                var w = _blows[i];
                bool blade = w.points.Length > 0 && w.points[0] == HitPoint.Blade, thrust = w.strikeVector == StrikeVector.Thrust;
                var path = blade && !thrust ? Path(_move, w) : null;
                if (_frame < (path?.Begins ?? w.from)) continue;
                _blows.RemoveAt(i--);
                if (_frame > w.to) continue;        // it was over before it was seen
                if (path != null) Vfx.I.ShadeCrescent(_f, _move, w, path, w.level == HitLevel.Overhead ? 0.34f : w.heavy ? 0.27f : 0.22f, w.heavy ? 11 / 60f : 9 / 60f);
                else Vfx.I.ShadeLance(_f, _move, w, !blade);
            }
            if (!_hangs || _frame < _move.hits[0].to + 2f) return;
            _hangs = false;
            var next = _move.hits[^1];
            Vfx.I.ShadeCountdown(_f, _move, _frame, Path(_move, next)?.Begins ?? next.from - 4f);
        }

        ShadePath Path(MoveDef move, HitWindow w)
        {
            var set = _f.Sprites.Set;
            if (_pathsOf != set) { _paths.Clear(); _pathsOf = set; }
            if (_paths.TryGetValue(w, out var path)) return path;
            var clip = set.ForMove(move.id);
            return _paths[w] = clip != null ? ShadePath.Of(clip, move, w, _f.Sprites.Scale) : null;
        }

        void Parry()
        {
            if (_f.ParriesMade > _parries)
            {
                Vfx.I.ShadeEdge(_f);
                if (_f.HasParryContact) Vfx.I.ShadeNick(_f.LastParryContact, _f.Sprites.Weapon(1f) - _f.Sprites.Weapon(0f), false, met: true);
            }
            _parries = _f.ParriesMade;
        }

        void Landed(Fighter by, Fighter on, HitInfo info, HitResult result)
        {
            if (result is not (HitResult.Hit or HitResult.Blocked) || info.origin != HitOrigin.Melee || info.w == null || info.window < 0 || !Worn) return;
            Vector2 dir = info.hasStrikeGeometry && info.swingDir.sqrMagnitude > 0.01f ? info.swingDir : new Vector2(_f.facing, 0f);
            Vfx.I.ShadeNick(info.contact, dir, info.w.heavy || info.w.knockdown, result == HitResult.Blocked);
        }

        // ---- the stance that stays ----

        void Leave()
        {
            if (_echo == null)
            {
                _echo = new GameObject("ShadeEcho").AddComponent<SpriteRenderer>();
                _echo.gameObject.layer = gameObject.layer;
                _echo.transform.SetParent(Vfx.I.transform, false);
                _echo.sharedMaterial = MeshKit.Alpha;
            }
            _left = _at;
            _echo.sprite = _stance;
            _echo.transform.position = _at;
            _echo.transform.localScale = _size;
            _echo.enabled = true;
            _shown = 0f;
            _closing = -1f;
            _broken = false;
        }

        /// <summary>
        /// The stance's picture stands until the last blow of the string is over, then runs after the Shade and closes into it. A Shade that is hit loses it
        /// where it stands.
        /// </summary>
        void Stance(float dt)
        {
            var body = _f.Sprites.Body;
            if (_echo != null && _echo.enabled)
            {
                _shown += dt;
                if (_closing >= 0f) _closing += dt;
                else if (_move == null || _frame > _until + Stays)
                {
                    _closing = 0f;
                    _broken = _f.state is FState.Hitstun or FState.Launched or FState.Thrown or FState.Down or FState.KO;
                }
                float q = Mathf.Max(0f, _closing) / (_broken ? 0.1f : 0.2f);
                if (q >= 1f || !body.enabled) _echo.enabled = false;
                else
                {
                    _echo.transform.position = _broken ? _left : Vector3.Lerp(_left, body.transform.position, q * q);
                    _echo.sortingOrder = _f.rig.baseOrder - 40;
                    _block ??= new MaterialPropertyBlock();
                    _block.SetVector(MeshKit.PropColor, new Vector4(1f, 1f, 1f, Seen * Mathf.Clamp01(_shown / 0.07f) * (1f - q)));
                    _block.SetColor(MeshKit.PropFlashColor, Color.Lerp(Vfx.ShadeDeep, Vfx.ShadeViolet, 0.25f));
                    _block.SetFloat(MeshKit.PropFlash, Tint);
                    _echo.SetPropertyBlock(_block);
                }
            }
            if (_f.state is FState.Idle or FState.Walk or FState.Crouch && body.enabled)
                (_stance, _at, _size, _since) = (body.sprite, body.transform.position, body.transform.lossyScale, 0f);
            else _since += dt;
        }

        void PutAway()
        {
            _move = null;
            _blows.Clear();
            _hangs = false;
            if (_echo != null) _echo.enabled = false;
        }

        void OnDisable() => PutAway();

        void OnDestroy()
        {
            if (_f != null) _f.onHit -= Landed;
            if (_echo != null) MeshKit.DestroySafe(_echo.gameObject);
        }
    }
}
