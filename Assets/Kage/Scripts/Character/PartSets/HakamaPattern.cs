using UnityEngine;

namespace Kage
{
    /// <summary>Hakama sewing pattern. u runs from the outside towards the overlap,
    /// v from the obi to the hem. Paint in fabric space so each fold moves with its cloth.</summary>
    internal static class HakamaPattern
    {
        public const string Near = "Hakama_Near", Far = "Hakama_Far";

        public static PartDef Cut(bool far, YoungPartSet.Tones tones)
        {
            var p = new PartDef
            {
                name = far ? Far : Near, bone = B.Root, order = far ? 49 : 64,
                role = PartRole.Body, rim = false, skinned = true, polys = new()
            };
            var cloth = tones.cloth;
            Color ink = KMath.Hex("#0c0915");
            Color deep = Color.Lerp(ink, cloth.shade, .76f);
            Color dye = Color.Lerp(cloth.mid, cloth.shade, far ? .27f : .01f);
            Color half = Color.Lerp(dye, cloth.shade, .55f);
            Color lit = Color.Lerp(dye, cloth.lit, far ? .37f : .58f);
            Color edge = Color.Lerp(lit, cloth.lit, far ? .42f : .96f);
            Color bounce = Color.Lerp(cloth.shade, tones.silk.shade, far ? .38f : .54f);

            // Two quadratic curves bound one tapered stroke. Split wide strokes
            // across the grain as well, so they can drape over several folds.
            static float Bez(Vector3 x, float t) =>
                (1f-t)*(1f-t)*x.x + 2f*t*(1f-t)*x.y + t*t*x.z;
            void Stroke(Color color, float start, float end, Vector3 a, Vector3 b, int strips = 1)
            {
                int n = Mathf.Max(2, Mathf.CeilToInt((end - start) * 14f));
                Vector2 Point(int i, int j)
                {
                    float t = i / (float)n;
                    return new Vector2(Mathf.Lerp(Bez(a,t), Bez(b,t), j / (float)strips), Mathf.Lerp(start,end,t));
                }
                for (int i = 0; i < n; ++i)
                for (int j = 0; j < strips; ++j)
                    p.polys.Add((new[] { Point(i,j), Point(i,j+1), Point(i+1,j+1), Point(i+1,j) }, color));
            }

            Stroke(ink, 0, 1, Vector3.zero, Vector3.one, 14);
            Stroke(dye, 0, .987f, new(.028f,.012f,.018f), new(.975f,.992f,.977f), 14);

            // A soft return at the outer fold and a little reflected light.
            Stroke(half, .02f, .983f, new(.03f,.013f,.019f), new(.25f,.025f,.15f), 2);
            Stroke(lit, .10f, .91f, new(.04f,.024f,.04f), new(.045f,.14f,.042f));
            Stroke(tones.silk.mid, .06f,.74f, new(.018f,.013f,.018f), new(.047f,.024f,.019f));
            Stroke(bounce, .63f,.979f, new(.026f,.028f,.02f), new(.03f,.048f,.125f));
            // The deep pleat under the knot opens only below the knee.
            Stroke(half, 0, .986f, new(.46f,.51f,.34f), new(.69f,.51f,.61f), 3);
            Stroke(deep, .07f, .986f, new(.53f,.546f,.405f), new(.57f,.52f,.566f), 2);
            Stroke(lit, .11f, .94f, new(.316f,.35f,.20f), new(.318f,.52f,.202f));
            Stroke(edge, .52f, .90f, new(.313f,.278f,.223f), new(.316f,.33f,.226f));
            Stroke(lit, .57f, .98f, new(.537f,.517f,.598f), new(.54f,.665f,.729f));
            // The front overlap has a long, shaded hanging edge. Rear folds
            // recede beneath it rather than repeating the front highlights.
            Stroke(half, .04f, .986f, new(.87f,.85f,.68f), new(.963f,.99f,.972f), 3);
            Stroke(deep, .04f, .986f, new(.92f,.927f,.816f), new(.967f,.99f,.98f), 2);
            Stroke(far ? half : lit, .05f, .72f, new(.65f,.70f,.69f), new(.82f,.75f,.694f));
            Stroke(cloth.shade, .01f,.40f, new(.08f,.26f,.248f), new(.37f,.34f,.25f), 2);
            Stroke(half, .014f,.21f, new(.035f,.475f,.92f), new(.97f,.966f,.925f), 6);
            Stroke(deep, .01f,.135f, new(.048f,.25f,.83f), new(.964f,.945f,.833f), 5);
            Stroke(lit, .09f,.32f, new(.10f,.14f,.196f), new(.104f,.24f,.20f));
            // Short, diagonal tension creases and a glimpse of the turned-under silk.
            if (far)
            {
                Stroke(half, .25f,.69f, new(.042f,.137f,.292f), new(.045f,.245f,.299f));
                Stroke(lit, .48f,.952f, new(.114f,.154f,.028f), new(.12f,.24f,.032f));
            }
            else
            {
                Stroke(cloth.shade,.56f,.80f, new(.36f,.16f,.024f), new(.363f,.31f,.026f));
                Stroke(lit, .68f,.824f, new(.17f,.13f,.041f), new(.172f,.22f,.044f));
            }
            Stroke(deep, .823f,.985f, new(.23f,.16f,.087f), new(.234f,.24f,.24f));
            Stroke(bounce, .944f,.986f, new(.49f,.459f,.37f), new(.492f,.505f,.54f), 2);
            Stroke(deep, .914f,.984f, new(.904f,.797f,.574f), new(.907f,.928f,.86f), 3);
            return p;
        }
    }
}
