using UnityEngine;

namespace Kage
{
    /// <summary>
    /// What Utsushi's effects are drawn with (docs/act2-subbosses-vfx.md, "Utsushi"): the tear, the theatre mask, the cut that comes back as an outline, the puppet
    /// thread. Hard edges and three flat values like its drawing: a pearl edge, an echo-lavender body, an outline of near-black plum. A shape opens in two or three
    /// frames, then narrows, frays into threads or is sewn shut: it never fades to grey glass. <b>Everything happens twice, and the second time only its outline is
    /// left.</b> These methods only put triangles into a ribbon. Who plays them, where and when is in the other Vfx.Utsushi files.
    /// </summary>
    public partial class Vfx
    {
        /// <summary>The outline of every shape and the inside of a tear: the plum of its lining, almost black.</summary>
        public static readonly Color UtsushiVoid = KMath.Hex("#0D0713");
        /// <summary>The shaded side of a violet shape, and the lit plane of a mask's dark face.</summary>
        public static readonly Color UtsushiVelvet = KMath.Hex("#49346B");
        /// <summary>The robe's wine: a mask's lips, the beads at its temples.</summary>
        public static readonly Color UtsushiWine = KMath.Hex("#7A3350");

        /// <summary>How deep a torn edge is bitten at <paramref name="v"/>, 0..1: uneven teeth, never a wave.</summary>
        static float UtsushiTorn(float v, float seed)
        {
            float a = Mathf.Abs(Mathf.Repeat(v * 3.7f + seed, 1f) * 2f - 1f), b = Mathf.Abs(Mathf.Repeat(v * 8.3f + seed * 2.7f, 1f) * 2f - 1f);
            return 0.6f * a + 0.4f * b;
        }

        /// <summary>A straight thread of one width with an outline under it, so it reads on a light stage too.</summary>
        static void UtsushiCord(Ribbon rib, Vector2 a, Vector2 b, float half, Color c, float a0 = 1f, float a1 = 1f)
        {
            AkariInk.Segment(rib, a, b, half + Mathf.Min(1.4f * half, 0.011f), UtsushiVoid.WithA(0.75f * c.a * a0), UtsushiVoid.WithA(0.75f * c.a * a1));
            AkariInk.Segment(rib, a, b, half, c.WithA(c.a * a0), c.WithA(c.a * a1));
        }

        /// <summary>The part <paramref name="s0"/>..<paramref name="s1"/> of a hanging thread from <paramref name="a"/> to <paramref name="b"/> over <paramref name="ctrl"/>, outlined. <paramref name="first"/>: how solid it is at <paramref name="a"/>, for one that is lost in the dark above.</summary>
        static void UtsushiHungCord(Ribbon rib, Vector2 a, Vector2 ctrl, Vector2 b, float s0, float s1, float half, Color c, float first = 1f)
        {
            if (s1 - s0 < 0.01f || c.a <= 0.003f) return;
            const int seg = 16;
            for (int layer = 0; layer < 2; layer++)
            {
                float w = half + (layer == 0 ? Mathf.Min(1.4f * half, 0.011f) : 0f);
                Color col = layer == 0 ? UtsushiVoid.WithA(0.7f * c.a) : c;
                rib.Break();
                for (int i = 0; i <= seg; i++)
                {
                    float s = Mathf.Lerp(s0, s1, i / (float)seg);
                    Vector2 p = UtsushiBez(a, ctrl, b, s), t = UtsushiBez(a, ctrl, b, Mathf.Min(1f, s + 0.01f)) - UtsushiBez(a, ctrl, b, Mathf.Max(0f, s - 0.01f));
                    Vector2 n = t.sqrMagnitude > 1e-10f ? new Vector2(-t.y, t.x).normalized * w : Vector2.up * w;
                    Color k = first < 1f ? col.WithA(col.a * Mathf.Lerp(first, 1f, s * 1.6f)) : col;
                    rib.Add(p + n, p - n, k, k);
                }
                rib.Break();
            }
        }

        /// <summary>A flash with four points: outlined, violet, a pearl core. Flat and hard, so it stands out from a bright stage and from a fighter who flashes white.</summary>
        static void UtsushiStar(Ribbon rib, Vector2 at, float size, float rot)
        {
            if (size < 0.02f) return;
            for (int layer = 0; layer < 3; layer++)
            {
                float s = size * (layer == 2 ? 0.62f : 1f), edge = layer == 0 ? 0.016f : 0f;
                Color c = layer == 0 ? UtsushiVoid : layer == 1 ? UtsushiEchoDeep : UtsushiPearl;
                Kite(rib, at, KMath.Dir(rot), -s, s, 0.17f * s, c, edge, 0.5f);
                Kite(rib, at, KMath.Dir(rot + 90f), -0.66f * s, 0.66f * s, 0.15f * s, c, edge, 0.5f);
            }
        }

