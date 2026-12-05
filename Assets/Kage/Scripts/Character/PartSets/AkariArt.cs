using UnityEngine;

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
