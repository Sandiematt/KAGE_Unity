using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The storm Raikon calls down in his third form and the Final Overload (SAN-211; docs/raikon-ascendant-vfx.md, "The storm, drawn to match him"): the bolt out of a cloud and the
    /// splash where it lands, the mark on the deck before it, the cage, the meteor, the cut that waits and then opens, and the copy of him that fools the eye. The same flat values as his
    /// cuts (Vfx.RaikonCut.cs): white-hot core, crimson body, blood-black outline. Everything gets thinner and breaks up. Nothing fades to a grey ghost of itself, and nothing here is a
    /// star, a lens streak or a crackle round his body: those are the three warnings'.
    /// Nothing is allocated once an effect is made, and they share his bolts' two draw calls (<see cref="StrokeOrder"/>).
    /// </summary>
    public partial class Vfx
    {
        /// <summary>The order of a stroke's ink, its core one above. His own bolts (<see cref="Bolt(Vector2, Vector2, float, float, Color, int, float, int, bool, int, float, float)"/>) use it too, so all of them are two draw calls.</summary>
        public const int StrokeOrder = Order + 55;
        const float InkEdge = 0.016f;

        // ================================================================================================ lines
        /// <summary>
        /// Paints the crooked line <paramref name="p"/>[<paramref name="at"/> .. at + n) from share <paramref name="from"/> to <paramref name="to"/> of it, <paramref name="w0"/> to each side at
        /// its start and <paramref name="w1"/> at its end, times <paramref name="w"/> at each point.
        /// </summary>
        static void Crooked(Ribbon rib, Vector2[] p, int at, int n, float w0, float w1, float from, float to, float edge, Color c, float[] w = null)
        {
            if (to - from < 0.01f || n < 2) return;
            rib.Break();
            float a = from * (n - 1), b = to * (n - 1);
            for (int i = Mathf.FloorToInt(a); i <= Mathf.CeilToInt(b); i++)
            {
                float s = Mathf.Clamp(i, a, b);
                int k = Mathf.Min((int)s, n - 2);
                Vector2 q = Vector2.Lerp(p[at + k], p[at + k + 1], s - k);
                Vector2 way = i > 0 && i < n - 1 ? p[at + i + 1] - p[at + i - 1] : p[at + k + 1] - p[at + k];
                way = way.sqrMagnitude > 1e-10f ? way.normalized : Vector2.right;
                float half = Mathf.Lerp(w0, w1, s / (n - 1)) * (w == null ? 1f : Mathf.Lerp(w[at + k], w[at + k + 1], s - k));
                half += Mathf.Min(edge, half * 1.5f + 0.003f);
                Vector2 side = new(-way.y * half, way.x * half);
                rib.Add(q + side, q - side, c, c);
            }
        }

        /// <summary>Fills <paramref name="p"/>[at .. at + n) with a crooked way from a to b that swings from side to side by up to <paramref name="jump"/> metres. The ends stay.</summary>
        static void Zigzag(Vector2[] p, int at, int n, Vector2 a, Vector2 b, float jump)
        {
            Vector2 d = b - a, side = d.sqrMagnitude > 1e-8f ? new Vector2(-d.y, d.x).normalized : Vector2.right;
            float turn = Random.value < 0.5f ? -1f : 1f;
            for (int i = 0; i < n; i++)
            {
                bool end = i == 0 || i == n - 1;
                p[at + i] = a + d * ((i + (end ? 0f : Random.Range(-0.28f, 0.28f))) / (n - 1)) + side * (end ? 0f : turn * jump * Random.Range(0.25f, 1f));
                if (Random.value < 0.8f) turn = -turn;
            }
        }

        // ================================================================================================ the bolt
        /// <summary>
        /// How a stroke lives, in frames: struck, a dip, the return stroke on a new way, and then it goes out in 4 frames from the end it came from down to where it struck.
        /// <paramref name="from"/> is the share of it that is dark already. It is one piece on every frame.
        /// </summary>
        static void Beat(float frame, out int way, out float share, out float core, out float from)
        {
            (way, share, core) = frame switch { < 3f => (0, 1.3f, 0.62f), < 5f => (0, 0.5f, 0.4f), < 8f => (1, 0.95f, 0.5f), _ => (1, 0.45f, 0f) };
            from = Mathf.Clamp01((frame - 7f) / 5f);
        }

        const int StrokeFrames = 12;

        /// <summary>
        /// One stroke of lightning from <paramref name="a"/> to <paramref name="b"/>, the struck end: a few long crooked legs of uneven weight and <paramref name="forks"/> forks running to a
        /// point, whole on its first frame, on a new way for the return stroke, out from the top down and gone after 12 frames. <paramref name="half"/> is its half-width at the struck end.
        /// </summary>
        public void Stroke(Vector2 a, Vector2 b, float half, int forks, int order = StrokeOrder, Color? body = null, Color? ink = null, bool core = true)
        {
            const int Ways = 2, Limb = 4;
            float len = (b - a).magnitude;
            int n = Mathf.Clamp(Mathf.RoundToInt(len / 0.32f) + 1, 4, 26), one = n + forks * Limb;
            var p = new Vector2[Ways * one];
            var w = new float[p.Length];
            var roots = new float[Ways * forks];
            for (int k = 0; k < Ways; k++)
            {
                int at = k * one;
                Zigzag(p, at, n, a, b, Mathf.Min(0.24f, len * 0.085f));
                for (int i = 0; i < n; i++) w[at + i] = i == n - 1 ? 1.2f : Random.Range(0.6f, 1.35f);
                for (int f = 0; f < forks; f++)
                {
                    int limb = at + n + f * Limb, root = Random.Range(1, Mathf.Max(2, n - 1));
                    Vector2 way = KMath.Dir(KMath.Ang(b - a) + (Random.value < 0.5f ? -1f : 1f) * Random.Range(24f, 48f)) * (Mathf.Min(len, 4.5f) * Random.Range(0.13f, 0.26f));
                    roots[k * forks + f] = root / (n - 1f);
                    Zigzag(p, limb, Limb, p[at + root], p[at + root] + way, 0.07f);
                    for (int i = 0; i < Limb; i++) w[limb + i] = 1f;
                }
            }
            Color red = body ?? Crimson, dark = ink ?? BloodBlack;
            void Draw(Ribbon rib, float u, float edge, bool hot, Color c)
            {
                Beat(u * StrokeFrames, out int way, out float share, out float white, out float from);
                if (hot) share *= white;
                if (share <= 0f) return;
                float h = half * share;
                Crooked(rib, p, way * one, n, h * 0.6f, h, from, 1f, edge, c, w);
                for (int f = 0; f < forks; f++) if (roots[way * forks + f] >= from) Crooked(rib, p, way * one + n + f * Limb, Limb, h * 0.5f, 0f, 0f, 1f - from, edge * 0.8f, c, w);
            }
            Dyn("Stroke", MeshKit.Alpha, order, StrokeFrames / 60f, false, (rib, u) => { Draw(rib, u, InkEdge, false, dark); Draw(rib, u, 0f, false, red); });
            if (core) Dyn("StrokeCore", AddHDR(2.8f), order + 1, StrokeFrames / 60f, false, (rib, u) => Draw(rib, u, 0f, true, HotWhite));
        }

        // ================================================================================================ the splash
        /// <summary>
        /// Where a bolt from above lands: it splits and runs along the deck in crooked tongues of unlike length, and a low ragged crown of thick teeth jumps up round its foot, leaning on the
        /// way it came (<paramref name="lean"/>). White for 3 frames, crimson for 5, then only the tongues are left, eaten from the foot out. Chips of the deck fly.
        /// </summary>
        public void StrikeSplash(Vector2 g, float size, int power, float lean = 0f, int order = StrokeOrder)
        {
            const int Leg = 6, Frames = 16;
            int teeth = 6 + power, tongues = 4 + power;
            var angle = new float[teeth];
            var reach = new float[teeth];
            var half = new float[teeth];
            for (int i = 0; i < teeth; i++)
            {
                float side = i % 2 == 0 ? 1f : -1f, flat = Random.Range(0f, 1f);
                angle[i] = 90f - side * Mathf.Lerp(24f, 80f, flat) - lean * 10f;
                reach[i] = size * Mathf.Lerp(0.38f, 0.66f, flat) * Random.Range(0.6f, 1.2f);
                half[i] = size * Random.Range(0.05f, 0.095f);
            }
            var p = new Vector2[tongues * Leg];
            var far = new float[tongues];
            for (int i = 0; i < tongues; i++)
            {
                float side = i % 2 == 0 ? 1f : -1f;
                far[i] = size * Random.Range(0.45f, 1.3f) * (lean * side > 0f ? 1.2f : 1f);
                Zigzag(p, i * Leg, Leg, g + new Vector2(side * 0.03f, 0.03f), g + new Vector2(side * far[i], Random.Range(-0.09f, 0.1f) * size), 0.055f * size);
            }
            void Draw(Ribbon rib, float f, float edge, bool hot, Color c)
            {
                float up = f / 9f;
                if (up < 1f && (!hot || f < 4f))
                {
                    float head = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(0.4f + f / 5f)), root = Mathf.Pow(Mathf.Clamp01((f - 1.5f) / 7.5f), 1.5f) * 0.95f, thin = (1f - up * up) * (hot ? f < 3f ? 0.72f : 0.3f : 1f);
                    for (int i = 0; i < teeth; i++)
                    {
                        Vector2 d = KMath.Dir(angle[i]);
                        d.y *= 0.72f;
                        Kite(rib, g, d, reach[i] * root, reach[i] * Mathf.Max(root, head) * (hot ? 0.8f : 1f), half[i] * thin, c, edge, 0.16f);
                    }
                }
                float run = KMath.Apply(Ease.OutExpo, Mathf.Clamp01((f + 1f) / 5f)), eaten = Mathf.Pow(Mathf.Clamp01((f - 5f) / (Frames - 5f)), 1.3f);
                float w = size * 0.042f * (1f - eaten) * (hot ? f < 3f ? 0.6f : 0.35f * (1f - f / Frames) : 1f);
                if (w > 0.001f)
                    for (int i = 0; i < tongues; i++) Crooked(rib, p, i * Leg, Leg, w, 0f, eaten, run, edge * 0.8f, c);
            }
            Dyn("StrikeSplash", MeshKit.Alpha, order, Frames / 60f, false, (rib, u) => { Draw(rib, u * Frames, InkEdge, false, BloodBlack); Draw(rib, u * Frames, 0f, false, Crimson); });
            Dyn("StrikeSplashCore", AddHDR(2.8f), order + 1, Frames / 60f, false, (rib, u) => Draw(rib, u * Frames, 0f, true, HotWhite));
            for (int i = 0; i < 4 + 2 * power; i++)
                Chip(g + new Vector2(Random.Range(-0.2f, 0.2f), 0.04f), new Vector2(Random.Range(-2.6f, 2.6f) + lean, Random.Range(2f, 4.8f)) * Mathf.Sqrt(size),
                    Color.Lerp(Ash, BloodBlack, Random.Range(0.1f, 0.6f)), Random.Range(0.035f, 0.085f) * size, Random.Range(0.4f, 0.65f));
        }

        /// <summary>
        /// Crooked thorns of lightning thrown out of <paramref name="c"/>, <paramref name="n"/> of them between the two angles, of unlike length. Each jumps out to its point in 3 frames and is
        /// eaten from its root, one after the other.
        /// </summary>
        public void Thorns(Vector2 c, float reach, int n, float from, float to, float half = 0.035f, float spread = 0f)
        {
            const int Leg = 5, Frames = 14;
            var p = new Vector2[n * Leg];
            var late = new float[n];
            for (int i = 0; i < n; i++)
            {
                Vector2 d = KMath.Dir(Mathf.Lerp(from, to, (i + Random.Range(0.15f, 0.85f)) / n)), root = c + new Vector2(Random.Range(-spread, spread), 0f);
                Zigzag(p, i * Leg, Leg, root, root + d * (reach * Random.Range(0.5f, 1.1f)), reach * 0.1f);
                late[i] = Random.Range(0f, 3f);
            }
            void Draw(Ribbon rib, float frame, float edge, float share, Color col)
            {
                for (int i = 0; i < n; i++)
                {
                    float f = frame - late[i];
                    if (f < 0f) continue;
                    float eaten = Mathf.Pow(Mathf.Clamp01((f - 3f) / 8f), 1.4f);
                    if (eaten < 1f) Crooked(rib, p, i * Leg, Leg, half * share * (1f - 0.5f * eaten), 0f, eaten, KMath.Apply(Ease.OutExpo, Mathf.Clamp01((f + 1f) / 4f)), edge, col);
                }
            }
            Dyn("Thorns", MeshKit.Alpha, StrokeOrder, Frames / 60f, false, (rib, u) => { Draw(rib, u * Frames, InkEdge, 1f, BloodBlack); Draw(rib, u * Frames, 0f, 1f, Crimson); });
            Dyn("ThornsCore", AddHDR(2.8f), StrokeOrder + 1, Frames / 60f, false, (rib, u) => Draw(rib, u * Frames, 0f, 0.45f * (1f - u), HotWhite));
        }

        /// <summary>
        /// Lightning breaking out both ways along the deck from <paramref name="g"/>, as a comb of teeth that leans the way it runs, the front one tallest, over a crooked line. It goes
        /// <paramref name="reach"/> metres, fast at first, and is eaten from behind.
        /// </summary>
        public void DeckSurge(Vector2 g, float reach, float height, float life)
        {
            const int Leg = 12, Teeth = 7;
            var p = new Vector2[2 * Leg];
            for (int s = 0; s < 2; s++) Zigzag(p, s * Leg, Leg, g + Vector2.up * 0.03f, g + new Vector2((s == 0 ? 1f : -1f) * reach, 0.02f), 0.05f);
            float seed = Random.Range(0f, 100f);
            void Draw(Ribbon rib, float u, float edge, float share, Color c)
            {
                float head = KMath.Apply(Ease.OutCubic, Mathf.Clamp01(0.08f + u * 1.1f)), tail = Mathf.Clamp01(KMath.Apply(Ease.InQuad, u) * 1.04f - 0.04f);
                for (int s = 0; s < 2; s++)
                {
                    float side = s == 0 ? 1f : -1f;
                    Crooked(rib, p, s * Leg, Leg, 0.012f * share, 0.04f * share, tail, head, edge, c);
                    for (int i = 0; i < Teeth; i++)
                    {
                        float behind = head - i * 0.085f;
                        if (behind <= tail || behind <= 0.02f) continue;
                        float tall = height * (1f - 0.11f * i) * (0.65f + 0.7f * Hash(i + s * 9 + Mathf.FloorToInt(u * life / RestrikeSeconds) * 23, seed)) * (1f - u * u);
                        Kite(rib, g + new Vector2(side * reach * behind, 0f), KMath.Dir(90f - side * (48f - 4f * i)), 0f, tall, 0.055f * share * (1f - 0.07f * i) * (1f - 0.7f * u), c, edge, 0.24f);
                    }
                }
            }
            Dyn("DeckSurge", MeshKit.Alpha, StrokeOrder, life, false, (rib, u) => { Draw(rib, u, InkEdge, 1f, BloodBlack); Draw(rib, u, 0f, 1f, Crimson); });
            Dyn("DeckSurgeCore", AddHDR(2.8f), StrokeOrder + 1, life * 0.6f, false, (rib, u) => Draw(rib, u * 0.6f, 0f, 0.45f * (1f - u), HotWhite));
        }

        // ================================================================================================ the mark before a bolt
        /// <summary>Where a mark on the deck is now, half its width, and how much of its warning has run (0..1). False once it is over.</summary>
        public delegate bool Marking(out Vector2 at, out float half, out float u);

        /// <summary>
        /// The mark where a bolt will fall: a scorched plate on the deck with a burning ragged rim, as wide as the blow, there in full from its first frame. Crimson fills it from the middle: when
        /// it is full, the bolt falls. Low thorns stand up from the rim and grow with it, because the deck is seen nearly from the side. In the last frames the fill flashes white. It has its
        /// own black edge, so it reads on the dark deck and on a bright stage. Where a parry stops what comes, an echo's fills with lavender-white inside a magenta rim.
        /// </summary>
        public void BoltMark(Marking on, Stops stops = Stops.Nothing)
        {
            bool hearted = Hollow && stops == Stops.Parry;
            Color red = hearted ? EchoPalette.Unblockable : Crimson, fill = hearted ? EchoPalette.Rim : Crimson;
            const int N = 16, Points = 6;
            float seed = Random.Range(0f, 100f);
            DynFx fx = null;
            fx = Dyn("BoltMark", MeshKit.Alpha, Order - 10, 6f, false, (rib, life) =>
            {
                if (!on(out var at, out float half, out float u)) { if (fx != null) fx.t = fx.life; return; }
                int strike = Mathf.FloorToInt(life * 6f / 0.067f);
                Vector2 g = at + Vector2.up * 0.025f;
                float deep = 0.055f + 0.045f * half;
                void Plate(float rx, float ry, Color c)
                {
                    if (rx < 0.02f) return;
                    rib.Break();
                    for (int i = 0; i <= N; i++)
                    {
                        float s = i / (N * 0.5f) - 1f, y = ry * Mathf.Sqrt(Mathf.Max(0f, 1f - s * s)) * (0.8f + 0.4f * Hash(i, seed));
                        rib.Add(g + new Vector2(s * rx, y), g + new Vector2(s * rx, -y), c, c);
                    }
                }
                Color rim = Color.Lerp(red, HotWhite, u > 0.8f && strike % 2 == 0 ? 0.55f : 0f);
                for (int layer = 0; layer < 2; layer++)
                    for (int i = 0; i < Points; i++)
                    {
                        float side = i % 2 == 0 ? 1f : -1f, place = 1f - (i / 2) * 0.3f;
                        float tall = Mathf.Lerp(0.15f, 0.42f, u) * (1f - 0.22f * (i / 2)) * (0.55f + 0.75f * Hash(i + strike * 11, seed));
                        Kite(rib, g + new Vector2(side * half * place, 0f), KMath.Dir(90f - side * (12f + 26f * Hash(i + strike * 7, seed))), 0f, tall, 0.026f, layer == 0 ? BloodBlack : rim, layer == 0 ? 0.014f : 0f, 0.2f);
                    }
                Plate(half + 0.05f, deep + 0.026f, BloodBlack);
                Plate(half + 0.02f, deep, rim);
                Plate(half * 0.9f, deep * 0.7f, new Color(0.2f, 0.01f, 0.03f, 1f));
                Plate(half * 0.9f * u, deep * 0.7f * Mathf.Min(1f, 0.4f + u), u > 0.86f ? Color.white : fill);
            });
        }

        // ================================================================================================ the cut that waits
        /// <summary>
        /// A cut left hanging from <paramref name="a"/> to <paramref name="b"/> until it opens: one hair-fine white line in a crimson body with a black edge. Thorns creep out of it and it
        /// swells towards the end.
        /// </summary>
        public void HeldCut(Vector2 a, Vector2 b, float seconds)
        {
            if (seconds <= 0f) return;
            const int Barbs = 7;
            Vector2 d = b - a;
            float len = d.magnitude, seed = Random.Range(0f, 100f);
            d /= Mathf.Max(0.01f, len);
            Vector2 n = new(-d.y, d.x);
            Dyn("HeldCut", MeshKit.Alpha, Order + 42, seconds, false, (rib, u) =>
            {
                int strike = Mathf.FloorToInt(u * seconds / 0.067f);
                float open = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(0.4f + u * seconds * 15f)), half = Mathf.Lerp(0.02f, 0.034f, u * u);
                Vector2 at = a + n * (u > 0.75f ? 0.02f * (strike % 2 * 2 - 1) : 0f);
                for (int layer = 0; layer < 3; layer++)
                {
                    Color c = layer == 0 ? BloodBlack : layer == 1 ? Crimson : Color.white;
                    float edge = layer == 0 ? InkEdge : 0f;
                    Kite(rib, at, d, 0f, len * open, half * (layer == 2 ? 0.38f : 1f), c, edge, 0.55f);
                    if (layer == 2) break;
                    for (int i = 0; i < Barbs; i++)
                    {
                        float k = (i + 0.5f + 0.6f * (Hash(i + strike * 5, seed) - 0.5f)) / Barbs, side = i % 2 == 0 ? 1f : -1f;
                        if (k < open) Kite(rib, at + d * (len * k), KMath.Dir(KMath.Ang(n * side) - side * 38f), 0f, (0.05f + 0.15f * u) * Hash(i + strike * 3, seed + 4f), 0.014f, c, edge * 0.8f, 0.2f);
                    }
                }
            });
        }

        /// <summary>
        /// The held cut opens: for 2 frames it is one broad white wound, then its two lips part, and long splinters are thrown out to both sides along its whole length. It has the cut's own
        /// slant, so it can't be taken for a glint.
        /// </summary>
        public void OpenCut(Vector2 a, Vector2 b, float size = 1f)
        {
            const int Frames = 12;
            const int n = 8;
            Vector2 d = b - a;
            float len = d.magnitude;
            d /= Mathf.Max(0.01f, len);
            Vector2 side = new(-d.y, d.x);
            var at = new float[n];
            var way = new Vector2[n];
            var reach = new float[n];
            for (int i = 0; i < n; i++)
            {
                at[i] = Mathf.Clamp01((i + Random.Range(0.1f, 0.9f)) / n) * len;
                way[i] = (side * (i % 2 == 0 ? 1f : -1f) + d * Random.Range(0.7f, 2.2f)).normalized;
                reach[i] = (i % 3 == 0 ? Random.Range(0.45f, 0.75f) : Random.Range(0.12f, 0.3f)) * size;
            }
            void Draw(Ribbon rib, float f, float edge, float share, Color c)
            {
                float part = KMath.Apply(Ease.OutQuad, Mathf.Clamp01((f - 1.5f) / 8f)), thin = 1f - Mathf.Pow(f / Frames, 1.4f);
                for (int i = 0; i < n; i++)
                {
                    float root = Mathf.Pow(Mathf.Clamp01((f - 2f) / 9f), 1.5f), head = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(0.3f + f / 4f));
                    Kite(rib, a + d * at[i], way[i], reach[i] * root, reach[i] * Mathf.Max(root, head), (reach[i] > 0.4f * size ? 0.045f : 0.028f) * size * thin * share, c, edge, 0.22f);
                }
                for (int lip = -1; lip <= 1; lip += 2)
                    Kite(rib, a + side * (lip * 0.1f * size * part), d, len * 0.5f * part * (lip > 0 ? 0.6f : 0.2f), len * (1f - 0.45f * part * (lip > 0 ? 0.2f : 0.7f)), (f < 3f ? 0.085f : 0.05f) * size * thin * share, c, edge, lip > 0 ? 0.35f : 0.62f);
            }
            Dyn("OpenCut", MeshKit.Alpha, StrokeOrder, Frames / 60f, false, (rib, u) => { Draw(rib, u * Frames, InkEdge, 1f, BloodBlack); Draw(rib, u * Frames, 0f, 1f, Crimson); });
            Dyn("OpenCutCore", AddHDR(2.8f), StrokeOrder + 1, Frames / 60f, false, (rib, u) => Draw(rib, u * Frames, 0f, u < 0.25f ? 0.75f : 0.35f * (1f - u), HotWhite));
            for (int i = 0; i < 6; i++) Emit(_sparks, a + d * (len * Random.value), side * ((i % 2 == 0 ? 1f : -1f) * Random.Range(2f, 5f)) + d * 1.5f, 0.028f, Random.Range(0.2f, 0.36f), i % 3 == 0 ? Color.white : Crimson);
        }

        // ================================================================================================ Tempest Cage
        CageLife _cage;

        sealed class CageLife
        {
            public Vector2[] feet;
            public float broken = -1f, seed;
            public bool snap;
        }

        /// <summary>
        /// Tempest Cage: a spear of lightning stands at each of <paramref name="feet"/> (near right, far right, far left, near left), a blade's head in the deck and a long shaft. The two spears
        /// of a side are laced together with crooked rungs, so each side is a gate, and rails join them along the deck. The far spears, a row of thin bars and their rails stand
        /// behind the fighters and the near ones in front, so they are plainly inside it. The spears fall whole out of the clouds in 3 frames. After <paramref name="seconds"/>, or at
        /// <see cref="BreakCage"/>, or as soon as <paramref name="stands"/> is false (he fell, his phase changed), every bar breaks into pieces that tumble away.
        /// </summary>
        public void Cage(Vector2[] feet, float seconds, System.Func<bool> stands)
        {
            const float Breaking = 0.28f;
            const int Rung = 5, Rail = 13, Back = 4;
            var cage = _cage = new CageLife { feet = feet, seed = Random.Range(0f, 100f) };
            float life = seconds + Breaking, seed = cage.seed;
            Vector2 centre = (feet[0] + feet[3]) * 0.5f;
            var way = new Vector2[Rail];
            Color dim = Color.Lerp(Crimson, BloodBlack, 0.3f);

            // One upright: whole, or the pieces it broke into.
            void Bar(Ribbon rib, Vector2 foot, float height, float half, float t, float gone, int id, float edge, float share, Color c, bool head)
            {
                if (gone < 0f)
                {
                    float fall = Mathf.Clamp01(t * 60f / 3f), lift = (1f - fall) * 1.4f, beat = 0.8f + 0.4f * Hash(id + Mathf.FloorToInt(t / RestrikeSeconds) * 7, seed);
                    Vector2 low = foot + Vector2.up * lift;
                    float tall = height + (1f - Mathf.Clamp01(t * 60f / 6f)) * 2f;
                    Kite(rib, low, Vector2.up, head ? 0.3f : 0f, tall, half * beat * share, c, edge, 0.12f);
                    if (head) Kite(rib, low, Vector2.up, -0.03f, 0.62f, half * 2.5f * share, c, edge, 0.4f);
                    return;
                }
                const int Pieces = 5;
                for (int k = 0; k < Pieces; k++)
                {
                    float r0 = Hash(id * 11 + k, seed), r1 = Hash(id * 17 + k, seed + 3f), size = height / Pieces;
                    Vector2 at = foot + new Vector2((r0 - 0.5f) * 5f * gone, (k + 0.5f) * size + (1.5f + 2.5f * r1) * gone - 7f * gone * gone);
                    if (at.y < foot.y - 0.05f) continue;
                    float left = 1f - gone / Breaking;
                    Kite(rib, at, KMath.Dir(90f + (r1 - 0.5f) * 900f * gone), -size * 0.45f * left, size * 0.45f * left, half * 1.3f * left * share, c, edge * left, 0.5f);
                }
            }

            // A crooked rail between two points on a new way every 4 frames.
            void Line(Ribbon rib, Vector2 a, Vector2 b, int n, float jump, float half, float t, int id, float edge, Color c)
            {
                int strike = Mathf.FloorToInt(t / 0.067f);
                Vector2 d = b - a, side = new Vector2(-d.y, d.x).normalized;
                for (int i = 0; i < n; i++)
                    way[i] = a + d * (i / (n - 1f)) + side * (i == 0 || i == n - 1 ? 0f : (i % 2 == 0 ? 1f : -1f) * jump * (0.2f + Hash(i + id * 31 + strike * 13, seed)));
                Crooked(rib, way, 0, n, half, half, 0f, 1f, edge, c);
            }

            void Side(Ribbon rib, float u, bool front, float edge, float share, Color c)
            {
                float t = u * life, gone = cage.broken < 0f ? t - seconds : t - cage.broken;
                if (!cage.snap && !stands()) cage.snap = true;
                if (cage.broken < 0f && (gone >= 0f || cage.snap)) (cage.broken, gone) = (cage.snap ? t : t - gone, cage.snap ? 0f : gone);
                if (gone >= Breaking) return;
                for (int i = 0; i < feet.Length; i++)
                    if (feet[i].y < centre.y + 0.03f == front) Bar(rib, feet[i], front ? 3.1f : 2.6f, front ? 0.062f : 0.044f, t, gone, i, edge, share, c, true);
                if (front)
                {
                    if (gone >= 0f || t < 5 / 60f) return;
                    for (int s = 0; s < 2; s++)
                        for (int k = 0; k < 3; k++)
                        {
                            Vector2 near = feet[s == 0 ? 0 : 3], far = feet[s == 0 ? 1 : 2];
                            Line(rib, near + Vector2.up * (0.55f + 0.72f * k), far + Vector2.up * (0.42f + 0.66f * k), Rung, 0.06f, 0.017f * share, t, s * 4 + k, edge * 0.8f, c);
                        }
                    Line(rib, feet[3] + Vector2.up * 0.03f, feet[0] + Vector2.up * 0.03f, Rail, 0.045f, 0.018f * share, t, 11, edge * 0.8f, c);
                    return;
                }
                for (int i = 1; i <= Back; i++)
                    Bar(rib, Vector2.Lerp(feet[2], feet[1], i / (Back + 1f)) + Vector2.up * 0.04f, 2.2f, 0.018f, t, gone, 20 + i, edge * 0.7f, share, c, false);
                if (gone >= 0f || t < 5 / 60f) return;
                Line(rib, feet[2], feet[1], Rail, 0.04f, 0.013f * share, t, 12, edge * 0.8f, c);
                Line(rib, feet[2] + Vector2.up * 2.0f, feet[1] + Vector2.up * 2.0f, Rail, 0.06f, 0.016f * share, t, 13, edge * 0.8f, c);
            }

            // Both halves share the strokes' orders: in front of the fighters, and behind them.
            Dyn("CageFront", MeshKit.Alpha, StrokeOrder, life, false, (rib, u) => { Side(rib, u, true, InkEdge, 1f, BloodBlack); Side(rib, u, true, 0f, 1f, Crimson); });
            Dyn("CageFrontCore", AddHDR(2.8f), StrokeOrder + 1, life, false, (rib, u) => Side(rib, u, true, 0f, u * life < 4 / 60f ? 0.7f : 0.36f, HotWhite));
            Dyn("CageBack", MeshKit.Alpha, BehindFighters, life, false, (rib, u) => { Side(rib, u, false, InkEdge, 1f, BloodBlack); Side(rib, u, false, 0f, 1f, dim); });
        }

        /// <summary>The cage breaks: every bar falls to pieces, sparks out of each. Nothing when it is broken already.</summary>
        public void BreakCage()
        {
            if (_cage == null) return;
            _cage.snap = true;
            foreach (var foot in _cage.feet)
                for (int i = 0; i < 5; i++)
                    Emit(_sparks, foot + Vector2.up * Random.Range(0.3f, 2.2f), new Vector2(Random.Range(-4f, 4f), Random.Range(0.5f, 3.5f)), Random.Range(0.024f, 0.038f), Random.Range(0.25f, 0.45f), i % 3 == 0 ? Color.white : Crimson);
            _cage = null;
        }

        // ================================================================================================ Zenith Guillotine
        /// <summary>
        /// He is gone upwards: one straight cut of light runs from the deck up into the storm, two outlines of him in it, dust off the deck where he sprang.
        /// </summary>
        public void ZenithRise(FighterRig rig, Vector2 feet, float top)
        {
            if (rig != null) for (int i = 0; i < 2; i++) FlatGhost(rig, 0.1f + 0.05f * i, new Vector2(0f, 0.75f + 1.15f * i), 0.62f - 0.18f * i);
            AirCut(feet + Vector2.up * 0.1f, new Vector2(feet.x, Mathf.Max(feet.y + 3f, top + 0.3f)), 0f, 0.075f, 8 / 60f, 0.55f, BehindFighters);
            CelDust(feet, 1f, 1.1f, 4);
            CelDust(feet, -1f, 1.1f, 4);
        }

        /// <summary>
        /// The fall: white heat along the falling sword from its point (<paramref name="point"/>) up past the guard (<paramref name="guard"/>), little wider than the blade, and two needles of torn air
        /// straight up over him. All of it behind him, so his outline and the drawn sword stand in front. It rides him and is gone on the frame he lands, or his move ends: nothing hangs in the air.
        /// </summary>
        public void Meteor(Rider point, Rider guard)
        {
            const float Longest = 20 / 60f;
            DynFx fx = null, hot = null;
            Vector2 tip = default, hilt = default;
            void Draw(Ribbon rib, float u, float edge, float share, Color c)
            {
                Vector2 up = hilt - tip;
                float blade = up.magnitude, grown = Mathf.Clamp01(0.45f + u * Longest * 60f / 4f);
                if (blade < 0.2f) return;
                up /= blade;
                Kite(rib, tip, up, -0.06f, blade + 0.75f * grown, 0.072f * share, c, edge, 0.3f);
                if (share < 1f) return;
                for (int s = -1; s <= 1; s += 2) Kite(rib, hilt + new Vector2(s * 0.34f - 0.05f, 0.5f), Vector2.up, 0f, (s > 0 ? 1.5f : 1f) * grown, 0.02f, c, edge * 0.7f, 0.12f);
            }
            fx = Dyn("Meteor", MeshKit.Alpha, BehindFighters, Longest, false, (rib, u) =>
            {
                if (!point(out tip) || !guard(out hilt)) { if (fx != null) fx.t = fx.life; if (hot != null) hot.t = hot.life; return; }
                Draw(rib, u, InkEdge, 1f, BloodBlack);
                Draw(rib, u, 0f, 1f, Crimson);
            });
            hot = Dyn("MeteorCore", AddHDR(2.8f), BehindFighters + 1, Longest, false, (rib, u) => { if (hot == null || hot.t < hot.life) Draw(rib, u, 0f, 0.55f, HotWhite); });
        }

        // ================================================================================================ the phase shift and the Overload
        /// <summary>
        /// Ascension: the storm jumps out of his chest (<paramref name="c"/>) to all sides at once: short thick tongues with one bend, so broad at the root that they are one ragged mass
        /// behind him, and his outline stands out of it. They are longest on their first 2 frames, then break open from the middle, leap off and are gone after 7.
        /// </summary>
        public void StormBurst(Vector2 c, float radius)
        {
            const int Tongues = 12, Leg = 3, Frames = 7;
            var p = new Vector2[Tongues * Leg];
            var broad = new float[Tongues];
            float turn = Random.Range(0f, 360f);
            for (int k = 0; k < Tongues; k++)
            {
                Vector2 d = KMath.Dir(turn + (k + Random.Range(-0.32f, 0.32f)) * 360f / Tongues);
                float far = radius * (k % 3 == 0 ? Random.Range(0.9f, 1.1f) : k % 3 == 1 ? Random.Range(0.45f, 0.6f) : Random.Range(0.62f, 0.8f));
                Vector2 end = c + new Vector2(d.x, d.y * 0.88f) * far, bow = new Vector2(-d.y, d.x) * (far * Random.Range(0.06f, 0.13f));
                (p[k * Leg], p[k * Leg + 1], p[k * Leg + 2]) = (c, Vector2.Lerp(c, end, Random.Range(0.5f, 0.64f)) + bow, end);          // all bent the same way round: it turns
                broad[k] = Random.Range(0.27f, 0.36f);
            }
            void Draw(Ribbon rib, float f, float edge, float share, float to, Color col)
            {
                float torn = Mathf.Pow(Mathf.Clamp01((f - 1.5f) / (Frames - 1.5f)), 1.1f) * 0.96f;
                for (int k = 0; k < Tongues; k++)
                {
                    float w = broad[k] * share * (1f - 0.55f * torn);
                    Crooked(rib, p, k * Leg, Leg, w, -w * (1f - to) / to, torn, to, edge, col);          // it runs to a point where it ends
                }
            }
            Dyn("StormBurst", MeshKit.Alpha, BehindFighters, Frames / 60f, false, (rib, u) => { Draw(rib, u * Frames, InkEdge * 1.2f, 1f, 1f, BloodBlack); Draw(rib, u * Frames, 0f, 1f, 1f, Crimson); });
            // the white stays in the heart of it, close round him: white out to the points would be a star
            Dyn("StormBurstCore", AddHDR(2.8f), BehindFighters + 1, 2.5f / 60f, false, (rib, u) => Draw(rib, u * 2.5f, 0f, 0.62f, 0.45f, HotWhite));
            for (int i = 0; i < 12; i++)
            {
                Vector2 d = KMath.Dir(i * 30f + Random.Range(-10f, 10f));
                Emit(_sparks, c + d * 0.45f, d * Random.Range(4f, 8f), Random.Range(0.028f, 0.042f), Random.Range(0.3f, 0.55f), i % 3 == 0 ? Color.white : Crimson);
            }
        }

        /// <summary>
        /// The Overload's pull: hard needles of lightning bend in towards him, most of them from his foe's side, faster and faster, and stop short of his outline. Stone and dust slide along
        /// the deck with them. Nothing brightens before the release, and what is still on its way when <paramref name="pulling"/> is false goes out with it.
        /// </summary>
        public void StormPull(Vector2 c, float deck, float face, System.Func<bool> pulling)
        {
            const int N = 6;
            const float Life = 20 / 60f;
            var from = new Vector2[N];
            var bend = new Vector2[N];
            var to = new Vector2[N];
            var late = new float[N];
            for (int i = 0; i < N; i++)
            {
                float side = i % 3 == 2 ? -face : face;
                float a = Random.Range(-14f, 62f);
                Vector2 d = KMath.Dir(a);
                d.x *= side;
                to[i] = c + new Vector2(d.x * 0.85f, d.y * 0.95f);
                from[i] = c + d * Random.Range(2.4f, 3.7f);
                from[i].y = Mathf.Max(deck + 0.05f, from[i].y);
                bend[i] = Vector2.Lerp(from[i], to[i], 0.55f) + Vector2.up * Random.Range(-0.5f, 0.35f);
                late[i] = Random.Range(0f, 0.3f);
            }
            DynFx fx = null;
            fx = Dyn("StormPull", MeshKit.Alpha, Order + 18, Life, false, (rib, u) =>
            {
                if (!pulling()) { if (fx != null) fx.t = fx.life; return; }
                for (int layer = 0; layer < 3; layer++)
                    for (int i = 0; i < N; i++)
                    {
                        float t = Mathf.Clamp01((u - late[i]) / (1f - late[i]));
                        if (t <= 0f) continue;
                        float head = Mathf.Pow(t, 1.7f), tail = Mathf.Max(0f, head - 0.4f * Mathf.Sin(Mathf.Min(1f, t * 1.2f) * Mathf.PI * 0.8f));
                        Vector2 h = Quad(from[i], bend[i], to[i], head), b = Quad(from[i], bend[i], to[i], tail), d = b - h;
                        float len = d.magnitude;
                        if (len < 0.03f) continue;
                        Kite(rib, h, d / len, 0f, len, (layer == 2 ? 0.011f : 0.032f) * (1f - 0.4f * t), layer == 0 ? BloodBlack : layer == 1 ? Crimson : Color.white, layer == 0 ? 0.012f : 0f, 0.14f);
                    }
            });
            float x = c.x + face * Random.Range(1.6f, 2.8f);
            CelDust(new Vector2(x, deck), -face, 0.9f, 2);
            for (int i = 0; i < 2; i++) Emit(_embers, new Vector2(x, deck + Random.Range(0.1f, 0.7f)), (c - new Vector2(x, deck)) * 2.2f, 0.035f, 0.35f, Crimson);
        }

        /// <summary>How long a cut across the whole stage stays: 8 frames.</summary>
        public const float CutSeconds = 8 / 60f;

        /// <summary>The Overload's thrust: one level wound across the whole way he ran, lightning along it. Whole for 3 frames, eaten from where he started and gone after 8.</summary>
        public void OverloadSlice(Vector2 a, Vector2 b)
        {
            AirCut(a, b, 0f, 0.1f, CutSeconds, 0.6f);
            Stroke(a, b, 0.032f, 3);
        }

        // ================================================================================================ dashes
        /// <summary>
        /// Lightning strung along the last 4 frames of a dash or a blink, up to where he is now (<paramref name="on"/>): two short crooked pieces with a gap between them, on a new way every 3
        /// frames, behind both fighters, so it never crosses a face. It ends on its own when he stops (<paramref name="on"/> is false).
        /// </summary>
        public void DashStreak(Rider on, float half)
        {
            const int Max = 12, Bits = 2;
            const float Lasts = 4.5f / 60f, Life = 1.5f;
            var p = new Vector2[Max];
            var at = new float[Max];
            var way = new Vector2[Bits * 4];
            int n = 0;
            bool running = true;
            float seed = Random.Range(0f, 100f);
            DynFx fx = null;
            fx = Dyn("DashStreak", MeshKit.Alpha, BehindFighters, Life, false, (rib, u) =>
            {
                float now = u * Life;
                if (running && on(out var place))
                {
                    if (n == Max) { n--; System.Array.Copy(p, 1, p, 0, n); System.Array.Copy(at, 1, at, 0, n); }
                    if (n == 0 || (place - p[n - 1]).sqrMagnitude > 0.01f) { p[n] = place; at[n++] = now; }
                }
                else running = false;
                int first = 0;
                while (first < n && now - at[first] > Lasts) first++;
                if (n - first < 2) { if (!running && fx != null) fx.t = fx.life; return; }
                int strike = Mathf.FloorToInt(now / RestrikeSeconds);
                Vector2 a = p[first], d = p[n - 1] - a, side = new Vector2(-d.y, d.x).normalized;
                for (int k = 0; k < Bits; k++)
                {
                    float from = (k + 0.3f * Hash(k + strike * 5, seed)) / Bits, to = from + (0.5f + 0.2f * Hash(k + strike * 9, seed)) / Bits, lift = 0.3f * (Hash(k + strike * 3, seed) - 0.5f);
                    for (int i = 0; i < 4; i++) way[k * 4 + i] = a + d * Mathf.Lerp(from, to, i == 1 ? 0.22f + 0.2f * Hash(k + strike, seed) : i == 2 ? 0.62f : i / 3f) + side * (lift + (i % 2 == 0 ? 1f : -1f) * 0.045f * Hash(i + k * 5 + strike * 7, seed));
                    float w = half * (0.45f + 0.55f * k / (Bits - 1f));
                    for (int layer = 0; layer < 3; layer++)
                        Crooked(rib, way, k * 4, 4, 0f, w * (layer == 2 ? 0.4f : 1f), 0f, 1f, layer == 0 ? 0.012f : 0f, layer == 0 ? BloodBlack : layer == 1 ? Crimson : Color.white);
                }
            });
        }

        // ================================================================================================ the story scenes
        /// <summary>
        /// The storm gathers on him (his after-scene): five crooked strands climb out of the deck round his boots, one after the other, up past his shoulders, bent in towards him, and are eaten from
        /// below. All behind him. A low surge runs off along the deck. It does not go round his body: that is the warning's.
        /// </summary>
        public void StormMantle(Vector2 feet)
        {
            const int Strands = 5, Leg = 8, Frames = 32;
            var p = new Vector2[Strands * Leg];
            for (int k = 0; k < Strands; k++)
            {
                float side = k % 2 == 0 ? 1f : -1f, wide = Random.Range(0.55f, 1.05f);
                Zigzag(p, k * Leg, Leg, feet + new Vector2(side * wide, 0.03f), feet + new Vector2(side * wide * 0.45f, Random.Range(1.7f, 2.9f)), 0.2f);
            }
            void Draw(Ribbon rib, float frame, float edge, float share, Color c)
            {
                for (int k = 0; k < Strands; k++)
                {
                    float f = frame - k * 4f;
                    if (f < 0f) continue;
                    float eaten = Mathf.Pow(Mathf.Clamp01((f - 5f) / 8f), 1.2f);
                    Crooked(rib, p, k * Leg, Leg, 0.075f * share, 0f, eaten, KMath.Apply(Ease.OutQuad, Mathf.Clamp01((f + 1f) / 6f)), edge, c);
                }
            }
            Dyn("StormMantle", MeshKit.Alpha, BehindFighters, Frames / 60f, false, (rib, u) => { Draw(rib, u * Frames, InkEdge, 1f, BloodBlack); Draw(rib, u * Frames, 0f, 1f, Crimson); });
            Dyn("StormMantleCore", AddHDR(2.8f), BehindFighters + 1, Frames / 60f, false, (rib, u) => Draw(rib, u * Frames, 0f, 0.42f, HotWhite));
            DeckSurge(feet, 1.3f, 0.34f, 0.3f);
            for (int i = 0; i < 8; i++)
                Emit(_embers, feet + new Vector2(Random.Range(-0.8f, 0.8f), 0.05f), new Vector2(Random.Range(-0.2f, 0.2f), Random.Range(1f, 2.4f)), 0.035f, Random.Range(0.35f, 0.6f), Crimson);
        }

        // ================================================================================================ the copy of him
        /// <summary>
        /// A copy of him that passes for him: his drawing of this moment in its own colours, with the red line round it. After <paramref name="wait"/> seconds, or at once, it goes
        /// <paramref name="by"/> metres in <paramref name="dash"/> seconds; it starts <paramref name="aside"/> metres off, stepping out of him in 4 frames. In its last frames it slips in rows, then
        /// it breaks along crooked edges into pieces that turn crimson, then black, and are gone in 14 frames. <paramref name="broke"/> is called with its middle. The one thing it lacks is
        /// the trail of his eye.
        /// </summary>
        public void StandIn(FighterRig rig, float wait, Vector2 aside, Vector2 by, float dash, System.Action<Vector2> broke)
        {
            if (rig == null) return;
            var root = rig.Snapshot(Color.white, rig.baseOrder - 30);
            root.transform.SetParent(transform, true);
            var fx = new StandInFx { go = root, rs = root.GetComponentsInChildren<MeshRenderer>(), wait = wait, dash = dash, aside = aside, by = by, from = root.transform.position, broke = broke, life = wait + dash + StandInFx.Breaking };
            fx.Cut();
            _live.Add(fx);
            fx.Tick(0f);
        }

        sealed class StandInFx : Fx
        {
            internal const float Breaking = 14 / 60f;
            const int Columns = 6, Rows = 10, Rim = 8;
            const float Slipping = 4 / 60f;

            public MeshRenderer[] rs;
            public float wait, dash;
            public Vector2 aside, by;
            public Vector3 from;
            public System.Action<Vector2> broke;
            readonly MaterialPropertyBlock _mpb = new();
            MeshRenderer _picture, _line;
            Mesh _mesh;
            Vector3[] _rest, _now;
            Vector2[] _middle, _way;
            float[] _late, _spin;
            Vector2 _size = Vector2.one;
            bool _slipped, _broken;

            /// <summary>Cuts the one picture of a sprite fighter into pieces along crooked edges, and puts the red line behind it. A part rig's copy stays whole.</summary>
            internal void Cut()
            {
                if (rs.Length != 1 || !rs[0].TryGetComponent<MeshFilter>(out var filter) || filter.sharedMesh == null) return;
                var source = filter.sharedMesh;
                var points = source.vertices;
                var uvs = source.uv;
                if (points.Length < 3 || uvs.Length != points.Length) return;
                // The sheet is laid flat on the picture, so its place follows from the furthest points.
                int left = 0, right = 0, low = 0, high = 0;
                for (int i = 1; i < points.Length; i++)
                {
                    if (points[i].x < points[left].x) left = i;
                    if (points[i].x > points[right].x) right = i;
                    if (points[i].y < points[low].y) low = i;
                    if (points[i].y > points[high].y) high = i;
                }
                Vector2 min = new(points[left].x, points[low].y), max = new(points[right].x, points[high].y);
                Vector2 uv0 = new(uvs[left].x, uvs[low].y), uv1 = new(uvs[right].x, uvs[high].y);
                if (max.x - min.x < 0.01f || max.y - min.y < 0.01f) return;
                _picture = rs[0];
                Vector3 scale = _picture.transform.lossyScale;
                _size = new Vector2(Mathf.Abs(scale.x) > 1e-4f ? scale.x : 1f, Mathf.Abs(scale.y) > 1e-4f ? scale.y : 1f);

                var corner = new Vector2[(Columns + 1) * (Rows + 1)];
                for (int y = 0; y <= Rows; y++)
                    for (int x = 0; x <= Columns; x++)
                    {
                        bool inside = x > 0 && x < Columns && y > 0 && y < Rows;
                        corner[y * (Columns + 1) + x] = new Vector2((x + (inside ? Random.Range(-0.34f, 0.34f) : 0f)) / Columns, (y + (inside ? Random.Range(-0.34f, 0.34f) : 0f)) / Rows);
                    }
                int count = Columns * Rows * 2;
                (_rest, _now) = (new Vector3[count * 3], new Vector3[count * 3]);
                (_middle, _way, _late, _spin) = (new Vector2[count], new Vector2[count], new float[count], new float[count]);
                var cutUv = new Vector2[count * 3];
                var tints = new Color[count * 3];
                var faces = new int[count * 3];
                for (int i = 0; i < count; i++)
                {
                    int cell = i / 2, x = cell % Columns, y = cell / Columns, at = y * (Columns + 1) + x;
                    bool flip = (x + y) % 2 == 0;
                    int a = at, b = at + 1, c = at + Columns + 1, d = c + 1;
                    var (p0, p1, p2) = i % 2 == 0 ? (flip ? (a, c, d) : (a, c, b)) : (flip ? (a, d, b) : (b, c, d));
                    Vector2 sum = Vector2.zero;
                    for (int k = 0; k < 3; k++)
                    {
                        Vector2 at01 = corner[k == 0 ? p0 : k == 1 ? p1 : p2];
                        Vector2 place = new(Mathf.Lerp(min.x, max.x, at01.x), Mathf.Lerp(min.y, max.y, at01.y));
                        _rest[i * 3 + k] = place;
                        cutUv[i * 3 + k] = new Vector2(Mathf.Lerp(uv0.x, uv1.x, at01.x), Mathf.Lerp(uv0.y, uv1.y, at01.y));
                        tints[i * 3 + k] = Color.white;
                        faces[i * 3 + k] = i * 3 + k;
                        sum += place;
                    }
                    _middle[i] = sum / 3f;
                    Vector2 off = _middle[i] - (min + max) * 0.5f;
                    // metres a second in the picture's own scale: out from the middle, on along the way it dashed, up
                    Vector2 world = new Vector2(off.x * _size.x, off.y * _size.y) * Random.Range(1.2f, 2.8f) + by.normalized * Random.Range(0.6f, 2.6f) + Vector2.up * Random.Range(0.1f, 1.3f);
                    _way[i] = new Vector2(world.x / _size.x, world.y / _size.y);
                    _late[i] = 0.25f * Random.value;
                    _spin[i] = Random.Range(-260f, 260f);
                }
                _rest.CopyTo(_now, 0);
                _mesh = new Mesh { name = "StandIn" };
                _mesh.MarkDynamic();
                _mesh.SetVertices(_rest);
                _mesh.SetUVs(0, cutUv);
                _mesh.SetColors(tints);
                _mesh.SetTriangles(faces, 0, false);
                _mesh.bounds = new Bounds((min + max) * 0.5f, (Vector3)(max - min) * 4f + Vector3.forward);

                var line = new Mesh { name = "StandInLine" };
                var rim = new Vector3[Rim * 4];
                var rimUv = new Vector2[Rim * 4];
                var rimTint = new Color[Rim * 4];
                var rimFaces = new int[Rim * 6];
                for (int i = 0; i < Rim; i++)
                {
                    Vector2 move = KMath.Dir(i * 360f / Rim) * 0.023f;
                    move = new Vector2(move.x / _size.x, move.y / _size.y);
                    int v = i * 4, t = i * 6;
                    (rim[v], rim[v + 1], rim[v + 2], rim[v + 3]) = (min + move, new Vector2(min.x, max.y) + move, max + move, new Vector2(max.x, min.y) + move);
                    (rimUv[v], rimUv[v + 1], rimUv[v + 2], rimUv[v + 3]) = (uv0, new Vector2(uv0.x, uv1.y), uv1, new Vector2(uv1.x, uv0.y));
                    for (int k = 0; k < 4; k++) rimTint[v + k] = Color.white;
                    (rimFaces[t], rimFaces[t + 1], rimFaces[t + 2], rimFaces[t + 3], rimFaces[t + 4], rimFaces[t + 5]) = (v, v + 1, v + 2, v, v + 2, v + 3);
                }
                line.vertices = rim;
                line.uv = rimUv;
                line.colors = rimTint;
                line.triangles = rimFaces;
                line.RecalculateBounds();
                if (!go.TryGetComponent<MeshOwner>(out var owner)) owner = go.AddComponent<MeshOwner>();
                owner.meshes.Add(_mesh);
                owner.meshes.Add(line);
                filter.sharedMesh = _mesh;
                _line = MeshKit.MakeRenderer("Line", go.transform, line, MeshKit.Alpha, _picture.sortingOrder - 1);
                _line.transform.SetPositionAndRotation(_picture.transform.position, _picture.transform.rotation);
                _line.transform.localScale = _picture.transform.localScale;
                _picture.GetPropertyBlock(_mpb);
                _mpb.SetColor(MeshKit.PropFlashColor, Crimson);
                _mpb.SetFloat(MeshKit.PropFlash, 1f);
                _line.SetPropertyBlock(_mpb);
            }

            public override void Tick(float u)
            {
                float now = u * life, end = wait + dash;
                Vector2 off = aside * KMath.Apply(Ease.OutExpo, Mathf.Clamp01(now * 60f / 5f));
                if (dash > 0f && now > wait) off += by * KMath.Apply(Ease.OutCubic, Mathf.Clamp01((now - wait) / dash));
                if (now <= end) go.transform.position = from + (Vector3)off;
                if (now < end - Slipping) return;
                if (now < end) { Slip(now); return; }
                if (!_broken)
                {
                    _broken = true;
                    if (_line != null) _line.enabled = false;
                    broke?.Invoke((_picture != null ? (Vector2)_picture.transform.TransformPoint((_mesh.bounds.center)) : (Vector2)go.transform.position + Vector2.up));
                }
                Break(Mathf.Clamp01((now - end) / Breaking));
            }

            // The copy slips: rows of it jump sideways, on a new pattern every other frame.
            void Slip(float now)
            {
                if (_picture == null) return;
                int step = Mathf.FloorToInt(now * 30f);
                for (int i = 0; i < _middle.Length; i++)
                {
                    float by = (Hash(i / (Columns * 2) + step * 29, 7f) - 0.5f) * 0.16f / _size.x;
                    for (int k = 0; k < 3; k++) _now[i * 3 + k] = _rest[i * 3 + k] + new Vector3(by, 0f, 0f);
                }
                _mesh.SetVertices(_now);
                if (!_slipped) Tint(0.18f, Crimson, 1f);
                _slipped = true;
            }

            void Break(float u)
            {
                Tint(Mathf.Lerp(0.3f, 1f, u * 2.5f), Color.Lerp(Crimson, BloodBlack, (u - 0.35f) * 1.6f), _picture != null ? 1f : 1f - u);
                if (_picture == null) return;
                float t = u * Breaking;
                for (int i = 0; i < _middle.Length; i++)
                {
                    float left = 1f - Mathf.Pow(Mathf.Clamp01((u - _late[i]) / (1f - _late[i])), 1.5f), go1 = t * (1.6f - 0.6f * u), turn = _spin[i] * t * Mathf.Deg2Rad;
                    float sin = Mathf.Sin(turn) * left, cos = Mathf.Cos(turn) * left;
                    Vector2 at = _middle[i] + _way[i] * go1;
                    for (int k = 0; k < 3; k++)
                    {
                        float x = _rest[i * 3 + k].x - _middle[i].x, y = _rest[i * 3 + k].y - _middle[i].y;
                        _now[i * 3 + k] = new Vector3(at.x + x * cos - y * sin, at.y + x * sin + y * cos, 0f);
                    }
                }
                _mesh.SetVertices(_now);
            }

            void Tint(float flash, Color to, float alpha)
            {
                foreach (var r in rs)
                {
                    if (r == null) continue;
                    r.GetPropertyBlock(_mpb);
                    _mpb.SetVector(MeshKit.PropColor, new Vector4(1f, 1f, 1f, alpha));
                    _mpb.SetColor(MeshKit.PropFlashColor, to);
                    _mpb.SetFloat(MeshKit.PropFlash, Mathf.Clamp01(flash));
                    r.SetPropertyBlock(_mpb);
                }
            }
        }

        /// <summary>Where a copy of him broke up: red ash drifts out of it and off along the way it went.</summary>
        void CopyAsh(Vector2 c, Vector2 way)
        {
            for (int i = 0; i < 12; i++)
                Emit(_embers, c + new Vector2(Random.Range(-0.4f, 0.4f), Random.Range(-0.9f, 0.9f)), way * Random.Range(0.2f, 1.2f) + new Vector2(Random.Range(-0.5f, 0.5f), Random.Range(0.3f, 1.2f)), 0.04f, Random.Range(0.35f, 0.65f), i % 4 == 0 ? Ash : Crimson);
        }

        /// <summary>Afterimage Feint: he leaves a copy of himself standing. It bursts after <paramref name="hold"/> seconds: crooked thorns out of its chest, low and wide, and red ash.</summary>
        public void FeintCopy(FighterRig rig, float hold, float face) => StandIn(rig, hold, Vector2.zero, Vector2.zero, 0f, c =>
        {
            Thorns(c, 0.95f, 3, -38f, 38f, 0.045f);
            Thorns(c, 0.95f, 3, 142f, 218f, 0.045f);
            CopyAsh(c, Vector2.right * face);
        });

        /// <summary>Mirage Severance: a copy steps out of him towards his foe, waits with him, runs in at <paramref name="wait"/> and breaks up where it stops. It does no harm: no thorns, only ash.</summary>
        public void MirageCopy(FighterRig rig, float wait, float face, float by, float dash) =>
            StandIn(rig, wait, new Vector2(face * 0.42f, 0f), new Vector2(by - face * 0.42f, 0f), dash, c => CopyAsh(c, Vector2.right * face));
    }
}