        // =========================================================================================== the tear

        /// <summary>
        /// A tear in the air round <paramref name="c"/>, <paramref name="half"/> metres to each tip along an axis leaning <paramref name="tilt"/> degrees from upright
        /// and up to <paramref name="width"/> to each side: lavender light inside with a few pearl motes, a dark cloth folded back along both edges, a pearl line on
        /// the lit side. Light inside, because both fighters are dark and stand before it. <paramref name="open"/> 0..1 pulls it apart from the middle, <paramref name="shut"/> 0..1 sews it up again from both tips with pearl stitches.
        /// </summary>
        static void UtsushiTear(Ribbon rib, Vector2 c, float tilt, float half, float width, float open, float shut, float seed, float drift, float a = 1f)
        {
            if (open <= 0.02f || shut >= 0.995f) return;
            Vector2 up = KMath.Dir(90f + tilt), across = new(up.y, -up.x);
            float h = half * Mathf.Lerp(0.35f, 1f, open) * (1f - 0.55f * shut * shut), w = width * open * (1f - shut);
            const int seg = 34;
            Vector2 Seam(float v) => c + up * (v * h) + across * (0.07f * half * Mathf.Sin(v * 2.6f + seed));
            float Edge(float v, int s)
            {
                float lens = Mathf.Pow(Mathf.Max(0f, 1f - v * v), 0.75f);
                return w * lens * (0.62f + 0.5f * UtsushiTorn(v * 0.5f + 0.5f, seed + s * 0.37f)) + 0.006f * (1f - shut) * lens;
            }
            // the cloth is folded back along both sides: its outline, the cloth, two folds in the shade, a ragged hem with loose threads
            float Hem(float v, int s)
            {
                float lens = Mathf.Pow(Mathf.Max(0f, 1f - v * v), 0.6f);
                return (0.35f * w + 0.03f * (1f - shut)) * lens * (0.7f + 0.55f * UtsushiTorn(v * 0.62f + 0.3f, seed + s * 1.9f)) + 0.006f * lens;
            }
            for (int s = -1; s <= 1; s += 2)
            {
                for (int k = 0; k < 3; k++)
                {
                    float v = -0.6f + 0.5f * k + 0.2f * Hash(k * 7 + s, seed), reach = (0.12f + 0.2f * Hash(k * 5 + s, seed)) * open * (1f - shut), sway = Mathf.Sin(drift * 6f + k * 2f + s);
                    // they hang: out over the hem and down
                    Vector2 from = Seam(v) + across * (s * (Edge(v, s) + 0.7f * Hem(v, s))), to = from + new Vector2(s * reach * (0.45f + 0.25f * sway), -reach * 1.25f);
                    if (reach > 0.02f) UtsushiHungCord(rib, from, from + new Vector2(s * reach * 0.75f, 0.1f * reach), to, 0f, 1f, 0.0045f, UtsushiEchoDeep.WithA(a));
                }
                for (int layer = 0; layer < 4; layer++)
                {
                    float grow = layer == 0 ? 0.018f : 0f;
                    Color col = layer == 0 ? UtsushiVoid.WithA(a) : layer == 1 ? UtsushiVelvet.WithA(a) : UtsushiPlum.WithA(a);
                    rib.Break();
                    for (int i = 0; i <= seg; i++)
                    {
                        float v = i * 2f / seg - 1f, e = Edge(v, s), hem = Hem(v, s);
                        float o0 = layer < 2 ? 0f : layer == 2 ? 0.3f * hem : 0.72f * hem, o1 = layer < 2 ? hem + grow : layer == 2 ? 0.46f * hem : 0.98f * hem;
                        Vector2 p = Seam(v * (1f + grow * 0.7f / Mathf.Max(0.2f, h)));
                        rib.Add(p + across * (s * (e + o0)), p + across * (s * (e + o1)), col, col);
                    }
                    rib.Break();
                }
            }
            rib.Break();
            for (int i = 0; i <= seg; i++)
            {
                float v = i * 2f / seg - 1f;
                Vector2 p = Seam(v);
                rib.Add(p - across * Edge(v, -1), p + across * Edge(v, 1), UtsushiEchoDeep.WithA(a), UtsushiEchoDeep.WithA(a));
            }
            rib.Break();
            // brighter down the middle
            for (int i = 0; i <= seg; i++)
            {
                float v = i * 2f / seg - 1f;
                Vector2 p = Seam(v);
                rib.Add(p - across * (0.55f * Edge(v, -1)), p + across * (0.4f * Edge(v, 1)), UtsushiEcho.WithA(a), UtsushiEcho.WithA(a));
            }
            rib.Break();
            // what is on the other side: a few motes going up, brighter in the middle
            for (int k = 0; k < 7; k++)
            {
                float v = Mathf.Repeat(Hash(k, seed) + drift * (0.35f + 0.4f * Hash(k + 20, seed)), 1f) * 1.7f - 0.85f;
                float side = (Hash(k + 40, seed) - 0.5f) * 1.3f, e = Edge(v, side < 0f ? -1 : 1);
                float size = 0.028f * (0.5f + Hash(k + 60, seed)) * (1f - v * v) * open * (1f - shut);
                if (e < size * 1.2f) continue;
                Vector2 p = Seam(v) + across * (side * e);
                Kite(rib, p, up, -size, size * 1.8f, size * 0.42f, k % 3 == 0 ? UtsushiVelvet.WithA(a) : UtsushiPearl.WithA(a));
            }
            // the lit lip
            rib.Break();
            for (int i = 0; i <= seg; i++)
            {
                float v = i * 2f / seg - 1f, e = Edge(v, 1), line = (0.004f + 0.011f * (1f - v * v)) * (1f - 0.5f * shut) * Mathf.Clamp01(e / 0.012f);
                Vector2 p = Seam(v) + across * e;
                rib.Add(p - across * (line * 0.3f), p + across * line, UtsushiPearl.WithA(a), UtsushiPearl.WithA(a));
            }
            rib.Break();
            if (shut <= 0.01f) return;
            // sewn up from the tips: each stitch is pulled through as the seam reaches it
            for (int k = 0; k < 8; k++)
            {
                float v = -0.86f + 0.246f * k, due = 1f - Mathf.Abs(v), t = Mathf.Clamp01((shut * 1.25f - due * 0.8f) / 0.2f);
                if (t <= 0f) continue;
                float reach = (0.05f + 0.35f * Mathf.Max(Edge(v, 1), Edge(v, -1)) + 0.05f * half) * (1f - 0.5f * shut);
                Vector2 p = Seam(v), from = p - across * reach + up * (reach * 0.55f), to = p + across * reach - up * (reach * 0.55f);
                UtsushiCord(rib, from, Vector2.Lerp(from, to, t), 0.0055f, UtsushiPearl.WithA(a));
            }
        }

