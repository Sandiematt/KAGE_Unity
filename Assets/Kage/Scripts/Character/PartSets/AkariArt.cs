using UnityEngine;
using System.Collections.Generic;

namespace Kage
{
    public static class AkariArt
    {
        // Tone names in this cut are the six hex digits of the sampled pigment.
        public static SvgRigStyle Style(SvgRigData cut)
        {
            var style = new SvgRigStyle { body = Body, rim = Rim, far = Far };
            foreach (string pigment in cut.tones) style.tones.Add(pigment, KMath.Hex("#" + pigment));
            return style;
        }

        /// <summary>Her body colour and her back-light rim (the rig's, for either painting).</summary>
        public static readonly Color Body = KMath.Hex("#211721"), Rim = KMath.Hex("#F5A9C4");

        static readonly Color Dusk = KMath.Hex("#40263F");

        // In PSB bind space, the lacquer horns frame the blossom and leave the gold pins visible.
        public static List<(Vector2[] pts, Color col)> Crown()
        {
            var shapes = new List<(Vector2[], Color)>();
            void Horn(float x, float y, float side, float scale)
            {
                Vector2 P(float dx, float dy) => new(x + dx * side * scale, y + dy * scale);
                shapes.Add((new[] { P(-.044f, 0), P(.048f, 0), P(.099f, .123f), P(.112f, .20f),
                    P(.102f, .283f), P(.064f, .202f), P(.004f, .132f), P(-.052f, .097f) }, KMath.Hex("#100512")));
                shapes.Add((new[] { P(-.029f, .066f), P(.04f, .047f), P(.088f, .13f),
                    P(.1f, .239f), P(.059f, .193f), P(-.035f, .103f) }, KMath.Hex("#610D31")));
                shapes.Add((new[] { P(.016f, .095f), P(.075f, .144f), P(.101f, .266f),
                    P(.065f, .197f), P(.027f, .146f) }, KMath.Hex("#E02D68")));
                shapes.Add((new[] { P(.065f, .197f), P(.101f, .266f), P(.084f, .204f) }, Rim));
                shapes.Add((new[] { P(-.024f, .124f), P(.077f, .091f), P(.085f, .107f),
                    P(-.007f, .136f) }, KMath.Hex("#E7B488")));
            }
            Horn(.02f, 1.516f, 1f, .83f);
            Horn(-.094f, 1.548f, -1f, 1f);
            return shapes;
        }

        /// <summary>A far-side colour from its near-side one (the old cut's far arm and leg, and the far fan).</summary>
        public static Color Far(Color paint)
        {
            float grey = paint.grayscale;
            // Keep the far arm and fan readable against the City of Echoes' dark streets: a plain darkening crushed her wine-dark
            // cloth to black, so the far side is dimmed and cooled toward a dusk violet instead, its darks lifted and its lights held down.
            var shade = Color.Lerp(new Color(grey, grey, grey), paint, 0.75f) * 0.6f + Dusk * 0.4f;
            shade.a = paint.a;
            return shade;
        }
    }
}
