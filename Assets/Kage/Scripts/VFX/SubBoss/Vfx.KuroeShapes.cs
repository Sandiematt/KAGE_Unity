using UnityEngine;

namespace Kage
{
    /// <summary>
    /// What Kuroe's effects are made of (docs/act1-subbosses-vfx.md §3): brush strokes with a loaded head and a dry tail, blots, tongues of ink, and the censor's square seal
    /// and bars. Her ink is black and so are the stages, so every piece of it lies on an edge of her paper ivory and carries one line of nib gold: the edge is what the eye
    /// finds, and the black stays black. Nothing fades. A stroke dries out into streaks, a seal is struck out bar by bar, a blot draws itself in.
    /// These only draw. Clocks and places are in the other files of hers. A piece takes two ribbons, flat ink and added gold; either may be null.
    /// </summary>
    public partial class Vfx
    {
        /// <summary>Void-black sumi, the body of everything.</summary>
        public static readonly Color KuroeInk = KuroePalette.InkDeep;
        /// <summary>The wet light on it, its second value.</summary>
        public static readonly Color KuroeSheen = Color.Lerp(KuroePalette.InkLit, KuroePalette.PaperShade, 0.22f);
        /// <summary>The edge that carries the black on a dark stage.</summary>
        public static readonly Color KuroePaper = KuroePalette.Paper;
        /// <summary>The gold of the nib and of the seal's frame.</summary>
        public static readonly Color KuroeGold = KuroePalette.Gold;
        public static readonly Color KuroeGoldDeep = KuroePalette.GoldDark;
        /// <summary>Gold where it is hottest: only thin lines, added.</summary>
        public static readonly Color KuroeGoldHot = Color.Lerp(KuroePalette.Gold, KuroePalette.Paper, 0.45f);

        internal const int KuroePlaces = 40;
        const int KuroeLanes = 6;
        const float KuroeRim = 0.012f;

        // One stroke, worked out and painted within one call, on the main thread. KuroeAcross points from the gold edge into the stroke.
        static readonly Vector2[] KuroeAt = new Vector2[KuroePlaces], KuroeHand = new Vector2[KuroePlaces], KuroeAcross = new Vector2[KuroePlaces];
        static readonly float[] KuroeBorn = new float[KuroePlaces], KuroeSpeed = new float[KuroePlaces], KuroeWide = new float[KuroePlaces], KuroeDry = new float[KuroePlaces];

        /// <summary>How much brush is on the paper at <paramref name="u"/> of a stroke: it goes down thin, swells, and ends round and loaded.</summary>
        static float KuroeLoad(float u)
        {
            const float Belly = 0.8f;
            if (u < Belly) return Mathf.Lerp(0.34f, 1f, KMath.Smooth01(u / Belly));
            float x = (u - Belly) / (1f - Belly);
            return Mathf.Sqrt(Mathf.Max(0f, 1f - x * x));
        }

        /// <summary>How far in from the gold edge the brush is at <paramref name="u"/>, as a share of its full width: its head is round on both sides.</summary>
        static float KuroeHead(float u) => u < 0.8f ? 0f : 0.5f * (1f - KuroeLoad(u));

        /// <summary>
        /// Paints the stroke laid out in the arrays above, <paramref name="n"/> places long: six lanes of bristles, each on its own edge of ivory. Where the brush is wet they are one
        /// black body. As a place dries (<see cref="KuroeDry"/>, 0 to 1) the lanes thin and break off one after the other, and the stage shows between them.
        /// </summary>
        static void KuroePaint(Ribbon ink, Ribbon hot, int n, float seed, float rim = KuroeRim)
        {
            if (ink != null) KuroeBody(ink, n, seed, rim);
            if (hot == null) return;
            hot.Break();
            for (int i = n / 2; i < n; i++)
            {
                float w = KuroeWide[i], s = (i - n * 0.5f) / (n * 0.5f), thin = Mathf.Min(0.012f, w * 0.1f) * Mathf.Sin(Mathf.Clamp01(s) * Mathf.PI) * (1f - Mathf.Clamp01(KuroeDry[i] * 1.8f));
                if (thin < 0.0015f) { hot.Break(); continue; }
                hot.Add(KuroeAt[i] - KuroeAcross[i] * (rim + thin), KuroeAt[i] + KuroeAcross[i] * thin * 0.4f, KuroeGoldHot, KuroeGoldHot);
            }
            hot.Break();
        }

