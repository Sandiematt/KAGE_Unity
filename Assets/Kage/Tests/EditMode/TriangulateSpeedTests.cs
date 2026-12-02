using System.Collections.Generic;
using System.Diagnostics;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// <see cref="MeshKit.Triangulate"/> remembers why a vertex is not an ear, so a traced rig builds in a fraction of the time
    /// (Raikon's ~100k outline points took 2.7 s and froze the loading stroke on the way to his fight). The independent source of
    /// truth is the plain ear-clipping search it replaced, kept here as it was: the triangles must be the same, index for index.
    /// </summary>
    public class TriangulateSpeedTests
    {
        /// <summary>The ear clipper as it was before: the first ear from the start of the ring, every vertex tested again each pass.</summary>
        static List<int> Plain(IList<Vector2> pts)
        {
            var tris = new List<int>();
            int n = pts.Count;
            if (n < 3) return tris;
            var idx = new List<int>(n);
            bool ccw = MeshKit.SignedArea(pts) > 0f;
            for (int i = 0; i < n; i++) idx.Add(ccw ? i : n - 1 - i);
            int guard = 0;
            while (idx.Count > 3 && guard++ < 4000)
            {
                bool clipped = false;
                for (int i = 0; i < idx.Count; i++)
                {
                    int ia = idx[(i + idx.Count - 1) % idx.Count], ib = idx[i], ic = idx[(i + 1) % idx.Count];
                    Vector2 a = pts[ia], b = pts[ib], c = pts[ic];
                    if (Cross(b - a, c - b) <= 1e-9f) continue;
                    bool inside = false;
                    for (int j = 0; j < idx.Count; j++)
                    {
                        int p = idx[j];
                        if (p == ia || p == ib || p == ic) continue;
                        if (InTri(pts[p], a, b, c)) { inside = true; break; }
                    }
                    if (inside) continue;
                    tris.Add(ia); tris.Add(ib); tris.Add(ic);
                    idx.RemoveAt(i);
                    clipped = true;
                    break;
                }
                if (!clipped) break;
            }
            for (int i = 1; i < idx.Count - 1; i++) { tris.Add(idx[0]); tris.Add(idx[i]); tris.Add(idx[i + 1]); }
            return tris;
        }

        static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

        static bool InTri(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = Cross(b - a, p - a), d2 = Cross(c - b, p - b), d3 = Cross(a - c, p - c);
            bool neg = d1 < 0 || d2 < 0 || d3 < 0, pos = d1 > 0 || d2 > 0 || d3 > 0;
            return !(neg && pos);
        }

        static List<Vector2[]> Outlines(string characterId)
        {
            var c = CharacterCatalog.Get(characterId);
            var rig = CharacterCatalog.PartSet(c.partSet).Build(c);
            var all = new List<Vector2[]>();
            foreach (var p in rig.parts)
            {
                if (p.polys != null) foreach (var (pts, _) in p.polys) all.Add(pts);
                else if (p.pts != null) all.Add(p.pts);
            }
            return all;
        }

        static void AssertSameAsPlain(List<Vector2[]> outlines, string who)
        {
            for (int k = 0; k < outlines.Count; k++)
                CollectionAssert.AreEqual(Plain(outlines[k]), MeshKit.Triangulate(outlines[k]), who + " outline #" + k + " (" + outlines[k].Length + " points)");
        }

        [Test]
        public void Raikons_traced_rig_triangulates_exactly_as_before()
        {
            var o = Outlines("raikon");
            Assert.Greater(o.Count, 500, "the trace's finely cut planes");
            AssertSameAsPlain(o, "raikon");
        }

        [Test]
        public void Kage_and_a_sub_boss_triangulate_exactly_as_before()
        {
            AssertSameAsPlain(Outlines("kage"), "kage");
            AssertSameAsPlain(Outlines("shiden"), "shiden");
        }

        [Test]
        public void Concave_and_clockwise_shapes_triangulate_exactly_as_before()
        {
            var shapes = new List<Vector2[]>
            {
                new[] { new Vector2(0, 0), new Vector2(40, 0), new Vector2(40, 10), new Vector2(10, 10), new Vector2(10, 40), new Vector2(0, 40) },
                new[] { new Vector2(0, 40), new Vector2(10, 40), new Vector2(10, 10), new Vector2(40, 10), new Vector2(40, 0), new Vector2(0, 0) },
            };
            // a comb and a star: many reflex corners, so many vertices are blocked and unblocked as ears go
            var comb = new List<Vector2> { new Vector2(0, 0), new Vector2(100, 0) };
            for (int i = 10; i >= 0; i--) { comb.Add(new Vector2(i * 10f, 30f)); if (i > 0) comb.Add(new Vector2(i * 10f - 5f, 8f)); }
            shapes.Add(comb.ToArray());
            var star = new Vector2[48];
            for (int i = 0; i < star.Length; i++)
            {
                float a = i * Mathf.PI * 2f / star.Length, r = i % 2 == 0 ? 50f : 18f + (i % 5);
                star[i] = new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
            }
            shapes.Add(star);
            AssertSameAsPlain(shapes, "shape");
        }

        [Test]
        public void Raikons_rig_triangulates_in_a_fraction_of_the_old_time()
        {
            var o = Outlines("raikon");
            var sw = Stopwatch.StartNew();
            foreach (var pts in o) Plain(pts);
            long plain = sw.ElapsedMilliseconds;
            sw.Restart();
            foreach (var pts in o) MeshKit.Triangulate(pts);
            long now = sw.ElapsedMilliseconds;
            UnityEngine.Debug.Log($"Raikon's rig: {plain} ms the plain way, {now} ms now");
            Assert.Less(now * 4, plain + 40, $"{now} ms against {plain} ms the plain way");
        }
    }
}
