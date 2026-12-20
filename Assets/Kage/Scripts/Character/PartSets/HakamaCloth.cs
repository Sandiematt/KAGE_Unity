using UnityEngine;
using static Kage.HakamaPattern;

namespace Kage
{
    /// <summary>
    /// Overlapping hakama. The cut follows the body underneath, while a connected
    /// sheet of damped springs carries inertia and wind between folds. Displacements
    /// are kept in world directions so a quick turn never reverses the breeze.
    /// </summary>
    internal sealed class HakamaCloth : IPaintedPose
    {
        readonly FighterRig _rig;
        readonly Panel[] _panels = new Panel[2];
        float _time;

        public static void Add(RigDef d, YoungPartSet.Tones tones)
        {
            d.parts.Add(Cut(true, tones));
            d.parts.Add(Cut(false, tones));
            d.createPainting = rig => new HakamaCloth(rig);
        }

        HakamaCloth(FighterRig rig) => _rig = rig;

        public Transform Mount(PartDef part, out Vector2 pivot)
        {
            pivot = _rig.def.pivot[(int)part.bone];
            return _rig.Bone(part.bone);
        }

        public int Order(PartDef part) => part.order;
        public bool Tick(float dt, Vector2 velocity) => false;
        public Vector2 ThighTurns => default;
        public int SoftParts => 2;

        public void Bound(PartDef part, MeshRenderer renderer)
        {
            if (part.name != Far && part.name != Near) return;
            bool far = part.name == Far;
            var mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
            var panel = new Panel(mesh, far);
            _panels[far ? 0 : 1] = panel;
            panel.Draw(_rig, 0f, 0f, Vector2.zero, _rig.groundY);
        }

        public void ResetSoft()
        {
            _time = 0f;
            foreach (var p in _panels)
            {
                p.Reset();
                p.Draw(_rig, 0f, 0f, Vector2.zero, _rig.groundY);
            }
        }

        public void Impulse(Vector2 world, float tipBias)
        {
            foreach (var p in _panels) p.Kick(world, tipBias);
        }

        public void Soft(float dt, float facing, Vector2 bodyVelocity, Wind wind, float groundY)
        {
            if (dt <= 0f) return;
            _time += dt;
            foreach (var p in _panels)
            {
                p.Draw(_rig, dt, _time, bodyVelocity, groundY, wind);
            }
        }

        sealed class Panel
        {
            const int Rows = 12, Cols = 8, Stride = Cols + 1, Count = (Rows + 1) * Stride;
            // Scallops at the turned hem. The deepest pleats sit over each instep.
            static readonly float[] Front = { .023f, .002f, .018f, .008f, -.007f, -.012f, .001f, .019f, .056f };
            static readonly float[] Back =  { .037f, .009f, -.006f, -.004f, .017f, .007f, -.004f, .013f, .038f };
            readonly Mesh _mesh;
            readonly Vector3[] _vertices;
            readonly Binding[] _bindings;
            readonly bool _far;
            readonly B _foot, _knee;
            readonly Vector2[] _cut = new Vector2[Count], _lastCut = new Vector2[Count];
            readonly Vector2[] _offset = new Vector2[Count], _speed = new Vector2[Count];
            readonly Vector2[] _force = new Vector2[Count], _drape = new Vector2[Count];
            Vector2 _kick;
            bool _primed;

            public Panel(Mesh mesh, bool far)
            {
                _mesh = mesh;
                _mesh.MarkDynamic();
                _vertices = mesh.vertices;
                _bindings = new Binding[_vertices.Length];
                for (int i = 0; i < _vertices.Length; i++) _bindings[i] = new Binding(_vertices[i]);
                _far = far;
                _foot = far ? B.FootF : B.FootN;
                _knee = far ? B.LegFL : B.LegNL;
            }

            public void Reset()
            {
                System.Array.Clear(_offset, 0, Count);
                System.Array.Clear(_speed, 0, Count);
                _kick = Vector2.zero;
                _primed = false;
            }

            public void Kick(Vector2 impulse, float tipBias) =>
                _kick += impulse * (.27f / Mathf.Max(.65f, tipBias));

