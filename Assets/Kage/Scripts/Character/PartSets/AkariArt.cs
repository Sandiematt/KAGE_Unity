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

        internal const string Expression = "AkariExpression", Bust = "AkariBust";

        // Shape the two existing sprites once in bind space. The collar stays pinned, and the
        // original eye still carries the glow and the cues that track its centre.
        internal static void FitProfile(AkariPsbRig psb)
        {
            var cape = psb.Find("Pauldron_Capelet").skin.bind;
            Vector3 pin = psb.Joints["Pauldron"].head + new Vector2(4, 25) / psb.PixelsPerUnit;
            for (int i = 0; i < cape.Length; i++)
                cape[i] = pin + (cape[i] - pin) * .51f;

            var eye = psb.Find("Eye").skin.bind;
            Vector3 centre = psb.Face;
            for (int i = 0; i < eye.Length; i++)
            {
                var d = eye[i] - centre;
                eye[i] = centre + new Vector3(d.x * 1.14f, d.y * .72f - d.x * .29f);
            }
        }

        // Ink in the same left-facing canvas coordinates as Tools/akari_psb/layers.json.
        internal static void AddProfile(RigDef rig, AkariPsbRig psb)
        {
            float pixel = 1f / psb.PixelsPerUnit;
            var shapes = new System.Collections.Generic.List<(Vector2[] pts, Color col)>();
            void Fill(string colour, params float[] xy)
            {
                var path = new Vector2[xy.Length / 2];
                for (int i = 0; i < path.Length; i++)
                    path[i] = psb.Face + new Vector2(480 - xy[2 * i], 400 - xy[2 * i + 1]) * pixel;
                shapes.Add((path, KMath.Hex(colour)));
            }
            void Layer(string name, B bone, int order)
            {
                rig.parts.Add(new PartDef { name = name, bone = bone, order = order,
                    polys = shapes, rim = false, role = PartRole.Detail, color = Body });
            }

            // Winged upper lid, arched brow and a tight, downturned mouth.
            Fill("#200718", 466,393, 478,392, 493,393, 492,401, 483,406, 471,408, 467,404);
            Fill("#560F36", 467,401, 480,396, 493,392, 490,400, 480,405, 471,407);
            Fill("#0D030D", 465,401, 479,395, 488,392, 494,388, 491,394, 496,392,
                490,398, 486,398, 482,397, 473,401, 468,403);
            Fill("#EF77B3", 468,401, 481,396, 489,394, 495,390, 491,395, 480,398);
            Fill("#BC3E78", 470,406, 478,405, 486,401, 482,405, 475,407);
            Fill("#0D030D", 464,393, 469,394, 486,386, 493,386, 487,389, 470,399, 465,398);
            Fill("#9E375E", 465,395, 470,396, 485,388, 491,387, 486,389, 471,398, 466,398);
            Fill("#862045", 455,428, 459,427, 463,428, 470,432, 460,430, 457,431);
            Fill("#DB638D", 455,428, 459,427, 464,428, 468,431, 461,429, 456,430);
            Fill("#A4365C", 458,432, 464,432, 461,434, 459,434);
            Layer(Expression, B.Head, psb.Find("Eye").order - 1);

            shapes = new();
            // Bare silhouette from the collar to the waist, with the same rose rim as the jaw.
            Fill("#110409", 487,487, 478,499, 468,508, 453,518, 441,526, 434,532,
                429,538, 425,545, 423,553, 423,559, 425,567, 429,574, 435,580, 443,585,
                452,588, 462,589, 473,587, 484,582, 495,572, 502,555, 509,512);
            Fill("#1C070F", 486,491, 477,504, 458,517, 444,526, 434,535, 428,544,
                425,554, 426,563, 430,572, 437,578, 446,583, 458,585, 470,583,
                482,577, 492,566, 497,552, 498,515);
            Fill("#260B15", 481,501, 466,514, 445,528, 435,537, 429,547, 427,557,
                429,565, 434,571, 443,575, 454,575, 464,572, 474,566, 482,556,
                487,544, 488,530);
            Fill("#340E20", 474,510, 445,529, 435,538, 430,547, 429,553, 431,560,
                435,563, 433,556, 435,548, 441,540, 455,527);
            Fill("#6B2440", 484,493, 469,507, 444,524, 434,532, 429,539, 425,546,
                424,553, 424,559, 426,567, 430,573, 436,578, 431,571, 428,563,
                427,556, 429,547, 433,540, 439,533, 451,523, 470,510);
            Fill("#C65D8A", 477,501, 466,510, 444,525, 435,533, 430,539, 427,546,
                425,553, 426,562, 427,553, 429,546, 432,540, 437,534, 447,525, 467,511);
            Fill("#542038", 433,575, 444,581, 456,584, 469,582, 481,576,
                473,582, 463,585, 453,586, 443,583);
            Fill("#451226", 470,511, 479,508, 492,508, 481,510, 475,513);
            Layer(Bust, B.Chest, psb.Find("Torso_Full").order);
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
