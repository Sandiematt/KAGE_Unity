using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace Kage
{
    /// <summary>
    /// Procedural geometry: polygon triangulation (ear clipping), outline growth, rings, discs,
    /// and the shared unlit materials. Everything visible in KAGE is built from these meshes.
    /// </summary>
    public static class MeshKit
    {
        static Shader _shader;
        static Material _alpha, _additive, _softAdd, _softAlpha;
        static Texture2D _softDot;

        public static readonly int PropColor = Shader.PropertyToID("_Color");
        public static readonly int PropFlashColor = Shader.PropertyToID("_FlashColor");
        public static readonly int PropFlash = Shader.PropertyToID("_Flash");
        public static readonly int PropFlowA = Shader.PropertyToID("_FlowA");
        public static readonly int PropFlowB = Shader.PropertyToID("_FlowB");
        public static readonly int PropFlowC = Shader.PropertyToID("_FlowC");
        static readonly int PropSrcBlend = Shader.PropertyToID("_SrcBlend");
        static readonly int PropDstBlend = Shader.PropertyToID("_DstBlend");
        public static readonly int PropMainTex = Shader.PropertyToID("_MainTex");

        [StructLayout(LayoutKind.Explicit)]
        struct FloatBits { [FieldOffset(0)] public float f; [FieldOffset(0)] public uint u; }
        static uint FBits(float v) => new FloatBits { f = v == 0f ? 0f : v }.u;

        readonly struct MeshKey : IEquatable<MeshKey>
        {
            public readonly ulong h1, h2;
            public readonly int count, tag;
            public MeshKey(ulong h1, ulong h2, int count, int tag) { this.h1 = h1; this.h2 = h2; this.count = count; this.tag = tag; }
            public bool Equals(MeshKey o) => h1 == o.h1 && h2 == o.h2 && count == o.count && tag == o.tag;
            public override bool Equals(object o) => o is MeshKey k && Equals(k);
            public override int GetHashCode() => (int)(h1 ^ (h1 >> 32) ^ (h2 * 31UL) ^ (uint)(count * 397 + tag));
        }

        readonly struct RefOffsetKey : IEquatable<RefOffsetKey>
        {
            public readonly object src;
            public readonly uint ox, oy;
            public RefOffsetKey(object src, Vector2 off) { this.src = src; ox = FBits(off.x); oy = FBits(off.y); }
            public bool Equals(RefOffsetKey o) => ReferenceEquals(src, o.src) && ox == o.ox && oy == o.oy;
            public override bool Equals(object o) => o is RefOffsetKey k && Equals(k);
            public override int GetHashCode() => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(src) ^ (int)(ox * 397u ^ oy);
        }

        public sealed class MeshTemplate
        {
            public ulong id;
            public Vector3[] verts;
            public Color[] cols;
            public Vector2[] uvs;
            public int[] tris;
            public Bounds bounds;
            public IndexFormat indexFormat;
            public Mesh sharedMesh;

            public Mesh GetShared(string name)
            {
                if (sharedMesh != null) return sharedMesh;
                sharedMesh = CreateMesh(name, dynamic: false);
                return sharedMesh;
            }

            public Mesh CreateDynamic(string name) => CreateMesh(name, dynamic: true);

            Mesh CreateMesh(string name, bool dynamic)
            {
                var m = new Mesh { name = name, indexFormat = indexFormat };
                if (dynamic) m.MarkDynamic();
                m.SetVertices(verts);
                if (cols != null && cols.Length == verts.Length) m.SetColors(cols);
                if (uvs != null && uvs.Length == verts.Length) m.SetUVs(0, uvs);
                m.SetTriangles(tris, 0, calculateBounds: false);
                m.bounds = bounds;
                return m;
            }
        }

        static readonly Dictionary<MeshKey, MeshTemplate> _tplByKey = new();
        static readonly Dictionary<RefOffsetKey, MeshTemplate> _tplByRef = new();
        static ulong _nextTemplateId = 1;

        /// <summary>Destroys a Unity object safely in both PlayMode and EditMode.</summary>
        public static void DestroySafe(UnityEngine.Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(obj);
            else UnityEngine.Object.DestroyImmediate(obj);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetCaches()
        {
            _shader = null; _alpha = _additive = _softAdd = _softAlpha = null; _softDot = null;
            _linear = -1;
            _textured.Clear();
            _tplByKey.Clear();
            _tplByRef.Clear();
        }

        static int _linear = -1;
        /// <summary>Colours are authored in sRGB; vertex colours must be linear in a linear-space project.</summary>
        public static Color L(Color c)
        {
            if (_linear < 0) _linear = QualitySettings.activeColorSpace == ColorSpace.Linear ? 1 : 0;
            return _linear == 1 ? c.linear : c;
        }

        public static Shader Shader
        {
            get
            {
                if (_shader == null) _shader = Shader.Find("Kage/Unlit");
                if (_shader == null) _shader = Shader.Find("Sprites/Default");
                return _shader;
            }
        }

        public static Material Alpha => Vfx.Voiced(_alpha != null ? _alpha : (_alpha = Base(BlendMode.SrcAlpha, BlendMode.OneMinusSrcAlpha, "Kage Alpha", null)));
        public static Material Additive => Vfx.Voiced(_additive != null ? _additive : (_additive = Base(BlendMode.SrcAlpha, BlendMode.One, "Kage Additive", null)));
        public static Material SoftAdditive => Vfx.Voiced(_softAdd != null ? _softAdd : (_softAdd = Base(BlendMode.SrcAlpha, BlendMode.One, "Kage Soft Additive", SoftDot)));
        public static Material SoftAlpha => Vfx.Voiced(_softAlpha != null ? _softAlpha : (_softAlpha = Base(BlendMode.SrcAlpha, BlendMode.OneMinusSrcAlpha, "Kage Soft Alpha", SoftDot)));

        static readonly Dictionary<Texture, Material> _textured = new();
        /// <summary>The alpha-blended material for parts painted on <paramref name="tex"/> (one per texture: Akari's PSB atlas).</summary>
        public static Material Textured(Texture tex)
        {
            if (_textured.TryGetValue(tex, out var m) && m != null) return Vfx.Voiced(m);
            return Vfx.Voiced(_textured[tex] = Base(BlendMode.SrcAlpha, BlendMode.OneMinusSrcAlpha, "Kage Painted " + tex.name, tex));
        }

        /// <summary>A new material, violet when it is made for an echo (Vfx.HollowOverride.cs).</summary>
        public static Material MakeMat(BlendMode src, BlendMode dst, string name, Texture tex) => Vfx.Own(Base(src, dst, name, tex));

        /// <summary>One that several share, in its own colours whoever asks first.</summary>
        internal static Material Base(BlendMode src, BlendMode dst, string name, Texture tex)
        {
            var m = new Material(Shader) { name = name, renderQueue = 3000 };
            if (m.HasProperty(PropSrcBlend))
            {
                m.SetFloat(PropSrcBlend, (float)src);
                m.SetFloat(PropDstBlend, (float)dst);
            }
            if (tex != null && m.HasProperty(PropMainTex)) m.SetTexture(PropMainTex, tex);
            return m;
        }

        /// <summary>Radial soft dot used by particles, glows and fog.</summary>
        public static Texture2D SoftDot
        {
            get
            {
                if (_softDot != null) return _softDot;
                const int n = 64;
                _softDot = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = "Kage SoftDot", wrapMode = TextureWrapMode.Clamp };
                var px = new Color32[n * n];
                for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - d);
                    a = a * a * (3f - 2f * a);
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
                _softDot.SetPixels32(px);
                _softDot.Apply();
                return _softDot;
            }
        }

        public static float SignedArea(IList<Vector2> p)
        {
            float a = 0f;
            for (int i = 0, j = p.Count - 1; i < p.Count; j = i++) a += (p[j].x * p[i].y - p[i].x * p[j].y);
            return a * 0.5f;
        }

        static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

        static bool InTri(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = Cross(b - a, p - a), d2 = Cross(c - b, p - b), d3 = Cross(a - c, p - c);
            bool neg = d1 < 0 || d2 < 0 || d3 < 0, pos = d1 > 0 || d2 > 0 || d3 > 0;
            return !(neg && pos);
        }

        /// <summary>
        /// An outline's points bucketed in a uniform grid (about two a cell), for <see cref="Triangulate"/>'s "is any vertex still in
        /// the ring inside this ear" question. Cells are found by the same floor for points and for the ear's box, so every point in
        /// the box is in a cell the query visits.
        /// </summary>
        readonly struct PointGrid
        {
            readonly float minX, minY, inv;
            readonly int w, h;
            readonly int[] start, items;

            public PointGrid(IList<Vector2> pts)
            {
                int n = pts.Count;
                float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
                for (int i = 0; i < n; i++)
                {
                    var p = pts[i];
                    if (p.x < x0) x0 = p.x; if (p.x > x1) x1 = p.x;
                    if (p.y < y0) y0 = p.y; if (p.y > y1) y1 = p.y;
                }
                float span = Mathf.Max(x1 - x0, y1 - y0, 1e-6f);
                int side = Mathf.Clamp(Mathf.CeilToInt(Mathf.Sqrt(n * 0.5f)), 1, 256);
                minX = x0; minY = y0; inv = side / span;
                w = Mathf.Min(side, Mathf.FloorToInt((x1 - x0) * inv) + 1);
                h = Mathf.Min(side, Mathf.FloorToInt((y1 - y0) * inv) + 1);
                start = new int[w * h + 1];
                items = new int[n];
                var cellOf = new int[n];
                for (int i = 0; i < n; i++) { int c = Cell(pts[i].x, minX, inv, w) + Cell(pts[i].y, minY, inv, h) * w; cellOf[i] = c; start[c + 1]++; }
                for (int c = 0; c < w * h; c++) start[c + 1] += start[c];
                var fill = new int[start.Length];
                Array.Copy(start, fill, start.Length);
                for (int i = 0; i < n; i++) items[fill[cellOf[i]]++] = i;
            }

            static int Cell(float v, float min, float inv, int count) => Mathf.Clamp((int)Mathf.Floor((v - min) * inv), 0, count - 1);

            /// <summary>The first point found in triangle a-b-c (edges included) that is still in the ring and not a corner; -1 for none.</summary>
            public int FirstInside(IList<Vector2> pts, bool[] gone, int ia, int ib, int ic)
            {
                Vector2 a = pts[ia], b = pts[ib], c = pts[ic];
                int cx0 = Cell(Mathf.Min(a.x, Mathf.Min(b.x, c.x)), minX, inv, w), cx1 = Cell(Mathf.Max(a.x, Mathf.Max(b.x, c.x)), minX, inv, w);
                int cy0 = Cell(Mathf.Min(a.y, Mathf.Min(b.y, c.y)), minY, inv, h), cy1 = Cell(Mathf.Max(a.y, Mathf.Max(b.y, c.y)), minY, inv, h);
                for (int cy = cy0; cy <= cy1; cy++)
                    for (int cx = cx0; cx <= cx1; cx++)
                    {
                        int cell = cx + cy * w;
                        for (int k = start[cell]; k < start[cell + 1]; k++)
                        {
                            int p = items[k];
                            if (gone[p] || p == ia || p == ib || p == ic) continue;
                            if (InTri(pts[p], a, b, c)) return p;
                        }
                    }
                return -1;
            }
        }

        /// <summary>Ear-clipping triangulation for simple (possibly concave) polygons.</summary>
        public static List<int> Triangulate(IList<Vector2> pts)
        {
            int n = pts.Count;
            var tris = new List<int>(n >= 3 ? (n - 2) * 3 : 0);
            if (n < 3) return tris;
            if (n == 3)
            {
                if (SignedArea(pts) > 0f) { tris.Add(0); tris.Add(1); tris.Add(2); }
                else { tris.Add(2); tris.Add(1); tris.Add(0); }
                return tris;
            }
            bool ccw = SignedArea(pts) > 0f;
            var prev = new int[n];
            var next = new int[n];
            int head;
            if (ccw)
            {
                head = 0;
                for (int i = 0; i < n; i++) { prev[i] = i == 0 ? n - 1 : i - 1; next[i] = i == n - 1 ? 0 : i + 1; }
            }
            else
            {
                head = n - 1;
                for (int i = 0; i < n; i++) { prev[i] = i == n - 1 ? 0 : i + 1; next[i] = i == 0 ? n - 1 : i - 1; }
            }

            // Circular doubly-linked list gives O(1) ear removal while preserving the exact scan order from head,
            // so the output triangles are index-for-index identical to the plain ear-clipping search.
            const int Unknown = -2, NotConvex = -1;
            var why = new int[n];
            var gone = new bool[n];
            for (int i = 0; i < n; i++) why[i] = Unknown;
            bool useGrid = n > 24;
            PointGrid grid = useGrid ? new PointGrid(pts) : default;

            int remaining = n, guard = 0;
            while (remaining > 3 && guard++ < 4000)
            {
                bool clipped = false;
                int ib = head;
                for (int step = 0; step < remaining; step++, ib = next[ib])
                {
                    int w = why[ib];
                    if (w == NotConvex || (w >= 0 && !gone[w])) continue;
                    int ia = prev[ib], ic = next[ib];
                    Vector2 a = pts[ia], b = pts[ib], c = pts[ic];
                    if ((b.x - a.x) * (c.y - b.y) - (b.y - a.y) * (c.x - b.x) <= 1e-9f) { why[ib] = NotConvex; continue; }
                    int blocker = -1;
                    if (useGrid)
                    {
                        blocker = grid.FirstInside(pts, gone, ia, ib, ic);
                    }
                    else
                    {
                        for (int p = next[ic]; p != ia; p = next[p])
                        {
                            if (InTri(pts[p], a, b, c)) { blocker = p; break; }
                        }
                    }
                    if (blocker >= 0) { why[ib] = blocker; continue; }
                    tris.Add(ia); tris.Add(ib); tris.Add(ic);
                    next[ia] = ic;
                    prev[ic] = ia;
                    if (ib == head) head = ic;
                    remaining--;
                    gone[ib] = true;
                    why[ia] = why[ic] = Unknown;
                    clipped = true;
                    break;
                }
                if (!clipped) break;
            }
            if (remaining >= 3)
            {
                int cur = next[head];
                int nxt = next[cur];
                while (nxt != head)
                {
                    tris.Add(head); tris.Add(cur); tris.Add(nxt);
                    cur = nxt;
                    nxt = next[cur];
                }
            }
            return tris;
        }

        /// <summary>Offsets a polygon outward by d along mitred vertex normals (used for rim/outline meshes).</summary>
        public static Vector2[] Grow(IList<Vector2> pts, float d)
        {
            int n = pts.Count;
            var res = new Vector2[n];
            float sign = SignedArea(pts) > 0f ? 1f : -1f;
            for (int i = 0; i < n; i++)
            {
                Vector2 p0 = pts[(i + n - 1) % n], p1 = pts[i], p2 = pts[(i + 1) % n];
                Vector2 e0 = (p1 - p0).normalized, e1 = (p2 - p1).normalized;
                Vector2 n0 = new Vector2(e0.y, -e0.x) * sign, n1 = new Vector2(e1.y, -e1.x) * sign;
                Vector2 m = n0 + n1;
                float ml = m.magnitude;
                m = ml < 1e-5f ? n0 : m / ml;
                float cos = Mathf.Max(0.35f, Vector2.Dot(m, n0));
                res[i] = p1 + m * (d / cos);
            }
            return res;
        }

        static void Mix(ref ulong h1, ref ulong h2, uint v)
        {
            h1 = (h1 ^ v) * 1099511628211UL;
            h2 = (h2 + 0x9E3779B97F4A7C15UL) ^ ((ulong)v * 0xBF58476D1CE4E5B9UL);
            h2 = (h2 << 13) | (h2 >> 51);
        }

        static Bounds ComputeBounds(Vector3[] v)
        {
            if (v.Length == 0) return default;
            float x0 = v[0].x, x1 = x0, y0 = v[0].y, y1 = y0, z0 = v[0].z, z1 = z0;
            for (int i = 1; i < v.Length; i++)
            {
                var p = v[i];
                if (p.x < x0) x0 = p.x; else if (p.x > x1) x1 = p.x;
                if (p.y < y0) y0 = p.y; else if (p.y > y1) y1 = p.y;
                if (p.z < z0) z0 = p.z; else if (p.z > z1) z1 = p.z;
            }
            var b = new Bounds();
            b.SetMinMax(new Vector3(x0, y0, z0), new Vector3(x1, y1, z1));
            return b;
        }

        static MeshTemplate GetPolyTemplate(IList<Vector2> pts, Color col)
        {
            ulong h1 = 14695981039346656037UL, h2 = 0x517CC1B727220A95UL;
            Color lc = L(col);
            Mix(ref h1, ref h2, FBits(lc.r)); Mix(ref h1, ref h2, FBits(lc.g));
            Mix(ref h1, ref h2, FBits(lc.b)); Mix(ref h1, ref h2, FBits(lc.a));
            int n = pts.Count;
            for (int i = 0; i < n; i++) { var p = pts[i]; Mix(ref h1, ref h2, FBits(p.x)); Mix(ref h1, ref h2, FBits(p.y)); }
            var key = new MeshKey(h1, h2, n, 1);
            if (_tplByKey.TryGetValue(key, out var tpl)) return tpl;

            var v = new Vector3[n];
            var c = new Color[n];
            for (int i = 0; i < n; i++) { v[i] = pts[i]; c[i] = lc; }
            var tri = Triangulate(pts);
            tpl = new MeshTemplate
            {
                id = _nextTemplateId++,
                verts = v, cols = c, tris = tri.ToArray(),
                bounds = ComputeBounds(v),
                indexFormat = n > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16,
            };
            _tplByKey[key] = tpl;
            return tpl;
        }

        static MeshTemplate GetPolyMultiTemplate(IList<(Vector2[] pts, Color col)> polys, Vector2 offset)
        {
            var refKey = new RefOffsetKey(polys, offset);
            if (_tplByRef.TryGetValue(refKey, out var byRef)) return byRef;

            ulong h1 = 14695981039346656037UL, h2 = 0x243F6A8885A308D3UL;
            Mix(ref h1, ref h2, FBits(offset.x)); Mix(ref h1, ref h2, FBits(offset.y));
            int totalV = 0, totalT = 0;
            for (int k = 0; k < polys.Count; k++)
            {
                var (pts, col) = polys[k];
                if (pts == null || pts.Length < 3) continue;
                totalV += pts.Length;
                totalT += (pts.Length - 2) * 3;
                Color lc = L(col);
                Mix(ref h1, ref h2, (uint)pts.Length);
                Mix(ref h1, ref h2, FBits(lc.r)); Mix(ref h1, ref h2, FBits(lc.g));
                Mix(ref h1, ref h2, FBits(lc.b)); Mix(ref h1, ref h2, FBits(lc.a));
                for (int i = 0; i < pts.Length; i++) { var p = pts[i]; Mix(ref h1, ref h2, FBits(p.x)); Mix(ref h1, ref h2, FBits(p.y)); }
            }
            var key = new MeshKey(h1, h2, totalV, 2);
            if (_tplByKey.TryGetValue(key, out var tpl))
            {
                _tplByRef[refKey] = tpl;
                return tpl;
            }

            var v = new Vector3[totalV];
            var c = new Color[totalV];
            var t = new List<int>(totalT);
            int vPos = 0;
            for (int k = 0; k < polys.Count; k++)
            {
                var (pts, col) = polys[k];
                if (pts == null || pts.Length < 3) continue;
                int b = vPos;
                Color lc = L(col);
                for (int i = 0; i < pts.Length; i++)
                {
                    v[vPos] = new Vector3(pts[i].x - offset.x, pts[i].y - offset.y, 0f);
                    c[vPos] = lc;
                    vPos++;
                }
                var tri = Triangulate(pts);
                for (int i = 0; i < tri.Count; i++) t.Add(b + tri[i]);
            }
            tpl = new MeshTemplate
            {
                id = _nextTemplateId++,
                verts = v, cols = c, tris = t.ToArray(),
                bounds = ComputeBounds(v),
                indexFormat = totalV > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16,
            };
            _tplByKey[key] = tpl;
            _tplByRef[refKey] = tpl;
            return tpl;
        }

        static MeshTemplate GetShiftedTemplate(Mesh src, Vector2 by)
        {
            var refKey = new RefOffsetKey(src, by);
            if (_tplByRef.TryGetValue(refKey, out var tpl)) return tpl;
            var v = src.vertices;
            for (int i = 0; i < v.Length; i++) v[i] += (Vector3)by;
            var uv = src.uv;
            tpl = new MeshTemplate
            {
                id = _nextTemplateId++,
                verts = v,
                cols = src.colors,
                uvs = uv != null && uv.Length == v.Length ? uv : null,
                tris = src.triangles,
                bounds = ComputeBounds(v),
                indexFormat = src.indexFormat,
            };
            _tplByRef[refKey] = tpl;
            return tpl;
        }

        public static Mesh Poly(IList<Vector2> pts, Color col, string name = "poly") =>
            GetPolyTemplate(pts, col).CreateDynamic(name);

        /// <summary>Cached immutable mesh for a rigid polygon part (shared across spawns, never mutated or destroyed per instance).</summary>
        public static Mesh PolyShared(IList<Vector2> pts, Color col, string name = "poly") =>
            GetPolyTemplate(pts, col).GetShared(name);

        /// <summary>Per-instance dynamic mesh cloned from the cached triangulated template (zero triangulation on repeat spawns).</summary>
        public static Mesh PolyDynamic(IList<Vector2> pts, Color col, string name, out ulong templateId)
        {
            var tpl = GetPolyTemplate(pts, col);
            templateId = tpl.id;
            return tpl.CreateDynamic(name);
        }

        /// <summary>Several polygons painted in list order into a single mesh (one draw call, stable overlap).</summary>
        public static Mesh PolyMulti(IList<(Vector2[] pts, Color col)> polys, Vector2 offset, string name = "multi") =>
            GetPolyMultiTemplate(polys, offset).CreateDynamic(name);

        /// <summary>Cached immutable mesh for a rigid multi-polygon part (shared across spawns, zero triangulation or allocation on repeat).</summary>
        public static Mesh PolyMultiShared(IList<(Vector2[] pts, Color col)> polys, Vector2 offset, string name = "multi") =>
            GetPolyMultiTemplate(polys, offset).GetShared(name);

        /// <summary>Cached immutable multi-polygon mesh returning its templateId (used for GPU-deformed FlowField parts).</summary>
        public static Mesh PolyMultiShared(IList<(Vector2[] pts, Color col)> polys, Vector2 offset, string name, out ulong templateId)
        {
            var tpl = GetPolyMultiTemplate(polys, offset);
            templateId = tpl.id;
            return tpl.GetShared(name);
        }

        /// <summary>Per-instance dynamic multi-polygon mesh cloned from the cached template (returns templateId for soft-body bind caching).</summary>
        public static Mesh PolyMultiDynamic(IList<(Vector2[] pts, Color col)> polys, Vector2 offset, string name, out ulong templateId)
        {
            var tpl = GetPolyMultiTemplate(polys, offset);
            templateId = tpl.id;
            return tpl.CreateDynamic(name);
        }

        /// <summary>A copy of a mesh moved by <paramref name="by"/> (a part's bind-space mesh made relative to its bone).</summary>
        public static Mesh Shifted(Mesh src, Vector2 by, string name) =>
            GetShiftedTemplate(src, by).CreateDynamic(name);

        public static Mesh ShiftedShared(Mesh src, Vector2 by, string name) =>
            GetShiftedTemplate(src, by).GetShared(name);

        public static Mesh ShiftedShared(Mesh src, Vector2 by, string name, out ulong templateId)
        {
            var tpl = GetShiftedTemplate(src, by);
            templateId = tpl.id;
            return tpl.GetShared(name);
        }

        public static Mesh ShiftedDynamic(Mesh src, Vector2 by, string name, out ulong templateId)
        {
            var tpl = GetShiftedTemplate(src, by);
            templateId = tpl.id;
            return tpl.CreateDynamic(name);
        }

        /// <summary>Polygon with a vertical colour gradient (bottom → top) in mesh space.</summary>
        public static Mesh PolyGradient(IList<Vector2> pts, Color bottom, Color top, string name = "polyGrad")
        {
            float y0 = float.MaxValue, y1 = float.MinValue;
            foreach (var p in pts) { y0 = Mathf.Min(y0, p.y); y1 = Mathf.Max(y1, p.y); }
            var m = new Mesh { name = name };
            var v = new Vector3[pts.Count];
            var c = new Color[pts.Count];
            for (int i = 0; i < pts.Count; i++)
            {
                v[i] = pts[i];
                c[i] = Color.Lerp(L(bottom), L(top), Mathf.InverseLerp(y0, y1, pts[i].y));
            }
            m.vertices = v;
            m.colors = c;
            m.SetTriangles(Triangulate(pts), 0);
            m.RecalculateBounds();
            return m;
        }

        public static Mesh Ring(Vector2 c, float rOuter, float rInner, Color col, int seg = 28, float a0 = 0f, float a1 = 360f)
        {
            col = L(col);
            var m = new Mesh { name = "ring" };
            var v = new List<Vector3>();
            var cs = new List<Color>();
            var t = new List<int>();
            for (int i = 0; i <= seg; i++)
            {
                float a = Mathf.Lerp(a0, a1, i / (float)seg) * Mathf.Deg2Rad;
                var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                v.Add(c + d * rOuter); v.Add(c + d * rInner);
                cs.Add(col); cs.Add(col);
                if (i < seg)
                {
                    int k = i * 2;
                    t.Add(k); t.Add(k + 1); t.Add(k + 2);
                    t.Add(k + 1); t.Add(k + 3); t.Add(k + 2);
                }
            }
            m.SetVertices(v); m.SetColors(cs); m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }

        public static Mesh Disc(Vector2 c, float r, Color inner, Color outer, int seg = 32, float sx = 1f, float sy = 1f)
        {
            inner = L(inner); outer = L(outer);
            var m = new Mesh { name = "disc" };
            var v = new List<Vector3> { c };
            var cs = new List<Color> { inner };
            var t = new List<int>();
            for (int i = 0; i <= seg; i++)
            {
                float a = i / (float)seg * Mathf.PI * 2f;
                v.Add(c + new Vector2(Mathf.Cos(a) * r * sx, Mathf.Sin(a) * r * sy));
                cs.Add(outer);
                if (i < seg) { t.Add(0); t.Add(i + 1); t.Add(i + 2); }
            }
            m.SetVertices(v); m.SetColors(cs); m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }

        public static Mesh Quad(float w, float h, Color col, bool uv = true)
        {
            col = L(col);
            var m = new Mesh { name = "quad" };
            m.vertices = new Vector3[] { new(-w / 2, -h / 2), new(w / 2, -h / 2), new(w / 2, h / 2), new(-w / 2, h / 2) };
            m.colors = new[] { col, col, col, col };
            if (uv) m.uv = new Vector2[] { new(0, 0), new(1, 0), new(1, 1), new(0, 1) };
            m.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            m.RecalculateBounds();
            return m;
        }

        /// <summary>Cached immutable star burst mesh for VFX contact flashes (zero per-hit mesh allocation).</summary>
        public static Mesh StarShared(int points, float rOuter, float rInner, Color core, Color tip)
        {
            core = L(core); tip = L(tip);
            ulong h1 = 14695981039346656037UL, h2 = 0x7F4A7C159E3779B9UL;
            Mix(ref h1, ref h2, (uint)points);
            Mix(ref h1, ref h2, FBits(rOuter)); Mix(ref h1, ref h2, FBits(rInner));
            Mix(ref h1, ref h2, FBits(core.r)); Mix(ref h1, ref h2, FBits(core.g)); Mix(ref h1, ref h2, FBits(core.b)); Mix(ref h1, ref h2, FBits(core.a));
            Mix(ref h1, ref h2, FBits(tip.r)); Mix(ref h1, ref h2, FBits(tip.g)); Mix(ref h1, ref h2, FBits(tip.b)); Mix(ref h1, ref h2, FBits(tip.a));
            var key = new MeshKey(h1, h2, points, 3);
            if (_tplByKey.TryGetValue(key, out var tpl)) return tpl.GetShared("star");
            int n = points * 2;
            var v = new Vector3[n + 2];
            var cs = new Color[n + 2];
            var t = new int[n * 3];
            v[0] = Vector3.zero;
            cs[0] = core;
            Color mid = Color.Lerp(core, tip, 0.5f);
            for (int i = 0; i <= n; i++)
            {
                float a = i / (float)n * Mathf.PI * 2f;
                float r = (i % 2 == 0) ? rOuter : rInner;
                v[i + 1] = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
                cs[i + 1] = i % 2 == 0 ? tip : mid;
                if (i < n) { int k = i * 3; t[k] = 0; t[k + 1] = i + 1; t[k + 2] = i + 2; }
            }
            tpl = new MeshTemplate { id = _nextTemplateId++, verts = v, cols = cs, tris = t, bounds = ComputeBounds(v) };
            _tplByKey[key] = tpl;
            return tpl.GetShared("star");
        }

        /// <summary>A star burst used for contact flashes.</summary>
        public static Mesh Star(int points, float rOuter, float rInner, Color core, Color tip)
        {
            core = L(core); tip = L(tip);
            var m = new Mesh { name = "star" };
            var v = new List<Vector3> { Vector3.zero };
            var cs = new List<Color> { core };
            var t = new List<int>();
            int n = points * 2;
            for (int i = 0; i <= n; i++)
            {
                float a = i / (float)n * Mathf.PI * 2f;
                float r = (i % 2 == 0) ? rOuter : rInner;
                v.Add(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r));
                cs.Add(i % 2 == 0 ? tip : Color.Lerp(core, tip, 0.5f));
                if (i < n) { t.Add(0); t.Add(i + 1); t.Add(i + 2); }
            }
            m.SetVertices(v); m.SetColors(cs); m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }

        public static MeshRenderer MakeRenderer(string name, Transform parent, Mesh mesh, Material mat, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.sortingOrder = order;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.lightProbeUsage = LightProbeUsage.Off;
            mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return mr;
        }

        public static void SetColor(Mesh m, Color c)
        {
            var cs = new Color[m.vertexCount];
            c = L(c);
            for (int i = 0; i < cs.Length; i++) cs[i] = c;
            m.colors = cs;
        }
    }

    /// <summary>
    /// A dynamic triangle-strip ribbon rebuilt every frame (scarf, weapon trails, limb smears).
    /// </summary>
    public class Ribbon
    {
        public readonly Mesh mesh;
        public readonly MeshRenderer renderer;
        readonly List<Vector3> _v = new();
        readonly List<Color> _c = new();
        readonly List<Vector2> _uv = new();
        readonly List<int> _t = new();
        int _stripStart;
        bool _hasGeo;
        int _prevVerts;
        bool _needUv;
        float _minX, _maxX, _minY, _maxY;

        static readonly Dictionary<int, (float[] cx, float[] sy)> _circleCache = new();

        public Ribbon(string name, Transform parent, Material mat, int order)
        {
            mesh = new Mesh { name = name };
            mesh.MarkDynamic();
            renderer = MeshKit.MakeRenderer(name, parent, mesh, mat, order);
            RefreshMaterialFlags(mat);
        }

        internal void RefreshMaterialFlags(Material mat)
        {
            _needUv = mat != null && (mat.shader != MeshKit.Shader || (mat.HasProperty(Shader.PropertyToID("_MainTex")) && mat.mainTexture != null));
        }

        public void Begin()
        {
            _v.Clear(); _c.Clear(); _t.Clear();
            if (_needUv) _uv.Clear();
            _stripStart = 0;
            _minX = float.MaxValue; _maxX = float.MinValue;
            _minY = float.MaxValue; _maxY = float.MinValue;
        }

        void ExpandBounds(float x, float y)
        {
            if (x < _minX) _minX = x; if (x > _maxX) _maxX = x;
            if (y < _minY) _minY = y; if (y > _maxY) _maxY = y;
        }

        /// <summary>Add a cross-section (left and right edge). Consecutive sections are joined.</summary>
        public void Add(Vector3 left, Vector3 right, Color cl, Color cr, float u = 0f)
        {
            int k = _v.Count;
            _v.Add(left); _v.Add(right);
            ExpandBounds(left.x, left.y);
            ExpandBounds(right.x, right.y);
            _c.Add(MeshKit.L(cl)); _c.Add(MeshKit.L(cr));
            if (_needUv) { _uv.Add(new Vector2(u, 0f)); _uv.Add(new Vector2(u, 1f)); }
            if (k - 2 >= _stripStart)
            {
                _t.Add(k - 2); _t.Add(k - 1); _t.Add(k);
                _t.Add(k - 1); _t.Add(k + 1); _t.Add(k);
            }
        }

        /// <summary>A cross-section with its own place in the texture, for a shader that reads something else than a colour out of <paramref name="raw"/>: it goes through as it is (Flames.cs).</summary>
        public void AddRaw(Vector3 left, Vector3 right, Vector2 uvLeft, Vector2 uvRight, Color raw)
        {
            int k = _v.Count;
            _v.Add(left); _v.Add(right);
            ExpandBounds(left.x, left.y);
            ExpandBounds(right.x, right.y);
            _c.Add(raw); _c.Add(raw);
            if (_needUv) { _uv.Add(uvLeft); _uv.Add(uvRight); }
            if (k - 2 >= _stripStart)
            {
                _t.Add(k - 2); _t.Add(k - 1); _t.Add(k);
                _t.Add(k - 1); _t.Add(k + 1); _t.Add(k);
            }
        }

        /// <summary>Break the strip so the next Add starts a new, unconnected strip.</summary>
        public void Break() { _stripStart = _v.Count; }

        public void AddTriangle(Vector3 a, Vector3 b, Vector3 c, Color ca, Color cb, Color cc)
        {
            int k = _v.Count;
            _v.Add(a); _v.Add(b); _v.Add(c);
            ExpandBounds(a.x, a.y); ExpandBounds(b.x, b.y); ExpandBounds(c.x, c.y);
            _c.Add(MeshKit.L(ca)); _c.Add(MeshKit.L(cb)); _c.Add(MeshKit.L(cc));
            if (_needUv) { _uv.Add(Vector2.zero); _uv.Add(Vector2.zero); _uv.Add(Vector2.zero); }
            _t.Add(k); _t.Add(k + 1); _t.Add(k + 2);
            _stripStart = _v.Count;
        }

        /// <summary>Appends a soft feathered ellipse (solid fan + alpha-0 outer ring) with cached trig and pre-linearized colour.</summary>
        public void AddSoftBlob(Vector2 c, float rx, float ry, Color col, float solid = 0.5f, int seg = 16)
        {
            if (col.a <= 0.003f || rx <= 0f || ry <= 0f) return;
            if (seg < 3) seg = 3;
            if (!_circleCache.TryGetValue(seg, out var tbl))
            {
                var cx = new float[seg + 1];
                var sy = new float[seg + 1];
                float step = Mathf.PI * 2f / seg;
                for (int i = 0; i <= seg; i++) { float a = i * step; cx[i] = Mathf.Cos(a); sy[i] = Mathf.Sin(a); }
                tbl = (cx, sy);
                _circleCache[seg] = tbl;
            }
            var cosT = tbl.cx; var sinT = tbl.sy;
            Color lc = MeshKit.L(col);
            Color le = new(lc.r, lc.g, lc.b, 0f);
            ExpandBounds(c.x - rx, c.y - ry);
            ExpandBounds(c.x + rx, c.y + ry);

            float srx = rx * solid, sry = ry * solid;
            int innerBase = -1;
            if (solid > 0.01f)
            {
                int centerIdx = _v.Count;
                _v.Add(new Vector3(c.x, c.y, 0f));
                _c.Add(lc);
                if (_needUv) _uv.Add(Vector2.zero);
                innerBase = _v.Count;
                for (int i = 0; i <= seg; i++)
                {
                    _v.Add(new Vector3(c.x + cosT[i] * srx, c.y + sinT[i] * sry, 0f));
                    _c.Add(lc);
                    if (_needUv) _uv.Add(Vector2.zero);
                }
                for (int i = 0; i < seg; i++)
                {
                    _t.Add(centerIdx); _t.Add(innerBase + i); _t.Add(innerBase + i + 1);
                }
            }
            int outerBase = _v.Count;
            if (innerBase < 0)
            {
                // solid <= 0.01: fan directly from center to outer rim
                int centerIdx = _v.Count;
                _v.Add(new Vector3(c.x, c.y, 0f));
                _c.Add(lc);
                if (_needUv) _uv.Add(Vector2.zero);
                outerBase = _v.Count;
                for (int i = 0; i <= seg; i++)
                {
                    _v.Add(new Vector3(c.x + cosT[i] * rx, c.y + sinT[i] * ry, 0f));
                    _c.Add(le);
                    if (_needUv) _uv.Add(Vector2.zero);
                }
                for (int i = 0; i < seg; i++)
                {
                    _t.Add(centerIdx); _t.Add(outerBase + i); _t.Add(outerBase + i + 1);
                }
            }
            else
            {
                for (int i = 0; i <= seg; i++)
                {
                    _v.Add(new Vector3(c.x + cosT[i] * rx, c.y + sinT[i] * ry, 0f));
                    _c.Add(le);
                    if (_needUv) _uv.Add(Vector2.zero);
                }
                for (int i = 0; i < seg; i++)
                {
                    int i0 = innerBase + i, i1 = i0 + 1;
                    int o0 = outerBase + i, o1 = o0 + 1;
                    _t.Add(i0); _t.Add(o0); _t.Add(i1);
                    _t.Add(o0); _t.Add(o1); _t.Add(i1);
                }
            }
            _stripStart = _v.Count;
        }

        public void End()
        {
            int vc = _v.Count;
            if (vc == 0)
            {
                if (!_hasGeo) return;
                _hasGeo = false;
                _prevVerts = 0;
                mesh.Clear();
                return;
            }
            _hasGeo = true;
            if (vc < _prevVerts)
            {
                mesh.SetTriangles(_t, 0, calculateBounds: false);
                mesh.SetVertices(_v);
                mesh.SetColors(_c);
                if (_needUv) mesh.SetUVs(0, _uv);
            }
            else
            {
                mesh.SetVertices(_v);
                mesh.SetColors(_c);
                if (_needUv) mesh.SetUVs(0, _uv);
                mesh.SetTriangles(_t, 0, calculateBounds: false);
            }
            _prevVerts = vc;
            var b = new Bounds();
            b.SetMinMax(new Vector3(_minX, _minY, -0.1f), new Vector3(_maxX, _maxY, 0.1f));
            mesh.bounds = b;
        }

        public int Count => _v.Count;
    }
}