            // Lay out the unstressed cloth. Spread the overlap across the other
            // leg at rest. A raised knee lifts and gathers the cloth on that side.
            void Fit(Vector2 top, Vector2 seam, Vector2 knee, Vector2 ankle, Vector2 other)
            {
                float side = _far ? -1f : 1f;
                Vector2 waist = (top + seam) * .5f;
                Vector2 length = ankle - waist;
                Vector2 across = new Vector2(-length.y, length.x).normalized;
                float lifted = Mathf.InverseLerp(.17f, .55f, ankle.y);
                float turned = Mathf.InverseLerp(.64f, .15f, waist.y - ankle.y);
                float turn = Mathf.SmoothStep(0f, 1f, Mathf.Max(lifted, turned));
                Vector2 axis = Vector2.Lerp(Vector2.right, across, turn).normalized;
                Vector2 down = new Vector2(axis.y, -axis.x);
                Vector2 outwards = side * axis;
                float gap = Vector2.Dot(ankle - other, outwards);
                float overlap = Mathf.Clamp(gap * .5f + .036f, .225f, .317f);
                float insideWidth = Mathf.Lerp(overlap, .205f, turn);
                var centre = ankle - down * .032f;
                Vector2 outside = centre + outwards * Mathf.Lerp(.222f, .192f, turn);
                Vector2 inside = centre - outwards * insideWidth;
                float reach = Mathf.Max(.1f, Vector2.Dot(centre - waist, down));
                float joint = Mathf.Clamp(Vector2.Dot(knee - waist, down) / reach, .34f, .77f);
                Vector2 line = Vector2.Lerp(top, outside, joint);
                float bend = Mathf.Clamp(Vector2.Dot(knee - line, outwards) + .103f, 0, .24f);
                float bunch = Mathf.InverseLerp(.84f, .39f, reach);
                var folds = _far ? Back : Front;
                for (int i = 0; i <= Rows; ++i)
                {
                    float v = i / (float)Rows;
                    float aroundKnee = Mathf.Min(v / joint, (1f - v) / (1f - joint));
                    float arch = Mathf.Sin(v * Mathf.PI);
                    float push = bend * Mathf.SmoothStep(0f, 1f, aroundKnee);
                    float gather = arch * (.023f + bunch * .057f);
                    Vector2 a = Vector2.Lerp(top, outside, v) + outwards * (push + gather);
                    // A lunge draws up the inside edge and reveals the layer underneath.
                    float pull = v * v * (bend * .5f + bunch * .043f);
                    Vector2 b = Vector2.Lerp(seam, inside, v) + outwards * (push * .26f - gather + pull)
                                - down * pull * .55f;
                    for (int j = 0; j <= Cols; ++j)
                    {
                        float u = j / (float)Cols;
                        float crease = folds[j] * (v*v*v + bunch * arch * .72f);
                        Vector2 point = Vector2.Lerp(a, b, u) - down * crease;
                        _cut[i * Stride + j] = point;
                    }
                }
            }

            // The first row is sewn to the obi. Free points share tension with
            // their neighbours along and across the weave. The exposed edges
            // yield more than the fabric held against the body.
            void Advance(float dt, Vector2 bodyVelocity, float facing, Vector2 air, float time)
            {
                if (dt <= 0f) return;
                Vector2 impulse = Vector2.ClampMagnitude(_kick, 3.5f);
                _kick = Vector2.zero;
                for (int i = Stride; i < Count; i++)
                {
                    float u = (i % Stride) / (float)Cols;
                    float v = (i / Stride) / (float)Rows;
                    Vector2 step = _primed ? (_cut[i] - _lastCut[i]) / dt : Vector2.zero;
                    _lastCut[i] = _cut[i];
                    step.x *= facing;
                    Vector2 relative = air - bodyVelocity - Vector2.ClampMagnitude(step, 7f);
                    float loose = v * (.45f + .55f*v);
                    float exposure = 1.32f - u * .62f;
                    float pressure = Mathf.Min(5f, Mathf.Abs(relative.x));
                    float ripple = Mathf.Sin(time * 7.8f - v * 5.1f + u * 4.3f + (_far ? 2f : 0f));
                    float lift = pressure * (1.35f + ripple * 1.2f) * exposure;
                    _force[i] = loose * new Vector2(relative.x * 6.6f * exposure,
                        relative.y * 3.2f + lift - 2.25f);
                    _speed[i] += impulse * (loose * exposure);
                }
                _primed = true;
                dt = Mathf.Min(dt, .067f);
                int steps = Mathf.CeilToInt(dt * 120f);
                float h = dt / steps;
                for (int s = 0; s < steps; ++s)
                {
                    // Compute all forces before moving a point so the sweep has no bias.
                    for (int i = Stride; i < Count; ++i)
                    {
                        Vector2 d = _offset[i];
                        Vector2 tension = _offset[i - Stride] - d;
                        if (i + Stride < Count) tension += _offset[i + Stride] - d;
                        if (i % Stride > 0) tension += _offset[i - 1] - d;
                        if (i % Stride < Cols) tension += _offset[i + 1] - d;
                        float free = (i / Stride) / (float)Rows;
                        _speed[i] += h * (_force[i] + 260f * tension
                            - d * (202f - 102f * free) - _speed[i] * (19f - 7f * free));
                    }
                    for (int i = Stride; i < Count; ++i)
                    {
                        float free = (i / Stride) / (float)Rows;
                        float allowance = free * (.182f - .065f * (i % Stride) / Cols);
                        Vector2 next = _offset[i] + h * _speed[i];
                        // The ankle stops the windward edge before it can pass
                        // through the calf wrap. The leeward edge hangs free.
                        float outward = _far ? -facing : facing;
                        next.x = outward * Mathf.Clamp(outward * next.x, -Mathf.Min(allowance, .15f), allowance);
                        next.y = Mathf.Clamp(next.y, -.046f * free, .078f * free);
                        _speed[i] = (next - _offset[i]) / h;
                        _offset[i] = next;
                    }
                }
            }

