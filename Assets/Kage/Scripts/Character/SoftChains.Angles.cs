using UnityEngine;

namespace Kage
{
    /// <summary>Angular spring coefficients in seconds and radians. Wind frequency is in Hz.</summary>
    public readonly struct AngleSpring
    {
        public readonly float root, tip, damping, wave, tipGain, hz, drag, dragLimit, bendLimit, phase;
        public readonly Vector2 thighWeights;

        public AngleSpring(float root, float tip, float damping, float wave, float tipGain, float hz,
            float drag, float dragLimit, float bendLimit, float phase, float near = 0f, float far = 0f)
        {
            this.root = root; this.tip = tip; this.damping = damping;
            this.wave = wave; this.tipGain = tipGain; this.hz = hz; this.phase = phase;
            this.drag = drag; this.dragLimit = dragLimit; this.bendLimit = bendLimit;
            thighWeights = new Vector2(near, far);
        }
    }

    public partial class SoftChains
    {
        readonly AngleSpring[] _springs;
        bool _anglesReady;

        static float Difference(float a, float b) => Mathf.DeltaAngle(a * Mathf.Rad2Deg, b * Mathf.Rad2Deg) * Mathf.Deg2Rad;
        static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

        // The same seam positions, blending weights, mesh deformation and impulse queue as
        // a positional chain. An angular seam preserves the lengths and the drawn local bends.
        void TickAngles(float dt, float facing, Vector2 velocity, Vector2 thighs)
        {
            dt = Mathf.Clamp(dt, 0f, .05f);
            _time += dt;
            _bodyVel = Vector2.Lerp(_bodyVel, velocity, 1f - Mathf.Exp(-14f * dt));
            var impulse = Vector2.ClampMagnitude(_pendingImpulse, 20f);
            impulse.x *= facing;
            int steps = Mathf.Clamp(Mathf.CeilToInt(dt * 120f), 1, 6);
            float h = dt / steps;
            for (int k = 0; k < _c.Length; k++)
            {
                var c = _c[k];
                var feel = _springs[k];
                int links = c.angle.Length;
                c.p[0] = _bone.TransformPoint(c.rest[0]);
                Vector2 air = wind.At(_time, c.p[0].x) - _bodyVel;
                air.x *= facing;
                // Per-seam drag is authored in art units, with their velocity scale supplied by the part.
                float pixelVelocity = _feel.drag / Mathf.Max(.0001f, Mathf.Abs(_bone.lossyScale.y));
                float gust = 1f + .35f * Mathf.Sin(2f * Mathf.PI * .13f * _time + 1.7f * feel.phase);
                for (int sub = 0; sub < steps; sub++)
                {
                    float parentBend = Mathf.Clamp(Vector2.Dot(thighs, feel.thighWeights), -.8f, .8f);
                    for (int j = 0; j < links; j++)
                    {
                        float u = j / (float)Mathf.Max(1, links - 1);
                        Vector2 segment = _bone.TransformVector(c.rest[j+1] - c.rest[j]);
                        float length = segment.magnitude;
                        float bind = Mathf.Atan2(segment.y, facing * segment.x);
                        float rest = bind + parentBend;
                        Vector2 axis = new(Mathf.Cos(rest), Mathf.Sin(rest));
                        float drag = Mathf.Clamp(Cross(axis, air) * pixelVelocity * feel.drag, -feel.dragLimit, feel.dragLimit);
                        float wave = feel.wave * Mathf.Lerp(1f, feel.tipGain, u) * gust *
                            Mathf.Sin(2f * Mathf.PI * feel.hz * _time - .7f * j + feel.phase);
                        float droop = -.035f * axis.x * (.4f + .6f * u);
                        float target = rest + wave + drag + droop;
                        if (!_anglesReady && sub == 0) { c.angle[j] = rest; c.spin[j] = 0f; }
                        if (sub == 0)
                            c.spin[j] += Cross(axis, impulse) * Mathf.Lerp(.25f, 1f, Mathf.Pow(u, _pendingTipBias));
                        float stiffness = Mathf.Lerp(feel.root, feel.tip, u);
                        c.spin[j] += (stiffness * Difference(c.angle[j], target)
                            - 2f * feel.damping * Mathf.Sqrt(stiffness) * c.spin[j]) * h;
                        float offset = Difference(rest, c.angle[j] + c.spin[j] * h);
                        float bend = Mathf.Clamp(offset, -feel.bendLimit, feel.bendLimit);
                        if (offset != bend) c.spin[j] *= .5f;
                        float angle = rest + bend;
                        var next = c.p[j] + length * new Vector2(facing * Mathf.Cos(angle), Mathf.Sin(angle));
                        if (next.y < groundY && c.p[j].y >= groundY && length > 1e-6f)
                        {
                            float dy = groundY - c.p[j].y;
                            next = c.p[j] + new Vector2(Mathf.Sign(next.x - c.p[j].x) *
                                Mathf.Sqrt(Mathf.Max(0f, length * length - dy * dy)), dy);
                            angle = Mathf.Atan2(dy, (next.x - c.p[j].x) * facing);
                            c.spin[j] *= .5f;
                        }
                        c.p[j+1] = next;
                        c.angle[j] = angle;
                        parentBend = Difference(bind, angle);
                    }
                }
            }
            _anglesReady = true;
            _pendingImpulse = Vector2.zero;
        }
    }
}
