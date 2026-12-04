using UnityEngine;

namespace Kage
{
    /// <summary>Angular spring coefficients in seconds and radians. Wind frequency is in Hz.</summary>
    public readonly struct AngleSpring
    {
        public readonly float root, tip, damping, wave, tipGain, hz, drag, dragLimit, bendLimit, phase, gravity, inertia;
        /// <summary>
        /// Ties a seam to the other seams of the same piece (Akari's two hair chains): <c>couple</c> springs each link's turn off its
        /// painted direction toward the seams' mean, and <c>spread</c> (radians) caps how far it may stray from that mean, so the
        /// piece fans but never splits. Zero leaves the seam free.
        /// </summary>
        public readonly float couple, spread;
        public readonly Vector2 thighWeights;

        public AngleSpring(float root, float tip, float damping, float wave, float tipGain, float hz,
            float drag, float dragLimit, float bendLimit, float phase, float gravity, float inertia, float near = 0f, float far = 0f,
            float couple = 0f, float spread = 0f)
        {
            this.root = root; this.tip = tip; this.damping = damping;
            this.wave = wave; this.tipGain = tipGain; this.hz = hz; this.phase = phase;
            this.drag = drag; this.dragLimit = dragLimit; this.bendLimit = bendLimit;
            this.gravity = gravity; this.inertia = inertia;
            this.couple = couple; this.spread = spread;
            thighWeights = new Vector2(near, far);
        }
    }

    public partial class SoftChains
    {
        readonly AngleSpring[] _springs;
        bool _anglesReady;

        // A vertex is influenced by every seam of its panel. Dropping the third-closest
        // seam at a bisector gave neighbouring triangles different transforms at the hem.
        struct Binding
        {
            public int link;
            public float along, weight;
        }
        Binding[][] _bindings;
        Vector2[][] _rotation;
        Vector2[] _turnOrigin;
        Vector2 _lastX, _lastY;
        float _previousFacing, _turnLeft;
        const float TurnTime = .20f;

        void BindAngularSurface()
        {
            _bindings = new Binding[_c.Length][];
            _rotation = new Vector2[_c.Length][];
            _turnOrigin = new Vector2[_base.Length];
            for (int k = 0; k < _c.Length; k++)
            {
                _bindings[k] = new Binding[_base.Length];
                _rotation[k] = new Vector2[_c[k].rest.Length];
            }
            for (int v = 0; v < _base.Length; v++)
            {
                float sum = 0f;
                for (int k = 0; k < _c.Length; k++)
                {
                    Closest(_c[k].rest, _base[v], out int link, out float along, out float d);
                    float weight = 1f / (.0004f + d*d);
                    _bindings[k][v] = new Binding { link = link, along = along, weight = weight };
                    sum += weight;
                }
                for (int k = 0; k < _c.Length; k++) _bindings[k][v].weight /= sum;
            }
        }

        void BeginTurn(float facing)
        {
            if (_previousFacing != 0f && facing != _previousFacing)
            {
                // The body flips immediately. Save the displaced painting in world axes
                // about its moving attachment. Preserve the links' world angular velocity.
                for (int v = 0; v < _out.Length; v++)
                    _turnOrigin[v] = _lastX * _out[v].x + _lastY * _out[v].y;
                foreach (var chain in _c)
                    for (int j = 0; j < chain.angle.Length; j++)
                    {
                        // Change the resting side without giving a stationary link a
                        // half-revolution of spring energy. Spin stays in world axes.
                        chain.angle[j] = Mathf.PI - chain.angle[j];
                        chain.dev[j] = -chain.dev[j];
                    }
                _turnLeft = TurnTime;
            }
            _previousFacing = facing;
        }

        void SkinAngularSurface()
        {
            for (int k = 0; k < _c.Length; k++)
                for (int j = 0; j < _rotation[k].Length; j++)
                    _rotation[k][j] = KMath.Dir(_c[k].jointAng[j]);
            _lastX = _bone.TransformVector(Vector2.right);
            _lastY = _bone.TransformVector(Vector2.up);
            // Inverse of the current local-to-world linear map (includes mirroring and squash).
            float det = Cross(_lastX, _lastY);
            float carry = Mathf.SmoothStep(0f, 1f, _turnLeft / TurnTime);
            for (int v = 0; v < _base.Length; v++)
            {
                Vector2 bind = _base[v], point = Vector2.zero;
                float freedom = 0f;
                for (int k = 0; k < _c.Length; k++)
                {
                    var b = _bindings[k][v];
                    var c = _c[k];
                    int i = b.link;
                    var offset = bind - At(c.rest, i, b.along);
                    var rot = Vector2.LerpUnclamped(_rotation[k][i], _rotation[k][i+1], b.along);
                    Vector2 displaced = At(c.local, i, b.along) + new Vector2(
                        rot.x * offset.x - rot.y * offset.y, rot.y * offset.x + rot.x * offset.y);
                    point += displaced * b.weight;
                    freedom += b.weight * Mathf.SmoothStep(0f, 1f, (i + b.along) / 1.25f);
                }
                if (carry > 0f && Mathf.Abs(det) > 1e-7f)
                {
                    Vector2 old = _turnOrigin[v];
                    Vector2 previousLocal = new(Cross(old, _lastY) / det, Cross(_lastX, old) / det);
                    point = Vector2.LerpUnclamped(point, previousLocal, carry * freedom);
                }
                _out[v] = point;
            }
        }

