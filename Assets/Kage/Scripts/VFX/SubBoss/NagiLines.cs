using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>A mesh of lines and open rings, made anew every frame: what Nagi's rings, the hush and the ripples are drawn with (SAN-345). Places are the world's if its parent stands at the origin.</summary>
    sealed class NagiLines
    {
        readonly Mesh _mesh;
        readonly Transform _on;
        readonly List<Vector3> _v = new();
        readonly List<Color> _c = new();
        readonly List<int> _i = new();
        Vector2 _off;

        NagiLines(Mesh mesh, Transform on) => (_mesh, _on) = (mesh, on);

        /// <summary><paramref name="order"/> is over the effects' own.</summary>
        internal static NagiLines On(Transform on, string name, int order)
        {
            var mesh = new Mesh { name = name };
            mesh.MarkDynamic();
            var r = MeshKit.MakeRenderer(name + " lines", on, mesh, MeshKit.Alpha, Vfx.Order + order);
            r.gameObject.AddComponent<Owner>().mesh = mesh;
            return new NagiLines(mesh, on);
        }

        /// <summary>The mesh goes with the picture.</summary>
        sealed class Owner : MonoBehaviour
        {
            internal Mesh mesh;
            void OnDestroy() { if (mesh != null) Destroy(mesh); }
        }

        internal void Begin()
        {
            _v.Clear(); _c.Clear(); _i.Clear();
            _off = _on.position;
        }

        internal void End()
        {
            _mesh.Clear();
            _mesh.SetVertices(_v);
            _mesh.SetColors(_c);
            _mesh.SetTriangles(_i, 0);
            _mesh.RecalculateBounds();
        }

        internal void Line(Vector2 a, Vector2 b, float half, Color paint, float alpha)
        {
            var side = b - a;
            side = new Vector2(-side.y, side.x).normalized * half;
            Quad(a - side, b - side, b + side, a + side, paint, alpha);
        }

        /// <summary>An open ring: an ellipse <paramref name="rx"/> by <paramref name="ry"/>, turned by <paramref name="lean"/> degrees, its line twice <paramref name="half"/> thick.</summary>
        internal void Ring(Vector2 at, float rx, float ry, float lean, float half, Color paint, float alpha)
        {
            const int n = 28;
            float cos = Mathf.Cos(lean * Mathf.Deg2Rad), sin = Mathf.Sin(lean * Mathf.Deg2Rad);
            int first = _v.Count;
            var c = MeshKit.L(paint);
            c.a = Mathf.Clamp01(alpha) * paint.a;
            for (int k = 0; k <= n; k++)
            {
                float u = k * Mathf.PI * 2f / n;
                var p = new Vector2(Mathf.Cos(u) * rx, Mathf.Sin(u) * ry);
                var o = new Vector2(Mathf.Cos(u) / Mathf.Max(0.01f, rx), Mathf.Sin(u) / Mathf.Max(0.01f, ry)).normalized * half;
                _v.Add(Turned(at, p + o, cos, sin));
                _v.Add(Turned(at, p - o, cos, sin));
                _c.Add(c); _c.Add(c);
                if (k == n) break;
                int i = first + k * 2;
                _i.Add(i); _i.Add(i + 1); _i.Add(i + 3); _i.Add(i); _i.Add(i + 3); _i.Add(i + 2);
            }
        }

        Vector3 Turned(Vector2 at, Vector2 p, float cos, float sin) => at + new Vector2(p.x * cos - p.y * sin, p.x * sin + p.y * cos) - _off;

        void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color paint, float alpha)
        {
            int k = _v.Count;
            _v.Add(a - _off); _v.Add(b - _off); _v.Add(c - _off); _v.Add(d - _off);
            var lit = MeshKit.L(paint);
            lit.a = Mathf.Clamp01(alpha) * paint.a;
            for (int j = 0; j < 4; j++) _c.Add(lit);
            _i.Add(k); _i.Add(k + 2); _i.Add(k + 1); _i.Add(k); _i.Add(k + 3); _i.Add(k + 2);
        }
    }
}
