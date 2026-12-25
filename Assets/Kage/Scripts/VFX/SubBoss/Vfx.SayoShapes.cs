using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The shapes Sayo's effects are made of (docs/act2-subbosses-vfx.md): slivers, lunes, a flat moon that wanes, kasumi bands and the long line of a cut that comes late. All of them are
    /// flat values with hard edges and an indigo-black outline, like her drawings. They open and close by getting wider and narrower and never fade to grey.
    /// Each draws into the ribbon it is given: the outline and the bodies into an alpha one, the hot middle into an additive one.
    /// </summary>
    public partial class Vfx
    {
        /// <summary>Her outline: the indigo that is nearly black.</summary>
        public static readonly Color SayoInk = KMath.Hex("#0D0A18");
        /// <summary>What shows inside an open cut, and the dark side of her moon.</summary>
        public static readonly Color SayoNight = KMath.Hex("#292352");
        /// <summary>The coat indigo at mid value: the body of a kasumi band.</summary>
        public static readonly Color SayoIndigo = KMath.Hex("#4A4570");

        /// <summary>0 at <paramref name="from"/>, 1 at <paramref name="to"/>, eased at both ends.</summary>
        internal static float Ramp(float from, float to, float x)
        {
            x = Mathf.InverseLerp(from, to, x);
            return x * x * (3f - 2f * x);
        }

        /// <summary>
        /// A sliver of light from <paramref name="a"/> to <paramref name="b"/>, pointed at both ends and <paramref name="half"/> to each side at its widest, which lies <paramref name="waist"/>
        /// of the way along. <paramref name="edge"/> grows it all round: the same call with an edge, drawn first, is its outline.
        /// </summary>
        static void Sliver(Ribbon rib, Vector2 a, Vector2 b, float half, Color c, float edge = 0f, float waist = .5f, float bow = 0f)
        {
            Vector2 d = b - a;
            float len = d.magnitude;
            if (len < .01f || half <= .0008f) return;
            d /= len;
            Vector2 n = new Vector2(-d.y, d.x);
            edge = Mathf.Min(edge, half * 2f);
            a -= d * (edge * 2.4f);
            b += d * (edge * 2.4f);
            half += edge;
            rib.Break();
            const int seg = 14;
            for (int i = 0; i <= seg; i++)
            {
                float t = i / (float)seg, w = t < waist ? t / waist : (1f - t) / (1f - waist);
                w = half * Mathf.Sin(Mathf.Clamp01(w) * Mathf.PI * .5f);
                Vector2 p = Vector2.Lerp(a, b, t) + n * (bow * 4f * t * (1f - t));
                rib.Add(p + n * w, p - n * w, c, c);
            }
            rib.Break();
        }

        /// <summary>A sliver with its outline under it.</summary>
        static void InkSliver(Ribbon rib, Vector2 a, Vector2 b, float half, Color c, float edge = .012f, float waist = .5f, float bow = 0f)
        {
            Sliver(rib, a, b, half, SayoInk, edge, waist, bow);
            Sliver(rib, a, b, half, c, 0f, waist, bow);
        }

        /// <summary>
        /// A lune on the circle of radius <paramref name="r"/> round <paramref name="c"/>: from its middle at <paramref name="mid"/> degrees it reaches <paramref name="span"/> degrees either way,
        /// <paramref name="w"/> deep in the middle and pointed at both ends.
        /// </summary>
        static void Lune(Ribbon rib, Vector2 c, float r, float mid, float span, float w, Color col, float edge = 0f, float squash = 1f)
        {
            if (w <= .0008f || r <= 0f || span <= .5f) return;
            edge = Mathf.Min(edge, w * 1.5f);
            span += edge / r * Mathf.Rad2Deg * 1.6f;
            rib.Break();
            int seg = Mathf.Clamp(Mathf.CeilToInt(span / 5f), 10, 36);
            for (int i = 0; i <= seg; i++)
            {
                float s = i * 2f / seg - 1f, deep = 1f - s * s;
                Vector2 d = KMath.Dir(mid + s * span);
                d.y *= squash;
                rib.Add(c + d * (r + edge * deep), c + d * (r - (w + edge) * deep), col, col);
            }
            rib.Break();
        }

        /// <summary>
        /// The glint of her steel: a tall thin star, its upright arm <paramref name="size"/> long and the level one a third of that, crossing at an angle no level tell of the game has.
        /// </summary>
        static void SilverStar(Ribbon rib, Vector2 p, float size, float tilt, Color c, float edge = 0f)
        {
            Vector2 up = KMath.Dir(90f + tilt) * size, side = KMath.Dir(tilt) * (size * .38f);
            Sliver(rib, p - side, p + side, size * .035f, c, edge);
            Sliver(rib, p - up * .8f, p + up, size * .05f, c, edge, .45f);
        }

        /// <summary>
        /// A long straight cut that arrives after the blow, from <paramref name="a"/> to <paramref name="b"/>. <paramref name="drawn"/> 0..1 runs the hairline out, <paramref name="open"/> parts it
        /// <paramref name="half"/> to each side with night between a silver lip and one in <paramref name="inner"/>, and slips the two sides <paramref name="slip"/> metres past each other. <paramref name="shut"/> closes it from its ends.
        /// </summary>
        static void LateCut(Ribbon rib, Vector2 a, Vector2 b, float drawn, float open, float shut, float half, float slip, bool core, Color inner, float line = .0075f)
        {
            Vector2 d = b - a;
            float len = d.magnitude;
            if (len < .05f || drawn <= 0f || shut >= 1f) return;
            d /= len;
            Vector2 n = new Vector2(-d.y, d.x);
            if (n.y < 0f) n = -n;                       // the silver lip is the upper one, whichever way she cut
            const int seg = 30;
            float from = .5f * shut, to = Mathf.Min(drawn, 1f - .5f * shut);
            if (to - from < .01f) return;
            for (int layer = core ? 4 : 0; layer < (core ? 5 : 4); layer++)
            {
                rib.Break();
                for (int i = 0; i <= seg; i++)
                {
                    float k = i / (float)seg, t = Mathf.Lerp(from, to, k), end = Mathf.Min(1f, 9f * Mathf.Min(k, 1f - k));
                    float o = half * open * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(k * Mathf.PI)), .75f) * (1f - shut), w = line * end * (1f - .5f * shut);
                    float lip = Mathf.Min(.013f, o * .45f);
                    Vector2 p = a + d * (t * len);
                    Vector2 over = p + d * (slip * open), under = p - d * (slip * open);
                    if (layer == 0)
                    {
                        float e = Mathf.Min(.013f, 2f * Mathf.Max(o, w));
                        rib.Add(over + n * (Mathf.Max(o + lip, w) + e), under - n * (Mathf.Max(o + lip, w) + e), SayoInk, SayoInk);
                    }
                    else if (layer == 1) rib.Add(over + n * o, under - n * o, SayoNight, SayoNight);
                    else if (layer == 2) rib.Add(over + n * Mathf.Max(o + lip, w), over + n * Mathf.Max(o, -w), SayoSilver, SayoSilver);
                    else if (layer == 3) { if (o > .003f) rib.Add(under - n * o, under - n * (o + lip), inner, inner); }
                    else if (o < .006f) rib.Add(p + n * (w * .7f), p - n * (w * .7f), SayoSilver, SayoSilver);
                }
                rib.Break();
            }
        }
    }
}
