using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    // The colour hold, shadow-side contour and short nib marks are baked into the same
    // mesh as the architecture. Later faces cover the earlier strokes like animation cels.
    static class SceneryInk
    {
        // Perspective courses of dressed stone. Stagger the joints and pick out the chipped
        // front edges in ink; the larger stones near camera get a second, broken highlight.
        public static List<(Vector2[], Color)> Pavers(BackdropCanvas c, float start, float end,
            float spacing, Color surface, Color joint)
        {
            var shapes = new List<(Vector2[], Color)>();
            float y = 0f;
            for (int row = 0; row < 9; row++)
            {
                float depth = 0.09f + row * 0.044f, width = spacing * (1f + row * 0.19f);
                shapes.Add((Silhouettes.Rect(start - width, y - depth, end + width, y), joint));
                int i = 0;
                for (float x = start - width * (0.5f + (row % 2) * 0.5f); x < end; i++)
                {
                    int seed = 1700 + i * 3 + row * 241;
                    float w = width * (0.8f + c.H(seed) * 0.4f);
                    float lean = depth * 0.37f, chip = 0.028f + depth * c.H(seed + 1) * 0.4f;
                    float bottom = y - depth + 0.012f;
                    var stone = Color.Lerp(surface, joint, 0.06f + c.H(seed + 2) * 0.32f);
                    shapes.Add((new Vector2[] { new(x, y - 0.009f), new(x + w - 0.022f, y - 0.009f),
                        new(x + w - lean - 0.02f, bottom + chip * 0.26f), new(x + w - lean - chip, bottom),
                        new(x - lean + chip, bottom), new(x - lean, bottom + chip * 0.5f) }, stone));
                    if (row > 0 && i % 3 == 0)
                        shapes.Add((new Vector2[] { new(x + 0.04f, y - 0.012f), new(x + w * 0.66f, y - 0.012f),
                            new(x + w * 0.33f, y - 0.023f) }, Color.Lerp(surface, Color.white, 0.14f)));
                    x += w;
                }
                y -= depth;
            }
            return shapes;
        }

        public static List<(Vector2[], Color)> Draw(List<(Vector2[] pts, Color col)> faces, float pen)
        {
            var art = new List<(Vector2[], Color)>(faces.Count * 3);
            foreach (var (p, color) in faces)
            {
                art.Add((p, color));
                if (p.Length < 3 || color.a < 0.8f) continue;
                float area = MeshKit.SignedArea(p);
                if (Mathf.Abs(area) < 0.028f) continue;
                var ink = Color.Lerp(color, new Color(0.04f, 0.045f, 0.08f), 0.77f);
                var halfTone = Color.Lerp(color, ink, 0.49f);
                var rim = Color.Lerp(color, new Color(0.89f, 0.81f, 0.74f), 0.23f);
                for (int i = 0; i < p.Length; i++)
                {
                    Vector2 start = p[i], end = p[(i + 1) % p.Length];
                    Vector2 edge = end - start;
                    float length = edge.magnitude;
                    if (length < 0.06f) continue;
                    Vector2 inward = Vector2.Perpendicular(edge / length) * Mathf.Sign(area);
                    bool lit = inward.x - inward.y > 0.25f;
                    float width = pen * (lit ? 0.75f : 1.65f);
                    art.Add((Silhouettes.Line(start, end, width), ink));
                    if (length < 0.30f || Mathf.Abs(area) < length * 0.075f) continue;
                    float offset = 0.08f + 0.16f * Mathf.PerlinNoise(start.x * 2f, end.y);
                    var a = Vector2.Lerp(start, end, offset);
                    var b = Vector2.Lerp(start, end, offset + 0.54f);
                    art.Add((new[] { a + inward * width, b + inward * width,
                        Vector2.Lerp(a, b, 0.78f) + inward * width * (lit ? 1.8f : 2.2f) }, lit ? rim : halfTone));
                    if (lit || length < 0.7f) continue;
                    // A small cluster on the shaded edge, tapering to individual nib points.
                    int count = Mathf.Min(7, Mathf.FloorToInt(length * 4f));
                    for (int h = 0; h < count; h++)
                    {
                        Vector2 foot = Vector2.Lerp(start, end, 0.22f + 0.065f * h);
                        Vector2 tip = foot + inward * (0.047f + 0.03f * Mathf.Sin(h)) + edge / length * 0.05f;
                        art.Add((new[] { foot, foot + edge / length * width * 0.62f, tip }, halfTone));
                    }
                }
            }
            return art;
        }
    }
}
