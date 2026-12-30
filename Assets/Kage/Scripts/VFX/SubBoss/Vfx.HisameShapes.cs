using UnityEngine;

namespace Kage
{
    /// <summary>
    /// What Hisame's effects are made of (docs/act1-subbosses-vfx.md §3): thin blades of water with a pale edge, needles of rain, the ribs and panels of her war fans, and mist in flat puffs with
    /// an outline. Rain blue on dark steel. A blade of hers is narrow and its tail breaks into drops, a fan narrows out to its rim, and mist closes puff by puff: nothing fades.
    /// These only draw. A piece takes two ribbons, flat colour and added light; either may be null.
    /// </summary>
    public partial class Vfx
    {
        /// <summary>The body of the water, her rain blue.</summary>
        public static readonly Color HisameWater = HisamePalette.Accent;
        public static readonly Color HisameDeep = HisamePalette.AccentDeep;
        /// <summary>The edge that cuts.</summary>
        public static readonly Color HisameEdge = Color.Lerp(HisamePalette.Pale, Color.white, 0.62f);
        public static readonly Color HisamePale = HisamePalette.Pale;
        /// <summary>The outline of everything.</summary>
        public static readonly Color HisameDark = HisamePalette.RainDeep;
        public static readonly Color HisameSmoke = HisamePalette.Smoke;
        public static readonly Color HisameSmokeDark = HisamePalette.SmokeDark;
        public static readonly Color HisameSmokeLit = Color.Lerp(HisamePalette.Smoke, HisamePalette.Pale, 0.2f);

        internal const int HisamePlaces = 40;
        const float HisameLine = 0.011f;

        // One blade, worked out and painted within one call, on the main thread. HisameAcross points from the edge that cuts towards her hand.
        static readonly Vector2[] HisameAt = new Vector2[HisamePlaces], HisameHand = new Vector2[HisamePlaces], HisameAcross = new Vector2[HisamePlaces];
        static readonly float[] HisameBorn = new float[HisamePlaces], HisameSpeed = new float[HisamePlaces], HisameWide = new float[HisamePlaces], HisameAge = new float[HisamePlaces];

        static float HisameSpan(float t, float from, float to) => Mathf.Clamp01((t * 60f - from) / Mathf.Max(0.01f, to - from));

        /// <summary>A strip of the blade between two shares of its width, pushed out by <paramref name="e0"/> and <paramref name="e1"/> metres. Nothing where the blade is out.</summary>
        static void HisameStrip(Ribbon rib, int first, int n, float from, float to, float e0, float e1, Color c)
        {
            rib.Break();
            for (int i = first; i < n; i++)
            {
                float w = HisameWide[i];
                if (w < 0.006f) { rib.Break(); continue; }
                float e = Mathf.Min(1f, w / 0.03f);
                rib.Add(HisameAt[i] + HisameAcross[i] * (from * w - e0 * e), HisameAt[i] + HisameAcross[i] * (to * w + e1 * e), c, c);
            }
            rib.Break();
        }

        /// <summary>Paints the blade laid out in the arrays above: outline, deep water, water, and the pale edge that went first.</summary>
        static void HisamePaint(Ribbon ink, Ribbon hot, int n)
        {
            if (ink != null)
            {
                HisameStrip(ink, 0, n, 0f, 1f, HisameLine, HisameLine * 1.2f, HisameDark);
                HisameStrip(ink, 0, n, 0f, 1f, 0f, 0f, HisameDeep);
                HisameStrip(ink, 0, n, 0f, 0.66f, 0f, 0f, HisameWater);
                HisameStrip(ink, 0, n, 0f, 0.3f, 0f, 0f, HisameEdge);
            }
            if (hot != null) HisameStrip(hot, n / 3, n, 0f, 0.2f, 0.002f, 0f, HisamePale);
        }

