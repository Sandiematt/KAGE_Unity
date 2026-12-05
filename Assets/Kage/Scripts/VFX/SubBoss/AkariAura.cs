using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Akari's standing aura (docs/akari-fans-combat.md, "The aura"): it wraps her whole body all fight long, from her boots to the crown of her
    /// head, and climbs with the phases from a quiet ambush to a ritual:
    /// <list type="bullet">
    /// <item><b>Every phase:</b> a glow and an ink mantle a hand's width past her whole silhouette (torso, head, skirt, both arms, both legs), flame
    /// tongues licking up off every part of it and streaming back as she moves, a few faint wisps rising across her body, embers off all of her,
    /// and a shadow under her stance.</item>
    /// <item><b>I, the Silent Assassin:</b> dark plum smoke flames with a thin pink glow.</item>
    /// <item><b>II, the Crimson Petal:</b> crimson fire, and a thin ring of light round her waist with blade petals riding it (the near half in
    /// front of her, the far half behind).</item>
    /// <item><b>III, the Demon of Petals:</b> black flames with magenta edges; the ring becomes a thorned blood ring; a great sigil circle stands
    /// behind her whole body; an ink pool spreads under her with crimson veins beating like a heart and four thorned tendrils writhing up out of
    /// it; her eyes turn angry (<see cref="Anger"/>); a few pale petals at her feet mark the real one (the copies have none of it).</item>
    /// <item><b>The Requiem:</b> all of III, taller; a second ring turning the other way; spider lilies bloom round the ring at the ritual pose
    /// (<see cref="Requiem"/>) and the street goes dark around her for as long as the ritual runs. At its end the lilies fall as petals and the
    /// aura dims through the 1.4 s punish window.</item>
    /// </list>
    /// The aura reads her move every frame from its authored hit windows: dim at idle, pulled in through a wind-up, flared as a window opens
    /// (a heavy blow in III also throws a crimson arc to the fan that strikes), settling through the recovery. It collapses into her silhouette
    /// when she vanishes (<see cref="Collapse"/>) and grows back where she lands. Drawing only: nothing here touches the fight; nothing is built
    /// without a <see cref="Vfx"/>. <see cref="Step"/> is public so an edit-mode review can drive it frame by frame.
    /// </summary>
    [DefaultExecutionOrder(260)]
    public sealed class AkariAura : MonoBehaviour
    {
        /// <summary>Sorting offsets from her rig's base order. Her own parts run from about +0 to +230; Kage sorts 500 above or below her.</summary>
        const int RingBackInkOrder = -66, RingBackEdgeOrder = -64, MantleInkOrder = -58, MantleOrder = -54, FlameOrder = -48, FlameInkOrder = -44,
            FeetOrder = -6, FrontInkOrder = 258, FrontOrder = 262;
        /// <summary>
        /// The dread's darkness (the Requiem, a phase shift): an absolute order over the street (-1250), its props (-1150) and the backdrop
        /// particles (-1100), under every floor mark (<see cref="AkariInk.FloorOrder"/>), so the world goes dark and the warnings stay lit.
        /// </summary>
        public const int DreadOrder = AkariInk.FloorOrder - 6;

        Fighter _f;
        int _phase;
        float _t, _alive, _pull, _flare, _pulse, _hide = 1f, _dim, _ritual, _groundY, _emberAcc, _anger, _dread, _ring, _abyss, _sigil;
        bool _hasGround;
        // a phase shift's transition (seconds since it began, < 0 none) and its target
        float _shiftT = -1f;
        int _shiftTo;
        // the Requiem's lilies: unfolding (0..1) while on, falling (0..1) after
        bool _haloOn;
        float _halo, _haloFall = -1f;
        bool _haloPetals;
        // the move read, and a heavy blow's arc waiting for this frame's drawing
        MoveDef _lastMove;
        int _lastFrame = -1;
        HitWindow _arc;
        // her motion (the flames stream back from it) and her eye
        Vector2 _lastPos, _vel;
        bool _hasPos;
        MeshRenderer _eye;
        bool _eyeLooked;
        readonly Vector2[] _eyeTrail = new Vector2[10];
        int _eyeCount;

        GameObject _root;
        Vfx _builtFor;
        Ribbon _shadow, _pool, _veins, _dreadInk, _ringBackInk, _ringBackEdge, _mantleInk, _mantle, _flame, _flameInk, _feet, _frontInk, _front, _eyeInk, _eyeGlow;
        Ribbon[] _all = System.Array.Empty<Ribbon>();
        int _builtOrder = int.MinValue, _builtEyeOrder = int.MinValue;
        readonly List<Vector2> _pts = new(48), _tmp = new(32);

        /// <summary>The phase look it draws (0..3; 3 is the Requiem's phase).</summary>
        public int Phase => _phase;
        /// <summary>How far the wind-up has drawn it in (0..1).</summary>
        public float Pull => _pull;
        /// <summary>The release flare (0..1), decaying.</summary>
        public float FlareAmount => _flare;
        /// <summary>The Requiem lilies' unfold (0 folded .. 1 open).</summary>
        public float Halo => _haloOn ? _halo : 0f;
        /// <summary>True while the post-Requiem dim holds (the punish window).</summary>
        public bool Dimmed => _dim > 0f;
        /// <summary>How angry her eyes read (0..1): 1 through the last two phases (the Demon of Petals and the Requiem), 0 before.</summary>
        public float Anger => _anger;
        /// <summary>How far the ring round her is open (0..1): from phase II on.</summary>
        public float RingOpen => _ring;
        /// <summary>How dark the street has gone round her (0..1): the Requiem's ritual.</summary>
        public float Dread => _dread;

        // ------------------------------------------------------------------------------------------------ the API
        /// <summary>The aura on <paramref name="f"/> at boss phase <paramref name="phase"/> (made on first use).</summary>
        public static AkariAura Attach(Fighter f, int phase)
        {
            if (f == null) return null;
            var a = f.GetComponent<AkariAura>();
            if (a == null) a = f.gameObject.AddComponent<AkariAura>();
            a._f = f;
            a._phase = Mathf.Clamp(phase, 0, 3);
            if (phase <= 0) { a._haloOn = false; a._haloFall = -1f; a._dim = 0f; a._dread = 0f; }
            return a;
        }

        public static AkariAura Of(Fighter f) => f != null ? f.GetComponent<AkariAura>() : null;

        /// <summary>She raises her fans to cast: the aura flares up her whole body.</summary>
        public static void Pulse(Fighter f, float amount = 1f)
        {
            var a = Of(f);
            if (a != null) a._pulse = Mathf.Max(a._pulse, amount);
        }

        /// <summary>She vanishes or blinks away: the aura is drawn into her silhouette at once and grows back where she stands next.</summary>
        public static void Collapse(Fighter f)
        {
            var a = Of(f);
            if (a != null) a._hide = 1f;
        }

        /// <summary>A phase shift into <paramref name="to"/>: the flames surge up, the ring drops onto her from above, and in III the sigil and the abyss open.</summary>
        public static void Shift(Fighter f, int to)
        {
            var a = Of(f);
            if (a == null) return;
            a._phase = Mathf.Clamp(to, 0, 3);
            a._shiftTo = a._phase;
            a._shiftT = 0f;
            a._flare = 1f;
        }

        /// <summary>
        /// The Requiem: <paramref name="on"/> pulls the aura in at the ritual pose, darkens the street and blooms spider lilies round her ring; off
        /// drops the lilies as falling petals and dims the aura for the 1.4 s punish window.
        /// </summary>
        public static void Requiem(Fighter f, bool on)
        {
            var a = Of(f);
            if (a == null) return;
            if (on)
            {
                a._haloOn = true;
                a._halo = 0f;
                a._haloFall = -1f;
                a._ritual = 0.45f;
                a._dim = 0f;
            }
            else if (a._haloOn)
            {
                a._haloOn = false;
                a._haloFall = 0f;
                a._haloPetals = false;
                a._dim = 1.4f;
            }
        }

        /// <summary>Where her painted eye is (the PSB's Eye layer), for the cues that flare it; false when her rig has none.</summary>
        public static bool EyeAt(Fighter f, out Vector2 at)
        {
            at = default;
            var a = Of(f);
            var eye = a != null ? a.Eye() : null;
            if (eye == null || !eye.gameObject.activeInHierarchy) return false;
            at = eye.bounds.center;
            return true;
        }

        // ------------------------------------------------------------------------------------------------ building
        void Build(Vfx v)
        {
            Release();
            _builtFor = v;
            _root = new GameObject("AkariAura");
            _root.transform.SetParent(v.transform, false);
            _shadow = new Ribbon("AkariAuraShadow", _root.transform, MeshKit.Alpha, AkariInk.FloorOrder);
            _pool = new Ribbon("AkariAuraPool", _root.transform, MeshKit.Alpha, AkariInk.FloorOrder + 1);
            _veins = new Ribbon("AkariAuraVeins", _root.transform, v.AddHDR(2.2f), AkariInk.FloorOrder + 2);
            _dreadInk = new Ribbon("AkariAuraDread", _root.transform, MeshKit.Alpha, DreadOrder);
            _ringBackInk = new Ribbon("AkariRingBackInk", _root.transform, MeshKit.Alpha, 0);
            _ringBackEdge = new Ribbon("AkariRingBackEdge", _root.transform, v.AddHDR(2.2f), 0);
            _mantleInk = new Ribbon("AkariMantleInk", _root.transform, MeshKit.Alpha, 0);
            _mantle = new Ribbon("AkariMantle", _root.transform, v.AddHDR(1.5f), 0);
            _flame = new Ribbon("AkariFlame", _root.transform, v.AddHDR(1.9f), 0);
            _flameInk = new Ribbon("AkariFlameInk", _root.transform, MeshKit.Alpha, 0);
            _feet = new Ribbon("AkariAuraFeet", _root.transform, MeshKit.Alpha, 0);
            _frontInk = new Ribbon("AkariRingFrontInk", _root.transform, MeshKit.Alpha, 0);
            _front = new Ribbon("AkariAuraFront", _root.transform, v.AddHDR(2.2f), 0);
            _eyeInk = new Ribbon("AkariEyeInk", _root.transform, MeshKit.Alpha, 0);
            _eyeGlow = new Ribbon("AkariEyeGlow", _root.transform, v.AddHDR(3f), 0);
            _all = new[] { _shadow, _pool, _veins, _dreadInk, _ringBackInk, _ringBackEdge, _mantleInk, _mantle, _flame, _flameInk, _feet, _frontInk, _front, _eyeInk, _eyeGlow };
            _builtOrder = _builtEyeOrder = int.MinValue;
        }

        void SetOrders(int b)
        {
            if (b == _builtOrder) return;
            _builtOrder = b;
            _ringBackInk.renderer.sortingOrder = b + RingBackInkOrder;
            _ringBackEdge.renderer.sortingOrder = b + RingBackEdgeOrder;
            _mantleInk.renderer.sortingOrder = b + MantleInkOrder;
            _mantle.renderer.sortingOrder = b + MantleOrder;
            _flame.renderer.sortingOrder = b + FlameOrder;
            _flameInk.renderer.sortingOrder = b + FlameInkOrder;
            _feet.renderer.sortingOrder = b + FeetOrder;
            _frontInk.renderer.sortingOrder = b + FrontInkOrder;
            _front.renderer.sortingOrder = b + FrontOrder;
        }

        void Hide()
        {
            if (_root != null && _root.activeSelf) _root.SetActive(false);
        }

        void LateUpdate()
        {
            if (Application.isPlaying) Step(Time.deltaTime);
        }

        // ------------------------------------------------------------------------------------------------ every frame
        /// <summary>One frame of the aura: read her move, run the timers, draw.</summary>
        public void Step(float dt)
        {
            var v = Vfx.I;
            if (_f == null || _f.rig == null || v == null) { Hide(); return; }
            if (_root == null || _builtFor != v) Build(v);
            if (!_root.activeSelf) _root.SetActive(true);
            SetOrders(_f.rig.baseOrder);

            _t += dt;
            bool ko = _f.state == FState.KO || _f.health <= 0f;
            _alive = ko ? Mathf.Max(0f, _alive - dt / 0.6f) : Mathf.Min(1f, _alive + dt / 0.5f);
            bool gone = _f.Vanished || !_f.rig.gameObject.activeInHierarchy;
            _hide = gone ? Mathf.Min(1f, _hide + dt / 0.1f) : Mathf.Max(0f, _hide - dt / 0.28f);
            ReadMove(dt);
            if (_shiftT >= 0f) { _shiftT += dt; if (_shiftT > 1.4f) _shiftT = -1f; }
            if (_ritual > 0f) _ritual = Mathf.Max(0f, _ritual - dt);
            else if (_haloOn) _halo = Mathf.Min(1f, _halo + dt / 0.8f);
            if (_haloOn && (!_f.IsAttacking || _f.move.id != AkariFight.RequiemId)) Requiem(_f, false);      // the ritual was cut short
            if (_haloFall >= 0f) { _haloFall += dt / 0.45f; if (_haloFall >= 1f) _haloFall = -1f; }
            if (_dim > 0f) _dim = Mathf.Max(0f, _dim - dt);

            // the slow states: her eyes in the last two phases, the ring from II, the sigil and the abyss from III, the Requiem's dark
            _anger = Mathf.MoveTowards(_anger, _phase >= 2 && !ko ? 1f : 0f, dt / 0.5f);
            _ring = Mathf.MoveTowards(_ring, _phase >= 1 && !ko ? 1f : 0f, dt / 0.6f);
            _sigil = Mathf.MoveTowards(_sigil, _phase >= 2 && !ko ? 1f : 0f, dt / 0.7f);
            _abyss = Mathf.MoveTowards(_abyss, _phase >= 2 && !ko ? 1f : 0f, dt / 0.8f);
            _dread = Mathf.MoveTowards(_dread, _haloOn && !ko ? 1f : 0f, dt / (_haloOn ? 0.6f : 0.9f));

            Vector2 pos = _f.Pos;
            if (_hasPos && dt > 0f) _vel = Vector2.Lerp(_vel, Vector2.ClampMagnitude((pos - _lastPos) / dt, 9f), Mathf.Clamp01(dt * 10f));
            _lastPos = pos;
            _hasPos = true;
            if (_f.Grounded || !_hasGround) { _groundY = pos.y; _hasGround = true; }
            Draw(v, dt);
        }

        /// <summary>
        /// The wind-up, release and recovery from the move's authored hit windows: drawn in over the 22 frames before the first window (and half
        /// in between the windows of a string), flared as each window opens, settling after the last.
        /// </summary>
        void ReadMove(float dt)
        {
            float goal = 0f;
            var f = _f;
            if (f.IsAttacking && f.move.hits.Count > 0)
            {
                var m = f.move;
                int fr = f.moveFrame, first = int.MaxValue, last = int.MinValue;
                bool open = false;
                foreach (var w in m.hits)
                {
                    first = Mathf.Min(first, w.from);
                    last = Mathf.Max(last, w.to);
                    if (fr >= w.from && fr <= w.to) open = true;
                }
                if (fr < first) goal = Mathf.Clamp01((fr - (first - 22)) / 22f);
                else if (fr <= last && !open) goal = 0.45f;
                int prev = m == _lastMove ? _lastFrame : -1;
                foreach (var w in m.hits)
                    if (w.from > prev && w.from <= fr)
                    {
                        bool heavy = w.heavy || w.knockdown;
                        _flare = Mathf.Max(_flare, heavy ? 1f : 0.7f);
                        if (heavy && _phase >= 2) _arc = w;
                    }
                _lastMove = m;
                _lastFrame = fr;
            }
            else
            {
                _lastMove = null;
                _lastFrame = -1;
            }
            if (_ritual > 0f) goal = 1f;
            _pull = Mathf.MoveTowards(_pull, goal, dt * (goal > _pull ? 5f : 3f));
            _flare = Mathf.Max(0f, _flare - dt / 0.2f);
            _pulse = Mathf.Max(0f, _pulse - dt / 0.4f);
        }

        // ------------------------------------------------------------------------------------------------ her body
        /// <summary>One capsule of her silhouette: a bone line with a radius at each end.</summary>
        struct Seg { public Vector2 a, b; public float ra, rb; }

        const int SegTorso = 0, SegHead = 1, SegSkirt = 2, SegLegNU = 3, SegLegNL = 4, SegLegFU = 5, SegLegFL = 6, SegArmNU = 7, SegArmNL = 8,
            SegArmFU = 9, SegArmFL = 10, SegCount = 11;
        readonly Seg[] _segs = new Seg[SegCount];

        /// <summary>A flame tongue's slot: which body shape it rises from, at which angle round it, its own rhythm and size.</summary>
        struct Tongue { public int part; public float theta, phase, rate, len, wid; }

        /// <summary>One shape of her painted silhouette: an ellipse round one painted layer (or a capsule of the skeleton on a rig without layers).</summary>
        struct Ell { public Vector2 c; public float rx, ry; public bool head; }

        const int TongueCount = 46;
        readonly List<Ell> _ells = new(32);
        readonly List<MeshRenderer> _layers = new(32);
        readonly List<bool> _layerHead = new(32);
        Tongue[] _tongues;
        bool _layersLooked;

        /// <summary>
        /// Her painted layers the aura wraps (every one but the eye and the fans: hair, head, torso, capelet, scarf, coat, skirt, arms, hands,
        /// legs, boots), looked up once; then the flame slots, shared out by each layer's size so the big shapes (her hair, skirt and torso) burn
        /// most. A rig without layers falls back on the skeleton's capsules.
        /// </summary>
        void LookLayers()
        {
            if (_layersLooked) return;
            _layersLooked = true;
            _layers.Clear();
            _layerHead.Clear();
            foreach (var r in _f.rig.Renderers)
            {
                if (r == null) continue;
                string n = r.name;
                if (n == "Eye" || n.StartsWith("fan") || n.EndsWith("_Rim") || n.EndsWith("_Pivot")) continue;
                _layers.Add(r);
                _layerHead.Add(n == "Head" || n == "Hair_Back");
            }
            Shapes();
            var weights = new float[_ells.Count];
            float total = 0f;
            for (int i = 0; i < _ells.Count; i++)
            {
                var e = _ells[i];
                weights[i] = Mathf.Sqrt(Mathf.Max(1e-4f, e.rx * e.ry)) * (e.head ? 1.4f : 1f);
                total += weights[i];
            }
            var rnd = new System.Random(1717);
            float R() => (float)rnd.NextDouble();
            _tongues = new Tongue[TongueCount];
            for (int k = 0; k < TongueCount; k++)
            {
                // the k-th slot goes to the shape whose share of the total covers (k + 0.5) / count
                float at = (k + 0.5f) / TongueCount * total, run = 0f;
                int part = 0;
                for (int i = 0; i < weights.Length; i++) { run += weights[i]; if (run >= at) { part = i; break; } }
                _tongues[k] = new Tongue
                {
                    part = part, theta = Mathf.Lerp(-40f, 220f, R()), phase = R(), rate = 0.8f + 0.7f * R(), len = 0.75f + 0.5f * R(), wid = 0.8f + 0.4f * R(),
                };
            }
        }

        /// <summary>This frame's silhouette shapes: an ellipse inside each painted layer's bounds (a hidden layer keeps its slot with no size).</summary>
        void Shapes()
        {
            _ells.Clear();
            if (_layers.Count > 0)
            {
                for (int i = 0; i < _layers.Count; i++)
                {
                    var r = _layers[i];
                    if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) { _ells.Add(default); continue; }
                    var b = r.bounds;
                    _ells.Add(new Ell { c = b.center, rx = b.extents.x * 0.84f, ry = b.extents.y * 0.84f, head = _layerHead[i] });
                }
                return;
            }
            for (int k = 0; k < SegCount; k++)
            {
                var sg = _segs[k];
                Vector2 lo = Vector2.Min(sg.a, sg.b) - Vector2.one * Mathf.Max(sg.ra, sg.rb), hi = Vector2.Max(sg.a, sg.b) + Vector2.one * Mathf.Max(sg.ra, sg.rb);
                _ells.Add(new Ell { c = (lo + hi) * 0.5f, rx = (hi.x - lo.x) * 0.5f, ry = (hi.y - lo.y) * 0.5f, head = k == SegHead });
            }
        }

        /// <summary>Her silhouette as capsules on the gameplay skeleton the painting follows (torso, head to the crown, skirt, legs, arms).</summary>
        void Body(FighterRig rig)
        {
            Vector2 W(B b) => rig.World(b, Vector2.zero);
            Vector2 hips = W(B.Hips), neck = W(B.Neck), head = W(B.Head);
            Vector2 up = head - neck;
            up = up.sqrMagnitude > 1e-6f ? up.normalized : Vector2.up;
            Vector2 kneeMid = (W(B.LegNL) + W(B.LegFL)) * 0.5f;
            float s = _s;
            _segs[SegTorso] = new Seg { a = hips, b = neck, ra = 0.2f * s, rb = 0.17f * s };
            _segs[SegHead] = new Seg { a = neck, b = head + up * (0.2f * s), ra = 0.1f * s, rb = 0.16f * s };
            _segs[SegSkirt] = new Seg { a = hips, b = Vector2.Lerp(hips, kneeMid, 0.85f), ra = 0.2f * s, rb = 0.26f * s };
            _segs[SegLegNU] = new Seg { a = W(B.LegNU), b = W(B.LegNL), ra = 0.1f * s, rb = 0.08f * s };
            _segs[SegLegNL] = new Seg { a = W(B.LegNL), b = W(B.FootN), ra = 0.08f * s, rb = 0.07f * s };
            _segs[SegLegFU] = new Seg { a = W(B.LegFU), b = W(B.LegFL), ra = 0.1f * s, rb = 0.08f * s };
            _segs[SegLegFL] = new Seg { a = W(B.LegFL), b = W(B.FootF), ra = 0.08f * s, rb = 0.07f * s };
            _segs[SegArmNU] = new Seg { a = W(B.ArmNU), b = W(B.ArmNL), ra = 0.07f * s, rb = 0.06f * s };
            _segs[SegArmNL] = new Seg { a = W(B.ArmNL), b = W(B.HandN), ra = 0.06f * s, rb = 0.055f * s };
            _segs[SegArmFU] = new Seg { a = W(B.ArmFU), b = W(B.ArmFL), ra = 0.07f * s, rb = 0.06f * s };
            _segs[SegArmFL] = new Seg { a = W(B.ArmFL), b = W(B.HandF), ra = 0.06f * s, rb = 0.055f * s };
        }

        /// <summary>Her painted eye (the PSB's Eye layer), looked up once; null on a rig without one.</summary>
        MeshRenderer Eye()
        {
            if (_eye != null) return _eye;
            if (_eyeLooked || _f == null || _f.rig == null) return null;
            _eyeLooked = true;
            foreach (var r in _f.rig.GetComponentsInChildren<MeshRenderer>(true))
                if (r.name == "Eye") { _eye = r; break; }
            return _eye;
        }

        // ------------------------------------------------------------------------------------------------ drawing
        float _s, _face, _size, _bright, _vis;
        Vector2 _c;

        /// <summary>A point of the aura drawn in toward her body as it collapses into her silhouette.</summary>
        Vector2 K(Vector2 p) => _c + (p - _c) * _size;

        /// <summary>A heartbeat, lub-dub, about 50 a minute: 0 between beats, 1 at the first.</summary>
        static float Beat(float t)
        {
            float x = Mathf.Repeat(t * 0.85f, 1f);
            float d0 = (x - 0.04f) / 0.05f, d1 = (x - 0.22f) / 0.05f;
            return Mathf.Exp(-d0 * d0) + 0.6f * Mathf.Exp(-d1 * d1);
        }

        /// <summary>A sine that never goes below 0 (sin(π) is a tiny negative float, and a fractional power of it is NaN).</summary>
        static float SinPos(float x) => Mathf.Max(0f, Mathf.Sin(x));

        void Draw(Vfx v, float dt)
        {
            foreach (var r in _all) r.Begin();
            int p = Mathf.Clamp(_phase, 0, 3);
            Color main = AkariFight.PhaseBase[p], hi = AkariFight.PhaseHigh[p], dark = AkariFight.PhaseDark[p];
            _s = _f.Character != null ? Mathf.Max(0.6f, _f.Character.bodyScale) / 1.4f : 1f;
            _face = _f.facing >= 0f ? 1f : -1f;
            var rig = _f.rig;
            Vector2 feet = _f.Pos, hips = rig.World(B.Hips, Vector2.zero), chest = rig.World(B.Chest, Vector2.zero), head = rig.World(B.Head, Vector2.zero);
            _c = (hips + chest) * 0.5f;
            Body(rig);
            LookLayers();
            Shapes();
            float surge = _shiftT >= 0f ? 1f - Mathf.Clamp01(_shiftT / 1.2f) : 0f;
            _vis = _alive * (1f - _hide) * (_dim > 0f ? 0.45f : 1f);
            _size = (1f - 0.24f * _pull + 0.2f * _flare) * Mathf.Lerp(1f, 0.12f, _hide);
            _bright = (0.6f + 0.22f * _pull + 0.65f * _flare + 0.6f * _pulse + 0.5f * surge) * (_dim > 0f ? 0.3f : 1f);

            // the faint shadow under her stance (every phase; dimmer the higher she leaps)
            float lift = Mathf.Clamp01(1f - (feet.y - _groundY) / 2.5f);
            AkariInk.Disc(_shadow, new Vector2(feet.x, _groundY + 0.012f), 0.6f * _s, 0.075f * _s, AkariInk.Ink.WithA((0.42f + 0.06f * p) * _alive * lift),
                AkariInk.Ink.WithA(0f));

            if (_dread > 0.01f) AkariInk.Veil(_dreadInk, _c, 1.5f * _s, AkariInk.Ink.WithA(0.66f * _dread * _alive));
            if (_abyss > 0.01f) DrawAbyss(feet, main, hi, dark, p);
            if (_sigil > 0.01f) DrawSigil(feet, head, main, hi, p);
            DrawMantle(main, dark, p);
            DrawFlames(main, hi, dark, p, surge);
            DrawWisps(main, hi, p);
            if (_ring > 0.01f) DrawRing(hips, chest, main, hi, dark, p);
            if (p >= 2) DrawFeetPetals(feet, hi);
            DrawEyes(main, p);
            if (_arc != null) { HeavyArc(v, chest, main); _arc = null; }
            Embers(v, main, hi, dt, p);

            foreach (var r in _all) r.End();
        }

        /// <summary>
        /// The mantle: an ink haze and a glow a hand's width past every painted layer of hers, behind her, so it shows only round her outline: her
        /// whole silhouette, hair and skirt and boots, carries the aura, not just her shoulders. It breathes, and swells with the phase.
        /// </summary>
        void DrawMantle(Color main, Color dark, int p)
        {
            float a = _vis;
            if (a <= 0.003f) return;
            float pad = (p == 0 ? 0.07f : p == 1 ? 0.1f : p == 2 ? 0.13f : 0.16f) * _s * (1f + 0.08f * Mathf.Sin(_t * 2.2f));
            Color ink = p == 0 ? Color.Lerp(AkariInk.Ink, AkariInk.Plum, 0.6f) : p == 1 ? Color.Lerp(AkariInk.Ink, dark, 0.5f) : AkariInk.Ink;
            float inkA = (p == 0 ? 0.3f : p == 1 ? 0.2f : p == 2 ? 0.34f : 0.4f) * a;
            float glowA = (p == 0 ? 0.22f : p == 1 ? 0.24f : p == 2 ? 0.22f : 0.26f) * a * Mathf.Min(1.6f, _bright);
            foreach (var e in _ells)
            {
                if (e.rx <= 0.001f) continue;
                Vector2 at = K(e.c);
                float rx = (e.rx + pad) * _size, ry = (e.ry + pad) * _size;
                Vfx.SoftBlob(_mantleInk, at, rx * 1.05f, ry * 1.05f, ink.WithA(inkA), 0.45f, 14);
                Vfx.SoftBlob(_mantle, at, rx * 1.2f, ry * 1.2f, main.WithA(glowA), 0.2f, 14);
            }
        }

        /// <summary>
        /// The flames: tongues that lick up off the outline of every painted layer of hers, grow, curl, detach and burn out on their own rhythms,
        /// streaming back from the way she moves. Each is a wide glow with a narrower ink core over it: I's are plum smoke with a pink edge, II's
        /// crimson fire, III's and the Requiem's black flames edged in hot magenta, tallest off her hair and crown.
        /// </summary>
        void DrawFlames(Color main, Color hi, Color dark, int p, float surge)
        {
            float a = _vis;
            if (a <= 0.003f || _tongues == null) return;
            float len = (p == 0 ? 0.28f : p == 1 ? 0.38f : p == 2 ? 0.52f : 0.64f) * _s * (1f - 0.35f * _pull + 0.6f * _flare + 0.3f * _pulse + 0.9f * surge);
            float wid = (p == 0 ? 0.046f : p == 1 ? 0.054f : p == 2 ? 0.064f : 0.07f) * _s;
            float rate = p == 0 ? 0.8f : p == 1 ? 1.15f : p == 2 ? 1.4f : 1.6f;
            Color ink = p == 0 ? Color.Lerp(AkariInk.Ink, AkariInk.Plum, 0.55f) : p == 1 ? Color.Lerp(AkariInk.Ink, dark, 0.6f) : AkariInk.Ink;
            float inkA = (p == 0 ? 0.6f : p == 1 ? 0.3f : p == 2 ? 0.9f : 0.94f) * a;
            float glowA = (p == 0 ? 0.8f : 1f) * a * Mathf.Min(1.5f, _bright);
            float glowW = p >= 2 ? 1.5f : 1.25f, inkW = p >= 2 ? 0.55f : 0.7f;
            // I and II burn hot at the root; III and the Requiem burn blood magenta round black cores
            Color hot = p >= 2 ? Color.Lerp(main, hi, 0.3f) : Color.Lerp(hi, Color.white, p == 1 ? 0.25f : 0.1f);
            Vector2 drag = Vector2.ClampMagnitude(-_vel * 0.06f, 0.35f) * _s;
            foreach (var tg in _tongues)
            {
                if (tg.part >= _ells.Count) continue;
                var e = _ells[tg.part];
                if (e.rx <= 0.001f) continue;
                float th = (_face > 0f ? tg.theta : 180f - tg.theta) * Mathf.Deg2Rad;
                float cs = Mathf.Cos(th), sn = Mathf.Sin(th);
                Vector2 n = new Vector2(cs / Mathf.Max(0.01f, e.rx), sn / Mathf.Max(0.01f, e.ry)).normalized;
                float age = Mathf.Repeat(_t * tg.rate * rate + tg.phase, 1f);
                float env = Mathf.Pow(SinPos(age * Mathf.PI), 0.6f);
                float L = len * tg.len * (e.head ? 1.3f : 1f) * env * _size;
                if (L < 0.01f) continue;
                Vector2 dir = (n * (e.head ? 0.35f : 0.6f) + Vector2.up).normalized;
                Vector2 side = new(-dir.y, dir.x);
                Vector2 root = e.c + new Vector2(cs * e.rx, sn * e.ry) * 0.9f + Vector2.up * (L * 0.55f * age * age);
                _pts.Clear();
                for (int j = 0; j <= 7; j++)
                {
                    float q = j / 7f;
                    float sway = Mathf.Sin(_t * 8f * tg.rate + tg.phase * 13f + q * 4.5f) * 0.2f * L * q;
                    _pts.Add(K(root + dir * (L * q) + side * sway + drag * (q * q)));
                }
                float w = wid * tg.wid * (0.55f + 0.45f * env) * _size;
                AkariInk.Strap(_flame, _pts, w * glowW, w * 0.06f, 0.35f, hot.WithA(glowA), main.WithA(0f));
                AkariInk.Strap(_flameInk, _pts, w * inkW, w * 0.03f, 0.3f, ink.WithA(inkA), ink.WithA(0f));
            }
        }

        /// <summary>A few faint wisps rising across her body (over her, additive and thin): the aura is on her, not only behind her. Never over her face.</summary>
        void DrawWisps(Color main, Color hi, int p)
        {
            float a = _vis * (p == 0 ? 0.1f : p == 1 ? 0.16f : 0.2f);
            if (a <= 0.003f) return;
            Vector2 face = _segs[SegHead].b;
            for (int k = 0; k < 7; k++)
            {
                int seg = k < 3 ? SegTorso : k < 5 ? SegSkirt : k == 5 ? SegLegNU : SegLegFU;
                var sg = _segs[seg];
                float age = Mathf.Repeat(_t * (0.45f + 0.08f * k) + k * 0.37f, 1f);
                Vector2 root = Vector2.Lerp(sg.a, sg.b, 0.25f + 0.17f * (k % 4)) + new Vector2(Mathf.Sin(k * 2.3f) * 0.08f * _s, 0f);
                float L = (0.32f + 0.06f * (k % 3)) * _s * _size;
                _pts.Clear();
                for (int j = 0; j <= 6; j++)
                {
                    float q = j / 6f;
                    Vector2 pt = root + Vector2.up * (L * (q + age * 0.8f)) + new Vector2(Mathf.Sin(_t * 3.1f + k + q * 5f) * 0.04f * _s, 0f);
                    _pts.Add(K(pt));
                }
                float near = Mathf.Clamp01((Vector2.Distance(_pts[_pts.Count - 1], face) - 0.12f * _s) / (0.18f * _s));
                float env = Mathf.Sin(age * Mathf.PI) * near;
                AkariInk.Strap(_front, _pts, 0.011f * _s, 0.002f * _s, 0.4f, main.WithA(0f), Color.Lerp(main, hi, 0.4f).WithA(a * env));
            }
        }

        /// <summary>
        /// The ring round her (II on), tilted, its far half drawn behind her and its near half in front, so she stands inside it. II: a thin ring
        /// of light with blade petals riding it. III: a thorned blood ring, an ink band between two lit edges, thorns turning outward. The Requiem: a
        /// second ring turning the other way, and spider lilies blooming round the first at the ritual pose. A shift drops it onto her from above.
        /// </summary>
        void DrawRing(Vector2 hips, Vector2 chest, Color main, Color hi, Color dark, int p)
        {
            float a = _vis * _ring;
            if (a <= 0.003f) return;
            float drop = _shiftT >= 0f && _shiftTo >= 1 ? KMath.Apply(Ease.OutBack, Mathf.Clamp01((_shiftT - 0.25f) / 0.6f)) : 1f;
            a *= Mathf.Clamp01(0.2f + drop * 1.6f);
            Vector2 C = K(Vector2.Lerp(hips, chest, 0.3f)) + Vector2.up * ((1f - drop) * 0.9f * _s);
            float R = (p == 1 ? 0.72f : p == 2 ? 0.9f : 1.02f) * _s * Mathf.Lerp(2.2f, 1f, drop) * _size * (1f - 0.1f * _pull + 0.18f * _flare);
            float tilt = (p == 1 ? 9f : 14f) * _face;
            float spin = _t * (p == 1 ? 60f : p == 2 ? 95f : 140f);
            float glow = Mathf.Min(1.4f, _bright) * (0.75f + 0.35f * Beat(_t));
            Orbit(C, R, 0.25f, tilt, spin, p, main, hi, dark, a, glow, true);
            if (p >= 3) Orbit(C + Vector2.up * (0.18f * _s), R * 0.82f, 0.3f, -tilt * 1.8f, -spin * 1.3f, p, main, hi, dark, a * 0.75f, glow, false);
        }

        static Vector2 Orb(Vector2 c, float r, float sq, float tiltDeg, float thDeg)
        {
            float th = thDeg * Mathf.Deg2Rad, tl = tiltDeg * Mathf.Deg2Rad;
            float x = Mathf.Cos(th) * r, y = Mathf.Sin(th) * r * sq;
            float ct = Mathf.Cos(tl), st = Mathf.Sin(tl);
            return c + new Vector2(x * ct - y * st, x * st + y * ct);
        }

        void Orbit(Vector2 C, float R, float sq, float tilt, float spin, int p, Color main, Color hi, Color dark, float a, float glow, bool primary)
        {
            // the band: its far half (sin > 0) behind her, its near half in front
            for (int half = 0; half < 2; half++)
            {
                Ribbon ink = half == 0 ? _ringBackInk : _frontInk, edge = half == 0 ? _ringBackEdge : _front;
                float near = half == 0 ? 0.5f : 1f;
                _pts.Clear();
                for (int i = 0; i <= 30; i++) _pts.Add(Orb(C, R, sq, tilt, half * 180f + 180f * i / 30f));
                if (p == 1)
                    AkariInk.Line(edge, _pts, 0.006f * _s, main.WithA(0.75f * near * glow * a), main.WithA(0.75f * near * glow * a));
                else
                {
                    float bw = 0.028f * _s;
                    Color band = Color.Lerp(AkariInk.Ink, dark, 0.45f).WithA((half == 0 ? 0.6f : 0.82f) * a);
                    AkariInk.Line(ink, _pts, bw, band, band);
                    AkariInk.Outline(edge, _pts, bw, bw, 0f, 0.0045f * _s, main.WithA(0.85f * near * glow * a), main.WithA(0.85f * near * glow * a));
                }
            }
            // what rides it: II blade petals, III thorns turned outward and a few blades between them
            int thorns = p >= 2 ? (primary ? 14 : 10) : 0, blades = p == 1 ? 8 : primary ? 5 : 0;
            for (int k = 0; k < thorns; k++)
            {
                float th = spin + k * 360f / thorns;
                bool front = Mathf.Sin(th * Mathf.Deg2Rad) < 0f;
                Vector2 at = Orb(C, R, sq, tilt, th);
                Vector2 rad = at - C;
                rad = rad.sqrMagnitude > 1e-8f ? rad.normalized : Vector2.up;
                float len = (k % 2 == 0 ? 0.19f : 0.11f) * _s * (1f + 0.5f * _flare);
                float fa = (front ? 1f : 0.6f) * a;
                AkariInk.Shard(front ? _frontInk : _ringBackInk, at + rad * (len * 0.35f), rad, len, 0.05f * _s, dark.WithA(fa), AkariInk.Ink.WithA(fa), AkariInk.Ink.WithA(fa));
                AkariInk.Shard(front ? _front : _ringBackEdge, at + rad * (len * 0.72f), rad, len * 0.4f, 0.016f * _s, Color.Lerp(hi, Color.white, 0.4f).WithA(fa * glow),
                    main.WithA(fa * glow), main.WithA(0f));
            }
            for (int k = 0; k < blades; k++)
            {
                float th = spin * 1.6f + k * 360f / blades + 20f;
                bool front = Mathf.Sin(th * Mathf.Deg2Rad) < 0f;
                Vector2 at = Orb(C, R, sq, tilt, th), ahead = Orb(C, R, sq, tilt, th + 4f);
                float fa = (front ? 0.95f : 0.45f) * a;
                Color tip = Color.Lerp(hi, Color.white, 0.35f);
                AkariInk.Shard(front ? _frontInk : _ringBackInk, at, ahead - at, 0.15f * _s, 0.045f * _s, tip.WithA(fa), (front ? main : dark).WithA(fa), dark.WithA(fa));
            }
            if (primary && p >= 3) Lilies(C, R, sq, tilt, spin, main, hi);
        }

        /// <summary>The Requiem's spider lilies round the ring: they unfold after the ritual pull and fall as petals when it ends.</summary>
        void Lilies(Vector2 C, float R, float sq, float tilt, float spin, Color main, Color hi)
        {
            float open = _haloOn ? KMath.Apply(Ease.OutCubic, _halo) : _haloFall >= 0f ? 1f - KMath.Apply(Ease.InQuad, Mathf.Clamp01(_haloFall)) : 0f;
            if (open <= 0.01f) return;
            float fade = _haloFall >= 0f ? 1f - Mathf.Clamp01(_haloFall) : 1f;
            var v = Vfx.I;
            bool drop = _haloFall >= 0f && !_haloPetals && v != null;
            for (int k = 0; k < 6; k++)
            {
                float th = spin * 0.4f + k * 60f + 30f;
                bool front = Mathf.Sin(th * Mathf.Deg2Rad) < 0f;
                Vector2 c = Orb(C, R, sq, tilt, th);
                float fa = (front ? 1f : 0.7f) * _alive * fade;
                AkariInk.SpiderLily(front ? _frontInk : _ringBackInk, front ? _front : _ringBackEdge, c, 0.42f * _s, open, 8f * Mathf.Sin(_t * 0.9f + k),
                    AkariInk.Ink.WithA(0.94f * fa), main.WithA(0.9f * fa), Color.Lerp(hi, Color.white, 0.4f).WithA(fa), _tmp);
                if (drop)
                    for (int i = 0; i < 3; i++)
                        v.Petal(c + Random.insideUnitCircle * 0.15f, new Vector2(Random.Range(-0.3f, 0.3f), Random.Range(-0.5f, -0.15f)), 0.05f, 1.5f);
            }
            if (drop) _haloPetals = true;
        }

        /// <summary>
        /// III on: a great sigil circle standing behind her whole body, boots to crown inside it: two thin lit circles with an ink band between,
        /// ticks, a dashed ring turning the other way, thorns pointing in at her; it beats with the abyss. A shift opens it out of her.
        /// </summary>
        void DrawSigil(Vector2 feet, Vector2 head, Color main, Color hi, int p)
        {
            float open = _sigil * (_shiftT >= 0f && _shiftTo >= 2 ? KMath.Apply(Ease.OutBack, Mathf.Clamp01((_shiftT - 0.3f) / 0.7f)) : 1f);
            float a = _vis * Mathf.Clamp01(open) * (p >= 3 ? 0.7f + 0.3f * Halo : 0.6f);
            if (a <= 0.003f || open <= 0.01f) return;
            float beat = Beat(_t);
            float glow = Mathf.Min(1.4f, _bright) * (0.7f + 0.5f * beat);
            Vector2 floor = new(feet.x, _groundY);
            Vector2 C = K(Vector2.Lerp(floor, head, 0.52f));
            float R = (Vector2.Distance(floor, head) * 0.6f + 0.1f * _s) * open * (p >= 3 ? 1.1f : 1f) * (1f + 0.05f * _flare) * _size;
            if (R <= 0.01f) return;
            Color lit = main.WithA(0.6f * a * glow);
            CircleBand(_ringBackInk, C, R * 0.9f, R, AkariInk.Ink.WithA(0.42f * a));
            CircleBand(_ringBackEdge, C, R, R + 0.009f * _s, lit);
            CircleBand(_ringBackEdge, C, R * 0.9f - 0.006f * _s, R * 0.9f, lit.WithA(lit.a * 0.7f));
            float turn = _t * 12f;
            for (int k = 0; k < 36; k++)
            {
                Vector2 d = KMath.Dir(turn + k * 10f);
                float r1 = k % 3 == 0 ? 0.985f : 0.945f;
                AkariInk.Segment(_ringBackEdge, C + d * (R * 0.91f), C + d * (R * r1), 0.0035f * _s, lit, lit);
            }
            AkariInk.DashedRing(_ringBackEdge, C, R * 0.8f, R * 0.8f, 0.006f * _s, main.WithA(0.45f * a * glow), 24, 0.5f, -turn * 2.5f);
            for (int k = 0; k < 8; k++)
            {
                Vector2 d = KMath.Dir(-turn * 1.5f + k * 45f);
                float len = (0.2f + 0.06f * beat) * _s;
                AkariInk.Shard(_ringBackInk, C + d * (R * 0.86f - len * 0.4f), -d, len, 0.045f * _s, AkariInk.Ink.WithA(0.85f * a), AkariInk.Ink.WithA(0.7f * a),
                    AkariInk.Ink.WithA(0.7f * a));
                AkariInk.Shard(_ringBackEdge, C + d * (R * 0.86f - len * 0.75f), -d, len * 0.35f, 0.012f * _s, hi.WithA(0.8f * a * glow), main.WithA(0.5f * a * glow),
                    main.WithA(0f));
            }
        }

        /// <summary>A flat circular band from <paramref name="r0"/> to <paramref name="r1"/> (a standing sigil's ring, not a floor ellipse).</summary>
        static void CircleBand(Ribbon rib, Vector2 c, float r0, float r1, Color col)
        {
            if (col.a <= 0.003f || r1 <= 0f) return;
            const int seg = 64;
            rib.Break();
            for (int i = 0; i <= seg; i++)
            {
                Vector2 d = KMath.Dir(i * 360f / seg);
                rib.Add(c + d * r1, c + d * Mathf.Max(0f, r0), col, col);
            }
            rib.Break();
        }

        /// <summary>
        /// III on: the abyss under her. An ink pool spreads round her feet, crimson veins crack out across it and beat like a heart, and four
        /// thorned ink tendrils writhe up out of it beside her and curl in toward her (behind her, so they never cover her or Kage).
        /// </summary>
        void DrawAbyss(Vector2 feet, Color main, Color hi, Color dark, int p)
        {
            float open = _abyss * (_shiftT >= 0f && _shiftTo >= 2 ? KMath.Apply(Ease.OutCubic, Mathf.Clamp01((_shiftT - 0.2f) / 0.5f)) : 1f);
            float a = _alive * (1f - 0.6f * _hide) * open * (_dim > 0f ? 0.5f : 1f);
            if (a <= 0.003f) return;
            Vector2 g = new(feet.x, _groundY + 0.01f);
            float R = (p >= 3 ? 1.3f : 1.05f) * _s * open;
            float beat = Beat(_t);
            AkariInk.Disc(_pool, g, R, R * 0.17f, AkariInk.Ink.WithA(0.72f * a), AkariInk.Ink.WithA(0f), 36);
            AkariInk.Disc(_pool, g, R * 0.6f, R * 0.1f, Color.Lerp(AkariInk.Ink, dark, 0.5f).WithA(0.5f * a), AkariInk.Ink.WithA(0f), 28);
            // the veins: jagged cracks across the pool, lit by the beat from the centre out
            for (int k = 0; k < 9; k++)
            {
                float ang = (k * 40f + 13f * Mathf.Sin(k * 2.1f)) * Mathf.Deg2Rad;
                float reach = R * (0.8f + 0.3f * Hash(k, 9));
                _pts.Clear();
                for (int i = 0; i <= 6; i++)
                {
                    float q = i / 6f;
                    float rr = Mathf.Lerp(0.18f * R, reach, q);
                    float jit = (Hash(k, i) - 0.5f) * 0.14f * R * q;
                    float aa = ang + jit / Mathf.Max(0.1f, rr);
                    _pts.Add(g + new Vector2(Mathf.Cos(aa) * rr, Mathf.Sin(aa) * rr * 0.17f));
                }
                Color c0 = Color.Lerp(main, hi, beat * 0.5f).WithA((0.35f + 0.65f * beat) * a), c1 = main.WithA(0.15f * a);
                AkariInk.Strap(_veins, _pts, 0.008f * _s * (1f + 0.6f * beat), 0.002f * _s, 0f, c0, c1);
            }
            // the tendrils: two behind her back, two on her far side of the front, writhing up and curling in
            for (int k = 0; k < 4; k++)
            {
                float side = k % 2 == 0 ? -_face : _face;
                float x0 = feet.x + side * (k < 2 ? 0.62f : 0.95f) * _s * open;
                float H = (k < 2 ? 0.66f : 0.9f) * _s * open * (1f + 0.25f * _flare + 0.15f * _pulse) * (0.88f + 0.12f * Mathf.Sin(_t * 1.3f + k * 2f));
                if (H < 0.03f) continue;
                _pts.Clear();
                for (int i = 0; i <= 12; i++)
                {
                    float q = i / 12f;
                    float curl = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.6f, 1f, q));
                    float x = x0 + side * 0.12f * q * q * _s + Mathf.Sin(_t * 2.4f + k * 1.9f + q * 5.5f) * 0.07f * q * _s - side * curl * 0.22f * _s;
                    float y = g.y + H * q - curl * curl * 0.06f * _s;
                    _pts.Add(new Vector2(x, y));
                }
                float w = 0.05f * _s;
                AkariInk.Strap(_ringBackInk, _pts, w, w * 0.06f, 0.2f, AkariInk.Ink.WithA(0.95f * a), AkariInk.Ink.WithA(0.9f * a));
                AkariInk.Outline(_ringBackEdge, _pts, w, w * 0.06f, 0.2f, 0.004f * _s, dark.WithA(0.3f * a), main.WithA((0.55f + 0.4f * beat) * a));
                for (int i = 3; i < 11; i += 3)
                {
                    Vector2 at = _pts[i], along = _pts[i + 1] - _pts[i - 1];
                    Vector2 n = new Vector2(-along.y, along.x).normalized * (i % 2 == 0 ? 1f : -1f);
                    AkariInk.Shard(_ringBackInk, at + n * (w * 0.8f), n + along.normalized * 0.6f, 0.07f * _s, 0.022f * _s, AkariInk.Ink.WithA(a), AkariInk.Ink.WithA(a), AkariInk.Ink.WithA(a));
                }
            }
        }

        /// <summary>A fixed 0..1 number for (k, i): the veins' shape, the same every frame.</summary>
        static float Hash(int k, int i)
        {
            float x = Mathf.Sin(k * 127.1f + i * 311.7f) * 43758.5453f;
            return x - Mathf.Floor(x);
        }

        /// <summary>III: a small cluster of pale petals turning slowly at her feet (the real Akari's mark; the copies have none).</summary>
        void DrawFeetPetals(Vector2 feet, Color hi)
        {
            float a = _alive * (1f - 0.7f * _hide);
            if (a <= 0.003f) return;
            Color pale = Color.Lerp(hi, Vfx.AkariIvory, 0.45f);
            for (int i = 0; i < 7; i++)
            {
                float th = _t * (0.5f + 0.07f * i) + i * 0.9f;
                Vector2 at = new(feet.x + Mathf.Cos(th) * (0.32f + 0.05f * (i % 3)) * _s, _groundY + (0.03f + 0.1f * Mathf.Abs(Mathf.Sin(_t * 1.1f + i * 1.7f))) * _s);
                AkariInk.Shard(_feet, at, KMath.Dir(th * 57f + i * 40f), 0.075f * _s, 0.028f * _s, pale.WithA(0.9f * a), pale.WithA(0.75f * a), hi.WithA(0.5f * a));
            }
        }

        /// <summary>
        /// Her eyes in the last two phases (<see cref="Anger"/>), drawn over her painted eye: a dark brow pressing down toward her nose, the eye
        /// narrowed to a burning slit with a white-hot core, a glare streak through it, and a trail of its light streaming back from wherever it has
        /// been. It flares through a wind-up (her old white-eye tell) and at each release. The Requiem adds a crimson tear.
        /// </summary>
        void DrawEyes(Color main, int p)
        {
            var eye = Eye();
            float a = _anger * _alive * (1f - _hide);
            if (eye == null || a <= 0.01f || !eye.gameObject.activeInHierarchy) { _eyeCount = 0; return; }
            int eo = eye.sortingOrder;
            if (eo != _builtEyeOrder)
            {
                _builtEyeOrder = eo;
                _eyeInk.renderer.sortingOrder = eo + 1;
                _eyeGlow.renderer.sortingOrder = eo + 2;
            }
            var bb = eye.bounds;
            Vector2 E = bb.center;
            float ew = Mathf.Clamp(bb.size.x, 0.024f * _s, 0.07f * _s);
            Vector2 fwd = new(_face, 0f), up = Vector2.up;
            bool req = p >= 3;
            Color red = Color.Lerp(AkariFight.PhaseEye[p], new Color(1f, 0.06f, 0.22f), 0.55f);
            float hot = a * (0.9f + 0.6f * _pull + 0.7f * _flare + 0.12f * Mathf.Sin(_t * 23f));

            // the brow: a dark wedge over the eye, low at its front end (toward her nose), the shape that reads as a glare
            _pts.Clear();
            Vector2 b0 = E - fwd * (1.05f * ew) + up * (0.95f * ew), b1 = E + fwd * (1.1f * ew) + up * (0.12f * ew);
            for (int i = 0; i <= 6; i++) { float q = i / 6f; _pts.Add(Vector2.Lerp(b0, b1, q) + up * (Mathf.Sin(q * Mathf.PI) * 0.1f * ew)); }
            AkariInk.Strap(_eyeInk, _pts, 0.3f * ew, 0.03f * ew, 0.15f, AkariInk.Ink.WithA(0.9f * a), AkariInk.Ink.WithA(0.88f * a));
            // its lower edge lit by the eye's own glow, so the slant reads on her dark face
            for (int i = 0; i < _pts.Count; i++)
            {
                float q = i / (_pts.Count - 1f);
                _pts[i] -= up * (Mathf.Lerp(0.3f, 0.03f, q) * ew * (1f + 0.15f * Mathf.Sin(q * Mathf.PI)));
            }
            AkariInk.Strap(_eyeGlow, _pts, 0.05f * ew, 0.025f * ew, 0f, red.WithA(0.2f * hot), red.WithA(0.75f * hot));

            // the narrowed eye: a slit sloping down to the front, its lid flat, its core white-hot
            Vector2 c0 = E - fwd * (0.9f * ew) + up * (0.24f * ew), c1 = E + fwd * (0.85f * ew) - up * (0.2f * ew);
            for (int layer = 0; layer < 2; layer++)
            {
                float k = layer == 0 ? 1f : 0.45f;
                Color col = layer == 0 ? red.WithA(hot) : Color.Lerp(red, Color.white, 0.75f).WithA(hot);
                _eyeGlow.Break();
                for (int i = 0; i <= 8; i++)
                {
                    float q = i / 8f;
                    Vector2 mid = Vector2.Lerp(c0, c1, q);
                    float h = Mathf.Pow(SinPos(q * Mathf.PI), 0.7f) * 0.3f * ew * k;
                    _eyeGlow.Add(mid + up * (h * 0.45f), mid - up * h, col, col);
                }
                _eyeGlow.Break();
            }
            Vfx.SoftBlob(_eyeGlow, E, 2.4f * ew, 1.3f * ew, red.WithA(0.45f * hot), 0.1f, 14);

            // the glare: a thin streak through the eye, longest toward her front
            float sl = (4f + 3f * (req ? 1f : 0f) + 4f * _flare + 2f * _pull) * ew;
            GlareArm(E, fwd, sl, 0.12f * ew, red, hot);
            GlareArm(E, -fwd, sl * 0.6f, 0.1f * ew, red, hot);

            // the trail: where the eye has been, streaming back and up like a flame
            for (int i = _eyeTrail.Length - 1; i > 0; i--) _eyeTrail[i] = _eyeTrail[i - 1];
            _eyeTrail[0] = E;
            _eyeCount = Mathf.Min(_eyeCount + 1, _eyeTrail.Length);
            if (_eyeCount >= 3)
            {
                _pts.Clear();
                float flow = (req ? 0.03f : 0.022f) * _s;
                for (int i = 0; i < _eyeCount; i++)
                    _pts.Add(_eyeTrail[i] - fwd * (flow * i) + up * (flow * 0.35f * i + Mathf.Sin(_t * 9f + i * 0.9f) * 0.004f * i * _s));
                AkariInk.Strap(_eyeGlow, _pts, 0.32f * ew, 0.02f * ew, 0f, red.WithA(0.85f * hot), red.WithA(0f));
            }

            // the Requiem: a crimson tear running down from the eye's front corner
            if (req)
            {
                _pts.Clear();
                float run = Mathf.Clamp01(Halo + 0.25f) * 3.2f * ew;
                Vector2 t0 = c1 - up * (0.08f * ew);
                for (int i = 0; i <= 6; i++) { float q = i / 6f; _pts.Add(t0 - up * (run * q) - fwd * (0.25f * ew * q * q)); }
                AkariInk.Strap(_eyeInk, _pts, 0.1f * ew, 0.16f * ew, 0.3f, AkariFight.PhaseDark[3].WithA(0.9f * a), Color.Lerp(AkariInk.Ink, AkariFight.PhaseDark[3], 0.5f).WithA(0.85f * a));
                AkariInk.Strap(_eyeGlow, _pts, 0.03f * ew, 0.05f * ew, 0f, main.WithA(0.6f * a), main.WithA(0.25f * a));
            }
        }

        void GlareArm(Vector2 E, Vector2 dir, float len, float w, Color red, float hot)
        {
            _pts.Clear();
            for (int i = 0; i <= 4; i++) _pts.Add(E + dir * (len * i / 4f));
            AkariInk.Strap(_eyeGlow, _pts, w, 0.002f * _s, 0f, Color.Lerp(red, Color.white, 0.5f).WithA(0.9f * hot), red.WithA(0f));
        }

        /// <summary>A heavy blow in III: a crimson arc jumps from her chest to the fan that strikes.</summary>
        void HeavyArc(Vfx v, Vector2 chest, Color main)
        {
            if (_vis < 0.5f) return;
            Vfx.AkariHands(_arc, out bool far, out bool near);
            Vector2 tip = AkariFight.FanTip(_f, near && !far);
            if ((tip - chest).sqrMagnitude < 0.01f) return;
            v.Bolt(chest, tip, 0.024f * _s, 0.16f, main, AkariInk.Ink, 2.4f, 0.5f, 9, -1f, 1, false, Vfx.Order + 50, 1f, 0.6f);
        }

        /// <summary>Embers off every part of her: one or two a second at first, a stream by the end; none while hidden.</summary>
        void Embers(Vfx v, Color main, Color hi, float dt, int p)
        {
            if (_vis < 0.5f || dt <= 0f) return;
            float rate = (p == 0 ? 2f : p == 1 ? 4f : p == 2 ? 6f : 8f) * (1f + 1.5f * _flare + _pulse) * (_dim > 0f ? 0.2f : 1f);
            _emberAcc += rate * dt;
            while (_emberAcc >= 1f)
            {
                _emberAcc -= 1f;
                if (_ells.Count == 0) break;
                var e = _ells[Random.Range(0, _ells.Count)];
                if (e.rx <= 0.001f) continue;
                Vector2 rim = Random.insideUnitCircle.normalized;
                Vector2 at = e.c + new Vector2(rim.x * e.rx, rim.y * e.ry) * Random.Range(0.7f, 1.05f);
                v.Embers(at, new Vector2(-_face * Random.Range(0.05f, 0.3f), Random.Range(0.35f, 0.8f)) - _vel * 0.1f, Random.value < 0.25f ? hi : main,
                    Random.Range(0.02f, 0.034f), Random.Range(0.7f, 1.2f));
            }
        }

        void Release()
        {
            foreach (var r in _all)
                if (r != null && r.mesh != null) DestroyNow(r.mesh);
            _all = System.Array.Empty<Ribbon>();
            if (_root != null) DestroyNow(_root);
            _root = null;
            _shadow = _pool = _veins = _dreadInk = _ringBackInk = _ringBackEdge = _mantleInk = _mantle = _flame = _flameInk = _feet = _frontInk = _front = _eyeInk = _eyeGlow = null;
        }

        static void DestroyNow(Object o)
        {
            if (Application.isPlaying) Destroy(o);
            else DestroyImmediate(o);
        }

        void OnDestroy() => Release();
    }
}