            // The cut is fixed. Cache the Catmull-Rom weights across the weave
            // and the blend between rows once, including linear ends at the selvedge.
            readonly struct Binding
            {
                readonly int _left, _k, _right;
                readonly float _a, _b, _c, _d, _t;

                public Binding(Vector3 uv)
                {
                    float u = uv.x * Cols, v = uv.y * Rows;
                    int j = Mathf.Min((int)u, Cols - 1), i = Mathf.Min((int)v, Rows - 1);
                    _k = i * Stride + j;
                    _left = j == 0 ? _k : _k - 1;
                    _right = j == Cols - 1 ? _k + 1 : _k + 2;
                    _t = v - i;
                    float f = u - j, q = .5f * f * (1f - f);
                    _a = j == 0 ? 0f : -q * (1f - f);
                    _d = j == Cols - 1 ? 0f : -q * f;
                    _b = 1f - f - 2f * _a + _d;
                    _c = f - 2f * _d + _a;
                }

                Vector2 Row(Vector2[] points, int offset)
                {
                    Vector2 a = points[_left + offset], b = points[_k + offset];
                    Vector2 c = points[_k + 1 + offset], d = points[_right + offset];
                    return new Vector2(_a*a.x + _b*b.x + _c*c.x + _d*d.x,
                                       _a*a.y + _b*b.y + _c*c.y + _d*d.y);
                }

                public Vector2 Sample(Vector2[] points) =>
                    Vector2.LerpUnclamped(Row(points, 0), Row(points, Stride), _t);
            }

            public void Draw(FighterRig rig, float dt, float time, Vector2 velocity, float floor, Wind wind = default)
            {
                var root = rig.Bone(B.Root);
                var local = root.worldToLocalMatrix;
                var chest = rig.Bone(B.Chest).localToWorldMatrix;
                Vector2 Sash(float x) => local.MultiplyPoint3x4(chest.MultiplyPoint3x4(
                    KageModel.P(x, 389) - rig.def.pivot[(int)B.Chest]));
                Vector2 Joint(B bone) => local.MultiplyPoint3x4(rig.Bone(bone).position);
                Fit(Sash(_far ? 954f : 805f), Sash(_far ? 840f : 920f),
                    Joint(_knee), Joint(_foot), Joint(_far ? B.FootN : B.FootF));
                Advance(dt, velocity, rig.facing, wind.At(time, rig.Bone(_foot).position.x), time);
                float bottom = local.MultiplyPoint3x4(new Vector3(root.position.x, floor + .012f, 0f)).y;
                for (int i = 0; i < Count; ++i)
                {
                    var d = _offset[i];
                    d.x *= rig.facing;
                    _drape[i] = _cut[i] + d;
                    if (_drape[i].y < bottom)
                    {
                        _drape[i].y = bottom;
                        _speed[i].y = Mathf.Max(0f, _speed[i].y);
                    }
                }
                for (int k = 0; k < _vertices.Length; ++k)
                {
                    Vector2 point = _bindings[k].Sample(_drape);
                    point.y = Mathf.Max(bottom, point.y);
                    _vertices[k] = point;
                }
                _mesh.vertices = _vertices;
                _mesh.RecalculateBounds();
            }
        }
    }
}
