using UnityEngine;

namespace Kage
{
    public static class AkariArt
    {
        // Tone names in this cut are the six hex digits of the sampled pigment.
        public static SvgRigStyle Style(SvgRigData cut)
        {
            var style = new SvgRigStyle { body = KMath.Hex("#211721"), rim = KMath.Hex("#F5A9C4"), far = Far };
            foreach (string pigment in cut.tones) style.tones.Add(pigment, KMath.Hex("#" + pigment));
            return style;
        }

        static Color Far(Color paint)
        {
            float grey = paint.grayscale;
            var shade = Color.Lerp(new Color(grey, grey, grey), paint, 0.8f) * 0.42f;
            shade.a = paint.a;
            return shade;
        }
    }
}