        /// <summary>
        /// The cut of one fan along <paramref name="n"/> drawings of it, from the hand (<paramref name="hold"/>) to the rim (<paramref name="end"/>), as it is at <paramref name="now"/>. Before
        /// <paramref name="opens"/> it is only a hair of water: the turn that brings the fan round. Behind the edge the ribs of the fan stand for a moment where they went through. <paramref name="echoes"/>
        /// thinner lines run outside it. False while the way is too short to be a cut.
        /// </summary>
        internal static bool HisameCutArt(Ribbon ink, Ribbon hot, Vector2[] hold, Vector2[] end, float[] time, int n, float now, float life, float width, float length, float floor, float opens, int echoes)
        {
            if (n < 2 || !KasaneEven(hold, end, time, n, length, floor, HisameAt, HisameHand, HisameBorn, HisameSpeed)) return false;
            for (int pass = 0; pass < 14; pass++)
            {
                Vector2 last = HisameAt[0];
                for (int i = 1; i < HisamePlaces - 1; i++)
                {
                    Vector2 here = HisameAt[i];
                    HisameAt[i] = last * 0.25f + here * 0.5f + HisameAt[i + 1] * 0.25f;
                    last = here;
                }
            }
            float run = 0f, towards = 0f, fast = 0f, dash = 0f;
            for (int i = 1; i < HisamePlaces; i++) run += (HisameAt[i] - HisameAt[i - 1]).magnitude;
            float grown = KMath.Smooth01(Mathf.InverseLerp(0.2f, 0.5f, run));
            for (int i = 0; i < HisamePlaces; i++)
            {
                Vector2 way = HisameAt[Mathf.Min(HisamePlaces - 1, i + 1)] - HisameAt[Mathf.Max(0, i - 1)], to = HisameHand[i] - HisameAt[i];
                way = way.sqrMagnitude > 1e-10f ? way.normalized : Vector2.right;
                HisameAcross[i] = new Vector2(-way.y, way.x);
                HisameWide[i] = Vector2.Dot(HisameAcross[i], to) / Mathf.Max(0.05f, to.magnitude);
                towards += HisameWide[i];
            }
            float sign = towards < 0f ? -1f : 1f, turning = 0f;
            for (int i = 0; i < HisamePlaces; i++)
            {
                float u = i / (HisamePlaces - 1f), age = Mathf.Clamp01((now - HisameBorn[i]) / (life * (0.6f + 0.4f * u)));
                float turned = KMath.Smooth01((HisameWide[i] * sign - 0.1f) / 0.55f);
                HisameAcross[i] *= sign;
                HisameAge[i] = age;
                turning += turned / HisamePlaces;
                fast = Mathf.Max(fast, HisameSpeed[i]);
                // slim at both ends, broadest two thirds of the way
                float body = Mathf.Pow(Mathf.Sin(Mathf.Lerp(0.05f, 0.985f, Mathf.Pow(u, 1.25f)) * Mathf.PI), 0.8f);
                float w = width * grown * body * Mathf.Lerp(0.5f, 1f, turned) * KMath.Smooth01((fast - 2f) / 5f) * (1f - age * age);
                if (HisameBorn[i] < opens) w *= 0.3f;
                // the tail lets go in drops: gaps that eat back towards the edge
                if (i > 0) dash += (HisameAt[i] - HisameAt[i - 1]).magnitude;
                float gap = Mathf.Clamp01(0.75f * (1f - u * 1.9f) + 1.25f * (age - 0.45f));
                if (Mathf.Repeat(dash / 0.17f, 1f) < gap) w = 0f;
                HisameWide[i] = w;
                HisameAt[i] -= HisameAcross[i] * (0.5f * w * (1f - turned));
            }
            // where the ribs went through, only behind a fan that swung round the hand
            if (ink != null && turning > 0.45f)
                for (int k = 0; k < 6; k++)
                {
                    int i = Mathf.RoundToInt(Mathf.Lerp(0.42f, 0.95f, k / 5f) * (HisamePlaces - 1));
                    float left = 1f - HisameAge[i] * 1.7f;
                    if (left <= 0.05f || HisameWide[i] < 0.02f) continue;
                    Vector2 to = HisameHand[i] - HisameAt[i];
                    HisameNeedle(ink, HisameAt[i] + to * (0.2f + 0.36f * left), HisameAt[i] + to * 0.02f, 0.0075f * left, HisamePale);
                }
            HisamePaint(ink, hot, HisamePlaces);
            if (ink == null) return true;
            for (int e = 1; e <= echoes; e++)
            {
                ink.Break();
                for (int i = 0; i < HisamePlaces; i++)
                {
                    float u = i / (HisamePlaces - 1f), thin = 0.0075f * Mathf.Sin(Mathf.InverseLerp(0.34f, 0.93f, u) * Mathf.PI) * (1f - HisameAge[i]) * Mathf.Min(1f, HisameWide[i] / 0.03f);
                    if (thin < 0.0018f) { ink.Break(); continue; }
                    Vector2 mid = HisameAt[i] - HisameAcross[i] * (0.045f * e + 0.05f * HisameAge[i]);
                    ink.Add(mid - HisameAcross[i] * thin, mid + HisameAcross[i] * thin, HisamePale, HisamePale);
                }
                ink.Break();
            }
            return true;
        }

