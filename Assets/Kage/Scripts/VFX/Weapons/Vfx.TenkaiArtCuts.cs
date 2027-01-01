using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The cuts of Severed Horizon: every one is two rails side by side through the whole picture, the black one cracked with gold and the white one with a prism in it, and between
    /// them nothing at all. With them the mirror shards they throw, and the white point the tear shuts in.
    /// </summary>
    public partial class Vfx
    {
        /// <summary>One cut: its middle, its angle, the frame it is made on, how wide a rail is, how far apart they are, and how far it goes either way.</summary>
        internal struct TenkaiRail
        {
            public Vector2 at;
            public float angle, from, half, gap, reach;
        }

        /// <summary>A throw of mirror shards round <see cref="angle"/>.</summary>
        internal struct TenkaiSpray
        {
            public Vector2 at;
            public float angle, spread, from, lasts, speed, size;
            public int count;
        }

        internal void TenkaiArtRails(TenkaiCast c, Vector2 at, float angle, float half, float gap, float reach)
        {
            if (c == null) return;
            c.rails[c.railed++ % c.rails.Length] = new TenkaiRail { at = at, angle = angle, from = Mathf.Floor(c.frame + 1f), half = half, gap = gap, reach = reach };
        }

        internal void TenkaiArtSpray(TenkaiCast c, Vector2 at, float angle, float spread, int count, float speed, float size, float lasts, float wait = 0f)
        {
            if (c == null) return;
            c.sprays[c.sprayed++ % c.sprays.Length] = new TenkaiSpray { at = at, angle = angle, spread = spread, from = Mathf.Floor(c.frame + 1f) + wait, lasts = lasts, speed = speed, size = size, count = count };
        }

        // =====================================================================================
        //  THE TWO RAILS
        // =====================================================================================
        static void TenkaiRails(Ribbon r, TenkaiCast c)
        {
            const float stays = 11f, goes = 11f;
            for (int i = 0; i < Mathf.Min(c.railed, c.rails.Length); i++)
            {
                var cut = c.rails[i];
                float age = c.frame - cut.from + 1f;
                if (age < 0f || age >= stays + goes) continue;
                // across the picture in three frames, and out of it the way it went
                float head = TenkaiOut((age + 1f) / 4f), tail = KMath.Apply(Ease.InCubic, Mathf.Clamp01((age - stays) / goes));
                if (head - tail < .02f) continue;
                float w = cut.half * (1f + .4f * Mathf.Max(0f, 1f - age / 4f)) * (1f - .8f * tail) * c.Left;
                float apart = cut.gap * (.6f + .4f * KMath.Apply(Ease.OutCubic, Mathf.Clamp01(age / 7f))) * .5f + w;
                Vector2 d = KMath.Dir(cut.angle), n = new(-d.y, d.x);
                if (n.y < 0f) n = -n;                       // the black one always lies over the white one
                Vector2 a = cut.at + d * (cut.reach * (2f * tail - 1f)), b = cut.at + d * (cut.reach * (2f * head - 1f));
                TenkaiKuroRail(r, a + n * apart, b + n * apart, n, w, i);
                TenkaiShiroRail(r, a - n * apart, b - n * apart, n, w * .86f);
            }
        }

        /// <summary>Obsidian, a lit edge towards the gap, and gold in its cracks.</summary>
        static void TenkaiKuroRail(Ribbon r, Vector2 a, Vector2 b, Vector2 n, float w, int seed)
        {
            TenkaiBar(r, a, b, n, -w - .018f, w + .018f, TenkaiLilac);      // so that the ink stands out before the black half as well
            TenkaiBar(r, a, b, n, -w, w, TenkaiInk);
            TenkaiBar(r, a, b, n, w * .25f, w * .8f, TenkaiSlate);
            TenkaiBar(r, a, b, n, -w, -w * .8f, TenkaiGold);
            Vector2 span = b - a;
            for (int k = 0; k < 4; k++)
            {
                Vector2 p = a + span * (.04f + .24f * k), q = p + span * .2f;
                TenkaiJag(r, p, q, seed * 9 + k, 11, w * .5f, w * .24f, TenkaiAmber);
                TenkaiJag(r, p, q, seed * 9 + k, 11, w * .5f, w * .12f, TenkaiHot);
            }
        }

        /// <summary>Pearl in a dark rim, with a cold, a violet and a warm line in it.</summary>
        static void TenkaiShiroRail(Ribbon r, Vector2 a, Vector2 b, Vector2 n, float w)
        {
            TenkaiBar(r, a, b, n, -w - .018f, w + .018f, TenkaiInk);
            TenkaiBar(r, a, b, n, -w, w, TenkaiShade);
            TenkaiBar(r, a, b, n, -w * .5f, w, TenkaiWhite);
            TenkaiBar(r, a, b, n, -w * .34f, -w * .2f, TenkaiIce);
            TenkaiBar(r, a, b, n, -w * .06f, w * .04f, TenkaiLilac);
            TenkaiBar(r, a, b, n, w * .18f, w * .3f, TenkaiRose);
        }

        /// <summary>A straight rail from a to b, between two distances off it; both its ends run out to a point.</summary>
        static void TenkaiBar(Ribbon r, Vector2 a, Vector2 b, Vector2 n, float from, float to, Color col)
        {
            float length = (b - a).magnitude;
            if (length < .05f || to - from < .001f) return;
            float end = Mathf.Min(.5f, .6f / length);
            r.Break();
            for (int i = 0; i < 4; i++)
            {
                float t = i switch { 0 => 0f, 1 => end, 2 => 1f - end, _ => 1f }, w = i is 1 or 2 ? 1f : 0f;
                Vector2 p = Vector2.Lerp(a, b, t);
                r.Add(p + n * (from * w), p + n * (to * w), col, col);
            }
        }

        /// <summary>A lens: a point at both ends, full in its middle.</summary>
        static void TenkaiLens(Ribbon r, Vector2 a, Vector2 b, float half, Color col)
        {
            Vector2 d = b - a;
            if (d.sqrMagnitude < 1e-4f || half < .001f) return;
            Vector2 n = new Vector2(-d.y, d.x).normalized;
            r.Break();
            for (int i = 0; i <= 10; i++)
            {
                float t = i / 10f, w = half * Mathf.Pow(Mathf.Sin(Mathf.PI * t), .7f);
                r.Add(a + d * t - n * w, a + d * t + n * w, col, col);
            }
        }

        static readonly Vector2[] TenkaiWay = new Vector2[16];

        /// <summary>A crack with hard corners from a to b, drawn out to a point. The same seed gives the same way.</summary>
        internal static void TenkaiJag(Ribbon r, Vector2 a, Vector2 b, int seed, int corners, float wild, float half, Color col)
        {
            Vector2 d = b - a;
            if (half < .001f || d.sqrMagnitude < 1e-4f) return;
            corners = Mathf.Clamp(corners, 2, TenkaiWay.Length - 1);
            Vector2 n = new Vector2(-d.y, d.x).normalized;
            for (int i = 0; i <= corners; i++)
            {
                bool end = i == 0 || i == corners;
                float t = (i + (end ? 0f : .6f * (Hash(i, seed + .31f) - .5f))) / corners, off = end ? 0f : (i % 2 == 0 ? 1f : -1f) * wild * (.3f + .7f * Hash(i, seed + .77f));
                TenkaiWay[i] = a + d * t + n * off;
            }
            r.Break();
            for (int i = 0; i <= corners; i++)
            {
                Vector2 into = TenkaiWay[Mathf.Min(i + 1, corners)] - TenkaiWay[Mathf.Max(i - 1, 0)], across = new Vector2(-into.y, into.x).normalized * (half * (i == 0 ? .5f : i == corners ? .05f : Mathf.Lerp(1f, .55f, i / (float)corners)));
                r.Add(TenkaiWay[i] - across, TenkaiWay[i] + across, col, col);
            }
        }

        // =====================================================================================
        //  THE SHARDS
        // =====================================================================================
        static void TenkaiSprays(Ribbon r, TenkaiCast c)
        {
            for (int k = 0; k < Mathf.Min(c.sprayed, c.sprays.Length); k++)
            {
                var s = c.sprays[k];
                float age = c.frame - s.from + 1f;
                if (age < 0f || age >= s.lasts) continue;
                for (int i = 0; i < s.count; i++)
                {
                    float seed = 21.7f + k * 3.1f, t = age / (s.lasts * (.62f + .38f * Hash(i, seed)));
                    if (t >= 1f) continue;
                    Vector2 d = KMath.Dir(s.angle + s.spread * ((i + .5f) / s.count * 2f - 1f) + 14f * (Hash(i, seed + .4f) - .5f));
                    // quick off the cut, then they hang, and then they fall
                    Vector2 p = s.at + d * (s.speed * (.35f + .65f * Hash(i, seed + .9f)) * (1f - (1f - t) * (1f - t))) + Vector2.down * (1.5f * t * t * t);
                    p.y = Mathf.Max(p.y, c.deck + .03f);
                    TenkaiMirror(r, p, s.size * (.55f + .8f * Hash(i, seed + 1.3f)) * (1f - t * t) * c.Left, 360f * Hash(i, seed + 1.7f) + age * (4f + 9f * Hash(i, seed + 2.1f)), age * .16f + i, i % 3 == 2, 1f);
                }
            }
        }

        /// <summary>
        /// A splinter of mirror, three corners: pale in a dark rim, or obsidian in a gold one. <paramref name="flip"/>, in radians, turns it over, and it is white where it catches the
        /// light. The scene's and the art's are the same.
        /// </summary>
        internal static void TenkaiMirror(Ribbon r, Vector2 at, float size, float deg, float flip, bool dark, float a)
        {
            if (size < .012f || a <= .02f) return;
            float face = Mathf.Cos(flip), thin = Mathf.Max(.16f, Mathf.Abs(face)), lit = Mathf.Clamp01(Mathf.Abs(face) * 3f - 2f);
            Vector2 d = KMath.Dir(deg), n = new Vector2(-d.y, d.x) * thin;
            Vector2 p = at + d * (size * 1.25f), q = at - d * (size * .6f) + n * (size * .75f), o = at - d * (size * .8f) - n * (size * .5f);
            float edge = .012f + size * .08f;
            Color rim = (dark ? TenkaiGold : TenkaiInk).WithA(a);
            r.AddTriangle(Out(p), Out(q), Out(o), rim, rim, rim);
            if (dark) { Color ink = TenkaiInk.WithA(a); r.AddTriangle(p, q, o, ink, Color.Lerp(TenkaiSlate, TenkaiLilac, lit * .6f).WithA(a), ink); }
            else r.AddTriangle(p, q, o, TenkaiWhite.WithA(a), Color.Lerp(face > 0f ? TenkaiIce : TenkaiRose, TenkaiWhite, lit).WithA(a), Color.Lerp(TenkaiShade, TenkaiWhite, lit).WithA(a));

            Vector2 Out(Vector2 v) => v + (v - at).normalized * edge;
        }

        /// <summary>Both ends of the tear are in one place: a white point, blinding for three frames, with one level hair of light through it.</summary>
        static void TenkaiOnePoint(Ribbon r, TenkaiCast c)
        {
            if (c.shorn < 0f) return;
            float t = (c.frame - c.shorn - TenkaiMeets + 3f) / 15f;
            if (t <= 0f || t >= 1f) return;
            float pop = TenkaiOut(t / .3f), gone = KMath.Smooth01((t - .25f) / .75f), size = pop * (1f - gone) * c.Left, a = TenkaiLight;
            Color core = TenkaiWhite.WithA(a), clear = TenkaiWhite.WithA(0f);
            r.AddSoftBlob(c.Heart, 1.15f * size, 1.15f * size, core, .35f, 24);
            r.Break();
            GlintShape(r, c.Heart, 3.4f * size, 0f, core, clear);
            GlintShape(r, c.Heart, 1.5f * size, 45f, core, clear);
            r.Break();
        }
    }
}