        static void KuroeBody(Ribbon ink, int n, float seed, float rim)
        {
            for (int pass = 0; pass < 2; pass++)
                for (int k = 0; k < KuroeLanes; k++)
                {
                    float gives = 0.4f + 0.58f * Hash(k, seed);          // how dry this bristle gets before it leaves the paper
                    ink.Break();
                    for (int i = 0; i < n; i++)
                    {
                        float w = KuroeWide[i], dry = KuroeDry[i], live = KMath.Smooth01((gives - dry) / 0.14f);
                        float half = 0.5f * w / KuroeLanes * (1.12f - 0.62f * KMath.Smooth01((dry - 0.1f) / 0.55f)) * live;
                        if (w < 0.012f || half < 0.0022f) { ink.Break(); continue; }
                        float mid = w * (k + 0.5f) / KuroeLanes, e = pass == 0 ? Mathf.Min(rim, half * 0.8f) : 0f;
                        Vector2 across = KuroeAcross[i];
                        ink.Add(KuroeAt[i] + across * (mid - half - e), KuroeAt[i] + across * (mid + half + e), pass == 0 ? KuroePaper : KuroeInk, pass == 0 ? KuroePaper : KuroeInk);
                    }
                    ink.Break();
                }
            // the wet light, a third of the way in, only where the ink still stands
            KuroeLine(ink, n, 0.3f, 0.075f, 0.42f, KuroeSheen);
            // the nib's gold along the side that went first
            ink.Break();
            for (int i = 0; i < n; i++)
            {
                float w = KuroeWide[i], thin = Mathf.Min(0.017f, w * 0.16f) * (1f - KMath.Smooth01((KuroeDry[i] - 0.5f) / 0.35f));
                if (w < 0.02f || thin < 0.002f) { ink.Break(); continue; }
                ink.Add(KuroeAt[i] - KuroeAcross[i] * (rim + thin * 0.4f), KuroeAt[i] + KuroeAcross[i] * thin, KuroeGold, KuroeGold);
            }
            ink.Break();
        }

        static void KuroeLine(Ribbon rib, int n, float at, float share, float driest, Color c)
        {
            rib.Break();
            for (int i = 0; i < n; i++)
            {
                float u = i / (n - 1f), w = KuroeWide[i], half = 0.5f * share * w * Mathf.Sin(Mathf.InverseLerp(0.3f, 0.94f, u) * Mathf.PI) * (1f - KMath.Smooth01(KuroeDry[i] / driest));
                if (half < 0.0018f) { rib.Break(); continue; }
                Vector2 mid = KuroeAt[i] + KuroeAcross[i] * (at * w);
                rib.Add(mid - KuroeAcross[i] * half, mid + KuroeAcross[i] * half, c, c);
            }
            rib.Break();
        }

