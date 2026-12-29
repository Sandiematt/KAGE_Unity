using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace Kage
{
    /// <summary>One cloth of a gear file, as it was written: coat tails, a mantle, a cord, a ponytail, a ribbon. Bind space, millimetres.</summary>
    public sealed class GearClothData
    {
        public string name;
        /// <summary>The joint it hangs from, or a virtual one from 18 on.</summary>
        public int root;
        /// <summary>It lies on the deck; it keeps clear of his thighs and shins.</summary>
        public bool floor, legs;
        /// <summary>Written for 30 steps a second, as Chain in Tools/kage_combat/costume.py takes them.</summary>
        public float stiffness, drag, gravity, wind, lift, wave, waveHz, leash;
        /// <summary>Its lines from root to hem.</summary>
        public Vector3[][] chains;
        public Vector3[] place, hull;
        public Color32[] colour, flags;
        /// <summary>The one or two chains a vertex hangs on, how far down each of them (0 root to 1 hem), and the share of the second.</summary>
        public byte[] chainA, chainB;
        public float[] sA, sB, wB;
        public int[] indices;
    }

    /// <summary>What a cloth has to know about the drawing on show.</summary>
    public struct GearCarry
    {
        /// <summary>Place and turn of the 18 joints and the piece's virtual ones, cell space, millimetres.</summary>
        public Vector3[] place;
        public Quaternion[] turn;
        /// <summary>World place of the drawing's pivot, without the shake of a hit-stop.</summary>
        public Vector2 feet;
        /// <summary>1 to the right, -1 to the left.</summary>
        public float facing;
        /// <summary>Cell millimetres in a world metre: 49.24 at his size.</summary>
        public float metre;
        /// <summary>World height of the deck.</summary>
        public float deck;
        /// <summary>The wind, metres a second in the world.</summary>
        public Vector2 air;
    }

    /// <summary>
    /// A cloth that hangs on the sprite Kage. Its chains are the damped Verlet chains of his scarf and obi (Tools/kage_combat/costume.py), stepped 60 times
    /// a second in world millimetres whatever the frame rate is, so a run, a dash, a jump, a landing and a blow move them by themselves. Each chain is
    /// drawn towards a guide: its bind line carried by the root joint of the drawing on show, hanging down instead of standing out of a level back, and
    /// bent by speed, wind and a slow wave.
    /// <para>Tools/armor_art/gear/cloth_sim.py holds the same sums for the proofs. Change both.</para>
    /// <para>Nothing is allocated after the constructor. Works in edit mode.</para>
    /// </summary>
    public sealed class GearCloth : IDisposable
    {
        const float Tick = 1f / 60f;
        const int MostTicks = 6, Iterations = 4, SettleTicks = 40;
        const float OverDeck = .9f;             // mm
        const float TurnTime = .2f;             // seconds the guide takes to come round after him; the cloth lags a little behind it
        const float Stretch = 1.04f, Squeeze = .86f;
        const float Follow = .07f;              // share of his turn about the upright that what hangs takes up in a tick
        const float Jump = .9f;                 // share of a jump of the drawing the whole cloth goes along with
        const float Hit = .5f;                  // share of a blow's speed that reaches the loose end
        const float Teleport = 1.2f, TeleportSpeed = 45f;       // metres in one picture, and metres a second
        // hips, chest, neck, and both legs, in the order of GearBone
        const int Hips = 0, Spine1 = 2, Neck = 4, ThighR = 12, ThighL = 15, Bodies = 5;

        /// <summary>One chain. World places are (depth, along the stage, up over the deck) in millimetres.</summary>
        sealed class Line
        {
            public int links;
            public Vector3 root;                // bind place of its first point from the root joint
            public Vector3[] link;              // unit bind direction of each link, from 1
            public float[] length;
            public float whole;                 // the length of all of them
            public float[] bend;                // cosine of the sharpest bend from the link before: cloth bows, it doesn't fold up like a rule
            public float[] near;                // how near node i may come to body k: [i * Bodies + k]
            public float flare, phase, over = -1f;
            public int own;                     // the side of a leg it keeps to: 1 in front, -1 behind, 0 either
            public float shelf, deck = OverDeck;    // how far over its neighbours it lies on the deck, and how low it may hang now
            public Vector3[] guide, p, old, was, seen;      // where it is drawn to, is, was a tick ago (Verlet), was before the last tick, is drawn (cell space)
            public float[] side;                // the way each node still faces, -1 to 1
        }

        // A place on a chain: a Catmull-Rom curve through its points, as weights on four of them, and the same for its direction.
        struct Station
        {
            public int line, i0, i1, i2, i3;
            public Vector4 at, along;
            public float loose;                 // 0 sewn to the joint, 1 free
            public Vector3 bindAt, bindT;
        }

        struct Hung
        {
            public int a, b;
            public float share;
            public Vector3 offA, offB, hullA, hullB;        // (depth, along the chain, across it)
        }

        [StructLayout(LayoutKind.Sequential)]
        struct Moving { public Vector3 place, hull; }

        [StructLayout(LayoutKind.Sequential)]
        struct Still { public Vector3 normal; public Color32 colour, flags; }

        readonly GearClothData _d;
        readonly Line[] _lines;
        readonly Station[] _stations;
        readonly Vector3[] _at, _t;
        readonly Hung[] _hung;
        readonly Moving[] _moving;
        readonly float _stiff, _drag, _hang, _phase;
        readonly bool _trunk, _round;           // it hangs from above his waist; it goes round him, front and back
        readonly Vector3[] _bodyThen = new Vector3[Bodies * 2], _body = new Vector3[Bodies], _bodyAb = new Vector3[Bodies];
        readonly float[] _bodySize = new float[Bodies];
        static readonly float[] Radius = { 6f, 5f, 6f, 5f, 5.6f };
        Vector3 _place;                 // the root joint at the last tick, cell space
        Quaternion _turn, _bent = new(0f, 0f, 0f, 0f);          // its turn there, and in the picture bent last
        Vector2 _yaw = new(0f, 1f);
        Vector2 _feet, _feetThen, _feetWas, _speed, _blow;       // world millimetres: this call, the last tick, the tick before; mm per 1/30 s
        Vector3 _sewn;                  // where the first chain was sewn at the last tick
        float _facing, _owed, _time;
        int _shown = 1;                 // -1 while he has turned right round and his back is ahead of him in the picture
        bool _ready;

        /// <summary>The bent cloth in cell space: POSITION, NORMAL, COLOR, TEXCOORD0 the ink offset, TEXCOORD1 the flags.</summary>
        public Mesh Mesh { get; }
        public string Name => _d.name;
        public int Chains => _lines.Length;

        /// <param name="bind">Bind places of the 18 joints and the piece's virtual ones.</param>
        public GearCloth(GearClothData data, Vector3[] bind)
        {
            _d = data;
            // The tables are written for 30 steps a second.
            _drag = Mathf.Sqrt(Mathf.Clamp01(data.drag));
            _stiff = Rate(data.stiffness);
            _hang = 1f - Mathf.Max(0f, data.gravity) / (Mathf.Max(0f, data.gravity) + .02f);
            foreach (char c in data.name ?? "") _phase += c * .37f;
            _phase %= 2f * Mathf.PI;

            _lines = new Line[data.chains.Length];
            var at = data.root < bind.Length ? bind[data.root] : Vector3.zero;
            for (int c = 0; c < _lines.Length; c++) _lines[c] = Prepare(data.chains[c], at, bind, c);
            if (_lines.Length > 0 && bind.Length > Spine1)
            {
                Vector3[] first = data.chains[0], last = data.chains[^1];
                _trunk = first[0].z > bind[Spine1].z;
                float ahead = float.MaxValue, behind = float.MinValue;
                foreach (var chain in data.chains) (ahead, behind) = (Mathf.Min(ahead, chain[0].y - bind[Hips].y), Mathf.Max(behind, chain[0].y - bind[Hips].y));
                _round = ahead < -1.5f && behind > 1.5f;
                // Flat on the deck a sheet would be a line from the side. Its lines lie a little above one another, the far one highest, as on ground
                // seen from a man's height, so its pattern still shows.
                float spread = _lines.Length > 1 ? Mathf.Min(6f, (last[^1] - first[^1]).magnitude * .25f) : 0f;
                bool far = Depth(first) >= Depth(last) - .01f;
                for (int c = 0; c < _lines.Length; c++)
                {
                    float t = c / Mathf.Max(1f, _lines.Length - 1f);
                    _lines[c].shelf = spread * (far ? 1f - t : t);
                }
            }

            int n = _lines.Length > 0 ? data.place.Length : 0;
            _hung = new Hung[n];
            _moving = new Moving[n];
            var still = new Still[n];
            var stations = new List<Station>();
            var known = new Dictionary<(int, int), int>();
            for (int v = 0; v < n; v++)
            {
                int a = StationOf(data.chainA[v], data.sA[v], stations, known);
                int b = data.wB[v] > 0f ? StationOf(data.chainB[v], data.sB[v], stations, known) : a;
                _hung[v] = new Hung
                {
                    a = a, b = b, share = a == b ? 0f : data.wB[v],
                    offA = Local(stations[a], data.place[v] - stations[a].bindAt), offB = Local(stations[b], data.place[v] - stations[b].bindAt),
                    hullA = Local(stations[a], data.hull[v]), hullB = Local(stations[b], data.hull[v]),
                };
                _moving[v] = new Moving { place = data.place[v], hull = data.hull[v] };
                // A flat cloth keeps its colours: its normal is turned to the light, and to the rim light where it is marked for that.
                still[v] = new Still
                {
                    normal = data.flags[v].g > 0 ? new Vector3(-.25f, .55f, .80f).normalized : Vector3.left, colour = data.colour[v], flags = data.flags[v],
                };
            }
            _stations = stations.ToArray();
            _at = new Vector3[_stations.Length];
            _t = new Vector3[_stations.Length];

            Mesh = new Mesh { name = data.name, hideFlags = HideFlags.HideAndDontSave };
            Mesh.MarkDynamic();
            Mesh.SetVertexBufferParams(n,
                new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3, 0),
                new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.Float32, 3, 1),
                new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4, 1),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 3, 0),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.UNorm8, 4, 1));
            Mesh.SetVertexBufferData(_moving, 0, 0, n, 0, Quiet);
            Mesh.SetVertexBufferData(still, 0, 0, n, 1, Quiet);
            int corners = n > 0 ? data.indices.Length : 0;
            Mesh.SetIndexBufferParams(corners, IndexFormat.UInt32);
            Mesh.SetIndexBufferData(data.indices, 0, 0, corners, Quiet);
            Mesh.subMeshCount = 1;
            Mesh.SetSubMesh(0, new SubMeshDescriptor(0, corners), Quiet);
        }

        const MeshUpdateFlags Quiet = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers;

        /// <summary>Stiffness for 60 steps a second of one written for 30 (CONTRACT.md, section 4).</summary>
        static float Rate(float stiffness) => 1f - Mathf.Sqrt(1f - Mathf.Clamp01(stiffness));

        static float Depth(Vector3[] chain)
        {
            float sum = 0f;
            foreach (var p in chain) sum += p.x;
            return sum / chain.Length;
        }

        static Line Prepare(Vector3[] points, Vector3 joint, Vector3[] bind, int c)
        {
            int n = points.Length - 1;
            var line = new Line
            {
                links = n, root = points[0] - joint, link = new Vector3[n + 1], length = new float[n + 1], bend = new float[n + 1],
                near = new float[(n + 1) * Bodies], phase = c * .5f,
                guide = new Vector3[n + 1], p = new Vector3[n + 1], old = new Vector3[n + 1], was = new Vector3[n + 1], seen = new Vector3[n + 1],
                side = new float[n + 1],
            };
            // In a fall the front of a coat opens forward and its back backward.
            line.flare = Mathf.Clamp((bind.Length > 0 ? bind[Hips].y - points[0].y : 0f) / 5f, -1f, 1f);
            line.own = line.flare > .3f ? 1 : line.flare < -.3f ? -1 : 0;
            for (int i = 1; i <= n; i++)
            {
                var link = points[i] - points[i - 1];
                line.length[i] = Mathf.Max(.01f, link.magnitude);
                line.whole += line.length[i];
                line.link[i] = link / line.length[i];
                line.bend[i] = i > 1 ? Mathf.Min(.6f, Vector3.Dot(line.link[i - 1], line.link[i]) - .15f) : -1f;
            }
            for (int i = 1; i <= n && bind.Length > ThighL + 2; i++)
                for (int k = 0; k < Bodies; k++)
                {
                    var (a, b) = Ends(bind, k);
                    // Nothing pushes a cloth further off than it was cut to lie.
                    Vector3 ab = b - a, off = points[i] - a;
                    off -= ab * Mathf.Clamp01(Vector3.Dot(off, ab) / Mathf.Max(.001f, ab.sqrMagnitude));
                    float aside = line.own != 0 ? Mathf.Abs(Vector3.Dot(off, Front(ab, 1f))) : new Vector2(off.y, off.z).magnitude;
                    float near = Mathf.Min(Radius[k], new Vector2(off.x, aside).magnitude - .2f);
                    line.near[i * Bodies + k] = near < 1f ? 0f : near;
                }
            return line;
        }

        /// <summary>The two ends of a body. A trouser leg is drawn flat, in the depth of its own thigh.</summary>
        static (Vector3, Vector3) Ends(Vector3[] place, int body)
        {
            if (body == Bodies - 1) return (place[Hips], place[Neck]);
            int thigh = body < 2 ? ThighR : ThighL, from = thigh + (body & 1);
            Vector3 a = place[from], b = place[from + 1];
            a.x = b.x = place[thigh].x;
            return (a, b);
        }

        /// <summary>The side of a limb that is its front while it hangs and its top while it is raised ahead, in the world.</summary>
        static Vector3 Front(Vector3 ab, float facing)
        {
            float size = Mathf.Max(1e-4f, Mathf.Sqrt(ab.y * ab.y + ab.z * ab.z));
            return new Vector3(0f, -ab.z / size * facing, ab.y / size * facing);
        }

        int StationOf(int chain, float s, List<Station> stations, Dictionary<(int, int), int> known)
        {
            chain = Mathf.Clamp(chain, 0, _lines.Length - 1);
            s = Mathf.Clamp01(s);
            var key = (chain, Mathf.RoundToInt(s * 20000f));
            if (known.TryGetValue(key, out int at)) return at;
            var station = MakeStation(chain, s);
            Curve(station, _d.chains[chain], out station.bindAt, out station.bindT);
            station.bindT = Flat(station.bindT, Vector3.back);
            stations.Add(station);
            return known[key] = stations.Count - 1;
        }

        Station MakeStation(int chain, float s)
        {
            int n = _lines[chain].links, i = Mathf.Min(n - 1, (int)(s * n));
            float f = s * n - i, f2 = f * f, f3 = f2 * f;
            // Weights of the points i-1 to i+2. Beyond an end the curve goes on straight: that point is 2a - b.
            float a = .5f * (-f + 2f * f2 - f3), b = .5f * (2f - 5f * f2 + 3f * f3), c = .5f * (f + 4f * f2 - 3f * f3), d = .5f * (f3 - f2);
            float ta = .5f * (-1f + 4f * f - 3f * f2), tb = .5f * (-10f * f + 9f * f2), tc = .5f * (1f + 8f * f - 9f * f2), td = .5f * (3f * f2 - 2f * f);
            int i0 = i - 1, i3 = i + 2;
            if (i0 < 0) { i0 = 0; (b, c, a) = (b + 2f * a, c - a, 0f); (tb, tc, ta) = (tb + 2f * ta, tc - ta, 0f); }
            if (i3 > n) { i3 = n; (c, b, d) = (c + 2f * d, b - d, 0f); (tc, tb, td) = (tc + 2f * td, tb - td, 0f); }
            return new Station
            {
                line = chain, i0 = i0, i1 = i, i2 = i + 1, i3 = i3, at = new Vector4(a, b, c, d), along = new Vector4(ta, tb, tc, td),
                loose = Smooth(s / .14f),
            };
        }

        static void Curve(in Station s, Vector3[] p, out Vector3 at, out Vector3 along)
        {
            Vector3 a = p[s.i0], b = p[s.i1], c = p[s.i2], d = p[s.i3];
            at = a * s.at.x + b * s.at.y + c * s.at.z + d * s.at.w;
            along = a * s.along.x + b * s.along.y + c * s.along.z + d * s.along.w;
        }

        /// <summary>A direction flattened into the picture plane; <paramref name="other"/> where it points at the camera.</summary>
        static Vector3 Flat(Vector3 v, Vector3 other)
        {
            v.x = 0f;
            float size = v.magnitude;
            return size > 1e-4f ? v / size : other;
        }

        static Vector3 Across(Vector3 t) => new(0f, -t.z, t.y);        // X x t

        static Vector3 Local(in Station s, Vector3 v) => new(v.x, Vector3.Dot(v, s.bindT), Vector3.Dot(v, Across(s.bindT)));

        static float Smooth(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        /// <summary>He has been put somewhere else, or a new round begins: the cloth hangs still at its next picture.</summary>
        public void Snap() => _ready = false;

        /// <summary>A blow throws the loose end, metres a second in the world. It waits while a hit-stop holds him.</summary>
        public void Blow(Vector2 speed) => _blow = Vector2.ClampMagnitude(_blow + speed, 12f);

        /// <summary>
        /// Moves the cloth on by <paramref name="dt"/> seconds of his own time (nothing moves on at 0, as in a hit-stop) and bends its mesh to the drawing
        /// on show. True when the picture of it has changed.
        /// </summary>
        public bool Step(float dt, in GearCarry on)
        {
            if (_lines.Length == 0) return false;
            var feet = new Vector2(on.feet.x, on.feet.y - on.deck) * on.metre;
            float facing = on.facing < 0f ? -1f : 1f, gone = (feet - _feet).magnitude;
            if (!_ready || dt > .5f || (gone > Teleport * on.metre && gone > TeleportSpeed * on.metre * dt)) Settle(feet, facing, on);
            else
            {
                if (facing != _facing) Turn(feet, facing);
                float before = _owed;
                _owed = Mathf.Min(_owed + Mathf.Max(0f, dt), MostTicks * Tick + .5f * Tick);
                int ticks = (int)(_owed / Tick);
                for (int k = 0; k < ticks; k++)
                    Advance(Vector2.Lerp(_feet, feet, ((k + 1) * Tick - before) / Mathf.Max(1e-5f, dt)), on);
                _owed -= ticks * Tick;
            }
            _feet = feet;
            return Draw(on);
        }

        void Settle(Vector2 feet, float facing, in GearCarry on)
        {
            _facing = facing;
            _feet = _feetThen = _feetWas = feet;
            _speed = _blow = Vector2.zero;
            _owed = 0f;
            _place = on.place[_d.root];
            _turn = on.turn[_d.root];
            _yaw = new Vector2(0f, 1f);
            _ready = false;
            for (int k = 0; k < Bodies; k++) (_bodyThen[k * 2], _bodyThen[k * 2 + 1]) = Ends(on.place, k);
            Carry(feet, on);
            foreach (var line in _lines)
            {
                line.over = -1f;
                for (int i = 0; i <= line.links; i++) line.side[i] = facing;
            }
            Guide(feet, on);
            foreach (var line in _lines)
                for (int i = 0; i <= line.links; i++) line.p[i] = line.old[i] = line.was[i] = line.guide[i];
            _sewn = _lines[0].guide[0];
            for (int k = 0; k < SettleTicks; k++) Advance(feet, on);
            _ready = true;
        }

        /// <summary>
        /// He has turned round in one picture. What hangs on one side of him stays where it is in the world and swings through to the other. What goes round
        /// him is alike in front and behind: it is mirrored about its own middle line, or its two sides would have to pass through each other.
        /// </summary>
        void Turn(Vector2 feet, float facing)
        {
            foreach (var line in _lines)
            {
                var hangs = line.p[line.links] - line.p[0];
                line.over = hangs.z > .35f * hangs.magnitude ? 1f : -1f;        // what streams up goes over the top, what hangs passes below
            }
            for (int which = 0; which < 3; which++)
            {
                float mean = 0f;
                foreach (var line in _lines) mean += Of(line, which)[0].y / _lines.Length;
                foreach (var line in _lines)
                {
                    var from = Of(line, which);
                    float jump = 2f * (feet.x - (_round ? mean : from[0].y));
                    float whole = Mathf.Clamp01(Mathf.Abs(jump) / line.whole * 1.3f);       // a short one goes along whole, or it would crumple
                    for (int i = 0; i <= line.links; i++)
                    {
                        float s = i / (float)line.links, middle = 0f;
                        var q = from[i];
                        if (_round) foreach (var other in _lines) middle += Along(Of(other, which), s).y / _lines.Length;
                        q.y = (_round ? 2f * middle - q.y : q.y) + jump * Mathf.Lerp(1f - s, 1f, whole);
                        line.guide[i] = q;
                    }
                }
                foreach (var line in _lines) Array.Copy(line.guide, Of(line, which), line.links + 1);
            }
            _facing = facing;
            _sewn = _lines[0].p[0];
        }

        static Vector3[] Of(Line line, int which) => which == 0 ? line.p : which == 1 ? line.old : line.was;

        static Vector3 Along(Vector3[] p, float s)
        {
            float u = s * (p.Length - 1);
            int i = Mathf.Min(p.Length - 2, (int)u);
            return Vector3.LerpUnclamped(p[i], p[i + 1], u - i);
        }

        /// <summary>His legs and his trunk where they are at this tick, taken over two ticks as the root is.</summary>
        void Carry(Vector2 feet, in GearCarry on)
        {
            for (int k = 0; k < Bodies; k++)
            {
                var (a, b) = Ends(on.place, k);
                _body[k] = World((_bodyThen[k * 2] + a) * .5f, feet);
                _bodyAb[k] = World((_bodyThen[k * 2 + 1] + b) * .5f, feet) - _body[k];
                _bodySize[k] = 1f / Mathf.Max(.001f, _bodyAb[k].sqrMagnitude);
                (_bodyThen[k * 2], _bodyThen[k * 2 + 1]) = (a, b);
            }
        }

        /// <summary>From cell space into the world, for the way he faces now.</summary>
        Vector3 World(Vector3 cell, Vector2 feet) => new(cell.x, feet.x - cell.y * _facing, feet.y + cell.z);

        /// <summary>
        /// Where the chains would hang at rest in this drawing: the root joint carries them, the further down the less, gravity draws them down again, and
        /// speed, wind and the wave bend them. The joints are taken over two ticks, because a drawing may move one by centimetres.
        /// </summary>
        void Guide(Vector2 feet, in GearCarry on)
        {
            var place = (_place + on.place[_d.root]) * .5f;
            var turn = Quaternion.Slerp(_turn, on.turn[_d.root], .5f);
            _place = on.place[_d.root];
            _turn = on.turn[_d.root];
            // What hangs down turns with him about the upright, a moment late: it doesn't twitch with every breath of his chest.
            // Bent over double he has no such turn, and the last one holds.
            var twist = new Vector2(turn.z, turn.w);
            float sure = Mathf.Clamp01((twist.magnitude - .15f) / .35f) * (_ready ? Follow : 1f);
            if (Vector2.Dot(twist, _yaw) < 0f) twist = -twist;
            if (sure > 0f) _yaw = Vector2.Lerp(_yaw, twist.normalized, sure).normalized;
            float sin = 2f * _yaw.x * _yaw.y, cos = _yaw.y * _yaw.y - _yaw.x * _yaw.x;
            _shown = cos > .3f ? 1 : cos < -.3f ? -1 : 0;
            // Upside down in a roll the cloth stays with the body.
            float up = (turn * Vector3.forward).z, upright = Mathf.Clamp01((up + .75f) / .6f);

            var past = (_speed - on.air * (on.metre / 30f)) * .19f;
            past = Vector2.ClampMagnitude(past, 1.5f);
            float rush = Mathf.Abs(past.x), sink = Mathf.Max(0f, -past.y);
            // Which way along the deck it goes when he lies: a tail towards his feet, a mantle on his back out past his head, where it is seen.
            float down = (turn * Vector3.back).y;
            float way = Mathf.Abs(down) < .6f ? 0f : -Mathf.Sign(down) * _facing * (_trunk && (turn * Vector3.down).z > .5f ? -1f : 1f);
            float low = Mathf.Clamp01((22f - place.z - feet.y) / 10f);          // 1 as he lies, 0 as he stands or kneels
            foreach (var line in _lines)
            {
                int n = line.links;
                line.deck = OverDeck + line.shelf * low;
                line.guide[0] = World(place + turn * line.root, feet);
                for (int i = 1; i <= n; i++)
                {
                    float t = i / (float)n, side = Mathf.Sin(line.side[i] * Mathf.PI * .5f);
                    var bound = line.link[i];
                    var hangs = new Vector3(bound.x * cos - bound.y * sin, bound.x * sin + bound.y * cos, bound.z);
                    var d = Vector3.LerpUnclamped(turn * bound, hangs, (1f - Mathf.Pow(_hang, .5f + 2.5f * t)) * upright);
                    float share = .3f + .7f * t;
                    float along = -d.y * side - _d.lift * 1.3f * share * past.x + _d.lift * .9f * share * line.flare * cos * side * sink;
                    float high = d.z + line.over * (1f - side * side) * .8f + _d.lift * share * (.45f * rush + .8f * sink);
                    float sway = Mathf.Max(.02f, _d.wave) * t * Mathf.Sin(2f * Mathf.PI * _d.waveHz * _time - 4f * t + line.phase + _phase);
                    var next = new Vector3(d.x, along - sway * high, high + sway * along);
                    var from = line.guide[i - 1];
                    if (_d.floor && from.z < line.deck + .3f) next.z = Mathf.Min(next.z, -.1f);      // what lies on the deck stays down
                    float size = next.magnitude, length = line.length[i];
                    var q = from + (size > .05f ? next * (length / size) : new Vector3(0f, 0f, -length));
                    for (int k = 0; k < 2 && Clear(line, i, ref q); k++) q = from + (q - from) * (length / Mathf.Max(.01f, (q - from).magnitude));
                    if (_d.floor) q = Lay(from, q, length, line.deck, way);
                    line.guide[i] = q;
                }
            }
        }

        /// <summary>A node under the deck lies on it, as far from the one before as its link is long, on the side it was going to or the way it is told.</summary>
        Vector3 Lay(Vector3 from, Vector3 q, float length, float deck, float way = 0f)
        {
            if (q.z >= deck) return q;
            float dz = deck - from.z, dx = q.x - from.x, dy = q.y - from.y;
            float reach = Mathf.Max(Mathf.Sqrt(Mathf.Max(0f, length * length - dz * dz - dx * dx)), Mathf.Abs(dy));
            if (way == 0f) way = Mathf.Abs(dy) < .02f * length ? -_facing : Mathf.Sign(dy);
            return new Vector3(q.x, from.y + way * reach, deck);
        }

        /// <summary>Keeps a node outside his legs and his back, in the picture: its depth stays its own. True when it had to move.</summary>
        bool Clear(Line line, int i, ref Vector3 p)
        {
            // Half round he is neither way: the cloth passes his legs instead of catching on them.
            float round = line.side[i] * _facing;
            if (round <= 0f) return false;
            bool moved = false;
            for (int k = _d.legs ? 0 : Bodies - 1; k < (_trunk ? Bodies : Bodies - 1); k++)
            {
                float near = line.near[i * Bodies + k] * round;
                if (near <= 0f) continue;
                var ab = _bodyAb[k];
                var off = p - _body[k];
                float t = Vector3.Dot(off, ab) * _bodySize[k];
                if (t < 0f) continue;
                off -= ab * Mathf.Min(1f, t);
                float reach = near * near - off.x * off.x;
                if (reach <= 0f) continue;
                reach = Mathf.Sqrt(reach);
                int own = line.own * _shown * (k < Bodies - 1 ? 1 : -1);
                if (own != 0 && t <= 1f)
                {
                    // On its own side of the limb, even when a leg has swept past it from one drawing to the next.
                    var n = Front(ab, _facing) * own;
                    float far = Vector3.Dot(off, n);
                    if (far >= reach || far <= -2.5f * near) continue;
                    p += n * (reach - far);
                }
                else
                {
                    float far = Mathf.Sqrt(off.y * off.y + off.z * off.z);
                    if (far >= reach || far < 1e-3f) continue;
                    p.y += off.y * (reach / far - 1f);
                    p.z += off.z * (reach / far - 1f);
                }
                moved = true;
            }
            return moved;
        }

        void Advance(Vector2 feet, in GearCarry on)
        {
            _time += Tick;
            _speed = Vector2.Lerp(_speed, (feet - _feetThen) * 2f, .245f);
            _feetWas = _feetThen;
            _feetThen = feet;
            foreach (var line in _lines)
                for (int i = 0; i <= line.links; i++)
                    line.side[i] = Mathf.MoveTowards(line.side[i], _facing, 2f * Tick / (TurnTime * (.5f + .5f * i / line.links)));
            Carry(feet, on);
            Guide(feet, on);

            // Forces and the wind of the tables, a quarter of them at twice the steps.
            float gust = Mathf.Sin(6.3f * _time + _phase * .3f) + .4f * Mathf.Sin(14.7f * _time);
            var past = Vector2.ClampMagnitude((_speed - on.air * (on.metre / 30f)) * .19f, 1.5f);
            var force = new Vector3(0f, -_d.lift * past.x - _d.wind * gust * _facing + _d.wind * on.air.x * (.5f + .3f * gust),
                -_d.gravity + _d.lift * (.53f * Mathf.Abs(past.x) - .6f * past.y)) * .25f;
            var kick = new Vector3(0f, _blow.x, _blow.y) * (on.metre * Tick * Hit);
            _blow = Vector2.zero;
            // A drawing may put the joint somewhere else at once, as a change of clip does: the cloth goes along with a jump, and trails only a movement.
            var jump = _lines[0].guide[0] - _sewn - new Vector3(0f, feet.x - _feetWas.x, feet.y - _feetWas.y);
            jump *= Jump * Mathf.Clamp01((jump.magnitude - 1f) / 3f);
            _sewn = _lines[0].guide[0];
            foreach (var line in _lines)
            {
                int n = line.links;
                line.was[0] = line.p[0];
                line.p[0] = line.old[0] = line.guide[0];
                for (int i = 1; i <= n; i++)
                {
                    float t = i / (float)n;
                    var p = line.p[i];
                    var v = (p - line.old[i]) * _drag + kick * (t * Mathf.Sqrt(t));
                    line.was[i] = p;
                    line.old[i] = p += jump;
                    line.p[i] = p + v + (line.guide[i] - p) * (_stiff * (1.3f - .5f * t)) + force * t;
                }
            }
            for (int k = 0; k < Iterations; k++)
            {
                foreach (var line in _lines) Relax(line);
                for (int c = 1; c < _lines.Length; c++) Seamed(_lines[c - 1], _lines[c]);
            }
            foreach (var line in _lines) Finish(line);
        }

        void Relax(Line line)
        {
            int n = line.links;
            var p = line.p;
            for (int i = 1; i <= n; i++)
            {
                float length = line.length[i];
                var axis = p[i] - p[i - 1];
                float size = axis.magnitude;
                var correction = size > 1e-4f ? axis * ((size - length) / size) : Vector3.zero;
                if (i > 1)
                {
                    p[i - 1] += correction * .38f;
                    p[i] -= correction * .62f;
                }
                else p[i] -= correction;
                // It never folds back over its root.
                var way = (line.guide[i] - line.guide[i - 1]) / length;
                if (Vector3.Dot(p[i] - p[i - 1], way) < (i == 1 ? .35f : .18f) * length) p[i] = Vector3.LerpUnclamped(p[i], p[i - 1] + way * length, .48f);
                if (i > 1)
                {
                    var before = p[i - 1] - p[i - 2];
                    float last = before.magnitude;
                    float most = Mathf.Min(line.bend[i], Vector3.Dot(way, line.guide[i - 1] - line.guide[i - 2]) / line.length[i - 1] - .15f);
                    if (last > 1e-4f && Vector3.Dot(p[i] - p[i - 1], before) < most * length * last)
                        p[i] = Vector3.LerpUnclamped(p[i], p[i - 1] + before * (length / last), .4f);
                }
                Clear(line, i, ref p[i]);
                if (_d.floor && p[i].z < line.deck) p[i].z = line.deck;
            }
        }

        /// <summary>Two chains of one cloth: it doesn't stretch between them, and they don't change places.</summary>
        static void Seamed(Line a, Line b)
        {
            for (int i = 1; i <= a.links; i++)
            {
                int j = Mathf.Clamp(Mathf.RoundToInt(i * b.links / (float)a.links), 1, b.links);
                var want = b.guide[j] - a.guide[i];
                float size = want.magnitude;
                if (size < .3f) continue;
                want /= size;
                var gap = b.p[j] - a.p[i];
                float wide = gap.magnitude, order = Vector3.Dot(gap, want);
                var push = Vector3.zero;
                if (wide > Stretch * size) push = gap * ((wide - Stretch * size) / wide * .5f);
                else if (order < .4f * size) push = want * ((order - .4f * size) * .5f);
                a.p[i] += push;
                b.p[j] -= push;
            }
        }

        /// <summary>A soft leash, then the last word on its lengths, from the root down.</summary>
        void Finish(Line line)
        {
            int n = line.links;
            var p = line.p;
            for (int i = 1; i <= n; i++)
            {
                float most = .3f + _d.leash * i / n;
                var far = p[i] - line.guide[i];
                far.x = Mathf.Clamp(far.x, -3f, 3f);
                float size = far.magnitude, part = size / most;
                // Free to half its leash, and never quite at the end of it, so a long run leaves it something to move in.
                if (part > .5f) far *= (.5f + .5f * (float)Math.Tanh((part - .5f) * 2f)) / part;
                p[i] = line.guide[i] + far;
            }
            Lengths(line, p, 0f);
            if (!_d.floor) return;
            for (int i = 1; i <= n; i++)
                if (p[i].z < line.deck + .05f) line.old[i].y = Mathf.Lerp(line.old[i].y, p[i].y, .4f);       // it drags on the deck
        }

        /// <param name="feet">How high the pivot of these places is over the deck.</param>
        void Lengths(Line line, Vector3[] p, float feet)
        {
            for (int i = 1; i <= line.links; i++)
            {
                var axis = p[i] - p[i - 1];
                float size = axis.magnitude, length = line.length[i];
                if (size < 1e-4f) p[i] = p[i - 1] + (line.guide[i] - line.guide[i - 1]);
                else if (size > Stretch * length) p[i] = p[i - 1] + axis * (Stretch * length / size);
                else if (size < Squeeze * length) p[i] = p[i - 1] + axis * (Squeeze * length / size);
                if (!_d.floor) continue;
                p[i] = Lay(p[i - 1], p[i], length, line.deck - feet);
            }
        }

        /// <summary>Between the last two ticks, sewn to the joint of the very drawing on show, into cell space; then the mesh.</summary>
        bool Draw(in GearCarry on)
        {
            float part = Mathf.Clamp01(_owed / Tick), moved = 0f;
            var place = on.place[_d.root];
            var turn = on.turn[_d.root];
            foreach (var line in _lines)
            {
                int n = line.links;
                Vector3 was = new(0f, _feetWas.x, _feetWas.y), now = new(0f, _feetThen.x, _feetThen.y);
                var root = place + turn * line.root;
                root = new Vector3(root.x, -root.y * _facing, root.z);
                var sewn = root - Vector3.LerpUnclamped(line.was[0] - was, line.p[0] - now, part);
                var p = line.guide;         // its work is done until the next tick
                float whole = Mathf.Clamp01((sewn.magnitude - 1f) / 3f);
                for (int i = 0; i <= n; i++)
                {
                    float free = 1f - i / (float)n;
                    p[i] = Vector3.LerpUnclamped(line.was[i] - was, line.p[i] - now, part) + sewn * Mathf.Lerp(free * free, 1f, whole);
                }
                Lengths(line, p, _feet.y);
                for (int i = 0; i <= n; i++)
                {
                    p[i].y *= -_facing;
                    moved = Mathf.Max(moved, (p[i] - line.seen[i]).sqrMagnitude);
                }
            }
            // Under a quarter of a pixel it is the same picture. The places drawn last stay the measure, or a slow breath would never add up to one.
            if (moved < GearSpace.Unseen && Mathf.Abs(Quaternion.Dot(turn, _bent)) > .99999f) return false;
            foreach (var line in _lines) Array.Copy(line.guide, line.seen, line.links + 1);
            _bent = turn;
            Bend(turn);
            return true;
        }

        void Bend(Quaternion turn)
        {
            for (int k = 0; k < _stations.Length; k++)
            {
                ref readonly var s = ref _stations[k];
                Curve(s, _lines[s.line].seen, out _at[k], out var t);
                t = Flat(t, Vector3.back);
                if (s.loose < 1f)
                {
                    // The first row lies along the seam of the drawing, whichever way the cloth swings.
                    var sewn = turn * s.bindT;
                    sewn.x = 0f;
                    t = Flat(Vector3.LerpUnclamped(sewn, t, s.loose), t);
                }
                _t[k] = t;
            }
            Vector3 low = Vector3.positiveInfinity, high = Vector3.negativeInfinity;
            for (int v = 0; v < _hung.Length; v++)
            {
                ref readonly var h = ref _hung[v];
                var ta = _t[h.a];
                var place = _at[h.a] + Put(h.offA, ta);
                var hull = Put(h.hullA, ta);
                if (h.share > 0f)
                {
                    var tb = _t[h.b];
                    place = Vector3.LerpUnclamped(place, _at[h.b] + Put(h.offB, tb), h.share);
                    hull = Vector3.LerpUnclamped(hull, Put(h.hullB, tb), h.share);
                }
                if (_d.floor)
                {
                    float a = _lines[_stations[h.a].line].deck, deck = a + (_lines[_stations[h.b].line].deck - a) * h.share - _feet.y;
                    place.z = Mathf.Max(place.z, deck);
                    hull.z = Mathf.Max(hull.z, deck - .4f - place.z);
                }
                _moving[v].place = place;
                _moving[v].hull = hull;
                low = Vector3.Min(low, Vector3.Min(place, place + hull));
                high = Vector3.Max(high, Vector3.Max(place, place + hull));
            }
            Mesh.SetVertexBufferData(_moving, 0, 0, _moving.Length, 0, Quiet);
            if (_moving.Length > 0) Mesh.bounds = new Bounds((low + high) * .5f, high - low);
        }

        static Vector3 Put(Vector3 off, Vector3 t) => new(off.x, off.y * t.y - off.z * t.z, off.y * t.z + off.z * t.y);

        /// <summary>A place on a chain as it is drawn, 0 at the root to 1 at the hem, cell millimetres. False when it has no such chain.</summary>
        public bool Seam(int chain, float s, out Vector3 cell)
        {
            cell = default;
            if (chain < 0 || chain >= _lines.Length || !_ready) return false;
            Curve(MakeStation(chain, Mathf.Clamp01(s)), _lines[chain].seen, out cell, out _);
            return true;
        }

        public void Dispose() => MeshKit.DestroySafe(Mesh);
    }
}