        /// <summary>
        /// One free blade from <paramref name="a"/> to <paramref name="b"/>, bowed by <paramref name="bow"/> metres to its left, pointed at both ends. Only the part between <paramref name="from"/> and
        /// <paramref name="to"/> (0 to 1) is there.
        /// </summary>
        static void HisameBlade(Ribbon ink, Ribbon hot, Vector2 a, Vector2 b, float bow, float width, float from, float to)
        {
            if (to - from < 0.03f || width < 0.006f) return;
            Vector2 d = b - a, left = new Vector2(-d.y, d.x).normalized;
            const int n = 22;
            for (int i = 0; i < n; i++)
            {
                float u = i / (n - 1f), s = Mathf.Lerp(from, to, u);
                Vector2 way = d + left * (bow * 4f * (1f - 2f * s));
                HisameAcross[i] = new Vector2(way.y, -way.x).normalized;
                HisameAt[i] = a + d * s + left * (bow * 4f * s * (1f - s));
                HisameWide[i] = width * Mathf.Pow(Mathf.Sin(Mathf.Lerp(0.02f, 0.98f, u) * Mathf.PI), 0.75f);
            }
            HisamePaint(ink, hot, n);
        }

        /// <summary>A needle of rain from its tail to its head, <paramref name="half"/> metres to a side at its thickest, on a dark edge.</summary>
        static void HisameNeedle(Ribbon rib, Vector2 tail, Vector2 head, float half, Color c)
        {
            if (rib == null || half < 0.0015f) return;
            Vector2 d = head - tail;
            if (d.sqrMagnitude < 1e-7f) return;
            Vector2 u = d.normalized, n = new(-u.y, u.x), mid = tail + d * 0.72f;
            for (int pass = 0; pass < 2; pass++)
            {
                float e = pass == 0 ? Mathf.Min(0.006f, half) : 0f, h = half + e;
                Color k = pass == 0 ? HisameDark : c;
                rib.AddTriangle(tail - u * e * 3f, mid + n * h, mid - n * h, k, k, k);
                rib.AddTriangle(head + u * e * 3f, mid - n * h, mid + n * h, k, k, k);
            }
        }