        /// <summary>
        /// The cut of the brush along <paramref name="n"/> drawings of it, from the hand (<paramref name="hold"/>) to its point (<paramref name="end"/>), as it is at <paramref name="now"/>.
        /// Between two drawings the brush turns round the hand. False while the way is too short to be a cut.
        /// </summary>
        internal static bool KuroeCutArt(Ribbon ink, Ribbon hot, Vector2[] hold, Vector2[] end, float[] time, int n, float now, float life, float width, float length, float floor, float seed, float shut)
        {
            if (n < 2 || !KasaneEven(hold, end, time, n, length, floor, KuroeAt, KuroeHand, KuroeBorn, KuroeSpeed)) return false;
            KuroeSmooth();
            KuroeRound();
            float run = 0f, towards = 0f;
            for (int i = 1; i < KuroePlaces; i++) run += (KuroeAt[i] - KuroeAt[i - 1]).magnitude;
            float grown = KMath.Smooth01(Mathf.InverseLerp(0.25f, 0.7f, run));
            for (int i = 0; i < KuroePlaces; i++)
            {
                Vector2 way = KuroeAt[Mathf.Min(KuroePlaces - 1, i + 1)] - KuroeAt[Mathf.Max(0, i - 1)], to = KuroeHand[i] - KuroeAt[i];
                way = way.sqrMagnitude > 1e-10f ? way.normalized : Vector2.right;
                KuroeAcross[i] = new Vector2(-way.y, way.x);
                KuroeWide[i] = Vector2.Dot(KuroeAcross[i], to) / Mathf.Max(0.05f, to.magnitude);
                towards += KuroeWide[i];
            }
            float sign = towards < 0f ? -1f : 1f, fast = 0f;
            for (int i = 0; i < KuroePlaces; i++)
            {
                float u = i / (KuroePlaces - 1f), age = Mathf.Clamp01((now - KuroeBorn[i]) / life), turned = KMath.Smooth01((KuroeWide[i] * sign - 0.1f) / 0.6f);
                KuroeAcross[i] *= sign;
                fast = Mathf.Max(fast, KuroeSpeed[i]);               // one stroke swells once, however unevenly the drawings are spaced
                float w = width * grown * KuroeLoad(u) * Mathf.Lerp(0.55f, 1f, turned) * KMath.Smooth01((fast - 2.5f) / 6f) * (1f - 0.55f * age * age);
                KuroeWide[i] = age >= 1f ? 0f : w * Mathf.Lerp(1f, 1f - 0.6f * KMath.Smooth01((u - 0.7f) / 0.3f), shut);
                // the tail is dry from the start and the rest dries after it
                KuroeDry[i] = Mathf.Clamp01(0.62f * Mathf.Pow(1f - u, 1.35f) + 1.05f * age * age);
                // a thrust lies along its own way instead of to one side of it
                KuroeAt[i] += KuroeAcross[i] * (width * grown * KuroeHead(u) - 0.5f * w * (1f - turned));
            }
            KuroePaint(ink, hot, KuroePlaces, seed);
            return true;
        }

        // The drawings come at 15 to 30 a second: what is left of their corners is taken off, between the ends.
        static void KuroeSmooth()
        {
            for (int pass = 0; pass < 14; pass++)
            {
                Vector2 last = KuroeAt[0];
                for (int i = 1; i < KuroePlaces - 1; i++)
                {
                    Vector2 here = KuroeAt[i];
                    KuroeAt[i] = last * 0.25f + here * 0.5f + KuroeAt[i + 1] * 0.25f;
                    last = here;
                }
            }
        }

        /// <summary>A level cut comes round between her and the camera: the straight line between two level drawings is bowed towards the viewer.</summary>
        static void KuroeRound()
        {
            Vector2 chord = KuroeAt[KuroePlaces - 1] - KuroeAt[0];
            float wide = Mathf.Abs(chord.x), level = KMath.Smooth01(Mathf.InverseLerp(1.2f, 2.2f, wide)) * Mathf.InverseLerp(0.45f, 0.25f, Mathf.Abs(chord.y) / Mathf.Max(0.01f, wide));
            if (level <= 0f) return;
            float high = 0f;
            for (int i = 0; i < KuroePlaces; i++)
                high = Mathf.Max(high, Mathf.Abs(KuroeAt[i].y - Mathf.Lerp(KuroeAt[0].y, KuroeAt[KuroePlaces - 1].y, i / (KuroePlaces - 1f))));
            level *= Mathf.InverseLerp(0.3f, 0.12f, high);           // it already goes over or under
            for (int i = 0; i < KuroePlaces; i++) KuroeAt[i].y -= level * 0.13f * wide * Mathf.Sin(i / (KuroePlaces - 1f) * Mathf.PI);
        }

