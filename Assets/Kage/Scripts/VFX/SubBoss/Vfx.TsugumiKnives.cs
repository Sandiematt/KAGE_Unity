using Kage.CombatLab;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The cut one of Tsugumi's knives leaves, drawn along the way its point went: a razor of porcelain on the outer side, a thin pink body, and <b>saw teeth</b> on the
    /// inner side that lean back like the teeth on the back of her knives. Each place on it ages from the moment the point passed. First the razor goes, then the teeth
    /// break off and drop. A knee, an elbow or a heel leaves a short dull smear without teeth or light. Nothing is allocated once it is made.
    /// </summary>
    internal sealed class KnifeCut
    {
        /// <summary>How a cut is drawn: metres and seconds.</summary>
        internal struct Style
        {
            public float body, tooth, pitch, razor, life, length;
            public Color fill, lit;
        }

        struct Sample { public Vector2 grip, tip; public float time; }

        const int MaxSamples = 32, Fine = 8, N = 40;

        readonly Sample[] _s = new Sample[MaxSamples];
        int _n;
        internal bool open;
        internal bool limb, heavy;
        internal float seed;
        /// <summary>It struck, and stands there while the fight holds still.</summary>
        internal bool struck;
        /// <summary>How much of it has been eaten from its beginning, 0 to 1.</summary>
        internal float eaten;

        // worked out anew for each cut that is drawn, so all of them share it
        static readonly Vector2[] Tip = new Vector2[MaxSamples * Fine + 1], Grip = new Vector2[MaxSamples * Fine + 1], P = new Vector2[N], In = new Vector2[N], G = new Vector2[N], Work = new Vector2[N];
        static readonly float[] When = new float[MaxSamples * Fine + 1], Far = new float[MaxSamples * Fine + 1], Age = new float[N], Wide = new float[N];

        internal bool Empty => _n == 0;
        internal Vector2 Last => _s[_n - 1].tip;
        internal float LastTime => _n > 0 ? _s[_n - 1].time : -10f;

        internal void Begin(bool ofLimb, bool isHeavy)
        {
            _n = 0;
            open = true;
            limb = ofLimb;
            heavy = isHeavy;
            seed = Random.value;
            struck = false;
            eaten = 0f;
        }

        internal void Clear() { _n = 0; open = false; }

        /// <summary>
        /// The next place of the weapon. False, and nothing is kept, when it has turned back: that is the next cut. With <paramref name="struck"/>, once the blow is out, a sharp turn is enough:
        /// she is putting the knife away, and that is no part of the cut.
        /// </summary>
        internal bool Add(Vector2 grip, Vector2 tip, float time, bool struck = false)
        {
            if (_n > 0)
            {
                Vector2 step = tip - _s[_n - 1].tip;
                if (step.sqrMagnitude < 0.0006f) return true;
                if (_n > 1)
                {
                    Vector2 before = _s[_n - 1].tip - _s[_n - 2].tip;
                    if (Vector2.Dot(before, step) < (struck ? 0.4f : -0.35f) * before.magnitude * step.magnitude) return false;
                }
            }
            if (_n == MaxSamples)
            {
                _n--;
                for (int i = 0; i < _n; i++) _s[i] = _s[i + 1];
            }
            _s[_n] = new Sample { grip = grip, tip = tip, time = time };
            _n++;
            return true;
        }

        internal bool Gone(float now, float life) => _n == 0 || !open && now - _s[_n - 1].time > life;

        /// <summary>Works the way out into <see cref="P"/>, evenly spaced. Between two drawings the knife turns round the grip. Returns the metres, 0 when it is too short.</summary>
        float Shape(float floor, float longest, out float start)
        {
            start = 0f;
            if (_n < 2) return 0f;
            int n = 0;
            for (int k = 0; k + 1 < _n; k++)
            {
                var a = _s[k];
                var b = _s[k + 1];
                Vector2 ra = a.tip - a.grip, rb = b.tip - b.grip;
                float la = ra.magnitude, lb = rb.magnitude, angle = KMath.Ang(ra), turn = Mathf.DeltaAngle(angle, KMath.Ang(rb));
                bool swing = Mathf.Min(la, lb) > 0.22f && Mathf.Abs(turn) > 8f && Mathf.Abs(turn) < 170f;
                for (int i = 0; i < Fine; i++)
                {
                    float t = i / (float)Fine;
                    Vector2 grip = Vector2.Lerp(a.grip, b.grip, t);
                    Grip[n] = grip;
                    Tip[n] = swing ? grip + KMath.Dir(angle + turn * t) * Mathf.Lerp(la, lb, t) : Vector2.Lerp(a.tip, b.tip, t);
                    When[n] = Mathf.Lerp(a.time, b.time, t);
                    n++;
                }
            }
            Grip[n] = _s[_n - 1].grip;
            Tip[n] = _s[_n - 1].tip;
            When[n] = _s[_n - 1].time;
            n++;
            Far[0] = 0f;
            for (int i = 1; i < n; i++) Far[i] = Far[i - 1] + (Tip[i] - Tip[i - 1]).magnitude;
            float total = Far[n - 1];
            if (total < 0.12f) return 0f;
            start = Mathf.Max(0f, total - longest);
            int j = 0;
            for (int i = 0; i < N; i++)
            {
                float at = Mathf.Lerp(start, total, i / (N - 1f));
                while (j < n - 2 && Far[j + 1] < at) j++;
                float t = Mathf.InverseLerp(Far[j], Far[j + 1], at);
                P[i] = Vector2.Lerp(Tip[j], Tip[j + 1], t);
                G[i] = Vector2.Lerp(Grip[j], Grip[j + 1], t);
                Age[i] = Mathf.Lerp(When[j], When[j + 1], t);
            }
            for (int pass = 0; pass < 6; pass++)
            {
                for (int i = 1; i < N - 1; i++) Work[i] = 0.25f * P[i - 1] + 0.5f * P[i] + 0.25f * P[i + 1];
                for (int i = 1; i < N - 1; i++) P[i] = Work[i];
            }
            for (int i = 0; i < N; i++) if (P[i].y < floor) P[i] = new Vector2(P[i].x, floor);
            return total - start;
        }

        /// <summary>Paints it as it is at <paramref name="now"/>: the glass into <paramref name="ink"/>, the razor into <paramref name="hot"/>.</summary>
        internal void Draw(Ribbon ink, Ribbon hot, float now, in Style style, float floor, float flare)
        {
            if (Gone(now, style.life)) return;
            float metres = Shape(floor, style.length, out float start);
            if (metres <= 0f) return;
            float grown = Mathf.SmoothStep(0f, 1f, metres / (limb ? 0.3f : 0.5f));
            // The whole cut has its teeth on one side, the side her hand is on for most of it. A flat cut passes its own grip half way, and would change sides there.
            float hand = 0f;
            for (int i = 0; i < N; i++)
            {
                Vector2 way = P[Mathf.Min(N - 1, i + 1)] - P[Mathf.Max(0, i - 1)];
                way = way.sqrMagnitude > 1e-10f ? way.normalized : Vector2.right;
                In[i] = new Vector2(-way.y, way.x);
                hand += Vector2.Dot(In[i], G[i] - P[i]);
            }
            if (hand < 0f) for (int i = 0; i < N; i++) In[i] = -In[i];
            int first = -1;
            for (int i = 0; i < N; i++)
            {
                float u = i / (N - 1f);
                // the tail is older already; it is given less time on top of that, so the cut is eaten from where it began
                Age[i] = Mathf.Max(0f, now - Age[i]) / (style.life * (0.55f + 0.45f * u));
                if (Age[i] >= 1f || u < eaten - 0.001f) { first = -1; Wide[i] = 0f; continue; }
                if (first < 0) first = i;
                float tail = Mathf.SmoothStep(0f, 1f, (u - first / (N - 1f)) / 0.4f), point = open ? Mathf.SmoothStep(0f, 1f, (1f - u) / 0.05f + 0.35f) : Mathf.SmoothStep(0f, 1f, (1f - u) / 0.16f);
                Wide[i] = grown * tail * point * (1f - Age[i] * Age[i]);
            }
            if (first < 0 || N - first < 3) return;

            float edge = GlassEdge(style.body);
            Band(ink, first, -edge, style.body, edge, Vfx.TsugumiInk);
            if (style.tooth > 0f) Teeth(ink, style, start, metres, edge * 1.7f, Vfx.TsugumiInk, Vfx.TsugumiInk);
            Band(ink, first, 0f, style.body, 0f, style.fill);
            if (style.tooth > 0f) Teeth(ink, style, start, metres, 0f, style.lit, style.fill);
            if (limb) { Band(ink, first, style.body * 0.1f, style.body * 0.24f, 0f, style.lit); return; }
            hot.Break();
            for (int i = first; i < N; i++)
            {
                float w = style.razor * Wide[i] * Mathf.Clamp01(1f - Age[i] * 1.35f) * (1f + 0.8f * flare);
                hot.Add(P[i] - In[i] * (w * 0.35f), P[i] + In[i] * w, Vfx.TsugumiGlintCore, Vfx.TsugumiGlintCore);
            }
            hot.Break();
        }

        static float GlassEdge(float body) => Mathf.Min(0.018f, body * 0.5f);

        static void Band(Ribbon rib, int first, float from, float to, float edge, Color c)
        {
            rib.Break();
            for (int i = first; i < N; i++)
            {
                float k = Wide[i], e = Mathf.Min(edge, edge * k * 2.5f);
                rib.Add(P[i] + In[i] * (from * Mathf.Min(1f, k * 2.5f)), P[i] + In[i] * (to * k + e), c, c);
            }
            rib.Break();
        }

        /// <summary>
        /// The teeth, set at fixed distances along the way so they stand still while the knife runs on. Each leans back, is of two tones with its neighbour, and once it is old
        /// enough lets go: it slips inward, drops and gets small.
        /// </summary>
        void Teeth(Ribbon rib, in Style style, float start, float metres, float grow, Color even, Color odd)
        {
            int from = Mathf.CeilToInt(start / style.pitch), to = Mathf.FloorToInt((start + metres) / style.pitch);
            for (int k = from; k < to; k++)
            {
                float a = (k * style.pitch - start) / metres, b = ((k + 1) * style.pitch - start) / metres;
                Vector2 p0 = Along(P, a), p1 = Along(P, b), n = Along(In, (a + b) * 0.5f);
                float mid = (a + b) * 0.5f * (N - 1f);
                int i = Mathf.Clamp((int)mid, 0, N - 1);
                float w = Wide[i] * Mathf.Clamp01((1f - (a + b) * 0.5f) * metres / (style.pitch * 1.6f)), age = Age[i];     // none on the point itself
                if (w < 0.08f || age >= 1f) continue;
                float loose = Mathf.Clamp01((age - 0.42f) / 0.58f), left = 1f - loose * loose;
                float tall = style.tooth * w * (0.7f + 0.6f * Vfx.Hash(k, seed));
                Vector2 off = n * (style.body * w * 0.85f + 0.1f * loose) + Vector2.down * (0.16f * loose * loose);
                Vector2 q0 = p0 + off, q1 = Vector2.Lerp(p0, p1, 0.94f) + off, top = Vector2.Lerp(p0, p1, -0.25f) + off + n * tall;
                if (left < 1f)
                {
                    Vector2 c = (q0 + q1 + top) / 3f;
                    q0 = c + (q0 - c) * left;
                    q1 = c + (q1 - c) * left;
                    top = c + (top - c) * left;
                }
                if (grow > 0f)
                {
                    Vector2 c = (q0 + q1 + top) / 3f;
                    q0 += (q0 - c).normalized * grow;
                    q1 += (q1 - c).normalized * grow;
                    top += (top - c).normalized * (grow * 1.5f);
                }
                Color t = k % 2 == 0 ? even : odd;
                rib.AddTriangle(q0, q1, top, t, t, t);
            }
        }

        static Vector2 Along(Vector2[] line, float u)
        {
            float at = Mathf.Clamp01(u) * (N - 1f);
            int i = Mathf.Min(N - 2, (int)at);
            return Vector2.Lerp(line[i], line[i + 1], at - i);
        }
    }

    /// <summary>
    /// Both knives' cuts and the smear of a limb, for every blow Tsugumi strikes: it reads the hit windows of her move, so a new move needs nothing here. The way comes
    /// from her drawings, those a slow screen skipped included, and from the rig without a set. It runs on fight time: it holds still with the fighters in a hit-stop. When the
    /// move is cut short nothing is added and what is there is gone within its life.
    /// </summary>
    internal sealed class TsugumiKnifeTrail : WeaponTrail
    {
        const int Lead = 4;                 // drawings of the swing ahead of its window that belong to the cut
        const float LeadStep = 1f / 75f;
        enum Part { Far, Near, Limb }

        static readonly KnifeCut.Style Light = new() { body = 0.05f, tooth = 0.075f, pitch = 0.105f, razor = 0.022f, life = 0.16f, length = 2.3f, fill = Vfx.TsugumiGlintDeep, lit = Vfx.TsugumiGlint };
        static readonly KnifeCut.Style Heavy = new() { body = 0.082f, tooth = 0.135f, pitch = 0.15f, razor = 0.032f, life = 0.21f, length = 3.3f, fill = Vfx.TsugumiGlintDeep, lit = Vfx.TsugumiGlint };
        static readonly KnifeCut.Style Blunt = new() { body = 0.095f, tooth = 0f, pitch = 1f, razor = 0f, life = 0.1f, length = 1.1f, fill = Vfx.TsugumiDeep, lit = Vfx.TsugumiGlint };

        readonly GameObject _go;
        readonly Ribbon _ink, _hot;
        readonly Fighter _f;
        readonly KnifeCut[] _cuts = new KnifeCut[8];
        readonly int[] _on = { -1, -1, -1 };        // the cut each part is drawing
        int _next;
        float _last = -1f, _flareUntil;
        SpriteClip _clip;
        int _slot, _entry;
        float _facing;
        Vector2 _stands;
        MoveDef _move;
        HitWindow _spent;                   // the window that has struck: nothing more is drawn for it
        bool _held;
        float _heldFor;
        bool _attacked;                     // she was in a move when it was last drawn

        public TsugumiKnifeTrail(Transform parent, int order, Fighter f)
        {
            _f = f;
            for (int i = 0; i < _cuts.Length; i++) _cuts[i] = new KnifeCut();
            _go = new GameObject("TsugumiKnifeTrail");
            _go.transform.SetParent(parent, false);
            _ink = new Ribbon("TsugumiKnifeTrail_0", _go.transform, MeshKit.Alpha, order);
            _hot = new Ribbon("TsugumiKnifeTrail_1", _go.transform, Vfx.I != null ? Vfx.I.AddHDR(2.4f) : MeshKit.Additive, order + 1);
            if (Application.isPlaying) _go.AddComponent<MeshOwner>().meshes.AddRange(new[] { _ink.mesh, _hot.mesh });
        }

        public override void Flare() => _flareUntil = Time.unscaledTime + 0.065f;

        public override void Tick(bool emit, Vector2 a, Vector2 b)
        {
            float now = SampledTrail.TestClock != null ? SampledTrail.TestClock() : Time.time;
            bool moved = _last < 0f || now > _last;
            _last = now;
            var s = _f != null ? _f.Sprites : null;
            bool gone = _f == null || _f.rig == null || _f.Vanished || s != null && (!s.Body.enabled || !s.Body.gameObject.activeInHierarchy || s.Body.forceRenderingOff);
            float facing = _f == null ? 1f : s != null ? s.Facing : _f.facing;
            Vector2 stands = s != null ? s.Stands : _f != null ? _f.Pos : default;
            if (gone || _facing * facing < 0f) for (int i = 0; i < _cuts.Length; i++) _cuts[i].Clear();
            // no swing joins two moves, two sides of her, or the two ends of a leap out of sight
            bool same = !gone && _f.move == _move && _f.StateEntries == _entry && _facing == facing && (stands - _stands).sqrMagnitude < 1f && (s == null || s.Clip == _clip);
            if (!same) Stop();
            if (gone || _f.move != _move || _f.StateEntries != _entry) _spent = null;
            if (!gone && moved && _f.IsAttacking)
                for (int part = 0; part < 3; part++)
                {
                    var w = Window((Part)part);
                    if (w == null || w == _spent) { if (_on[part] >= 0) End(part); }
                    else Follow((Part)part, w, s, now, stands, same);
                }
            else if (!gone && !_f.IsAttacking) Stop();
            float real = GameFeel.ManualClock != null ? 1f / 60f : Time.unscaledDeltaTime;
            if (_attacked && TsugumiPlaces.Reels(_f))
            {
                // struck out of her move: this cut goes with everything else it has left in the air
                if (Vfx.I != null) Vfx.I.TsugumiBrokenOff();
                foreach (var cut in _cuts) if (!cut.Empty) cut.struck = true;
            }
            else if (Vfx.I != null) Vfx.I.TsugumiBrokenFor(real);
            _attacked = _f != null && _f.IsAttacking;
            bool held = GameFeel.InHitstop;
            if (held && !_held && !gone && _f.IsAttacking) Struck();
            _heldFor = held && _held ? _heldFor + real : 0f;
            _held = held;
            // whole for three frames, then eaten from where it began, and gone at the latest when the fight goes on
            foreach (var cut in _cuts)
                if (cut.struck)
                {
                    if (!held) cut.Clear();
                    else cut.eaten = Mathf.Clamp01((_heldFor * 60f - 3f) / 4f);
                }
            if (s != null && !gone) _slot = s.Clip.Slot(s.Exposure);
            (_clip, _facing, _entry, _stands, _move) = (s?.Clip, facing, _f != null ? _f.StateEntries : 0, stands, _f != null ? _f.move : null);

            float floor = (_f != null && _f.rig != null ? _f.rig.groundY : 0f) + 0.03f, flare = Mathf.Clamp01((_flareUntil - Time.unscaledTime) / 0.065f);
            _ink.Begin(); _hot.Begin();
            foreach (var cut in _cuts) cut.Draw(_ink, _hot, now, cut.limb ? Blunt : cut.heavy ? Heavy : Light, floor, flare);
            _ink.End(); _hot.End();
        }

        void End(int part)
        {
            if (_on[part] >= 0) _cuts[_on[part]].open = false;
            _on[part] = -1;
        }

        /// <summary>The fight holds still for a blow of hers: what has been cut so far is the whole cut.</summary>
        void Struck()
        {
            HitWindow w = null;
            for (int part = 0; part < 3 && w == null; part++) w = Window((Part)part);
            if (w == null || w == _spent) return;
            _spent = w;
            foreach (var cut in _cuts) if (!cut.Empty) cut.struck = true;
            Stop();
        }

        void Stop() { for (int i = 0; i < 3; i++) End(i); }

        /// <summary>The window <paramref name="part"/> strikes in now or is swinging into, or null.</summary>
        HitWindow Window(Part part)
        {
            foreach (var w in _f.move.hits)
            {
                if (w.points == null || _f.moveFrame < w.from - 2 || _f.moveFrame > w.to + 1) continue;
                TsugumiPlaces.Knives(_f, _f.move, w, out bool far, out bool near);
                if (part == Part.Far ? far : part == Part.Near ? near : !far && !near) return w;
            }
            return null;
        }

        void Follow(Part part, HitWindow w, SpriteBridge s, float now, Vector2 stands, bool same)
        {
            bool start = _on[(int)part] < 0 || !same;
            if (start) Open(part, w);
            if (s == null)
            {
                Ends(part, w, null, default, out var grip, out var tip);
                Put(part, w, grip, tip, now);
                return;
            }
            var clip = s.Clip;
            int slot = clip.Slot(s.Exposure);
            if (start)
            {
                // The swing that led here, back to where the part stood still or was still drawing back.
                int first = slot;
                Ends(part, w, clip.images[clip.drawings[slot]], stands, out _, out var next);
                Vector2 way = default;
                while (first > 0 && slot - first < Lead)
                {
                    Ends(part, w, clip.images[clip.drawings[first - 1]], stands, out _, out var tip);
                    Vector2 step = next - tip;
                    if (step.sqrMagnitude < 0.0036f || way != default && Vector2.Dot(step, way) < 0f) break;
                    way = step;
                    next = tip;
                    first--;
                }
                for (int at = first; at <= slot; at++) Place(part, w, clip, at, stands, now - (slot - at) * LeadStep);
                return;
            }
            float from = Mathf.Max(_cuts[_on[(int)part]].LastTime, now - 1f / 30f);
            for (int at = _slot + 1; at <= slot; at++)
            {
                if (_on[(int)part] < 0) return;
                float t = (at - _slot) / (float)(slot - _slot);
                Place(part, w, clip, at, Vector2.Lerp(_stands, stands, t), Mathf.Lerp(from, now, t));
            }
            if (slot <= _slot) Place(part, w, clip, slot, stands, now);        // one drawing held while she runs on
        }

        void Place(Part part, HitWindow w, SpriteClip clip, int slot, Vector2 stands, float time)
        {
            Ends(part, w, clip.images[clip.drawings[slot]], stands, out var grip, out var tip);
            Put(part, w, grip, tip, time);
        }

        /// <summary>Where the part begins and ends: in one of her drawings standing at <paramref name="stands"/>, or on the rig.</summary>
        void Ends(Part part, HitWindow w, SpriteDrawing image, Vector2 stands, out Vector2 grip, out Vector2 tip)
        {
            var s = _f.Sprites;
            if (image == null || s == null)
            {
                if (part == Part.Limb) TsugumiPlaces.Limb(_f, w, out grip, out tip);
                else TsugumiPlaces.Blade(_f, part == Part.Near ? TsugumiPlaces.Knife.Near : TsugumiPlaces.Knife.Far, out grip, out tip);
                return;
            }
            float[] a = image.Blade_Hilt, b = image.Blade_Tip;
            if (part == Part.Far && image.Off_Tip != null && image.Off_Tip.Length == 2) { a = image.Off_Hilt; b = image.Off_Tip; }
            if (part == Part.Limb) { a = image.pivot; b = image.contact; }
            grip = SpriteFighterView.Anchor(s.Clip, a, stands, s.Facing, s.Scale);
            tip = SpriteFighterView.Anchor(s.Clip, b, stands, s.Facing, s.Scale);
        }

        void Open(Part part, HitWindow w)
        {
            End((int)part);
            _next = (_next + 1) % _cuts.Length;
            _on[(int)part] = _next;
            _cuts[_next].Begin(part == Part.Limb, w.heavy || w.launch || w.knockdown);
        }

        void Put(Part part, HitWindow w, Vector2 grip, Vector2 tip, float time)
        {
            int on = _on[(int)part];
            bool ahead = _f.moveFrame <= w.from + 1;
            if (on < 0 || !_cuts[on].open || _cuts[on].Add(grip, tip, time, !ahead)) return;
            // It turned back. Before the blow that was the drawing back, and the cut begins here; after it, it is over.
            Vector2 corner = _cuts[on].Last;
            if (!ahead) { _cuts[on].open = false; return; }
            _cuts[on].Clear();
            _cuts[on].Begin(part == Part.Limb, w.heavy || w.launch || w.knockdown);
            _cuts[on].Add(grip, corner, time - 1f / 60f);
            _cuts[on].Add(grip, tip, time);
        }

        public override void Dispose()
        {
            if (_go == null) return;
            if (Application.isPlaying) Object.Destroy(_go); else Object.DestroyImmediate(_go);
        }
    }
}
