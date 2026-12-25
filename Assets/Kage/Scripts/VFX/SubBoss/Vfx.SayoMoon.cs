using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Sayo's moon. It is never there while she prepares anything: the scene stays as it is. It is the proof that a cut of hers has landed. On that frame it stands behind the two of them, whole, through the
    /// hit-stop, with the cut already across it; then it falls in two along the cut, each half wanes from the wound to its rim, and within half a second it is gone. Slow Hand and both Kaeshi bring it when
    /// they hit, Falling Moon with a red rim, and the last line of Late Moon the greatest one. (The small one on the point of her sword in the phase change is hers alone: <see cref="SayoMoonCut"/>.)
    /// </summary>
    public partial class Vfx
    {
        /// <summary>The lit face of her moon: the coat indigo raised to moonlight.</summary>
        static readonly Color SayoMoonFace = KMath.Hex("#8681BC");

        /// <summary>The lines of a painted screen across the face of her moon: height, and where each begins and ends, of its radius.</summary>
        static readonly Vector3[] SayoMoonLines = { new Vector3(.62f, -.62f, .1f), new Vector3(.31f, -.18f, .66f), new Vector3(-.27f, -.7f, -.05f), new Vector3(-.6f, -.1f, .5f) };

        /// <summary>
        /// The moon round <paramref name="c"/>, <paramref name="r"/> metres in radius, cut along <paramref name="axisDeg"/>. As <paramref name="split"/> goes from 0 to 1 the halves slip past each other by
        /// <paramref name="slip"/> and apart by <paramref name="gap"/> of its radius, and wane to crescents and to nothing. The light comes from the side away from <paramref name="face"/>.
        /// </summary>
        static void MoonDisc(Ribbon rib, Vector2 c, float r, float face, float split, float axisDeg, Color rim, float slip = .34f, float gap = .06f)
        {
            if (r <= .03f || split >= 1f) return;
            float apart = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(split * 1.5f)), wane = Ramp(.14f, 1f, split);
            Vector2 axis = KMath.Dir(axisDeg), up = new Vector2(-axis.y, axis.x);
            for (int side = -1; side <= 1; side += 2)
                MoonCrescent(rib, c + (axis * (slip * side) + up * (gap * side)) * (r * apart), r, axis, up * side, face, wane, rim);
        }

        /// <summary>
        /// One half, on the side of the cut that <paramref name="n"/> points to. What is left of it lies between its rim and an arc from pole to pole that climbs from the cut to the rim, as a moon wanes, so it
        /// ends as a crescent and a hair.
        /// </summary>
        static void MoonCrescent(Ribbon rib, Vector2 o, float r, Vector2 axis, Vector2 n, float face, float wane, Color rim)
        {
            float left = 1f - wane, thin = Mathf.Min(1f, left * 7f);
            if (left <= .012f) return;
            const int seg = 40;
            // The rim is what a smaller circle, set away from the light, leaves of this one.
            Vector2 light = new Vector2(-face, 0f);
            float lx = Vector2.Dot(light, axis) * .09f * r, ly = Vector2.Dot(light, n) * .09f * r;
            for (int layer = 0; layer < 5; layer++)
            {
                rib.Break();
                float e = layer == 0 ? .02f * thin : 0f;
                for (int i = 0; i <= seg; i++)
                {
                    float x = -Mathf.Cos(Mathf.PI * i / seg), y = Mathf.Sqrt(Mathf.Max(0f, 1f - x * x));
                    Vector2 p = o + axis * (x * (r + e));
                    float low = y * r * wane, high = y * r;
                    if (layer == 0) rib.Add(p + n * (low - e), p + n * (high + e), SayoInk, SayoInk);
                    else if (layer == 1) rib.Add(p + n * low, p + n * high, SayoMoonFace, SayoMoonFace);
                    else if (layer < 4)
                    {
                        float in2 = r * r * .92f - (x * r + lx) * (x * r + lx), root = Mathf.Sqrt(Mathf.Max(0f, in2));
                        float from = layer == 2 ? Mathf.Max(low, in2 > 0f ? root - ly : low) : low, to = layer == 2 ? high : Mathf.Min(high, in2 > 0f ? -root - ly : high);
                        if (to < from) { rib.Break(); continue; }
                        rib.Add(p + n * from, p + n * to, rim, rim);
                    }
                    else rib.Add(p + n * low, p + n * Mathf.Min(high, low + .024f * thin * y), SayoEdgeDeep, SayoEdgeDeep);
                }
                rib.Break();
            }
            foreach (var line in SayoMoonLines)
            {
                Vector2 a = new Vector2(line.y * face, line.x) * r, b = new Vector2(line.z * face, line.x) * r;
                float ha = Vector2.Dot(a, n) - r * (wane + .06f), hb = Vector2.Dot(b, n) - r * (wane + .06f);
                if (ha < 0f && hb < 0f) continue;
                if (ha < 0f) a = Vector2.Lerp(a, b, ha / (ha - hb));
                else if (hb < 0f) b = Vector2.Lerp(b, a, hb / (hb - ha));
                if ((b - a).magnitude > .12f * r) Sliver(rib, o + a, o + b, .016f * r, SayoIndigo, 0f, .6f);
            }
        }

        /// <summary>
        /// The moon of a cut that has landed, behind both fighters. It runs on fight time, so it stands whole for as long as the blow is held, and then falls in two and is gone in
        /// <paramref name="life"/> seconds.
        /// </summary>
        void SayoMoonFalls(string name, Vector2 c, float r, float face, float axisDeg, Color rim, float slip = .34f, float gap = .06f, float life = .2f)
        {
            Dyn(name, MeshKit.Alpha, SayoBehind, life, false, (rib, u) => MoonDisc(rib, c, r, face, u, axisDeg, rim, slip, gap));
        }

        /// <summary>
        /// A blow of hers has hit him at <paramref name="p"/>: the cuts she is known for show their moon, and a low one parts a band of kasumi round his shins. Every other blow has none.
        /// </summary>
        void SayoProof(Fighter f, Vector2 p, HitWindow w)
        {
            if (f == null || f.rig == null || f.move == null) return;
            float face = f.facing >= 0f ? 1f : -1f, deck = SayoDeck(f);
            switch (f.move.id)
            {
                case SayoAbilities.Slow:
                case SayoAbilities.Answer:
                case SayoAbilities.SecondAnswer:
                    SayoMoonFalls("SayoSplitMoon", p + new Vector2(-face * .2f, .3f), .95f, face, face * 9f, SayoSilver);
                    break;
                case SayoAbilities.FallingMoon:
                    // Red, for no guard stopped it. It lies on the deck, cut upright, and its halves fall away to both sides.
                    SayoMoonFalls("SayoFallingMoon", new Vector2(p.x, deck + .9f), .9f, face, 90f, UnguardableRed, 0f, .5f);
                    break;
                case SayoAbilities.MistSweep:
                    SayoDeckBand(new Vector2(p.x, deck + .16f), face);
                    break;
                case SayoAbilities.LateMoon:
                    if (w.knockdown) SayoGreatMoon(p, face);
                    break;
            }
        }
    }
}