        /// <summary>
        /// One free stroke from <paramref name="a"/> to <paramref name="b"/>, bowed by <paramref name="bow"/> metres to its left, loaded at b. Only the part between <paramref name="from"/> and
        /// <paramref name="to"/> (0 to 1) is on the paper; <paramref name="dry"/> dries it. <paramref name="flat"/>: a flat brush, square at both ends, as the censor strikes a line out.
        /// </summary>
        static void KuroeStroke(Ribbon ink, Ribbon hot, Vector2 a, Vector2 b, float bow, float width, float from, float to, float dry, float seed, bool flat = false, float rim = KuroeRim)
        {
            if (to - from < 0.02f || width < 0.008f) return;
            Vector2 d = b - a, left = new Vector2(-d.y, d.x).normalized;
            const int n = 20;
            for (int i = 0; i < n; i++)
            {
                float u = Mathf.Sin(i / (n - 1f) * Mathf.PI * 0.5f), s = Mathf.Lerp(from, to, u);        // closest together at the head, where it is round
                Vector2 way = d + left * (bow * 4f * (1f - 2f * s));
                Vector2 into = new Vector2(way.y, -way.x).normalized;
                float w = width * (flat ? 1f - 0.16f * u : KuroeLoad(u));
                KuroeAcross[i] = into;
                KuroeAt[i] = a + d * s + left * (bow * 4f * s * (1f - s)) + into * (flat ? -0.5f * w : width * (KuroeHead(u) - 0.5f * (KuroeLoad(u) + 2f * KuroeHead(u))));
                KuroeWide[i] = w;
                KuroeDry[i] = Mathf.Clamp01(dry + (flat ? 0.5f * Mathf.Pow(u, 3f) : 0.55f * Mathf.Pow(1f - u, 1.4f)));
            }
            KuroePaint(ink, hot, n, seed, rim);
        }

        static void KuroeQuad(Ribbon rib, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color col)
        {
            rib.Break();
            rib.Add(a, b, col, col);
            rib.Add(d, c, col, col);
            rib.Break();
        }

        /// <summary>One drop of ink <paramref name="len"/> long, flying along <paramref name="dir"/>: round in front, pointed behind, on an ivory edge.</summary>
        static void KuroeDrop(Ribbon rib, Vector2 p, Vector2 dir, float len, float w)
        {
            if (rib == null || w < 0.003f) return;
            Vector2 d = dir.sqrMagnitude > 1e-8f ? dir.normalized : Vector2.down, n = new(-d.y, d.x);
            for (int pass = 0; pass < 2; pass++)
            {
                float e = pass == 0 ? Mathf.Min(0.009f, w * 0.7f) : 0f, h = w + e;
                Color c = pass == 0 ? KuroePaper : KuroeInk;
                Vector2 tail = p - d * (len + e * 2f), nose = p + d * (h * 0.9f), l = p + n * h, r = p - n * h, fl = p + d * (h * 0.62f) + n * (h * 0.68f), fr = p + d * (h * 0.62f) - n * (h * 0.68f);
                rib.AddTriangle(tail, l, r, c, c, c);
                rib.AddTriangle(l, fl, r, c, c, c);
                rib.AddTriangle(fl, fr, r, c, c, c);
                rib.AddTriangle(fl, nose, fr, c, c, c);
            }
        }

        /// <summary><paramref name="count"/> drops thrown from <paramref name="p"/> along <paramref name="dir"/>, <paramref name="t"/> seconds later. They get smaller as they go, and lie flat where they land.</summary>
        static void KuroeSpatter(Ribbon rib, Vector2 p, Vector2 dir, float spreadDeg, int count, float speed, float t, float life, float floor, float seed, float size = 0.03f)
        {
            float u = t / life;
            if (rib == null || u >= 1f) return;
            const float Drag = 2.4f, Fall = 9.5f;
            for (int i = 0; i < count; i++)
            {
                float h = Hash(i, seed), g = Hash(i + 31, seed), ends = 0.62f + 0.38f * g;
                if (u >= ends) continue;
                Vector2 v = KMath.Rot(dir, ((i + 0.5f) / count - 0.5f + (h - 0.5f) * 0.3f) * spreadDeg) * (speed * (0.55f + 0.75f * g));
                Vector2 at = Thrown(p, v, t, Drag, Fall, floor + 0.01f), now = v * Mathf.Exp(-Drag * t) + Vector2.down * (Fall * t);
                float left = 1f - Mathf.Pow(u / ends, 2f), w = size * (0.55f + 0.7f * h) * left;
                if (at.y <= floor + 0.012f) KuroeQuad(rib, at + new Vector2(-w * 2f, 0f), at + new Vector2(-w * 1.2f, 0.012f), at + new Vector2(w * 1.2f, 0.012f), at + new Vector2(w * 2f, 0f), KuroeInk);
                else KuroeDrop(rib, at, now, Mathf.Clamp(now.magnitude * 0.035f, w * 1.5f, 0.2f) * left, w);
            }
        }

