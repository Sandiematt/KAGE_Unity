using UnityEngine;

namespace Kage
{
    public partial class Vfx
    {
        // A flattened orbit becomes a standing wheel. Each opposing crescent has its own moving
        // head, a fine detached wake and a bright cutting edge that burns away from the tail.
        public void SunWheel(Vector2 centre, float face, float radius, float life)
        {
            SunRibbon(centre, face, 70, -490, radius, 1f, life, 2);
        }

        public void SunArc(Vector2 origin, float face, float height, float start, float sweep, float radius, float aspect, float life, float travel = 0.62f)
        {
            SunRibbon(origin + new Vector2(0.31f * face, height), face, start, sweep, radius, aspect, life, 1, travel);
        }

        void SunRibbon(Vector2 centre, float face, float start, float sweep, float radius, float aspect, float life, int blades, float travel = 0.78f)
        {
            var sun = RageArtLook.Sun;
            var fire = KMath.Hex("#ff6410");
            float span = Mathf.Min(Mathf.Abs(sweep), blades == 2 ? 154 : 248) / Mathf.Abs(sweep);
            Dyn("Nichirin orbit", AddHDR(1.65f), Order + 14, life, false, (rib, u) =>
            {
                float head = Mathf.Min(1f, u / travel);
                float tail = Mathf.Max(0, head - span * (1f - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(travel * 0.85f, 1, u))));
                float fade = Mathf.Clamp01((1 - u) * 4);
                for (int blade = 0; blade < blades; blade++)
                {
                    float phase = start + blade * 180;
                    float size = radius * (1f - 0.09f * blade);
                    for (int layer = 0; layer < 4; layer++)
                    {
                        rib.Break();
                        for (int i = 0; i <= 38; i++)
                        {
                            float t = i / 38f;
                            float a = phase + sweep * Mathf.Lerp(tail, head, t);
                            Vector2 d = KMath.Dir(a);
                            d.x *= face;
                            d.y *= aspect;
                            float weight = Mathf.Sqrt(1 - t) * t * t * 3.4f;
                            float width = (0.11f + 0.1f * size) * weight;
                            float r = size + 0.025f * Mathf.Sin(a * 0.06f + u * 7);
                            Vector2 edge = centre + d * r;
                            Vector2 n = d.normalized;
                            float alpha = fade * Mathf.Sqrt(t);
                            switch (layer)
                            {
                                case 0:
                                    rib.Add(edge - n * width * 1.65f, edge, fire.WithA(0), sun.col.WithA(alpha * 0.8f));
                                    break;
                                case 1:
                                    rib.Add(edge, edge + n * width * 0.69f, fire.WithA(alpha * 0.8f), fire.WithA(0));
                                    break;
                                case 2:
                                    rib.Add(edge - n * width * 0.32f, edge, sun.col.WithA(alpha * 0.66f), sun.hot.WithA(alpha));
                                    break;
                                default:
                                    Vector2 filament = edge + n * (0.025f + (1 - t) * (0.15f + 0.04f * Mathf.Cos(a * 0.09f)));
                                    rib.Add(filament, filament + n * (0.013f * weight), sun.col.WithA(alpha), sun.hot.WithA(alpha));
                                    break;
                            }
                        }
                    }

                    Vector2 lead = KMath.Dir(phase + sweep * head);
                    Vector2 tangent = new Vector2(-lead.y * face, lead.x * aspect).normalized * Mathf.Sign(sweep);
                    Vector2 normal = new(-tangent.y, tangent.x);
                    Vector2 point = centre + new Vector2(lead.x * face, lead.y * aspect) * size;
                    float flare = Mathf.Min(head * 6f, 1) * fade * (1 - Mathf.InverseLerp(travel, 1, u));
                    for (int ray = 0; ray < 8; ray++)
                    {
                        Vector2 direction = KMath.Dir(ray * 45f);
                        Vector2 outer = point + direction * (0.14f * flare);
                        Vector2 other = point + KMath.Dir((ray + 1) * 45f) * (0.14f * flare);
                        rib.AddTriangle(point, outer, other, sun.hot.WithA(flare), fire.WithA(0), fire.WithA(0));
                    }
                    rib.AddTriangle(point - tangent * 0.16f, point + tangent * 0.09f, point + normal * 0.046f,
                        sun.col.WithA(0), sun.hot.WithA(flare), sun.hot.WithA(flare));

                    // Tangential flecks shed at fixed angles, then coast beyond the edge.
                    for (int i = 1; i <= 20; i++)
                    {
                        float born = i * travel / 21f;
                        float t = (u - born) / 0.31f;
                        if (t <= 0 || t >= 1) continue;
                        Vector2 d = KMath.Dir(phase + sweep * born / travel);
                        Vector2 v = new Vector2(-d.y * face, d.x * aspect) * Mathf.Sign(sweep);
                        Vector2 n = new(d.x * face, d.y * aspect);
                        Vector2 p = centre + n * size + (v * (0.21f + i % 4 * 0.13f) + n * (i % 3 * 0.045f)) * (2 - t) * t;
                        var c = sun.col.WithA(1 - t);
                        rib.AddTriangle(p, p - v * 0.18f, p + n * 0.014f, sun.hot.WithA(1 - t), c.WithA(0), c);
                    }
                }
            });
        }

