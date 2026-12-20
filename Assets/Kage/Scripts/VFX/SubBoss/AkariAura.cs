using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Rising silk, sakura and a turning crown follow the real Akari. The first crescent opens into
    /// a blossom ring, catches fire, then gains a counter-rotating outer ring in Requiem.
    /// The aura reads her move every frame from its authored hit windows: dim at idle, pulled in through a wind-up, flared as a window opens
    /// (a heavy blow in III also throws a crimson arc to the fan that strikes), settling through the recovery. It collapses into her silhouette
    /// when she vanishes (<see cref="Collapse"/>) and grows back where she lands. Drawing only: nothing here touches the fight; nothing is built
    /// without a <see cref="Vfx"/>. <see cref="Step"/> is public so an edit-mode review can drive it frame by frame.
    /// </summary>
    [DefaultExecutionOrder(260)]
    public sealed partial class AkariAura : MonoBehaviour
    {
        static readonly Color VioletInk = KMath.Hex("#10091D"), MaskWine = KMath.Hex("#321634");
        static readonly Color Rose = KMath.Hex("#E91C55"), Pink = KMath.Hex("#FF497C"),
            Sakura = KMath.Hex("#FF98AD"), Pollen = KMath.Hex("#FFDFB2");
        /// <summary>
        /// The dread's darkness (the Requiem, a phase shift): an absolute order over the street (-1250), its props (-1150) and the backdrop
        /// particles (-1100), under every floor mark (<see cref="AkariInk.FloorOrder"/>), so the world goes dark and the warnings stay lit.
        /// </summary>
        public const int DreadOrder = AkariInk.FloorOrder - 9;

        Fighter _f;
        int _phase;
        float _t, _alive, _pull, _flare, _pulse, _hide = 1f, _dim, _ritual, _groundY, _anger, _dread, _ring, _sigil;
        float _turn, _fireTime, _crownDip;
        bool _heavyWindup;
        bool _hasGround;
        // a phase shift's transition (seconds since it began, < 0 none)
        float _shiftT = -1f;
        // the Requiem's lilies: unfolding (0..1) while on, falling (0..1) after
        bool _haloOn;
        float _halo, _haloFall = -1f;
        bool _haloPetals;
        // the move read, and a heavy blow's arc waiting for this frame's drawing
        MoveDef _lastMove;
        int _lastFrame = -1;
        HitWindow _arc;
        // The painted head and the active horn tips set mask clearance.
        MeshRenderer _head, _crown, _buds;
        MeshRenderer _eye;
        bool _eyeLooked;
        readonly Vector2[] _eyeTrail = new Vector2[10];
        int _eyeCount;

        GameObject _root;
        Vfx _builtFor;
        Ribbon _dreadInk, _maskInk, _maskLight, _ringBackInk, _ringBackEdge, _mantleInk, _mantle,
            _sigilInk, _feet, _eyeInk, _eyeGlow;
        Ribbon[] _all = System.Array.Empty<Ribbon>();
        int _builtEyeOrder = int.MinValue;
        readonly List<Vector2> _pts = new(80), _tmp = new(32);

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
            if (phase <= 0)
            {
                a._haloOn = false;
                a._haloFall = a._shiftT = -1f;
                a._dim = a._dread = a._ring = a._anger = a._sigil = a._ritual = 0f;
                a._crownDip = a._flare = a._pull = a._pulse = 0f;
            }
            return a;
        }

        public static AkariAura Of(Fighter f) => f != null ? f.GetComponent<AkariAura>() : null;

        /// <summary>She raises her fans to cast: a short pulse along her back.</summary>
        public static void Pulse(Fighter f, float amount = 1f)
        {
            var a = Of(f);
            if (a != null) a._pulse = Mathf.Max(a._pulse, amount);
        }

        /// <summary>She vanishes or blinks away: the aura is drawn into her silhouette at once and grows back where she stands next.</summary>
        public static void Collapse(Fighter f)
        {
            var a = Of(f);
            if (a == null) return;
            a._hide = 1f;
            a.HideCrests();
            if (a._rainRoot) a._rainRoot.SetActive(false);
        }

        /// <summary>A phase shift into <paramref name="to"/>: the petals surge and the crown flares.</summary>
        public static void Shift(Fighter f, int to)
        {
            var a = Of(f);
            if (a == null) return;
            a._phase = Mathf.Clamp(to, 0, 3);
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
                a._shiftT = 0f;
                a._haloOn = true;
                a._halo = 0f;
                a._haloFall = -1f;
                a._ritual = 0.45f;
                a._dim = 0f;
            }
            else if (a._haloOn)
            {
                a._shiftT = -1f;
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
            BuildCrests();
            // Keep the whole wake below both fighters and every floor warning, even on a cross-up.
            _dreadInk = new Ribbon("AkariAuraDread", _root.transform, MeshKit.Alpha, DreadOrder);
            _sigilInk = new Ribbon("AkariFloorSigil", _root.transform, MeshKit.Alpha, DreadOrder + 1);
            _mantleInk = new Ribbon("AkariMantleInk", _root.transform, MeshKit.Alpha, DreadOrder + 2);
            _mantle = new Ribbon("AkariMantle", _root.transform, v.AddHDR(1.5f), DreadOrder + 3);
            _ringBackInk = new Ribbon("AkariRingBackInk", _root.transform, MeshKit.Alpha, DreadOrder + 4);
            _ringBackEdge = new Ribbon("AkariRingBackEdge", _root.transform, v.AddHDR(2.2f), DreadOrder + 5);
            _maskInk = new Ribbon("AkariMaskInk", _root.transform, MeshKit.Alpha, DreadOrder + 6);
            _maskLight = new Ribbon("AkariMaskLight", _root.transform, v.AddHDR(2f), DreadOrder + 7);
            _feet = new Ribbon("AkariAuraFeet", _root.transform, MeshKit.Alpha, 0);
            _eyeInk = new Ribbon("AkariEyeInk", _root.transform, MeshKit.Alpha, 0);
            _eyeGlow = new Ribbon("AkariEyeGlow", _root.transform, v.AddHDR(3f), 0);
            _all = new[]
            {
                _sigilInk, _dreadInk, _maskInk, _maskLight, _ringBackInk, _ringBackEdge,
                _mantleInk, _mantle, _feet, _eyeInk, _eyeGlow,
            };
            _builtEyeOrder = int.MinValue;
        }

        void Hide()
        {
            if (_root != null && _root.activeSelf) _root.SetActive(false);
        }

        void OnDisable() => Hide();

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
            _feet.renderer.sortingOrder = _f.rig.baseOrder - 6;

            _t += dt;
            bool ko = _f.state == FState.KO || _f.health <= 0f;
            _alive = ko ? Mathf.Max(0f, _alive - dt / 0.6f) : Mathf.Min(1f, _alive + dt / 0.5f);
            bool gone = _f.Vanished || !_f.rig.gameObject.activeInHierarchy || _f.rig.VisibleAlpha <= 0f;
            _hide = gone ? Mathf.Min(1f, _hide + dt / 0.1f) : Mathf.Max(0f, _hide - dt / 0.28f);
            ReadMove(dt);
            // Integrate velocity. Multiplying elapsed time by the current attack strength
            // made the fire jump to a different point in its cycle whenever a window opened.
            float kick = Mathf.Max(_flare, _pulse);
            _turn = Mathf.Repeat(_turn + dt * (38f + 14f * _phase + 105f * kick + 20f * _pull), 360f);
            _fireTime = Mathf.Repeat(_fireTime + dt * (.64f + .38f * kick + .16f * _pull), 1f);
            if (_shiftT >= 0f) { _shiftT += dt; if (_shiftT > 1.4f) _shiftT = -1f; }
            if (_ritual > 0f) _ritual = Mathf.Max(0f, _ritual - dt);
            else if (_haloOn) _halo = Mathf.Min(1f, _halo + dt / 0.8f);
            if (_haloOn && (!_f.IsAttacking || _f.move.id != AkariFight.RequiemId)) Requiem(_f, false);      // the ritual was cut short
            if (_haloFall >= 0f) { _haloFall += dt / 0.45f; if (_haloFall >= 1f) _haloFall = -1f; }
            if (_dim > 0f) _dim = Mathf.Max(0f, _dim - dt);

            // the slow states: her eyes in the last two phases, the ring from II, the floor sigil in IV, the Requiem's dark
            _anger = Mathf.MoveTowards(_anger, _phase >= 2 && !ko ? 1f : 0f, dt / 0.5f);
            _ring = Mathf.MoveTowards(_ring, _phase >= 1 && !ko ? 1f : 0f, dt / 0.6f);
            _sigil = Mathf.MoveTowards(_sigil, _phase == 3 && !ko ? 1f : 0f, dt / 0.7f);
            _dread = Mathf.MoveTowards(_dread, _haloOn && !ko ? 1f : 0f, dt / (_haloOn ? 0.6f : 0.9f));

            Vector2 pos = _f.Pos;
            if (_f.Grounded || !_hasGround) { _groundY = pos.y; _hasGround = true; }
            Blizzard(v, dt);
            Draw(v);
        }

        /// <summary>
        /// The wind-up, release and recovery from the move's authored hit windows: drawn in over the 22 frames before the first window (and half
        /// in between the windows of a string), flared as each window opens, settling after the last.
        /// </summary>
        void ReadMove(float dt)
        {
            float goal = 0f;
            bool open = false;
            _heavyWindup = false;
            var f = _f;
            if (f.IsAttacking && f.move.hits.Count > 0)
            {
                var m = f.move;
                int fr = f.moveFrame, first = int.MaxValue, last = int.MinValue;
                foreach (var w in m.hits)
                {
                    first = Mathf.Min(first, w.from);
                    last = Mathf.Max(last, w.to);
                    if (fr < w.from && (w.heavy || w.knockdown)) _heavyWindup = true;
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
            // Let the fan take the brightest value during contact, while the body still flares.
            _crownDip = Mathf.MoveTowards(_crownDip, open ? 1f : 0f, dt * (open ? 30f : 12f));
        }

        bool _foundLayers;

        void FindLayers()
        {
            if (_foundLayers) return;
            _foundLayers = true;
            foreach (var layer in _f.rig.Renderers)
            {
                if (layer == null) continue;
                switch (layer.name)
                {
                    case "Head": _head = layer; break;
                    case AkariPartSet.Crown: _crown = layer; break;
                    case AkariPartSet.BudCrown: _buds = layer; break;
                }
            }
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
        float _s, _face, _rear, _vis, _collapse;
        Vector2 _c;

        /// <summary>A heartbeat, lub-dub, about 50 a minute: 0 between beats, 1 at the first.</summary>
        static float Beat(float t)
        {
            float x = Mathf.Repeat(t * 0.85f, 1f);
            float d0 = (x - 0.04f) / 0.05f, d1 = (x - 0.22f) / 0.05f;
            return Mathf.Exp(-d0 * d0) + 0.6f * Mathf.Exp(-d1 * d1);
        }

        /// <summary>A sine that never goes below 0 (sin(π) is a tiny negative float, and a fractional power of it is NaN).</summary>
        static float SinPos(float x) => Mathf.Max(0f, Mathf.Sin(x));

        void Draw(Vfx v)
        {
            HideCrests();
            foreach (var r in _all) r.Begin();
            int p = _phase;
            Color main = AkariFight.PhaseBase[p], hi = AkariFight.PhaseHigh[p];
            _s = _f.Character != null ? Mathf.Max(0.6f, _f.Character.bodyScale) / 1.4f : 1f;
            _face = _f.facing >= 0f ? 1f : -1f;
            var rig = _f.rig;
            Vector2 feet = _f.Pos, hips = rig.World(B.Hips, Vector2.zero), chest = rig.World(B.Chest, Vector2.zero);
            _rear = _f.opponent != null && _f.opponent.Pos.x != feet.x ? Mathf.Sign(feet.x - _f.opponent.Pos.x) : -_face;
            _c = (hips + chest) * 0.5f;
            FindLayers();
            Vector2 head = rig.World(B.Head, Vector2.zero);
            head.y = _head != null ? _head.bounds.max.y : head.y + .25f * _s;
            var horns = p == 0 ? _buds : _crown;
            if (horns != null && horns.enabled && horns.gameObject.activeInHierarchy)
            {
                head.x = horns.bounds.center.x;
                head.y = Mathf.Max(head.y, horns.bounds.max.y);
            }
            float height = Mathf.Max(head.y - feet.y, 1.6f * _s);
            float surge = _shiftT < 0f ? 0f : 1f - Mathf.InverseLerp(.65f, 1.2f, _shiftT);
            float burst = Mathf.Clamp01(Mathf.Max(Mathf.Max(surge, _pulse), Mathf.Max(_pull * 1.1f, _flare * 1.65f)));
            float dim = KMath.Smooth01(Mathf.Clamp01(_dim / .22f));
            _vis = _alive * (1f - _hide) * (1f - .6f * dim);
            _collapse = Mathf.Lerp(1f, 0.14f, _hide);

            bool rain = _f.IsAttacking && _f.move == AkariFight.Requiem && _f.health > 0f && _vis > .003f;
            if (rain)
            {
                Vector2 halo = _head != null ? (Vector2)_head.bounds.center + Vector2.up * .12f : head - Vector2.up * .28f;
                DrawRain(v, halo);
            }
            else if (_rainRoot != null && _rainRoot.activeSelf) _rainRoot.SetActive(false);
            if (!rain && _dread > 0.01f) AkariInk.Veil(_dreadInk, _c, 1.5f * _s, AkariInk.Ink.WithA(0.66f * _dread * _alive));
            if (!rain && _vis > .003f)
            {
                Vector2 centre = _head != null
                    ? (Vector2)_head.bounds.center + Vector2.up * (.13f * _s)
                    : head - Vector2.up * (.23f * _s);
                if (p == 3 && _f.Grounded) DrawSigil(feet, height, burst);
                if (p >= 2 && burst > 0f) DrawTendrils(feet, burst, main);
                // Give the eye the mask's space until its wings have shed their petals.
                float sun = 0f;
                if (_f.IsAttacking && _f.move == AkariFight.BloodSunRitual)
                {
                    int age = _f.moveFrame - AkariFight.RequiemSun;
                    sun = Mathf.InverseLerp(-3f, 10f, age) * Mathf.InverseLerp(82f, 62f, age);
                }
                if (p >= 1 && !Dimmed) DrawMask(centre, height, surge, sun);
                if (_shiftT >= 0f && p >= 1) DrawShiftBloom();
                DrawPetalWake(feet, centre, burst);
                DrawCrown(centre, burst, sun);
                if (_haloOn || _haloFall >= 0f)
                {
                    float spin = _t * 140f;
                    float unfold = _haloOn ? KMath.Smooth01(1f - _ritual / .45f) : 1f - KMath.Smooth01(_haloFall);
                    float r = 1.15f * _s * _collapse * Mathf.Lerp(.65f, 1f, unfold);
                    Color dark = AkariFight.PhaseDark[3];
                    RitualOrbit(_c, r, .28f, -14f, spin, main, hi, dark, _vis * unfold, true);
                    RitualOrbit(_c + Vector2.up * (.18f * _s), r * .82f, .3f, 25f, -spin * 1.3f, main, hi, dark, _vis * unfold * .75f, false);
                }
            }
            if (p >= 2 && _vis > .003f && AkariDirector.Peek(_f)?.Clones.Count > 0) DrawFeetPetals(feet, hi);
            if (p >= 2 && !Dimmed) DrawEyes(main, p);
            else _eyeCount = 0;
            if (_arc != null) { HeavyArc(v, chest, main); _arc = null; }
            foreach (var r in _all) r.End();
        }

        // Two fans of silk unfold behind the crossed arms. Their roots dissolve first,
        // leaving a moving tip and detached petal as the phase push takes over.
        void DrawShiftBloom()
        {
            bool ritual = _phase == 3;
            int blades = 3 + _phase;
            float scale = _s * _collapse;
            float time = _shiftT / (ritual ? .98f : 1.32f);
            Color rim = ritual ? Pollen : Sakura;
            Color ink = _phase == 1 ? MaskWine : VioletInk;
            for (int i = 0; i < blades; i++)
            {
                float lane = i / (blades - 1f);
                float age = Mathf.InverseLerp(.05f + .13f * lane, .88f + .12f * lane, time);
                if (age <= 0f || age >= 1f) continue;
                float open = KMath.Smooth01(Mathf.Clamp01(age / .41f));
                float shed = KMath.Apply(Ease.OutQuad, Mathf.InverseLerp(.49f, 1f, age));
                float width = (.18f - .05f * lane) * scale * open * (1f - shed);
                float alpha = _vis * open * (1f - shed * shed);
                float angle = Mathf.Lerp(77f, 54f - 82f * lane, open) + 12f * shed;
                float length = (1.38f + .23f * _phase - .43f * lane + .14f * Mathf.Sin(i * 2f)) * scale;
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector2 d = KMath.Dir(angle);
                    d.x *= side;
                    Vector2 n = new(-side * d.y, side * d.x);
                    _mantleInk.Break();
                    _mantle.Break();
                    _pts.Clear();
                    for (int j = 0; j <= 20; j++)
                    {
                        float t = j / 20f;
                        float q = Mathf.Lerp(shed, 1f, t);
                        float curl = q * (.24f * Mathf.Sin(4.8f * q - 2.7f * age) + .42f * q * q);
                        Vector2 p = _c + length * open * (d * q + n * curl);
                        float w = width * SinPos(t * Mathf.PI) * (.44f + 1.36f * t);
                        float notch = _phase == 1 ? 0f : Mathf.Clamp01(1f - 13f * Mathf.Abs(t - .75f));
                        Vector2 outer = p + n * w, inner = p - n * (w * (1f - .86f * notch));
                        _mantleInk.Add(outer, inner, Rose.WithA(.85f * alpha), ink.WithA(.94f * alpha));
                        _mantle.Add(outer, inner, Pink.WithA(.42f * alpha), Pink.WithA(0f));
                        _pts.Add(outer);
                    }
                    AkariInk.Strap(_mantle, _pts, .004f * scale, .012f * scale, 1f, Pink.WithA(0f), rim.WithA(alpha));
                    Vector2 tip = _pts[20];
                    if (shed > 0f)
                    {
                        Vector2 drift = (d * .45f + n * (.18f - shed * .47f)) * (shed * scale);
                        Petal(tip + drift, KMath.Rot(d, side * shed * 155f), .18f * scale, .67f, alpha * Mathf.Clamp01(shed * 5f));
                    }
                    if (ritual)
                        AkariInk.Shard(_mantle, tip, d, .22f * scale, .053f * scale, Pink.WithA(0f), Pollen.WithA(alpha), Rose.WithA(0f));
                }
            }
        }

        // The light extends past her skirt and hair even in guard. The wind that drives the
        // train carries the petals, all sampled in pose space so a blink leaves nothing behind.
        void DrawPetalWake(Vector2 feet, Vector2 crown, float burst)
        {
            float a = _vis * (.86f + .14f * burst);
            float scale = _s * _collapse;
            Vector2 wind = Vector2.ClampMagnitude(_f.rig.wind.At(_t, feet.x) + _f.rig.ActiveGust, 5f);
            float reach = (.78f + .10f * _phase - .12f * _pull + .27f * _flare + .12f * burst) * scale;
            Color glow = AkariFight.PhaseBase[_phase];
            Vector2 heart = Vector2.Lerp(_c, crown, .13f);
            float depth = Mathf.Clamp(heart.y - feet.y + .08f * scale, .5f * scale, 1.48f * scale);
            Vfx.SoftBlob(_mantle, heart, reach * 1.23f, depth, glow.WithA((.26f + .11f * burst) * a), .04f, 28);
            Vfx.SoftBlob(_mantle, crown, .91f * reach, .82f * scale, Rose.WithA(.22f * a), 0f, 24);
            if (_f.Grounded)
            {
                Vector2 ground = new(feet.x, _groundY + .01f * scale);
                Vfx.SoftBlob(_mantle, ground, 1.18f * reach, .12f * scale, Rose.WithA(.52f * a), .12f, 24);
                Vfx.SoftBlob(_mantle, ground, .74f * reach, .034f * scale, Sakura.WithA(.62f * a), .14f, 24);
            }

            for (int side = -1; side <= 1; side += 2)
                DrawSilk(feet, crown, side, reach, burst, a);

            int count = 20 + 5 * _phase;
            for (int i = 0; i < count; i++)
            {
                float t = Mathf.Repeat(_t * (.29f + .047f * (i % 4)) + .618034f * i, 1f);
                float roll = i * 2.4f + t * 8.4f;
                float fade = Mathf.Clamp01(1.8f * SinPos(t * Mathf.PI));
                float side = (i & 1) == 0 ? 1f : -1f;
                float spread = .52f + .18f * (i % 3) + .23f * Mathf.Sin(roll);
                Vector2 at = Vector2.Lerp(feet, crown + Vector2.up * (.45f * scale), t)
                    + Vector2.right * (side * spread * reach) + wind * (.09f * t * scale);
                float size = (.074f + .016f * (i % 4)) * scale * (1f + .32f * burst);
                if (i % 3 == 1)
                {
                    float len = size * (.55f + .36f * Mathf.Sin(roll * 2f));
                    AkariInk.Shard(_mantle, at, Vector2.up, len, .32f * len, Pink.WithA(0f),
                        Pollen.WithA(fade * a), glow.WithA(0f));
                }
                else Petal(at, KMath.Dir(roll * 62f), size, .2f + .37f * Mathf.Abs(Mathf.Cos(roll)), a * fade);
            }
        }

        // Rising, split tongues of silk. The dark fold keeps its edge over a lit backdrop.
        // A ripple travels up each strand, then a petal detaches from its tip.
        void DrawSilk(Vector2 feet, Vector2 crown, int side, float reach, float burst, float a)
        {
            float scale = _s * _collapse;
            Color body = _phase < 2 ? AkariInk.Plum : VioletInk;
            Color rim = _phase == 0 ? Sakura : _phase == 3 ? Pollen : Pink;
            Color light = AkariFight.PhaseBase[_phase];
            float fan = side == _rear ? 1.13f : .83f;
            for (int i = 0; i < 3 + _phase; i++)
            {
                float age = Mathf.Repeat(_t * (.71f + .08f * (i % 3)) + .382f * i + .16f * side, 1f);
                float life = SinPos(Mathf.PI * age);
                float alpha = a * life;
                float root = i % 3 * .24f + age * .15f;
                float length = (.32f + .10f * life + .08f * burst) * (i >= 3 ? .74f : 1f);
                float width = scale * (.062f + .018f * _phase + .055f * burst) * life;
                _mantleInk.Break();
                _mantle.Break();
                _pts.Clear();
                for (int j = 0; j <= 20; j++)
                {
                    float q = j * .05f, h = root + q * length;
                    Vector2 spine = h < .5f ? Vector2.Lerp(feet, _c, h * 2f) : Vector2.LerpUnclamped(_c, crown, 2f * h - 1f);
                    float wave = Mathf.Sin(7f * q - 5f * age + i * 2.1f + side);
                    float x = (.11f + .83f * q + .18f * wave * q + .1f * life) * fan;
                    Vector2 at = spine + Vector2.right * (side * reach * x);
                    Vector2 fold = Vector2.right * (side * width * SinPos(q * Mathf.PI) * (1.3f - .74f * q));
                    float fade = alpha * Mathf.Clamp01(q * 4f);
                    _mantleInk.Add(at - fold, at + fold, body.WithA((.32f + .53f * _anger) * fade), Rose.WithA(.74f * fade));
                    _mantle.Add(at - fold, at + fold, light.WithA(0f), rim.WithA(.51f * fade));
                    _pts.Add(at + fold);
                }
                AkariInk.Strap(_mantle, _pts, .011f * scale, 0f, 2.3f, light.WithA(0f), Sakura.WithA(alpha));
                if (age > .45f)
                {
                    Vector2 dir = (_pts[20] - _pts[18]).normalized;
                    Vector2 tip = _pts[20] + dir * ((age - .45f) * .45f * scale);
                    Petal(tip, dir, .14f * scale, .46f, alpha * Mathf.Clamp01((age - .45f) * 6f));
                }
            }
        }

        // A petal folds along a darker vein and has two round lobes with a nick between them.
        void Petal(Vector2 at, Vector2 dir, float length, float width, float alpha)
        {
            Vector2 d = dir * length, n = new Vector2(-d.y, d.x) * width;
            Vector2 basePt = at - d * .5f, notch = at + d * .32f;
            Color root = Rose.WithA(.84f * alpha), outer = Sakura.WithA(alpha);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector2 edge = at + n * (.5f * side), tip = at + d * .5f + n * (.28f * side);
                Color body = (side < 0 ? Pink : Sakura).WithA(alpha);
                _mantleInk.AddTriangle(basePt, edge, notch, root, body, body);
                _mantleInk.AddTriangle(edge, tip, notch, body, outer, body);
            }
            Vfx.SoftBlob(_mantle, at, length, length, Pink.WithA(.21f * alpha), 0f, 8);
        }

        void Blossom(Vector2 at, float radius, float twist, float alpha)
        {
            for (int j = 0; j < 5; j++)
            {
                Vector2 dir = KMath.Dir(twist + 72f * j);
                Petal(at + dir * (.49f * radius), dir, radius, .84f, alpha);
            }
            AkariInk.Disc(_mantleInk, at, radius * .16f, radius * .16f, Pollen.WithA(alpha), Rose.WithA(alpha), 8);
        }

        void Star(Vector2 at, float length, float width, float a)
        {
            Vfx.SoftBlob(_ringBackEdge, at, length * 1.3f, length * 1.3f, Rose.WithA(.12f * a), 0f);
            Vfx.SoftBlob(_ringBackEdge, at, length * .46f, length * .46f, Pink.WithA(.37f * a), 0f);
            for (int i = 0; i < 4; i++)
            {
                Vector2 d = KMath.Dir(90f * i), n = new(-d.y, d.x);
                // Concave arms with a pale inner glint. The vertical ray is longest.
                float ray = length * (i % 2 == 0 ? width : 1f);
                _ringBackEdge.Break();
                for (int j = 0; j <= 8; j++)
                {
                    float t = j / 8f;
                    float w = .12f * length * (1f - t) * (1f - t);
                    Color c = Color.Lerp(Sakura, Rose, t).WithA(a * (1f - t * .75f));
                    Vector2 p = at + d * (ray * t);
                    _ringBackEdge.Add(p + n * w, p - n * w, c, c);
                }
            }
        }

        // The crown stays circular in screen space. Only its centre follows the paint.
        // The flowers and their trailing arcs keep turning through changes of facing.
        void DrawCrown(Vector2 centre, float burst, float sun)
        {
            float a = _vis * (.9f + .1f * burst) * (1f - .3f * _anger * _crownDip) * (1f - .8f * sun);
            float scale = _s * _collapse;
            float breath = Mathf.Sin(2.65f * _t);
            float flicker = 1f + .08f * breath + .38f * burst;
            bool fire = _phase >= 2;
            float r = (.49f + .11f * _ring + .08f * _anger + .012f * breath - .055f * _pull + .07f * _flare) * scale;
            TurnCrests(centre, r, a);
            Star(centre + Vector2.up * r, (fire ? .21f : .14f) * flicker * scale, .6f, a);
            float sweep = Mathf.Lerp(65f, 180f, KMath.Smooth01(_ring));
            for (int side = -1; side <= 1; side += 2)
            {
                _pts.Clear();
                for (int i = 0; i <= 54; i++) _pts.Add(centre + KMath.Dir(90f + side * sweep * i / 54f) * r);
                float w = (.009f + .004f * _ring + .005f * _anger) * scale;
                float end = .52f * _ring;
                AkariInk.Strap(_ringBackInk, _pts, 1.65f * w, w * end, .35f, Rose.WithA(a), MaskWine.WithA(end * a));
                float trim = a * (1 - .58f * _ring);
                Vfx.SoftLine(_ringBackEdge, _pts, .12f * scale, .045f * scale * _ring, Rose.WithA(.21f * trim));
                AkariInk.Strap(_ringBackEdge, _pts, w, w * end, .4f, Sakura.WithA(.79f * trim), Pink.WithA(end * trim));
                if (fire) DrawFire(centre, r, side, sweep, a, burst);
            }

            float orbit = r + .064f * scale;
            int count = 2 + _phase;
            for (int i = 0; i < count; i++)
            {
                float angle = 26f + _turn + i * 360f / count;
                float span = 48f + 14f * _ring + 12f * burst;
                _pts.Clear();
                for (int j = 0; j <= 20; j++)
                {
                    float t = j * .05f;
                    _pts.Add(centre + KMath.Dir(angle - span * t) * Mathf.Lerp(orbit, r, t * t));
                }
                AkariInk.Strap(_ringBackInk, _pts, .019f * scale, 0f, .6f, Rose.WithA(a), MaskWine.WithA(0f));
                AkariInk.Strap(_ringBackEdge, _pts, .011f * scale, 0f, .8f, Pollen.WithA(a), Pink.WithA(.24f * a));
                if (i == 0 || (fire && i == 2))
                    Blossom(_pts[0], (i == 0 ? .105f : .074f) * scale, angle * 2f, a);
                else
                    Star(_pts[0], .096f * flicker * scale, .67f, a);
                if (_phase >= 1)
                    Petal(_pts[8], KMath.Dir(angle + 35f), .09f * scale, .55f, a);
            }

            // Requiem's outer lotus turns against the inner flowers. Each leaf opens
            // on the heartbeat, with a longer pulse when the lilies are in bloom.
            if (_sigil > .005f)
            {
                float beat = Beat(_t);
                float outer = orbit + .088f * scale;
                float alpha = a * _sigil;
                for (int i = 0; i < 12; i++)
                {
                    Vector2 d = KMath.Dir(i * 30f - _turn);
                    Vector2 mid = centre + d * outer;
                    float len = (i % 3 == 0 ? .24f : .12f) * scale * (1f + .32f * beat + .35f * Halo);
                    AkariInk.Shard(_ringBackInk, mid, d, len, len * .5f, Rose.WithA(alpha), VioletInk.WithA(alpha), Pink.WithA(alpha));
                    AkariInk.Shard(_ringBackEdge, mid, d, len * .86f, len * .18f, Pollen.WithA(alpha), Pink.WithA(alpha), Rose.WithA(0f));
                    _pts.Clear();
                    for (int j = 0; j <= 8; j++)
                        _pts.Add(centre + KMath.Rot(d, 3f + 3f * j) * (outer - .048f * scale * SinPos(j * Mathf.PI / 8f)));
                    AkariInk.Line(_ringBackEdge, _pts, .007f * scale, Sakura.WithA(.72f * alpha), Pink.WithA(.33f * alpha));
                }
            }
        }

        // Opposing banks of flame curl up the arc. Tips peel out and fade as the next curl grows.
        void DrawFire(Vector2 centre, float r, int side, float sweep, float a, float burst)
        {
            for (int i = 0; i < 8; i++)
            {
                float age = Mathf.Repeat(_fireTime + i * .38197f + side * .2f, 1f);
                float life = Mathf.Sin(age * Mathf.PI);
                float start = (i + 1.1f - .66f * age) * .105f * sweep;
                float span = Mathf.Min(start, 17f + 16f * life);
                float lift = r * (.08f + .13f * life + .08f * burst) * (i % 2 == 0 ? 1f : .65f);
                _ringBackInk.Break();
                _ringBackEdge.Break();
                float alpha = a * life;
                for (int j = 0; j <= 16; j++)
                {
                    float t = j / 16f;
                    float curl = t * t + .36f * Mathf.Sin(6.28f * t + age * 3f) * Mathf.Sin(t * Mathf.PI);
                    Vector2 radial = KMath.Dir(90f + side * (start - span * t));
                    Vector2 at = centre + radial * (r + lift * curl);
                    // Both edges grow out of the stroke. A notch on the leading edge breaks up the silhouette.
                    float w = r * (.065f + .038f * life) * Mathf.Sin(t * Mathf.PI) * (1f - .68f * t);
                    Vector2 outer = at + radial * (w * (1f + .38f * Mathf.Sin(12f * t + i)));
                    Vector2 inner = at - radial * w;
                    _ringBackInk.Add(inner, outer, Rose.WithA(alpha), Pink.WithA(alpha));
                    _ringBackEdge.Add(inner, outer, Rose.WithA(.24f * alpha), Sakura.WithA(.66f * alpha));
                }
            }
        }

        void DrawSigil(Vector2 feet, float height, float burst)
        {
            float radius = Mathf.Min(.57f * _s, .55f * height) * _sigil * _collapse;
            Vector2 centre = new(feet.x + _rear * .08f * _s, _groundY);
            Color line = Color.Lerp(new Color(.65f, .46f, .75f), AkariFight.PhaseBase[3], burst)
                .WithA(Mathf.Lerp(.25f, .75f, burst) * _vis * _sigil);
            for (int ring = 0; ring < 2; ring++)
            {
                _pts.Clear();
                for (int i = 0; i <= 72; i++) _pts.Add(Orb(centre, radius, .16f, 0f, 5f * i));
                AkariInk.Line(_sigilInk, _pts, .004f, line, line);
                radius *= .74f;
            }
        }

        void DrawTendrils(Vector2 feet, float burst, Color main)
        {
            float knee = Mathf.Min(_f.rig.World(B.LegNL, Vector2.zero).y, _f.rig.World(B.LegFL, Vector2.zero).y);
            float h = Mathf.Min(knee - _groundY - .04f, .5f * _s) * burst;
            if (h <= .01f || !_f.Grounded) return;
            float a = burst * _vis;
            for (int k = 0; k < 4; k++)
            {
                _pts.Clear();
                for (int i = 0; i <= 12; i++)
                {
                    float t = i / 12f;
                    float x = .38f + k * .105f + .08f * t * Mathf.Sin(5f * t + k + _t * 5f);
                    _pts.Add(new Vector2(feet.x + _rear * x * _s, _groundY + h * t * (.55f + .15f * k)));
                }
                AkariInk.Strap(_ringBackInk, _pts, .032f * _s, 0f, .3f, VioletInk.WithA(.86f * a), VioletInk.WithA(.5f * a));
                AkariInk.Outline(_ringBackEdge, _pts, .032f * _s, 0f, .3f, .003f, main.WithA(.24f * a), main.WithA(0f));
            }
        }

        static Vector2 Orb(Vector2 c, float r, float sq, float tiltDeg, float thDeg)
        {
            float th = thDeg * Mathf.Deg2Rad, tl = tiltDeg * Mathf.Deg2Rad;
            float x = Mathf.Cos(th) * r, y = Mathf.Sin(th) * r * sq;
            float ct = Mathf.Cos(tl), st = Mathf.Sin(tl);
            return c + new Vector2(x * ct - y * st, x * st + y * ct);
        }

        void RitualOrbit(Vector2 C, float R, float sq, float tilt, float spin, Color main, Color hi, Color dark, float a, bool primary)
        {
            // The two ornamented rings are reserved for the Requiem ritual.
            for (int half = 0; half < 2; half++)
            {
                Ribbon ink = _ringBackInk, edge = _ringBackEdge;
                float near = half == 0 ? 0.5f : 1f;
                _pts.Clear();
                for (int i = 0; i <= 30; i++) _pts.Add(Orb(C, R, sq, tilt, half * 180f + 180f * i / 30f));
                float bw = 0.028f * _s;
                Color band = Color.Lerp(AkariInk.Ink, dark, 0.45f).WithA((half == 0 ? 0.6f : 0.82f) * a);
                AkariInk.Line(ink, _pts, bw, band, band);
                AkariInk.Outline(edge, _pts, bw, bw, 0f, 0.0045f * _s, main.WithA(0.85f * near * a), main.WithA(0.85f * near * a));
            }
            int thorns = primary ? 14 : 10, blades = primary ? 5 : 0;
            for (int k = 0; k < thorns; k++)
            {
                float th = spin + k * 360f / thorns;
                Vector2 at = Orb(C, R, sq, tilt, th);
                Vector2 rad = at - C;
                rad = rad.sqrMagnitude > 1e-8f ? rad.normalized : Vector2.up;
                float len = (k % 2 == 0 ? 0.19f : 0.11f) * _s * (1f + 0.5f * _flare);
                float fa = (.8f - .2f * Mathf.Sin(th * Mathf.Deg2Rad)) * a;
                AkariInk.Shard(_ringBackInk, at + rad * (len * 0.35f), rad, len, 0.05f * _s, dark.WithA(fa), AkariInk.Ink.WithA(fa), AkariInk.Ink.WithA(fa));
                AkariInk.Shard(_ringBackEdge, at + rad * (len * 0.72f), rad, len * 0.4f, 0.016f * _s, Color.Lerp(hi, Color.white, 0.4f).WithA(fa),
                    main.WithA(fa), main.WithA(0f));
            }
            for (int k = 0; k < blades; k++)
            {
                float th = spin * 1.6f + k * 360f / blades + 20f;
                Vector2 at = Orb(C, R, sq, tilt, th), ahead = Orb(C, R, sq, tilt, th + 4f);
                float near = .5f - .5f * Mathf.Sin(th * Mathf.Deg2Rad);
                float fa = (.45f + .5f * near) * a;
                Color tip = Color.Lerp(hi, Color.white, 0.35f);
                AkariInk.Shard(_ringBackInk, at, ahead - at, 0.15f * _s, 0.045f * _s, tip.WithA(fa), Color.Lerp(dark, main, near).WithA(fa), dark.WithA(fa));
            }
            if (primary) Lilies(C, R, sq, tilt, spin, main, hi);
        }

        /// <summary>The Requiem's spider lilies round the ring: they unfold after the ritual pull and fall as petals when it ends.</summary>
        void Lilies(Vector2 C, float R, float sq, float tilt, float spin, Color main, Color hi)
        {
            float open = KMath.Apply(Ease.OutCubic, _halo);
            if (!_haloOn) open *= 1f - KMath.Apply(Ease.InQuad, Mathf.Clamp01(_haloFall));
            if (open <= 0.01f) return;
            float fade = _haloFall >= 0f ? 1f - Mathf.Clamp01(_haloFall) : 1f;
            var v = Vfx.I;
            bool drop = _haloFall >= 0f && !_haloPetals && v != null;
            for (int k = 0; k < 6; k++)
            {
                float th = spin * 0.4f + k * 60f + 30f;
                Vector2 c = Orb(C, R, sq, tilt, th);
                float fa = (.85f - .15f * Mathf.Sin(th * Mathf.Deg2Rad)) * _vis * fade;
                AkariInk.SpiderLily(_ringBackInk, _ringBackEdge, c, .36f * _s * _collapse, open, 8f * Mathf.Sin(_t * 0.9f + k),
                    AkariInk.Ink.WithA(0.94f * fa), main.WithA(0.9f * fa), Color.Lerp(hi, Color.white, 0.4f).WithA(fa), _tmp);
                float core = .085f * _s * _collapse * open;
                Vfx.SoftBlob(_ringBackEdge, c, core, core, Pink.WithA(.8f * fa), 0f, 10);
                AkariInk.Shard(_ringBackEdge, c, Vector2.up, core, core * .55f, main.WithA(fa), Pollen.WithA(fa), main.WithA(fa));
                if (drop)
                    for (int i = 0; i < 3; i++)
                        v.Petal(c + Random.insideUnitCircle * 0.15f, new Vector2(Random.Range(-0.3f, 0.3f), Random.Range(-0.5f, -0.15f)), 0.05f, 1.5f);
            }
            if (drop) _haloPetals = true;
        }

        // A cast in II still hints at the eyes. The full apparition belongs to III and IV.
        void DrawMask(Vector2 crown, float height, float surge, float sun)
        {
            float release = Mathf.Clamp01(Mathf.Max(_flare, _pulse));
            float wake = Mathf.Max(release, Mathf.Max(surge, Halo));
            float charge = _heavyWindup && _flare <= 0f ? Mathf.Clamp01(_pull * 1.1f) : 0f;
            float reveal = _phase == 1 ? _ring * Mathf.Max(_pull, wake) * .72f
                : _anger * Mathf.Lerp(.58f, 1f, Mathf.Max(charge, wake));
            float a = _vis * reveal * (1f - sun);
            if (a < .01f) return;

            float beat = Beat(_t), breath = Mathf.Sin(_t * 2.8f);
            float size = Mathf.Min(.36f * _s, .22f * height) * _collapse;
            // Keep the mask close to the crown so its horns fit in the normal duel view.
            float clearance = .94f + .14f * _anger + .08f * _sigil;
            Vector2 centre = crown + Vector2.up * ((clearance + .022f * breath) * _s * _collapse);
            bool sculpted = _phase >= 2 && _hannya;
            if (sculpted) RaiseMask(centre, size, a, wake);
            Color ink = VioletInk.WithA(a);
            Color wine = MaskWine.WithA(.8f * a);
            Color rim = Rose.WithA(.48f * a);
            Color hot = Sakura.WithA(.51f * a);
            float gape = .05f + .12f * wake + .025f * beat;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector2 P(float x, float y) => centre + new Vector2(side * x, y) * size;
                if (_phase >= 2)
                {
                    // Two tapered locks peel off each temple, following the turn with a travelling curl.
                    for (int j = 0; j < 2; j++)
                    {
                        _pts.Clear();
                        for (int i = 0; i <= 14; i++)
                        {
                            float t = i / 14f, curl = Mathf.Sin(5.6f * t + _t * 3f + side + j * 1.6f);
                            float spread = (.30f + .14f * j + .15f * wake - .10f * _pull) * Mathf.Sin(t * 2.4f);
                            _pts.Add(P(.38f + spread + .10f * t * curl, .09f + .09f * Mathf.Sin(t * 4f) - t * (.575f - .22f * j)));
                        }
                        float w = size * (.126f - .05f * j);
                        AkariInk.Strap(_maskInk, _pts, w, 0, .86f, ink, ink.WithA(.45f * a));
                        AkariInk.Outline(_maskLight, _pts, w, 0, .86f, .008f * size, rim, rim.WithA(0));
                        Vector2 barb = _pts[6], along = (_pts[7] - _pts[5]).normalized;
                        Vector2 hook = barb + (along * .12f + new Vector2(side * .08f, .03f)) * size;
                        _maskInk.AddTriangle(barb, _pts[4], hook, ink, ink, wine);
                        AkariInk.Segment(_maskLight, _pts[4], hook, .008f * size, rim.WithA(0), rim);
                    }
                    // Keep the curling temple locks and the ritual flowers around the sculpt.
                    if (sculpted) continue;
                    _maskInk.Break();
                    _maskInk.Add(P(0, .29f), P(.31f, .25f), wine, ink);
                    _maskInk.Add(P(0, .15f), P(.61f, .20f), ink, ink);
                    _maskInk.Add(P(0, -.10f), P(.45f, -.12f), ink, ink);
                    _maskInk.Add(P(0, -.23f), P(.28f, -.24f), ink, wine);
                    _maskInk.Add(P(0, -.35f - gape), P(.17f, -.31f - gape), ink.WithA(0), ink.WithA(0));
                    _maskInk.Break();

                    // Curved horn, split cheek and the upper fangs of the grin.
                    _pts.Clear();
                    for (int i = 0; i <= 10; i++)
                    {
                        float t = i * .1f;
                        _pts.Add(P(.31f + (.38f + .09f * wake) * t * (2f - t), .14f + .19f * t + .39f * t * t));
                    }
                    AkariInk.Strap(_maskInk, _pts, .136f * size, 0, .28f, ink, wine);
                    AkariInk.Outline(_maskLight, _pts, .136f * size, 0, .28f, .008f * size, rim.WithA(0), rim);
                    AkariInk.Strap(_maskLight, _pts, .008f * size, 0, .8f, rim.WithA(0), hot);
                    _maskInk.AddTriangle(P(.18f, -.16f), P(.54f, -.06f), P(.29f, -.33f), wine, ink, ink);
                    AkariInk.Segment(_maskLight, P(.16f, -.19f), P(.51f, -.07f), .009f * size, rim, rim.WithA(0));
                    _maskLight.AddTriangle(P(.16f, -.19f), P(.26f, -.16f), P(.17f, -.29f - gape), rim, rim, hot);
                    _maskLight.AddTriangle(P(.055f, -.22f), P(.13f, -.2f), P(.09f, -.27f - gape * .5f), rim, rim, rim.WithA(0));
                }
                float lid = .046f + .037f * wake - .027f * _pull;
                Vector2 eye = P(.245f, .014f);
                Vector2 slant = new(side, .36f);
                AkariInk.Shard(_maskInk, eye, slant, .48f * size, .19f * size, ink.WithA(0), ink, ink);
                AkariInk.Shard(_maskLight, eye, slant, .405f * size, 2f * lid * size, rim, hot, rim);
                AkariInk.Shard(_maskLight, eye, Vector2.up, lid * 2.4f * size, .031f * size, rim, hot, rim);
                AkariInk.Segment(_maskLight, eye, P(.57f + .39f * wake, .014f), .009f * size, hot, rim.WithA(0));
            }
            if (_phase >= 2)
            {
                // The jewel splits into a slit pupil and a fan of five petals unfolds in Requiem.
                Vector2 jewel = centre + Vector2.up * (.18f * size);
                if (_phase == 3)
                {
                    for (int i = -2; i <= 2; i++)
                    {
                        float spread = 14f + 13f * Halo + 3f * breath;
                        Vector2 dir = KMath.Dir(90f + i * spread);
                        float len = (.29f + .28f * Halo + .07f * wake - .06f * Mathf.Abs(i)) * size;
                        Vector2 petal = jewel + dir * (.41f * len + .10f * size);
                        AkariInk.Shard(_maskInk, petal, dir, len, .27f * len, wine, ink, ink);
                        AkariInk.Shard(_maskLight, petal, dir, len, .105f * len, hot, rim, rim.WithA(0));
                    }
                }
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector2 split = Vector2.right * (side * .022f * Halo * size);
                    Vector2 top = jewel + Vector2.up * ((.10f + .06f * Halo) * size);
                    Vector2 bottom = jewel - Vector2.up * ((.07f + .06f * Halo) * size);
                    Vector2 corner = jewel + Vector2.right * (side * (.028f + .1f * Halo) * size);
                    _maskLight.AddTriangle(top, corner, jewel + split, rim, rim, hot);
                    _maskLight.AddTriangle(bottom, corner, jewel + split, rim, rim, hot);
                }
            }
        }

        /// <summary>III: a small cluster of pale petals turning slowly at her feet (the real Akari's mark; the copies have none).</summary>
        void DrawFeetPetals(Vector2 feet, Color hi)
        {
            float a = _vis;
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
            float heat = Mathf.Max(Mathf.Max(_pull, _flare), Mathf.Max(_pulse, Halo));
            float hot = a * (.45f + 1.05f * heat + .09f * Mathf.Sin(_t * 23f));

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
            float sl = (2f + (req ? 5f : 3f) * heat + 4f * _flare + 2f * _pull) * ew;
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

        void Release()
        {
            ReleaseRain();
            foreach (var r in _all)
                if (r != null && r.mesh != null) DestroyNow(r.mesh);
            _all = System.Array.Empty<Ribbon>();
            if (_root != null) DestroyNow(_root);
            _root = null;
            _sigilInk = _dreadInk = _maskInk = _maskLight = _ringBackInk = _ringBackEdge = _mantleInk = _mantle =
                _feet = _eyeInk = _eyeGlow = null;
        }

        static void DestroyNow(Object o)
        {
            if (Application.isPlaying) Destroy(o);
            else DestroyImmediate(o);
        }

        void OnDestroy() => Release();
    }
}