        /// <summary>
        /// A blot where ink has struck: a small body, and arms that run out to a drop each, longest along <paramref name="dir"/>. It is open at <paramref name="u"/> 0. Then the body draws itself in,
        /// the arms part from it and only their drops are left. <paramref name="r"/> is the reach of the longest arm.
        /// </summary>
        static void KuroeBlot(Ribbon rib, Vector2 c, float r, Vector2 dir, float u, float seed)
        {
            if (rib == null || u >= 1f || r < 0.01f) return;
            const int arms = 8, round = 14;
            float body = r * 0.4f * (1f - KMath.Smooth01(u * 1.25f)), left = 1f - u * u * u, neck = KMath.Smooth01((u - 0.2f) / 0.45f);
            for (int pass = 0; pass < 2; pass++)
            {
                float e = pass == 0 ? Mathf.Min(KuroeRim, 0.05f * r) * left : 0f;
                Color col = pass == 0 ? KuroePaper : KuroeInk;
                if (body > 0.012f)
                    for (int i = 0; i < round; i++)
                    {
                        float a0 = i * 360f / round, a1 = (i + 1) * 360f / round;
                        float r0 = body * (0.82f + 0.36f * Hash(i % round, seed)) + e, r1 = body * (0.82f + 0.36f * Hash((i + 1) % round, seed)) + e;
                        rib.AddTriangle(c, c + KMath.Dir(a0) * r0, c + KMath.Dir(a1) * r1, col, col, col);
                    }
                for (int i = 0; i < arms; i++)
                {
                    float h = Hash(i + 3, seed), g = Hash(i + 23, seed);
                    Vector2 d = KMath.Dir(KMath.Ang(dir) + (i + 1.1f * (h - 0.5f)) * 360f / arms), n = new(-d.y, d.x);
                    float along = Mathf.Max(0f, Vector2.Dot(d, dir)), far = r * (0.42f + 0.28f * g + 0.34f * along * along) * (1f + 0.14f * u), drop = r * (0.035f + 0.075f * h * h) * left;
                    float from = Mathf.Lerp(0f, far, neck * 0.92f), w = r * Mathf.Lerp(0.15f, 0.05f, neck) * left;
                    Vector2 foot = c + d * from, head = c + d * far;
                    rib.AddTriangle(foot + n * (w + e), foot - n * (w + e), head + n * (drop * 0.42f + e), col, col, col);
                    rib.AddTriangle(foot - n * (w + e), head - n * (drop * 0.42f + e), head + n * (drop * 0.42f + e), col, col, col);
                    for (int q = 0; q < 9; q++) rib.AddTriangle(head, head + KMath.Rot(d, q * 40f) * (drop + e), head + KMath.Rot(d, q * 40f + 40f) * (drop + e), col, col, col);
                }
            }
        }

        /// <summary>A tongue of ink jumping from <paramref name="foot"/> to <paramref name="tip"/>. It is cut loose from below as <paramref name="gone"/> goes from 0 to 1.</summary>
        static void KuroeTongue(Ribbon rib, Vector2 foot, Vector2 tip, float half, float bow, float gone)
        {
            if (rib == null || gone >= 0.97f || half < 0.004f) return;
            Vector2 d = tip - foot, n = new Vector2(-d.y, d.x).normalized;
            const int seg = 8;
            for (int pass = 0; pass < 3; pass++)
            {
                rib.Break();
                for (int i = 0; i <= seg; i++)
                {
                    float q = i / (float)seg, s = Mathf.Lerp(gone, 1f, q);
                    float w = half * Mathf.Pow(1f - s, 0.75f) * (gone > 0f ? Mathf.Sqrt(Mathf.Min(1f, q * 3f)) : 1f) * (1f - 0.35f * gone);
                    Vector2 p = foot + d * s + n * (bow * Mathf.Sin(s * Mathf.PI * 0.5f) * s);
                    float e = pass == 0 ? KuroeRim : 0f;
                    if (pass == 2) rib.Add(p + n * (w + KuroeRim * 0.4f), p + n * (w * 0.62f), KuroeGold, KuroeGold);
                    else rib.Add(p + n * (w + e), p - n * (w + e), pass == 0 ? KuroePaper : KuroeInk, pass == 0 ? KuroePaper : KuroeInk);
                }
                rib.Break();
            }
        }