        /// <summary>
        /// Her war fan as light and water: <paramref name="ribs"/> steel ribs with spiked ends round <paramref name="hand"/>, and panels in two blues between them out at the rim. It stands open over
        /// <paramref name="sweep"/> degrees about <paramref name="mid"/> as <paramref name="open"/> goes to 1. As <paramref name="spent"/> goes to 1 panels and ribs draw out to the rim and are gone.
        /// </summary>
        static void HisameFan(Ribbon ink, Ribbon hot, Vector2 hand, float mid, float sweep, float r, float open, float spent, int ribs = 9)
        {
            if (spent >= 0.99f || open <= 0.03f || r < 0.03f) return;
            float half = sweep * 0.5f * open, inner = r * Mathf.Lerp(0.58f, 0.965f, spent), root = r * Mathf.Lerp(0.14f, 0.96f, spent), line = Mathf.Min(HisameLine, r * 0.03f);
            if (ink != null)
            {
                for (int pass = 0; pass < 2; pass++)
                    for (int i = 0; i < ribs - 1; i++)
                    {
                        float a0 = mid - half + 2f * half * i / (ribs - 1f), a1 = mid - half + 2f * half * (i + 1) / (ribs - 1f), e = pass == 0 ? line : 0f;
                        Vector2 d0 = KMath.Dir(a0), d1 = KMath.Dir(a1);
                        Color c = pass == 0 ? HisameDark : (i & 1) == 0 ? HisameWater : HisameDeep;
                        ink.Break();
                        ink.Add(hand + d0 * (inner - e), hand + d0 * (r + e), c, c);
                        ink.Add(hand + d1 * (inner - e), hand + d1 * (r + e), c, c);
                        ink.Break();
                        if (pass == 0) continue;
                        // the pale hem of the panel
                        float hem = r - Mathf.Min(0.1f * r, (r - inner) * 0.4f);
                        ink.Add(hand + d0 * hem, hand + d0 * r, HisameEdge, HisameEdge);
                        ink.Add(hand + d1 * hem, hand + d1 * r, HisameEdge, HisameEdge);
                        ink.Break();
                    }
                for (int i = 0; i < ribs; i++)
                {
                    Vector2 d = KMath.Dir(mid - half + 2f * half * i / (ribs - 1f));
                    HisameNeedle(ink, hand + d * root, hand + d * (r * 1.09f), r * 0.017f * (1f - 0.6f * spent), HisameEdge);
                }
            }
            if (hot == null) return;
            hot.Break();
            for (int i = 0; i <= ribs * 2; i++)
            {
                float s = i / (ribs * 2f), w = r * 0.022f * Mathf.Sin(s * Mathf.PI) * (1f - spent);
                Vector2 d = KMath.Dir(mid - half + 2f * half * s);
                hot.Add(hand + d * (r + w), hand + d * (r - w), HisamePale, HisamePale);
            }
            hot.Break();
        }

        /// <summary>A crooked thread of light from <paramref name="a"/> to <paramref name="b"/> on a dark edge, on a new way for every <paramref name="strike"/>: the lightning she had from Raikon, small.</summary>
        static void HisameJag(Ribbon ink, Ribbon hot, Vector2 a, Vector2 b, float bow, float jump, float half, int n, int strike, float seed)
        {
            if (half < 0.0018f) return;
            Vector2 d = b - a, up = new Vector2(-d.y, d.x).normalized;
            for (int pass = 0; pass < 3; pass++)
            {
                var rib = pass == 2 ? hot : ink;
                if (rib == null) continue;
                Color c = pass == 0 ? HisameDark : pass == 1 ? HisameEdge : HisamePale;
                rib.Break();
                for (int i = 0; i <= n; i++)
                {
                    float s = i / (float)n, ends = Mathf.Min(1f, 5f * Mathf.Min(s, 1f - s) + 0.08f), w = (pass == 0 ? half + 0.007f : pass == 1 ? half : half * 0.6f) * ends;
                    Vector2 p = a + d * s + up * (bow * 4f * s * (1f - s) + ((i & 1) == 0 ? 1f : -1f) * jump * (0.25f + 0.75f * Hash(i + strike * 17, seed)) * ends);
                    rib.Add(p + up * w, p - up * w, c, c);
                }
                rib.Break();
            }
        }

        /// <summary>A ring lying on the deck, <paramref name="rx"/> metres to its side, its line <paramref name="w"/> wide.</summary>
        static void HisameRipple(Ribbon rib, Vector2 g, float rx, float w, Color c)
        {
            if (rib == null || rx < 0.01f || w < 0.002f) return;
            const int seg = 22;
            const float Flat = 0.17f;
            rib.Break();
            for (int i = 0; i <= seg; i++)
            {
                Vector2 d = KMath.Dir(i * 360f / seg);
                rib.Add(g + new Vector2(d.x * rx, d.y * rx * Flat), g + new Vector2(d.x * Mathf.Max(0f, rx - w), d.y * Mathf.Max(0f, rx * Flat - w * 0.55f)), c, c);
            }
            rib.Break();
        }

        // x, y and radius of each puff of a cloud, worked out and drawn within one call
        static readonly Vector3[] HisamePuffs = new Vector3[12];

