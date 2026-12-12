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
        const int RingBackInkOrder = -66, RingBackEdgeOrder = -64, MantleInkOrder = -58, MantleOrder = -54,
            FlameOuterInkOrder = -50, FlameOrder = -48, FlameInkOrder = -44, FlameCoreOrder = -40, SilRimOrder = -14,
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
        Ribbon _shadow, _pool, _veins, _dreadInk, _maskInk, _maskLight, _ringBackInk, _ringBackEdge, _mantleInk, _mantle,
            _flameOuterInk, _flame, _flameInk, _flameCore, _feet, _frontInk, _front, _eyeInk, _eyeGlow;
        Ribbon[] _all = System.Array.Empty<Ribbon>();
        readonly List<MeshRenderer>[] _silDst = { new(), new(), new() };
        readonly List<MeshFilter>[] _silDstMf = { new(), new(), new() };
        readonly Material[] _silMat = new Material[3];
        Texture _silTex;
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
            // Behind both fighters and their warnings, even when Akari crosses through Kage.
            _maskInk = new Ribbon("AkariMaskInk", _root.transform, MeshKit.Alpha, DreadOrder + 1);
            _maskLight = new Ribbon("AkariMaskLight", _root.transform, v.AddHDR(2f), DreadOrder + 2);
            _ringBackInk = new Ribbon("AkariRingBackInk", _root.transform, MeshKit.Alpha, 0);
            _ringBackEdge = new Ribbon("AkariRingBackEdge", _root.transform, v.AddHDR(2.2f), 0);
            _mantleInk = new Ribbon("AkariMantleInk", _root.transform, MeshKit.Alpha, 0);
            _mantle = new Ribbon("AkariMantle", _root.transform, v.AddHDR(1.5f), 0);
            _flameOuterInk = new Ribbon("AkariFlameOuterInk", _root.transform, MeshKit.Alpha, 0);
            _flame = new Ribbon("AkariFlame", _root.transform, v.AddHDR(1.9f), 0);
            _flameInk = new Ribbon("AkariFlameInk", _root.transform, MeshKit.Alpha, 0);
            _flameCore = new Ribbon("AkariFlameCore", _root.transform, v.AddHDR(2.4f), 0);
            _feet = new Ribbon("AkariAuraFeet", _root.transform, MeshKit.Alpha, 0);
            _frontInk = new Ribbon("AkariRingFrontInk", _root.transform, MeshKit.Alpha, 0);
            _front = new Ribbon("AkariAuraFront", _root.transform, v.AddHDR(2.2f), 0);
            _eyeInk = new Ribbon("AkariEyeInk", _root.transform, MeshKit.Alpha, 0);
            _eyeGlow = new Ribbon("AkariEyeGlow", _root.transform, v.AddHDR(3f), 0);
            _all = new[]
            {
                _shadow, _pool, _veins, _dreadInk, _maskInk, _maskLight, _ringBackInk, _ringBackEdge, _mantleInk, _mantle,
                _flameOuterInk, _flame, _flameInk, _flameCore, _feet, _frontInk, _front, _eyeInk, _eyeGlow,
            };
            _builtOrder = _builtEyeOrder = int.MinValue;
            _silBuilt = false;
        }

        void SetOrders(int b)
        {
            if (b == _builtOrder) return;
            _builtOrder = b;
            _ringBackInk.renderer.sortingOrder = b + RingBackInkOrder;
            _ringBackEdge.renderer.sortingOrder = b + RingBackEdgeOrder;
            _mantleInk.renderer.sortingOrder = b + MantleInkOrder;
            _mantle.renderer.sortingOrder = b + MantleOrder;
            _flameOuterInk.renderer.sortingOrder = b + FlameOuterInkOrder;
            _flame.renderer.sortingOrder = b + FlameOrder;
            _flameInk.renderer.sortingOrder = b + FlameInkOrder;
            _flameCore.renderer.sortingOrder = b + FlameCoreOrder;
            _feet.renderer.sortingOrder = b + FeetOrder;
            _frontInk.renderer.sortingOrder = b + FrontInkOrder;
            _front.renderer.sortingOrder = b + FrontOrder;
            int[] silOrders = { b + MantleInkOrder, b + MantleOrder, b + SilRimOrder };
            for (int l = 0; l < 3; l++)
                foreach (var r in _silDst[l]) if (r != null) r.sortingOrder = silOrders[l];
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

        /// <summary>Anatomical zone of a painted body layer, used to shape flame density, length and floor/face safety.</summary>
        enum LayerRole { Body, Head, Hair, Skirt, Arm, Leg }

        /// <summary>A flame tongue anchored directly on one boundary edge (vA, vB) of a painted body mesh (with opposite triangle vertex vC for true outward normal).</summary>
        struct Tongue
        {
            public int part, vA, vB, vC;
            public float u, seed, rate, len, wid, curlSign;
            public byte tier; // 0 = primary silhouette flame, 1 = taller flickering accent spire
        }

        /// <summary>Fallback capsule silhouette for rigs without painted meshes.</summary>
        struct Ell { public Vector2 c; public float rx, ry; public bool head; }

        const int TongueCount = 108;
        readonly List<Ell> _ells = new(32);
        readonly List<MeshRenderer> _layers = new(24);
        readonly List<MeshFilter> _layerMf = new(24);
        readonly List<LayerRole> _layerRole = new(24);
        readonly List<List<Vector3>> _vertLists = new(24);
        Tongue[] _tongues;
        bool _layersLooked, _silBuilt;

        static LayerRole RoleOf(string n)
        {
            if (n == "Head") return LayerRole.Head;
            if (n == "Hair_Back") return LayerRole.Hair;
            if (n == "Dress_Skirt" || n == "Coat_Back") return LayerRole.Skirt;
            if (n.StartsWith("Arm_") || n.StartsWith("Hand_")) return LayerRole.Arm;
            if (n.StartsWith("Leg_") || n.StartsWith("Boot_")) return LayerRole.Leg;
            return LayerRole.Body;
        }

        static float RoleDensity(LayerRole role) => role switch
        {
            LayerRole.Head => 1.35f,
            LayerRole.Hair => 1.30f,
            LayerRole.Body => 1.20f,
            LayerRole.Skirt => 1.15f,
            LayerRole.Leg => 0.90f,
            LayerRole.Arm => 0.55f,
            _ => 1f,
        };

        static float RoleLenMul(LayerRole role) => role switch
        {
            LayerRole.Head => 1.24f,
            LayerRole.Hair => 1.18f,
            LayerRole.Body => 1.10f,
            LayerRole.Skirt => 1.12f,
            LayerRole.Leg => 0.96f,
            LayerRole.Arm => 0.74f,
            _ => 1f,
        };

        static float RoleWidMul(LayerRole role) => role switch
        {
            LayerRole.Head => 1.08f,
            LayerRole.Hair => 1.05f,
            LayerRole.Body => 1.06f,
            LayerRole.Skirt => 1.04f,
            LayerRole.Leg => 0.86f,
            LayerRole.Arm => 0.76f,
            _ => 1f,
        };

        struct CandEdge { public int part, vA, vB, vC; public float weight; }

        /// <summary>
        /// Collects her painted body layers (excluding eye and fans) and extracts their exact mesh boundary edges once, then anchors every flame
        /// tongue directly onto those contour edges so flames visibly erupt out of her silhouette through every pose and cloth deformation.
        /// Falls back on skeleton capsules for rigs without painted meshes.
        /// </summary>
        void LookLayers()
        {
            if (_layersLooked) return;
            _layersLooked = true;
            _layers.Clear();
            _layerMf.Clear();
            _layerRole.Clear();
            _vertLists.Clear();
            var cands = new List<CandEdge>(1600);
            var edgeMap = new Dictionary<long, (int a, int b, int c, int count)>(512);
            var tmpVerts = new List<Vector3>(1024);
            float totalWeight = 0f;

            foreach (var r in _f.rig.Renderers)
            {
                if (r == null) continue;
                string n = r.name;
                if (n == "Eye" || n == AkariPartSet.Crown || n.StartsWith("fan") || n.EndsWith("_Rim") || n.EndsWith("_Pivot")) continue;
                var mf = r.GetComponent<MeshFilter>();
                int partIdx = _layers.Count;
                var role = RoleOf(n);
                _layers.Add(r);
                _layerMf.Add(mf);
                _layerRole.Add(role);
                _vertLists.Add(new List<Vector3>(256));

                var mesh = mf != null ? mf.sharedMesh : null;
                if (mesh == null || mesh.vertexCount < 3) continue;
                mesh.GetVertices(tmpVerts);
                var tris = mesh.triangles;
                edgeMap.Clear();
                for (int t = 0; t + 2 < tris.Length; t += 3)
                {
                    int i0 = tris[t], i1 = tris[t + 1], i2 = tris[t + 2];
                    AddEdge(edgeMap, i0, i1, i2);
                    AddEdge(edgeMap, i1, i2, i0);
                    AddEdge(edgeMap, i2, i0, i1);
                }
                float dens = RoleDensity(role);
                foreach (var kv in edgeMap)
                {
                    if (kv.Value.count != 1) continue;
                    int a = kv.Value.a, b = kv.Value.b, c = kv.Value.c;
                    if (a >= tmpVerts.Count || b >= tmpVerts.Count || c >= tmpVerts.Count) continue;
                    float len = Vector2.Distance(tmpVerts[a], tmpVerts[b]);
                    if (len < 1e-4f) continue;
                    float w = len * dens;
                    cands.Add(new CandEdge { part = partIdx, vA = a, vB = b, vC = c, weight = w });
                    totalWeight += w;
                }
            }

            var rnd = new System.Random(1717);
            float R() => (float)rnd.NextDouble();
            if (cands.Count > 0 && totalWeight > 1e-5f)
            {
                _tongues = new Tongue[TongueCount];
                int cur = 0;
                float run = cands[0].weight;
                for (int k = 0; k < TongueCount; k++)
                {
                    float at = (k + 0.5f) / TongueCount * totalWeight;
                    while (cur + 1 < cands.Count && run < at) { cur++; run += cands[cur].weight; }
                    var ce = cands[cur];
                    bool spire = k % 3 == 2;
                    _tongues[k] = new Tongue
                    {
                        part = ce.part,
                        vA = ce.vA,
                        vB = ce.vB,
                        vC = ce.vC,
                        u = 0.15f + 0.7f * R(),
                        seed = R(),
                        rate = spire ? (0.95f + 0.55f * R()) : (0.75f + 0.5f * R()),
                        len = spire ? (1.05f + 0.45f * R()) : (0.72f + 0.42f * R()),
                        wid = spire ? (0.68f + 0.28f * R()) : (0.86f + 0.36f * R()),
                        curlSign = (k & 1) == 0 ? 1f : -1f,
                        tier = spire ? (byte)1 : (byte)0,
                    };
                }
                return;
            }

            // Fallback for skeleton-only rigs without painted meshes
            Shapes();
            var weights = new float[_ells.Count];
            float total = 0f;
            for (int i = 0; i < _ells.Count; i++)
            {
                var e = _ells[i];
                weights[i] = Mathf.Sqrt(Mathf.Max(1e-4f, e.rx * e.ry)) * (e.head ? 1.4f : 1f);
                total += weights[i];
            }
            _tongues = new Tongue[46];
            for (int k = 0; k < _tongues.Length; k++)
            {
                float at = (k + 0.5f) / _tongues.Length * total, run = 0f;
                int part = 0;
                for (int i = 0; i < weights.Length; i++) { run += weights[i]; if (run >= at) { part = i; break; } }
                _tongues[k] = new Tongue
                {
                    part = part,
                    vA = -1,
                    u = Mathf.Lerp(-40f, 220f, R()),
                    seed = R(),
                    rate = 0.8f + 0.6f * R(),
                    len = 0.75f + 0.45f * R(),
                    wid = 0.8f + 0.4f * R(),
                    curlSign = (k & 1) == 0 ? 1f : -1f,
                    tier = (byte)(k % 3 == 2 ? 1 : 0),
                };
            }
        }

        static void AddEdge(Dictionary<long, (int a, int b, int c, int count)> map, int a, int b, int opp)
        {
            long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
            if (map.TryGetValue(key, out var e)) map[key] = (e.a, e.b, e.c, e.count + 1);
            else map[key] = (a, b, opp, 1);
        }

        void BuildSilhouetteCopies()
        {
            _silBuilt = true;
            ClearSilhouetteCopies();
            if (_layers.Count == 0 || _root == null) return;
            _silTex = null;
            for (int i = 0; i < _layers.Count; i++)
            {
                var r = _layers[i];
                if (r != null && r.sharedMaterial != null && r.sharedMaterial.HasProperty("_MainTex"))
                {
                    _silTex = r.sharedMaterial.mainTexture;
                    if (_silTex != null) break;
                }
            }
            _silMat[0] = MeshKit.MakeMat(UnityEngine.Rendering.BlendMode.SrcAlpha, UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha, "AkariSilInk", _silTex);
            _silMat[1] = MeshKit.MakeMat(UnityEngine.Rendering.BlendMode.SrcAlpha, UnityEngine.Rendering.BlendMode.One, "AkariSilGlow", _silTex);
            _silMat[2] = MeshKit.MakeMat(UnityEngine.Rendering.BlendMode.SrcAlpha, UnityEngine.Rendering.BlendMode.One, "AkariSilRim", _silTex);
            for (int l = 0; l < 3; l++) _silMat[l].SetFloat("_Flash", 1f);

            int b = _f.rig.baseOrder;
            int[] silOrders = { b + MantleInkOrder, b + MantleOrder, b + SilRimOrder };
            for (int i = 0; i < _layers.Count; i++)
            {
                var src = _layers[i];
                var mf = _layerMf[i];
                var sm = mf != null ? mf.sharedMesh : null;
                for (int l = 0; l < 3; l++)
                {
                    if (src == null || sm == null) { _silDst[l].Add(null); _silDstMf[l].Add(null); continue; }
                    var go = new GameObject("Sil" + l + "_" + src.name);
                    go.transform.SetParent(_root.transform, false);
                    var dmf = go.AddComponent<MeshFilter>();
                    dmf.sharedMesh = sm;
                    var dr = go.AddComponent<MeshRenderer>();
                    dr.sharedMaterial = _silMat[l];
                    dr.sortingOrder = silOrders[l];
                    dr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    dr.receiveShadows = false;
                    dr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                    dr.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
                    _silDst[l].Add(dr);
                    _silDstMf[l].Add(dmf);
                }
            }
        }

        void ClearSilhouetteCopies()
        {
            for (int l = 0; l < 3; l++)
            {
                foreach (var r in _silDst[l]) if (r != null) DestroyNow(r.gameObject);
                _silDst[l].Clear();
                _silDstMf[l].Clear();
                if (_silMat[l] != null) { DestroyNow(_silMat[l]); _silMat[l] = null; }
            }
            _silTex = null;
        }

        /// <summary>Fallback capsule silhouette shapes (used only when the rig has no painted meshes).</summary>
        void Shapes()
        {
            _ells.Clear();
            if (_layers.Count > 0) return;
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

        /// <summary>A point of the aura drawn in toward her body only as it collapses during a vanish/blink (never shifting roots during a move wind-up).</summary>
        Vector2 K(Vector2 p) => _c + (p - _c) * _size;
        Vector2 CollapsePt(Vector2 p) => _c + (p - _c) * _collapse;
        float _collapse = 1f;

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
            _collapse = Mathf.Lerp(1f, 0.14f, _hide);
            _size = (1f - 0.24f * _pull + 0.2f * _flare) * _collapse;
            _bright = (0.68f + 0.22f * _pull + 0.65f * _flare + 0.6f * _pulse + 0.5f * surge) * (_dim > 0f ? 0.3f : 1f);

            // the faint shadow under her stance (every phase; dimmer the higher she leaps)
            float lift = Mathf.Clamp01(1f - (feet.y - _groundY) / 2.5f);
            AkariInk.Disc(_shadow, new Vector2(feet.x, _groundY + 0.012f), 0.6f * _s, 0.075f * _s, AkariInk.Ink.WithA((0.42f + 0.06f * p) * _alive * lift),
                AkariInk.Ink.WithA(0f));

            if (_dread > 0.01f) AkariInk.Veil(_dreadInk, _c, 1.5f * _s, AkariInk.Ink.WithA(0.66f * _dread * _alive));
            if (_abyss > 0.01f) DrawAbyss(feet, main, hi, dark, p);
            if (_sigil > 0.01f) DrawSigil(feet, head, main, hi, p);
            if (p >= 1 && _vis > .005f && !Dimmed) DrawMask(head, main, hi, surge);
            DrawMantle(main, hi, dark, p, surge);
            DrawFlames(main, hi, dark, p, surge);
            DrawWisps(main, hi, dark, p);
            if (_ring > 0.01f) DrawRing(hips, chest, main, hi, dark, p);
            if (p >= 2) DrawFeetPetals(feet, hi);
            DrawEyes(main, p);
            if (_arc != null) { HeavyArc(v, chest, main); _arc = null; }
            Embers(v, main, hi, dt, p);

            foreach (var r in _all) r.End();
        }

        /// <summary>
        /// The silhouette sheath: three alpha-masked copies of her live painted body meshes behind her (an ink halo, a rising luminous heat sheath,
        /// and a tight burning contour rim). Because they reuse her deforming meshes and expand per part, they hug every hair lock, sleeve, skirt
        /// pleat and boot with zero floating bounding-box halos, visually welding the flames directly into her body.
        /// </summary>
        void DrawMantle(Color main, Color hi, Color dark, int p, float surge)
        {
            float a = _vis;
            if (_layers.Count > 0)
            {
                if (!_silBuilt) BuildSilhouetteCopies();
                bool showAny = a > 0.003f && _silMat[0] != null;
                float flick = 1f + 0.08f * (Mathf.PerlinNoise(_t * 5.2f, 0.7f) - 0.5f) * 2f;
                float breathe = 1f + 0.01f * Mathf.Sin(_t * 6.5f);
                float sway = (Mathf.PerlinNoise(_t * 1.9f, 3.1f) - 0.5f) * 2f;
                Vector2 drag = Vector2.ClampMagnitude(-_vel * 0.015f, 0.07f) * _s;
                float boost = Mathf.Min(1.55f, _bright + 0.35f * surge);

                // Per-phase colours and layer intensities:
                // I: refined plum ink + clear sakura rim; II: crimson-wine + vivid crimson fire sheath & warm rose rim;
                // III: abyssal ink halo + electric magenta sheath & crisp magenta rim; IV (Requiem): peak blazing inferno.
                Color inkCol = p == 0 ? Color.Lerp(AkariInk.Ink, AkariInk.Plum, 0.50f)
                             : p == 1 ? Color.Lerp(AkariInk.Ink, dark, 0.60f)
                             : AkariInk.Ink;
                Color glowCol = p == 0 ? main
                              : p == 1 ? Color.Lerp(main, new Color(1f, 0.12f, 0.44f), 0.42f)
                              : main;
                Color rimCol = p == 0 ? Color.Lerp(main, hi, 0.25f)
                             : p == 1 ? Color.Lerp(main, hi, 0.24f)
                             : Color.Lerp(main, hi, p == 3 ? 0.28f : 0.18f);

                float hideFade = (1f - _hide) * (1f - _hide);
                float inkA = (p == 0 ? 0.58f : p == 1 ? 0.52f : p == 2 ? 0.78f : 0.86f) * a * hideFade;
                float glowA = (p == 0 ? 0.28f : p == 1 ? 0.38f : p == 2 ? 0.46f : 0.54f) * a * hideFade * boost * flick;
                float rimA = (p == 0 ? 0.48f : p == 1 ? 0.56f : p == 2 ? 0.64f : 0.74f) * a * hideFade * boost * flick;

                // Wind-up pull tightens the sheath closer to her body without ever shrinking copies off her limbs
                float pullTight = 1f - 0.48f * _pull;
                float flareBoost = 1f + 0.45f * _flare + 0.65f * surge;
                float inkSc = 1f + ((p == 0 ? 0.052f : p == 1 ? 0.064f : p == 2 ? 0.082f : 0.096f) * pullTight * flareBoost) * breathe;
                float glowSc = 1f + ((p == 0 ? 0.044f : p == 1 ? 0.058f : p == 2 ? 0.074f : 0.088f) * pullTight * flareBoost) * breathe;
                float rimSc = 1f + ((p == 0 ? 0.020f : p == 1 ? 0.025f : p == 2 ? 0.030f : 0.034f) * (1f - 0.3f * _pull + 0.35f * _flare));

                Vector2 inkOff = (new Vector2(sway * 0.012f * _s, (0.014f + 0.007f * p) * _s) + drag * 0.6f) * pullTight;
                Vector2 glowOff = (new Vector2(sway * 0.018f * _s, (0.020f + 0.009f * p) * _s) + drag * 0.85f) * pullTight;
                Vector2 rimOff = new Vector2(0f, (0.005f + 0.002f * p) * _s) * pullTight;

                Color[] cols = { inkCol, glowCol, rimCol };
                float[] alphas = { Mathf.Clamp01(inkA), Mathf.Clamp01(glowA), Mathf.Clamp01(rimA) };
                float[] hdrs = { 1f, p >= 2 ? 1.55f : 1.38f, p >= 2 ? 1.72f : 1.52f };
                float[] scales = { inkSc, glowSc, rimSc };
                Vector2[] offs = { inkOff, glowOff, rimOff };

                for (int l = 0; l < 3; l++)
                {
                    if (_silMat[l] == null) continue;
                    _silMat[l].SetColor("_FlashColor", cols[l]);
                    float h = hdrs[l];
                    _silMat[l].SetVector("_Color", new Vector4(h, h, h, alphas[l]));
                    bool on = showAny && alphas[l] > 0.004f;
                    var dst = _silDst[l];
                    var dmf = _silDstMf[l];
                    for (int i = 0; i < _layers.Count && i < dst.Count; i++)
                    {
                        var s = _layers[i];
                        var d = dst[i];
                        if (d == null) continue;
                        bool vis = on && s != null && s.enabled && s.gameObject.activeInHierarchy;
                        if (d.enabled != vis) d.enabled = vis;
                        if (!vis) continue;
                        var sm = _layerMf[i] != null ? _layerMf[i].sharedMesh : null;
                        if (sm != null && dmf[i].sharedMesh != sm) dmf[i].sharedMesh = sm;
                        var st = s.transform;
                        Vector2 bc = s.bounds.center;
                        Vector2 sp = st.position;
                        float sc = scales[l];
                        Vector2 off = offs[l];
                        // Keep boots and lower legs cleanly grounded (no downward halo bleed under the pavement)
                        if (_layerRole[i] == LayerRole.Leg)
                        {
                            sc = 1f + (sc - 1f) * 0.62f;
                            off.y = Mathf.Max(0.003f * _s, off.y * 0.65f);
                        }
                        float totalSc = sc * _collapse;
                        Vector2 targetBc = CollapsePt(bc);
                        Vector2 pos = targetBc + (sp - bc) * totalSc + off * _collapse;
                        d.transform.SetPositionAndRotation(new Vector3(pos.x, pos.y, st.position.z), st.rotation);
                        d.transform.localScale = st.lossyScale * totalSc;
                    }
                }
                return;
            }

            // Fallback capsule mantle for skeleton-only rigs
            if (a <= 0.003f) return;
            float pad = (p == 0 ? 0.07f : p == 1 ? 0.1f : p == 2 ? 0.13f : 0.16f) * _s * (1f + 0.08f * Mathf.Sin(_t * 2.2f));
            Color ink = p == 0 ? Color.Lerp(AkariInk.Ink, AkariInk.Plum, 0.6f) : p == 1 ? Color.Lerp(AkariInk.Ink, dark, 0.5f) : AkariInk.Ink;
            float fbInkA = (p == 0 ? 0.3f : p == 1 ? 0.2f : p == 2 ? 0.34f : 0.4f) * a;
            float fbGlowA = (p == 0 ? 0.22f : p == 1 ? 0.24f : p == 2 ? 0.22f : 0.26f) * a * Mathf.Min(1.6f, _bright);
            foreach (var e in _ells)
            {
                if (e.rx <= 0.001f) continue;
                Vector2 at = K(e.c);
                float rx = (e.rx + pad) * _size, ry = (e.ry + pad) * _size;
                Vfx.SoftBlob(_mantleInk, at, rx * 1.05f, ry * 1.05f, ink.WithA(fbInkA), 0.45f, 14);
                Vfx.SoftBlob(_mantle, at, rx * 1.2f, ry * 1.2f, main.WithA(fbGlowA), 0.2f, 14);
            }
        }

        /// <summary>
        /// The flames: tongues rooted directly inside the boundary contour of her live painted body meshes so every lick unmistakably erupts out of
        /// her silhouette (hair, crown, shoulders, torso, kimono skirt, arms, legs, boots) and never detaches into empty air. Upward-traveling wave
        /// motion and multi-harmonic breathing animate each flame continuously while its base stays locked to her outline:
        /// <list type="bullet">
        /// <item><b>I (Silent Assassin):</b> sleek dark plum-wine smoke flames edged in soft sakura pink with a warm root glow.</item>
        /// <item><b>II (Crimson Petal):</b> vibrant crimson-magenta fire framed by a crisp deep-crimson outer contour and hot rose-white core.</item>
        /// <item><b>III (Demon of Petals):</b> tall roaring abyssal-black flames wrapped in searing electric-magenta edges and incandescent roots.</item>
        /// <item><b>IV (Requiem):</b> peak ritual inferno—taller, faster, surging black-and-magenta fire with blazing white-rose ignition.</item>
        /// </list>
        /// </summary>
        void DrawFlames(Color main, Color hi, Color dark, int p, float surge)
        {
            float a = _vis;
            if (a <= 0.003f || _tongues == null) return;

            // Refresh deformed vertices once per active body layer (zero GC allocations)
            for (int i = 0; i < _layers.Count; i++)
            {
                var vl = _vertLists[i];
                vl.Clear();
                var r = _layers[i];
                var mf = _layerMf[i];
                if (r == null || !r.enabled || !r.gameObject.activeInHierarchy || mf == null || mf.sharedMesh == null) continue;
                mf.sharedMesh.GetVertices(vl);
            }

            Vector2 fwd = new(_face, 0f);
            bool hasEye = EyeAt(_f, out Vector2 eyePos);
            Vector2 faceRef = hasEye ? eyePos : _segs[SegHead].b;

            float reactive = 1f - 0.34f * _pull + 0.56f * _flare + 0.30f * _pulse + 0.85f * surge;
            float baseLen = (p == 0 ? 0.34f : p == 1 ? 0.46f : p == 2 ? 0.62f : 0.78f) * _s * reactive * _collapse;
            float baseWid = (p == 0 ? 0.052f : p == 1 ? 0.064f : p == 2 ? 0.076f : 0.086f) * _s * _collapse;
            float waveSpeed = p == 0 ? 6.2f : p == 1 ? 8.2f : p == 2 ? 10.2f : 11.8f;
            float breathSpeed = p == 0 ? 2.6f : p == 1 ? 3.5f : p == 2 ? 4.4f : 5.2f;
            float swayAmp = p == 0 ? 0.16f : p == 1 ? 0.20f : p == 2 ? 0.23f : 0.26f;
            float spireScale = p == 0 ? 0.82f : p == 1 ? 1.02f : p == 2 ? 1.18f : 1.28f;
            float bright = Mathf.Min(1.65f, _bright + 0.35f * surge);
            Vector2 drag = Vector2.ClampMagnitude(-_vel * 0.055f, 0.36f) * _s;

            // Phase-specific value layering colours
            Color plumBody = Color.Lerp(AkariInk.Ink, AkariInk.Plum, 0.45f);
            Color plumMid = Color.Lerp(AkariInk.Plum, dark, 0.50f);
            Color sakuraRim = Color.Lerp(main, hi, 0.22f);
            Color crimsonFrame = Color.Lerp(AkariInk.Ink, dark, 0.52f);
            Color crimsonFire = Color.Lerp(main, new Color(1f, 0.08f, 0.34f), 0.55f);
            Color crimsonTip = Color.Lerp(crimsonFire, hi, 0.26f);
            Color demonEdge = p == 3 ? Color.Lerp(main, new Color(1f, 0.22f, 0.66f), 0.24f) : main;
            Color demonCoreInk = AkariInk.Ink;
            Color demonCoreMid = Color.Lerp(AkariInk.Ink, dark, 0.36f);
            Color hotRoot = p == 0 ? Color.Lerp(main, hi, 0.62f)
                          : p == 1 ? Color.Lerp(crimsonFire, hi, 0.68f)
                          : Color.Lerp(main, hi, p == 3 ? 0.78f : 0.68f);

            const int seg = 10;
            for (int idx = 0; idx < _tongues.Length; idx++)
            {
                var tg = _tongues[idx];
                Vector2 edgePt, outN;
                LayerRole role;

                if (tg.vA >= 0)
                {
                    if (tg.part >= _layers.Count) continue;
                    var vl = _vertLists[tg.part];
                    if (vl.Count == 0 || tg.vA >= vl.Count || tg.vB >= vl.Count || tg.vC >= vl.Count) continue;
                    var tr = _layers[tg.part].transform;
                    Vector2 wA = tr.TransformPoint(vl[tg.vA]);
                    Vector2 wB = tr.TransformPoint(vl[tg.vB]);
                    Vector2 wC = tr.TransformPoint(vl[tg.vC]);
                    Vector2 ev = wB - wA;
                    if (ev.sqrMagnitude < 1e-10f) continue;
                    outN = new Vector2(-ev.y, ev.x).normalized;
                    if (Vector2.Dot(outN, wC - wA) > 0f) outN = -outN;
                    edgePt = Vector2.Lerp(wA, wB, tg.u);
                    role = _layerRole[tg.part];
                }
                else
                {
                    if (tg.part >= _ells.Count) continue;
                    var e = _ells[tg.part];
                    if (e.rx <= 0.001f) continue;
                    float th = (_face > 0f ? tg.u : 180f - tg.u) * Mathf.Deg2Rad;
                    float cs = Mathf.Cos(th), sn = Mathf.Sin(th);
                    outN = new Vector2(cs / Mathf.Max(0.01f, e.rx), sn / Mathf.Max(0.01f, e.ry)).normalized;
                    edgePt = e.c + new Vector2(cs * e.rx, sn * e.ry);
                    role = e.head ? LayerRole.Head : LayerRole.Body;
                }

                // Keep her face/eye completely unobstructed and skip downward-facing sole/underside edges
                if (role == LayerRole.Head)
                {
                    Vector2 toPt = edgePt - faceRef;
                    if (Vector2.Dot(toPt, fwd) > 0.01f * _s && Mathf.Abs(toPt.y) < 0.14f * _s) continue;
                }
                if (outN.y < -0.78f) continue;
                if (edgePt.y < _groundY + 0.06f * _s && outN.y < -0.35f) continue;

                // Continuous multi-harmonic breathing (flame stays rooted on her body, never detaches)
                float bt = _t * breathSpeed * tg.rate + tg.seed * 19.7f;
                float breath = 0.60f + 0.27f * Mathf.Sin(bt) + 0.13f * Mathf.Sin(bt * 2.13f + 1.3f);
                if (tg.tier == 1) breath = Mathf.Pow(Mathf.Clamp01(breath), 1.25f) * spireScale;
                float L = Mathf.Min(baseLen * tg.len * RoleLenMul(role) * breath, baseLen * 1.62f);
                // Leave a pocket of negative space between the crown and the apparition.
                if (p >= 2 && role is LayerRole.Head or LayerRole.Hair)
                    L = Mathf.Min(L, Mathf.Max(.1f * _s, faceRef.y + .57f * _s - edgePt.y));
                if (L < 0.03f * _s) continue;

                // Inset root directly inside her painted silhouette so the flame emerges seamlessly from her body
                float inset = (tg.tier == 0 ? 0.036f : 0.024f) * _s;
                Vector2 root = edgePt - outN * inset;
                if (root.y < _groundY + 0.01f) root.y = _groundY + 0.01f;

                // Smooth bend from outward contour normal at root -> rising buoyancy & back-sweep toward tip
                Vector2 launchDir = (outN * 0.56f + Vector2.up * 0.85f).normalized;
                Vector2 riseDir = (Vector2.up + outN * 0.14f - fwd * (0.09f + 0.035f * p)).normalized;
                Vector2 side = new(-riseDir.y, riseDir.x);

                _pts.Clear();
                Vector2 curPt = root;
                float stepL = L / seg;
                for (int j = 0; j <= seg; j++)
                {
                    float q = j / (float)seg;
                    if (j > 0)
                    {
                        float bend = Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, q * 1.45f));
                        Vector2 dir = Vector2.Lerp(launchDir, riseDir, bend).normalized;
                        curPt += dir * stepL;
                    }
                    // Upward-traveling S-curve wave: zero at root (q=0), curling organically to the tip (q=1)
                    float wp = _t * waveSpeed * tg.rate - q * (4.6f + 1.1f * tg.tier) + tg.seed * 6.2831f;
                    float wave = (Mathf.Sin(wp) * 0.68f + Mathf.Sin(wp * 1.87f + 1.1f) * 0.32f) * swayAmp * L * (q * q);
                    // Subtle sumi-e tip curl hook on the upper third
                    float tipQ = Mathf.InverseLerp(0.55f, 1f, q);
                    float hook = tg.curlSign * (0.09f + 0.025f * p) * L * (tipQ * tipQ);
                    Vector2 pt = curPt + side * (wave + hook) + drag * (q * q);
                    // Root stays welded to her body during wind-up pull; CollapsePt only pulls in on vanish
                    _pts.Add(CollapsePt(pt));
                }

                float w = baseWid * tg.wid * RoleWidMul(role) * (0.76f + 0.24f * Mathf.Clamp01(breath));
                float ripplePhase = _t * (waveSpeed * 1.15f) * tg.rate + tg.seed * 11.3f;

                if (p == 0)
                {
                    // Phase I (Silent Assassin): luminous sakura outer edge + sleek dark plum smoke-flame + warm sakura root
                    FlameRibbon(_flame, _pts, w * 1.38f, 1f, ripplePhase, sakuraRim.WithA(Mathf.Clamp01(0.86f * a * bright)),
                        main.WithA(Mathf.Clamp01(0.48f * a * bright)), main.WithA(0f));
                    FlameRibbon(_flameInk, _pts, w * 0.84f, 0.93f, ripplePhase, plumBody.WithA(0.92f * a), plumMid.WithA(0.72f * a), plumMid.WithA(0f));
                    FlameRibbon(_flameCore, _pts, w * 0.48f, 0.38f, ripplePhase, hotRoot.WithA(Mathf.Clamp01(0.56f * a * bright)),
                        main.WithA(Mathf.Clamp01(0.22f * a * bright)), main.WithA(0f));
                }
                else if (p == 1)
                {
                    // Phase II (Crimson Petal): deep crimson ink contour + rich blazing crimson-magenta fire + warm rose root
                    FlameRibbon(_flameOuterInk, _pts, w * 1.28f, 1f, ripplePhase, crimsonFrame.WithA(0.86f * a), crimsonFrame.WithA(0.58f * a), crimsonFrame.WithA(0f));
                    FlameRibbon(_flame, _pts, w * 1.02f, 0.96f, ripplePhase, crimsonFire.WithA(Mathf.Clamp01(0.94f * a * bright)),
                        crimsonTip.WithA(Mathf.Clamp01(0.64f * a * bright)), crimsonFire.WithA(0f));
                    FlameRibbon(_flameCore, _pts, w * 0.44f, 0.36f, ripplePhase, hotRoot.WithA(Mathf.Clamp01(0.54f * a * bright)),
                        crimsonTip.WithA(Mathf.Clamp01(0.20f * a * bright)), crimsonFire.WithA(0f));
                }
                else
                {
                    // Phase III (Demon of Petals) & IV (Requiem): searing electric-magenta corona + razor abyssal-black core + rose-magenta root ignition
                    float coronaW = p == 3 ? 1.44f : 1.38f;
                    float inkW = p == 3 ? 0.84f : 0.82f;
                    float coreFrac = p == 3 ? 0.34f : 0.30f;
                    float coreA = (p == 3 ? 0.62f : 0.54f) * a * bright;
                    FlameRibbon(_flame, _pts, w * coronaW, 1f, ripplePhase, demonEdge.WithA(Mathf.Clamp01(0.96f * a * bright)),
                        Color.Lerp(demonEdge, hi, 0.22f).WithA(Mathf.Clamp01(0.72f * a * bright)), demonEdge.WithA(0f));
                    FlameRibbon(_flameInk, _pts, w * inkW, 0.94f, ripplePhase, demonCoreInk.WithA((p == 3 ? 0.98f : 0.96f) * a),
                        demonCoreMid.WithA(0.86f * a), demonCoreMid.WithA(0f));
                    FlameRibbon(_flameCore, _pts, w * 0.48f, coreFrac, ripplePhase, hotRoot.WithA(Mathf.Clamp01(coreA)),
                        demonEdge.WithA(Mathf.Clamp01(coreA * 0.32f)), demonEdge.WithA(0f));
                }
            }
        }

        /// <summary>
        /// Draws one tapered, organic flame tongue along <paramref name="p"/> (clipped to fraction <paramref name="span"/> of its length):
        /// broad flaring root that merges into the silhouette sheath, full brush-painted belly, and a razor-sharp flickering tip.
        /// </summary>
        static void FlameRibbon(Ribbon rib, List<Vector2> p, float baseHalfW, float span, float ripplePhase, Color c0, Color cMid, Color c1)
        {
            int n = p.Count;
            if (n < 2 || baseHalfW <= 1e-4f || span <= 0.05f || (c0.a <= 0.003f && cMid.a <= 0.003f)) return;
            int lastIdx = Mathf.Max(1, Mathf.RoundToInt((n - 1) * Mathf.Clamp01(span)));
            rib.Break();
            for (int i = 0; i <= lastIdx; i++)
            {
                float q = i / (float)lastIdx;
                Vector2 t = p[Mathf.Min(i + 1, lastIdx)] - p[Mathf.Max(i - 1, 0)];
                t = t.sqrMagnitude > 1e-10f ? t.normalized : Vector2.up;
                Vector2 nrm = new(-t.y, t.x);
                float baseFlare = 1f + 0.24f * Mathf.Exp(-q * 6f);
                float belly = 1f + 0.34f * Mathf.Sin(q * Mathf.PI * 0.85f);
                float taper = Mathf.Pow(Mathf.Max(0f, 1f - q), 1.05f);
                float ripple = 1f + 0.14f * Mathf.Sin(q * 7.2f - ripplePhase) * (1f - q);
                float w = baseHalfW * baseFlare * belly * taper * ripple;
                Color c = q < 0.45f ? Color.Lerp(c0, cMid, q / 0.45f) : Color.Lerp(cMid, c1, (q - 0.45f) / 0.55f);
                rib.Add(p[i] + nrm * w, p[i] - nrm * w, c, c);
            }
            rib.Break();
        }

        /// <summary>
        /// Delicate flame wisps rising across her lower body (skirt, waist, legs — strictly below chest height so her face, eye and upper torso
        /// stay clean): anchors the 3D feel that the aura wraps around her rather than sitting only behind her.
        /// </summary>
        void DrawWisps(Color main, Color hi, Color dark, int p)
        {
            float a = _vis * (p == 0 ? 0.18f : p == 1 ? 0.28f : p == 2 ? 0.36f : 0.44f);
            if (a <= 0.003f) return;
            float chestCapY = _segs[SegTorso].b.y - 0.08f * _s;
            int count = p == 0 ? 4 : p == 1 ? 5 : 7;
            for (int k = 0; k < count; k++)
            {
                int seg = k < 2 ? SegSkirt : k < 4 ? SegLegNU : k < 6 ? SegLegFU : SegTorso;
                var sg = _segs[seg];
                float age = Mathf.Repeat(_t * (0.58f + 0.09f * k + 0.12f * p) + k * 0.37f, 1f);
                float env = Mathf.Sin(age * Mathf.PI);
                if (env <= 0.02f) continue;
                Vector2 root = Vector2.Lerp(sg.a, sg.b, 0.18f + 0.16f * (k % 4)) + new Vector2(Mathf.Sin(k * 2.7f) * 0.11f * _s, 0f);
                float L = (0.24f + 0.06f * (k % 3) + 0.04f * p) * _s * _size * (0.65f + 0.35f * env);
                _pts.Clear();
                for (int j = 0; j <= 7; j++)
                {
                    float q = j / 7f;
                    float y = root.y + L * (q + age * 0.32f);
                    if (y > chestCapY) y = Mathf.Lerp(y, chestCapY, 0.7f);
                    float x = root.x + Mathf.Sin(_t * (4.2f + 0.7f * p) - q * 4.5f + k * 2.1f) * 0.045f * _s * q - _face * 0.03f * q * _s;
                    _pts.Add(CollapsePt(new Vector2(x, y)));
                }
                float w = (0.015f + 0.0035f * p) * _s * env;
                float rp = _t * 6.5f + k * 3.1f;
                if (p >= 2)
                {
                    FlameRibbon(_frontInk, _pts, w * 0.72f, 0.9f, rp, AkariInk.Ink.WithA(0.55f * a * env), dark.WithA(0.32f * a * env), dark.WithA(0f));
                }
                Color mid = Color.Lerp(main, hi, 0.45f);
                FlameRibbon(_front, _pts, w * 1.15f, 1f, rp, main.WithA(0.15f * a * env), mid.WithA(a * env), hi.WithA(0f));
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

        // In II a pair of eyes hints at the mask during a wind-up. In III it rises out of
        // the sigil. Its lids pinch on anticipation, then its jaws open with the fan snap.
        void DrawMask(Vector2 head, Color main, Color hi, float surge)
        {
            float release = Mathf.Clamp01(Mathf.Max(_flare, _pulse));
            float reveal = _phase == 1 ? _ring * Mathf.Max(_pull, Mathf.Max(release, surge)) * .72f : _anger;
            if (_shiftT >= 0f && _shiftTo >= 2) reveal *= Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.22f, .76f, _shiftT));
            float a = _vis * reveal;
            if (a < .01f) return;
            float beat = Beat(_t), breath = Mathf.Sin(_t * 2.8f);
            float wake = Mathf.Clamp01(release + .6f * Halo + .35f * surge);
            float size = _s * _collapse * (.78f + .22f * reveal + .18f * Halo + .09f * wake);
            Vector2 anchor = EyeAt(_f, out var e) ? e : head;
            Vector2 centre = anchor + new Vector2(-.14f * _face - Mathf.Clamp(_vel.x * .026f, -.16f, .16f),
                .57f + .32f * reveal + .05f * breath + .12f * _pull + .13f * Halo + .08f * wake) * _s * _collapse;
            Color ink = AkariInk.Ink.WithA(a * (.73f + .23f * wake));
            Color wine = Color.Lerp(AkariInk.Ink, main, .34f).WithA(.8f * a);
            Color rim = main.WithA(a * (.38f + .38f * wake + .12f * beat));
            Color hot = hi.WithA(a * (.66f + .34f * wake));
            // In II the eyes have no mask behind them to separate them from the sky.
            if (_phase == 1)
            {
                rim.a *= 1.55f;
                hot.a *= 1.35f;
            }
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
                            float spread = (.41f + .2f * j + .26f * wake - .2f * _pull) * Mathf.Sin(t * 2.4f);
                            _pts.Add(P(.38f + spread + .16f * t * curl, .09f + .18f * Mathf.Sin(t * 4f) - t * (1.15f - .44f * j)));
                        }
                        float w = size * (.126f - .05f * j);
                        AkariInk.Strap(_maskInk, _pts, w, 0, .86f, ink, ink.WithA(.45f * a));
                        AkariInk.Outline(_maskLight, _pts, w, 0, .86f, .008f * size, rim, rim.WithA(0));
                        Vector2 barb = _pts[6], along = (_pts[7] - _pts[5]).normalized;
                        Vector2 hook = barb + (along * .22f + new Vector2(side * .16f, .06f)) * size;
                        _maskInk.AddTriangle(barb, _pts[4], hook, ink, ink, wine);
                        AkariInk.Segment(_maskLight, _pts[4], hook, .008f * size, rim.WithA(0), rim);
                    }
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
                    AkariInk.Strap(_maskLight, _pts, .036f * size, 0, .8f, rim.WithA(0), hot);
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

        /// <summary>Embers rising directly off her silhouette boundary edges: a few in I, a rising stream by the Requiem; none while hidden.</summary>
        void Embers(Vfx v, Color main, Color hi, float dt, int p)
        {
            if (_vis < 0.5f || dt <= 0f) return;
            float rate = (p == 0 ? 2.5f : p == 1 ? 5f : p == 2 ? 7.5f : 10f) * (1f + 1.5f * _flare + _pulse) * (_dim > 0f ? 0.2f : 1f);
            _emberAcc += rate * dt;
            while (_emberAcc >= 1f)
            {
                _emberAcc -= 1f;
                Vector2 at;
                if (_tongues != null && _tongues.Length > 0 && _layers.Count > 0)
                {
                    var tg = _tongues[Random.Range(0, _tongues.Length)];
                    if (tg.vA < 0 || tg.part >= _layers.Count) continue;
                    var vl = _vertLists[tg.part];
                    if (vl.Count == 0 || tg.vA >= vl.Count || tg.vB >= vl.Count) continue;
                    var tr = _layers[tg.part].transform;
                    at = Vector2.Lerp(tr.TransformPoint(vl[tg.vA]), tr.TransformPoint(vl[tg.vB]), Random.value);
                }
                else
                {
                    if (_ells.Count == 0) break;
                    var e = _ells[Random.Range(0, _ells.Count)];
                    if (e.rx <= 0.001f) continue;
                    Vector2 rim = Random.insideUnitCircle.normalized;
                    at = e.c + new Vector2(rim.x * e.rx, rim.y * e.ry) * Random.Range(0.75f, 1.0f);
                }
                v.Embers(at, new Vector2(-_face * Random.Range(0.05f, 0.3f), Random.Range(0.4f, 0.9f)) - _vel * 0.1f, Random.value < 0.28f ? hi : main,
                    Random.Range(0.018f, 0.032f), Random.Range(0.65f, 1.15f));
            }
        }

        void Release()
        {
            ClearSilhouetteCopies();
            _silBuilt = false;
            foreach (var r in _all)
                if (r != null && r.mesh != null) DestroyNow(r.mesh);
            _all = System.Array.Empty<Ribbon>();
            if (_root != null) DestroyNow(_root);
            _root = null;
            _shadow = _pool = _veins = _dreadInk = _maskInk = _maskLight = _ringBackInk = _ringBackEdge = _mantleInk = _mantle =
                _flameOuterInk = _flame = _flameInk = _flameCore = _feet = _frontInk = _front = _eyeInk = _eyeGlow = null;
        }

        static void DestroyNow(Object o)
        {
            if (Application.isPlaying) Destroy(o);
            else DestroyImmediate(o);
        }

        void OnDestroy() => Release();
    }
}
