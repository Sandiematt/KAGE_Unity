using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Hisame's set pieces, each as it stands <c>t</c> seconds after it began: the light on a rib, the thunder-fan, rain off an edge, mist at a step, the smoke screen, the cut that comes late, contacts
    /// and guards. They only draw; who calls them holds the clock and the place.
    /// </summary>
    public partial class Vfx
    {
        // ------------------------------------------------------------------------------------------ on her fans

        /// <summary>The tell: a bead of water runs up the fan from <paramref name="hand"/> to <paramref name="rim"/>, and its point glints. <paramref name="q"/> 0 to 1.</summary>
        static void HisameGlintArt(Ribbon ink, Ribbon hot, Vector2 hand, Vector2 rim, float size, float q)
        {
            Vector2 d = rim - hand;
            float up = KMath.Apply(Ease.OutCubic, Mathf.Clamp01(q / 0.5f)), tail = Mathf.Clamp01((q - 0.12f) / 0.45f);
            if (tail < 0.98f) HisameNeedle(ink, hand + d * Mathf.Lerp(0.3f, 1f, tail), hand + d * Mathf.Lerp(0.36f, 1.03f, up), 0.013f, HisameEdge);
            float lit = Mathf.Sin(Mathf.Clamp01((q - 0.34f) / 0.66f) * Mathf.PI), rot = 90f + 24f * q;
            if (ink != null) { GlintShape(ink, rim, size * 1.16f * lit, rot, HisameWater, HisameWater); GlintShape(ink, rim, size * 0.86f * lit, rot, HisameEdge, HisameEdge); }
            if (hot != null) GlintShape(hot, rim, size * 0.62f * lit, rot, HisamePale, HisamePale);
        }

        /// <summary>A spark of static that jumps between two ribs near the rim.</summary>
        static void HisameCrackleArt(Ribbon ink, Ribbon hot, Vector2 hand, Vector2 rim, float t, float life, float seed)
        {
            Vector2 d = rim - hand, n = new Vector2(-d.y, d.x).normalized;
            float side = Hash(1, seed) < 0.5f ? -1f : 1f, s = Mathf.Lerp(0.55f, 0.95f, Hash(2, seed));
            HisameJag(ink, hot, hand + d * s, hand + d * (s + 0.12f) + n * (side * (0.12f + 0.1f * Hash(3, seed))) + Vector2.up * 0.05f, 0f, 0.035f, 0.0085f * (1f - t / life), 5, Mathf.FloorToInt(t * 20f), seed);
        }

        /// <summary>
        /// The thunder-fan: the fan of light that bursts open in front of her hands on the frame the cut lands, ribs out, with lightning run round its rim. <paramref name="r"/> is its reach.
        /// </summary>
        static void HisameThunderFanArt(Ribbon ink, Ribbon hot, Vector2 hand, float mid, float r, float t, float seed)
        {
            const float Sweep = 76f;
            float open = KMath.Apply(Ease.OutExpo, HisameSpan(t, -1.2f, 2.5f)), spent = KMath.Apply(Ease.InOutQuad, HisameSpan(t, 3.5f, 11f));
            HisameFan(ink, hot, hand, mid, Sweep, r * Mathf.Lerp(0.86f, 1f, open), open, spent);
            float left = 1f - HisameSpan(t, 3f, 9f), half = Sweep * 0.5f * open;
            Vector2 a = hand + KMath.Dir(mid - half) * (r * 1.02f), b = hand + KMath.Dir(mid + half) * (r * 1.02f);
            HisameJag(ink, hot, a, b, -r * (1.08f - Mathf.Cos(half * Mathf.Deg2Rad)), 0.05f * r, 0.017f * r * left, 13, Mathf.FloorToInt(t * 20f), seed);
        }

        /// <summary>The wheel: a small fan of ribs runs round <paramref name="hand"/> the way she turns, and rain is flung off it on a tangent.</summary>
        static void HisameWheelArt(Ribbon ink, Vector2 hand, float r, float at, float turn, float t, float seed)
        {
            float run = KMath.Apply(Ease.OutCubic, HisameSpan(t, -1f, 9f)), left = 1f - HisameSpan(t, 4f, 13f);
            for (int i = 0; i < 8; i++)
            {
                float a = at + turn * (run * 150f - i * 21f * run);
                Vector2 d = KMath.Dir(a);
                HisameNeedle(ink, hand + d * (r * Mathf.Lerp(0.88f, 0.42f, left)), hand + d * r, 0.011f * left * (1f - i * 0.09f), i == 0 ? HisameEdge : HisamePale);
            }
            for (int i = 0; i < 6; i++)
            {
                float h = Hash(i, seed), a = at + turn * (20f + 115f * (i + h) / 6f), v = 2.4f + 2.2f * h;
                Vector2 d = KMath.Dir(a), fly = new Vector2(-d.y, d.x) * turn + d * 0.45f, p = hand + d * r;
                HisameRainDrop(ink, p, fly.normalized * v, t, 0.3f, 0.012f);
            }
        }

        /// <summary>One drop thrown from <paramref name="p"/> at <paramref name="v"/> m/s, <paramref name="t"/> seconds later, drawn as a needle along its way.</summary>
        static void HisameRainDrop(Ribbon ink, Vector2 p, Vector2 v, float t, float life, float half)
        {
            float u = t / life;
            if (u >= 1f) return;
            Vector2 now = v * Mathf.Exp(-1.8f * t) + Vector2.down * (9f * t), at = Thrown(p, v, t, 1.8f, 9f, -1000f);
            HisameNeedle(ink, at - now.normalized * Mathf.Clamp(now.magnitude * 0.05f, 0.05f, 0.26f) * (1f - 0.5f * u), at, half * (1f - u * u), u < 0.5f ? HisameEdge : HisamePale);
        }

        /// <summary>Rain shaken off the edge of a fan along <paramref name="dir"/>.</summary>
        static void HisameRainOffArt(Ribbon ink, Vector2 p, Vector2 dir, float spread, int count, float speed, float t, float life, float seed)
        {
            for (int i = 0; i < count; i++)
            {
                float h = Hash(i, seed), g = Hash(i + 13, seed);
                HisameRainDrop(ink, p, KMath.Rot(dir, ((i + 0.5f) / count - 0.5f + 0.2f * (h - 0.5f)) * spread) * (speed * (0.6f + 0.6f * g)), t, life * (0.7f + 0.3f * h), 0.009f + 0.007f * g);
            }
        }

        /// <summary>A shut fan or an elbow driven in: the air it pushes ahead of it, two thin bows and three needles.</summary>
        static void HisameAtemiArt(Ribbon ink, Ribbon hot, Vector2 p, Vector2 dir, float t)
        {
            Vector2 n = new(-dir.y, dir.x);
            float go = KMath.Apply(Ease.OutCubic, HisameSpan(t, -1f, 7f)), left = 1f - HisameSpan(t, 3f, 10f);
            for (int k = 0; k < 2; k++)
            {
                float half = (0.17f - 0.05f * k) * (0.6f + 0.4f * go);
                Vector2 c = p + dir * (0.05f + (0.2f + 0.13f * k) * go);
                HisameBlade(ink, k == 0 ? hot : null, c - n * half, c + n * half, -0.06f, 0.042f * left * (1f - 0.35f * k), 0f, 1f);
            }
            for (int i = -1; i <= 1; i++)
            {
                Vector2 d = KMath.Rot(dir, i * 17f);
                HisameNeedle(ink, p + d * (0.04f + 0.3f * go), p + d * (0.18f + 0.36f * go), 0.012f * left, HisameEdge);
            }
        }

        // ------------------------------------------------------------------------------------------ steps and smoke

        /// <summary>
        /// Mist where she was, or where she arrives: a low bank of flat puffs at <paramref name="feet"/> that is drawn after her (<paramref name="way"/> is where she goes, 0 for a landing), and a few
        /// needles of rain that hung in the air of her and fall.
        /// </summary>
        static void HisameStepArt(Ribbon ink, Vector2 feet, float way, float size, float t, float seed)
        {
            float open = KMath.Apply(Ease.OutExpo, HisameSpan(t, -1f, 4f));
            const int n = 5;
            for (int i = 0; i < n; i++)
            {
                float h = Hash(i, seed), s = i / (n - 1f) * 2f - 1f, out01 = way == 0f ? Mathf.Abs(s) : 0.5f + 0.5f * s * way;
                float shut = KMath.Smooth01(HisameSpan(t, 7f + 7f * h * (1f - 0.4f * out01), 17f + 8f * h));
                float r = size * (0.15f + 0.07f * h - 0.05f * Mathf.Abs(s)) * Mathf.Lerp(0.5f, 1f, open) * (1f - shut);
                HisamePuffs[i] = new Vector3(feet.x + size * (0.34f * s * (0.55f + 0.45f * open) + (way == 0f ? 0.12f * s : 0.2f * way) * open * (0.6f + t * 2.2f)), feet.y + r * 0.72f + size * 0.05f * h, r);
            }
            HisameCloud(ink, n);
            for (int i = 0; i < 4; i++)
            {
                float h = Hash(i + 41, seed), x = feet.x + size * 0.42f * ((i + 0.5f) / 4f * 2f - 1f), y = feet.y + size * (0.55f + 0.5f * h) - 3.4f * t * (0.5f + t * 5f);
                float len = size * (0.24f + 0.2f * h), left = 1f - HisameSpan(t, 6f, 15f);
                if (y > feet.y) HisameNeedle(ink, new Vector2(x + 0.05f, y + len), new Vector2(x, y), 0.011f * left, HisameEdge);
            }
        }

        /// <summary>The smoke bomb's screen, behind the fighters: one flat cloud that jumps open round where it burst and closes again puff by puff. Gone in half a second.</summary>
        static void HisameScreenArt(Ribbon ink, Vector2 c, float t, float seed)
        {
            float open = KMath.Apply(Ease.OutExpo, HisameSpan(t, -1f, 5f));
            const int n = 10;
            for (int i = 0; i < n; i++)
            {
                float h = Hash(i, seed), g = Hash(i + 19, seed), a = i * 137.5f + 40f * h, far = i == 0 ? 0f : Mathf.Lerp(0.34f, 0.62f, g);
                Vector2 d = KMath.Dir(a);
                float shut = KMath.Smooth01(HisameSpan(t, 9f + 8f * h, 20f + 10f * h));
                float r = (i == 0 ? 0.42f : 0.2f + 0.17f * h) * Mathf.Lerp(0.35f, 1f, open) * (1f - shut);
                HisamePuffs[i] = new Vector3(c.x + d.x * far * 1.15f * open, Mathf.Max(c.y + d.y * far * 0.82f * open + 0.25f * t, c.y - 0.42f + r * 0.6f), r);
            }
            HisameCloud(ink, n, 0.018f);
        }

        /// <summary>The bomb's own flash and the few low puffs in front of the fighters, which reach no higher than a shin.</summary>
        static void HisameScreenFrontArt(Ribbon ink, Ribbon hot, Vector2 c, float floor, float t, float seed)
        {
            float open = KMath.Apply(Ease.OutExpo, HisameSpan(t, 0f, 6f));
            const int n = 6;
            for (int i = 0; i < n; i++)
            {
                // two clumps that part to the sides, so nobody's feet are hidden for long
                float h = Hash(i + 7, seed), side = i < 3 ? -1f : 1f, s = side * (1f + 0.3f * (i % 3 - 1)), r = (i % 3 == 1 ? 0.17f : 0.11f + 0.04f * h) * open * (1f - KMath.Smooth01(HisameSpan(t, 8f + 5f * h, 18f + 6f * h)));
                HisamePuffs[i] = new Vector3(c.x + s * (0.2f + 0.36f * open), floor + r * 0.7f, r);
            }
            HisameCloud(ink, n);
            float lit = 1f - HisameSpan(t, 1f, 6f);
            for (int i = 0; i < 7; i++)
            {
                Vector2 d = KMath.Dir(i * 360f / 7f + 20f * Hash(i + 3, seed));
                HisameNeedle(ink, c + d * (0.1f + 0.3f * open), c + d * (0.24f + 0.5f * open), 0.017f * lit, HisameEdge);
            }
            if (hot != null) GlintShape(hot, c, 0.3f * lit, 45f, HisamePale, HisamePale);
        }

        // ------------------------------------------------------------------------------------------ what she throws

        /// <summary>The wake of the rain gust: lines of rain it drags along, the outer two off the points of the blade. <paramref name="way"/> is its velocity.</summary>
        static void HisameGustTailArt(Ribbon ink, Vector2 p, Vector2 way, float t, float seed)
        {
            Vector2 d = way.sqrMagnitude > 1e-6f ? way.normalized : Vector2.right, n = new(-d.y, d.x);
            float open = HisameSpan(t, 0f, 5f);
            int beat = Mathf.FloorToInt(t * 20f);
            for (int i = 0; i < 6; i++)
            {
                float s = (i - 2.5f) / 2.5f, h = Hash(i + beat * 11, seed), back = 0.24f * s * s;
                Vector2 head = p - d * (back + (Mathf.Abs(s) > 0.9f ? 0.02f : 0.1f + 0.1f * h)) + n * (s * 0.34f);
                HisameNeedle(ink, head - d * ((0.24f + 0.42f * h) * open), head, 0.008f + 0.006f * h, (i & 1) == 0 ? HisameEdge : HisameWater);
            }
        }

        /// <summary>The gust breaks: the blade goes to pieces that fly on and fall.</summary>
        static void HisameGustBreakArt(Ribbon ink, Ribbon hot, Vector2 p, float dir, float t, float seed)
        {
            float go = KMath.Apply(Ease.OutCubic, HisameSpan(t, -1f, 13f)), left = 1f - KMath.Smooth01(HisameSpan(t, 3f, 15f));
            for (int i = 0; i < 5; i++)
            {
                float s = (i - 2f) / 2f, h = Hash(i, seed), a = s * 52f + 14f * (h - 0.5f);
                Vector2 d = KMath.Dir(a);
                d.x *= dir;
                Vector2 c = p + new Vector2(-dir * 0.16f * s * s, s * 0.24f) + d * ((0.12f + 0.36f * h) * go), along = KMath.Rot(new Vector2(-d.y, d.x), (h - 0.5f) * 120f * go) * (0.15f * left);
                HisameBlade(ink, i == 2 ? hot : null, c - along, c + along, 0.02f, 0.07f * left, 0f, 1f);
            }
            HisameRainOffArt(ink, p, new Vector2(dir, 0.25f).normalized, 130f, 6, 3.6f, t, 0.3f, seed + 0.4f);
        }

        // ------------------------------------------------------------------------------------------ the cut that comes late

        /// <summary>
        /// The warning of <c>InazumaDelayedSlash</c>: a thread of water on the deck as wide as the box, with a spike of the fan at each end from the first frame, rain ringing in it, and over it a hair of
        /// light at the slant of the cut to come. The hair draws taut as <paramref name="q"/> nears 1.
        /// </summary>
        static void HisameLateMarkArt(Ribbon ink, Vector2 g, float wide, float high, float t, float q, float seed)
        {
            float hw = wide * 0.5f, near = KMath.Smooth01((q - 0.5f) / 0.5f), y = 0.028f;
            HisameNeedle(ink, g + new Vector2(-hw, y), g + new Vector2(0.04f, y), 0.011f + 0.008f * near, HisameWater);
            HisameNeedle(ink, g + new Vector2(hw, y), g + new Vector2(-0.04f, y), 0.011f + 0.008f * near, HisameWater);
            for (int side = -1; side <= 1; side += 2)
                HisameNeedle(ink, g + new Vector2(side * hw, 0f), g + new Vector2(side * (hw - 0.05f), 0.13f + 0.07f * near), 0.016f, HisameEdge);
            for (int i = 0; i < 2; i++)
            {
                float s = Mathf.Repeat(t * 3.2f + i * 0.5f, 1f), x = (Hash(i + Mathf.FloorToInt(t * 3.2f + i * 0.5f) * 5, seed) - 0.5f) * wide * 0.7f;
                HisameRipple(ink, g + new Vector2(x, y), 0.03f + 0.13f * s, 0.016f * (1f - s), HisameEdge);
            }
            Vector2 c = g + new Vector2(0f, high * 0.52f), d = new Vector2(wide, -high).normalized;
            float half = Mathf.Lerp(0.1f, 0.26f, KMath.Apply(Ease.OutQuad, HisameSpan(t, 0f, 8f))) + 0.12f * near;
            HisameNeedle(ink, c, c - d * half, 0.0065f + 0.005f * near, HisamePale);
            HisameNeedle(ink, c, c + d * half, 0.0065f + 0.005f * near, HisamePale);
        }

        /// <summary>The late cut: one blade of water from corner to corner of the box, lightning on its edge for the frames that hurt. Then it lets go and comes down as rain.</summary>
        static void HisameLateCutArt(Ribbon ink, Ribbon hot, Vector2 g, float wide, float high, float t, float seed)
        {
            float hw = wide * 0.5f, to = KMath.Apply(Ease.OutExpo, HisameSpan(t, -1.5f, 2f)), from = KMath.Apply(Ease.InQuad, HisameSpan(t, 7f, 16f)), thin = 1f - 0.7f * HisameSpan(t, 4f, 15f);
            Vector2 a = g + new Vector2(-hw, high), b = g + new Vector2(hw, 0.05f);
            HisameBlade(ink, hot, a, b, 0.2f, 0.21f * thin, from, to);
            float left = 1f - HisameSpan(t, 4f, 10f);
            HisameJag(ink, hot, a, b, 0.29f, 0.07f, 0.013f * left, 14, Mathf.FloorToInt(t * 20f), seed);
            float fall = Mathf.Max(0f, t - 3f / 60f);
            if (fall <= 0f) return;
            for (int i = 0; i < 8; i++)
            {
                float h = Hash(i, seed), s = (i + 0.3f + 0.4f * h) / 8f, y = 0.2f * 4f * s * (1f - s);
                Vector2 at = Vector2.Lerp(a, b, s) + Vector2.up * y + Vector2.down * (1.2f * fall + 7f * fall * fall);
                float shut = 1f - HisameSpan(t, 12f + 5f * h, 20f + 6f * h);
                if (at.y > g.y) HisameNeedle(ink, at + new Vector2(-0.03f, 0.16f + 0.12f * h), at, 0.011f * shut, HisameEdge);
                else HisameRipple(ink, new Vector2(at.x, g.y + 0.02f), 0.03f + 0.1f * (1f - shut), 0.014f * shut, HisameWater);
            }
        }

        /// <summary>The edge of the late cut alone, before the two of them: whoever it hits stands in the way of the blade itself.</summary>
        static void HisameLateEdgeArt(Ribbon ink, Vector2 g, float wide, float high, float t)
        {
            float hw = wide * 0.5f, to = KMath.Apply(Ease.OutExpo, HisameSpan(t, -1.5f, 2f)), from = KMath.Apply(Ease.InQuad, HisameSpan(t, 4f, 11f)), left = 1f - HisameSpan(t, 5f, 11f);
            Vector2 a = g + new Vector2(-hw, high), b = g + new Vector2(hw, 0.05f), p = Vector2.Lerp(a, b, from), q = Vector2.Lerp(a, b, to);
            HisameNeedle(ink, p, q, 0.05f * left, HisameDark);
            HisameNeedle(ink, p, q, 0.034f * left, HisameWater);
            HisameNeedle(ink, p, q, 0.016f * left, HisameEdge);
        }

        // ------------------------------------------------------------------------------------------ contact, guard, phase

        /// <summary>What a cut of hers leaves on whoever it hits: one short crossing blade and splinters of rain the way it went.</summary>
        static void HisameHitArt(Ribbon ink, Ribbon hot, Vector2 p, Vector2 dir, float size, float t, float seed)
        {
            Vector2 cut = KMath.Rot(dir, 38f - 76f * Hash(5, seed));
            float to = KMath.Apply(Ease.OutExpo, HisameSpan(t, -1f, 2.5f)), from = KMath.Apply(Ease.InQuad, HisameSpan(t, 3f, 11f)), left = 1f - HisameSpan(t, 3f, 12f);
            HisameBlade(ink, hot, p - cut * size, p + cut * size, 0.07f * size, 0.2f * size * (0.4f + 0.6f * left), from, to);
            float go = KMath.Apply(Ease.OutCubic, HisameSpan(t, -1f, 9f));
            for (int i = 0; i < 6; i++)
            {
                float h = Hash(i, seed);
                Vector2 d = KMath.Rot(dir, ((i + 0.5f) / 6f - 0.5f) * 104f + 14f * (h - 0.5f));
                float r0 = size * (0.12f + 0.75f * go * (0.6f + 0.5f * h));
                HisameNeedle(ink, p + d * r0, p + d * (r0 + size * (0.5f + 0.4f * h) * (0.35f + 0.65f * left)), size * 0.042f * left, i % 3 == 0 ? HisameEdge : HisameWater);
            }
        }

        /// <summary>A guard holds: the blade splits on it into two that run off to both sides, and drops spring back.</summary>
        static void HisameGuardArt(Ribbon ink, Ribbon hot, Vector2 p, Vector2 dir, float size, float t, float seed)
        {
            float go = KMath.Apply(Ease.OutCubic, HisameSpan(t, -1f, 7f)), left = 1f - HisameSpan(t, 2f, 11f);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector2 d = KMath.Rot(dir, side * 68f), a = p + d * (size * 0.5f * go * (1f - left)), b = p + d * (size * (0.35f + 0.65f * go));
                HisameBlade(ink, hot, side > 0 ? a : b, side > 0 ? b : a, 0.08f * size, 0.13f * size * left, 0f, 1f);
            }
            HisameRainOffArt(ink, p, -dir, 90f, 4, 2.6f, t, 0.24f, seed);
            if (hot != null) GlintShape(hot, p, size * 0.36f * (1f - HisameSpan(t, 1f, 6f)), 0f, HisamePale, HisamePale);
        }

        /// <summary>"Downpour": a war fan of rain opens behind her from one side to the other, draws out to its rim, and falls.</summary>
        static void HisamePhaseArt(Ribbon ink, Ribbon hot, Vector2 feet, float t, float seed)
        {
            // No blow lands here, so it stays under a metre: a fan behind her hood and shoulders, not scenery behind the two of them.
            const float R = 0.5f;
            Vector2 hand = feet + Vector2.up * 1.95f;
            float open = KMath.Apply(Ease.OutExpo, HisameSpan(t, -0.5f, 7f)), spent = KMath.Apply(Ease.InOutQuad, HisameSpan(t, 10f, 23f));
            HisameFan(ink, hot, hand, 90f, 172f, R, open, spent, 11);
            for (int i = 0; i < 12; i++)
            {
                // the rim comes down where it stood
                float h = Hash(i, seed), a = 8f + 164f * i / 11f, fall = Mathf.Max(0f, t - (9f + 5f * h) / 60f), left = 1f - HisameSpan(t, 22f, 31f);
                if (fall <= 0f) continue;
                Vector2 at = hand + KMath.Dir(a) * R + new Vector2(-0.4f * fall, -(1.5f * fall + 8f * fall * fall));
                if (at.y > feet.y) HisameNeedle(ink, at + new Vector2(0.03f, 0.16f + 0.1f * h), at, 0.011f * left, HisameEdge);
            }
        }
    }
}
