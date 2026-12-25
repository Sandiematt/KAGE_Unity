using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The way one of the Echo Crescents was drawn through the air, and the cut painted on it: pearl along the edge, lavender inside, an outline of near-black plum,
    /// a tail that comes apart into threads. The same path painted again later as two thin lines is its echo. Between two drawings the blade turns round the grip,
    /// and every place on the path ages from the moment the blade passed. Nothing is allocated once it is made.
    /// </summary>
    internal sealed class UtsushiSwing
    {
        struct Pass { public Vector2 grip, tip; public float time; }

        const int Most = 32, Fine = 6, N = 36;
        const float Slow = 3.5f, Fast = 10f;             // m/s of the point: a blade that drifts leaves nothing, one that cuts the whole width

        readonly Pass[] _s = new Pass[Most];
        int _n;
        float _end = -1f, _run;

        // worked out and used within one call
        readonly Vector2[] _tip = new Vector2[(Most - 1) * Fine + 1], _grip = new Vector2[(Most - 1) * Fine + 1];
        readonly float[] _time = new float[(Most - 1) * Fine + 1], _speed = new float[(Most - 1) * Fine + 1], _along = new float[(Most - 1) * Fine + 1];
        readonly Vector2[] _p = new Vector2[N], _in = new Vector2[N];
        readonly float[] _born = new float[N], _fast = new float[N], _w = new float[N], _side = new float[N];

        internal int Count => _n;
        internal bool Open => _n > 0 && _end < 0f;
        internal float Travel => _run;
        internal Vector2 Tip => _s[_n - 1].tip;
        internal float LastTime => _s[_n - 1].time;

        internal void Clear() { _n = 0; _end = -1f; _run = 0f; }
        internal void End(float now) { if (Open) _end = now; }

        /// <summary>The next place of the blade. False, and nothing kept, when it has turned back: that is the next cut.</summary>
        internal bool Add(Vector2 grip, Vector2 tip, float time)
        {
            if (_n > 0)
            {
                Vector2 step = tip - _s[_n - 1].tip;
                float far = step.magnitude;
                if (far < 0.025f) return true;
                if (_n > 1 && TurnsBack(_s[_n - 2], _s[_n - 1], grip, tip)) return false;
                _run += far;
            }
            if (_n == Most)
            {
                _n--;
                for (int i = 0; i < _n; i++) _s[i] = _s[i + 1];
            }
            _s[_n] = new Pass { grip = grip, tip = tip, time = time };
            _n++;
            return true;
        }

        static bool TurnsBack(Pass a, Pass b, Vector2 grip, Vector2 tip)
        {
            float before = Vector2.SignedAngle(a.tip - a.grip, b.tip - b.grip), now = Vector2.SignedAngle(b.tip - b.grip, tip - grip);
            if (Mathf.Abs(before) > 7f && Mathf.Abs(now) > 7f) return before * now < 0f;
            Vector2 u = b.tip - a.tip, v = tip - b.tip;
            return Vector2.Dot(u, v) < 0.35f * u.magnitude * v.magnitude;
        }

        /// <summary>Works out the path up to the moment <paramref name="now"/>, at most <paramref name="length"/> metres of it. False when it is too short to be a cut.</summary>
        bool Shape(float now, float length, float floor)
        {
            if (_n < 2) return false;
            int n = 0;
            for (int k = 0; k + 1 < _n; k++)
            {
                Pass a = _s[k], b = _s[k + 1];
                Vector2 ra = a.tip - a.grip, rb = b.tip - b.grip;
                float la = ra.magnitude, lb = rb.magnitude, dt = Mathf.Max(1f / 120f, b.time - a.time);
                float ang = KMath.Ang(ra), turn = Vector2.SignedAngle(ra, rb);
                bool swing = Mathf.Min(la, lb) > 0.25f && Mathf.Abs(turn) > 8f;
                float speed = Mathf.Max((b.tip - a.tip).magnitude, swing ? Mathf.Abs(turn) * Mathf.Deg2Rad * lb : 0f) / dt;
                for (int i = 0; i < Fine; i++)
                {
                    float t = i / (float)Fine, at = Mathf.Lerp(a.time, b.time, t);
                    if (at > now) break;
                    _grip[n] = Vector2.Lerp(a.grip, b.grip, t);
                    _tip[n] = swing ? _grip[n] + KMath.Dir(ang + turn * t) * Mathf.Lerp(la, lb, t) : Vector2.Lerp(a.tip, b.tip, t);
                    _time[n] = at;
                    _speed[n] = speed;
                    n++;
                }
            }
            if (_s[_n - 1].time <= now && n > 0)
            {
                _grip[n] = _s[_n - 1].grip;
                _tip[n] = _s[_n - 1].tip;
                _time[n] = _s[_n - 1].time;
                _speed[n] = _speed[n - 1];
                n++;
            }
            if (n < 3) return false;
            _along[0] = 0f;
            for (int i = 1; i < n; i++) _along[i] = _along[i - 1] + (_tip[i] - _tip[i - 1]).magnitude;
            float total = _along[n - 1];
            if (total < 0.22f) return false;
            float start = Mathf.Max(0f, total - length);
            int j = 0;
            for (int i = 0; i < N; i++)
            {
                float at = Mathf.Lerp(start, total, i / (N - 1f));
                while (j < n - 2 && _along[j + 1] < at) j++;
                float t = Mathf.InverseLerp(_along[j], _along[j + 1], at);
                _p[i] = Vector2.Lerp(_tip[j], _tip[j + 1], t);
                _in[i] = Vector2.Lerp(_grip[j], _grip[j + 1], t);
                _born[i] = Mathf.Lerp(_time[j], _time[j + 1], t);
                _fast[i] = Mathf.Lerp(_speed[j], _speed[j + 1], t);
            }
            // rounded, so the 45 drawings a second leave no corners
            for (int pass = 0; pass < 22; pass++)
            {
                Vector2 last = _p[0];
                for (int i = 1; i < N - 1; i++)
                {
                    Vector2 here = _p[i];
                    _p[i] = last * 0.25f + here * 0.5f + _p[i + 1] * 0.25f;
                    last = here;
                }
            }
            for (int i = 0; i < N; i++) if (_p[i].y < floor) _p[i].y = floor;
            // One stroke swells once: a drawing on which the blade hardly moved must not pinch it in the middle.
            for (int i = 1; i < N; i++) _fast[i] = Mathf.Max(_fast[i], _fast[i - 1]);
            Soften(_fast);
            return true;
        }

        static void Soften(float[] row)
        {
            for (int pass = 0; pass < 10; pass++)
            {
                float last = row[0];
                for (int i = 1; i < N - 1; i++)
                {
                    float here = row[i];
                    row[i] = last * 0.25f + here * 0.5f + row[i + 1] * 0.25f;
                    last = here;
                }
            }
        }

        static float Smooth(float from, float to, float x)
        {
            x = Mathf.InverseLerp(from, to, x);
            return x * x * (3f - 2f * x);
        }

        /// <summary>Works out which way each place opens (<see cref="_in"/>) and how wide it is now. The first place still alive, or −1.</summary>
        int Widths(float now, float width, float life, float grown)
        {
            float whole = Smooth(grown, grown * 2f, _run);
            if (whole <= 0f) return -1;
            int first = -1;
            float closed = Open ? 0f : Mathf.Clamp01((now - _end) / 0.05f), towards = 0f;
            // across the path, on one side all along: the side the hand is on for most of it
            for (int i = 0; i < N; i++)
            {
                Vector2 way = _p[Mathf.Min(N - 1, i + 1)] - _p[Mathf.Max(0, i - 1)], to = _in[i] - _p[i];
                way = way.sqrMagnitude > 1e-10f ? way.normalized : Vector2.right;
                _in[i] = new Vector2(-way.y, way.x);
                _side[i] = Vector2.Dot(_in[i], to) / Mathf.Max(0.01f, to.magnitude);
                towards += _side[i];
            }
            float sign = towards < 0f ? -1f : 1f;
            Soften(_side);
            for (int i = 0; i < N; i++)
            {
                float u = i / (N - 1f), age = Mathf.Max(0f, (now - _born[i]) / (life * (0.62f + 0.38f * u)));
                Vector2 n = _in[i] * sign;
                _in[i] = n;
                _born[i] = age;
                if (age >= 1f) { first = -1; continue; }
                if (first < 0) first = i;
                // a thrust runs along its own blade: it is slim, and lies on its path instead of to one side of it
                float side = Smooth(0.15f, 0.65f, _side[i] * sign);
                float tail = Smooth(0f, 0.55f, u - first / (N - 1f) + 0.02f), point = 1f - Smooth(0.78f, 1f, u) * Mathf.Lerp(0.75f, 1f, closed);
                _w[i] = whole * width * Mathf.Lerp(0.42f, 1f, side) * tail * point * Smooth(Slow, Fast, _fast[i]) * (1f - age * age);
                _p[i] -= n * (0.5f * _w[i] * (1f - side));
            }
            return first < 0 || N - first < 4 ? -1 : first;
        }

        /// <summary>
        /// Paints the cut as it is at <paramref name="now"/>: outline, body, shade and threads into <paramref name="ink"/>, the pearl edge into <paramref name="hot"/>. It grows in with its length, from
        /// nothing at <paramref name="grown"/> metres to its whole width at twice that.
        /// </summary>
        internal void Draw(Ribbon ink, Ribbon hot, float now, float width, float life, float length, float floor, float grown, float flare)
        {
            if (_n == 0 || now - LastTime > life || !Shape(now, length, floor)) return;
            int first = Widths(now, width, life, grown);
            if (first < 0) return;
            for (int layer = 0; layer < 3; layer++)
            {
                Color c = layer == 0 ? Vfx.UtsushiVoid : layer == 1 ? Vfx.UtsushiEchoDeep : Vfx.UtsushiVelvet;
                ink.Break();
                for (int i = first; i < N; i++)
                {
                    float w = _w[i], o = layer == 0 ? Mathf.Min(0.018f, w * 0.6f) : 0f;
                    ink.Add(_p[i] + _in[i] * (layer == 2 ? 0.64f * w : -o), _p[i] + _in[i] * (w + o * 1.4f), c, c);
                }
                ink.Break();
            }
            // the tail comes apart: two threads run on behind it, still on its line
            for (int k = 0; k < 2; k++)
            {
                int from = Mathf.Max(0, first - 7 - 4 * k), to = Mathf.Min(N - 1, first + 9);
                ink.Break();
                for (int i = from; i <= to; i++)
                {
                    float t = (i - from) / (float)Mathf.Max(1, to - from), at = (0.25f + 0.5f * k) * width * (0.25f + 0.55f * t) + 0.02f * k * (1f - t);
                    float half = 0.0055f * Mathf.Sin(t * Mathf.PI) * Smooth(Slow, Fast, _fast[i]) * Mathf.Clamp01(1.6f - _born[i]);
                    ink.Add(_p[i] + _in[i] * (at - half), _p[i] + _in[i] * (at + half), Vfx.UtsushiEchoDeep, Vfx.UtsushiEchoDeep);
                }
                ink.Break();
            }
            hot.Break();
            for (int i = first; i < N; i++)
            {
                float u = i / (N - 1f), w = _w[i] * Mathf.Min(0.9f, (0.3f + 0.4f * flare) * (0.4f + 0.6f * u)) * (1f - 0.8f * _born[i]);
                hot.Add(_p[i] - _in[i] * (0.004f * u), _p[i] + _in[i] * w, Vfx.UtsushiPearl, Vfx.UtsushiPearl);
            }
            hot.Break();
        }

        /// <summary>The echo: the cut as it was <paramref name="delay"/> seconds ago, moved by <paramref name="shift"/>, its two edges only.</summary>
        internal void DrawEcho(Ribbon ink, float now, float delay, Vector2 shift, float width, float life, float length, float floor, float grown, float a)
        {
            now -= delay;
            if (_n == 0 || now - LastTime > life || !Shape(now, length, floor)) return;
            int first = Widths(now, width, life, grown);
            if (first < 0) return;
            for (int side = 0; side < 2; side++)
            {
                ink.Break();
                for (int i = first; i < N; i++)
                {
                    float half = Mathf.Min(0.0105f, _w[i] * 0.5f);
                    Vector2 p = _p[i] + shift + _in[i] * (side * _w[i]);
                    ink.Add(p - _in[i] * half, p + _in[i] * half, Vfx.UtsushiEchoDeep.WithA(a), Vfx.UtsushiEchoDeep.WithA(a));
                }
                ink.Break();
            }
        }
    }

    /// <summary>
    /// The cut of one of Utsushi's drawn crescents (<see cref="UtsushiSwing"/>), and the same cut again <see cref="Vfx.UtsushiEchoDelay"/> later as an outline, set back
    /// <see cref="Vfx.UtsushiEchoSetBack"/> m from the way it faces: the borrowed motion repeating. On a sprite set it goes through every drawing of the swing, the ones that lead
    /// into the window too. On the rig it follows the blade the game feeds it. Fight time: both stand still in a hit-stop.
    /// </summary>
    public sealed class UtsushiEchoTrail : WeaponTrail
    {
        /// <summary>How long a place on the cut lasts after the blade has passed.</summary>
        public const float Main = 0.17f;
        const float Width = 0.17f, Length = 2.6f, Grown = 0.35f, Turned = 0.7f;
        const int Lead = 5;                          // drawings of the swing before the window that belong to the cut
        const float LeadStep = 1f / 80f;

        readonly GameObject _go;
        readonly Ribbon _ink, _hot;
        readonly Fighter _f;
        readonly bool _left;
        readonly UtsushiSwing[] _cuts = { new(), new(), new() };
        readonly float[] _grown = { Grown, Grown, Grown };
        int _live;
        bool _was;
        float _last = -1f, _flareUntil, _facing;
        CombatLab.SpriteClip _clip;
        int _slot, _entry;
        Vector2 _stands;

        /// <param name="left">It follows the crescent in the left hand, the game's near blade.</param>
        public UtsushiEchoTrail(Transform parent, int order, Fighter f, bool left = false)
        {
            _f = f;
            _left = left;
            _go = new GameObject("UtsushiEchoTrail");
            _go.transform.SetParent(parent, false);
            _ink = new Ribbon("UtsushiEchoTrail_0", _go.transform, MeshKit.Alpha, order);
            _hot = new Ribbon("UtsushiEchoTrail_1", _go.transform, Vfx.I != null ? Vfx.I.AddHDR(1.7f) : MeshKit.Additive, order + 1);
            if (Application.isPlaying) _go.AddComponent<MeshOwner>().meshes.AddRange(new[] { _ink.mesh, _hot.mesh });
        }

        public override void Flare() => _flareUntil = Time.unscaledTime + 0.065f;

        UtsushiSwing Cut => _cuts[_live];

        void Next(float now, float grown = Grown)
        {
            Cut.End(now);
            _live = (_live + 1) % _cuts.Length;
            Cut.Clear();
            _grown[_live] = grown;
        }

        public override void Tick(bool emit, Vector2 a, Vector2 b)
        {
            float now = SampledTrail.TestClock != null ? SampledTrail.TestClock() : Time.time;
            float dt = SampledTrail.TestClock != null ? (_last < 0f ? 1f / 60f : now - _last) : Time.deltaTime;
            _last = now;
            var s = _f != null ? _f.Sprites : null;
            if (s != null)
            {
                bool gone = !s.Body.enabled || !s.Body.gameObject.activeInHierarchy || s.Body.forceRenderingOff;
                // Once it has turned round or blinked, what is left of an old cut stands behind its back.
                if (gone || _facing * s.Facing < 0f || Vfx.UtsushiStruck(_f)) foreach (var cut in _cuts) cut.Clear();
                emit &= !gone;
                // A new clip, a turn or a blink has no swing joining the two drawings.
                if (_clip != s.Clip || _facing != s.Facing || _entry != _f.StateEntries || (s.Stands - _stands).sqrMagnitude > 1f) _was = false;
            }
            if (emit && dt > 0f)
            {
                bool start = !_was;
                if (start) Next(now);
                if (s != null) Follow(s, now, start);
                else Put(a, b, now);
            }
            else if (!emit) Cut.End(now);
            if (!emit || dt > 0f) _was = emit;
            if (s != null) (_clip, _facing, _entry, _stands, _slot) = (s.Clip, s.Facing, _f.StateEntries, s.Stands, s.Clip.Slot(s.Exposure));

            float face = _f != null ? _f.facing : 1f, floor = (_f != null && _f.rig != null ? _f.rig.groundY : 0f) + 0.03f;
            float flare = Mathf.Clamp01((_flareUntil - Time.unscaledTime) / 0.065f);
            _ink.Begin(); _hot.Begin();
            for (int i = 0; i < _cuts.Length; i++) _cuts[i].DrawEcho(_ink, now, Vfx.UtsushiEchoDelay, new Vector2(-face * Vfx.UtsushiEchoSetBack, -0.02f), Width, Main, 0.6f * Length, floor, _grown[i], 0.6f);
            for (int i = 0; i < _cuts.Length; i++) _cuts[i].Draw(_ink, _hot, now, Width, Main, Length, floor, _grown[i], flare);
            _ink.End(); _hot.End();
        }

        void Put(Vector2 grip, Vector2 tip, float time)
        {
            if (Cut.Add(grip, tip, time)) return;
            // It turned back: a cut of its own, from where the last one ended.
            Vector2 corner = Cut.Tip;
            // The end of the drawing back is no cut: it would stand in the air by itself. Nor is the way a blade goes on after its cut, unless it goes far.
            bool drawnBack = Cut.Travel < Turned;
            if (drawnBack) Cut.Clear();
            Next(time, drawnBack ? Grown : 0.9f);
            Cut.Add(grip, corner, time - 1f / 60f);
            Cut.Add(grip, tip, time);
        }

        /// <summary>Takes in every drawing since the last frame, and on the first one the swing that led to it.</summary>
        void Follow(SpriteBridge s, float now, bool start)
        {
            var clip = s.Clip;
            int slot = clip.Slot(s.Exposure);
            Vector2 stands = s.Stands;
            Vector2 World(float[] uv, Vector2 feet) => CombatLab.SpriteFighterView.Anchor(clip, uv, feet, s.Facing, s.Scale);
            Vector2 Grip(int at, Vector2 feet) { var i = clip.images[clip.drawings[at]]; return World(_left && UtsushiSeen.HasLeft(i) ? i.Off_Hilt : i.Blade_Hilt, feet); }
            Vector2 Point(int at, Vector2 feet) { var i = clip.images[clip.drawings[at]]; return World(_left && UtsushiSeen.HasLeft(i) ? i.Off_Tip : i.Blade_Tip, feet); }
            if (start)
            {
                int first = slot;
                Vector2 next = Point(slot, stands), after = Vector2.zero;
                while (first > 0 && slot - first < Lead)
                {
                    Vector2 tip = Point(first - 1, stands), step = next - tip;
                    // it stood still, or was still drawing back
                    if (step.sqrMagnitude < 0.09f * 0.09f || first < slot && Vector2.Dot(step, after) < 0.4f * step.magnitude * after.magnitude) break;
                    (after, next) = (step, tip);
                    first--;
                }
                for (int at = first; at <= slot; at++) Put(Grip(at, stands), Point(at, stands), now - (slot - at) * LeadStep);
                return;
            }
            float from = Cut.Count > 0 ? Mathf.Max(Cut.LastTime, now - 1f / 30f) : now;
            for (int at = _slot + 1; at <= slot; at++)
            {
                float t = (at - _slot) / (float)(slot - _slot);
                Vector2 feet = Vector2.Lerp(_stands, stands, t);
                Put(Grip(at, feet), Point(at, feet), Mathf.Lerp(from, now, t));
            }
            if (slot <= _slot) Put(Grip(slot, stands), Point(slot, stands), now);        // one drawing held while it runs on
        }

        public override void Dispose()
        {
            if (_go == null) return;
            if (Application.isPlaying) Object.Destroy(_go); else Object.DestroyImmediate(_go);
        }
    }
}
