using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The one shape that only Crimson Moon has (<see cref="CrimsonMoonArt"/>, docs/weapon-vfx/kagetsu.md): the full moon of his other great cuts, larger, and
    /// for once it is given time to come apart.
    /// </summary>
    public partial class Vfx
    {
        /// <summary>
        /// The full moon behind both fighters: whole for four frames, crossed by the line of the blade, still for a breath with the cut open in it. Then the
        /// halves shear along the cut, their paint lets go in strokes, and embers climb out of the wound. 58 frames of real time.
        /// </summary>
        internal void CrimsonMoonfall(Vector2 c, float r, float angle, Vector2 through, float deck, int behind, int over, float seed)
        {
            const float life = 58f, embersFrom = 9f;
            float axis = Mathf.Repeat(angle + 90f, 180f) - 90f, way = Mathf.Cos(angle * Mathf.Deg2Rad) < 0f ? -1f : 1f;
            // the disc's own course is 26 frames: whole to 2, open at 3, gone at 26
            static float Course(float f) => f < 4f ? f * .5f : f < 14f ? 2f + (f - 4f) * .22f : 4.2f + (f - 14f) * (21.8f / (life - 14f));
            KagetsuBoth("CrimsonMoon", behind, life / 60f, true, (ink, hot, u) => KagetsuDisc(ink, hot, c, r, axis, way, Course(u * life), deck, seed, false, false));

            Vector2 d = KMath.Dir(angle);
            KagetsuBoth("CrimsonMoonLine", over, 15f / 60f, true, (ink, hot, u) =>
            {
                float f = u * 15f;
                if (f < 1f) return;
                float gone = KagetsuRamp(6f, 15f, f) * .92f, w = .05f * (1f - .65f * gone);
                Vector2 a = through - d * (r * (1.62f - 3f * gone)), b = through + d * (r * (-1.62f + 3.35f * (f < 2f ? .6f : 1f)));
                a.y = Mathf.Max(a.y, deck); b.y = Mathf.Max(b.y, deck);
                KagetsuLeaf(ink, a, b, w + .016f, KagetsuBlack, .6f, 24);
                KagetsuLeaf(ink, a, b, w, KagetsuHot, .6f, 24);
                KagetsuLeaf(hot, a, b, w * .8f, KagetsuHot.WithA(.85f * KagetsuGlow), .6f, 24);
            });

            const int embers = 30;
            var ways = new KagetsuFlight[embers];
            var born = new float[embers];
            var lasts = new float[embers];
            for (int i = 0; i < embers; i++)
            {
                float along = (i + KagetsuRand(seed + i)) / embers * 2f - 1f, z = KagetsuRand(seed + i * 2.3f);
                born[i] = (embersFrom + 20f * KagetsuRand(seed + i * 3.1f)) / 60f;
                lasts[i] = .5f + .55f * z;
                ways[i] = new KagetsuFlight(c + KMath.Dir(axis) * (along * r * .92f), new Vector2(.7f * along + .5f * (z - .5f), .5f + 1.3f * z), 3.4f, .42f + .4f * z, .05f, i);
            }
            KagetsuBoth("CrimsonMoonEmbers", KagetsuFront - 2, 1.45f, true, (ink, hot, u) =>
            {
                float t = u * 1.45f;
                for (int i = 0; i < embers; i++) KagetsuEmber(ink, hot, ways[i], t - born[i], (t - born[i]) / lasts[i], 1.15f + .8f * KagetsuRand(seed + i * 5.7f));
            });
        }
    }
}