        // What her seal says: a gold frame, and three lines of text of which the middle one is struck out. x and y in halves of the seal.
        static readonly Vector4[] KuroeSealText =
        {
            new(-0.52f, 0.46f, 0.36f, 0.075f), new(-0.52f, -0.12f, 0f, 0.075f), new(0.08f, 0.52f, 0f, 0.075f), new(-0.4f, 0.52f, -0.36f, 0.075f),
        };

        /// <summary>
        /// The censor's square seal, <paramref name="half"/> metres from its middle to its side, turned by <paramref name="rot"/> degrees and flattened to <paramref name="sy"/> (lying on the deck).
        /// It is made of seven bars. As <paramref name="struck"/> goes from 0 to 1 they are drawn out of it to the left and to the right by turns, and nothing is left.
        /// </summary>
        static void KuroeSeal(Ribbon rib, Vector2 c, float half, float rot, float sy, float struck, float seed, float rim = 0.016f)
        {
            if (rib == null || half < 0.01f || struck >= 1f) return;
            const int rows = 7;
            for (int pass = 0; pass < 2; pass++)
                for (int k = 0; k < rows; k++)
                {
                    if (!KuroeSealRow(k, struck, seed, out float lo, out float hi)) continue;
                    float y0 = -1f + 2f * k / rows, y1 = y0 + 2f / rows, e = pass == 0 ? rim / half : 0f, ey = pass == 0 ? Mathf.Min(rim, half * sy * 0.3f) / (half * sy) : 0.004f;
                    KuroeSealBar(rib, c, half, rot, sy, lo - e, hi + e, y0 - ey, y1 + ey, pass == 0 ? KuroePaper : KuroeInk);
                }
            float line = 0.055f;
            for (int k = 0; k < rows; k++)
            {
                if (!KuroeSealRow(k, struck, seed, out float lo, out float hi)) continue;
                float y0 = -1f + 2f * k / rows, y1 = y0 + 2f / rows;
                if (k == 0) KuroeSealClip(rib, c, half, rot, sy, lo, hi, -0.8f, 0.8f, -0.8f, -0.8f + line, KuroeGold);
                if (k == rows - 1) KuroeSealClip(rib, c, half, rot, sy, lo, hi, -0.8f, 0.8f, 0.8f - line, 0.8f, KuroeGold);
                float a = Mathf.Max(y0, -0.8f), b = Mathf.Min(y1, 0.8f);
                KuroeSealClip(rib, c, half, rot, sy, lo, hi, -0.8f, -0.8f + line, a, b, KuroeGold);
                KuroeSealClip(rib, c, half, rot, sy, lo, hi, 0.8f - line, 0.8f, a, b, KuroeGold);
            }
            for (int i = 0; i < KuroeSealText.Length; i++)
            {
                var t = KuroeSealText[i];
                int k = Mathf.Clamp(Mathf.FloorToInt((t.z + 1f) * 0.5f * rows), 0, rows - 1);
                if (KuroeSealRow(k, struck, seed, out float lo, out float hi))
                    KuroeSealClip(rib, c, half, rot, sy, lo, hi, t.x, t.y, t.z - t.w, t.z + t.w, i == 1 || i == 2 ? KuroeGold : KuroePaper);
            }
        }

        static bool KuroeSealRow(int k, float struck, float seed, out float lo, out float hi)
        {
            float gone = KMath.Smooth01(struck * 1.7f - 0.7f * Hash(k * 3 + 1, seed)), worn = 0.07f * Hash(k, seed);
            lo = -1f + worn; hi = 1f - 0.07f * Hash(k + 11, seed);
            if ((k & 1) == 0) hi = Mathf.Lerp(hi, lo, gone); else lo = Mathf.Lerp(lo, hi, gone);
            return hi - lo > 0.03f;
        }

        static void KuroeSealClip(Ribbon rib, Vector2 c, float half, float rot, float sy, float lo, float hi, float x0, float x1, float y0, float y1, Color col)
        {
            x0 = Mathf.Max(x0, lo); x1 = Mathf.Min(x1, hi);
            if (x1 - x0 > 0.01f) KuroeSealBar(rib, c, half, rot, sy, x0, x1, y0, y1, col);
        }

