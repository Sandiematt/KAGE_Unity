using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The Hollow Ward's effects (docs/act2-sprite-moves/hollow_ward.md): <b>the wards of a lock</b>. Concentric, notched bars follow the staff and ring its
    /// blows, boards stand up where it shuts the road, and a paling jumps out of the deck where the staff meets it. Every end is cut square: the pointed
    /// cuts are Kage's and Raikon's, the crescents Utsushi's and Akari's. Flat, like the drawings: a violet body in a near-black edge, and white only in the
    /// first moments. A piece gets narrower as it goes, never paler, so it reads on Act II's pink sky.
    /// <para>This file has what all of it is made of. The blows are in Vfx.HollowWardBlows.cs, the door in Vfx.HollowWardDoor.cs, and who plays what in
    /// Vfx.HollowWardCues.cs.</para>
    /// </summary>
    public partial class Vfx
    {
        /// <summary>The Hollows' violet (<see cref="HollowPalette"/>), a little deeper than their accent, which is as light as an Act II sky.</summary>
        public static readonly Color WardBody = KMath.Hex("#8666F7"), WardEdge = KMath.Hex("#150E28");
        static Color WardDeep => HollowPalette.VioletDeep;
        static Color WardLit => HollowPalette.Glow;
        static Color WardHot => HollowPalette.Eye;

        /// <summary>
        /// What one Ward may have on the screen: three pieces, each an ink and a light effect (so six effects), and twelve particles. Four of them may fight at once.
        /// The oldest piece goes when a fourth comes.
        /// </summary>
        public const int WardPieces = 3, WardParticles = 12;

        // ------------------------------------------------------------------------------------------- shapes

        /// <summary>A board: a bar with square ends. <see cref="hot"/> is how bright the white line along its middle is, and <see cref="core"/> its share of the width.</summary>
        struct WardSlat { public Vector2 a, b; public float half, hot, core; public Color body; }

        /// <summary>A piece of a notched ring, <see cref="u"/> and <see cref="v"/> being the ring's two half-axes at radius 1.</summary>
        struct WardArc { public Vector2 c, u, v; public float r, from, to, half, hot; public Color body; }

        /// <summary>A pane of the door, seen at an angle, through which the fight stays visible.</summary>
        struct WardPane { public Vector2 a, b, c, d; public Color body; }

        static void WardQuad(Ribbon rib, Vector2 a, Vector2 b, float half, Color c, float grow = 0f)
        {
            Vector2 d = b - a;
            float len = d.magnitude;
            if (len < 0.004f || half <= 0.0008f) return;
            d /= len;
            Vector2 n = new Vector2(-d.y, d.x) * (half + grow);
            a -= d * grow;
            b += d * grow;
            rib.Break();
            rib.Add(a + n, a - n, c, c);
            rib.Add(b + n, b - n, c, c);
            rib.Break();
        }

        static void WardBend(Ribbon rib, in WardArc s, float r, float half, Color c, float grow = 0f)
        {
            if (half <= 0.0008f) return;
            const int seg = 8;
            float more = grow / Mathf.Max(0.05f, r) * Mathf.Rad2Deg, from = s.from - more, to = s.to + more, outer = r + half + grow, inner = Mathf.Max(0f, r - half - grow);
            rib.Break();
            for (int i = 0; i <= seg; i++)
            {
                Vector2 d = KMath.Dir(Mathf.Lerp(from, to, i / (float)seg));
                Vector2 at = s.u * d.x + s.v * d.y;
                rib.Add(s.c + at * outer, s.c + at * inner, c, c);
            }
            rib.Break();
        }

        // ------------------------------------------------------------------------------------------- one piece

        /// <summary>
        /// One piece of the Ward's: worked out once a frame by <see cref="step"/>, then painted by two effects, its ink (alpha) and its light (additive).
        /// It ends when its step says so, for a piece that rides a move the moment the move is cut short.
        /// </summary>
        sealed class WardPiece
        {
            public string name;
            public DynFx ink, light;
            public float life;
            public System.Func<WardPiece, float, bool> step;
            /// <summary>Told to go by a later cue (<see cref="WardFold"/>).</summary>
            public bool folding;
            public readonly List<WardPane> panes = new(12);
            public readonly List<WardArc> arcs = new(12);
            public readonly List<WardSlat> slats = new(16);
            public WardPath path, other;
            public float pathSize = 1f, floor;

            bool _on = true;
            float _at = -1f;
            int _frame = -1;

            public bool Live => _on && ink != null && ink.t < ink.life;

            public void Stop()
            {
                _on = false;
                End(ink);
                End(light);
            }

            static void End(DynFx fx) { if (fx != null) fx.life = Mathf.Min(fx.life, fx.t); }

            public bool Go(float u)
            {
                float now = u * life;
                if (!_on || (_frame == Time.frameCount && Mathf.Approximately(_at, now))) return _on;
                (_frame, _at) = (Time.frameCount, now);
                panes.Clear();
                arcs.Clear();
                slats.Clear();
                if (!step(this, now)) Stop();
                return _on;
            }

            /// <summary>A board from <paramref name="a"/> to <paramref name="b"/>. None reaches through the deck, and one worn down to a hair is gone.</summary>
            public void Slat(Vector2 a, Vector2 b, float half, float hot = 0f, float core = 0.34f, Color? body = null)
            {
                if (half < 0.005f) return;
                a.y = Mathf.Max(floor, a.y);
                b.y = Mathf.Max(floor, b.y);
                slats.Add(new WardSlat { a = a, b = b, half = half, hot = hot, core = core, body = body ?? WardBody });
            }

            /// <summary>
            /// A notched ring round <paramref name="c"/>, seen at an angle: <paramref name="depth"/> of its size along <paramref name="axis"/>, which it faces. Five pieces of unlike
            /// length, so it is seen to turn and never looks like a plain circle.
            /// </summary>
            public void Ring(Vector2 c, Vector2 axis, float r, float half, float turn, float depth, float hot, Color? body = null)
            {
                if (half <= 0.004f || r <= 0.01f) return;
                Vector2 v = new(-axis.y, axis.x);
                foreach (var (from, length) in Notches)
                    arcs.Add(new WardArc { c = c, u = axis * depth, v = v, r = r, from = from + turn, to = from + length + turn, half = half, hot = hot, body = body ?? WardBody });
            }

            static readonly (float from, float length)[] Notches = { (4f, 58f), (74f, 38f), (126f, 66f), (204f, 44f), (262f, 82f) };

            public void PaintInk(Ribbon rib)
            {
                const float Edge = 0.016f;
                path?.Ink(rib, _at, pathSize, floor);
                other?.Ink(rib, _at, pathSize, floor);
                foreach (var p in panes)
                {
                    rib.Break();
                    rib.Add(p.a, p.b, p.body, p.body);
                    rib.Add(p.d, p.c, p.body, p.body);
                    rib.Break();
                }
                foreach (var a in arcs) WardBend(rib, a, a.r, a.half, WardEdge, Mathf.Min(Edge, a.half));
                foreach (var a in arcs) WardBend(rib, a, a.r, a.half, a.body);
                foreach (var s in slats) WardQuad(rib, s.a, s.b, s.half, WardEdge, Mathf.Min(Edge, s.half * 1.2f));
                foreach (var s in slats) WardQuad(rib, s.a, s.b, s.half, s.body);
            }

            public void PaintLight(Ribbon rib)
            {
                path?.Light(rib, _at, pathSize, floor);
                other?.Light(rib, _at, pathSize, floor);
                foreach (var a in arcs)
                    if (a.hot > 0.02f) WardBend(rib, a, a.r + a.half * 0.45f, a.half * 0.3f, WardHot.WithA(Mathf.Clamp01(a.hot)));
                foreach (var s in slats)
                    if (s.hot > 0.02f) WardQuad(rib, s.a, s.b, s.half * s.core, WardHot.WithA(Mathf.Clamp01(s.hot)));
            }
        }

        /// <summary>Starts a piece of <paramref name="f"/>'s. <paramref name="real"/> runs it on real time, so it opens through a hit-stop: contacts. Everything else holds with the fighters.</summary>
        WardPiece Ward(Fighter f, string name, int order, float life, bool real, System.Func<WardPiece, float, bool> step)
        {
            var held = HeldBy(f);
            held.pieces.RemoveAll(static p => !p.Live);
            while (held.pieces.Count >= WardPieces)
            {
                held.pieces[0].Stop();
                held.pieces.RemoveAt(0);
            }
            var piece = new WardPiece { name = name, life = life, step = step, floor = (f != null ? f.Pos.y : 0f) + 0.02f };
            piece.ink = Dyn(name, MeshKit.Alpha, order, life, real, (rib, u) => { if (piece.Go(u)) piece.PaintInk(rib); });
            piece.light = Dyn(name + "Light", AddHDR(2f), order + 1, life, real, (rib, u) => { if (piece.Go(u)) piece.PaintLight(rib); });
            held.pieces.Add(piece);
            return piece;
        }

        /// <summary>Tells the piece called <paramref name="name"/> that <paramref name="f"/> still has up to go.</summary>
        void WardFold(Fighter f, string name)
        {
            foreach (var p in HeldBy(f).pieces) if (p.name == name && p.Live) p.folding = true;
        }

        /// <summary>Takes the piece called <paramref name="name"/> off the screen: another has its place.</summary>
        void WardDrop(Fighter f, string name)
        {
            foreach (var p in HeldBy(f).pieces) if (p.name == name) p.Stop();
        }

        // ------------------------------------------------------------------------------------------- what a Ward has on the screen

        sealed class WardHeld
        {
            public readonly List<WardPiece> pieces = new(WardPieces + 1);
            public readonly List<float> particles = new(WardParticles);      // the real second each is gone
        }

        readonly Dictionary<Fighter, WardHeld> _wards = new();

        WardHeld HeldBy(Fighter f)
        {
            if (_wards.TryGetValue(f, out var held)) return held;
            List<Fighter> gone = null;
            foreach (var key in _wards.Keys) if (key == null) (gone ??= new()).Add(key);
            if (gone != null) foreach (var key in gone) _wards.Remove(key);
            return _wards[f] = new WardHeld();
        }

        /// <summary>Room for <paramref name="n"/> more particles of <paramref name="f"/>'s that live <paramref name="life"/> seconds, or for as many as the budget has left.</summary>
        int WardRoom(Fighter f, int n, float life)
        {
            var alive = HeldBy(f).particles;
            float now = Time.unscaledTime;
            alive.RemoveAll(t => t <= now);
            n = Mathf.Clamp(WardParticles - alive.Count, 0, n);
            for (int i = 0; i < n; i++) alive.Add(now + life);
            return n;
        }

        void WardSparks(Fighter f, Vector2 p, Vector2 dir, float spread, int n, float speed)
        {
            const float Life = 0.26f;
            float along = KMath.Ang(dir);
            n = WardRoom(f, n, Life);
            for (int i = 0; i < n; i++)
                Emit(_sparks, p, KMath.Dir(along + Random.Range(-spread, spread)) * (speed * Random.Range(0.55f, 1.15f)), Random.Range(0.022f, 0.034f), Random.Range(0.15f, Life), i % 3 == 0 ? WardHot : WardBody);
        }

        /// <summary>Splinters of board, thrown up and falling.</summary>
        void WardSplinters(Fighter f, Vector2 p, float face, int n, float size)
        {
            const float Life = 0.5f;
            n = WardRoom(f, n, Life);
            for (int i = 0; i < n; i++)
                Chip(p, new Vector2(face * Random.Range(0.4f, 2.4f), Random.Range(1.6f, 3.4f)) * Mathf.Sqrt(size), i % 2 == 0 ? WardDeep : WardEdge, Random.Range(0.035f, 0.06f) * size, Random.Range(0.36f, Life));
        }

        // ------------------------------------------------------------------------------------------- the staff as it is drawn

        // Measured from the grip, in lengths of the drawn hit line: hollow_ward.py has the hilt at 8, the point at 75.34 and the butt at -34.47 mm.
        const float WardButtDrawn = (-34.47f - 8f) / (75.34f - 8f), WardButtOnRig = (-0.70f - 0.08f) / SpearMoves.BladeLength;

        /// <summary>The staff where the player sees it: on the drawing, and on the skeleton for a Ward without a sprite set.</summary>
        static void WardStaff(Fighter f, out Vector2 grip, out Vector2 point, out Vector2 butt)
        {
            if (f.Sprites is { } s) (grip, point, butt) = (s.Weapon(0f), s.Weapon(1f), s.Weapon(WardButtDrawn));
            else
            {
                Vector2 a = f.BladeBaseLocal, b = BladeOnlyTip(f);
                (grip, point, butt) = (f.rig.World(B.Sword, a), f.rig.World(B.Sword, b), f.rig.World(B.Sword, Vector2.LerpUnclamped(a, b, WardButtOnRig)));
            }
        }

        /// <summary>
        /// The drawing on show is the one of the move's own frame. A cue plays before that frame is drawn, so a piece that keeps its first place waits for this, or it
        /// would lie where the staff was one picture earlier: half a metre back, or still over its head.
        /// </summary>
        static bool WardDrawn(Fighter f)
        {
            if (f.Sprites is not { } s || !f.IsAttacking) return true;
            var (clip, exposure) = s.Shows(f.move);
            return clip == s.Clip && Mathf.Abs(exposure - s.Exposure) < 0.01f;
        }

        /// <summary>The middle between its two hands, which is where it shoves from.</summary>
        static Vector2 WardHands(Fighter f)
        {
            if (f.Sprites is { } s && s.Point(CombatLab.SpritePoint.HandR, out var right, out _) && s.Point(CombatLab.SpritePoint.HandL, out var left, out _)) return (right + left) * 0.5f;
            if (f.Sprites != null) return f.Sprites.Weapon(-0.15f);
            return ((Vector2)f.rig.World(B.HandF, Vector2.zero) + (Vector2)f.rig.World(B.HandN, Vector2.zero)) * 0.5f;
        }

        /// <summary>It still plays <paramref name="m"/>, and the same time round.</summary>
        static bool WardIn(Fighter f, MoveDef m, int entry) => f != null && f.rig != null && f.state == FState.Attack && f.move == m && f.StateEntries == entry;

        static Vector2 WardWay(Vector2 from, Vector2 to, float face)
        {
            Vector2 d = to - from;
            return d.sqrMagnitude > 1e-6f ? d.normalized : new Vector2(face, 0f);
        }
    }

    /// <summary>
    /// The way one end of the staff went, and the wards it leaves in the air: three bars on their own circles round the grip, cut square into lengths that get
    /// narrower towards the tail. A length goes as a whole, when the staff has been past it for its time. Between two drawings the staff swings round
    /// the grip, so a turn of 160 degrees from one picture to the next is still a circle.
    /// <para>A <b>level</b> swing comes round between the Ward and the camera instead of over its head. In the picture its end only runs from one side to the other, so that circle is
    /// drawn lying flat and seen a little from above: one shallow bow from where the staff's end was to where it is now, whatever the pictures between show.</para>
    /// <para>The Ward steps and slides while it strikes, so the drawings of one swing do not share a grip. The way is rounded over its whole length and has no corners.</para>
    /// </summary>
    internal sealed class WardPath
    {
        struct Mark { public Vector2 grip, arm; public float angle, time, run; }

        // radius (of a swing round the grip, and of a level one), half width, share of the life, metres shown, where its first notch is
        static readonly (float at, float level, float half, float life, float length, float shift)[] Bars =
            { (1f, 1f, 0.058f, 1f, 2.9f, 0f), (0.84f, 0.8f, 0.027f, 0.8f, 1.7f, 0.18f), (0.71f, 0.62f, 0.016f, 0.62f, 1f, 0.36f) };
        const float Length = 0.56f, Notch = 0.04f, Edge = 0.016f, Tilt = 0.34f, Longest = 3.4f;

        // The way in even steps, rounded. Worked out and used within one call, on the main thread.
        struct Node { public Vector2 grip; public float angle, reach, x, time; }
        const int N = 44, Rounds = 14;
        static Node[] _way = new Node[N], _spare = new Node[N];
        static float _start, _pace;

        /// <summary>Seconds a length of the outer bar stands after the staff has passed.</summary>
        internal const float Life = 0.15f;

        readonly List<Mark> _marks = new(32);
        readonly bool _level;

        internal WardPath(bool level = false) => _level = level;

        /// <summary>Nothing of it is left to see.</summary>
        internal bool Gone(float now) => _marks.Count == 0 || now - _marks[^1].time > Life;

        /// <summary>
        /// The next place of the staff. A staff that turns back begins a new swing, unless this one has <paramref name="struck"/>: then it is only drawn back, and false says so.
        /// </summary>
        internal bool Add(Vector2 grip, Vector2 end, float time, bool struck)
        {
            var mark = new Mark { grip = grip, arm = end - grip, angle = KMath.Ang(end - grip), time = time };
            if (_marks.Count > 0)
            {
                var last = _marks[^1];
                float turn = Mathf.DeltaAngle(last.angle, mark.angle);
                Vector2 step = end - End(last);
                float far = _level ? Mathf.Abs(step.x) : Mathf.Max(step.magnitude, Mathf.Abs(turn) * Mathf.Deg2Rad * mark.arm.magnitude);
                if (far < 0.03f) return true;
                if (_marks.Count > 1 && TurnsBack(_marks[^2], last, mark, turn))
                {
                    if (struck) return false;
                    _marks.RemoveRange(0, _marks.Count - 1);
                    last.run = 0f;
                    _marks[0] = last;
                }
                mark.angle = last.angle + turn;
                mark.run = last.run + far;
            }
            if (_marks.Count == 64) _marks.RemoveAt(0);
            _marks.Add(mark);
            return true;
        }

        static Vector2 End(in Mark m) => m.grip + m.arm;

        bool TurnsBack(in Mark a, in Mark b, in Mark c, float turn)
        {
            float before = _level ? End(b).x - End(a).x : b.angle - a.angle, now = _level ? End(c).x - End(b).x : turn, least = _level ? 0.15f : 5f;
            return Mathf.Abs(before) > least && Mathf.Abs(now) > least && before * now < 0f;
        }

        // The place after so many metres: the grip, the way out to the staff's end, how far that is, and how thick a bar looks there.
        (Vector2 grip, Vector2 way, float reach, float time, float thick) At(float run)
        {
            float place = Mathf.Clamp((run - _start) / _pace, 0f, N - 1.001f);
            int i = (int)place;
            var a = _way[i];
            var b = _way[i + 1];
            float t = place - i;
            Vector2 grip = Vector2.Lerp(a.grip, b.grip, t);
            float time = Mathf.Lerp(a.time, b.time, t);
            if (!_level) return (grip, KMath.Dir(Mathf.Lerp(a.angle, b.angle, t)), Mathf.Lerp(a.reach, b.reach, t), time, 1f);
            Vector2 from = End(_marks[0]), to = End(_marks[^1]);
            float x = Mathf.Lerp(a.x, b.x, t), half = Mathf.Max(0.01f, Mathf.Abs(to.x - from.x) * 0.5f), off = (x - (from.x + to.x) * 0.5f) / half, near = Mathf.Max(0f, 1f - off * off);
            Vector2 arm = new Vector2(x, Mathf.Lerp(from.y, to.y, Mathf.InverseLerp(from.x, to.x, x)) - Tilt * half * near) - grip;
            float reach = arm.magnitude;
            return (grip, reach > 0.01f ? arm / reach : Vector2.down, reach, time, 1f - 0.4f * near);
        }

        // Lays the marks out in even steps and rounds them between the two ends.
        void Lay()
        {
            float total = _marks[^1].run;
            _start = Mathf.Max(_marks[0].run, total - Longest);
            _pace = Mathf.Max(1e-4f, (total - _start) / (N - 1));
            int j = 0;
            for (int i = 0; i < N; i++)
            {
                float run = _start + _pace * i;
                while (j < _marks.Count - 2 && _marks[j + 1].run < run) j++;
                var a = _marks[j];
                var b = _marks[j + 1];
                float t = Mathf.InverseLerp(a.run, b.run, run);
                _way[i] = new Node
                {
                    grip = Vector2.Lerp(a.grip, b.grip, t), angle = Mathf.Lerp(a.angle, b.angle, t), reach = Mathf.Lerp(a.arm.magnitude, b.arm.magnitude, t),
                    x = Mathf.Lerp(End(a).x, End(b).x, t), time = Mathf.Lerp(a.time, b.time, t),
                };
            }
            for (int round = 0; round < Rounds; round++)
            {
                (_spare[0], _spare[N - 1]) = (_way[0], _way[N - 1]);
                for (int i = 1; i < N - 1; i++)
                {
                    var a = _way[i - 1];
                    var b = _way[i];
                    var c = _way[i + 1];
                    _spare[i] = new Node
                    {
                        grip = 0.25f * a.grip + 0.5f * b.grip + 0.25f * c.grip, angle = 0.25f * a.angle + 0.5f * b.angle + 0.25f * c.angle,
                        reach = 0.25f * a.reach + 0.5f * b.reach + 0.25f * c.reach, x = 0.25f * a.x + 0.5f * b.x + 0.25f * c.x, time = b.time,
                    };
                }
                (_way, _spare) = (_spare, _way);
            }
        }

        void Band(Ribbon rib, float from, float to, float at, float off, float half, float edge, float floor, Color c)
        {
            int seg = Mathf.Clamp(Mathf.CeilToInt((to - from) / 0.09f), 1, 8);
            rib.Break();
            for (int i = 0; i <= seg; i++)
            {
                var (grip, d, reach, _, thick) = At(Mathf.Lerp(from, to, i / (float)seg));
                Vector2 mid = grip + d * (reach * at + off * thick), o = mid + d * (half * thick + edge), n = mid - d * (half * thick + edge);
                o.y = Mathf.Max(floor, o.y);
                n.y = Mathf.Max(floor, n.y);
                rib.Add(o, n, c, c);
            }
            rib.Break();
        }

        // layer 0 the dark edge, 1 the body, 2 the light on the outer bar
        void Paint(Ribbon rib, int layer, float now, float size, float floor)
        {
            float total = _marks[^1].run, first = _start;
            for (int b = 0; b < (layer == 2 ? 1 : Bars.Length); b++)
            {
                var bar = Bars[b];
                float at = _level ? bar.level : bar.at;
                int newest = Mathf.FloorToInt((total - bar.shift) / Length);
                float shown = Mathf.Max(first, total - bar.length * size);
                for (int k = newest; k > newest - 12; k--)
                {
                    float from = Mathf.Max(shown, k * Length + bar.shift + Notch), to = Mathf.Min(total, (k + 1) * Length + bar.shift);
                    if (to <= shown) break;
                    if (to - from < 0.02f) continue;
                    float age = (now - At(to).time) / (Life * bar.life);
                    if (age >= 1f) break;
                    age = Mathf.Max(0f, age);
                    float half = bar.half * size * (1f - age * age) * Mathf.Max(0.34f, 1f - 0.24f * (newest - k));
                    if (layer == 0)
                    {
                        float edge = Mathf.Min(Edge, half * 0.7f);
                        Band(rib, Mathf.Max(first, from - edge), Mathf.Min(total, to + edge), at, 0f, half, edge, floor, Vfx.WardEdge);
                    }
                    else if (layer == 1) Band(rib, from, to, at, 0f, half, 0f, floor, b < 2 ? Vfx.WardBody : HollowPalette.VioletDeep);
                    else if (age < 0.75f) Band(rib, from, to, at, half * 0.5f, half * 0.24f, 0f, floor, HollowPalette.Eye.WithA(0.85f * (1f - age / 0.75f)));
                }
            }
        }

        internal void Ink(Ribbon rib, float now, float size, float floor)
        {
            if (_marks.Count < 2) return;
            Lay();
            Paint(rib, 0, now, size, floor);
            Paint(rib, 1, now, size, floor);
        }

        internal void Light(Ribbon rib, float now, float size, float floor)
        {
            if (_marks.Count < 2) return;
            Lay();
            Paint(rib, 2, now, size, floor);
        }
    }
}
