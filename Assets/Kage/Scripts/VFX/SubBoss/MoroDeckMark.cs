using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The deck Moro has charged, drawn plainly (SAN-344): dots that lie there as a warning and run together, and then one thin jagged line that bites. The shape says which it is, so nobody has to know the
    /// colours apart. White at heart in a dark line, so that it stands on a pale yellow floor; nothing round about it and nothing that drifts, which is Shiranui's ghost fire.
    /// <para>It rides its hazard and goes with it. The effects ticket may put its own under the same cues (<see cref="MoroCues"/>).</para>
    /// </summary>
    public sealed class MoroDeckMark : MonoBehaviour
    {
        /// <summary>The current: white, the pale green of his glaze round it, and the dark edge that carries it on a light ground.</summary>
        internal static readonly Color Core = KMath.Hex("#FFFFFF"), Glaze = KMath.Hex("#A8F0D2"), Edge = KMath.Hex("#0E4A3C");
        /// <summary>Seconds a jag stands before it is struck anew: three frames, as every lightning of the game.</summary>
        const float Again = 0.05f;
        const int Order = 40;

        Hazard _of;
        Mesh _mesh;
        MeshRenderer _r;
        Vector2 _a, _b;
        float _bow, _left, _t, _next, _warns;
        int _strike;
        readonly System.Collections.Generic.List<Vector3> _v = new();
        readonly System.Collections.Generic.List<Color> _c = new();
        readonly System.Collections.Generic.List<int> _i = new();

        /// <summary>The cue of a stretch: <c>follow</c> is its hazard, <c>size</c> its box, <c>seconds</c> how long it warns.</summary>
        internal static void Play(Vector2 pos, in CueArgs a)
        {
            if (a.follow == null) return;
            var m = Make(a.follow);
            m._of = a.follow.GetComponent<Hazard>();
            m._warns = Mathf.Max(0.05f, a.seconds);
            (m._a, m._b) = (new Vector2(-a.size.x * 0.5f, 0f), new Vector2(a.size.x * 0.5f, 0f));
        }

        /// <summary>One discharge between two places in the world.</summary>
        internal static void Flash(Fighter owner, Vector2 from, Vector2 to, float seconds, float bow = 0f)
        {
            if (owner == null || owner.transform.parent == null) return;
            var m = Make(owner.transform.parent);
            (m._a, m._b, m._bow, m._left) = ((Vector2)m.transform.InverseTransformPoint(from), (Vector2)m.transform.InverseTransformPoint(to), bow, seconds);
        }

        static MoroDeckMark Make(Transform under)
        {
            var m = new GameObject("Live deck").AddComponent<MoroDeckMark>();
            m.transform.SetParent(under, false);
            m._mesh = new Mesh { name = "Live deck" };
            m._mesh.MarkDynamic();
            m._r = MeshKit.MakeRenderer("Current", m.transform, m._mesh, MeshKit.Alpha, Vfx.Order - Order);
            return m;
        }

        void Update()
        {
            _t += Time.deltaTime;
            if (_of == null && _left > 0f && _t >= _left) { Destroy(gameObject); return; }
            if (_t < _next) return;
            _next = _t + Again;
            _strike++;
            _v.Clear(); _c.Clear(); _i.Clear();
            if (_of != null && !_of.Struck) Dots(Mathf.Clamp01(_t / _warns));
            else if (_of == null || !Stutters()) Line();
            _mesh.Clear();
            _mesh.SetVertices(_v);
            _mesh.SetColors(_c);
            _mesh.SetTriangles(_i, 0);
        }

        /// <summary>In its last half second it is there on every other strike.</summary>
        bool Stutters() => _of != null && _of.Age > _of.TelegraphFrames + MoroFloor.Live - MoroFloor.Dies && _strike % 3 == 0;

        /// <summary>The warning: dots with a dark rim that grow toward each other until they all but touch.</summary>
        void Dots(float u)
        {
            float run = (_b - _a).magnitude;
            int count = Mathf.Max(4, Mathf.RoundToInt(run / 0.16f));
            float step = run / count, half = Mathf.Lerp(0.026f, step * 0.42f, u * u);
            bool lit = _strike % (u > 0.7f ? 2 : 6) < (u > 0.7f ? 1 : 4);
            for (int k = 0; k < count; k++)
            {
                float x = _a.x + (k + 0.5f) * step;
                Box(x, half + 0.018f, 0.075f, Edge);
                Box(x, half, 0.050f, lit ? Core : Glaze);
            }
        }

        void Box(float x, float half, float high, Color c)
        {
            float low = (0.075f - high) * 0.5f;
            Quad(new Vector2(x - half, low), new Vector2(x + half, low), new Vector2(x + half, low + high), new Vector2(x - half, low + high), c);
        }

        /// <summary>What bites: one jagged line from end to end, with short spikes out of it, in three thicknesses one over the other.</summary>
        void Line()
        {
            float run = (_b - _a).magnitude;
            int n = Mathf.Max(5, Mathf.RoundToInt(run / 0.11f));
            var p = new Vector2[n + 1];
            Vector2 on = (_b - _a) / Mathf.Max(0.01f, run), off = new(-on.y, on.x);
            if (off.y < 0f) off = -off;
            for (int k = 0; k <= n; k++)
            {
                float u = k / (float)n, room = Mathf.Min(1f, Mathf.Min(k, n - k) / 1.5f);
                p[k] = Vector2.Lerp(_a, _b, u) + off * (_bow * 4f * u * (1f - u) + (0.055f + 0.055f * Noise(k, 0)) * room + 0.02f);
            }
            foreach (var (wide, c) in new[] { (0.030f, Edge), (0.018f, Glaze), (0.008f, Core) })
            {
                for (int k = 0; k < n; k++) Stroke(p[k], p[k + 1], wide, wide, c);
                for (int k = 1; k < n; k++)
                {
                    float up = Noise(k, 7);
                    if (up < 0.45f) continue;
                    var top = p[k] + off * (0.10f + 0.16f * up) + on * (0.06f * Noise(k, 13));
                    Stroke(p[k], top, wide * 0.8f, 0.002f, c);
                }
            }
        }

        void Stroke(Vector2 a, Vector2 b, float wide, float end, Color c)
        {
            var side = b - a;
            side = new Vector2(-side.y, side.x).normalized;
            Quad(a - side * wide, b - side * end, b + side * end, a + side * wide, c);
        }

        void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color paint)
        {
            int k = _v.Count;
            _v.Add(a); _v.Add(b); _v.Add(c); _v.Add(d);
            var lit = MeshKit.L(paint);
            for (int j = 0; j < 4; j++) _c.Add(lit);
            _i.Add(k); _i.Add(k + 2); _i.Add(k + 1); _i.Add(k); _i.Add(k + 3); _i.Add(k + 2);
        }

        /// <summary>-1 to 1, another for every strike. A picture's own scatter: no dice of the fight are thrown for it.</summary>
        float Noise(int k, int salt) => Mathf.Repeat(Mathf.Sin(k * 12.9898f + salt * 4.1f + _strike * 78.233f) * 43758.547f, 1f) * 2f - 1f;

        void OnDestroy()
        {
            if (_mesh != null) Destroy(_mesh);
        }
    }
}