        public void SunRush(Vector2 origin, float face, float length)
        {
            var sun = RageArtLook.Sun;
            Vector2 end = origin + new Vector2(face * length, 1.08f);
            ArtLine(origin + Vector2.up * 0.91f, end, sun.col, sun.hot, 0.22f, 0.078f);
            for (int i = 0; i < 2; i++)
            {
                Vector2 p = origin + new Vector2(-face * 0.38f, 0.06f + i * 0.07f);
                ArtLine(p, p + Vector2.right * face * length * (0.9f - i * 0.21f), sun.col, sun.hot, 0.39f, 0.018f);
            }
            Shards(end, new Vector2(face, 0.1f), 9, 0.88f, 0.018f, sun.hot, sun.col, 0.26f, 19);
        }

        // The blade's landing leaves a travelling seam. Each flare has a separate rise and fall.
        public void SunBreak(Vector2 origin, float face, float length)
        {
            var sun = RageArtLook.Sun;
            Vector2 root = origin + new Vector2(face * 0.5f, 0.035f);
            Vector2 hit = root + new Vector2(face * 1.34f, 0);
            Star(hit, 0.61f, sun.hot, sun.col, 0.11f, 6, true, Order + 55);
            Shards(hit, Vector2.up, 16, 1.33f, 0.018f, sun.hot, sun.col, 0.4f, 64);
            LensCut(hit + Vector2.up * 0.1f, 0, 1.7f, sun.col, sun.hot, 0.2f);
            Dust(hit, 1.1f, face);
            for (int i = 0; i < 22; i++)
                Spark(hit, new Vector2(Random.Range(-3f, 5f) * face, Random.Range(1.2f, 6f)),
                    i % 3 == 0 ? sun.hot : sun.col, 0.038f, Random.Range(0.24f, 0.55f));
            GroundCracks(hit.x, 5, 0.25f, 0.78f, sun.col, sun.hot, 0.62f);
            Dyn("Nichirin daybreak", AddHDR(1.9f), Order + 12, 0.69f, false, (rib, u) =>
            {
                const int count = 46;
                for (int i = 0; i < count; i++)
                {
                    float t = i / (float)count;
                    float seed = Mathf.Repeat(Mathf.Sin(i * 78.23f) * 458.71f, 1f);
                    float age = (u - t * 0.33f - seed * 0.055f) / 0.61f;
                    if (age <= 0 || age >= 1) continue;
                    float k = 1 - age;
                    float h = (0.28f + 1.1f * seed * seed) * Mathf.Min(1, age * 8) * k * k;
                    Vector2 p = root + Vector2.right * (face * length * t);
                    Vector2 next = p + Vector2.right * (face * length / count);
                    Vector2 tip = p + new Vector2(face * h * (0.27f + 0.22f * Mathf.Sin(i)), h);
                    Color lit = sun.hot.WithA(k), body = sun.col.WithA(k * 0.83f);
                    Vector2 bend = Vector2.Lerp(p, tip, 0.44f) + Vector2.right * (Mathf.Sin(i * 1.72f + age * 9) * h * 0.14f);
                    Vector2 lip = bend + (next - p) * 0.54f;
                    rib.AddTriangle(p, next, bend, lit, body, body);
                    rib.AddTriangle(bend, next, lip, body, body, body);
                    rib.AddTriangle(bend, lip, tip, body, body, sun.col.WithA(0));
                    rib.AddTriangle(p, next, p + Vector2.up * (0.16f * k), lit, lit, body);
                    Vector2 mote = tip + new Vector2(0.22f * face, 1.45f * seed) * age;
                    rib.AddTriangle(mote, mote + Vector2.right * 0.023f, mote + Vector2.up * (k * 0.12f), body, lit, body.WithA(0));
                }
            });
        }
    }
}
