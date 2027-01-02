using UnityEngine;
using UnityEngine.UI;

namespace Kage
{
    public partial class Hud
    {
        [AddComponentMenu("")]
        sealed class Brushwork : MaskableGraphic
        {
            internal static readonly Color Gold = Hex("#ffbd45"), Pale = Hex("#fff4cf");
            static readonly Color Black = Hex("#050308");
            internal Verse kind;
            /// <summary>For his echo, in violet.</summary>
            internal bool echo;
            float _t, _y, _scale, _slide;

            internal void Show(float t, float y, float scale, float slide)
            {
                (_t, _y, _scale, _slide) = (t, y, scale, slide);
                SetVerticesDirty();
            }

            void Stroke(VertexHelper vh, Vector2 a, Vector2 b, float w, Color c, float tip = 0)
            {
                if (echo) c = EchoPalette.Keep(c);
                int n = vh.currentVertCount;
                Vector2 d = b - a, v = new Vector2(-d.y, d.x).normalized * (w * .5f);
                vh.AddVert(a - v, c, default);
                vh.AddVert(a + v, c, default);
                vh.AddVert(b - v * tip, c, default);
                vh.AddVert(b + v * tip, c, default);
                vh.AddTriangle(n, n + 1, n + 2);
                vh.AddTriangle(n + 2, n + 1, n + 3);
            }

            protected override void OnPopulateMesh(VertexHelper vh)
            {
                vh.Clear();
                var screen = rectTransform.rect;
                float w = screen.width * .5f, h = screen.height;
                var p = Vector2.up * _y;
                float s = _scale;
                if (kind == Verse.Break)
                {
                    for (int i = 0; i < 14; i++)
                    {
                        Vector2 d = KMath.Dir(i * 25.71f + 16 * Vfx.Hash(i, 3)), n = new(-d.y, d.x);
                        var a = p + d * (h * .195f);
                        for (int j = 1; j <= 9; j++)
                        {
                            float v = Vfx.Hash(i + j * 14, 6);
                            var b = p + h * (d * (.195f + .085f * j) + n * (.067f * (v - .5f)));
                            float k = Mathf.Clamp01((_t * 45 - j + 1)) * (1 - _t);
                            Stroke(vh, a, b, 15 * s, Gold.WithA(.25f * k), .55f);
                            Stroke(vh, a, b, 4 * s, Pale.WithA(k), .56f);
                            Stroke(vh, a, a + (n + d) * (v * 84 * s), 2 * s, Pale.WithA(k));
                            a = b;
                        }
                    }
                    return;
                }
                if (kind == Verse.Erased)
                {
                    for (int i = -1; i <= 1; i += 2)
                    {
                        var a = p + Vector2.up * (i * _slide * 208 * s);
                        Stroke(vh, a - Vector2.right * w, a + Vector2.right * w, 5 * s, Gold, 1);
                        Stroke(vh, a - Vector2.right * w, a + Vector2.right * w, 2 * s, Pale, 1);
                    }
                    return;
                }
                float paint = Mathf.Min(1, _t * 8);
                float half = (kind == Verse.Invocation ? 165 : 124) * s;
                Stroke(vh, Vector2.left * w, Vector2.right * w, h, Black.WithA(kind == Verse.Warning ? .08f : .48f), 1);
                // Streaks run out by different lengths. Just a thread of the seal's gold escapes the black.
                for (int i = 0; i < 86; i++)
                {
                    float z = 2 * Vfx.Hash(i, 6) - 1;
                    var a = p + new Vector2(-w * (1.19f - .53f * Vfx.Hash(i, 13)), z * half - 46 * s);
                    var b = p + new Vector2(w * (1.22f - .58f * Vfx.Hash(i, 4)), z * half + 46 * s);
                    float k = (16 + 47 * Vfx.Hash(i, 21)) * s;
                    Stroke(vh, a, Vector2.Lerp(a, b, paint), k, Black.WithA(.95f), .38f);
                    if (i % 7 == 0 && Mathf.Abs(z) > .68f) Stroke(vh, a + Vector2.up * k, b, 3 * s, Gold.WithA(.46f));
                }
                for (int i = 0; i < 56; i++)
                {
                    float side = i % 2 == 0 ? 1 : -1;
                    float z = side * (half + Vfx.Hash(i, 6) * 35 * s);
                    float x = w * (Vfx.Hash(i, 12) * 1.64f - 1.06f);
                    var a = p + new Vector2(x, z + x / w * 46 * s);
                    var b = a + new Vector2(w, s * (23 + 37 * Vfx.Hash(i, 1)));
                    Stroke(vh, a, Vector2.Lerp(a, b, paint * Vfx.Hash(i, 31)), (5 + 12 * Vfx.Hash(i, 4)) * s, i % 11 == 0 ? Gold : Black);
                }
                for (int i = 0; i < 66; i++)
                {
                    float side = i % 2 == 0 ? 1 : -1;
                    var a = p + new Vector2((Vfx.Hash(i, 1) * 2 - 1) * w, side * (half + s * (6 + Vfx.Hash(i, 13) * 110)));
                    float k = (2 + 13 * Vfx.Hash(i, 2)) * s;
                    Stroke(vh, a, a + new Vector2(k * 2, -_t * k * 2), k, i % 4 == 0 ? Gold : Black, .27f);
                }
                for (int i = -1; i <= 1; i += 2)
                {
                    Vector2 a = p + Vector2.right * (i * 535 * s);
                    Stroke(vh, a, a + Vector2.right * (i * 330 * s), 5 * s, Gold);
                    Stroke(vh, a, a + Vector2.right * (i * 28 * s), 13 * s, Pale);
                }
            }
        }
    }
}