        // =========================================================================================== the mask

        /// <summary>Half the width of a mask at height <paramref name="y"/> (−1 the chin, 1 the crown), in mask heights: full cheeks for the smiling face, a long chin for the lean one.</summary>
        static float UtsushiMaskEdge(float y, bool lean)
        {
            float round = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y));
            return lean ? 0.62f * round * (1f - 0.42f * KMath.Smooth01(-y)) : 0.8f * Mathf.Pow(round, 0.8f) * (1f + 0.1f * Mathf.Exp(-14f * (y + 0.3f) * (y + 0.3f)));
        }

        /// <summary>Where the mask breaks: the crooked line down its middle, in mask heights.</summary>
        static float UtsushiMaskSeam(float y) => 0.13f * (Mathf.Abs(Mathf.Repeat(y * 2.3f + 0.2f, 1f) * 2f - 1f) - 0.5f) * (1f - 0.5f * y * y);

        /// <summary>
        /// One of its two faces as a theatre mask: the whole of it (<paramref name="side"/> 0) or the half left or right of its crooked break, <paramref name="r"/> metres from its middle to
        /// its crown, turned <paramref name="rot"/> degrees. A dark lacquer face in two planes, a lavender rim, painted brows. <paramref name="lit"/> 0..1 opens the eyes: shut they
        /// are two thin lines, open they burn pearl. <paramref name="hollow"/> draws the echo: outline, eyes and mouth, no face. <paramref name="eye"/> replaces the pearl (red: this one can't be guarded; clear: no features at all, for one that
        /// is worn over a drawn face).
        /// </summary>
        static void UtsushiMask(Ribbon rib, Vector2 c, float r, float rot, int side, bool lean, float lit, float a = 1f, bool hollow = false, Color? eye = null)
        {
            if (a <= 0.003f || r <= 0.004f) return;
            Vector2 P(float x, float y) => c + KMath.Rot(new Vector2(x, y) * r, rot);
            Color glow = eye ?? UtsushiPearl, line = UtsushiEchoDeep;
            const int seg = 18;
            float g = Mathf.Min(0.016f / r, 0.16f);
            for (int s = -1; s <= 1; s += 2)
            {
                if (side != 0 && s != side) continue;
                if (hollow)
                {
                    rib.Break();
                    for (int i = 0; i <= seg; i++)
                    {
                        float y = -Mathf.Cos(i * Mathf.PI / seg), x = UtsushiMaskEdge(y, lean);
                        rib.Add(P(s * (x + g * 0.45f), y * (1f + g * 0.45f)), P(s * Mathf.Max(0f, x - g * 0.45f), y * (1f - g * 0.45f)), line.WithA(a), line.WithA(a));
                    }
                    rib.Break();
                }
                else
                {
                    for (int layer = 0; layer < 3; layer++)
                    {
                        // outline, lacquer, the lit plane: brow and cheek of the side the light comes from
                        rib.Break();
                        for (int i = 0; i <= seg; i++)
                        {
                            float y = -Mathf.Cos(i * Mathf.PI / seg), x = UtsushiMaskEdge(y, lean), mid = UtsushiMaskSeam(y);
                            if (layer == 0)
                            {
                                float cut = side == 0 ? 0f : g * 0.7f;
                                rib.Add(P(mid - s * cut, y * (1f + g)), P(s * (x + g), y * (1f + g)), UtsushiVoid.WithA(a), UtsushiVoid.WithA(a));
                            }
                            else if (layer == 1) rib.Add(P(mid, y), P(s * x, y), UtsushiPlum.WithA(a), UtsushiPlum.WithA(a));
                            else
                            {
                                float from = s < 0 ? 0.34f + 0.5f * y * y : 0.8f + 0.2f * y * y;
                                rib.Add(P(s * x * Mathf.Min(1f, from), y), P(s * x, y), UtsushiVelvet.WithA(a), UtsushiVelvet.WithA(a));
                            }
                        }
                        rib.Break();
                    }
                    // the rim: broad above on the lit side, a hair elsewhere
                    rib.Break();
                    for (int i = 0; i <= seg; i++)
                    {
                        float y = -Mathf.Cos(i * Mathf.PI / seg), x = UtsushiMaskEdge(y, lean), broad = g * (0.55f + (s < 0 ? 1.25f : 0.35f) * Mathf.Clamp01(0.45f + y) + 0.7f * lit);
                        Color rim = Color.Lerp(line, UtsushiEcho, 0.75f * lit).WithA(a);
                        rib.Add(P(s * x, y), P(s * Mathf.Max(0f, x - broad), y * (1f - 0.85f * broad)), rim, rim);
                    }
                    rib.Break();
                    // painted: a smudged brow high on the forehead, a stripe on the cheek
                    Kite(rib, P(s * (lean ? 0.24f : 0.33f), 0.53f), KMath.Dir(rot + (s < 0 ? 180f - 14f : 14f)), -0.12f * r, 0.13f * r, 0.055f * r, line.WithA(a));
                    if (!lean) Kite(rib, P(s * 0.5f, -0.3f), KMath.Dir(rot + (s < 0 ? 180f - 12f : 12f)), -0.12f * r, 0.17f * r, 0.03f * r, line.WithA(a));
                }
                if (glow.a <= 0f) continue;
                // the eye: a smile's crescent, or a long slanted cut
                Color look = Color.Lerp(line, glow, lit).WithA(a);
                float wide = lean ? 0.17f : 0.2f, high = hollow ? 0.035f : Mathf.Lerp(0.022f, lean ? 0.085f : 0.12f, lit), ex = s * (lean ? 0.25f : 0.34f), ey = lean ? 0.14f : 0.1f;
                if (lit > 0.3f && !hollow) UtsushiEyeShape(rib, P(ex, ey), r, rot, s, lean, wide * 1.22f, high + 0.05f, UtsushiVoid.WithA(a));
                UtsushiEyeShape(rib, P(ex, ey), r, rot, s, lean, wide, high, look);
                // the mouth
                Color lips = hollow ? look : Color.Lerp(UtsushiWine, glow, lit).WithA(a);
                rib.Break();
                for (int i = 0; i <= 8; i++)
                {
                    float t = i / 8f, x = s * t * (lean ? 0.2f : 0.42f) + (side == 0 ? 0f : UtsushiMaskSeam(-0.45f) * (1f - t));
                    float y = lean ? -0.5f - 0.03f * t : -0.56f + 0.24f * t * t, m = (lean ? 0.022f : 0.045f) * (1f - t * t) + 0.004f;
                    rib.Add(P(x, y + m), P(x, y - m), lips, lips);
                }
                rib.Break();
            }
        }

        static void UtsushiEyeShape(Ribbon rib, Vector2 c, float r, float rot, int s, bool lean, float wide, float high, Color col)
        {
            const int seg = 10;
            rib.Break();
            for (int i = 0; i <= seg; i++)
            {
                float t = i * 2f / seg - 1f, thick = high * (1f - t * t);
                float y = lean ? 0.3f * t * s * wide / 0.17f * 0.17f : 0.1f - 0.17f * t * t * (wide / 0.2f);       // slanting up to the temple, or arched
                Vector2 p = new(t * wide, y);
                rib.Add(c + KMath.Rot(new Vector2(p.x, p.y + thick) * r, rot), c + KMath.Rot(new Vector2(p.x, p.y - thick * (lean ? 0.6f : 0.25f)) * r, rot), col, col);
            }
            rib.Break();
        }

        /// <summary>
        /// The mask breaking at <paramref name="c"/>, <paramref name="q"/> 0..1: a pearl crack runs down it, its halves tip away from each other and sink, and
        /// lacquer splinters drop out of the break. The echo of the whole mask stays behind as an outline a moment longer.
        /// </summary>
        static void UtsushiMaskBreak(Ribbon rib, Vector2 c, float r, float face, bool lean, float q, float seed, float floor)
        {
            float crack = Mathf.Clamp01(q / 0.16f), part = KMath.Apply(Ease.OutCubic, Mathf.Clamp01((q - 0.12f) / 0.88f)), left = 1f - KMath.Apply(Ease.InQuad, Mathf.Clamp01((q - 0.35f) / 0.65f));
            if (q > 0.2f && q < 0.85f) UtsushiMask(rib, c, r * (1f + 0.1f * q), 0f, 0, lean, 1f, 0.42f * (1f - q), true);
            for (int s = -1; s <= 1; s += 2)
            {
                float on = s * face > 0f ? 1.25f : 0.85f;
                Vector2 at = c + new Vector2(s * r * 1.05f * part * on, r * (0.25f * part - 1.5f * part * part));
                UtsushiMask(rib, at, r * (0.35f + 0.65f * left), -s * 42f * part * on, s, lean, 1f - q, left > 0.04f ? 1f : 0f);
            }
            if (q < 0.42f)
            {
                // the crack itself, out past the crown and the chin
                float thin = 1f - q / 0.42f, reach = r * Mathf.Lerp(0.2f, 1.5f, KMath.Apply(Ease.OutExpo, crack));
                for (int layer = 0; layer < 2; layer++)
                {
                    float half = r * (layer == 0 ? 0.12f : 0.055f) * thin;
                    Color col = layer == 0 ? UtsushiVoid : UtsushiPearl;
                    rib.Break();
                    for (int i = 0; i <= 12; i++)
                    {
                        float t = i / 6f - 1f;
                        Vector2 p = c + new Vector2(UtsushiMaskSeam(t) * r * 1.6f, t * reach);
                        rib.Add(p + Vector2.right * (half * (1f - t * t)), p - Vector2.right * (half * (1f - t * t)), col, col);
                    }
                    rib.Break();
                }
            }
            for (int k = 0; k < 7; k++)
            {
                float t = q * (0.4f + 0.12f * r / 0.3f), size = r * (0.07f + 0.1f * Hash(k, seed)) * Mathf.Min(1f, 4f * (1f - q));
                Vector2 v = new Vector2((Hash(k + 10, seed) - 0.5f) * 5.5f + face * 0.8f, 0.6f + 2.4f * Hash(k + 20, seed)) * Mathf.Sqrt(r / 0.3f);
                Vector2 p = Thrown(c + new Vector2(0f, r * (Hash(k + 30, seed) - 0.5f)), v, t, 1.2f, 9f, floor + 0.015f);
                float spin = Hash(k + 40, seed) * 360f + q * 620f * (k % 2 == 0 ? 1f : -1f);
                Kite(rib, p, KMath.Dir(spin), -size, size * 1.3f, size * 0.55f, UtsushiVoid, 0.008f);
                Kite(rib, p, KMath.Dir(spin), -size, size * 1.3f, size * 0.55f, k % 3 == 0 ? UtsushiEchoDeep : UtsushiVelvet);
            }
        }

        // =========================================================================================== the cut

        /// <summary>
        /// A cut left in the air: a bowed crescent through <paramref name="c"/>, <paramref name="span"/> to each tip, bent towards <paramref name="bow"/>. The head runs out in two frames,
        /// the tail comes after it and unravels into threads. <paramref name="hollow"/> is its echo: the two edges only.
        /// </summary>
        static void UtsushiEchoCut(Ribbon rib, Vector2 c, Vector2 span, Vector2 bow, float width, float u, bool hollow = false, float a = 1f, Color? body = null, Color? core = null)
        {
            if (u < 0f || u >= 1f) return;
            float head = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(0.3f + u * 4f)), tail = 0.94f * KMath.Apply(Ease.InOutQuad, Mathf.Clamp01((u - 0.1f) / 0.9f));
            if (head - tail < 0.03f) return;
            float thin = 1f - 0.7f * u * u;
            Color fill = body ?? UtsushiEchoDeep, edge = core ?? UtsushiPearl;
            const int seg = 26;
            Vector2 At(float s) { float k = s * 2f - 1f; return c + span * k - bow * (k * k); }
            Vector2 In(float s)
            {
                Vector2 t = span - bow * (2f * (s * 2f - 1f));
                Vector2 n = new Vector2(-t.y, t.x).normalized;
                return Vector2.Dot(n, bow) > 0f ? -n : n;
            }
            float W(float t) => width * thin * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.Pow(t, 1.25f) * Mathf.PI)), 0.85f);
            if (hollow)
            {
                bool lens = bow.sqrMagnitude < 0.05f * 0.05f;           // a thrust: the same to both sides
                float line = Mathf.Max(0.005f, width * 0.05f) * thin;
                for (int side = 0; side < 2; side++)
                {
                    rib.Break();
                    for (int i = 0; i <= seg; i++)
                    {
                        float t = i / (float)seg, s = Mathf.Lerp(tail, head, t), w = Mathf.Min(line, W(t) * 0.5f);
                        Vector2 n = In(s), p = At(s) + n * ((lens ? side - 0.5f : side) * W(t));
                        rib.Add(p + n * w, p - n * w, fill.WithA(a), fill.WithA(a));
                    }
                    rib.Break();
                }
                return;
            }
            for (int layer = 0; layer < 4; layer++)
            {
                rib.Break();
                for (int i = 0; i <= seg; i++)
                {
                    float t = i / (float)seg, s = Mathf.Lerp(tail, head, t), w = W(t);
                    Vector2 n = In(s), p = At(s);
                    float o = Mathf.Min(0.017f, w);
                    if (layer == 0) rib.Add(p - n * o, p + n * (w + o * 1.3f), UtsushiVoid.WithA(a), UtsushiVoid.WithA(a));
                    else if (layer == 1) rib.Add(p, p + n * w, fill.WithA(a), fill.WithA(a));
                    else if (layer == 2) rib.Add(p + n * (w * 0.62f), p + n * w, Color.Lerp(fill, UtsushiVoid, 0.45f).WithA(a), Color.Lerp(fill, UtsushiVoid, 0.45f).WithA(a));
                    else rib.Add(p, p + n * (w * 0.34f * (1f - u)), edge.WithA(a), edge.WithA(a));
                }
                rib.Break();
            }
            // the tail comes apart: three threads of unlike length, still on the line of the cut
            for (int k = 0; k < 3; k++)
            {
                float far = Mathf.Max(0f, tail - (0.1f + 0.07f * k) * Mathf.Clamp01(u * 3f)), side = width * (0.08f + 0.26f * k) * thin;
                if (tail - far < 0.02f) continue;
                rib.Break();
                for (int i = 0; i <= 8; i++)
                {
                    float t = i / 8f, s = Mathf.Lerp(far, tail + 0.05f, t);
                    Vector2 n = In(s), p = At(s) + n * (side * (0.4f + 0.6f * t) + 0.02f * k * (1f - t));
                    float w = 0.0065f * t;
                    rib.Add(p + n * w, p - n * w, k == 0 ? edge.WithA(a) : fill.WithA(a), k == 0 ? edge.WithA(a) : fill.WithA(a));
                }
                rib.Break();
            }
        }
    }
}
