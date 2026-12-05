using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// One piece of Akari's PSB cloth (her ponytail, the coat's tails, the skirt's panels, the scarf, a sleeve's drape): one or more seams,
    /// each a chain of PSB bones (one bone per link), hung from a joint of her painting and swung on angular springs with the feel of the
    /// rig's spring chains (<see cref="AngleSpring"/>, the angle solver of <see cref="SoftChains"/>): gravity and the body's acceleration,
    /// the wind (<see cref="Wind.At"/>, with a swing's gust folded in) and drag against the air, a travelling wave, impulses held through
    /// hit-stop, the legs' turns carried into the panels, coupled seams that fan as one mass and never split, and the floor under every link.
    /// <para>Fixed substeps of at most 1/120 s and no randomness: the same inputs and the same <see cref="Wind.seed"/> move it the same way,
    /// in edit mode and in play.</para>
    /// <para>A facing flip mirrors the links' rest at once (their spin stays in world axes) and carries the drawn links from their old world
    /// directions over <see cref="TurnTime"/>, the tips longest, so the cloth swings round after the body instead of snapping.</para>
    /// </summary>
    public sealed class PsbSoftBoneChain
    {
        sealed class Seam
        {
            public Vector2[] rest;                 // points in the parent joint's frame, root first
            public Vector2[] bind;                 // the same points in rig units
            public float[] bindAngle;              // each link's bind direction (rig degrees)
            public int[] bones;                    // each link's rig bone (AkariPsbRig.Bones)
            public float[] angle, spin, dev;       // the solver: world angle, its spin, the link's turn off its painted direction
            public float[] carried, drawn, length; // a flip's old world angle, the drawn angle, the link's world length
            public Vector2[] p, at;                // simulated and drawn world points
        }

        /// <summary>How long a facing flip carries the drawn cloth from its old world shape (s).</summary>
        public const float TurnTime = .20f;
        /// <summary>How far every link keeps above the floor (m).</summary>
        public const float Clear = .004f;

        public readonly string name;
        readonly Transform _parent;
        readonly Seam[] _s;
        readonly AngleSpring[] _springs;
        readonly float _drag;
        float _time, _previousFacing, _turnLeft, _pendingTipBias = 1f;
        Vector2 _bodyVel, _pendingImpulse;
        bool _ready;

        public int Seams => _s.Length;

        /// <param name="parent">The painted joint the piece is sewn on (its node turns and moves with the painting).</param>
        /// <param name="parentBind">That joint's bind point (rig units): the node sits there, unturned, at bind.</param>
        /// <param name="seams">Each seam's points in rig units, root first.</param>
        /// <param name="bones">Each seam's link bones (one fewer than its points).</param>
        /// <param name="drag">The springs' drag scale: their drag is authored against the web art's pixel velocity.</param>
        public PsbSoftBoneChain(string name, Transform parent, Vector2 parentBind, IList<Vector2[]> seams, IList<int[]> bones, AngleSpring[] springs, float drag)
        {
            this.name = name;
            _parent = parent;
            _springs = springs;
            _drag = drag;
            _s = new Seam[seams.Count];
            for (int k = 0; k < _s.Length; k++)
            {
                var pts = seams[k];
                int links = pts.Length - 1;
                var s = new Seam
                {
                    rest = new Vector2[pts.Length], bind = (Vector2[])pts.Clone(), bindAngle = new float[links], bones = bones[k],
                    angle = new float[links], spin = new float[links], dev = new float[links],
                    carried = new float[links], drawn = new float[links], length = new float[links],
                    p = new Vector2[pts.Length], at = new Vector2[pts.Length],
                };
                for (int i = 0; i < pts.Length; i++) s.rest[i] = pts[i] - parentBind;
                for (int j = 0; j < links; j++) s.bindAngle[j] = KMath.Ang(pts[j + 1] - pts[j]);
                _s[k] = s;
            }
            Reset();
        }

        /// <summary>A world-space jolt (m/s), the tips taking the most of it by <paramref name="tipBias"/>; spent on the next tick, so held through hit-stop.</summary>
        public void AddImpulse(Vector2 world, float tipBias = 1f)
        {
            _pendingImpulse += world;
            _pendingTipBias = Mathf.Max(0f, tipBias);
        }

        /// <summary>Back to the painted shape on the joint where it is now, at rest.</summary>
        public void Reset()
        {
            foreach (var s in _s)
            {
                for (int i = 0; i < s.rest.Length; i++) s.p[i] = s.at[i] = _parent.TransformPoint(s.rest[i]);
                for (int j = 0; j < s.angle.Length; j++)
                {
                    Vector2 seg = s.p[j + 1] - s.p[j];
                    s.angle[j] = s.drawn[j] = s.carried[j] = Mathf.Atan2(seg.y, seg.x);
                    s.spin[j] = s.dev[j] = 0f;
                    s.length[j] = seg.magnitude;
                }
            }
            _bodyVel = _pendingImpulse = Vector2.zero;
            _pendingTipBias = 1f;
            _ready = false;
            _turnLeft = 0f;
            _previousFacing = 0f;
        }

        /// <summary>World points of a seam as drawn (root first): what the floor and the review read.</summary>
        public Vector2[] Drawn(int seam) => _s[seam].at;

        void BeginTurn(float facing)
        {
            if (_previousFacing != 0f && facing != _previousFacing)
            {
                foreach (var s in _s)
                    for (int j = 0; j < s.angle.Length; j++)
                    {
                        s.carried[j] = s.drawn[j];
                        // the resting side changes without giving a still link half a turn of spring energy; its spin stays in world axes
                        s.angle[j] = Mathf.PI - s.angle[j];
                        s.dev[j] = -s.dev[j];
                    }
                _turnLeft = TurnTime;
            }
            _previousFacing = facing;
        }

        // The mean turn of link j across the piece's other seams (their latest values), for coupled seams.
        bool Shared(int self, int j, out float mean)
        {
            mean = 0f;
            int n = 0;
            for (int o = 0; o < _s.Length; o++)
            {
                if (o == self || j >= _s[o].dev.Length) continue;
                mean += _s[o].dev[j];
                n++;
            }
            if (n == 0) return false;
            mean = (mean + _s[self].dev[j]) / (n + 1);
            return true;
        }

        static float Difference(float a, float b) => Mathf.DeltaAngle(a * Mathf.Rad2Deg, b * Mathf.Rad2Deg) * Mathf.Deg2Rad;
        static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

        /// <summary>
        /// One step of the piece (<paramref name="dt"/> seconds; nothing moves at 0, so a hit-stop holds the cloth and its impulse):
        /// <paramref name="velocity"/> is the body's (world m/s), <paramref name="thighs"/> the painted thighs' turns off the hips (radians),
        /// <paramref name="wind"/> the air (a swing's gust folded in), <paramref name="groundY"/> the world floor,
        /// and <paramref name="restSweep"/> the posed turn at the seam root, in facing-relative radians.
        /// </summary>
        public void Tick(float dt, float facing, Vector2 velocity, Vector2 thighs, Wind wind, float groundY, float restSweep = 0f)
        {
            if (dt <= 0f) return;
            dt = Mathf.Min(dt, .05f);
            _time += dt;
            Vector2 previous = _bodyVel;
            _bodyVel = Vector2.Lerp(_bodyVel, velocity, 1f - Mathf.Exp(-14f * dt));
            Vector2 acceleration = Vector2.ClampMagnitude((_bodyVel - previous) / Mathf.Max(.0001f, dt), 48f);
            BeginTurn(facing);
            var impulse = Vector2.ClampMagnitude(_pendingImpulse, 20f);
            float floor = groundY + Clear;

            int steps = Mathf.Clamp(Mathf.CeilToInt(dt * 120f), 1, 6);
            float h = dt / steps;
            for (int k = 0; k < _s.Length; k++)
            {
                var c = _s[k];
                var feel = _springs[Mathf.Min(k, _springs.Length - 1)];
                int links = c.angle.Length;
                c.p[0] = _parent.TransformPoint(c.rest[0]);
                Vector2 air = wind.At(_time, c.p[0].x) - _bodyVel;
                // per-seam drag is authored in art units, with their velocity scale supplied by the part
                float pixelVelocity = _drag / Mathf.Max(.0001f, Mathf.Abs(_parent.lossyScale.y));
                float gust = 1f + .35f * Mathf.Sin(2f * Mathf.PI * .13f * _time + 1.7f * feel.phase);
                for (int sub = 0; sub < steps; sub++)
                {
                    float parentBend = facing * Mathf.Clamp(Vector2.Dot(thighs, feel.thighWeights) + restSweep, -.8f, .8f);
                    float follow = parentBend;   // the leg-follow share: coupled seams compare their turns without it
                    for (int j = 0; j < links; j++)
                    {
                        float u = j / (float)Mathf.Max(1, links - 1);
                        Vector2 segment = _parent.TransformVector(c.rest[j + 1] - c.rest[j]);
                        float length = segment.magnitude;
                        c.length[j] = length;
                        float bind = Mathf.Atan2(segment.y, segment.x);
                        float rest = bind + parentBend;
                        Vector2 axis = new(Mathf.Cos(rest), Mathf.Sin(rest));
                        float drag = Mathf.Clamp(Cross(axis, air) * pixelVelocity * feel.drag, -feel.dragLimit, feel.dragLimit);
                        float wave = facing * feel.wave * Mathf.Lerp(1f, feel.tipGain, u) * gust *
                            Mathf.Sin(2f * Mathf.PI * feel.hz * _time - .7f * j + feel.phase);
                        float target = rest + wave + drag;
                        if (!_ready && sub == 0) { c.angle[j] = rest; c.spin[j] = 0f; c.dev[j] = parentBend - follow; }
                        if (sub == 0)
                            c.spin[j] += Cross(axis, impulse) * Mathf.Lerp(.25f, 1f, Mathf.Pow(u, _pendingTipBias));
                        // angular acceleration of the free link: both vectors and its lever are in world space, even on a flipped parent
                        Vector2 lever = new(Mathf.Cos(c.angle[j]), Mathf.Sin(c.angle[j]));
                        Vector2 force = Vector2.down * (9.81f * feel.gravity) - acceleration * feel.inertia;
                        float torque = Cross(lever, force) * Mathf.Lerp(.45f, 1f, u);
                        float stiffness = Mathf.Lerp(feel.root, feel.tip, u);
                        float mean = 0f;
                        bool tied = feel.couple > 0f && Shared(k, j, out mean);
                        if (tied) torque += feel.couple * stiffness * (mean - c.dev[j]);
                        c.spin[j] += (torque + stiffness * Difference(c.angle[j], target)
                            - 2f * feel.damping * Mathf.Sqrt(stiffness) * c.spin[j]) * h;
                        float offset = Difference(rest, c.angle[j] + c.spin[j] * h);
                        float bend = Mathf.Clamp(offset, -feel.bendLimit, feel.bendLimit);
                        if (tied && feel.spread > 0f)
                        {
                            // the link's whole turn off its painted direction stays within `spread` of the piece's mean
                            float own = parentBend - follow;
                            float whole = Mathf.Clamp(own + bend, mean - feel.spread, mean + feel.spread) - own;
                            if (whole != bend) { bend = whole; c.spin[j] *= .5f; }
                        }
                        if (offset != bend) c.spin[j] *= .5f;
                        float angle = rest + bend;
                        var next = c.p[j] + length * new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                        if (Floored(ref next, ref angle, c.p[j], length, floor)) c.spin[j] *= .5f;
                        c.p[j + 1] = next;
                        c.angle[j] = angle;
                        parentBend = Difference(bind, angle);
                        c.dev[j] = parentBend - follow;
                    }
                }
            }
            _ready = true;
            _pendingImpulse = Vector2.zero;

            // the drawn cloth: a flip's old world shape carried out over TurnTime (the root follows the body, the tips longest)
            float carry = Mathf.SmoothStep(0f, 1f, _turnLeft / TurnTime);
            foreach (var c in _s)
            {
                c.at[0] = c.p[0];
                for (int j = 0; j < c.angle.Length; j++)
                {
                    float a = c.angle[j];
                    if (carry > 0f) a += Difference(a, c.carried[j]) * carry * Mathf.SmoothStep(0f, 1f, (j + .5f) / 1.25f);
                    var next = c.at[j] + c.length[j] * new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                    Floored(ref next, ref a, c.at[j], c.length[j], floor);
                    c.at[j + 1] = next;
                    c.drawn[j] = a;
                }
            }
            _turnLeft = Mathf.Max(0f, _turnLeft - dt);
        }

        /// <summary>A link whose end would pass under the floor lies along it instead (true when it did).</summary>
        static bool Floored(ref Vector2 next, ref float angle, Vector2 from, float length, float floor)
        {
            if (next.y >= floor || length <= 1e-6f) return false;
            float dy = Mathf.Min(0f, floor - from.y);
            if (from.y < floor) dy = Mathf.Min(floor - from.y, length);   // a root already under the floor (a fallen body): climb back toward it
            float run = Mathf.Sqrt(Mathf.Max(0f, length * length - dy * dy));
            next = from + new Vector2((next.x >= from.x ? 1f : -1f) * run, dy);
            angle = Mathf.Atan2(next.y - from.y, next.x - from.x);
            return true;
        }

        /// <summary>The links' skinning bones in the painting's space (<paramref name="paint"/>): each link's head and its turn off its bind.</summary>
        public void Write(Transform paint, AkariPsbRig.SkinBone[] bones)
        {
            foreach (var c in _s)
                for (int j = 0; j < c.angle.Length; j++)
                {
                    Vector2 head = paint.InverseTransformPoint(c.at[j]);
                    Vector2 dir = paint.InverseTransformVector(new Vector3(Mathf.Cos(c.drawn[j]), Mathf.Sin(c.drawn[j]), 0f));
                    bones[c.bones[j]].Set(c.bind[j], head, KMath.Ang(dir) - c.bindAngle[j]);
                }
        }
    }
}