        /// <summary>
        /// The first <paramref name="n"/> puffs of <see cref="HisamePuffs"/> as one flat cloud: a common outline, a shaded body and a lit side up and to the left. Where puffs overlap there is no line, so it
        /// is a shape and not a heap of balls.
        /// </summary>
        static void HisameCloud(Ribbon rib, int n, float line = 0.014f)
        {
            if (rib == null) return;
            const int seg = 20;
            for (int pass = 0; pass < 3; pass++)
                for (int i = 0; i < n; i++)
                {
                    var p = HisamePuffs[i];
                    if (p.z < 0.012f) continue;
                    float r = pass == 0 ? p.z + Mathf.Min(line, p.z * 0.4f) : pass == 1 ? p.z : p.z * 0.68f;
                    Vector2 c = new Vector2(p.x, p.y) + (pass == 2 ? new Vector2(-0.14f, 0.25f) * p.z : Vector2.zero);
                    Color col = pass == 0 ? HisameDark : pass == 1 ? HisameSmokeDark : HisameSmokeLit;
                    for (int k = 0; k < seg; k++) rib.AddTriangle(c, c + KMath.Dir(k * 360f / seg) * r, c + KMath.Dir((k + 1) * 360f / seg) * r, col, col, col);
                }
        }

        /// <summary>The body of <c>hisame.rainGust.blade</c>: a thin blade of water standing on its edge, bowed forward, with the notches of the fan it was thrown from along its back.</summary>
        internal static Mesh HisameGustBody()
        {
            Vector2[] Bow(float high, float front, float deep, float grow, bool notched)
            {
                const int n = 15;
                // One point at either tip, shared by front and back: with two on the same spot the triangulator gives up and fills the hollow of the bow.
                var pts = new Vector2[n * 2 - 2];
                for (int i = 0; i < n; i++)
                {
                    float s = i / (n - 1f) * 2f - 1f, round = 1f - s * s, notch = notched && (i & 1) == 1 ? 0.045f * round : 0f;
                    pts[i] = new Vector2(front - 0.3f * s * s + grow, s * (high + grow * 1.6f));
                    if (i > 0 && i < n - 1) pts[n * 2 - 2 - i] = new Vector2(front - 0.3f * s * s - (deep + notch) * Mathf.Pow(round, 0.8f) - grow, s * (high + grow * 1.1f));
                }
                return pts;
            }
            return MeshKit.PolyMultiShared(new[]
            {
                (Bow(0.36f, 0.13f, 0.105f, 0.014f, true), HisameDark),
                (Bow(0.36f, 0.13f, 0.105f, 0f, true), HisameDeep),
                (Bow(0.355f, 0.13f, 0.075f, 0f, false), HisameWater),
                (Bow(0.35f, 0.132f, 0.032f, 0f, false), HisameEdge),
            }, Vector2.zero, "HisameRainGust");
        }

        /// <summary>The body of <c>hisame.smokeBomb</c>, <paramref name="r"/> metres: a dark ball in two bands of cord, a light on its shoulder and a lit fuse.</summary>
        internal static Mesh HisameBombBody(float r)
        {
            Vector2[] Ball(float s, float x = 0f, float y = 0f)
            {
                var pts = new Vector2[18];
                for (int i = 0; i < pts.Length; i++) pts[i] = new Vector2(x, y) * r + KMath.Dir(i * 20f) * (s * r);
                return pts;
            }
            Vector2[] Box(float x0, float y0, float x1, float y1) => new[] { new Vector2(x0, y0) * r, new Vector2(x1, y0) * r, new Vector2(x1, y1) * r, new Vector2(x0, y1) * r };
            return MeshKit.PolyMultiShared(new[]
            {
                (Ball(1.14f), HisameEdge), (Ball(1f), HisameDark), (Ball(0.84f), HisamePalette.RainLit), (Ball(0.3f, -0.36f, 0.4f), HisameWater),
                (Box(-0.95f, -0.12f, 0.95f, 0.1f), HisameSmoke), (Box(-0.13f, 0.86f, 0.13f, 1.4f), HisameSmoke), (Box(-0.2f, 1.32f, 0.2f, 1.66f), HisameEdge),
            }, Vector2.zero, "HisameSmokeBomb");
        }
    }
}