        // The mean turn of link j across the piece's other seams (their latest values), for coupled seams.
        bool Shared(int self, int j, out float mean)
        {
            mean = 0f;
            int n = 0;
            for (int o = 0; o < _c.Length; o++)
            {
                if (o == self || _c[o].dev == null || j >= _c[o].dev.Length) continue;
                mean += _c[o].dev[j];
                n++;
            }
            if (n == 0) return false;
            mean = (mean + _c[self].dev[j]) / (n + 1);
            return true;
        }

        static float Difference(float a, float b) => Mathf.DeltaAngle(a * Mathf.Rad2Deg, b * Mathf.Rad2Deg) * Mathf.Deg2Rad;
        static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

        // The same seam positions, blending weights, mesh deformation and impulse queue as
        // a positional chain. An angular seam preserves the lengths and the drawn local bends.
        void TickAngles(float dt, float facing, Vector2 velocity, Vector2 thighs)
        {
            dt = Mathf.Clamp(dt, 0f, .05f);
            _time += dt;
            Vector2 previous = _bodyVel;
            _bodyVel = Vector2.Lerp(_bodyVel, velocity, 1f - Mathf.Exp(-14f * dt));
            Vector2 acceleration = Vector2.ClampMagnitude((_bodyVel - previous) / Mathf.Max(.0001f, dt), 48f);
            BeginTurn(facing);
            var impulse = Vector2.ClampMagnitude(_pendingImpulse, 20f);

            int steps = Mathf.Clamp(Mathf.CeilToInt(dt * 120f), 1, 6);
            float h = dt / steps;
            for (int k = 0; k < _c.Length; k++)
            {
                var c = _c[k];
                var feel = _springs[k];
                int links = c.angle.Length;
                c.p[0] = _bone.TransformPoint(c.rest[0]);
                Vector2 air = wind.At(_time, c.p[0].x) - _bodyVel;

                // Per-seam drag is authored in art units, with their velocity scale supplied by the part.
                float pixelVelocity = _feel.drag / Mathf.Max(.0001f, Mathf.Abs(_bone.lossyScale.y));
                float gust = 1f + .35f * Mathf.Sin(2f * Mathf.PI * .13f * _time + 1.7f * feel.phase);
                for (int sub = 0; sub < steps; sub++)
                {
                    float parentBend = facing * Mathf.Clamp(Vector2.Dot(thighs, feel.thighWeights), -.8f, .8f);
                    float follow = parentBend;   // the leg-follow share: coupled seams compare their turns without it
                    for (int j = 0; j < links; j++)
                    {
                        float u = j / (float)Mathf.Max(1, links - 1);
                        Vector2 segment = _bone.TransformVector(c.rest[j+1] - c.rest[j]);
                        float length = segment.magnitude;
                        float bind = Mathf.Atan2(segment.y, segment.x);
                        float rest = bind + parentBend;
                        Vector2 axis = new(Mathf.Cos(rest), Mathf.Sin(rest));
                        float drag = Mathf.Clamp(Cross(axis, air) * pixelVelocity * feel.drag, -feel.dragLimit, feel.dragLimit);
                        float wave = facing * feel.wave * Mathf.Lerp(1f, feel.tipGain, u) * gust *
                            Mathf.Sin(2f * Mathf.PI * feel.hz * _time - .7f * j + feel.phase);
                        float target = rest + wave + drag;
                        if (!_anglesReady && sub == 0) { c.angle[j] = rest; c.spin[j] = 0f; c.dev[j] = parentBend - follow; }
                        if (sub == 0)
                            c.spin[j] += Cross(axis, impulse) * Mathf.Lerp(.25f, 1f, Mathf.Pow(u, _pendingTipBias));
                        // Angular acceleration of the free link. Both vectors and its current
                        // lever arm are in world space, even on a flipped or inverted parent.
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
                        if (next.y < groundY && c.p[j].y >= groundY && length > 1e-6f)
                        {
                            float dy = groundY - c.p[j].y;
                            next = c.p[j] + new Vector2(Mathf.Sign(next.x - c.p[j].x) *
                                Mathf.Sqrt(Mathf.Max(0f, length * length - dy * dy)), dy);
                            angle = Mathf.Atan2(dy, next.x - c.p[j].x);
                            c.spin[j] *= .5f;
                        }
                        c.p[j+1] = next;
                        c.angle[j] = angle;
                        parentBend = Difference(bind, angle);
                        c.dev[j] = parentBend - follow;
                    }
                }
            }
            _anglesReady = true;
            _pendingImpulse = Vector2.zero;
        }
    }
}