        static void KuroeSealBar(Ribbon rib, Vector2 c, float half, float rot, float sy, float x0, float x1, float y0, float y1, Color col)
        {
            Vector2 P(float x, float y) => c + KMath.Rot(new Vector2(x * half, y * half * sy), rot);
            KuroeQuad(rib, P(x0, y0), P(x0, y1), P(x1, y1), P(x1, y0), col);
        }

        /// <summary>The four corners of a frame <paramref name="hx"/> by <paramref name="hy"/> metres (halves), each arm <paramref name="arm"/> long: gold on a black edge. Her sign for "here, next".</summary>
        static void KuroeCorners(Ribbon rib, Vector2 c, float hx, float hy, float arm, float thick, float rot, Color col, float skew = 0f)
        {
            if (rib == null || thick < 0.002f || arm < 0.004f) return;
            float armY = Mathf.Min(arm, hy * 0.95f), armX = Mathf.Min(arm, hx * 0.95f);
            Vector2 P(float x, float y) => c + KMath.Rot(new Vector2(x + y * skew, y), rot);
            for (int pass = 0; pass < 2; pass++)
            {
                float e = pass == 0 ? 0.008f : 0f, t = thick;
                Color k = pass == 0 ? KuroeInk : col;
                for (int s = 0; s < 4; s++)
                {
                    float x = (s & 1) == 0 ? -1f : 1f, y = s < 2 ? -1f : 1f;
                    float ox = x * (hx + e), oy = y * (hy + e), ix = x * (hx - t - e), iy = y * (hy - t - e);
                    KuroeQuad(rib, P(ox, oy), P(ox, iy), P(x * (hx - armX - e), iy), P(x * (hx - armX - e), oy), k);
                    KuroeQuad(rib, P(ox, oy), P(ix, oy), P(ix, y * (hy - armY - e)), P(ox, y * (hy - armY - e)), k);
                }
            }
        }

        /// <summary>The split nib, <paramref name="len"/> long at <paramref name="tip"/>, its two halves <paramref name="open"/> metres apart: gold on black, the shape of the thrust.</summary>
        static void KuroeNib(Ribbon rib, Vector2 tip, Vector2 dir, float len, float half, float open)
        {
            if (rib == null || len < 0.01f || half < 0.003f) return;
            Vector2 d = dir.normalized, n = new(-d.y, d.x), back = tip - d * len, waist = tip - d * (len * 0.6f);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector2 o = n * (side * (open * 0.5f + 0.003f)), w = n * (side * half);
                rib.AddTriangle(tip + o + d * 0.014f, waist + o + w * 1.35f, waist + o - w * 0.2f, KuroeInk, KuroeInk, KuroeInk);
                rib.AddTriangle(waist + o + w * 1.35f, back + o + w * 0.2f - d * 0.014f, waist + o - w * 0.2f, KuroeInk, KuroeInk, KuroeInk);
                rib.AddTriangle(tip + o, waist + o + w, waist + o, KuroePaper, KuroeGold, KuroeGold);
                rib.AddTriangle(waist + o + w, back + o, waist + o, KuroeGold, KuroeGoldDeep, KuroeGold);
            }
        }

        const int KuroeJags = 12;
        static readonly Vector2[] KuroeJag = new Vector2[KuroeJags];

