using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// A flowing piece cut from an SVG (hair, ribbons, tassels, fur, a cape, apron or skirt panels), moved the way Kage's hair is
    /// (<see cref="HairField"/>): every vertex turns about the point the piece is tied on at (<see cref="PartDef.flowRoot"/>, as
    /// Kage's hair turns about its skull centre) by an angle that grows from the root to the free end. The angle is a damped spring
    /// lagging behind the body's motion and the bone's turning, plus a travelling wind wave that never stops, so the piece sways and
    /// ripples even while the fighter stands still, and whips on a hit or a landing.
    /// <para>
    /// Unlike the hair (always behind the head) a piece can hang any way, so the drives are worked out in the world from the piece's
    /// own axis (root to its middle): the air the body moves through drags it back, the world wind (<see cref="wind"/>) blows it
    /// along, and gravity keeps it hanging the way it was drawn when the body tilts or lies down. It never sinks under the floor
    /// (<see cref="groundY"/>). How much of each comes from the part's <see cref="SoftPresets"/> feel: a light cape swings far and
    /// waves freely, heavy plates barely stir, tassels hang straight. No chains are drawn by hand: the root, the axis, the reach and
    /// each vertex's weight are measured from the mesh.
    /// </para>
    /// </summary>
    public sealed class FlowField
    {
        sealed class BindData
        {
            public Vector3[] baseVerts;
            public Vector3[] uv1;
            public float[] w, w2, phi1, phi2, dx, dy;
            public Vector2 axis;
            public float reach, along;
            public Bounds restBounds, paddedBounds;
            public Mesh uvBakedOn;
        }

        static readonly Dictionary<(ulong, int, int), BindData> _bindCache = new();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetCache() => _bindCache.Clear();

        readonly Mesh _mesh;
        readonly MeshRenderer _renderer;
        readonly bool _gpu;
        readonly MaterialPropertyBlock _mpb;
        readonly Transform _bone, _rig;
        readonly Vector3[] _base, _out;
        readonly float[] _w, _w2, _phi1, _phi2, _dx, _dy;
        readonly Vector2 _root, _axis;
        readonly float _reach, _along, _seed;
        readonly Bounds _restBounds;
        readonly float _k, _damp, _swing, _maxAng, _wave, _hang, _windGain, _angLag;

        public Vector4 FlowA { get; private set; }
        public Vector4 FlowB { get; private set; }
        public Vector4 FlowC { get; private set; }
        public bool IsGpu => _gpu;

        float _time, _wavePhase, _lag, _lagVel, _prevAng, _angVel, _mirror;
        bool _hasPrev;
        Vector2 _trail, _trailVel, _bodyVel;
        Vector2 _pendingImpulse;
        float _pendingTipBias = 1f;

        /// <summary>The world wind (<see cref="Kage.Wind"/>). Calm by default: only the piece's own breeze wave.</summary>
        public Wind wind;
        /// <summary>The floor (world y) the piece drapes on.</summary>
        public float groundY = float.MinValue;

        /// <param name="mesh">the part's mesh, in <paramref name="bone"/>'s space</param>
        /// <param name="bone">the transform the mesh rides</param>
        /// <param name="rig">the fighter rig's root (bind orientation: where "hanging as drawn" points in the world)</param>
        /// <param name="root">the tie point, in <paramref name="bone"/>'s space</param>
        /// <param name="feel">the part's preset (<see cref="SoftPresets"/>)</param>
        /// <param name="seed">a phase offset, so neighbouring pieces do not wave in step</param>
        public FlowField(Mesh mesh, Transform bone, Transform rig, Vector2 root, ChainFeel feel, float seed = 0f, ulong templateId = 0, MeshRenderer renderer = null, bool gpu = false)
        {
            _mesh = mesh;
            _renderer = renderer;
            _gpu = gpu && renderer != null;
            if (_gpu) _mpb = new MaterialPropertyBlock();
            else _mesh.MarkDynamic();
            _bone = bone;
            _rig = rig;
            _root = root;
            _seed = seed;

            BindData bd = null;
            var key = (templateId, System.BitConverter.SingleToInt32Bits(root.x), System.BitConverter.SingleToInt32Bits(root.y));
            if (templateId != 0) _bindCache.TryGetValue(key, out bd);
            if (bd == null)
            {
                var baseVerts = mesh.vertices;
                int n = baseVerts.Length;
                var wArr = new float[n]; var w2Arr = new float[n];
                var phi1 = new float[n]; var phi2 = new float[n];
                var dxArr = new float[n]; var dyArr = new float[n];
                var uv1 = new Vector3[n];

                Vector2 mean = Vector2.zero;
                float reach = 1e-4f;
                for (int i = 0; i < n; i++)
                {
                    float dxi = baseVerts[i].x - root.x, dyi = baseVerts[i].y - root.y;
                    dxArr[i] = dxi; dyArr[i] = dyi;
                    mean.x += dxi; mean.y += dyi;
                    float m = Mathf.Sqrt(dxi * dxi + dyi * dyi);
                    if (m > reach) reach = m;
                }
                Vector2 axis = n > 0 && mean.sqrMagnitude > 1e-10f ? (mean / n).normalized : Vector2.down;
                float along = 1e-4f;
                for (int i = 0; i < n; i++)
                {
                    float dot = dxArr[i] * axis.x + dyArr[i] * axis.y;
                    if (dot > along) along = dot;
                }
                float invAlong = 1f / along, invReachHalf = 0.5f / reach;
                for (int i = 0; i < n; i++)
                {
                    float dxi = dxArr[i], dyi = dyArr[i];
                    float dot = dxi * axis.x + dyi * axis.y;
                    float mag = Mathf.Sqrt(dxi * dxi + dyi * dyi);
                    float t = Mathf.Clamp01(Mathf.Max(dot * invAlong, mag * invReachHalf));
                    float wi = KMath.Smooth01(Mathf.InverseLerp(0.03f, 1f, t));
                    float phi = Mathf.Atan2(axis.x * dyi - axis.y * dxi, dot);
                    wArr[i] = wi;
                    w2Arr[i] = wi * wi;
                    phi1[i] = phi * 1.5f - t * 4.4f;
                    phi2[i] = phi * 2.6f - t * 7.2f;
                    uv1[i] = new Vector3(wi, phi1[i], phi2[i]);
                }
                var rb = mesh.bounds;
                var pb = rb;
                pb.Expand(new Vector3(reach * 1.4f, reach * 1.4f, 0f));
                bd = new BindData
                {
                    baseVerts = baseVerts, uv1 = uv1, w = wArr, w2 = w2Arr, phi1 = phi1, phi2 = phi2,
                    dx = dxArr, dy = dyArr, axis = axis, reach = reach, along = along, restBounds = rb, paddedBounds = pb,
                };
                if (templateId != 0) _bindCache[key] = bd;
            }

            _base = bd.baseVerts;
            _out = _gpu ? null : new Vector3[_base.Length];
            _w = bd.w; _w2 = bd.w2; _phi1 = bd.phi1; _phi2 = bd.phi2;
            _dx = bd.dx; _dy = bd.dy; _axis = bd.axis; _reach = bd.reach; _along = bd.along; _restBounds = bd.restBounds;

            if (_gpu && !ReferenceEquals(bd.uvBakedOn, mesh))
            {
                mesh.SetUVs(1, bd.uv1);
                mesh.bounds = bd.paddedBounds;
                bd.uvBakedOn = mesh;
            }

            // the preset as spring, swing, wave and hang (smooth flowing wave and graceful damping)
            float loose = 1f - Mathf.Clamp01(feel.stiffRoot);
            _k = 40f + 300f * feel.stiffRoot;
            _damp = 2f * Mathf.Sqrt(_k) * 0.62f;
            _swing = 5f * feel.drag * loose;
            _maxAng = 12f + 60f * loose * loose;
            _wave = 2.8f * feel.breeze;
            _hang = Mathf.Clamp01(feel.gravity / 9f) * loose;
            _windGain = 1.6f * feel.drag;
            _angLag = 0.06f * loose;
            Reset();
        }

        /// <summary>How far the piece reaches from its root (bone units).</summary>
        public float Reach => _reach;

        /// <summary>The piece's axis from its root (bone space, unit).</summary>
        public Vector2 Axis => _axis;

        /// <summary>
        /// A world-space jolt (m/s) from a hit, a knockdown or a landing: the free end is flung with it, the root stays tied. Held
        /// through hit-stop and spent on the next tick.
        /// </summary>
        public void AddImpulse(Vector2 worldImpulse, float tipBias = 1f)
        {
            _pendingImpulse += worldImpulse;
            _pendingTipBias = Mathf.Max(0f, tipBias);
        }

        /// <summary>Stamps the current GPU flow uniforms onto <paramref name="mpb"/> (shared by FighterRig, RaikonAura and frozen Ghosts).</summary>
        public void ApplyTo(MaterialPropertyBlock mpb)
        {
            mpb.SetVector(MeshKit.PropFlowA, FlowA);
            mpb.SetVector(MeshKit.PropFlowB, FlowB);
            mpb.SetVector(MeshKit.PropFlowC, FlowC);
        }

        /// <summary>Bakes this field's per-vertex GPU flow weights (TEXCOORD1) onto an alternate mesh (e.g. a simplified silhouette) in the same bone space.</summary>
        public void BakeFlowUvTo(Mesh m)
        {
            if (m == null) return;
            var verts = m.vertices;
            int n = verts.Length;
            var uv1 = new Vector3[n];
            float invAlong = 1f / _along, invReachHalf = 0.5f / _reach;
            for (int i = 0; i < n; i++)
            {
                float dxi = verts[i].x - _root.x, dyi = verts[i].y - _root.y;
                float dot = dxi * _axis.x + dyi * _axis.y;
                float mag = Mathf.Sqrt(dxi * dxi + dyi * dyi);
                float t = Mathf.Clamp01(Mathf.Max(dot * invAlong, mag * invReachHalf));
                float wi = KMath.Smooth01(Mathf.InverseLerp(0.03f, 1f, t));
                float phi = Mathf.Atan2(_axis.x * dyi - _axis.y * dxi, dot);
                uv1[i] = new Vector3(wi, phi * 1.5f - t * 4.4f, phi * 2.6f - t * 7.2f);
            }
            m.SetUVs(1, uv1);
            var b = m.bounds;
            b.Expand(new Vector3(_reach * 1.4f, _reach * 1.4f, 0f));
            m.bounds = b;
        }

        void PushMpb()
        {
            if (_renderer == null) return;
            _renderer.GetPropertyBlock(_mpb);
            ApplyTo(_mpb);
            _renderer.SetPropertyBlock(_mpb);
        }

        /// <summary>Back to the drawn shape (a round reset, or recovery from a bad frame).</summary>
        public void Reset()
        {
            _lag = _lagVel = 0f;
            _wavePhase = 0f;
            _trail = _trailVel = Vector2.zero;
            _bodyVel = Vector2.zero;
            _pendingImpulse = Vector2.zero;
            _hasPrev = false;
            _angVel = 0f;
            if (_gpu)
            {
                FlowA = new Vector4(_root.x, _root.y, 0f, 0f);
                FlowB = Vector4.zero;
                FlowC = new Vector4(0f, -1e9f, 1f, 0f);
                PushMpb();
                return;
            }
            System.Array.Copy(_base, _out, _base.Length);
            _mesh.SetVertices(_out);
            _mesh.bounds = _restBounds;
        }

        static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

        /// <param name="bodyVel">the world velocity of the body (m/s), as the cloth and chains take it</param>
        /// <param name="deform">Keep the spring current on an inactive costume layer without rewriting its mesh.</param>
        public void Tick(float dt, float facing, Vector2 bodyVel = default, bool deform = true)
        {
            if (dt <= 0f) return;      // hit-stop: hold still, keep the jolt for later
            _time += dt;
            dt = Mathf.Min(dt, 1f / 20f);

            Matrix4x4 m = _bone.localToWorldMatrix;
            Matrix4x4 inv = m.inverse;
            float det = m.m00 * m.m11 - m.m01 * m.m10;
            float mirror = det < 0f ? -1f : 1f;
            Vector2 axisW = ((Vector2)m.MultiplyVector(_axis)).normalized;
            Vector2 rootW = m.MultiplyPoint3x4(_root);

            // the bone's turning (world deg/s); a paper-flip turn mirrors the frame: start the count again
            float ang = Mathf.Atan2(m.m10, m.m00) * Mathf.Rad2Deg;
            if (!_hasPrev || mirror != _mirror) { _prevAng = ang; _angVel = 0f; _hasPrev = true; _mirror = mirror; }
            _angVel = Mathf.Lerp(_angVel, Mathf.Clamp(Mathf.DeltaAngle(_prevAng, ang) / dt, -900f, 900f), 0.5f);
            _prevAng = ang;
            _bodyVel = Vector2.Lerp(_bodyVel, bodyVel, 1f - Mathf.Exp(-12f * dt));

            // the drives, in world degrees (anticlockwise on screen): the air drags the free end back from the motion, the wind blows
            // it along, gravity keeps it hanging as drawn while the body tilts, and it lags behind the bone's turning
            Vector2 windV = wind.IsCalm ? Vector2.zero : wind.At(_time, rootW.x);
            float windBoost = 1f + Mathf.Clamp(windV.magnitude * 0.10f, 0f, 0.75f);
            _wavePhase += dt * (1f + Mathf.Clamp((windBoost - 1f) * 0.28f, 0f, 0.28f));
            Vector2 restW = _rig != null ? ((Vector2)_rig.localToWorldMatrix.MultiplyVector(_axis)).normalized : axisW;
            float hang = Vector2.SignedAngle(axisW, restW) * _hang;
            float drive = Cross(axisW, -_bodyVel) * _swing + Cross(axisW, windV) * _windGain + hang - _angVel * _angLag;
            float target = Mathf.Clamp(drive, -_maxAng, _maxAng) * mirror;        // world turn to the bone's own turn

            // a jolt: a kick to the swing and to the trail, harder on a long loose piece
            if (_pendingImpulse.sqrMagnitude > 1e-6f)
            {
                Vector2 imp = Vector2.ClampMagnitude(_pendingImpulse, 26f);
                float tip = Mathf.Lerp(0.6f, 1.2f, Mathf.Clamp01(_pendingTipBias - 0.5f));
                _lagVel += Mathf.Clamp(Cross(axisW, imp) * 42f * tip * (_swing / 9f + 0.35f), -700f, 700f) * mirror;
                Vector2 impLocal = inv.MultiplyVector(imp);
                _trailVel += Vector2.ClampMagnitude(impLocal * 0.05f, 0.6f);
                _pendingImpulse = Vector2.zero;
            }

            Vector2 vLocal = inv.MultiplyVector(_bodyVel);
            Vector2 tt = Vector2.ClampMagnitude(-vLocal * 0.006f * (_swing / 9f), 0.05f * _reach);
            if (!wind.IsCalm) tt += Vector2.ClampMagnitude((Vector2)inv.MultiplyVector(windV) * 0.003f * _windGain, 0.04f * _reach);
            int steps = Mathf.Max(1, Mathf.CeilToInt(dt / 0.008f));
            float h = dt / steps;
            for (int s = 0; s < steps; s++)
            {
                _lagVel += ((target - _lag) * _k - _lagVel * _damp) * h;
                _lag += _lagVel * h;
                _trailVel += ((tt - _trail) * 150f - _trailVel * 13f) * h;
                _trail += _trailVel * h;
            }
            if (!Finite(_lag) || !Finite(_lagVel) || !Finite(_trail.x) || !Finite(_trail.y) || !Finite(_trailVel.x) || !Finite(_trailVel.y))
            {
                Reset();
                return;
            }

            if (!deform) return;
            // Smooth outward-travelling wind wave: slow swell and phase-locked ripple flowing from root to free end
            float gust = (Mathf.PerlinNoise(_time * 0.22f, 3.7f + _seed) - 0.5f) * 0.9f * _wave * windBoost;
            float amp = _wave * windBoost;
            float amp2 = amp * 0.18f;
            float tm = _wavePhase + _seed;
            float tm1 = tm * 1.20f, tm2 = tm * 1.95f;
            float lagGust = _lag + gust;
            float rx = _root.x, ry = _root.y, tx = _trail.x, ty = _trail.y;
            const float d2r = Mathf.Deg2Rad;
            if (_gpu)
            {
                float floorClamp = -1e9f;
                if (groundY > float.MinValue * 0.5f)
                {
                    float floor = groundY + 0.02f;
                    float reachW = ((Vector2)m.MultiplyVector(new Vector2(_reach, 0f))).magnitude + 0.1f;
                    if (rootW.y - reachW < floor) floorClamp = floor;
                }
                FlowA = new Vector4(rx, ry, tx, ty);
                FlowB = new Vector4(lagGust * d2r, amp * d2r, amp2 * d2r, tm1);
                FlowC = new Vector4(tm2, floorClamp, 1f, 0f);
                PushMpb();
                return;
            }
            int n = _base.Length;
            float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue;
            for (int i = 0; i < n; i++)
            {
                float w = _w[i];
                float ox, oy;
                if (w <= 0.0005f)
                {
                    ox = _base[i].x; oy = _base[i].y;
                }
                else
                {
                    float wave = Mathf.Sin(tm1 + _phi1[i]) * amp + Mathf.Sin(tm2 + _phi2[i]) * amp2;
                    float a = (lagGust + wave) * w * d2r;
                    float cs = Mathf.Cos(a), sn = Mathf.Sin(a);
                    float dxi = _dx[i], dyi = _dy[i], w2 = _w2[i];
                    ox = rx + dxi * cs - dyi * sn + tx * w2;
                    oy = ry + dxi * sn + dyi * cs + ty * w2;
                }
                _out[i] = new Vector3(ox, oy, 0f);
                if (ox < minX) minX = ox; if (ox > maxX) maxX = ox;
                if (oy < minY) minY = oy; if (oy > maxY) maxY = oy;
            }

            // drape on the floor: nothing that moves goes under it (only checked when the piece can reach it)
            if (groundY > float.MinValue * 0.5f)
            {
                float floor = groundY + 0.02f;
                float reachW = ((Vector2)m.MultiplyVector(new Vector2(_reach, 0f))).magnitude + 0.1f;
                if (rootW.y - reachW < floor)
                {
                    minX = float.MaxValue; maxX = float.MinValue; minY = float.MaxValue; maxY = float.MinValue;
                    for (int i = 0; i < n; i++)
                    {
                        Vector3 p = m.MultiplyPoint3x4(_out[i]);
                        if (p.y < floor)
                        {
                            p.y = floor;
                            Vector3 q = inv.MultiplyPoint3x4(p);
                            _out[i] = new Vector3(q.x, q.y, 0f);
                        }
                        float ox = _out[i].x, oy = _out[i].y;
                        if (ox < minX) minX = ox; if (ox > maxX) maxX = ox;
                        if (oy < minY) minY = oy; if (oy > maxY) maxY = oy;
                    }
                }
            }
            _mesh.SetVertices(_out);
            if (n > 0)
            {
                var b = new Bounds();
                b.SetMinMax(new Vector3(minX, minY, 0f), new Vector3(maxX, maxY, 0f));
                _mesh.bounds = b;
            }
        }

        static bool Finite(float f) => !float.IsNaN(f) && !float.IsInfinity(f);
    }
}
