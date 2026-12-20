using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Shapes the Act II signature pass shares (docs/act2-subbosses-vfx.md, "Signature pass"): a closed polygon outline (Tsugumi's hex glass ring),
    /// a tumbling facet (her glass shards), and the flight of a thrown piece that drags, falls and lands (shards, Kasane's coins). Nothing here is a
    /// bolt, a brush stroke, a droplet or a ripple: those are Act I's.
    /// </summary>
    public partial class Vfx
    {
        /// <summary>
        /// A closed regular polygon's outline round <paramref name="c"/>: <paramref name="sides"/> corners on radius <paramref name="r"/> (squashed by
        /// <paramref name="sy"/>), the line <paramref name="w"/> wide, bright on its outer edge and clear inside.
        /// </summary>
        public static void PolyOutline(Ribbon rib, Vector2 c, float r, int sides, float rotDeg, float w, Color col, float sy = 1f)
        {
            if (col.a <= 0.003f || r <= 0f || w <= 0f || sides < 3) return;
            rib.Break();
            for (int i = 0; i <= sides; i++)
            {
                Vector2 d = KMath.Dir(rotDeg + i * 360f / sides);
                d.y *= sy;
                rib.Add(c + d * (r + w * 0.5f), c + d * Mathf.Max(0f, r - w * 0.5f), col, col.WithA(0f));
            }
            rib.Break();
        }

        /// <summary>An irregular triangle round the origin, about one unit across: one face of broken glass.</summary>
        public struct Facet { public Vector2 a, b, c; }

        public static Facet RandomFacet()
        {
            float a1 = Random.Range(105f, 150f), a2 = Random.Range(210f, 255f);
            return new Facet
            {
                a = KMath.Dir(0f) * Random.Range(0.85f, 1.2f),
                b = KMath.Dir(a1) * Random.Range(0.45f, 0.8f),
                c = KMath.Dir(a2) * Random.Range(0.5f, 0.9f),
            };
        }

        /// <summary>
        /// One facet at <paramref name="c"/>, turned <paramref name="rotDeg"/> in the picture and <paramref name="tumble"/> radians about its own long axis
        /// (it narrows to an edge and widens again as it turns), <paramref name="size"/> metres across. The face is <paramref name="body"/>, hottest at
        /// its point; the edge between its point and second corner is lit with <paramref name="edge"/>. Returns how squarely it faces the camera, 0..1.
        /// </summary>
        public static float DrawFacet(Ribbon rib, Vector2 c, float rotDeg, float tumble, float size, in Facet f, Color body, Color edge, float scale = 1f)
        {
            float sx = Mathf.Cos(tumble), face = Mathf.Abs(sx);
            float s = size * scale;
            Vector2 A = c + KMath.Rot(new Vector2(f.a.x * sx, f.a.y) * s, rotDeg);
            Vector2 Bv = c + KMath.Rot(new Vector2(f.b.x * sx, f.b.y) * s, rotDeg);
            Vector2 C = c + KMath.Rot(new Vector2(f.c.x * sx, f.c.y) * s, rotDeg);
            if (body.a > 0.003f)
            {
                Color lit = body.WithA(body.a * (0.45f + 0.55f * face));
                rib.AddTriangle(A, Bv, C, Color.Lerp(lit, edge.WithA(lit.a), 0.35f), lit, lit.WithA(lit.a * 0.55f));
            }
            if (edge.a > 0.003f)
                AkariInk.Segment(rib, A, Bv, Mathf.Max(0.0025f, s * 0.06f), edge.WithA(edge.a * (0.3f + 0.7f * face * face)), edge.WithA(edge.a * 0.25f));
            return face;
        }

        /// <summary>
        /// A piece thrown from <paramref name="p0"/> at <paramref name="v"/> m/s, <paramref name="t"/> seconds later: its speed eases off (air drag
        /// <paramref name="drag"/>), it falls (<paramref name="gravity"/> m/s²) and it comes to rest on <paramref name="floorY"/>.
        /// </summary>
        public static Vector2 Thrown(Vector2 p0, Vector2 v, float t, float drag, float gravity, float floorY)
        {
            float k = Mathf.Max(0.01f, drag);
            Vector2 p = p0 + v * ((1f - Mathf.Exp(-k * t)) / k) + Vector2.down * (0.5f * gravity * t * t);
            if (p.y < floorY) p.y = floorY;
            return p;
        }
    }
}