        /// <summary>
        /// One stroke of ink as crooked as lightning, from <paramref name="top"/> down to <paramref name="foot"/>: what Raikon taught her. It is on the paper from <paramref name="gone"/> to
        /// <paramref name="fallen"/> (0 at the top, 1 at the deck), black on ivory, with a gold thread down its middle.
        /// </summary>
        static void KuroeBolt(Ribbon ink, Ribbon hot, Vector2 top, Vector2 foot, float half, float gone, float fallen, float seed)
        {
            if (fallen - gone < 0.03f || half < 0.004f) return;
            Vector2 d = foot - top, n = new Vector2(-d.y, d.x).normalized;
            float jump = Mathf.Min(0.2f, d.magnitude * 0.07f);
            for (int i = 0; i < KuroeJags; i++)
            {
                float s = i / (KuroeJags - 1f), side = (i & 1) == 0 ? 1f : -1f;
                KuroeJag[i] = top + d * Mathf.Clamp01(s + (i > 0 && i < KuroeJags - 1 ? side * -0.008f + 0.03f * (Hash(i + 9, seed) - 0.5f) : 0f)) + n * (i == 0 || i == KuroeJags - 1 ? 0f : side * jump * (0.35f + 0.75f * Hash(i, seed)));
            }
            for (int pass = 0; pass < 4; pass++)
            {
                var rib = pass == 3 ? hot : ink;
                if (rib == null) continue;
                Color c = pass == 0 ? KuroePaper : pass == 1 ? KuroeInk : pass == 2 ? KuroeGold : KuroeGoldHot;
                rib.Break();
                for (int i = 0; i < KuroeJags; i++)
                {
                    float s = i / (KuroeJags - 1f);
                    float s0 = Mathf.Max(0f, (i - 1) / (KuroeJags - 1f)), s1 = Mathf.Min(1f, (i + 1) / (KuroeJags - 1f));
                    if (s1 <= gone || s0 >= fallen) continue;
                    Vector2 p = KuroeJag[i];
                    float at = s;
                    if (s < gone) { at = gone; p = Vector2.Lerp(p, KuroeJag[i + 1], (gone - s) * (KuroeJags - 1f)); }
                    else if (s > fallen) { at = fallen; p = Vector2.Lerp(p, KuroeJag[i - 1], (s - fallen) * (KuroeJags - 1f)); }
                    float edge = Mathf.Min((at - gone) / 0.16f, fallen >= 1f ? 1f : (fallen - at) / 0.1f + 0.15f);
                    float w = half * Mathf.Lerp(0.55f, 1f, s) * Mathf.Clamp01(edge) * (1f - 0.5f * gone);
                    w = pass == 0 ? w + 0.018f * Mathf.Clamp01(edge * 2f) : pass == 1 ? w : pass == 2 ? w * 0.2f : w * 0.1f;
                    // a broad nib held at one slant: thick one way, thin the other
                    Vector2 nib = (n + d.normalized * 0.22f) * w;
                    rib.Add(p + nib, p - nib, c, c);
                }
                rib.Break();
            }
        }

        /// <summary>The body of <c>kuroe.inkWave</c>: one stroke of the brush standing on its edge, bowed forward, a gold line on its front and paper showing through where it is dry.</summary>
        internal static Mesh KuroeWaveBody()
        {
            const float High = 0.42f, Deep = 0.17f;
            Vector2[] Bow(float high, float front, float back, float grow)
            {
                const int n = 13;
                // One point at either tip, shared by front and back: with two on the same spot the triangulator gives up and fills the hollow of the bow.
                var pts = new Vector2[n * 2 - 2];
                for (int i = 0; i < n; i++)
                {
                    float s = i / (n - 1f) * 2f - 1f, round = 1f - s * s;
                    pts[i] = new Vector2(front - 0.24f * s * s + grow * (0.4f + 0.6f * round), s * (high + grow));
                    if (i > 0 && i < n - 1) pts[n * 2 - 2 - i] = new Vector2(front - 0.24f * s * s - back * Mathf.Pow(round, 0.7f) - grow, s * (high + grow * 0.6f));
                }
                return pts;
            }
            Vector2[] Slit(float y, float x0, float x1, float h) => new[] { new Vector2(x0, y - h * 0.3f), new Vector2(x1, y), new Vector2(x0, y + h) };
            return MeshKit.PolyMultiShared(new[]
            {
                (Bow(High, 0.14f, Deep, 0.018f), KuroePaper),
                (Bow(High, 0.14f, Deep, 0f), KuroeInk),
                (Bow(High * 0.93f, 0.146f, 0.028f, 0f), KuroeGold),
                (Slit(0.1f, -0.06f, 0.05f, 0.016f), KuroePaper),
                (Slit(-0.03f, -0.05f, 0.07f, 0.02f), KuroePaper),
                (Slit(-0.17f, -0.05f, 0.03f, 0.014f), KuroePaper),
            }, Vector2.zero, "KuroeInkWave");
        }
    }
}
