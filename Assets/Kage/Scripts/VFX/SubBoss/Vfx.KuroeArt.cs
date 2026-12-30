using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Kuroe's set pieces, each as it stands <c>t</c> seconds after it began: the line of ink on the deck and its burst, the censor's seal on the deck and the stamp that comes down on it, the
    /// slam, the tells and the contacts. They only draw; who calls them holds the clock and the place.
    /// </summary>
    public partial class Vfx
    {
        const float KuroeFrame = 1f / 60f;

        /// <summary>0 before <paramref name="from"/> frames, 1 after <paramref name="to"/>.</summary>
        static float KuroeSpan(float t, float from, float to) => Mathf.Clamp01((t / KuroeFrame - from) / Mathf.Max(0.01f, to - from));

        // ------------------------------------------------------------------------------------------ on the deck

        /// <summary>
        /// The warning of <c>InkSparkLine</c>: two gold brackets as far apart as the box is wide, from the first frame, and between them the censor's bar being drawn. Ink wells up along it
        /// as <paramref name="q"/> nears 1.
        /// </summary>
        static void KuroeLineMarkArt(Ribbon ink, Vector2 g, float wide, float t, float q, float seed)
        {
            float hw = wide * 0.5f, near = KMath.Smooth01((q - 0.4f) / 0.6f);
            KuroeStroke(ink, null, g + new Vector2(-hw + 0.05f, 0.036f), g + new Vector2(hw - 0.05f, 0.036f), 0f, 0.05f + 0.022f * near, 0f, KMath.Apply(Ease.OutQuad, KuroeSpan(t, 0f, 9f)), 0f, seed, true, 0.008f);
            int wells = Mathf.Max(3, Mathf.RoundToInt(wide / 0.24f));
            if (near > 0f)
                for (int i = 0; i < wells; i++)
                {
                    float x = Mathf.Lerp(-hw, hw, (i + 0.5f) / wells), beat = 0.5f + 0.5f * Mathf.Sin(t * 26f + i * 2.4f), high = near * (0.035f + 0.075f * Hash(i, seed) * (0.55f + 0.45f * beat));
                    Vector2 foot = g + new Vector2(x, 0.05f);
                    KuroeDrop(ink, foot + Vector2.up * high, Vector2.up, high + 0.02f, 0.012f + 0.014f * near * Hash(i + 5, seed));
                }
            KuroeCorners(ink, g + Vector2.up * 0.075f, hw, 0.075f, 0.11f, 0.016f + 0.012f * near, 0f, Color.Lerp(KuroeGold, KuroePaper, 0.6f * near));
        }

        /// <summary>The burst: tongues of ink out of the whole length of the line, leaning by turns, with one gold thread of Raikon's lightning running through them for the frames that can hurt.</summary>
        static void KuroeLineBurstArt(Ribbon ink, Ribbon hot, Vector2 g, float wide, float t, float seed)
        {
            float hw = wide * 0.5f, up = KMath.Apply(Ease.OutExpo, KuroeSpan(t, -0.6f, 3f));
            KuroeStroke(ink, null, g + new Vector2(-hw, 0.05f), g + new Vector2(hw, 0.05f), 0f, 0.1f, 0f, 1f, 0.9f * KuroeSpan(t, 4f, 20f), seed, true);
            int n = Mathf.Max(5, Mathf.RoundToInt(wide / 0.2f));
            KuroeThread(ink, hot, g + new Vector2(-hw, 0.3f), g + new Vector2(hw, 0.3f), 0.11f, 0.01f * (1f - KuroeSpan(t, 4f, 9f)), Mathf.Max(8, n + 2), Mathf.FloorToInt(t / (3f * KuroeFrame)), seed);
            for (int i = 0; i < n; i++)
            {
                float h = Hash(i, seed), s = (i + 0.5f) / n * 2f - 1f, side = (i & 1) == 0 ? 1f : -1f;
                Vector2 foot = g + new Vector2(s * (hw - 0.05f), 0.01f);
                float high = Mathf.Lerp(0.34f, 0.86f, h * h) * (1f - 0.35f * s * s);
                Vector2 tip = foot + new Vector2(side * (0.05f + 0.13f * Hash(i + 7, seed)) + 0.05f * s, high) * up;
                KuroeTongue(ink, foot, tip, 0.062f + 0.05f * h, -side * 0.08f, KMath.Smooth01(KuroeSpan(t, 4f + 4f * Hash(i + 3, seed), 12f + 7f * h)));
            }
        }

        /// <summary>A crooked gold thread from <paramref name="a"/> to <paramref name="b"/> on a black edge, on a new way for every <paramref name="strike"/>.</summary>
        static void KuroeThread(Ribbon ink, Ribbon hot, Vector2 a, Vector2 b, float jump, float half, int n, int strike, float seed)
        {
            if (half < 0.002f) return;
            Vector2 d = b - a, up = new Vector2(-d.y, d.x).normalized;
            for (int pass = 0; pass < 3; pass++)
            {
                var rib = pass == 2 ? hot : ink;
                if (rib == null) continue;
                Color c = pass == 0 ? KuroeInk : pass == 1 ? KuroeGold : KuroeGoldHot;
                rib.Break();
                for (int i = 0; i <= n; i++)
                {
                    float s = i / (float)n, w = (pass == 0 ? half + 0.008f : pass == 1 ? half : half * 0.45f) * Mathf.Min(1f, 6f * Mathf.Min(s, 1f - s) + 0.1f);
                    Vector2 p = a + d * s + up * (((i & 1) == 0 ? 1f : -1f) * jump * Hash(i + strike * 13, seed));
                    rib.Add(p + up * w, p - up * w, c, c);
                }
                rib.Break();
            }
        }

        /// <summary>
        /// The warning of <c>RedactionSeal</c>. While it follows Kage it is four gold corners lying on the deck, as wide as the box. When it stands (<paramref name="stood"/> seconds ago, negative
        /// before) the seal is put together between them, bar by bar, and the corners press in towards the strike.
        /// </summary>
        static void KuroeSealMarkArt(Ribbon ink, Vector2 g, float wide, float t, float stood, float q, float seed)
        {
            const float Flat = 0.14f;
            float hw = wide * 0.5f, near = KMath.Smooth01((q - 0.65f) / 0.35f);
            Vector2 c = g + Vector2.up * (hw * Flat + 0.03f);
            if (stood >= 0f) KuroeSeal(ink, c, hw * 0.86f, 0f, Flat, 0.95f * (1f - KMath.Apply(Ease.OutQuad, KuroeSpan(stood, 0f, 8f))), seed, 0.01f);
            else
            {
                // one bar that jumps from side to side: it has not made up its mind where to stand
                float x = Mathf.PingPong(t * 3.4f, 1f) - 0.5f;
                KuroeStroke(ink, null, c + new Vector2(x * hw - 0.11f, 0f), c + new Vector2(x * hw + 0.11f, 0f), 0f, 0.045f, 0f, 1f, 0f, seed, true, 0.008f);
            }
            float snap = stood >= 0f ? 1f - KuroeSpan(stood, 0f, 6f) : 0f;
            KuroeCorners(ink, c, hw + 0.05f * snap, hw * Flat + 0.02f, 0.16f, 0.017f + 0.014f * Mathf.Max(near, snap), 0f, Color.Lerp(KuroeGold, KuroePaper, Mathf.Max(0.7f * near, snap)));
        }

        /// <summary>
        /// The strike of <c>RedactionSeal</c>: one stroke of ink, as crooked as lightning, brings the seal down on the deck as wide as the box. It stands for a moment, the ink squeezed out on both
        /// sides, and is struck out.
        /// </summary>
        static void KuroeRedactionArt(Ribbon ink, Ribbon hot, Vector2 g, float wide, float high, float t, float seed)
        {
            float hw = wide * 0.5f, down = KuroeSpan(t, -1f, 1.6f), press = 1f - KuroeSpan(t, 2f, 6f);
            KuroeBolt(ink, hot, g + new Vector2(0.3f * hw, high), g + new Vector2(0f, hw * 1.96f), 0.105f, 0.98f * KMath.Apply(Ease.InQuad, KuroeSpan(t, 4f, 12f)), Mathf.Lerp(0.55f, 1f, down), seed);
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < 3; i++)
                {
                    float h = Hash(i + side * 5 + 9, seed);
                    Vector2 foot = g + new Vector2(side * hw * (0.72f + 0.1f * i), 0.01f), tip = foot + KMath.Dir(90f - side * (30f + 17f * i)) * ((0.26f + 0.24f * h) * KMath.Apply(Ease.OutExpo, KuroeSpan(t, 0.6f, 4f)));
                    if (t > KuroeFrame) KuroeTongue(ink, foot, tip, 0.045f, -side * 0.05f, KuroeSpan(t, 5f + 2f * i, 13f + 3f * h));
                }
            float half = hw * Mathf.Lerp(1.06f, 1f, 1f - press), flat = Mathf.Lerp(1f, 0.86f, press * KuroeSpan(t, 0f, 1.5f));
            KuroeSeal(ink, g + new Vector2(0f, half * flat + 0.02f + 0.55f * (1f - down)), half, 0f, flat, KMath.Smooth01(KuroeSpan(t, 8f, 23f)), seed, 0.02f);
        }

        /// <summary>The brush smashed on the deck: a crown of ink that leans the way the blow went, and the stain under it.</summary>
        static void KuroeSlamArt(Ribbon ink, Vector2 g, float face, float t, float size, float seed)
        {
            float up = KMath.Apply(Ease.OutExpo, KuroeSpan(t, -0.6f, 3.5f)), dry = KuroeSpan(t, 5f, 22f);
            KuroeStroke(ink, null, g + new Vector2(-face * 0.42f * size, 0.035f), g + new Vector2(face * 0.46f * size, 0.035f), 0f, 0.07f * (1f - 0.5f * dry), 0f, Mathf.Lerp(0.4f, 1f, up), dry, seed, true, 0.009f);
            for (int i = 0; i < 6; i++)
            {
                float h = Hash(i, seed), a = Mathf.Lerp(152f, 26f, (i + 0.5f * h) / 5.5f);
                Vector2 d = KMath.Dir(a);
                d.x = d.x * face + face * 0.12f;
                Vector2 foot = g + new Vector2(d.x * 0.2f * size, 0.01f);
                KuroeTongue(ink, foot, foot + d * (size * (0.3f + 0.3f * h) * up), size * (0.05f + 0.03f * h), -Mathf.Sign(d.x) * 0.05f, KuroeSpan(t, 3f + 3f * h, 11f + 5f * h));
            }
            KuroeSpatter(ink, g + Vector2.up * 0.06f, new Vector2(face * 0.45f, 1f).normalized, 110f, 6, 3.4f * size, t, 0.42f, g.y, seed + 0.31f, 0.026f);
        }

        // ------------------------------------------------------------------------------------------ on her and in the air

        /// <summary>The light on the nib before a blow: four small gold corners close on the point of the brush, and it glints as they meet. <paramref name="q"/> 0 to 1.</summary>
        static void KuroeTellArt(Ribbon ink, Ribbon hot, Vector2 tip, float rot, float size, float q)
        {
            float shut = KMath.Apply(Ease.OutCubic, Mathf.Clamp01(q / 0.45f)), gone = KMath.Smooth01((q - 0.7f) / 0.3f);
            float half = size * Mathf.Lerp(1f, 0.44f, shut) * (1f - 0.5f * gone);
            KuroeCorners(ink, tip, half, half, half * 0.62f, 0.017f * (1f - gone), rot + 45f, KuroeGold);
            float lit = Mathf.Sin(Mathf.Clamp01((q - 0.3f) / 0.7f) * Mathf.PI);
            if (ink != null) GlintShape(ink, tip, size * 1.15f * lit, rot, KuroeGold, KuroeGold);
            if (hot != null) GlintShape(hot, tip, size * 0.7f * lit, rot, KuroeGoldHot, KuroeGoldHot);
        }

        /// <summary>The brush drinks: beads of ink run up from the ferrule (<paramref name="neck"/>) into the head, which swells to <paramref name="tip"/> and settles. <paramref name="q"/> 0 to 1.</summary>
        static void KuroeSoakArt(Ribbon ink, Vector2 neck, Vector2 tip, float t, float q, float seed)
        {
            Vector2 d = tip - neck, n = new Vector2(-d.y, d.x).normalized;
            float swell = Mathf.Sin(Mathf.Clamp01(q) * Mathf.PI);
            const int seg = 12;
            for (int pass = 0; pass < 2; pass++)
                for (int side = -1; side <= 1; side += 2)
                {
                    // two rims of wet ink either side of the drawn head, not a lens over it
                    Color c = pass == 0 ? KuroeInk : side > 0 ? KuroeGold : KuroePaper;
                    ink.Break();
                    for (int i = 0; i <= seg; i++)
                    {
                        float s = i / (float)seg, belly = Mathf.Sin(Mathf.Pow(s, 0.62f) * Mathf.PI), at = (0.1f + 0.045f * swell) * belly, w = (pass == 0 ? 0.024f : 0.0095f) * swell * belly;
                        Vector2 p = neck + d * (0.12f + 0.92f * s) + n * (side * at);
                        ink.Add(p + n * w, p - n * w, c, c);
                    }
                    ink.Break();
                }
            for (int i = 0; i < 4; i++)
            {
                float s = t * 3.1f + i * 0.25f + 0.1f * Hash(i, seed);
                if (s >= 1f + q * 2f) continue;
                s = Mathf.Repeat(s, 1f);
                KuroeDrop(ink, neck + d * (s * 1.02f) + n * (((i & 1) == 0 ? 1f : -1f) * (0.05f + 0.1f * Mathf.Sin(Mathf.Pow(s, 0.62f) * Mathf.PI))), d, 0.05f + 0.03f * s, 0.017f * Mathf.Sin(Mathf.Clamp01(s * 1.1f) * Mathf.PI));
            }
        }

        /// <summary>
        /// Her Censure while it is live: an open seal hangs before her palm, three lines of text in a gold border. The border runs out with the stance (<paramref name="left"/> 1 to 0): whoever
        /// strikes while there is any of it signs for the blow.
        /// </summary>
        static void KuroeWardArt(Ribbon ink, Vector2 c, float half, float t, float left)
        {
            float open = KMath.Apply(Ease.OutBack, KuroeSpan(t, 0f, 5f)), h = half * open;
            if (h < 0.02f) return;
            KuroeCorners(ink, c, h * 1.22f, h * 1.22f, h * 0.42f, 0.02f, 0f, KuroeGold);
            for (int pass = 0; pass < 2; pass++)
            {
                float e = pass == 0 ? 0.009f : 0f, w = 0.0085f, run = 8f * h * left;
                Color col = pass == 0 ? KuroeInk : KuroePaper;
                for (int s = 0; s < 4 && run > 0.005f; s++, run -= 2f * h)
                {
                    // clockwise from the top left, one side after the other
                    Vector2 a = c + KMath.Rot(new Vector2(-h, h), -90f * s), b = c + KMath.Rot(new Vector2(h, h), -90f * s);
                    Vector2 d = (b - a).normalized, n = new(-d.y, d.x);
                    b = a + d * Mathf.Min(run, 2f * h);
                    a -= d * (w + e); b += d * (w + e);
                    KuroeQuad(ink, a + n * (w + e), a - n * (w + e), b - n * (w + e), b + n * (w + e), col);
                }
            }
            for (int i = 0; i < 3; i++)
            {
                float y = (1 - i) * h * 0.52f, x0 = -h * (i == 1 ? 0.62f : 0.5f), x1 = h * (i == 1 ? 0.62f : 0.42f), to = KMath.Apply(Ease.OutQuad, KuroeSpan(t, 3f + 3f * i, 9f + 3f * i));
                KuroeStroke(ink, null, c + new Vector2(x0, y), c + new Vector2(x1, y), 0f, h * 0.23f, 0f, to, 0.05f, 0.21f + i * 0.37f, true, 0.008f);
            }
        }

        /// <summary>What a blow of hers leaves on whoever it hits: a blot thrown the way the blow went, and one bar struck through it.</summary>
        static void KuroeHitArt(Ribbon ink, Ribbon hot, Vector2 p, Vector2 dir, float t, float size, float seed)
        {
            KuroeBlot(ink, p, size * 0.9f, dir, KuroeSpan(t, 1f, 15f), seed);
            Vector2 a = p - dir * (size * 0.75f), b = p + dir * (size * 1.05f);
            KuroeStroke(ink, hot, a, b, 0.05f * size, 0.16f * size, 0.96f * KMath.Apply(Ease.InQuad, KuroeSpan(t, 4f, 13f)), KMath.Apply(Ease.OutExpo, KuroeSpan(t, -0.7f, 3f)), 0.75f * KuroeSpan(t, 3f, 13f), seed);
            KuroeSpatter(ink, p, dir, 80f, 5, 5.2f * size + 1.2f, t, 0.3f, p.y - 1.4f, seed + 0.7f, 0.036f * Mathf.Sqrt(size));
        }

        /// <summary>A blow of hers that a guard stopped: the bar breaks in two on it, and the halves are thrown back.</summary>
        static void KuroeGuardArt(Ribbon ink, Ribbon hot, Vector2 p, Vector2 dir, float t, float size, float seed)
        {
            Vector2 n = new(-dir.y, dir.x);
            float apart = KMath.Apply(Ease.OutCubic, KuroeSpan(t, 0f, 9f)), dry = KuroeSpan(t, 2f, 11f);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector2 way = (n * side - dir * 0.55f).normalized, a = p + way * (size * (0.05f + 0.3f * apart)), b = a + KMath.Rot(way, side * 22f * apart) * (size * 0.62f);
                KuroeStroke(ink, hot, a, b, 0f, 0.13f * size, 0.6f * dry, 1f, 0.7f * dry, seed + side * 0.21f, true, 0.01f);
            }
            float lit = 1f - KuroeSpan(t, 2f, 7f);
            if (ink != null) GlintShape(ink, p, size * 0.42f * lit, 45f, KuroeGold, KuroeGold);
            if (hot != null) GlintShape(hot, p, size * 0.3f * lit, 45f, KuroeGoldHot, KuroeGoldHot);
        }

        /// <summary>The dry tail behind the ink wave: bristles that let go of it, on a new way every three frames.</summary>
        static void KuroeWaveTailArt(Ribbon ink, Vector2 p, float dir, float t, float seed)
        {
            float open = KuroeSpan(t, 0f, 5f);
            int beat = Mathf.FloorToInt(t / (3f * KuroeFrame));
            for (int i = 0; i < 5; i++)
            {
                float s = (i - 2f) / 2f, h = Hash(i + beat * 7, seed), y = s * 0.33f, front = -0.02f - 0.24f * s * s * 0.72f;
                Vector2 a = p + new Vector2(dir * (front - (0.22f + 0.42f * h) * open - 0.1f), y * 1.12f), b = p + new Vector2(dir * front, y);
                KuroeStroke(ink, null, a, b, dir * -0.03f * s, 0.045f + 0.045f * (1f - s * s), 0f, 1f, 0.12f + 0.2f * h, seed + i * 0.17f, false, 0.009f);
            }
        }

        /// <summary>
        /// "Redacted": three bars of the censor strike out the air behind her, one after the other and from alternate sides, and her seal is set on the middle one. The bars dry and are drawn off
        /// the way they came.
        /// </summary>
        static void KuroePhaseArt(Ribbon ink, Ribbon hot, Vector2 feet, float t, float face)
        {
            // No blow lands here, so it stays under a metre: three lines struck out at her back, not scenery behind the two of them.
            for (int i = 0; i < 3; i++)
            {
                float side = ((i & 1) == 0 ? 1f : -1f) * face, y = 1.86f - 0.36f * i, len = i == 1 ? 0.47f : 0.37f, off = -0.42f * face + (i == 1 ? 0f : 0.07f * side);
                float to = KMath.Apply(Ease.OutExpo, KuroeSpan(t, 2.5f * i - 0.5f, 2.5f * i + 5f)), from = KMath.Apply(Ease.InCubic, KuroeSpan(t, 15f + 2f * i, 25f + 2f * i));
                Vector2 mid = feet + new Vector2(off, y);
                KuroeStroke(ink, hot, mid - new Vector2(side * len, 0.02f), mid + new Vector2(side * len, 0.02f), 0f, i == 1 ? 0.19f : 0.15f, from, to, 0.55f * KuroeSpan(t, 12f, 27f), 0.13f + 0.41f * i, true, 0.016f);
            }
            float set = KuroeSpan(t, 8f, 10.5f);
            if (set > 0f) KuroeSeal(ink, feet + new Vector2(-face * 0.66f, 1.5f), Mathf.Lerp(0.26f, 0.18f, set), 7f * face, 1f, KuroeSpan(t, 17f, 29f), 0.4f, 0.018f);
        }
    }
}
