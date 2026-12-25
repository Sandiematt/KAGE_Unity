using Kage.CombatLab;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The Hollow Flicker's effects on Act II's roads (docs/act2-sprite-moves/hollow_flicker.md): <b>what is left where it was</b>. A short torn smear behind a
    /// dash, violet slivers hanging where it stood, a cut that is gone in eight frames, a hard little contact, and before its heaviest blow a light that fills
    /// the blade while three marks climb the way the blow will go. Vacant Step draws a hairline to the place it will come out at, and a glint opens there as it does.
    /// <para><b>Only where the chapter's style is.</b> <see cref="EchoFlickerStyle"/> asks for them (<see cref="EchoFlickerFollow"/>) and nothing else does, and they end
    /// on the first frame its brain has no such style. The Flicker of Act I's roads has none.</para>
    /// <para><b>On the drawing.</b> Its set has no anchor points: the hips are the manifest's <c>pivot</c>, the near knife its <c>Off_Hilt</c> and <c>Off_Tip</c>, the
    /// far one <see cref="SpriteBridge.Weapon"/>, the boot <see cref="SpriteBridge.Contact"/>. Everything goes by the move's clock and holds still in a hit-stop, but for
    /// the contact, which opens in it.</para>
    /// <para><b>Flat and hard-edged</b>, in three values as it is drawn: an ink outline, a violet body, and only the thin core lit. At most six effects at once (smear,
    /// slivers, two cuts, tell, contact) and twelve slivers, in three ribbons that are never made anew.</para>
    /// </summary>
    public partial class Vfx
    {
        static readonly Color EchoFlickerInk = new(0.07f, 0.05f, 0.14f, 1f), EchoFlickerBody = HollowPalette.Violet, EchoFlickerDeep = HollowPalette.VioletDeep,
            EchoFlickerHot = HollowPalette.Eye;

        /// <summary>Hangs the marks on <paramref name="f"/>, for as long as its brain has the Act II style. Asked by <see cref="EchoFlickerStyle"/> alone.</summary>
        public EchoFlickerMarks EchoFlickerFollow(Fighter f)
        {
            if (f == null || f.rig == null) return null;
            var marks = new EchoFlickerMarks(this, f);
            Track("EchoFlickerBehind", MeshKit.Alpha, f.rig.baseOrder - 45, EchoFlickerMarks.Life, marks.Behind);
            Track("EchoFlickerFront", MeshKit.Alpha, Order + 54, EchoFlickerMarks.Life, marks.Front);
            Track("EchoFlickerLit", AddHDR(1.7f), Order + 56, EchoFlickerMarks.Life, marks.Lit);
            return marks;
        }

        /// <summary>
        /// A blow of its landed (or was <paramref name="guarded"/>) at <paramref name="p"/>: a long shard on along the blow, a short one back and two across, open in two frames and
        /// gone in seven. Guarded, two across the guard and no more. On real time, so it opens in the hit-stop.
        /// </summary>
        public void EchoFlickerContact(Vector2 p, Vector2 dir, bool heavy, bool guarded)
        {
            float a = KMath.Ang(dir), size = heavy ? 1.35f : 1f, lean = Random.Range(-12f, 12f);
            var shards = guarded
                ? new[] { new Vector3(a + 84f + lean, 0.2f, 0.022f), new Vector3(a - 96f + lean, 0.15f, 0.018f) }
                : new[]
                {
                    new Vector3(a + lean * 0.4f, 0.46f * size, 0.036f * size), new Vector3(a + 180f + lean, 0.17f * size, 0.024f * size),
                    new Vector3(a + 62f + lean, 0.23f * size, 0.022f * size), new Vector3(a - 74f + lean, 0.19f * size, 0.02f * size),
                };
            void Draw(Ribbon rib, float u, float edge, float half, float reach, Color c)
            {
                float head = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(0.4f + u / 0.35f)), root = Mathf.Pow(Mathf.Clamp01((u - 0.2f) / 0.8f), 1.5f) - 0.2f * (1f - u);
                float thin = 1f - u * u;
                foreach (var s in shards)
                    Kite(rib, p, KMath.Dir(s.x), s.y * root, s.y * Mathf.Lerp(root, Mathf.Max(root, head), reach), s.z * half * thin, c, edge * (1f - 0.5f * u), 0.28f);
            }
            float life = (guarded ? 6 : heavy ? 9 : 7) / 60f;
            Dyn("EchoFlickerContact", MeshKit.Alpha, Order + 58, life, true, (rib, u) =>
            {
                Draw(rib, u, 0.014f, 1f, 1f, EchoFlickerInk);
                Draw(rib, u, 0f, 1f, 1f, EchoFlickerBody);
            });
            Dyn("EchoFlickerContactCore", AddHDR(2f), Order + 60, life * 0.6f, true, (rib, u) => Draw(rib, u * 0.6f, 0f, 0.5f * (1f - u), 0.7f, EchoFlickerHot));
        }

        /// <summary>The marks of one Flicker: what it samples off the drawing each frame, and the shapes made of it.</summary>
        public sealed class EchoFlickerMarks
        {
            /// <summary>Seconds they last before the style hangs them on anew.</summary>
            internal const float Life = 600f;
            const float SmearLife = 0.11f, PassLife = 0.16f, SmearMost = 0.95f, PassMost = 1.7f;     // seconds, and metres a smear may be long
            const float AtBack = 0.12f;                     // metres behind its hips a smear starts
            const float Quick = 4.6f;                       // m/s: a step is no dash
            const int Slivers = 12, Path = 16, Cut = 20, Fine = 6;

            struct Place { public Vector2 at; public float time; }
            struct Sliver { public Vector2 at, v; public float angle, turn, length, half, born, life; }
            sealed class Stroke
            {
                public readonly Vector2[] grip = new Vector2[Cut], tip = new Vector2[Cut];
                public readonly float[] time = new float[Cut];
                public int n;
                public float width, most, seed;
                public bool over;               // the knife has turned back: the rest of the window is no cut
            }

            readonly Vfx _vfx;
            readonly Fighter _f;
            readonly Place[] _path = new Place[Path];
            readonly Sliver[] _slivers = new Sliver[Slivers];
            readonly Stroke[] _cuts = { new(), new() };
            int _n, _sliver, _cut, _entry = -1;
            float _now = -1f, _smearLife = SmearLife, _smearMost = SmearMost, _seed;
            bool _was, _left, _arrived, _ended;
            HitWindow _window;
            Vector2 _hips, _out, _came;                     // where Vacant Step will come out, on the floor, and where it did, at its hips

            // worked out and used within one call, on the main thread
            static readonly Vector2[] P = new Vector2[(Cut - 1) * Fine + 1], Q = new Vector2[P.Length], Inward = new Vector2[P.Length];
            static readonly float[] T = new float[P.Length], W = new float[P.Length];
            static readonly Vector2[] Trail = new Vector2[Path];

            /// <summary>They are over: the style is gone, or the scene's effects are.</summary>
            public bool Done => _ended || _vfx == null;

            internal EchoFlickerMarks(Vfx vfx, Fighter f)
            {
                _vfx = vfx;
                _f = f;
                f.onHit += Landed;
                for (int i = 0; i < Slivers; i++) _slivers[i].born = -9f;
            }

            /// <summary>The switch: this fighter lives, and its brain fights in the chapter's style.</summary>
            bool On => _f != null && _f.rig != null && _f.isActiveAndEnabled && AIInputSource.Of(_f)?.Style is EchoFlickerStyle;

            void End()
            {
                if (_ended) return;
                _ended = true;
                if (_f != null) _f.onHit -= Landed;
            }

            void Landed(Fighter by, Fighter on, HitInfo info, HitResult result)
            {
                if (_vfx == null || result is not (HitResult.Hit or HitResult.Blocked) || info.w == null || !On) return;
                Vector2 dir = info.swingDir.sqrMagnitude > 1e-6f ? info.swingDir.normalized
                    : info.w.launch ? new Vector2(0.45f * _f.facing, 0.9f).normalized : new Vector2(_f.facing, 0.08f).normalized;
                _vfx.EchoFlickerContact(info.contact, dir, info.w.heavy || info.crit, result == HitResult.Blocked);
            }

            // -------------------------------------------------------------- the three layers

            internal bool Behind(Ribbon rib, float u)
            {
                if (!Follow(u)) return false;
                DrawSmear(rib);
                return true;
            }

            internal bool Front(Ribbon rib, float u)
            {
                if (!Follow(u)) return false;
                DrawSlivers(rib);
                foreach (var cut in _cuts) DrawCut(rib, cut, false);
                DrawTells(rib, false);
                return true;
            }

            internal bool Lit(Ribbon rib, float u)
            {
                if (!Follow(u)) return false;
                foreach (var cut in _cuts) DrawCut(rib, cut, true);
                DrawTells(rib, true);
                return true;
            }

            // -------------------------------------------------------------- what the drawing does

            /// <summary>Takes this frame's sample, for whichever layer comes first. False once they are over.</summary>
            bool Follow(float u)
            {
                if (_ended) return false;
                float now = u * Life;
                if (!On || now > Life - 0.5f) { End(); return false; }
                if (now <= _now) return true;           // another layer of this frame, or the fight stands still
                float dt = _now < 0f ? 0f : now - _now;
                _now = now;
                Vector2 hips = Hips();
                if (dt > 0f) Move(hips, dt);
                _hips = hips;
                Swing();
                return true;
            }

            void Move(Vector2 hips, float dt)
            {
                var m = _f.IsAttacking ? _f.move : null;
                float t = _f.MoveTime, way = hips.x - _hips.x;
                bool through = m != null && m.id == EchoFlickerMoves.ThroughMove, dash = _f.state == FState.Dash;
                if (_entry != _f.StateEntries)
                {
                    _entry = _f.StateEntries;
                    _left = _arrived = false;
                }

                // the smear: a path of the hips for as long as it is quick
                bool quick = (dash || m != null) && Mathf.Abs(way) > Quick * dt && Mathf.Abs(way) < 2.2f;
                if (quick)
                {
                    if (!_was)
                    {
                        _n = 0;
                        _seed = Random.value;
                        Put(_hips, _now - dt);
                    }
                    _smearLife = through ? PassLife : SmearLife;
                    _smearMost = through ? PassMost : SmearMost;
                    Put(hips, _now);
                }
                _was = quick;

                // the slivers: once as it goes, where it stood, and a few where Vacant Step comes out
                bool goes = dash || (m != null && (m == _f.moves.backflip ? t >= 2f : through ? t >= EchoFlickerMoves.Leaves : m.id == "flicker.step" && t >= 3f));
                if (goes && !_left && Mathf.Abs(way) > 0.02f)
                {
                    _left = true;
                    Scatter(_hips, Mathf.Sign(way), through ? 6 : 5);
                }
                if (through && !_arrived && t >= EchoFlickerMoves.Arrives)
                {
                    _arrived = true;
                    _came = hips;
                    Scatter(hips, Mathf.Sign(way == 0f ? -_f.facing : way), 3);
                }
                // where Vacant Step will come out: it follows Kage until it leaves the floor, as the step does
                if (through && t < EchoFlickerMoves.Leaves && _f.opponent != null)
                    _out = new Vector2(EchoFlickerMoves.ComesOutAt(_f), Floor);
            }

            void Put(Vector2 at, float time)
            {
                if (_n == Path)
                {
                    _n--;
                    System.Array.Copy(_path, 1, _path, 0, _n);
                }
                _path[_n++] = new Place { at = at, time = time };
            }

            /// <summary>Slivers of it up the height of its body at <paramref name="hips"/>, drawn after it a little way.</summary>
            void Scatter(Vector2 hips, float way, int count)
            {
                for (int i = 0; i < count; i++)
                {
                    float up = count == 1 ? 0.5f : i / (count - 1f);
                    float lean = Random.Range(-30f, 30f);
                    _slivers[_sliver] = new Sliver
                    {
                        at = hips + new Vector2(Random.Range(-0.17f, 0.17f), Mathf.Lerp(-0.42f, 0.6f, up) + Random.Range(-0.06f, 0.06f)),
                        v = new Vector2(way * Random.Range(0.5f, 1.7f), Random.Range(-0.1f, 0.35f)),
                        angle = way > 0f ? lean : 180f - lean, turn = Random.Range(-60f, 60f),
                        length = Random.Range(0.17f, 0.31f), half = Random.Range(0.013f, 0.021f),
                        born = _now, life = Random.Range(0.2f, 0.34f),
                    };
                    _sliver = (_sliver + 1) % Slivers;
                }
            }

            /// <summary>
            /// The knife or the boot while a blow of its move goes through: from three frames before it can hit to the last on which it does. A rising cut comes from behind its back,
            /// so that one starts as the knife is in front.
            /// </summary>
            void Swing()
            {
                HitWindow window = null;
                if (_f.IsAttacking)
                    foreach (var w in _f.move.hits)
                        if (_f.MoveTime >= w.from - (w.strikeVector == StrikeVector.Upward ? 1 : 3) && _f.MoveTime <= w.to + 0.5f) window = w;
                if (window == null) { _window = null; return; }
                if (window != _window)
                {
                    _window = window;
                    _cut = 1 - _cut;
                    var next = _cuts[_cut];
                    next.n = 0;
                    next.over = false;
                    next.seed = Random.value;
                    next.width = window.heavy ? 0.17f : window.strikeVector == StrikeVector.Thrust ? 0.07f : 0.115f;
                    next.most = window.heavy ? 1.3f : 0.85f;
                }
                var cut = _cuts[_cut];
                if (cut.over || cut.n == Cut) return;
                Limb(window.points[0], out var grip, out var tip);
                if (window.strikeVector == StrikeVector.Low)
                {
                    if (_f.MoveTime >= window.from) Scoop(cut, tip);
                    return;
                }
                if (cut.n > 0)
                {
                    Vector2 step = tip - cut.tip[cut.n - 1];
                    if (step.sqrMagnitude < 0.0009f) return;                                     // the same picture still
                    if (cut.n > 1 && Vector2.Dot(step, cut.tip[cut.n - 1] - cut.tip[cut.n - 2]) < 0f) { cut.over = true; return; }
                }
                (cut.grip[cut.n], cut.tip[cut.n], cut.time[cut.n]) = (grip, tip, _now);
                cut.n++;
            }

            /// <summary>
            /// Sever is a short push in the drawing, with the knife low, and its own path would hardly show. So it gets the whole way at once: down from the knee, along at the height of
            /// his shins and up to the drawn point. That it goes low is what the player has to see.
            /// </summary>
            void Scoop(Stroke cut, Vector2 tip)
            {
                const int Places = 7;
                Vector2 from = tip + new Vector2(-0.62f * _f.facing, -0.02f), under = tip + new Vector2(-0.16f * _f.facing, -0.52f), eye = tip + new Vector2(-0.25f * _f.facing, 0.3f);
                for (int i = 0; i < Places; i++)
                {
                    float q = i / (Places - 1f);
                    Vector2 at = Vector2.Lerp(Vector2.Lerp(from, under, q), Vector2.Lerp(under, tip, q), q);
                    at.y = Mathf.Max(at.y, Floor + 0.05f);
                    (cut.grip[i], cut.tip[i], cut.time[i]) = (eye, at, _now - (1f - q) * 3f / 60f);
                }
                cut.n = Places;
                cut.over = true;
            }

            // -------------------------------------------------------------- places on the drawing

            float Floor => _f.rig.groundY + 0.02f;

            Vector2 At(SpriteBridge s, float[] uv) => SpriteFighterView.Anchor(s.Clip, uv, s.Stands, s.Facing, s.Scale);

            SpriteDrawing Picture(SpriteBridge s) => s.Clip.images[s.Clip.At(s.Exposure)];

            Vector2 Hips()
            {
                var s = _f.Sprites;
                if (s == null) return _f.SeenHips;
                if (s.Point(SpritePoint.Hips, out var at, out _)) return at;
                return Picture(s).pivot is { Length: 2 } pivot ? At(s, pivot) : _f.SeenHips;
            }

            /// <summary>The part that strikes, from its root to its point: a knife from the hand, a boot from the hip.</summary>
            void Limb(HitPoint point, out Vector2 grip, out Vector2 tip)
            {
                var s = _f.Sprites;
                if (point is HitPoint.FootN or HitPoint.FootF)
                    (grip, tip) = (_hips, s != null ? s.Contact : _f.rig.World(point == HitPoint.FootN ? B.FootN : B.FootF, Vector2.zero));
                else if (s == null)
                    (grip, tip) = point == HitPoint.BladeN
                        ? (_f.rig.World(B.HandN, _f.NearBladeBaseLocal), _f.rig.World(B.HandN, _f.NearBladeTipLocal))
                        : (_f.rig.World(B.Sword, _f.BladeBaseLocal), _f.rig.World(B.Sword, _f.BladeTipLocal));
                else if (point == HitPoint.BladeN && Picture(s) is { Off_Hilt: { Length: 2 } hilt, Off_Tip: { Length: 2 } end })
                    (grip, tip) = (At(s, hilt), At(s, end));
                else (grip, tip) = (s.Weapon(0f), s.Weapon(1f));
            }

            // -------------------------------------------------------------- shapes

            /// <summary>Three torn bands along the way it came, at its shoulders, hips and shins, none as long as another: the tail runs up to it as it stops.</summary>
            void DrawSmear(Ribbon rib)
            {
                int first = 0;
                while (first < _n && _now - _path[first].time > _smearLife) first++;
                int n = 0;
                for (int i = first; i < _n; i++) Trail[n++] = _path[i].at;
                if (n < 2) return;
                float whole = 0f;
                for (int i = 1; i < n; i++) whole += Mathf.Abs(Trail[i].x - Trail[i - 1].x);
                float fade = 1f - Mathf.Clamp01((_now - _path[_n - 1].time) / _smearLife);      // full while it still goes
                whole = (Mathf.Min(whole, _smearMost) - AtBack) * fade;
                if (whole < 0.08f) return;
                float full = Mathf.SmoothStep(0f, 1f, whole / 0.55f);           // thin while it is short, or it would be a lump
                for (int layer = 0; layer < 3; layer++)
                    for (int band = 0; band < 3; band++)
                    {
                        float up = band == 0 ? 0.4f : band == 1 ? 0.05f : -0.38f, half = band == 0 ? 0.05f : band == 1 ? 0.095f : 0.04f;
                        float length = whole * (band == 0 ? 1f : band == 1 ? 0.78f : 0.58f);
                        const int Parts = 14;
                        rib.Break();
                        for (int i = 0; i <= Parts; i++)
                        {
                            float q = i / (float)Parts;             // 0 at the torn end, 1 at the body
                            Vector2 at = Back(n, AtBack + length * (1f - q));
                            at.y += up;
                            float tooth = Mathf.Abs(Mathf.Repeat(q * 3.4f + _seed + band * 0.37f, 1f) * 2f - 1f);
                            float w = full * half * Mathf.Pow(q, 0.8f) * (1f - 0.62f * (1f - q) * tooth) * Mathf.Lerp(0.35f, 1f, fade) * (1f - 0.9f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.8f, 1f, q)));
                            if (layer == 0) rib.Add(at + Vector2.up * (w + 0.013f * q), at - Vector2.up * (w + 0.02f * q), EchoFlickerInk, EchoFlickerInk);
                            else if (layer == 1) rib.Add(at + Vector2.up * w, at - Vector2.up * w, EchoFlickerDeep, EchoFlickerDeep);
                            else rib.Add(at + Vector2.up * w, at + Vector2.up * (w * 0.42f), EchoFlickerBody, EchoFlickerBody);
                        }
                        rib.Break();
                    }
            }

            /// <summary>The place <paramref name="metres"/> back along the first <paramref name="n"/> places of <see cref="Trail"/>.</summary>
            static Vector2 Back(int n, float metres)
            {
                for (int i = n - 1; i > 0; i--)
                {
                    float step = Mathf.Abs(Trail[i].x - Trail[i - 1].x);
                    if (metres <= step && step > 1e-5f) return Vector2.Lerp(Trail[i], Trail[i - 1], metres / step);
                    metres -= step;
                }
                return Trail[0];
            }

            void DrawSlivers(Ribbon rib)
            {
                for (int layer = 0; layer < 3; layer++)
                    for (int i = 0; i < Slivers; i++)
                    {
                        var s = _slivers[i];
                        float age = _now - s.born, a = age / Mathf.Max(0.01f, s.life);
                        if (a < 0f || a >= 1f) continue;
                        Vector2 at = s.at + s.v * ((1f - Mathf.Exp(-7f * age)) / 7f) + Vector2.down * (0.9f * age * age);
                        Vector2 d = KMath.Dir(s.angle + s.turn * age);
                        float open = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(0.3f + a / 0.2f)), root = Mathf.Pow(a, 1.6f), half = s.half * (1f - a * a);
                        if (layer == 0) Kite(rib, at, d, s.length * root, s.length * open, half, EchoFlickerInk, 0.011f * (1f - a), 0.4f);
                        else if (layer == 1) Kite(rib, at, d, s.length * root, s.length * open, half, EchoFlickerBody, 0f, 0.4f);
                        else if (a < 0.45f) Kite(rib, at, d, s.length * Mathf.Lerp(root, open, 0.25f), s.length * open * 0.85f, half * 0.4f, EchoFlickerHot, 0f, 0.4f);
                    }
            }

            /// <summary>
            /// A blow, along the way its point was drawn. Between two pictures the knife turns round the hand, so the path has no corners. Widest just behind the point, eaten from its tail,
            /// and gone eight frames after the knife passed. <paramref name="lit"/>: its thin outer edge alone.
            /// </summary>
            void DrawCut(Ribbon rib, Stroke cut, bool lit)
            {
                const float life = 8 / 60f;
                if (cut.n < 2 || _now - cut.time[cut.n - 1] > life) return;
                int n = 0;
                float whole = 0f;
                for (int k = 0; k + 1 < cut.n; k++)
                {
                    Vector2 a = cut.tip[k] - cut.grip[k], b = cut.tip[k + 1] - cut.grip[k + 1];
                    float from = KMath.Ang(a), turn = Mathf.DeltaAngle(from, KMath.Ang(b)), la = a.magnitude, lb = b.magnitude;
                    for (int i = 0; i < Fine; i++)
                    {
                        float s = i / (float)Fine;
                        Vector2 grip = Vector2.Lerp(cut.grip[k], cut.grip[k + 1], s);
                        Put(ref n, ref whole, grip + KMath.Dir(from + turn * s) * Mathf.Lerp(la, lb, s), grip, Mathf.Lerp(cut.time[k], cut.time[k + 1], s));
                    }
                }
                Put(ref n, ref whole, cut.tip[cut.n - 1], cut.grip[cut.n - 1], cut.time[cut.n - 1]);
                if (whole < 0.14f) return;
                for (int pass = 0; pass < 6; pass++)
                {
                    for (int i = 1; i < n - 1; i++) Q[i] = 0.25f * P[i - 1] + 0.5f * P[i] + 0.25f * P[i + 1];
                    for (int i = 1; i < n - 1; i++) P[i] = Q[i];
                }

                float width = Mathf.Min(cut.width, 0.2f * whole);                           // the first pictures of a swing leave no flag on the point
                float closed = Mathf.Clamp01((_now - cut.time[cut.n - 1]) / 0.05f);         // it ends in a point once the knife has gone on
                int start = n - 1, first = -1;
                for (float left = cut.most; start > 0 && left > 0f; start--) left -= (P[start] - P[start - 1]).magnitude;
                // the band lies towards the hand, on one side of the path from end to end
                float side = 0f;
                for (int i = Mathf.Max(1, start); i < n; i++)
                {
                    Vector2 step = P[i] - P[i - 1];
                    side += -step.y * Inward[i].x + step.x * Inward[i].y;
                }
                side = side < 0f ? -1f : 1f;
                for (int i = start; i < n; i++)
                {
                    float u = i / (n - 1f), age = (_now - T[i]) / (life * (0.55f + 0.45f * u));
                    Vector2 track = P[Mathf.Min(n - 1, i + 1)] - P[Mathf.Max(0, i - 1)], across = new Vector2(-track.y, track.x).normalized * side;
                    Q[i] = across;
                    if (age >= 1f) { W[i] = 0f; first = -1; continue; }
                    if (first < 0) first = i;
                    float along = Mathf.InverseLerp(first, n - 1, i), tooth = Mathf.Abs(Mathf.Repeat(u * 4.6f + cut.seed, 1f) * 2f - 1f);
                    W[i] = width * Mathf.SmoothStep(0f, 1f, along / 0.7f) * (1f - Mathf.Lerp(0.75f, 1f, closed) * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.8f, 1f, along))) *
                        (1f - age * age) * (1f - 0.55f * Mathf.Clamp01(age) * tooth);
                }
                if (first < 0 || n - first < 3) return;
                if (lit)
                {
                    rib.Break();
                    for (int i = first; i < n; i++) rib.Add(P[i], P[i] + Q[i] * (W[i] * 0.3f), EchoFlickerHot, EchoFlickerHot);
                    rib.Break();
                    return;
                }
                for (int layer = 0; layer < 3; layer++)
                {
                    rib.Break();
                    for (int i = first; i < n; i++)
                    {
                        float edge = Mathf.Min(0.013f, W[i] * 0.6f);
                        if (layer == 0) rib.Add(P[i] - Q[i] * edge, P[i] + Q[i] * (W[i] + edge * 1.3f), EchoFlickerInk, EchoFlickerInk);
                        else if (layer == 1) rib.Add(P[i], P[i] + Q[i] * W[i], EchoFlickerDeep, EchoFlickerDeep);
                        else rib.Add(P[i], P[i] + Q[i] * (W[i] * 0.62f), EchoFlickerBody, EchoFlickerBody);
                    }
                    rib.Break();
                }
            }

            static void Put(ref int n, ref float whole, Vector2 tip, Vector2 grip, float time)
            {
                if (n > 0) whole += (tip - P[n - 1]).magnitude;
                (P[n], Inward[n], T[n]) = (tip, grip - tip, time);
                n++;
            }

            /// <summary>A straight hard-edged bar, <paramref name="half"/> to each side.</summary>
            static void Bar(Ribbon rib, Vector2 a, Vector2 b, float half, Color c)
            {
                Vector2 d = b - a;
                if (d.sqrMagnitude < 1e-8f || half <= 0f) return;
                Vector2 n = new Vector2(-d.y, d.x).normalized * half;
                rib.Break();
                rib.Add(a + n, a - n, c, c);
                rib.Add(b + n, b - n, c, c);
                rib.Break();
            }

            /// <summary>What warns of its two great moves, on the move's clock and gone if the move is.</summary>
            void DrawTells(Ribbon rib, bool lit)
            {
                if (!_f.IsAttacking) return;
                float t = _f.MoveTime;
                if (_f.move.id == "flicker.rise") Rising(rib, t, lit);
                else if (_f.move.id == EchoFlickerMoves.ThroughMove) Passing(rib, t, lit);
            }

            /// <summary>
            /// Rising Splinter, its heaviest blow (frame 15): from frame 2 light fills the far blade from the hand to the point, and in front of it three marks climb one after the other,
            /// the way the blow will go. The point glints as the blade is full.
            /// </summary>
            void Rising(Ribbon rib, float t, bool lit)
            {
                if (t < 2f || t >= 15f) return;
                Limb(HitPoint.Blade, out var grip, out var tip);
                float full = Mathf.Clamp01((t - 2f) / 8f), out_ = 1f - Mathf.Clamp01((t - 13f) / 2f);
                Vector2 to = Vector2.Lerp(grip, tip, KMath.Apply(Ease.OutQuad, full));
                if (lit)
                {
                    Bar(rib, grip, to, 0.0075f * out_, EchoFlickerHot);
                    float pop = Mathf.Clamp01((t - 9f) / 2f) * out_;
                    GlintShape(rib, tip, 0.2f * pop, 90f, EchoFlickerHot, EchoFlickerBody.WithA(0f));
                    return;
                }
                Bar(rib, grip, to, 0.026f * out_, EchoFlickerInk);
                Bar(rib, grip, to, 0.015f * out_, EchoFlickerBody);
                for (int layer = 0; layer < 2; layer++)
                    for (int i = 0; i < 3; i++)
                    {
                        float open = KMath.Apply(Ease.OutExpo, Mathf.Clamp01((t - 3f - 2.5f * i) / 3f));
                        if (open <= 0f) continue;
                        Vector2 at = new(_hips.x + _f.facing * (0.62f + 0.07f * i), Floor + 0.2f + 0.34f * i);
                        Kite(rib, at, KMath.Dir(90f - 7f * _f.facing), 0f, (0.25f + 0.05f * i) * open, (0.029f + 0.004f * i) * out_, layer == 0 ? EchoFlickerInk : EchoFlickerBody,
                            layer == 0 ? 0.011f * out_ : 0f, 0.35f);
                    }
            }

            /// <summary>
            /// Vacant Step: a hairline runs from its feet under Kage to where it will come out, and two slivers stand there until it does (frame 11). On that frame a violet glint opens over the
            /// spot, so that he knows where to look, and then the point of the drawn-back knife brightens until the blow.
            /// </summary>
            void Passing(Ribbon rib, float t, bool lit)
            {
                // the arrival: open in two frames, gone in ten
                float since = t - EchoFlickerMoves.Arrives, open = KMath.Apply(Ease.OutExpo, Mathf.Clamp01((since + 1f) / 3f)), thin = 1f - Mathf.Clamp01(since / 10f);
                Vector2 sign = _came + Vector2.up * 0.34f;
                bool shows = _arrived && since >= 0f && thin > 0f;
                if (lit)
                {
                    if (shows) GlintShape(rib, sign, 0.2f * open * thin, 90f, EchoFlickerHot, EchoFlickerBody.WithA(0f));
                    if (t < EchoFlickerMoves.Arrives + 1 || t >= EchoFlickerMoves.Cuts) return;
                    float q = Mathf.InverseLerp(EchoFlickerMoves.Arrives + 1, EchoFlickerMoves.Cuts - 1, t);
                    Limb(HitPoint.Blade, out _, out var tip);
                    GlintShape(rib, tip, Mathf.Lerp(0.06f, 0.19f, q * q), 20f + 50f * q, EchoFlickerHot, EchoFlickerBody.WithA(0f));
                    return;
                }
                if (shows)
                    for (int layer = 0; layer < 2; layer++)
                        for (int i = 0; i < 4; i++)
                            Kite(rib, sign, KMath.Dir(90f * i), -0.03f, (i % 2 == 1 ? 0.34f : 0.2f) * open, 0.034f * thin, layer == 0 ? EchoFlickerInk : EchoFlickerBody, layer == 0 ? 0.013f * thin : 0f, 0.22f);
                if (t >= EchoFlickerMoves.Arrives) return;
                float from = _f.Pos.x, run = KMath.Apply(Ease.OutQuad, Mathf.Clamp01(t / 3f));
                for (int layer = 0; layer < 2; layer++)
                {
                    Color c = layer == 0 ? EchoFlickerInk : EchoFlickerBody;
                    float edge = layer == 0 ? 0.007f : 0f;
                    Bar(rib, new Vector2(from, Floor), new Vector2(Mathf.Lerp(from, _out.x, run), Floor), 0.007f + edge, c);
                    if (run < 0.85f) continue;
                    for (int side = -1; side <= 1; side += 2)
                        Kite(rib, new Vector2(_out.x + side * 0.12f, Floor), KMath.Dir(90f + side * 9f), 0f, 0.26f, 0.019f, c, edge, 0.3f);
                }
            }
        }
    }
}
