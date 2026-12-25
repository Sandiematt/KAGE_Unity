using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Draws the Yari's shapes for a blow to the right and mirrors the finished picture for one to the left, light and all, as the sprites are mirrored.
    /// Its places are world metres with x turned by the facing (<see cref="In"/>).
    /// </summary>
    internal readonly struct NichirinPen
    {
        readonly Ribbon _rib;
        readonly float _face;

        public NichirinPen(Ribbon rib, float face) => (_rib, _face) = (rib, face < 0f ? -1f : 1f);

        /// <summary>A place or a way of the world as the pen has it.</summary>
        public static Vector2 In(Vector2 world, float face) => new(face < 0f ? -world.x : world.x, world.y);

        Vector3 At(Vector2 p) => new(p.x * _face, p.y);
        public void Break() => _rib.Break();
        public void Add(Vector2 left, Vector2 right, Color c) => _rib.Add(At(left), At(right), c, c);
        public void Add(Vector2 left, Vector2 right, Color cl, Color cr) => _rib.Add(At(left), At(right), cl, cr);
        public void Tri(Vector2 a, Vector2 b, Vector2 c, Color col) => _rib.AddTriangle(At(a), At(b), At(c), col, col, col);
    }

    /// <summary>The line a cord is laid along: even places, the side each one faces and the metres run so far. Filled and used within one call.</summary>
    internal static class NichirinPath
    {
        public const int N = 44;
        public static readonly Vector2[] At = new Vector2[N];
        public static readonly Vector2[] Side = new Vector2[N];
        public static readonly float[] Run = new float[N];
        public static float Length { get; private set; }

        public static void Measure()
        {
            Run[0] = 0f;
            for (int i = 1; i < N; i++) Run[i] = Run[i - 1] + (At[i] - At[i - 1]).magnitude;
            Length = Run[N - 1];
            for (int i = 0; i < N; i++)
            {
                Vector2 way = (At[Mathf.Min(N - 1, i + 1)] - At[Mathf.Max(0, i - 1)]).normalized;
                Side[i] = new Vector2(-way.y, way.x);
            }
        }

        /// <summary>A piece of a rim round <paramref name="hub"/>, <paramref name="from"/> to <paramref name="to"/> degrees; <paramref name="ry"/> lays it flat.</summary>
        public static void Rim(Vector2 hub, float rx, float ry, float from, float to, float floor = float.MinValue)
        {
            for (int i = 0; i < N; i++)
            {
                Vector2 d = KMath.Dir(Mathf.Lerp(from, to, i / (N - 1f)));
                At[i] = new Vector2(hub.x + d.x * rx, Mathf.Max(floor, hub.y + d.y * ry));
            }
            Measure();
        }
    }

    /// <summary>
    /// What the Yari's effects are built from (docs/weapon-vfx/nichirin.md): one wheel of the sun, in the hard edges, flat values and ink of the sprites. A
    /// rim of three golden silk strands that plait over and under each other, spokes that end in a two-sided flame, the disc of the glaive's own head, and
    /// beads of gold. Everything stands on a multiple of 30 degrees.
    /// </summary>
    public partial class Vfx
    {
        static readonly Color NichirinInk = KMath.Hex("#190e0b"), NichirinShade = KMath.Hex("#b4500e"), NichirinGold = KMath.Hex("#ffac19"),
            NichirinPale = KMath.Hex("#ffd96a"), NichirinHot = KMath.Hex("#fff7ca");
        /// <summary>The ink contour of the sprites, 2.3 px at their size, and what a point needs of it to end in ink too.</summary>
        const float NichirinLine = .0105f;
        const float NichirinWhole = Mathf.PI * 2f;

        static float NichirinOpen(float t) => KMath.Apply(Ease.OutExpo, t);

        // Reduced Flashing leaves the shapes and takes the light down.
        static float NichirinLight => GameFeel.reduceFlash ? .4f : 1f;

        // =====================================================================================
        //  THE CORD
        // =====================================================================================
        const int NichirinMost = 200;
        static readonly Vector2[][] _nichirinAt = { new Vector2[NichirinMost], new Vector2[NichirinMost], new Vector2[NichirinMost] };
        static readonly Vector2[][] _nichirinSide = { new Vector2[NichirinMost], new Vector2[NichirinMost], new Vector2[NichirinMost] };
        static readonly float[][] _nichirinOver = { new float[NichirinMost], new float[NichirinMost], new float[NichirinMost] };
        static readonly float[][] _nichirinWide = { new float[NichirinMost], new float[NichirinMost], new float[NichirinMost] };
        static readonly int[] _nichirinCount = new int[3];

        /// <summary>
        /// Three strands along <see cref="NichirinPath"/>, plaited: where two cross, one is over and the other under. Each runs from its own
        /// <paramref name="tail"/> to its own <paramref name="head"/> (metres along the path), so they can follow one another in and out.
        /// </summary>
        /// <param name="swing">How far a strand swings to each side.</param>
        /// <param name="half">Half a strand's width.</param>
        /// <param name="loose">0 a tight cord, 1 one that has come undone.</param>
        /// <param name="phase">Moves the plait along the cord.</param>
        /// <param name="pitch">Metres of one full plait.</param>
        /// <param name="thinTail">Metres it takes to its full width at the start, and <paramref name="thinHead"/> at the end.</param>
        static void NichirinCord(in NichirinPen pen, float swing, float half, Vector3 head, Vector3 tail, float loose = 0f, float phase = 0f, float pitch = .5f,
            float thinTail = .45f, float thinHead = .35f, int strands = 3)
        {
            float length = NichirinPath.Length;
            if (length < .12f) return;
            float wide = swing * (1f + 1.5f * loose), body = half * (1f - .35f * loose);
            for (int k = 0; k < strands; k++)
            {
                float from = Mathf.Max(0f, tail[k]), to = Mathf.Min(length, head[k]);
                _nichirinCount[k] = 0;
                if (to - from < .04f) continue;
                int m = Mathf.Clamp(Mathf.CeilToInt((to - from) / (pitch / 13f)), 4, NichirinMost - 1), i = 0;
                Vector2[] at = _nichirinAt[k], side = _nichirinSide[k];
                float[] over = _nichirinOver[k], width = _nichirinWide[k];
                for (int j = 0; j <= m; j++)
                {
                    float s = Mathf.Lerp(from, to, j / (float)m);
                    while (i < NichirinPath.N - 2 && NichirinPath.Run[i + 1] <= s) i++;
                    float t = Mathf.InverseLerp(NichirinPath.Run[i], NichirinPath.Run[i + 1], s), way = NichirinWhole * (s / pitch + k / 3f) + phase;
                    float ends = KMath.Smooth01(s / thinTail + .1f) * KMath.Smooth01((length - s) / thinHead);
                    at[j] = Vector2.Lerp(NichirinPath.At[i], NichirinPath.At[i + 1], t) +
                        Vector2.Lerp(NichirinPath.Side[i], NichirinPath.Side[i + 1], t) * (wide * ends * Mathf.Sin(way));
                    over[j] = Mathf.Sin(2f * way);
                    width[j] = body * KMath.Smooth01((s - tail[k]) / thinTail + .05f) * KMath.Smooth01((head[k] - s) / thinHead + .12f);
                }
                for (int j = 0; j <= m; j++)
                {
                    Vector2 d = (at[Mathf.Min(m, j + 1)] - at[Mathf.Max(0, j - 1)]).normalized;
                    side[j] = new Vector2(-d.y, d.x);
                }
                _nichirinCount[k] = m + 1;
            }
            // whole strands first, then once more the stretches that lie on top
            for (int pass = 0; pass < 2; pass++)
                for (int k = 0; k < strands; k++)
                    if (_nichirinCount[k] > 0)
                        for (int layer = 0; layer < 2 + pass; layer++) NichirinStrand(pen, k, pass == 1, layer);
        }

        static void NichirinStrand(in NichirinPen pen, int k, bool top, int layer)
        {
            Vector2[] at = _nichirinAt[k], side = _nichirinSide[k];
            float[] over = _nichirinOver[k], width = _nichirinWide[k];
            pen.Break();
            for (int j = 0; j < _nichirinCount[k]; j++)
            {
                float w = width[j], z = over[j];
                if (w < .002f || (top && z < -.05f) || (layer == 2 && (z < .25f || w < .008f))) { pen.Break(); continue; }
                Vector2 n = side[j];
                if (layer == 0)
                {
                    float e = w + NichirinLine * Mathf.Min(1f, w / .012f);
                    pen.Add(at[j] + n * e, at[j] - n * e, NichirinInk);
                }
                else if (layer == 1) pen.Add(at[j] + n * w, at[j] - n * w, z >= -.05f ? NichirinGold : NichirinShade);
                else
                {
                    if (n.y - .3f * n.x < 0f) n = -n;           // the light comes from above and behind him
                    pen.Add(at[j] + n * (w * .75f), at[j] + n * (w * .1f), NichirinHot);
                }
            }
            pen.Break();
        }

        // =====================================================================================
        //  SPOKES AND SMALL PIECES
        // =====================================================================================
        /// <summary>The flame at the end of a spoke: a kite with a bright and a shaded side. It ends at <paramref name="deck"/> when it points down.</summary>
        static void NichirinRay(in NichirinPen pen, Vector2 root, Vector2 d, float length, float half, bool lit, float deck = float.MinValue)
        {
            if (d.y < -.05f) length = Mathf.Min(length, (root.y - deck - .015f) / -d.y);
            if (length < .02f || half < .003f) return;
            Vector2 n = new(-d.y, d.x), wide = root + d * (length * .28f), point = root + d * length;
            float e = 1.15f * NichirinLine * Mathf.Min(1f, half / .02f), out_ = half + e;
            NichirinFace(pen, root - d * (e * 1.6f), wide + n * out_, point + d * (e * 4f), wide - n * out_, NichirinInk);
            if (n.y - .3f * n.x < 0f) n = -n;
            pen.Tri(root, wide + n * half, point, lit ? NichirinHot : NichirinPale);
            pen.Tri(root, point, wide - n * half, NichirinGold);
        }

        static void NichirinFace(in NichirinPen pen, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color col)
        {
            pen.Tri(a, b, c, col);
            pen.Tri(a, c, d, col);
        }

        /// <summary>An inner spoke: a thin lens from <paramref name="a"/> to <paramref name="b"/>.</summary>
        static void NichirinNeedle(in NichirinPen pen, Vector2 a, Vector2 b, float half)
        {
            float length = (b - a).magnitude;
            if (length < .03f || half < .002f) return;
            Vector2 d = (b - a) / length, n = new(-d.y, d.x), m = (a + b) * .5f;
            float e = NichirinLine * Mathf.Min(1f, half / .006f);
            NichirinFace(pen, a - d * (e * 3f), m + n * (half + e), b + d * (e * 3f), m - n * (half + e), NichirinInk);
            NichirinFace(pen, a, m + n * half, b, m - n * half, NichirinGold);
        }

        /// <summary>A bead of gold: the diamond of an ember, of a clasp on the rim, of a dash's thread.</summary>
        static void NichirinBead(in NichirinPen pen, Vector2 at, Vector2 d, float length, float half, Color col, float line = NichirinLine)
        {
            if (length < .004f || half < .002f) return;
            Vector2 n = new(-d.y, d.x);
            line *= Mathf.Min(1f, length / .02f);
            NichirinFace(pen, at - d * (length + line * 1.6f), at + n * (half + line), at + d * (length + line * 1.6f), at - n * (half + line), NichirinInk);
            NichirinFace(pen, at - d * length, at + n * half, at + d * length, at - n * half, col);
        }

        static void NichirinDisc(in NichirinPen pen, Vector2 c, float r, Color col)
        {
            const int seg = 20;
            for (int i = 0; i < seg; i++) pen.Tri(c, c + KMath.Dir(i * 360f / seg) * r, c + KMath.Dir((i + 1) * 360f / seg) * r, col);
        }

        static void NichirinStar(in NichirinPen pen, Vector2 c, float size, int points, float rot, float waist, Color col)
        {
            for (int i = 0; i < points; i++)
            {
                Vector2 tip = c + KMath.Dir(rot + i * 360f / points) * size;
                pen.Tri(c, c + KMath.Dir(rot + (i - .5f) * 360f / points) * (size * waist), tip, col);
                pen.Tri(c, tip, c + KMath.Dir(rot + (i + .5f) * 360f / points) * (size * waist), col);
            }
        }

        /// <summary>The hub of the wheel is the disc on the glaive itself: a gold ring, a dark field and a four-pointed star.</summary>
        static void NichirinHub(in NichirinPen pen, Vector2 at, float r, float rot)
        {
            if (r < .02f) return;
            NichirinDisc(pen, at, r + NichirinLine, NichirinInk);
            NichirinDisc(pen, at, r, NichirinGold);
            NichirinDisc(pen, at, r * .68f, NichirinInk);
            NichirinStar(pen, at, r * .62f, 4, rot, .32f, NichirinHot);
        }

        /// <summary>
        /// The flash of a contact, <paramref name="life"/> frames of 2 to 5: open at once, then only its points. Its ink and gold go into one ribbon and its
        /// light, with <paramref name="light"/>, into the additive one.
        /// </summary>
        static void NichirinFlash(in NichirinPen pen, bool light, Vector2 at, float size, int points, float rot, float frame, float life)
        {
            float u = frame / life;
            if (u >= 1f) return;
            float s = size * (.75f + .25f * NichirinOpen(u * 3f)) * (1f - .25f * u), waist = .34f * (1f - u);
            if (light)
            {
                NichirinStar(pen, at, s * .8f, points, rot, waist * .9f, NichirinHot.WithA((1f - .5f * u) * NichirinLight));
                return;
            }
            NichirinStar(pen, at, s + .02f, points, rot, waist + .04f, NichirinInk);
            NichirinStar(pen, at, s, points, rot, waist, NichirinGold);
        }

        /// <summary>Embers: thrown fast, hanging, turning, and going out in the order they were thrown.</summary>
        static void NichirinEmbers(in NichirinPen pen, float seed, Vector2 at, float way, int count, float speed, float frame, float life, float spread,
            float rise = 1.2f, float size = .03f)
        {
            float t = frame / 60f;
            for (int i = 0; i < count; i++)
            {
                float turn = count > 1 ? i / (count - 1f) : .5f, l = life * (.6f + .4f * turn), u = t / l;
                if (u >= 1f) continue;
                float a = way + (turn - .5f) * 2f * spread + (Hash(i, seed) - .5f) * 12f, v = speed * (.6f + .5f * Hash(i + 40, seed));
                Vector2 p = at + KMath.Dir(a) * (v * (1f - Mathf.Exp(-5f * t)) / 5f) + new Vector2(0f, rise * t * t);
                float s = size * (.7f + .5f * Hash(i + 80, seed)) * (1f - u * u * u);
                float face = .15f + .6f * Mathf.Abs(Mathf.Cos((Hash(i + 120, seed) * 180f + 600f * t) * Mathf.Deg2Rad));
                NichirinBead(pen, p, Vector2.up, s, s * face, u < .35f ? NichirinHot : NichirinGold, .008f);
            }
        }

        // =====================================================================================
        //  THE LAYERS
        // =====================================================================================
        /// <summary>Over both fighters, its light, and behind both.</summary>
        const int NichirinFront = Order + 46, NichirinGlow = Order + 50;

        int NichirinBehind(Fighter f) => f != null && f.rig != null ? BehindBoth(f, 26) : FightBuilder.FoeSortOrder - 26;

        /// <summary>One effect of so many <paramref name="frames"/>, counted in frames; <paramref name="real"/> runs through a hit-stop.</summary>
        void NichirinShot(string name, int order, bool light, float frames, bool real, float face, System.Action<NichirinPen, float> draw) =>
            Dyn(name, light ? AddHDR(1.9f) : MeshKit.Alpha, order, frames / 60f, real, (rib, u) => draw(new NichirinPen(rib, face), u * frames));
    }
}
